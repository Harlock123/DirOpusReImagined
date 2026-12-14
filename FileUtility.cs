using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DirOpusReImagined.FileSystem;
using DirOpusReImagined.FileSystem.Rclone;
using DirOpusReImagined.FileSystem.Servers;

namespace DirOpusReImagined
{
    /// <summary>
    /// Provides utility methods for file operations.
    /// </summary>
    public static class FileUtility
    {
        /// <summary>
        /// Fired on the UI thread after a panel's items have been replaced with
        /// a freshly-enumerated list. Subscribers typically refresh dependent UI
        /// (status bar counts, breadcrumbs) that read from the grid's Items.
        /// </summary>
        public static event Action<TaiDataGrid>? PanelPopulated;

        private static Window? GetMainWindow()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                return desktop.MainWindow;
            return null;
        }

        public static long GetDirectorySize(string path)
            => ProviderRegistry.For(path).GetDirectorySize(path, recursive: false);

        public static long GetDirectorySizeRecursive(string path)
            => ProviderRegistry.For(path).GetDirectorySize(path, recursive: true);

        public static void CopyFileToFolder(string sourceFile, string targetFolder)
        {
            try
            {
                var dstP = ProviderRegistry.For(targetFolder);
                dstP.CreateDirectory(targetFolder);

                string targetFile = Path.Combine(targetFolder, Path.GetFileName(sourceFile));

                CopyFileAcrossProviders(sourceFile, targetFile, overwrite: true);

                Console.WriteLine($"File {sourceFile} was copied to {targetFolder}");
            }
            catch (IOException ioEx)
            {
                Console.WriteLine("Error copying file: " + ioEx.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Unexpected error: " + ex.Message);
            }
        }

        private static void CopyFileAcrossProviders(string src, string dst, bool overwrite)
        {
            var srcP = ProviderRegistry.For(src);
            var dstP = ProviderRegistry.For(dst);

            if (ReferenceEquals(srcP, dstP))
            {
                srcP.CopyFile(src, dst, overwrite);
                return;
            }

            if (!overwrite && dstP.FileExists(dst))
                throw new IOException($"Destination exists: {dst}");

            using var inStream = srcP.OpenRead(src);
            using var outStream = dstP.OpenWrite(dst);
            inStream.CopyTo(outStream);
        }

        // ---- Async, progress-reporting, cancellable transfer variants ------------------------
        //
        // These mirror the synchronous methods above (same provider branching) but thread an
        // IProgress<TransferProgress> and CancellationToken through, and use the provider's
        // CopyFileAsync for the byte-moving leg so remote (rclone) copies report real progress.

        /// <summary>Copies a single file into a folder, reporting byte-level progress.</summary>
        public static async Task CopyFileToFolderAsync(string sourceFile, string targetFolder,
            IProgress<TransferProgress>? progress, CancellationToken ct)
        {
            string targetFile = JoinPanelPath(targetFolder, Path.GetFileName(sourceFile));
            await CopyFileToPathAsync(sourceFile, targetFile, progress, ct).ConfigureAwait(false);
        }

        /// <summary>Copies a single file to an explicit destination path (which may differ from the
        /// source name — used when a name collision is resolved by renaming), reporting progress.</summary>
        public static async Task CopyFileToPathAsync(string sourceFile, string targetFile,
            IProgress<TransferProgress>? progress, CancellationToken ct)
        {
            var dstP = ProviderRegistry.For(targetFile);
            dstP.CreateDirectory(ParentFolderOf(targetFile));

            if (TryCopyLink(sourceFile, targetFile, isDirectory: false, overwrite: true)) return;

            await CopyFileAcrossProvidersAsync(sourceFile, targetFile, overwrite: true, progress, ct)
                .ConfigureAwait(false);
        }

        /// <summary>Moves a single file to an explicit destination path; server-side rename when
        /// possible, else copy+delete. Mirrors <see cref="MoveFileAsync"/> but with an explicit target
        /// filename (used when a name collision is resolved by renaming).</summary>
        public static async Task MoveFileToPathAsync(string sourceFile, string targetFile,
            IProgress<TransferProgress>? progress, CancellationToken ct)
        {
            var srcP = ProviderRegistry.For(sourceFile);
            var dstP = ProviderRegistry.For(targetFile);

            dstP.CreateDirectory(ParentFolderOf(targetFile));

            // Moving a file onto itself is a no-op — never touch the only copy.
            if (ReferenceEquals(srcP, dstP) &&
                string.Equals(sourceFile, targetFile, StringComparison.OrdinalIgnoreCase))
                return;

            if (ReferenceEquals(srcP, dstP))
            {
                await Task.Run(() =>
                {
                    ct.ThrowIfCancellationRequested();
                    // Overwrite is confirmed before we get here; clear any existing target so the
                    // move doesn't fail with "already exists" (File.Move won't overwrite).
                    if (dstP.FileExists(targetFile)) dstP.DeleteFile(targetFile);
                    srcP.MoveFile(sourceFile, targetFile);
                }, ct).ConfigureAwait(false);
            }
            else
            {
                await CopyFileAcrossProvidersAsync(sourceFile, targetFile, overwrite: true, progress, ct)
                    .ConfigureAwait(false);
                srcP.DeleteFile(sourceFile);
            }
        }

        /// <summary>The parent folder of a full path (no trailing separator), separator-agnostic so it
        /// works for local, UNC, and cloud:// paths.</summary>
        private static string ParentFolderOf(string fullPath)
        {
            string trimmed = fullPath.TrimEnd('/', '\\');
            int i = trimmed.LastIndexOfAny(new[] { '/', '\\' });
            return i < 0 ? trimmed : trimmed.Substring(0, i);
        }

        /// <summary>Recursively copies a directory, reporting cumulative byte progress for the tree.</summary>
        public static async Task CopyDirectoryToFolderAsync(string sourceDirectory, string targetDirectory,
            IProgress<TransferProgress>? progress, CancellationToken ct)
        {
            // A linked folder copied within the local disk is copied as a link.
            if (TryCopyLink(sourceDirectory, targetDirectory, isDirectory: true, overwrite: false)) return;

            var counter = new ByteCounter();
            await CopyDirectoryInternalAsync(sourceDirectory, targetDirectory, progress, counter, ct)
                .ConfigureAwait(false);
        }

        private static async Task CopyDirectoryInternalAsync(string sourceDirectory, string targetDirectory,
            IProgress<TransferProgress>? progress, ByteCounter counter, CancellationToken ct)
        {
            var srcP = ProviderRegistry.For(sourceDirectory);
            var dstP = ProviderRegistry.For(targetDirectory);
            dstP.CreateDirectory(targetDirectory);

            foreach (var fileEntry in srcP.EnumerateFiles(sourceDirectory))
            {
                ct.ThrowIfCancellationRequested();
                string targetFile = Path.Combine(targetDirectory, fileEntry.Name);

                // A link: copied as a link within the local disk. Copied elsewhere (the cloud), the
                // file it points to is copied instead, and a broken one is left out.
                if (fileEntry.IsLink)
                {
                    if (TryCopyLink(fileEntry.Path, targetFile, isDirectory: false, overwrite: true)) continue;
                    if (LocalFileProvider.ResolveLink(fileEntry.Path) is { } t && !File.Exists(t)) continue;
                }

                // Offset this file's bytes by what the tree has already transferred.
                long baseDone = counter.Total;
                var fileProgress = new SyncProgress<TransferProgress>(tp =>
                    progress?.Report(new TransferProgress(
                        string.IsNullOrEmpty(tp.CurrentFile) ? fileEntry.Name : tp.CurrentFile,
                        0, 0, baseDone + tp.BytesDone, 0, tp.BytesPerSecond) { Resumed = tp.Resumed }));

                await CopyFileAcrossProvidersAsync(fileEntry.Path, targetFile, overwrite: true, fileProgress, ct)
                    .ConfigureAwait(false);

                counter.Total += fileEntry.Size;
                progress?.Report(new TransferProgress(fileEntry.Name, 0, 0, counter.Total, 0, 0));
            }

            foreach (var dirEntry in srcP.EnumerateDirectories(sourceDirectory))
            {
                ct.ThrowIfCancellationRequested();
                string targetDir = Path.Combine(targetDirectory, dirEntry.Name);

                // A linked folder inside the tree is never followed: it may lead back to a parent
                // and copy forever. Within the local disk it's copied as a link; elsewhere it's left out.
                if (dirEntry.IsLink)
                {
                    TryCopyLink(dirEntry.Path, targetDir, isDirectory: true, overwrite: false);
                    continue;
                }

                await CopyDirectoryInternalAsync(dirEntry.Path, targetDir, progress, counter, ct)
                    .ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Copies a symbolic link as a link — same target text, so a relative link stays relative,
        /// as <c>cp -a</c> does — when both ends are on the local disk and the source is a link.
        /// Returns false (nothing done) otherwise, and the caller copies the contents instead. With
        /// <paramref name="overwrite"/> an existing file at the destination is replaced; a folder
        /// link never replaces anything (the caller merges into the existing folder instead).
        /// </summary>
        private static bool TryCopyLink(string source, string target, bool isDirectory, bool overwrite)
        {
            if (ProviderRegistry.For(source) is not LocalFileProvider || ProviderRegistry.For(target) is not LocalFileProvider)
                return false;

            string? linkTarget;
            try { linkTarget = new FileInfo(source).LinkTarget; }
            catch { return false; }
            if (linkTarget == null) return false;

            bool exists = File.Exists(target) || Directory.Exists(target) || LocalFileProvider.IsLink(target);
            if (exists)
            {
                // Only an existing file (or link) may be replaced, and only when overwriting. Anything
                // else — a folder link onto an existing folder, or a real folder in the way — is left
                // to the caller, which copies contents into it instead.
                bool replaceable = !isDirectory && overwrite &&
                                   (!Directory.Exists(target) || LocalFileProvider.IsLink(target));
                if (!replaceable) return false;
                File.Delete(target);   // deletes a file, or a link (not what it points to)
            }

            LocalFileProvider.CreateLink(target, linkTarget, isDirectory);
            return true;
        }

        /// <summary>Moves a single file into a folder; server-side rename when possible, else copy+delete.</summary>
        public static async Task MoveFileAsync(string sourceFile, string targetDirectory,
            IProgress<TransferProgress>? progress, CancellationToken ct)
        {
            var srcP = ProviderRegistry.For(sourceFile);
            var dstP = ProviderRegistry.For(targetDirectory);

            dstP.CreateDirectory(targetDirectory);
            string targetFile = Path.Combine(targetDirectory, Path.GetFileName(sourceFile));

            // Moving a file onto itself (same folder) is a no-op — never touch the only copy.
            if (ReferenceEquals(srcP, dstP) &&
                string.Equals(sourceFile, targetFile, StringComparison.OrdinalIgnoreCase))
                return;

            if (ReferenceEquals(srcP, dstP))
            {
                await Task.Run(() =>
                {
                    ct.ThrowIfCancellationRequested();
                    // The caller confirms overwrite before we get here; clear any existing target so
                    // the move doesn't fail with "already exists" (File.Move won't overwrite).
                    if (dstP.FileExists(targetFile)) dstP.DeleteFile(targetFile);
                    srcP.MoveFile(sourceFile, targetFile);
                }, ct).ConfigureAwait(false);
            }
            else
            {
                await CopyFileAcrossProvidersAsync(sourceFile, targetFile, overwrite: true, progress, ct)
                    .ConfigureAwait(false);
                srcP.DeleteFile(sourceFile);
            }
        }

        /// <summary>Moves a directory; server-side move when possible, else recursive copy+delete.</summary>
        public static async Task MoveDirectoryAsync(string sourceDirectory, string targetDirectory,
            IProgress<TransferProgress>? progress, CancellationToken ct)
        {
            var srcP = ProviderRegistry.For(sourceDirectory);
            var dstP = ProviderRegistry.For(targetDirectory);

            // Moving a folder onto itself is a no-op — never merge-and-delete the only copy.
            if (ReferenceEquals(srcP, dstP) &&
                string.Equals(sourceDirectory, targetDirectory, StringComparison.OrdinalIgnoreCase))
                return;

            // A same-provider rename is only valid when the destination doesn't already exist —
            // Directory.Move can't merge into an existing folder. When it does exist (overwrite already
            // confirmed), merge the tree in file-by-file and then remove the source, same as the
            // cross-provider path below.
            bool moved = false;
            if (ReferenceEquals(srcP, dstP) && !dstP.DirectoryExists(targetDirectory))
            {
                moved = await Task.Run(() =>
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        srcP.MoveDirectory(sourceDirectory, targetDirectory);
                        return true;
                    }
                    catch (IOException) when (srcP is LocalFileProvider && Directory.Exists(sourceDirectory) &&
                                              !Directory.Exists(targetDirectory))
                    {
                        // A rename can't cross drives (on Linux and macOS, "Invalid cross-device
                        // link"). Nothing was moved, so copy the tree across and remove it instead.
                        return false;
                    }
                }, ct).ConfigureAwait(false);
            }
            if (!moved)
            {
                await CopyDirectoryToFolderAsync(sourceDirectory, targetDirectory, progress, ct)
                    .ConfigureAwait(false);
                srcP.DeleteDirectory(sourceDirectory, recursive: true);
            }
        }

        private static async Task CopyFileAcrossProvidersAsync(string src, string dst, bool overwrite,
            IProgress<TransferProgress>? progress, CancellationToken ct)
        {
            var srcP = ProviderRegistry.For(src);
            var dstP = ProviderRegistry.For(dst);

            if (ReferenceEquals(srcP, dstP))
            {
                // Same provider: local→local falls back to File.Copy; cloud→cloud drives a
                // server-side rclone job with real progress (RcloneFileProvider.CopyFileAsync).
                await srcP.CopyFileAsync(src, dst, overwrite, progress, ct).ConfigureAwait(false);
            }
            else
            {
                if (!overwrite && dstP.FileExists(dst))
                    throw new IOException($"Destination exists: {dst}");

                // Cross-provider is always local<->cloud (only one remote provider exists). Let the
                // remote provider own the rclone leg so the slow network transfer reports real progress,
                // rather than streaming through OpenRead/OpenWrite's temp-file round-trip.
                if (srcP.IsRemote && !dstP.IsRemote)
                {
                    await srcP.CopyToLocalAsync(src, dst, progress, ct).ConfigureAwait(false);
                }
                else if (!srcP.IsRemote && dstP.IsRemote)
                {
                    await dstP.CopyFromLocalAsync(src, dst, overwrite, progress, ct).ConfigureAwait(false);
                }
                else
                {
                    // Two non-remote providers (e.g. extracting from a read-only archive to local disk):
                    // stream the bytes through OpenRead/OpenWrite.
                    await Task.Run(() =>
                    {
                        ct.ThrowIfCancellationRequested();
                        using var inStream = srcP.OpenRead(src);
                        using var outStream = dstP.OpenWrite(dst);
                        inStream.CopyTo(outStream);
                    }, ct).ConfigureAwait(false);
                }
            }

            await VerifyCopyIfEnabledAsync(srcP, dstP, src, dst, ct).ConfigureAwait(false);
        }

        /// <summary>
        /// When <see cref="AppOptions.VerifyCopies"/> is on, re-reads both files and compares their
        /// checksums, throwing if they differ. Only runs when both ends use the same non-remote
        /// provider (local disk / UNC share), where the hashes use the same algorithm and are
        /// comparable; cross-provider and cloud copies are skipped (their hashes aren't). A provider
        /// that can't hash (returns null) is also skipped rather than failed.
        /// </summary>
        private static async Task VerifyCopyIfEnabledAsync(IFileProvider srcP, IFileProvider dstP,
            string src, string dst, CancellationToken ct)
        {
            if (!AppOptions.VerifyCopies) return;
            // Cloud copies are left to rclone, which checks each transfer's hash itself where the
            // storage offers one; reading the file back from the cloud would double the download.
            if (srcP.IsRemote || dstP.IsRemote) return;

            await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();
                string? a = HashOf(srcP, src, ct);
                string? b = HashOf(dstP, dst, ct);
                if (a == null || b == null) return;   // can't verify -> don't fail the copy
                if (!string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                    throw new IOException(
                        $"Verification failed: {Path.GetFileName(dst.TrimEnd('/', '\\'))} does not match the source after copying.");
            }, ct).ConfigureAwait(false);
        }

        /// <summary>SHA-256 of a file through its provider (so an archive entry is read from the archive), or null if it can't be read.</summary>
        internal static string? HashOf(IFileProvider provider, string path, CancellationToken ct = default)
        {
            try
            {
                using var stream = provider.OpenRead(path);
                using var sha = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
                var buffer = new byte[1 << 16];
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    sha.AppendData(buffer, 0, n);
                }
                return Convert.ToHexString(sha.GetHashAndReset());
            }
            catch (OperationCanceledException) { throw; }
            catch { return null; }
        }

        /// <summary>
        /// With Verify Copies on, reads back each file just written into <paramref name="archiveFsPath"/>
        /// and compares it with the file it came from. Throws on the first one that differs.
        /// </summary>
        internal static void VerifyArchiveAdds(string archiveFsPath, IEnumerable<FileSystem.Archive.ArchiveAdd> adds, CancellationToken ct)
        {
            if (!AppOptions.VerifyCopies) return;
            var local = ProviderRegistry.For(archiveFsPath);
            foreach (var add in adds)
            {
                if (add.IsDirectory || string.IsNullOrEmpty(add.Source)) continue;
                ct.ThrowIfCancellationRequested();
                string uri = new FileSystem.Archive.ArchivePath(archiveFsPath, add.Entry.Trim('/')).FullUri;
                string? a = HashOf(local, add.Source, ct);
                string? b = HashOf(ProviderRegistry.For(uri), uri, ct);
                if (a == null || b == null) continue;
                if (!string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
                    throw new IOException($"Verification failed: {Path.GetFileName(add.Source)} does not match its copy in {Path.GetFileName(archiveFsPath)}.");
            }
        }

        private sealed class ByteCounter { public long Total; }

        /// <summary>
        /// Copies the contents of a directory to another directory, including subdirectories.
        /// </summary>
        /// <param name="sourceDirectory">The path of the source directory to be copied.</param>
        /// <param name="targetDirectory">The path of the target directory where the contents will be copied.</param>
        public static void CopyDirectoryToFolder(string sourceDirectory, string targetDirectory)
        {
            try
            {
                var srcP = ProviderRegistry.For(sourceDirectory);
                var dstP = ProviderRegistry.For(targetDirectory);

                dstP.CreateDirectory(targetDirectory);

                foreach (var fileEntry in srcP.EnumerateFiles(sourceDirectory))
                {
                    string targetFile = Path.Combine(targetDirectory, fileEntry.Name);
                    CopyFileAcrossProviders(fileEntry.Path, targetFile, overwrite: true);
                }

                foreach (var dirEntry in srcP.EnumerateDirectories(sourceDirectory))
                {
                    string targetDir = Path.Combine(targetDirectory, dirEntry.Name);
                    CopyDirectoryToFolder(dirEntry.Path, targetDir);
                }

                Console.WriteLine($"Directory {sourceDirectory} was copied to {targetDirectory}");
            }
            catch (IOException ioEx)
            {
                Console.WriteLine("Error copying directory: " + ioEx.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Unexpected error: " + ex.Message);
            }
        }

        /// <summary>
        /// Moves a file from the source location to the target directory.
        /// If the target directory doesn't exist, it will be created.
        /// </summary>
        /// <param name="sourceFile">The full path of the file to be moved.</param>
        /// <param name="targetDirectory">The target directory where the file will be moved to.</param>
        public static void MoveFile(string sourceFile, string targetDirectory)
        {
            try
            {
                var srcP = ProviderRegistry.For(sourceFile);
                var dstP = ProviderRegistry.For(targetDirectory);

                dstP.CreateDirectory(targetDirectory);

                string targetFile = Path.Combine(targetDirectory, Path.GetFileName(sourceFile));

                if (ReferenceEquals(srcP, dstP))
                {
                    srcP.MoveFile(sourceFile, targetFile);
                }
                else
                {
                    CopyFileAcrossProviders(sourceFile, targetFile, overwrite: false);
                    srcP.DeleteFile(sourceFile);
                }

                Console.WriteLine($"File {sourceFile} was moved to {targetDirectory}");
            }
            catch (IOException ioEx)
            {
                Console.WriteLine("Error moving file: " + ioEx.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Unexpected error: " + ex.Message);
            }
        }

        /// Moves a directory from the source directory to the target directory.
        /// </summary>
        /// <param name="sourceDirectory">The path of the directory to be moved.</param>
        /// <param name="targetDirectory">The path of the target directory where the source directory will be moved to.</param>
        /// <exception cref="IOException">Thrown if an I/O error occurs while moving the directory.</exception>
        /// <exception cref="Exception">Thrown if an unexpected error occurs.</exception>
        public static void MoveDirectory(string sourceDirectory, string targetDirectory)
        {
            try
            {
                var srcP = ProviderRegistry.For(sourceDirectory);
                var dstP = ProviderRegistry.For(targetDirectory);

                if (ReferenceEquals(srcP, dstP))
                {
                    srcP.MoveDirectory(sourceDirectory, targetDirectory);
                }
                else
                {
                    CopyDirectoryToFolder(sourceDirectory, targetDirectory);
                    srcP.DeleteDirectory(sourceDirectory, recursive: true);
                }

                Console.WriteLine($"Directory {sourceDirectory} was moved to {targetDirectory}");
            }
            catch (IOException ioEx)
            {
                Console.WriteLine("Error moving directory: " + ioEx.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Unexpected error: " + ex.Message);
            }
        }

        /// <summary>
        /// Renames a file from the specified old file path to the specified new file path.
        /// </summary>
        /// <param name="oldFilePath">The path of the file to be renamed.</param>
        /// <param name="newFilePath">The new path for the file after renaming.</param>
        /// <summary>Renames (moves) a file. Returns true only if the rename actually happened;
        /// surfaces collisions/errors to the user rather than swallowing them.</summary>
        public static bool RenameFile(string oldFilePath, string newFilePath)
        {
            try
            {
                var p = ProviderRegistry.For(oldFilePath);

                if (!p.FileExists(oldFilePath))
                {
                    new MessageBox($"Cannot rename — the file no longer exists:\n{oldFilePath}", "Rename Failed")
                        .ShowDialog(GetMainWindow());
                    return false;
                }
                if (p.FileExists(newFilePath))
                {
                    new MessageBox($"A file named \"{Path.GetFileName(newFilePath)}\" already exists — rename skipped.",
                        "Rename Failed").ShowDialog(GetMainWindow());
                    return false;
                }

                p.MoveFile(oldFilePath, newFilePath);
                return true;
            }
            catch (Exception ex)
            {
                new MessageBox($"Error renaming the file: {ex.Message}", "Rename Failed").ShowDialog(GetMainWindow());
                return false;
            }
        }

        /// <summary>
        /// Renames a directory from the specified old directory path to the specified new directory path.
        /// </summary>
        /// <param name="olddir">The path of the directory to be renamed.</param>
        /// <param name="newdir">The new path for the renamed directory.</param>
        /// <summary>Renames (moves) a directory. Returns true only if it actually happened.</summary>
        public static bool RenameDirectory(string olddir, string newdir)
        {
            try
            {
                var p = ProviderRegistry.For(olddir);

                if (!p.DirectoryExists(olddir) || p.DirectoryExists(newdir))
                {
                    new MessageBox("The source directory does not exist or the target directory already exists.",
                        "Rename Failed").ShowDialog(GetMainWindow());
                    return false;   // don't fall through to MoveDirectory on a collision
                }

                p.MoveDirectory(olddir, newdir);
                return true;
            }
            catch (Exception ex)
            {
                new MessageBox($"Error renaming the directory: {ex.Message}", "Rename Failed").ShowDialog(GetMainWindow());
                return false;
            }
        }

        /// <summary>
        /// Renames a file, returning the error message on failure and <c>null</c> on success.
        /// The report-not-show sibling of <see cref="RenameFile"/> — for batch callers that collect
        /// failures into one summary instead of one modal per item (see <see cref="ApplyRenamePlanAsync"/>).
        /// </summary>
        public static string? TryRenameFile(string oldPath, string newPath)
        {
            try
            {
                var p = ProviderRegistry.For(oldPath);
                if (!p.FileExists(oldPath)) return "source no longer exists";
                if (p.FileExists(newPath)) return $"\"{Path.GetFileName(newPath)}\" already exists";
                p.MoveFile(oldPath, newPath);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// <summary>
        /// Renames a directory, returning the error message on failure and <c>null</c> on success.
        /// See <see cref="TryRenameFile"/>.
        /// </summary>
        public static string? TryRenameDirectory(string oldPath, string newPath)
        {
            try
            {
                var p = ProviderRegistry.For(oldPath);
                if (!p.DirectoryExists(oldPath)) return "source folder no longer exists";
                if (p.DirectoryExists(newPath)) return $"\"{Path.GetFileName(newPath)}\" already exists";
                p.MoveDirectory(oldPath, newPath);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// <summary>
        /// Applies the <see cref="RenameStatus.Change"/> rows of a rename plan, returning a list of
        /// per-item error messages (empty on full success). Runs off the UI thread.
        /// </summary>
        /// <remarks>
        /// Two-phase to be collision-free. A single-pass rename fails on a cascade — <c>1→2, 2→3</c>
        /// hits "2 already exists" — and on a swap — <c>a→b, b→a</c>. So every item is first renamed
        /// to a unique temporary name (phase A), then each temp to its final name (phase B). Because
        /// the plan already guarantees the final names are unique and free (BuildPlan filtered
        /// duplicates and on-disk clashes), phase B cannot collide. A phase-B failure leaves that
        /// item at its temp name and reports it, rather than losing the file.
        /// </remarks>
        public static async Task<List<string>> ApplyRenamePlanAsync(
            string folderPath, IReadOnlyList<RenamePlanRow> plan, CancellationToken ct = default)
            => (await ApplyRenamePlanDetailedAsync(folderPath, plan, ct)).Errors;

        /// <summary>
        /// <see cref="ApplyRenamePlanAsync"/>, also returning which items were renamed (old and new
        /// name), so the rename can be recorded for undo.
        /// </summary>
        public static Task<(List<string> Errors, List<RenameUndo.Item> Renamed)> ApplyRenamePlanDetailedAsync(
            string folderPath, IReadOnlyList<RenamePlanRow> plan, CancellationToken ct = default)
        {
            var changes = plan.Where(r => r.WillRename).ToList();

            return Task.Run(() =>
            {
                var errors = new List<string>();
                var renamed = new List<RenameUndo.Item>();
                if (changes.Count == 0) return (errors, renamed);

                // Inside an archive: one rewrite does every rename at once (so swaps need no
                // temporary names), and either all of them happen or none do.
                if (DirOpusReImagined.FileSystem.Archive.ArchivePath.IsArchiveUri(folderPath))
                {
                    var folder = DirOpusReImagined.FileSystem.Archive.ArchivePath.Parse(folderPath);
                    var edit = new DirOpusReImagined.FileSystem.Archive.ArchiveEdit();
                    foreach (var r in changes)
                        edit.Renames[folder.Join(r.OldName).EntryPath] = folder.Join(r.NewName).EntryPath;
                    try
                    {
                        DirOpusReImagined.FileSystem.Archive.ArchiveEditor.Apply(folder.ArchiveFsPath, edit, null, ct);
                        renamed.AddRange(changes.Select(r => new RenameUndo.Item(r.OldName, r.NewName, r.IsDirectory)));
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { errors.Add(ex.Message); }
                    return (errors, renamed);
                }

                // Phase A: originals -> unique temp names.
                var staged = new List<(string TmpPath, string OldName, string FinalName, bool IsDir)>();
                foreach (var r in changes)
                {
                    ct.ThrowIfCancellationRequested();
                    string oldPath = JoinPanelPath(folderPath, r.OldName);
                    string tmpName = r.OldName + ".dori_tmp_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    string tmpPath = JoinPanelPath(folderPath, tmpName);

                    string? err = r.IsDirectory ? TryRenameDirectory(oldPath, tmpPath) : TryRenameFile(oldPath, tmpPath);
                    if (err != null) { errors.Add($"{r.OldName}: {err}"); continue; }
                    staged.Add((tmpPath, r.OldName, r.NewName, r.IsDirectory));
                }

                // Phase B: temps -> final names.
                foreach (var s in staged)
                {
                    ct.ThrowIfCancellationRequested();
                    string finalPath = JoinPanelPath(folderPath, s.FinalName);
                    string? err = s.IsDir ? TryRenameDirectory(s.TmpPath, finalPath) : TryRenameFile(s.TmpPath, finalPath);
                    if (err != null)
                        errors.Add($"{s.FinalName}: {err} (left as \"{Path.GetFileName(s.TmpPath)}\")");
                    else
                        renamed.Add(new RenameUndo.Item(s.OldName, s.FinalName, s.IsDir));
                }

                return (errors, renamed);
            }, ct);
        }

        /// <summary>
        /// Collapses runs of repeated separators in a path while preserving a leading UNC prefix
        /// (<c>\\SERVER\SHARE</c> or <c>//SERVER/SHARE</c>).
        /// </summary>
        /// <remarks>
        /// A UNC path's leading double separator IS the prefix. Collapsing it turns
        /// <c>\\SERVER\SHARE\FOLDER</c> into <c>\SERVER\SHARE\FOLDER</c>, which Windows resolves
        /// against the process's current drive — so a copy to a network share silently lands in
        /// <c>C:\SERVER\SHARE\FOLDER</c> instead, creating that tree on the way. Keep the first two
        /// characters when they're both separators and only de-duplicate what follows.
        /// </remarks>
        public static string CollapseSeparators(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;

            // A provider URI's "scheme://" is not a doubled separator: collapsing it turned
            // "cloud://remote/x" into "cloud:/remote/x" and "archive:///home/a.zip!/" into
            // "archive:/home/…", which no provider recognises — so copies and moves to and from
            // cloud folders and archives failed. Keep the prefix and tidy only what follows.
            int scheme = path.IndexOf("://", StringComparison.Ordinal);
            if (scheme > 1 && path.Take(scheme).All(char.IsLetter))
                return path[..(scheme + 3)] + CollapseSeparators(path[(scheme + 3)..]);

            int start = IsSeparator(path[0]) && path.Length >= 2 && IsSeparator(path[1]) ? 2 : 0;

            var sb = new System.Text.StringBuilder(path.Length);
            sb.Append(path, 0, start);
            for (int i = start; i < path.Length; i++)
            {
                if (IsSeparator(path[i]) && sb.Length > 0 && IsSeparator(sb[sb.Length - 1])) continue;
                sb.Append(path[i]);
            }
            return sb.ToString();
        }

        private static bool IsSeparator(char c) => c == '\\' || c == '/';

        /// <summary>
        /// Collapses repeated separators in the given path (UNC prefix preserved).
        /// Appends a trailing backslash for Windows OS or a trailing forward slash for Unix/MacOSX OS if necessary.
        /// </summary>
        /// <param name="path">The original path.</param>
        /// <returns>The modified path.</returns>
        public static string MakePathENVSafe(string path)
        {
            string result = CollapseSeparators(path);

            // now for some environmental stuff
            
            if (Environment.OSVersion.Platform == PlatformID.Win32NT && !result.Contains("://"))
            {
                if (!result.EndsWith(@"\"))
                {
                    result += @"\";

                }
            }
            else // Unix and macOS, and cloud://, sftp:// and archive:// paths everywhere
            {
                if (!result.EndsWith(@"/"))
                {
                    result += @"/";

                }
                
            }

            return result;

        }

        /// <summary>
        /// Returns the file name without the extension from the specified path.
        /// </summary>
        /// <param name="path">The path to the file.</param>
        /// <returns>The file name without the extension.</returns>
        public static string FileNameMinusExtension(string path)
        {
            string result = Path.GetFileNameWithoutExtension(path);

            return result;
        }

        /// <summary>
        /// Gets the extension of a file name from the provided path.
        /// </summary>
        /// <param name="path">The path of the file.</param>
        /// <returns>The extension of the file name.</returns>
        public static string FilenameExtension(string path)
        {
            string result = Path.GetExtension(path);

            return result;
        }

        /// <summary>
        /// Populates a file panel with the directories and files from a specified path.
        /// </summary>
        /// <param name="ThePanel">The file panel to populate.</param>
        /// <param name="PATHNAME">The path name of the directory to populate from.</param>
        /// <param name="ShowHidden">A boolean value indicating whether to show hidden files.</param>
        /// <param name="SortByName">A boolean value indicating the results get sorted by Name</param>
        public static void PopulateFilePanel(TaiDataGrid ThePanel, string PATHNAME, bool ShowHidden, SortSpec Sort)
        {
            //LPgrid.PopulateGrid(PATHNAME);

            //var Directories = System.IO.Directory.EnumerateDirectories(PATHNAME);

            // using linq to sort the directories by name alphabetically

            if (PATHNAME == null || PATHNAME == "")
            {
                return;
            }


            var provider = ProviderRegistry.For(PATHNAME);

            // A flat listing can be large, so it is built off the UI thread like a cloud one.
            if (provider.IsRemote || IsFlat(ThePanel, PATHNAME))
            {
                PopulateFilePanelAsync(ThePanel, PATHNAME, ShowHidden, Sort, provider);
                return;
            }

            try
            {
                ThePanel.SuspendRendering = true;
                ThePanel.Items.Clear();
                ThePanel.Items = BuildFileList(provider, PATHNAME, ShowHidden, Sort).OfType<object>().ToList();
            }
            catch (Exception e)
            {
                MessageBox MB = new MessageBox(e.Message, "Error");
                MB.ShowDialog(GetMainWindow());
            }

            ThePanel.SuspendRendering = false;
            PanelPopulated?.Invoke(ThePanel);
        }

        private static async void PopulateFilePanelAsync(
            TaiDataGrid ThePanel, string PATHNAME, bool ShowHidden, SortSpec Sort, IFileProvider provider)
        {
            // A server (sftp://) may need its password first: ask for it here, before listing, so every
            // way of opening one (the cloud button, a typed path, a tab, a bookmark, Back) logs in the same way.
            string? server = CloudPath.IsServerUri(PATHNAME) ? CloudPath.Parse(PATHNAME).Remote : null;

            // A cloud remote's first listing after launch can take ~20s while rclone spins up the
            // backend and refreshes its OAuth token; say so, so the panel doesn't look frozen.
            bool flat = IsFlat(ThePanel, PATHNAME);
            var loadingText = server is not null ? $"Connecting to {server}…"
                : provider.IsRemote ? "Loading… (first cloud access can take ~20s)"
                : flat ? "Listing every file below this folder…" : "Loading…";
            ThePanel.SuspendRendering = true;
            ThePanel.Items = new List<object>
            {
                new AFileEntry(loadingText, 0, true, 0, 0, ""),
            };
            ThePanel.SuspendRendering = false;

            if (server is not null)
            {
                bool loggedIn;
                try { loggedIn = await ServerLogin.EnsureAsync(GetMainWindow, server); }
                catch (Exception ex)
                {
                    loggedIn = false;
                    await new MessageBox(ServerSessions.Explain(ex), "Server").ShowDialog(GetMainWindow());
                }
                if (!loggedIn)
                {
                    ThePanel.SuspendRendering = true;
                    ThePanel.Items = new List<object>();
                    ThePanel.SuspendRendering = false;
                    PanelPopulated?.Invoke(ThePanel);
                    return;
                }
            }

            await Task.Run(() =>
            {
                List<AFileEntry>? list = null;
                Exception? error = null;
                bool truncated = false;
                try
                {
                    if (flat) (list, truncated) = BuildFlatList(provider, PATHNAME, ShowHidden, Sort, FlatViewLimit);
                    else list = BuildFileList(provider, PATHNAME, ShowHidden, Sort);
                }
                catch (Exception ex) { error = ex; }

                Dispatcher.UIThread.Post(() =>
                {
                    ThePanel.SuspendRendering = true;
                    if (error is not null)
                    {
                        ThePanel.Items = new List<object>();
                        string message = error.Message;
                        if (server is not null)
                        {
                            message = ServerSessions.Explain(error);
                            if (ServerSessions.IsLoginFailure(error))
                            {
                                // The password stopped working (changed, or the account locked): forget it,
                                // so opening the server again asks afresh.
                                ServerSessions.Forget(server);
                                message += "\n\nOpen the server again to log in.";
                            }
                        }
                        new MessageBox(message, "Error").ShowDialog(GetMainWindow());
                    }
                    else
                    {
                        ThePanel.Items = list!.OfType<object>().ToList();
                    }
                    ThePanel.FlatTruncated = truncated;
                    ThePanel.SuspendRendering = false;
                    PanelPopulated?.Invoke(ThePanel);
                });
            });
        }

        /// <summary>A flat listing stops after this many files, to keep a mistaken flat view of a whole drive usable.</summary>
        public const int FlatViewLimit = 100_000;

        /// <summary>
        /// True when <paramref name="panel"/> should show <paramref name="path"/> flat. Listing any
        /// other folder turns flat view off, so it never follows the panel somewhere unexpected.
        /// </summary>
        private static bool IsFlat(TaiDataGrid panel, string path)
        {
            if (panel.FlatRoot == null) return false;
            if (string.Equals(panel.FlatRoot.TrimEnd('/', '\\'), path.TrimEnd('/', '\\'),
                              OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase))
                return true;
            panel.FlatRoot = null;
            panel.FlatTruncated = false;
            return false;
        }

        /// <summary>
        /// Every file below <paramref name="root"/>, each named by its path relative to it. Linked
        /// folders are never walked into (a link back to a parent would never end), nor hidden ones
        /// unless hidden files are shown. Folders that can't be read are skipped. Stops at
        /// <paramref name="limit"/> files.
        /// </summary>
        internal static (List<FileEntry> Files, bool Truncated) CollectFlat(IFileProvider provider, string root, bool showHidden, int limit)
        {
            char sep = provider is LocalFileProvider ? Path.DirectorySeparatorChar : '/';
            var files = new List<FileEntry>();
            var pending = new Stack<(string Dir, string Prefix)>();
            pending.Push((root, ""));
            while (pending.Count > 0)
            {
                var (dir, prefix) = pending.Pop();
                List<FileEntry> subdirs, here;
                try
                {
                    here = provider.EnumerateFiles(dir).ToList();
                    subdirs = provider.EnumerateDirectories(dir).ToList();
                }
                catch { continue; }

                foreach (var f in here)
                {
                    if (!showHidden && f.Flags.HasFlag(FileEntryFlags.Hidden)) continue;
                    if (files.Count >= limit) return (files, true);
                    files.Add(f with { Name = prefix + f.Name });
                }
                // Pushed in reverse so folders are walked in name order.
                foreach (var d in subdirs.OrderByDescending(d => d.Name, NameComparer))
                {
                    if (d.IsLink || d.Flags.HasFlag(FileEntryFlags.System)) continue;
                    if (!showHidden && d.Flags.HasFlag(FileEntryFlags.Hidden)) continue;
                    pending.Push((d.Path, prefix + d.Name + sep));
                }
            }
            return (files, false);
        }

        private static (List<AFileEntry>, bool) BuildFlatList(IFileProvider provider, string root, bool showHidden, SortSpec sort, int limit)
        {
            var (files, truncated) = CollectFlat(provider, root, showHidden, limit);
            var result = new List<AFileEntry>(files.Count);
            foreach (var entry in SortFiles(files, sort))
            {
                string ft = entry.LastModified.ToShortDateString() + " " + entry.LastModified.ToShortTimeString();
                result.Add(new AFileEntry(entry.Name, entry.Size, false, entry.AttributeString, ft) { LinkTarget = entry.LinkTarget });
            }
            return (result, truncated);
        }

        private static List<AFileEntry> BuildFileList(IFileProvider provider, string PATHNAME, bool ShowHidden, SortSpec Sort)
            => BuildFileListCore(provider, PATHNAME, ShowHidden, Sort);

        private static List<AFileEntry> BuildFileListCore(IFileProvider provider, string PATHNAME, bool ShowHidden)
            => BuildFileListCore(provider, PATHNAME, ShowHidden, SortSpec.Default);

        /// <summary>How names are ordered in listings: naturally ("file2" before "file10") unless that option is off.</summary>
        internal static IComparer<string> NameComparer
            => AppOptions.NaturalSort ? NaturalComparer.Instance : StringComparer.OrdinalIgnoreCase;

        private static string Extension(string name)
        {
            int dot = name.LastIndexOf('.');
            return dot > 0 ? name.Substring(dot + 1).ToLowerInvariant() : "";
        }

        // Sorts files on the RAW FileEntry fields (typed Size/LastModified/Name) so numbers and dates
        // order correctly — AFileEntry stores display strings, which would sort as text.
        private static IEnumerable<FileEntry> SortFiles(IEnumerable<FileEntry> files, SortSpec sort) => sort.Key switch
        {
            SortKey.Size => sort.Ascending ? files.OrderBy(e => e.Size) : files.OrderByDescending(e => e.Size),
            SortKey.Date => sort.Ascending ? files.OrderBy(e => e.LastModified) : files.OrderByDescending(e => e.LastModified),
            SortKey.Type => sort.Ascending
                ? files.OrderBy(e => Extension(e.Name)).ThenBy(e => e.Name, NameComparer)
                : files.OrderByDescending(e => Extension(e.Name)).ThenBy(e => e.Name, NameComparer),
            _            => sort.Ascending ? files.OrderBy(e => e.Name, NameComparer) : files.OrderByDescending(e => e.Name, NameComparer),
        };

        // Folders always come first, sorted alphabetically; files follow, ordered by the panel's
        // SortSpec (name / size / date / type, ascending or descending).
        private static List<AFileEntry> BuildFileListCore(IFileProvider provider, string PATHNAME, bool ShowHidden, SortSpec sort)
        {
            var directoryEntries = provider.EnumerateDirectories(PATHNAME)
                .OrderBy(e => e.Name, NameComparer)
                .ToList();

            var fileEntries = SortFiles(provider.EnumerateFiles(PATHNAME), sort).ToList();

            var result = new List<AFileEntry>();

            foreach (var entry in directoryEntries)
            {
                try
                {
                    if (entry.Flags.HasFlag(FileEntryFlags.System)) continue;
                    if (!ShowHidden && entry.Flags.HasFlag(FileEntryFlags.Hidden)) continue;

                    int ds = 0, fs = 0;
                    long dirSize = 0;
                    if (!provider.IsRemote)
                    {
                        try
                        {
                            ds = provider.EnumerateDirectories(entry.Path).Count();
                            fs = provider.EnumerateFiles(entry.Path).Count();
                            dirSize = provider.GetDirectorySize(entry.Path, recursive: false);
                        }
                        catch { }
                    }

                    result.Add(new AFileEntry(entry.Name, dirSize, true, ds, fs, entry.AttributeString) { LinkTarget = entry.LinkTarget });
                }
                catch
                {
                    try { result.Add(new AFileEntry(entry.Name, 0, true, 0, 0, "")); }
                    catch { }
                }
            }

            foreach (var entry in fileEntries)
            {
                try
                {
                    if (!ShowHidden && entry.Flags.HasFlag(FileEntryFlags.Hidden)) continue;
                    string ft = entry.LastModified.ToShortDateString() + " " + entry.LastModified.ToShortTimeString();
                    result.Add(new AFileEntry(entry.Name, entry.Size, false, entry.AttributeString, ft) { LinkTarget = entry.LinkTarget });
                }
                catch { }
            }

            return result;
        }

/// <summary>
        /// Populates a file panel with the directories and files from a specified path.
        /// </summary>
        /// <param name="ThePanel">The file panel to populate.</param>
        /// <param name="PATHNAME">The path name of the directory to populate from.</param>
        /// <param name="ShowHidden">A boolean value indicating whether to show hidden files.</param>
        public static void PopulateFilePanel(TaiDataGrid ThePanel, string PATHNAME, bool ShowHidden)
        {
            //LPgrid.PopulateGrid(PATHNAME);

            //var Directories = System.IO.Directory.EnumerateDirectories(PATHNAME);

            // using linq to sort the directories by name alphabetically
            
            if (PATHNAME == null || PATHNAME == "")
            {
                return;
            }
            
            
            var provider = ProviderRegistry.For(PATHNAME);

            if (IsFlat(ThePanel, PATHNAME))
            {
                PopulateFilePanel(ThePanel, PATHNAME, ShowHidden, SortSpec.Default);
                return;
            }

            if (provider.IsRemote)
            {
                PopulateFilePanelAsync2(ThePanel, PATHNAME, ShowHidden, provider);
                return;
            }

            try
            {
                ThePanel.SuspendRendering = true;
                ThePanel.Items.Clear();
                ThePanel.Items = BuildFileListCore(provider, PATHNAME, ShowHidden).OfType<object>().ToList();
            }
            catch (Exception e)
            {
                MessageBox MB = new MessageBox(e.Message, "Error");
                MB.ShowDialog(GetMainWindow());
            }

            ThePanel.SuspendRendering = false;
            PanelPopulated?.Invoke(ThePanel);
        }

        private static void PopulateFilePanelAsync2(
            TaiDataGrid ThePanel, string PATHNAME, bool ShowHidden, IFileProvider provider)
            => PopulateFilePanelAsync(ThePanel, PATHNAME, ShowHidden, SortSpec.Default, provider);

        /// <summary>
        /// Deletes a folder and its contents.
        /// </summary>
        /// <param name="rootPath">The root path of the folder to delete.</param>
        public static void DeleteFolder(string rootPath) => TryDeleteFolder(rootPath, useTrash: false);

        /// <summary>
        /// Deletes a folder, returning the error message on failure and <c>null</c> on success.
        /// </summary>
        /// <remarks>
        /// Returns the error instead of showing it: these run in a loop over a whole selection, and
        /// putting a fire-and-forget <c>ShowDialog</c> in the catch stacked up one unawaited modal
        /// per failed item on top of an already-modal dialog — which froze the app and then took the
        /// process down with no visible error. Callers batch the failures into one message.
        /// </remarks>
        public static string? TryDeleteFolder(string rootPath, bool useTrash) => TryDeleteFolder(rootPath, useTrash, out _);

        /// <summary>As above; <paramref name="trashed"/> says where the folder went when it went to the trash.</summary>
        public static string? TryDeleteFolder(string rootPath, bool useTrash, out TrashedItem? trashed)
        {
            trashed = null;
            try
            {
                var p = ProviderRegistry.For(rootPath);
                if (p.DirectoryExists(rootPath))
                {
                    if (CanTrash(p, rootPath, useTrash))
                        trashed = TrashService.Trash(rootPath);
                    else
                        p.DeleteDirectory(rootPath, recursive: true);
                }
                return null;
            }
            catch (Exception e)
            {
                return e.Message;
            }
        }

        /// <summary>
        /// This method deletes a file at the specified root path.
        /// </summary>
        /// <param name="rootPath">The root path of the file to be deleted.</param>
        public static void DeleteFile(string rootPath) => TryDeleteFile(rootPath, useTrash: false);

        /// <summary>
        /// Deletes a file, returning the error message on failure and <c>null</c> on success.
        /// See <see cref="TryDeleteFolder"/> for why this reports rather than shows.
        /// </summary>
        public static string? TryDeleteFile(string rootPath, bool useTrash) => TryDeleteFile(rootPath, useTrash, out _);

        /// <summary>As above; <paramref name="trashed"/> says where the file went when it went to the trash.</summary>
        public static string? TryDeleteFile(string rootPath, bool useTrash, out TrashedItem? trashed)
        {
            trashed = null;
            try
            {
                var p = ProviderRegistry.For(rootPath);
                if (p.FileExists(rootPath))
                {
                    if (CanTrash(p, rootPath, useTrash))
                        trashed = TrashService.Trash(rootPath);
                    else
                        p.DeleteFile(rootPath);
                }
                return null;
            }
            catch (Exception e)
            {
                return e.Message;
            }
        }

        // Trash applies only to local files — cloud has no recycle bin and archives are read-only.
        /// <summary>
        /// Whether this delete should go to the OS trash. Also false where the OS has no trash for
        /// the location (network shares) — a last-resort guard so a missed check upstream degrades
        /// to a permanent delete instead of hanging on a doomed shell call.
        /// </summary>
        private static bool CanTrash(IFileProvider provider, string path, bool useTrash)
            => useTrash && !provider.IsRemote
               && !DirOpusReImagined.FileSystem.Archive.ArchivePath.IsArchiveUri(path)
               && TrashService.IsSupported(path);

        /// <summary>
        /// Joins a child name onto a panel path, honoring the archive/cloud URI schemes and the
        /// platform separator. <see cref="Path.Combine"/> is wrong for the URI schemes — on Windows
        /// it would splice a backslash into a <c>cloud://</c> path.
        /// </summary>
        public static string JoinPanelPath(string parent, string childName)
        {
            if (DirOpusReImagined.FileSystem.Archive.ArchivePath.IsArchiveUri(parent))
                return DirOpusReImagined.FileSystem.Archive.ArchivePath.Parse(parent).Join(childName).FullUri;

            if (DirOpusReImagined.FileSystem.Rclone.CloudPath.IsCloudUri(parent))
                return DirOpusReImagined.FileSystem.Rclone.CloudPath.Parse(parent).Join(childName).FullUri;

            var sep = Environment.OSVersion.Platform == PlatformID.Win32NT ? "\\" : "/";
            return parent.EndsWith(sep) ? parent + childName : parent + sep + childName;
        }
    }
}
