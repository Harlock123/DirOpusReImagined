# DirOpusReImagined

This is **DirOpusReImagined** - a modern cross-platform file manager inspired by the classic Amiga Directory Opus 4.12.

![DirOpusReImagined main window (Solarized Light theme)](ScreenShots/DORI_Main_Screen_Solorized_light.png)

<sub>The two-panel main window (Solarized Light theme). More screenshots — themes, dialogs, cloud setup — in the [Screenshots](#screenshots) section below.</sub>

📖 **User guide:** [PDF](docs/manual/DORI-User-Guide.pdf) · [Word](docs/manual/DORI-User-Guide.docx), with pictures, from the two panels to Linux servers and the cloud. It is also in every download (`DORI-User-Guide.pdf`, beside the program) and attached to every release as
[DORI-User-Guide.pdf](https://github.com/Harlock123/DirOpusReImagined/releases/latest/download/DORI-User-Guide.pdf).

## What It Does

It's a **dual-panel file manager** built with .NET 10 and Avalonia that runs on Windows, macOS, and Linux. Think of it as a professional-grade file browser with two independent panels side-by-side for efficient file management.

## Install

Download the zip for your system from the [latest release](https://github.com/Harlock123/DirOpusReImagined/releases/latest). Each has one self-contained program (no .NET to install), with its icon built in, and the user guide.

- **Windows** (`win-x64`, `win-arm64`, `win-x86`): unzip and run `DirOpusReImagined.exe`. `Configuration.xml` and the `Assets` folder beside it belong with it; the config is yours to edit.
- **macOS** (`osx-arm64` for Apple silicon, `osx-x64` for Intel): unzip and open `DirOpusReImagined.app` (drag it to Applications if you like). It isn't signed with an Apple developer ID, so the first time macOS won't open it: choose **Done**, then open **System Settings › Privacy & Security**, scroll down to the note about DirOpusReImagined and click **Open Anyway** (and again, with your password). After that it opens like any other app. If macOS says instead that the app "is damaged and can't be opened", it isn't: in Terminal, in the folder the app is in, clear the download mark once:
  ```bash
  xattr -dr com.apple.quarantine DirOpusReImagined.app
  ```
  The app keeps nothing inside itself: its first start copies the default `Configuration.xml` and `BOOKMARKS.MD` to `~/Library/Application Support/dori/`, where you edit them. (Coming from a version before 0.3.0, which ran from a plain folder? Copy your old `Configuration.xml` and `BOOKMARKS.MD` there, or use **Settings → Import**.)
- **Linux** (`linux-x64`, `linux-arm64`): unzip and run `./DirOpusReImagined`. To put DORI in the app launcher with its icon, run `./DirOpusReImagined install-desktop` once (run it again if you move the program; `uninstall-desktop` takes it out). Right-click → **File Tools → Open Folders in DORI from Other Programs…** does the same and can also make DORI the default for folders.

`DirOpusReImagined --version` prints the version and exits.

## Key Features

### Dual-Panel File Browsing
- Two independent file panels displayed side-by-side for efficient file management
- Each panel has its own path bar, back button, and drive selector
- Double-click a folder to navigate into it; use the back button to go up a level
- Swap panel contents or clone one panel's path to the other with dedicated buttons

### Folder Tabs
- Each panel has its own row of **folder tabs** — open several folders per side and switch between them with a click
- **＋** opens a new tab cloning the current folder; each tab keeps its own path, back-history, sort, and filter
- Close a tab with its **×** or a **middle-click** (the last tab can't be closed); keyboard: **Ctrl/Cmd+T** new, **Ctrl/Cmd+W** close, **Ctrl/Cmd+Tab** / **Ctrl/Cmd+PageUp/Down** to cycle
- Open tabs are **remembered across restarts** (saved to `Configuration.xml`); paths that no longer exist are dropped on load

### File Operations
- **Copy** files and folders between panels
- **Move** files and folders between panels
- **Delete** files and folders with a confirmation dialog — deletes go to the **OS trash / recycle bin** by default (recoverable), with a per-delete toggle for permanent deletion (local files only)
- **Rename** files and folders with a pattern-based rename interface for batch operations. Besides `%NAME%` and `%ORD%`, names can be built from the file's details: `%EXT%`, `%FOLDER%` (the folder's name), `%DATE%` (when it last changed), `%TAKEN%` (when a photo was taken, from its EXIF details, or the file's date when it has none), and music and video tags — `%ARTIST%`, `%ALBUM%`, `%TITLE%`, `%TRACK%` (two digits), `%YEAR%`, `%GENRE%`. Dates take a format after a colon: `%TAKEN:yyyy-MM-dd_HHmm%`. Characters names can't hold (`AC/DC`, `12:30`) become `-` and `_`, and the preview shows every result before anything is renamed
- Copies, moves and deletes run **in the background**, one at a time, in a **File Operations** window with progress, speed and time remaining:
  - **Pause** (⏸) and **resume** (▶) any operation, or **Pause all / Resume all**. A running copy stops within a second, partway through a file, and holds its place; cloud transfers stop after the current file. A paused operation that hasn't started yet lets the ones behind it go first. Speed and time remaining ignore paused time
  - **Retry** (↻) a failed or cancelled operation, or **Retry all**: it runs **only the items that didn't finish**, so a move that failed halfway completes instead of failing on the items it already moved, and a copy doesn't start again from scratch. The panels refresh afterwards, and a retried move can still be undone
  - **Large copies carry on where they stopped.** A file being copied on this computer is written as `name.dori-part` and only gets its real name once complete, so a half-copied file never sits under the real name (and an overwritten file keeps its old contents until the new copy is whole). If a copy is cancelled or fails after 4 MB, the part is kept, and **Retry** — or copying the same file to the same place again, even after a crash — continues from where it stopped, once it has checked the part still matches the start of the source
- **Copy, cut and paste with other file managers.** **Ctrl/Cmd+C** (or right-click → **Copy**) puts the selected files on the system clipboard, **Ctrl/Cmd+X** cuts them, and **Ctrl/Cmd+V** pastes into the panel's folder, through the usual queue with its skip / overwrite / keep-both questions and undo. Files copied in Explorer, Finder, Files (Nautilus), Dolphin and others paste into DORI, and files copied in DORI paste in Explorer, Finder and GNOME-style file managers (Files, Nemo, Thunar, Caja); cut files are moved, and paste once. On Linux, KDE apps such as Dolphin don't yet see files copied in DORI: the toolkit DORI uses (Avalonia 11.3) sends that file list empty or cut short, so DORI leaves it out rather than have only some files pasted. Full paths copied as text paste too. Files inside archives or in the cloud can't go on the clipboard (other programs can't open them); copy them to the other panel instead
- **Speed limit and Start Later** (in the File Operations window): type a limit such as `10 MB` (a second) and copies keep under it — copies on this computer, and cloud transfers through rclone. **Start later…** holds the operations that haven't started until a time such as `02:00` (one already running carries on); **Start now** lets them go. The limit is remembered
- **Verify copies** (under File operations in **Edit Buttons…**, off by default) reads each copied file back and compares it with the original (SHA-256), failing the copy if they differ. It covers copies on this computer and copies into and out of archives; cloud copies are checked by rclone itself, which compares hashes where the storage offers them
- **Create folders** in either panel
- **Create archives** from the selection with the **zip** buttons, as **.zip**, **.tar.gz**, **.tar**, **.tar.zst** (Zstandard: fast, and smaller than gzip), **.tar.xz** (smallest; made by the `xz` program, when installed) or **.7z** (made by 7-Zip's command-line program `7z`/`7zz`/`7za`, when installed):
  - folders go in with everything inside them, including hidden files and empty folders; Unix permissions such as the execute bit are kept
  - choose the compression (normal, smallest, fastest or none); the name is suggested from the selection
  - a progress bar shows the current file, and **Cancel** stops it without leaving a half-written archive behind
  - an existing file is never overwritten — the new archive is numbered instead (`photos_1.zip`)
  - **protect a .zip with a password** (AES-256, the WinZip format 7-Zip, WinZip, Keka and The Unarchiver open; Windows Explorer's built-in zip support can't). The files' contents are encrypted; as in any zip, their names and sizes can still be seen
  - **protect a .7z with a password**, which also hides the file names. The password is handed to 7-Zip on its command line, so other programs running as you could see it while the archive is made
  - works from cloud folders and from inside other archives, and can save into a cloud folder; items that can't be read are listed at the end rather than stopping the whole archive
- **Drag and drop** selected items between panels (or onto a folder row); Copy by default, hold **Shift** to Move
- **Drag and drop with other programs**: drop files from a file manager, the desktop or an e-mail onto a panel (or a folder row) to copy them in — **Shift** moves — through the usual queue, conflict questions and undo. Files dragged out of a panel carry the system's file list too, so programs that accept dropped files can take them (files on this computer only; on Linux the toolkit may not pass a drag on to other programs)
- **Double-click any file to open it with the system default application** — executables run, images open in the image viewer, media plays, documents open in their editor. Windows uses the shell, macOS Launch Services, Linux the desktop's MIME associations

### Symbolic Links
- Links are marked **LNK** in the Attributes column, and hovering one shows where it points; **broken links** are listed too, so they can be deleted or fixed
- Right-click → **Go to Link Target** follows the link under the cursor: a folder link opens that folder, a file link opens the file's folder with the cursor on it
- Right-click → **Make Link in Other Panel** creates links in the other panel's folder pointing to the selected files and folders (a taken name gets a number). On Windows this needs Developer Mode or administrator rights
- **Copying** a link between local folders copies the link itself, keeping a relative target relative (like `cp -a`); copying to cloud storage copies what a selected link points to. **Moving** or **deleting** a link moves or deletes just the link, never what it points to
- **Linked folders are never walked into** by folder sizes, search, checksums, compare and sync, archiving, or copies of a whole folder — so a link back to a parent folder can't make them run forever
- Moving a folder to a different drive now works on Linux and macOS (it is copied across and then removed, since a rename can't cross drives)

### Set Dates & Permissions
- Right-click → **Set Dates & Permissions…** changes every selected file and folder at once
- **Modified date and time** — type one (`2026-11-15 14:30`) or press **Now**
- **Permissions** (Linux, macOS) in `chmod`'s notation: octal (`644`, `755`) or symbolic (`u+x`, `go-w`, `a=r`, `u=rwX,go=`), where `X` adds execute only to folders and to files someone can already run. A preview shows what it does to the first item (`rw-r--r-- → rwxr--r--`)
- **Read-only** (Windows): make read-only, make writable, or leave as it is
- **Also everything inside the selected folders**, never following linked folders
- Items that can't be changed are listed; the rest are still changed. Local files only

### Checksums
- Right-click → **Checksums…** hashes the selected files, and every file inside selected folders, with **MD5, SHA-1, SHA-256** (default) or **SHA-512**, with a progress bar and Cancel
- **Compare with** — paste the hash a download page gave you, in any case, with or without spaces or colons, even with a "SHA256:" label; the matching file is ticked, or you're told nothing matches (or that the hash is from a different algorithm)
- **Save checksum file** writes `report.pdf.sha256` for one file or `SHA256SUMS` for several, in the standard format, so `sha256sum -c` (or `md5sum -c`, and so on) can check it too; **Copy** puts the same text on the clipboard
- **Verify** — run Checksums on a checksum file (`.md5`, `.sha1`, `.sha256`, `.sha512`, `SHA256SUMS`, `MD5SUMS`…) and every file it lists is checked: **OK**, **changed** (with the expected and actual hash), **missing** or unreadable. Files written by the coreutils tools, including BSD-style `SHA256 (file) = …` lines, are understood
- Works for local files and files inside archives; cloud files are downloaded to be hashed

### Undo Renames, Moves & Deletes
- **Ctrl/Cmd+Z** in a panel (or right-click → **Undo …**, which names what it will undo) reverses the last rename, move or delete; press it again to step further back, up to the last 50
- **Renames** — single or batch — get their old names back straight away, including swaps and chains (`a→b, b→a`)
- **Moves** (buttons, F6 or drag with Shift) ask first, then move the items back to their original folder as a normal queued transfer with progress; a move that failed or was cancelled partway can still be undone for the items that did move
- Undo checks the disk first and **never overwrites**: an item that has since been moved or deleted, or whose old name or place is now taken by something new, is left alone and listed
- Items that replaced (or merged into) something at the destination aren't undoable, since what they replaced can't be brought back
- **Deletes to the trash** come back out of it, to where they were. DORI notes where each item went in the trash (the trash folders on Linux, including those on other drives; the Recycle Bin on Windows; Finder's Trash on macOS), so Undo works even with several deleted items of the same name. A permanent delete can't be undone, and an item no longer in the trash (the trash was emptied) is listed
- Copies aren't covered

### Directory Compare & Sync
- **Compare panels** — a **Cmp** button color-codes the two panels against each other: green = only on this side, blue = newer, gray = older, khaki = same time but different size, coral = couldn't be read (permissions)
- Comparison is **recursive** — a folder that looks identical at the top level but differs deep inside is still flagged; click **Cmp** again (or navigate) to clear
- **Content (hash) compare** — right-click **Cmp** to compare by MD5 hash instead of size + timestamp, catching files edited and re-saved at the same size and time
- **One-way sync / mirror** — **Sync→** and **Sync←** bring the destination up to date with the source, copying only new, newer, and changed items and never overwriting a newer destination file; an opt-in **mirror** mode also deletes items that exist only in the destination
- **Two-way "newer wins" sync** — the **⇄** button merges both panels in both directions, copying each file's newer version to whichever side is older or missing; nothing is deleted and same-time/different-content files are left as conflicts
- Sync is **recursive and file-level**, reuses the transfer progress dialog (current file, speed, ETA, cancel), and works for local, cloud, and cross-provider paths
- Right-click either **Sync** button (or **⇄**) for a content (hash) variant; long compares run behind a modal dialog with a live "current folder" line and a **Cancel** button

### Find Duplicate Files
- Right-click → **Find Duplicates…** finds files with **identical contents** in the panel's folder and everything below it, and optionally the other panel's folder too
- Cheap checks first: only files of the same size can match, then only those whose first 64 KB match, and only those are read in full (SHA-256) — so a large folder is searched quickly. Empty files and linked folders are left out
- Results are grouped, the most space-wasting first, with a summary of how much deleting the extra copies would free
- **Mark all but the Oldest / Newest / Shortest path** in each group (or tick copies by hand), then **Delete marked…** — to the trash when it's available, so **Ctrl/Cmd+Z** puts them back; it warns if every copy of something is marked
- Double-click a file to show it in the panel. Works in local folders and archives (not cloud storage, which would mean downloading every file)

### Compare Two Files
- Right-click → **Compare Files…** shows two files **side by side** with the differences coloured: changed lines amber, removed lines red, added lines green
- It compares **two files selected in one panel**, or else **one file from each panel** (the first selected, or the one under the cursor); the left panel's file stays on the left
- **Next / Previous change** jump between the differences, **Swap sides** flips them, and **Ignore whitespace** treats lines that differ only in spaces and tabs as the same
- Lines are matched with the same method as `diff` (Myers), so the fewest possible lines are marked as different, and a 200,000-line file with a few changes compares in well under a second
- Files that aren't text (or are over 32 MB) are compared byte by byte instead: identical, or the offset of the first difference
- Works for local files, files inside archives and cloud files

### Disk Usage
- Right-click → **Disk Usage…** measures everything under the panel's folder (or the one folder selected) and lists what is inside it **largest first**, each with a bar, its size, its share and how many files it holds
- **Double-click** a folder (or **Enter**, or **Open Folder**) to see what takes its space; **↑ Up** or **Backspace** goes back. **Show in Panel** goes to the item in the panel, ready to delete, move or compress
- Measured in the background with a running file count and **Stop**; **Measure Again** after a clean-up. Linked folders count as nothing and are never walked into; folders that couldn't be read are noted. Local folders only

### Labels & Tags
- Right-click → **Label** gives the selected files and folders a **colour** (red, orange, yellow, green, blue, purple or grey), which tints their rows in the list and thumbnail views; **No Colour** removes it
- **Label → Tags…** gives them **tags** ("work", "invoices 2026"), separated by commas; the box shows the tags already in use
- A **Tags** column shows the colour and tags (`Green · work`). Like the Git column, it only appears while something in the folder has a label, and can be hidden from the header's right-click menu
- **Filter by label**: type `tag:work` (or `tag:red`) in a panel's filter box, alone or with other patterns (`tag:work;*.pdf`), and save it as a saved filter like any other
- Labels follow their files when DORI renames or moves them, and back again when that is undone. They're kept in `Labels.xml` beside `Configuration.xml`, for files and folders on this computer
- **Labels on the files themselves** (Linux and macOS): labels are also written onto the files, so other programs see them and DORI sees theirs — **Finder tags** on macOS (DORI's colours are Finder's colours), and the `user.xdg.tags` attribute on Linux that **Dolphin** uses (a colour is written as a tag of its name). Tags set in those programs show in DORI. **Label → Keep Labels on the Files Too** turns it off or on, and offers to copy the labels DORI already has onto their files. Drives that keep no such attributes (FAT USB sticks, some network shares) keep their labels in DORI only. Windows has no tags for every kind of file, so labels stay in DORI there

### Git Status Column
- Inside a **git work tree**, a **Git** column shows each file's state: **Modified**, **Staged**, **Added**, **Renamed**, **Untracked**, **Ignored** or **Conflict**. A folder shows the most important state of anything inside it, so a folder holding a change says Modified
- Asked of `git` in the background each time the folder is listed (and when it refreshes), so the panel never waits for it. Outside a repository, or when git isn't installed, the column simply isn't there. Works in flat view too

### Image Tools
- Right-click → **File Tools → Image Tools…** works on the selected pictures (JPEG, PNG, WebP, GIF, BMP, ICO):
  - **shrink to fit** a width and/or height (never enlarged, shape kept)
  - **save as** JPEG, PNG or WebP (or the same format), with a quality setting
  - **turn** 90° right, 180° or 90° left, and **stand sideways photos upright** for good, from their EXIF orientation
- New files are written — beside the originals with something added to the name (`photo_edited.jpg`), or into the other panel's folder — and an existing file is never replaced. The originals are never changed. Photo details (EXIF) aren't copied into the new files

### Split & Join Files
- Right-click → **File Tools → Split File…** cuts one file into pieces of the size you give (`100 MB`, `4 GB`, `650M`), named `name.001`, `name.002`… (as 7-Zip and HJSplit name them), plus `name.sha256` holding the whole file's checksum
- **File Tools → Join Pieces** on any piece puts them back together, and checks the result against the `.sha256` file when it's there — a damaged or missing piece is reported
- The pieces (or the joined file) go into the other panel's folder, or beside the original when the other panel isn't on this computer. Both run in the File Operations window with progress, pause and cancel, and never overwrite

### Folder Sizes
- **Ctrl/Cmd+Shift+S** (or right-click → **Calculate Folder Sizes**) measures the selected folders, or the one under the cursor, with everything inside them; with no folder picked it measures them all. **Calculate All Folder Sizes** always measures every folder
- The sizes stay while the panel shows that folder, refreshes included, so **sorting by Size orders the folders too** (largest first, unmeasured ones last), and the status bar's selection total counts selected folders. Linked folders are never walked into

### Export Listing
- Right-click → **File Tools → Export Listing…** saves the panel's rows as **CSV** (for spreadsheets), **tab-separated values**, **plain text** in lined-up columns, or a **web page**, chosen by the file type in the save dialog
- It has the columns the panel shows, plus the exact size in bytes and the full path. With several rows selected only those are written; otherwise everything the panel shows — so a filtered panel, or a flat view of a whole tree, exports just as you see it

### Folder Rules
- Right-click → **File Tools → Folder Rules…** sets up rules that tidy a folder: for files whose names match (`*.pdf;*.docx`, some text, or `tag:work`) and, if you like, that are **older than** a number of days, **move** them to a folder, **copy** them there, move them to the **trash**, give them a **colour label** or **add a tag**
- A **watching** rule runs by itself while DORI is open: a few seconds after files arrive in its folder, and once an hour for its age test. Files still downloading or being written (`.part`, `.crdownload`, files changed in the last few seconds) are left until they're finished
- **Run Now…** shows which files a rule takes before doing it. A move never replaces a file (the newcomer is numbered: `report (2).pdf`), a copy whose same-size twin is already there is skipped, and labels move with the files. What the rules did is listed at the bottom of the window. Rules look only at the folder itself, not its subfolders, and are kept in `Rules.xml` beside `Configuration.xml`. Rule moves can't be undone with Ctrl/Cmd+Z

### Disk Catalogues
- Right-click → **File Tools → Disk Catalogues…** keeps a record of everything under a folder — an external drive, a network share, a cloud remote — so you can **browse and search it while the drive isn't connected**
- **New from Panel…** catalogues the folder the panel shows (files, folders, sizes and dates; linked folders aren't walked into). Browse it like a folder, with sizes and dates; **Search All** finds names (`*.mp4;holiday`) in every catalogue at once, and double-clicking a result shows it in its catalogue
- **Update** looks at the drive again and lists what is **new, gone or changed** since last time; **Show in Panel** goes to an item when its drive is there. Catalogues are small gzip'd files in a `Catalogues` folder beside `Configuration.xml`

### Securely Delete
- Right-click → **File Tools → Securely Delete…** overwrites the selected files with random data, written through to the disk, then renames, empties and deletes them, so a recovery tool can't bring them back. Folders are emptied the same way and removed; links are removed without touching what they point to. It runs in the File Operations window, and can't be undone
- **It can't be relied on everywhere**: SSDs and flash drives move writes to fresh cells, copy-on-write file systems (Btrfs, ZFS, APFS) write new blocks, and snapshots, backups and cloud sync keep their own copies. On those, whole-disk encryption is the dependable answer

### Saved Sync Jobs
- Right-click → **File Tools → Saved Sync Jobs…** saves a sync under a name: two folders (on this computer or in the cloud) and how — **one way** (copy what's new, newer or changed), **mirror** (one way, and remove what the source doesn't have — to the trash, on this computer), or **two-way** (newer wins both ways, nothing removed), optionally comparing contents by checksum
- **Run Now**, or run it from the **command palette** (each job is listed). A job set to **run every day at** a time runs by itself while DORI is open, and once when DORI next opens if that time was missed. Jobs run in the File Operations window like any copy; a job that runs by itself doesn't raise the window unless something fails
- Kept in `SyncJobs.xml` beside `Configuration.xml`

### Find and Replace in Files
- Right-click → **File Tools → Find and Replace in Files…** (**Ctrl/Cmd+Shift+H**) looks in the selected files and folders, or the whole panel folder when nothing is selected, with or without subfolders, in files whose names match (`*.txt;*.md`, empty for all)
- Plain text (the replacement is used exactly as typed), **whole words**, **match case**, or a **regular expression** with `$1` groups in the replacement. Matches never span lines
- **Preview** lists every changed line, before and after, under each file; untick a file to leave it alone. Nothing is written until **Replace in Ticked Files**
- Files keep their encoding (UTF-8 with or without a byte-order mark, UTF-16, or bytes that aren't UTF-8, which are kept exactly) and their line endings; binary files are left alone. **Ctrl/Cmd+Z** in a panel puts the files back as they were, unless one has changed since. Hidden folders (`.git`) and linked folders are skipped. Files on this computer only

### Trash
- Right-click → **File Tools → Trash…** lists what is in the system trash — the name, the folder it came from, when it was deleted and its size — with a filter box
- **Put Back** moves the selected items back where they came from (never over something already there), **Show Original Folder** goes there in the panel, **Delete for Good…** removes them, and **Empty Trash…** empties it, each asking first
- Linux: the home trash and the trash folders of other drives (the freedesktop.org trash that file managers share). Windows: the Recycle Bin of each drive. macOS: the Trash, though macOS keeps where items came from in Finder's own records, so Put Back is done in Finder

### Convert Audio and Video
- Right-click → **File Tools → Convert Audio and Video…** turns the selected files into **MP3**, **AAC (.m4a)**, **Opus**, **FLAC** or **WAV** audio, **MP4 (H.264)** video (smaller, or high quality), **WebM (VP9)** or an **animated GIF**, or **only cuts** a part out without re-encoding
- **Keep only** a part (from `1:30` to `2:45`), and make videos smaller with a **picture height** (1080, 720, 480 or 360)
- Each file is converted by [ffmpeg](https://ffmpeg.org/) (when installed) in the File Operations window, with progress, pause and cancel. New files go beside the originals or into the other panel's folder; nothing is ever replaced (`clip (2).mp3`), and a cancelled or failed conversion leaves no half-made file

### Drives and Devices
- The **drive button** beside each path shows each drive's **free space**, an **⏏ Eject** entry for each USB stick, card or disc, and **Drives and Devices…**, a window with every drive's size, free space and a bar, to open one in either panel or eject it
- **Eject** moves any panel showing the drive away from it first, then unmounts it and powers it off so it's safe to take out (`udisksctl` on Linux, `diskutil` on macOS, Explorer's Eject on Windows)
- **Plugging in** a USB drive or memory card offers to open it in the left or right panel; tick **Don't ask** (or untick it in Drives and Devices) to stop that

### Connect to Server
- **☁ → Connect to Server…** (or right-click → File Tools) opens an **SFTP**, **SMB (Windows share)**, **FTP/FTPS** or **WebDAV** server from its address and login, without setting up rclone by hand. Paste a whole address (`sftp://me@host:2222/var/www`, `smb://nas/photos`, `\\nas\photos`, `https://cloud.example.com/dav`) and the boxes fill themselves
- SFTP without a password uses your SSH key file or SSH agent. The server is checked before the panel opens, so a wrong password or address is said there and then
- The server is saved as an rclone remote, so it is listed under ☁ next time. rclone keeps the password in its own config file, obscured (not encrypted). Needs rclone, which DORI can download for you

### Open Folders in DORI from Other Programs
- A folder opened in DORI from another program — or with `DORI /some/folder` in a terminal — goes to the DORI that's already running, as a **new tab**; a file opens its folder with the cursor on it. `--new-window` starts a separate copy
- Right-click → **File Tools → Open Folders in DORI from Other Programs…** adds DORI to the system: on **Linux** an application entry for folders (so **Open With → DORI** appears in other apps), and optionally DORI as the **default for opening folders** (the previous default comes back when it's removed); on **Windows** an **Open in DORI** item on Explorer's right-click menu for folders, folder backgrounds and drives (for you only; no administrator rights needed)

### Check for Updates
- Right-click → **File Tools → Check for Updates…** asks GitHub for the latest release and says whether it's newer, with its notes and a link to the release page
- Tick **Check once a day when DORI starts** to be told about new versions; it's off until you turn it on, and nothing about you is sent

### Scripts and Remote Control
- Like the ARexx port of the Amiga original, DORI takes commands from scripts and other programs. One command per line, or several separated by `;`:
  - `left` / `right` choose the panel the commands after them act on
  - `go PATH`, `tab PATH` go to a folder, or open it in a new tab
  - `select *.jpg *.png` (`select +…` adds to the selection), `select all`, `deselect`, `invert`, `filter TEXT`
  - `copy`, `move`, `delete` act on the selection, to the other panel, asking as usual
  - `command NAME` runs any panel command (`FlatView`, `ExportListing`, `NewTab`… — the names in the shortcuts table), `button LABEL` runs a button
  - `run PROGRAM ARGS` runs a program in the panel's folder; `refresh`; `wait` waits for copies and moves to finish (`wait 5` waits five seconds); `message TEXT`
  - `if exists PATH`, `if not exists PATH`, `if selected` … `else` … `end`
  - `%PANEL%`, `%OTHER%`, `%LEFT%`, `%RIGHT%` and `~` work in paths
- **From a terminal or another program**: `DORI --cmd "go ~/Pictures; select *.jpg"` or `DORI --script tidy.dori` sends the script to the DORI already running (or runs it when DORI starts)
- **On a button**: give a button the action `%SCRIPT%` and the script (or the path of a `.dori` file) as its arguments
- **Right-click → File Tools → Run Script…** to write, open, save and run scripts, with what each line did and where a mistake is

### Previous Versions
- Right-click → **File Tools → Previous Versions…** lists the older copies of a file or folder that the system's snapshots keep: **Btrfs** snapshots made by **snapper** or **Timeshift**, **ZFS** snapshots, **Time Machine** backups on macOS (while the backup disk is connected), and Windows **shadow copies** (DORI has to run as administrator to see those)
- **View** or **Compare with Now** an old version, **Show in Panel** to browse the snapshot, **Restore a Copy** beside the current one (`report (2026-11-10 0800).txt`), or **Restore…** it in place — the current file goes to the trash first, so Ctrl/Cmd+Z brings it back. Versions the same as the next newer one are listed once

### Find Similar Photos
- Right-click → **File Tools → Find Similar Photos…** finds pictures that look alike — a resized copy, a re-saved JPEG, burst shots — which Find Duplicates (identical files only) misses, in the selection or the whole folder (and below)
- **How alike**: nearly identical, look alike, or roughly alike. Each group shows a thumbnail, the size in pixels and on disk, with the best (most pixels, then the largest file) first; **Mark All but the Best**, then **Move Marked to Trash…** (undo with Ctrl/Cmd+Z)

### Remove Photo Details
- Right-click → **File Tools → Remove Photo Details…** shows what each selected photo gives away (where it was taken, the camera, the date, the software) and takes it out before you share them: **only the location**, or **every detail** (EXIF, XMP, IPTC, comments; the way the photo is turned and its colour profile are kept)
- The picture itself is copied byte for byte, so nothing is lost in quality. Save **copies beside them** (`photo_clean.jpg`), **into the other panel's folder**, or **in place of the originals**. JPEG, PNG and WebP; PNG and WebP lose all their details either way

### PDF Tools
- Right-click → **File Tools → PDF Tools…** on selected PDFs: **merge** them into one (in the order you set), **split** one into parts of so many pages, **take out pages** (`1-3, 5, 8-`) into a new PDF, or **turn pages** 90°, 180° or 270°
- Pages are copied as they are, without losing quality; new files go beside the originals or into the other panel's folder, and the originals are never changed. Password-protected PDFs can't be opened. Uses [PDFsharp](https://www.pdfsharp.com/) 6.2 (MIT)

### As Administrator
- Right-click → **File Tools → As Administrator** deletes, copies or moves to the other panel, renames, or makes a folder where you don't have permission (system settings, another user's folder), after the system asks for your password: **pkexec** (polkit) on Linux, the administrator prompt on macOS, the UAC prompt on Windows
- Only that one action runs with administrator rights, never DORI itself. Copies and moves never replace something already there; a delete as administrator is permanent (it doesn't go to the trash)
- **Saving in the viewer**: when quick edit can't save a file because of its permissions, it offers to save it as administrator, keeping the file's owner and permissions

### Settings, Portable Mode and Language
- Right-click → **File Tools → Settings…**:
  - **Export…** saves all of DORI's settings in one .zip — buttons and banks, shortcuts, layouts, filters, columns, the theme, bookmarks, labels, folder rules and sync jobs (and, if you like, the disk catalogues) — to move to another computer or share. **Import…** puts a .zip's settings in place (the current ones are backed up first) and starts DORI again
  - **Portable**: keep the settings **with the program** (a copy of DORI on a USB stick then carries its own) or **in your user folder** (`~/.config/dori`, `%APPDATA%\dori`, `~/Library/Application Support/dori`). DORI moves them as it closes and starts again
  - **Language**: English, **Deutsch**, **Français** or **Español** for the menus, buttons and dialogs (messages and the help pages stay in English)

### Accessibility
- Screen readers (Narrator, VoiceOver, Orca) hear each panel as a list named after its side and folder, and the row under the cursor as it moves ("photo.jpg, file, 2.3 MB, 3 of 40, selected"); the buttons that show only a symbol (◀ ▶ ◷ ☁, the drive button, Tree, Flat) have names
- A **High Contrast** theme: white and yellow on black, with a bright cursor and selection. **Fonts Larger** (right-click) and the `--scale` / `<UiScale>` setting make text bigger

### Synced Browsing
- **⇄ Follow** (beside the button bank tabs, or right-click → **Synced Browsing**) links the two panels: going into a folder in one panel takes the other panel into the folder of the **same name**, and going up takes it **up the same number of levels**
- When the other panel has no folder of that name it stays where it is, so the two can drift apart and line up again. Handy for comparing two copies of a project, or a folder and its backup

### Refresh & Live Updates
- **Local folders refresh themselves** — when another program creates, deletes, renames or changes a file in a folder a panel is showing, the panel re-lists within about half a second
- A refresh **keeps your place**: the cursor row, the selection, the scroll position and the filter all survive it; if the cursor's file was removed, the cursor stays on its neighbour
- Bursts of changes (a large copy, a growing download) are batched, so the panel updates at most every few seconds rather than on every event
- **Ctrl/Cmd+R** (or right-click → **Refresh**) re-lists the active panel by hand; for a cloud folder it also skips the 30-second listing cache. The other panel is refreshed too if it shows the same folder
- If the folder a panel shows is deleted or renamed, the panel steps up to the nearest folder that still exists instead of showing an error
- Changes that arrive while a **Cmp** comparison is on screen are held back until the comparison is cleared, so the colours aren't wiped mid-review
- Cloud and archive folders aren't watched (there's nothing to watch locally); use **Ctrl/Cmd+R** for those

### Flat View
- The **Flat** button in a panel's tab bar (or right-click → **Flat View**, or **Ctrl/Cmd+Shift+F**) lists **every file in the folder and all the folders below it** in one list, each named by its path from the folder (`src/app/main.cs`)
- Sort, filter and select across the whole tree at once — for example every `.log` file anywhere below — then copy, move, delete, view or compare as usual
- **Copies and moves keep each file's sub-folder**: copying `src/app/main.cs` into another folder creates `src/app` there
- Linked folders are never walked into, hidden folders only when **Show Hidden** is on; the list stops at 100,000 files (the status bar says so), and is built in the background so a large tree doesn't freeze the window
- The status bar shows **Flat view:**, local folders still refresh by themselves when anything below changes, and going to another folder turns flat view off
- Works for local folders, archives and cloud folders (a cloud tree can take a while to list)

### Real-Time Filter
- Each panel has a filter text box that narrows the displayed files and folders as you type
- Filters by name using case-insensitive matching: a wildcard pattern (`*.jpg`) or text the name contains (`report`)
- **Several patterns** separated by `;` show anything matching one of them: `*.cs;*.axaml`
- **Labels**: `tag:work` or `tag:red` shows items with that tag or colour label (see Labels & Tags)
- **Saved filters**: the **▾** button beside the filter box lists filters kept for reuse (shared by both panels) and saves the one typed in under a name ("Images" → `*.jpg;*.png;*.gif`); **Remove ▸** forgets one. They're kept in `Configuration.xml` under `<SavedFilters>`
- An X button next to each filter clears it instantly
- Filters reset automatically when navigating to a new directory

### Search
- The **Find** button on each panel's filter row opens a search window for that panel's folder and everything below it
- **By name** — a substring, or a wildcard (`*.cs`, `report?`) when it contains `*` or `?`; optionally include folders
- **By text inside files** — fill in **Containing** to list only files that contain it, with the line number and the matching line shown under each result; tick **Text is a regular expression** for a regex. Leave the name empty to look in every file, or combine both (`*.cs` containing `TODO`)
- Results appear **as they're found**, with a live status line and **Cancel** (or Esc)
- Double-click a result (or press Enter) to show it in the panel: the panel opens its folder with the **cursor on the file**
- Binary files and files over 100 MB are skipped, and the status line says how many were read and skipped. Text in UTF-8, UTF-16 and other BOM-marked encodings is read correctly
- Works in local folders and **inside archives**. In a cloud folder, file contents are only read if you tick **Read cloud files**, since that downloads each file

### Status Bar
- A status bar at the bottom of the window shows live information for each panel:
  - Total folder and file counts
  - Number of selected files and their combined size (selected folders count once their size has been calculated)
  - Free disk space on the current drive

### Selection Management
- Click to select a single item; Ctrl+Click for multi-select; Shift+Click for range select
- Full keyboard selection: arrows single-select, Shift+arrows extend a range, Space/Insert mark-and-advance (see **Keyboard Navigation & Shortcuts**)
- **Wildcard selection** — Select or Deselect items by a pattern (e.g. `*.jpg`, `proj*`), or Invert the selection, from the right-click menu or the **+** / **-** / **\*** keys; respects an active filter and offers a Files-only option
- "Select All" buttons to select all files (not folders) in a panel
- "Clear" buttons to deselect everything in a panel

### Keyboard Navigation & Shortcuts
- The panel with keyboard focus is the **active panel**, shown with a highlighted frame; click a panel or press **Tab** to switch between them
- A keyboard **cursor** (the outlined row) is moved with the arrow keys, independent of the mouse:

| Key | Action |
|-----|--------|
| **↑ / ↓** | Move the cursor and single-select that row (Explorer-style) |
| **Page Up / Page Down** | Move a screenful at a time |
| **Home / End** | Jump to the first / last item |
| **Ctrl/Cmd + ↑ / ↓** | Move the cursor **without** changing the selection |
| **Shift + ↑ / ↓ / Home / End / Page** | Extend a contiguous selection from the anchor |
| **Space / Insert** | Toggle the cursor row's selection, then advance one row |
| **Ctrl/Cmd + A** | Select all files in the active panel |
| **Enter** | Open the cursor row — folders navigate in, files open/execute |
| **Backspace** | Go up one directory level in the active panel |
| **Alt + ← / →** | Back / Forward in the panel's history |
| **Alt + ↓** | Recent folders menu |
| **Ctrl/Cmd + Shift + F** | Flat view on / off |
| **Ctrl/Cmd + Shift + A** | Command palette: find and run any command, button, layout or saved filter |
| **Alt + PageUp / PageDown** | Previous / next bank of command buttons |
| *(type a name)* | Type-ahead: jump to the matching row; repeat a letter to cycle |
| **Tab** | Switch the active panel |
| **F2** | Rename the selection in the active panel |
| **F3** | View the selected file (text/hex), including files inside archives |
| **F5** | Copy the selection from the active panel to the other panel |
| **F6** | Move the selection from the active panel to the other panel |
| **F7** | Create a new folder in the active panel |
| **F8** or **Delete** | Delete the selection in the active panel |
| **F9** | Toggle the live preview window (follows the cursor in the active panel) |
| **+** | Select items by a wildcard pattern (e.g. `*.jpg`) |
| **-** | Deselect items by a wildcard pattern |
| **\*** | Invert the selection |
| **Ctrl/Cmd + T** | New folder tab (clones the current folder) |
| **Ctrl/Cmd + W** | Close the active tab |
| **Ctrl/Cmd + Tab** | Cycle to the next tab (Shift for previous) |
| **Ctrl/Cmd + PageUp / PageDown** | Previous / next tab |
| **Ctrl/Cmd + R** | Refresh the active panel (keeps the cursor, selection and filter) |
| **Ctrl/Cmd + Z** | Undo the last rename, move or delete to the trash |

- Copy/Move always flow **out of** the active (framed) panel into the other one, so Tab-then-F5 reverses the direction
- Typing in the path or filter boxes is never intercepted — the shortcuts only act while a file panel has focus

#### Changing shortcuts
Any of the commands below can be given different keys, or none, in a `<Shortcuts>` section of `Configuration.xml`:

```xml
<Shortcuts>
  <Shortcut command="Copy" keys="F5, Ctrl+Shift+C" />   <!-- replaces Copy's keys -->
  <Shortcut command="CompareFiles" keys="Ctrl+D" />     <!-- gives Compare Files a key -->
  <Shortcut command="Delete" keys="" />                 <!-- Delete has no key -->
</Shortcuts>
```

- Keys are written like `F5`, `Ctrl+Shift+F`, `Alt+PageDown`, `Backspace`, `NumPlus`; **Ctrl** means Cmd on macOS (`Cmd` works too), and `Option` means Alt
- A key given to one command is taken away from whichever command had it by default; of two changes claiming the same key, the later wins
- Anything DORI can't understand is skipped, and a message at start-up lists what was skipped
- Moving the cursor (arrows, Home/End, Page Up/Down, Space, Insert, Enter) and the screenshot key (**Ctrl/Cmd+Shift+P**) can't be changed

| Command | What it does | Default keys |
|---|---|---|
| `Rename` | Rename | F2 |
| `View` | View file | F3 |
| `Copy` | Copy to the other panel | F5 |
| `Move` | Move to the other panel | F6 |
| `NewFolder` | New folder | F7 |
| `Delete` | Delete | F8, Delete, Shift+Delete |
| `PreviewToggle` | Preview window on / off | F9 |
| `Refresh` | Refresh | Ctrl+R |
| `Undo` | Undo | Ctrl+Z |
| `FlatView` | Flat view on / off | Ctrl+Shift+F |
| `CompareFiles` | Compare files | — |
| `FindDuplicates` | Find duplicate files | — |
| `SetAttributes` | Set dates and permissions | — |
| `Checksums` | Checksums | — |
| `GoToLinkTarget` | Go to link target | — |
| `MakeLink` | Make link in the other panel | — |
| `RecentFolders` | Recent folders | Alt+Down |
| `SavedFilters` | Saved filters menu | — |
| `NextButtonBank` | Next button bank | Alt+PageDown |
| `PreviousButtonBank` | Previous button bank | Alt+PageUp |
| `NewTab` | New tab | Ctrl+T |
| `CloseTab` | Close tab | Ctrl+W |
| `NextTab` | Next tab | Ctrl+Tab, Ctrl+PageDown |
| `PreviousTab` | Previous tab | Ctrl+Shift+Tab, Ctrl+PageUp |
| `GoUp` | Back / up a folder | Backspace, Alt+Left |
| `Forward` | Forward | Alt+Right |
| `SwitchPanel` | Switch panel | Tab, Shift+Tab |
| `SelectAll` | Select all files | Ctrl+A |
| `SelectByPattern` | Select by pattern | NumPlus, Shift+Plus |
| `DeselectByPattern` | Deselect by pattern | NumMinus, Minus |
| `InvertSelection` | Invert selection | NumStar, Shift+8 |
| `CommandPalette` | Command palette (find any command or button) | Ctrl+Shift+A |
| `DiskUsage` | Disk usage (what takes the space) | — |
| `EditLabels` | Labels and tags | — |
| `ImageTools` | Image tools (resize, convert, turn) | — |
| `SplitFile` | Split a file into pieces | — |
| `JoinFiles` | Join pieces (.001, .002…) | — |
| `SyncBrowse` | Synced browsing on / off | — |
| `CopyToClipboard` | Copy files to the clipboard | Ctrl+C |
| `CutToClipboard` | Cut files to the clipboard | Ctrl+X |
| `PasteFromClipboard` | Paste files from the clipboard | Ctrl+V |
| `FolderSizes` | Calculate folder sizes | Ctrl+Shift+S |
| `ExportListing` | Export the listing (CSV, text, HTML) | — |
| `FolderRules` | Folder rules | — |
| `Catalogues` | Disk catalogues | — |
| `SecureDelete` | Securely delete (overwrite first) | — |
| `GoToFolder` | Go to folder (bookmarks, recent, tabs…) | Ctrl+G |
| `Bookmark1` … `Bookmark9` | Go to bookmark 1 … 9 | Ctrl+1 … Ctrl+9 |
| `CommandLine` | Command line (run a command here) | Ctrl+Shift+L |
| `FolderTree` | Folder tree on / off | Ctrl+Shift+T |
| `SyncJobs` | Saved sync jobs | — |
| `ReplaceInFiles` | Find and replace in files | Ctrl+Shift+H |
| `Trash` | Trash (put back, empty) | — |
| `Slideshow` | Slideshow of the pictures here | — |
| `HexEditor` | Hex editor | Shift+F3 |
| `MediaTools` | Convert audio and video (ffmpeg) | — |
| `Devices` | Drives and devices (space, eject) | — |
| `ConnectServer` | Connect to server (SFTP, SMB, FTP, WebDAV) | — |
| `LinuxServers` | Linux servers (SFTP, kept in Configuration.xml) | — |
| `DesktopIntegration` | Open folders in DORI from other programs | — |
| `CheckUpdates` | Check for updates | — |
| `SystemTags` | Keep labels on the files too (on / off) | — |
| `RunScript` | Run a DORI script | — |
| `PreviousVersions` | Previous versions (snapshots) | — |
| `SimilarPhotos` | Find similar photos | — |
| `PhotoPrivacy` | Remove photo details (location, camera) | — |
| `PdfTools` | PDF tools (merge, split, turn, pages) | — |
| `ExtractHere` | Extract the archive here | — |
| `TestArchive` | Test an archive | — |
| `AdminDelete`, `AdminCopy`, `AdminMove`, `AdminRename`, `AdminNewFolder` | The same, as administrator | — |
| `CopyShareLink` | Copy a cloud share link | — |
| `Settings` | Settings (export, import, portable, language) | — |

### Banks of Customizable Action Buttons
- A grid of 36 user-configurable command buttons below the panels
- **Banks:** keep as many sets of 36 as you like, as Directory Opus did. A tab for each bank sits above the buttons; switch with the tabs, the mouse wheel over the buttons, or **Alt+PageUp / Alt+PageDown** in a panel. The bank that was showing comes back next time
- **Edit Buttons…** (beside the bank tabs, or a `%BUTTONCONFIG%` button) opens the editor, where you can add, rename, reorder and delete banks as well as change the buttons. Nothing changes until you press Save
- Each button can launch any external program with flexible argument substitution
- Supports parameter placeholders like `%FD%`, `%LPATH%`, `%AF%`, and more
- **`%ASK%`** or **`%ASK:Question%`** in a button's arguments asks for a value each time the button is pressed (for example `commit -m "%ASK:Commit message%"`); the same question used twice is asked once, and **Cancel** runs nothing
- Button appearance (color, text, alignment, tooltip) is fully configurable via XML
- A label too long for its button ends in "…"; hovering over the button shows it in full, above the button's own tooltip

### Command Palette
- **Ctrl/Cmd+Shift+A** (or **Commands…** beside the button bank tabs) opens a box listing **everything DORI can run**: every panel command with its current keys, every button in **every** bank (not just the one showing), saved layouts, saved filters, and Find, Bookmarks, Edit Buttons and General Help
- Type part of a name — every word typed must appear, and names starting with what you type come first — then **↑ ↓** to choose, **Enter** to run, **Esc** to close
- Commands run on the active panel, so it's also a quick way to reach anything without a key of its own

### Saved Layouts
- **Layouts ▾** (beside the button bank tabs) saves how both panels are set up under a name — **every tab in each panel, which one is showing, hidden columns, list or thumbnail view, and the button bank** — and switches back to it in one click (for example "Photo sorting" or "Project X")
- Saving under an existing name asks before replacing it; **Delete ▸** removes one
- Folders that no longer exist are left out when a layout is applied, and listed; cloud and archive tabs are kept as saved
- Layouts are kept in `Configuration.xml` under `<Layouts>`

### Bookmarks
- A **Bookmarks** button in the center panel opens a dialog listing your saved folders
- Send any bookmark to the **Left** or **Right** panel, add the current folder of either panel, or remove entries — all following the active Light/Dark theme
- Persisted to `BOOKMARKS.MD` beside the executable as a plain-Markdown list (`- [Name](path)`) that ships with the app and is easy to hand-edit
- Paths may be local or `cloud://<remote>/<path>`; on first run a default set is seeded — **Home, Root, Desktop, Documents, Pictures** — resolved for the current user and OS

### Open Terminal Here
- **Terminal Here** on each panel's right-click menu opens a terminal in that panel's current folder — no need to activate the panel first
- Cross-platform by default: Windows Terminal → PowerShell → cmd on Windows, Terminal.app on macOS, and the first available emulator on Linux (`x-terminal-emulator`, `gnome-terminal`, `konsole`, `alacritty`, `kitty`, and more)
- Override the terminal with a `<Terminal>` entry in `Configuration.xml`, editable from the **System Wide Settings** tab of the Button Configuration dialog; use `%DIR%` for the target folder. A failed custom command falls back to auto-detection

### Integrated Image Viewer
- Built-in image viewer for common formats (BMP, JPG, PNG, TIFF, GIF, ICO, etc.)
- Configurable via the `<UseIntegratedImageViewer>` setting
- **Photo details**: when a photo carries EXIF data (JPEG, TIFF, PNG and WebP), a strip under the picture in the viewer and the preview window shows the **camera and lens, when it was taken, shutter speed, aperture, ISO, focal length, flash, and where it was taken** (GPS position and altitude)
- **Videos show a frame** in the preview window and the Thumbnails view when [ffmpeg](https://ffmpeg.org/) is installed (on the PATH, or Homebrew's folder on macOS), with the duration and stream details under it. Without ffmpeg they show their details as before; nothing extra is bundled
- **Photos taken with the camera on its side show upright** in the viewer, the preview window and the Thumbnails view: the EXIF orientation is applied, as photo apps do, and the size shown is the size as displayed

### File Viewer (Text / Hex)
- Press **F3** (or right-click → **View**) to open a viewer for the selected file
- **Quick edit**: **Edit** turns a text file of up to 256 KB into an editor (with syntax colouring for source files); **Save** or **Ctrl/Cmd+S** writes it back through the file's provider — files on this computer, in the cloud, and inside .zip and .tar archives (one rewrite of the archive). The file's encoding (UTF-8, with or without a byte-order mark, or UTF-16) and its line endings are kept, and closing with changes not saved asks first
- **Auto-detects** text vs binary and opens in the right mode; a **Text ⇄ Hex** toggle switches anytime (hex shows offset · bytes · ASCII)
- Reads through the same provider layer as everything else, so it views **files inside archives** just as easily as normal files
- Large files are capped (first 256 KB) with a truncation note so the viewer stays responsive
- **◀ ▶** step through the other files in the panel, in its order (**Left/Right** on a picture, **Alt+Left/Right** anywhere)
- **Slideshow** (or **F5** in the viewer, or right-click → File Tools → Slideshow) shows the folder's pictures full screen, one every few seconds: **Space** pauses, **← →** go back and on, **+ −** change the speed, **1–7** give a colour label (red … grey) and **0** removes it, **Delete** sends the picture to the trash (Ctrl/Cmd+Z in a panel brings it back), **R** turns the view, **I** hides the details, **Esc** ends it

### Hex Editor
- **Shift+F3** (or **Hex Editor** in the viewer, or right-click → File Tools) opens the whole file in hex and text, however large — only the rows on screen are read
- **Go to** an offset (`0x1F40`, `1F40h`, `8000`, `50%`), **Find** text or hex bytes (`DE AD BE EF`) forwards and backwards (F3 / Shift+F3), and see the byte, 16-, 32- and 64-bit values at the cursor
- **Edit** to change bytes: type hex digits, or characters after **Tab** moves to the text column. Changes are shown in red until **Save** (Ctrl/Cmd+S); **Undo** (Ctrl/Cmd+Z) takes them back one by one. Bytes are overwritten, never inserted or removed. A file on this computer has only its changed bytes written; files in archives and the cloud (up to 256 MB) are written back whole. Closing with changes not saved asks first

### Live Preview Window
- Press **F9** for a preview window that **follows the keyboard cursor** — move through a panel and it re-points itself at each file, instead of opening one file at a time
- It follows whichever panel you are driving, so switching panels retargets it without a second keystroke
- Shows **images** (scaled to fit, with the source dimensions and format), text, and a hex dump for binary files — the same renderers the F3 viewer uses
- A window rather than a docked pane, so it costs the file panels no space and can be sized or moved freely
- It **does not take keyboard focus**, so the arrow keys keep driving the panel underneath while the preview updates
- **Cloud files are never read automatically** — arrowing through a remote folder would otherwise download every file it passed over; press **F3** to open one deliberately
- **Syntax highlighting** for recognised source files — around 70 extensions across 38 languages (C#, Python, JS/TS, Rust, Go, SQL, YAML, XML/XAML, Markdown, shell and more), with line numbers
- Highlighting colours follow the app theme: **Solarized Light/Dark, Dracula and Nord** map to the matching syntax palette, so the preview never clashes with the rest of the window
- Files over 100 KB, and any type without a known language, fall back to plain text — tokenising runs on every cursor move, so the cap keeps arrow-key navigation responsive
- The window **remembers its size and position** between sessions, and a saved position is checked against the screens actually attached, so a window last closed on a monitor you no longer have still opens somewhere visible
- **Audio and video files** show their tags — title, artist, album, year, track, genre — plus duration, sample rate, channels and bitrate; AVI, Matroska and WebM video add resolution, frame rate and codecs
- **PDF documents** show an info card — version, page count, title, author, producer and dates — rather than a meaningless hex dump
- **Word, Excel and PowerPoint files** (and their OpenDocument equivalents) preview as their text — paragraphs, a cell grid, or a slide-by-slide outline
- **Archives** list their contents — entry count, uncompressed size, compression ratio and the first 200 entries — and are named by what they actually hold
- Reads through the provider layer, so images and text inside **archives** preview exactly like local files

### Browse Into Archives
- Double-click a **.zip, .7z, .rar, .tar, .tar.gz/.tgz, .tar.bz2, .tar.xz or .tar.zst** to open it like a folder and browse its contents (nested folders included)
- **Extract Here** (right-click → File Tools) unpacks the archive under the cursor beside it: straight into the folder when everything in it is in one top folder (or it holds one file), otherwise into a new folder named after the archive (`photos (2)` if `photos` is taken)
- **Test Archive** reads every file in an archive to the end and checks it against the checksum the archive records (zip, 7z and rar keep one), listing anything damaged
- **Extract** by copying or dragging files/folders out to a normal folder — reuses the standard transfer progress and overwrite prompts
- **View** files inside archives with F3, and **open them in external tools** (double-click, or custom command buttons) — the file is extracted to a temporary copy that the tool receives
- **Edits are saved back into the archive.** When the other program saves that copy, DORI asks whether to **put the changed file back into the archive** (a .zip, .tar, .tar.gz or .tgz), replacing the entry in one rewrite. **Not Now** asks again after the next save
- **Change .zip, .tar, .tar.gz and .tgz archives** as if they were folders:
  - **copy or move files and folders in** (buttons, F5/F6 or drag), with the usual skip / overwrite / keep-both choices for names already there
  - **delete**, **rename** (including batch renames and swaps), **make folders**, and **move** items within the archive or out of it
  - each operation rewrites the archive **once**, however many items it touches, and the new archive only replaces the old one when it is complete — a failure or **Cancel** leaves the original untouched. Moves into archives can be undone (Ctrl/Cmd+Z), and failed operations retried
  - large archives take a moment: every change rewrites the whole file, and zip entries are recompressed
- **Archives inside archives** open too: double-click a .zip (or .tar.gz, .7z…) shown inside another archive and DORI takes it out to a temporary copy and opens that. The path bar shows where it really is (`outer.zip › inner.zip`), going up from its top returns to the outer archive, and changes made inside it (copying files in, deleting, renaming) are offered back into the outer archive like any edited file
- **Password-protected archives**: opening an encrypted .zip (WinZip AES or the older zip encryption) asks for its password, and asks again if it's wrong; encrypted .7z and .rar archives are asked for the same way, as far as the archive library (SharpCompress) can decrypt them. The password is kept in memory until DORI closes, never saved. Files can be browsed, viewed and copied out; an encrypted archive can't be changed
- **Disk images**: double-click a **.iso** (CD and DVD images, ISO 9660 with long Joliet names, or UDF) to browse it like a folder and copy files out of it, without unpacking it first. Read-only
- **7z and RAR archives are read-only** (nothing available can write them); writing to one says so, and a file edited from one is left in its temporary copy, whose path DORI shows
- Powered by [SharpCompress](https://github.com/adamhathcock/sharpcompress) — pure-managed, so it works on every supported platform

### Cloud Storage Access
- Browse Google Drive, OneDrive, Dropbox, S3, Box, and 40+ other providers via [rclone](https://rclone.org/)
- Access any configured remote with `cloud://<remote-name>/<path>` in the panel path box
- **Connect to Server…** at the top of the ☁ menu opens SFTP, SMB, FTP and WebDAV servers from an address and login (see [Connect to Server](#connect-to-server))
- **Copy Share Link** (right-click → File Tools, on a cloud file or folder) puts a link anyone can open on the clipboard, for the clouds that offer them (Google Drive, OneDrive, Dropbox, Box, pCloud, Mega and others)
- **Mount as Drive** (☁ menu) makes a remote a folder other programs can open — `~/DORI Mounts/NAME`, or a free drive letter on Windows — until it's unmounted (☁ → Unmount) or DORI closes. Needs FUSE: fuse3 on Linux, macFUSE or FUSE-T on macOS, WinFsp on Windows
- Automatic rclone download on first use, with live progress UI
- Lazy daemon startup — no overhead until you actually use cloud storage
- Dedicated diagnostics dialog showing binary location, configured remotes, live daemon log, and recent API requests

### Linux Servers (SFTP)
- Alongside [Connect to Server](#connect-to-server): servers kept in DORI's own `Configuration.xml` rather than as rclone remotes
- Open any Linux (or other SSH) server in a panel as `sftp://<name>/<path>` and copy files between it and the other panel, both ways, with progress, conflict prompts, compare and sync
- Servers live in the `<Servers>` section of `Configuration.xml`: a name, the host (DNS name or IP address), port, user and password
- Password `{ASK}`: asked for the first time the server is opened in each run, checked on the spot, and kept only in memory, so no password sits in a config file. Or log in with a key file or ssh-agent
- The ☁ button lists your servers; **Linux servers…** adds, edits, tests and removes them
- See [Linux Servers (SFTP)](#linux-servers-sftp) below

### Navigation
- **Go to Folder** (**Ctrl/Cmd+G**, or right-click → **Go to Folder…**): one list of your bookmarks, both panels' tabs, the other panel, recent folders, the home folder and the disk catalogues' drives. Type part of a name or path to narrow it, ↑ ↓ and Enter to go; a full path (or `~/Music`) typed in goes straight there. **Ctrl/Cmd+1…9** go to the first nine bookmarks
- **Folder tree** (**Ctrl/Cmd+Shift+T**, the **Tree** button in a panel's tab bar, or right-click → **Folder Tree**): a tree of folders beside the panel, starting at the home folder and the drives (or `/`). It follows the panel, opening the way down to the folder shown, and picking a folder in it takes the panel there. Folders open only when expanded, linked folders (marked ↪) are never opened by following, and each panel remembers whether its tree is showing. Local folders
- **Command line** under the panels (**Ctrl/Cmd+Shift+L** to get to it): type a command and press Enter to run it in the active panel's folder, through your shell (`$SHELL`, or `cmd.exe` on Windows). The button tokens work — `%AF%`, `%LF1%`, `%ASK:Message%` and the rest — and what it prints appears as it prints it in a **Command Output** window with **Stop**. **↑ ↓** go through earlier commands (the last 100 are remembered), and the panel refreshes when the command ends. Commands don't get keyboard input; for interactive programs use **Terminal Here**
- Path text box with Enter key navigation
- **Back and Forward** buttons per panel (per-tab history) — Back also goes up a level; **Alt+← / Alt+→** on the keyboard
- **Recent folders** — the **◷** button beside Back/Forward (or **Alt+↓**) lists the folders either panel has shown lately, newest first, including cloud and archive folders; pick one to go there. The list holds 25, is shared by both panels, survives restarts (saved in `Configuration.xml`), skips folders that no longer exist, and can be cleared from the menu
- Full keyboard navigation — arrow-key cursor, Enter to open, Backspace to go up, Tab to switch panels (see **Keyboard Navigation & Shortcuts**)
- **Type-ahead** — start typing a name in a panel to jump to the matching file/folder; repeat a letter to cycle
- Drive button for drive/volume selection
- Panel swap and clone buttons for quick path synchronization
- Cloud paths fully integrated alongside local — same double-click / breadcrumb / back behavior

### Display Options
- Toggle hidden file visibility with the "Show Hidden" checkbox
- **Sort by clicking a column header** — Name, Size, or Date; click again to reverse (an ▲/▼ shows the active column). **Right-click a header** for a menu with **Type (extension)** sorting and explicit Ascending/Descending. Sorting is per-panel and persists as you navigate; folders stay grouped first
- **Names sort the way people count**: `file2` before `file10`, `Track 9` before `Track 10`. Turn it off under **Display** in **Edit Buttons…** to sort character by character
- **Choose the columns** each panel shows — right-click a column header and tick or untick Icon, Size, Date, Folders inside, Files inside and Attributes (Name is always shown); the **Tags** and **Git** columns appear by themselves when there's something to show, or pick **Show all columns**. Each panel keeps its own choice, and it's remembered between sessions (in `Configuration.xml`). Hiding the folder/file count columns also leaves more room for long names
- Configurable font sizes for grid content and headers
- Right-click context menu on panels — Copy / Cut / Paste, Calculate Folder Sizes, File Permissions, Copy Path / Full Path, **Terminal Here**, and font size adjustment
- Tooltips on hover showing file/folder details
- When the columns are wider than the panel, scroll sideways with the scrollbar under the panel, **Shift** or **Ctrl + mouse wheel**, or a sideways touchpad swipe; the scrollbar's thumb shows how much is visible, and it is disabled when everything fits. **Alt + mouse wheel** changes the font size

### Theming
- A **Theme** selector in the center panel switches the whole app between **Light**, **Dark**, **System** (follow the OS), and the named palettes **Dracula**, **Nord**, **Solarized Light**, **Solarized Dark** and **High Contrast**
- The choice is saved to `Configuration.xml` and restored on next launch; System mode tracks OS appearance changes live
- Themes the entire application — window chrome, every dialog, and both file grids — from a central set of semantic color tokens
- File-row text color is chosen per row for legibility (WCAG luminance) so selection, hover, and compare colors stay readable in both themes

### Built-in Help
- A **General Help** button opens a scrollable dialog listing the application's features and a full keyboard-shortcut reference

### Cross-Platform Support
- Runs on Windows, macOS, and Linux via Avalonia
- Platform-specific configuration files (Configuration.xml, MACConfiguration.xml, LINUXConfiguration.xml)
- Handles platform differences in path separators, special folders, and executable detection

### Configuration
- XML-based configuration file (`Configuration.xml`) for all customization
- Configurable image file extensions for the integrated viewer
- Per-panel start paths, font sizes, and titles

## Tech Stack

- **Framework**: Avalonia 11.3 (cross-platform UI)
- **Libraries**: SharpCompress (archives), DiscUtils (disk images), PDFsharp 6.2 (PDF tools; MIT — later PDFsharp versions are AGPL and aren't used), SkiaSharp (images, through Avalonia)
- **Runtime**: .NET 10.0 / C#
- **XML-based configuration** for buttons and settings

The project is currently at version 0.1.37.0 and under active development. It's designed for power users, developers, and system administrators who need efficient file management with extensive customization options.

## Detailed Overview

The interface presents itself as two panels of files in a specified path.
The standard sorts of navigation allow one to move around the file system 
in each panel. There are also buttons to allow one to move up a directory 
to the left of each path text area above each panel.
Between the left and right panels is a button to allow one to copy and move
files and folders from one panel to the other. 

Doubkle clicking on a folder in a panel will open that folder in the same panel
adjusting the panels path text area accordingly.

To select a file simply click on it. To select multiple files hold down the
control key and click on the files you want to select. 

There are a series of buttons below the panels that allow one to user defined
functions. I first execution the application will read the definitions of these 
user defined functions from a file called `Configuration.xml` in the same folder.

A Sample of this file is shown below

```
<Settings>
	<Buttons>
		<Button>
			<Name>LPButton1</Name>
			<Content>VSCODE here</Content>
			<Background>Red</Background>
			<Foreground>Black</Foreground>
			<HorizontalAlignment>Center</HorizontalAlignment>
			<VeriticalAlignment>Center</VeriticalAlignment>
			<Margin>2,2,2,2</Margin>
			<Action>code</Action>
			<Args>%FD%</Args>
			<Shell>True</Shell>
			<Window>True</Window>
		</Button>
		<Button>
			<Name>LPButton2</Name>
			<Content>VSCODE All Files</Content>
			<Action>code</Action>
			<Args>%AF%</Args>
			<Shell>True</Shell>
			<Window>True</Window>
		</Button>
		<Button>
			<Name>LPButton3</Name>
			<Content>NotePad all seq</Content>
			<Action>notepad.exe</Action>
			<Args>%LAF%</Args>
			<Shell>False</Shell>
			<Window>False</Window>
		</Button>
		<Button>
			<Name>LPButton4</Name>
			<Content>Code Diff</Content>
			<Action>code</Action>
			<Args>--diff %LF1% %RF1%</Args>
			<Shell>True</Shell>
			<Window>False</Window>
			<ToolTip>Call VSCODE with the --diff parameter passing the first file selected in the Left and Right panel as arguments</ToolTip>
		</Button>
		<Button>
			<Name>LPButton33</Name>
			<Content>Windows Terminal on Left</Content>
			<Action>wt</Action>
			<Args>-d %LPATH%</Args>
			<Shell>False</Shell>
			<Window>False</Window>
			<ToolTip>Opens a windows terminal in the filder shown on the left panel</ToolTip>
		</Button>
		<Button>
			<Name>LPButton34</Name>
			<Content>Windows Terminal on Right</Content>
			<Action>wt</Action>
			<Args>-d %RPATH%</Args>
			<Shell>False</Shell>
			<Window>False</Window>
			<ToolTip>Opens windows terminal in the filder shown on the right panel</ToolTip>
		</Button>
		<Button>
			<Name>LPButton35</Name>
			<Content>Terminal on Left</Content>
			<Action>alacritty</Action>
			<Args>--working-directory %LPATH%</Args>
			<Shell>False</Shell>
			<Window>False</Window>
			<ToolTip>Opens an alacritty terminal in the filder shown on the left panel</ToolTip>
		</Button>
		<Button>
			<Name>LPButton36</Name>
			<Content>Terminal on right</Content>
			<Action>alacritty</Action>
			<Args>--working-directory %RPATH%</Args>
			<Shell>False</Shell>
			<Window>False</Window>
			<ToolTip>Opens an alacritty terminal in the filder shown on the right panel</ToolTip>
		</Button>
	</Buttons>

	<Executable>
		<Extensions>
			EXE,BAT,PS1,BMP,JPG,JPEG,TXT,PNG,TIFF,GIF,ICO,
			PNG,DOC,DOCX,XLS,XLSX,PPT,PPTX,PDF,ZIP,RAR,7Z,WAV,AAC,MP3,MP4,
			AVI,FLV,WMV,MOV,MPG,MPEG,FLAC,OGG,OGV,WEBM,HTML,HTM,XML,JSON,
			CSS,JS,TS,CS,CSHARP,CSHTML,ASPX,ASP,PHP,SQL,INI,CFG,LOG,MD,MARKDOWN
		</Extensions>
	</Executable>

	<Images>
		<ImageExtensions>BMP,JPG,JPEG,PNG,TIFF,TIF,GIF,ICO,PCX</ImageExtensions>
		<UseIntegratedImageViewer>False</UseIntegratedImageViewer>
	</Images>

	<LeftGrid>
		<FontSize>14</FontSize>
		<HeaderFontSize>16</HeaderFontSize>
		<Title>LEFT Grid</Title>
		<TitleFontSize>20</TitleFontSize>
		<StartPath>/</StartPath>
	</LeftGrid>

	<RightGrid>
		<FontSize>14</FontSize>
		<HeaderFontSize>16</HeaderFontSize>
		<Title>RIGHT Grid</Title>
		<TitleFontSize>20</TitleFontSize>
		<StartPath>/</StartPath>
	</RightGrid>

</Settings>

```

Each `<Buttons>` element is one bank of buttons. Give it a name with `<Buttons name="Tools">`, and add more
`<Buttons name="…">` elements for more banks; they show as tabs in the order they appear. A `<Buttons>`
without a name (as above, and in files from before banks existed) is called "Bank 1", "Bank 2" and so on.
`<ActiveButtonBank>` holds which bank was showing, counting from 0.

It is a work in progress.

## Screenshots

### Main window

The dual-panel main window, shown across several of the built-in themes.

**Dracula theme**

![Main window — Dracula theme](ScreenShots/DORI_Main_Screen_Dracula.png)

**Nord theme**

![Main window — Nord theme](ScreenShots/DORI_Main_Screen_Nord.png)

**Solarized Dark theme**

![Main window — Solarized Dark theme](ScreenShots/DORI_Main_Screen_Solorized_dark.png)

**Solarized Light theme**

![Main window — Solarized Light theme](ScreenShots/DORI_Main_Screen_Solorized_light.png)

**Thumbnail (icon) view — per panel**

![Right panel in Thumbnails view showing image thumbnails in a tiled grid while the left panel stays in List view](ScreenShots/Thumbnail_View.png)

### Dialogs

**File Operations (background queue)**

![File Operations window showing a running copy with progress and speed/ETA, plus queued move and delete operations](ScreenShots/Operations_Window.png)

**Conflict resolution (Skip / Overwrite / Keep both)**

![Conflict dialog listing items that already exist, with per-item Skip/Overwrite/Keep both choices and size/date for each side](ScreenShots/Conflict_Dialog.png)

**Batch Rename (live preview)**

![Batch rename dialog with live before→after preview and conflict highlighting](ScreenShots/Rename_Dialog.png)

**General Help**

![General Help dialog](ScreenShots/DirOpus_Reimagined_General_Help.png)

**Bookmarks**

![Bookmarks dialog](ScreenShots/Bookmarks.png)

**Drive Information**

![Drive Information dialog](ScreenShots/Drive_Information.png)

### Button & app configuration

**Command Buttons**

![Button configuration — Command Buttons tab](ScreenShots/AddEditCmdButtonDefinition.png)

**System Wide Settings**

![Button configuration — System Wide Settings tab](ScreenShots/SystemWideSettings.png)

### Cloud storage (rclone)

**Add a remote — Google Drive**

![Add cloud remote — Google Drive](ScreenShots/Add_rclone_Remote_GoogleDrive.png)

**Add a remote — Dropbox**

![Add cloud remote — Dropbox](ScreenShots/Add_rclone_Remote_DropBox.png)

**Add a remote — AWS S3**

![Add cloud remote — AWS S3](ScreenShots/Add_rclone_Remote_Aws.png)

**rclone Diagnostics**

![rclone Diagnostics dialog](ScreenShots/rclone_Diagnostics.png)

Arguments Parameters

The `<Args> </Args>` parameter can contain the following entries

* Any text that you want to pass to the command line

* `%FD%` - Full Path of the file or folder selected in the Left or Right Panel Left Panel is searched first

* `%AF%` - All Files in the Left or Right Panel Left Panel is searched first. Each argument is separated by a space

* `%LAF%` - All Files in the Left or Right Panel . Each argument is separated by a space Left panel is searched first

* `%RF1%` - Full Path of the file selected in the Right Panel

* `%LF1%` - Full Path of the file selected in the Left Panel

    Note That the above two parameters are usable together in a buttons definition
    To allow handing a file from each panel to a command. For example a diff command
    as shown in the above example configuration file

* `%RPAF%` - Full Path All Files in the Right Panel . Each argument is separated by a space

* `%LPAF%` - Full Path All Files in the Left Panel . Each argument is separated by a space

* `%LPATH%` - Full Path of what is currently being shown in the LEFT Panel

* `%RPATH%` - Full Path of what is currently being shown in the RIGHT Panel

* `%ASK%` or `%ASK:Question%` - Asks for a value when the button is pressed and puts it here, for example
  `<Args>commit -m "%ASK:Commit message%"</Args>`. Put quotes around it when the answer may contain spaces.
  The same question used twice is asked once; Cancel runs nothing. It can be used together with the tokens above



The `<Action></Action>` Parameter needs to be the actual command that you want to execute on clicking the button. 
The Parsed ARGS from the above parameters will be appended to the command line.

The `<Name></Name>` Parameter is the name of the button. It is used to identify the button in the configuration file.
There are 36 buttons available in the interface numbered 1 to 36. The buttons are numbered from left to right
top to bottom. The first button is LPButton1 and the last button is LPButton36.

The `<Content></Content>` Parameter is the text that will appear on the button itself.

**Built-in command tokens** — if `<Content>` is set to one of the special tokens below, the button opens a built-in dialog instead of launching an external command. `<Action>`, `<Args>`, `<Shell>`, and `<Window>` are ignored for these buttons.

| Token | What the button does |
|---|---|
| `%BUTTONCONFIG%` | Opens the button-definition editor for the 36 action buttons |
| `%DRIVEINFO%` | Opens the Drive Information dialog showing mounted volumes |
| `%RCLONEDIAG%` | Opens the rclone Diagnostics dialog — binary location, daemon state, configured remotes (with Delete), live log, and an **Install rclone** button if it's missing |
| `%SERVERS%` | Opens the Linux Servers dialog: add, edit, test and remove the SFTP servers kept in `Configuration.xml`, and open one in either panel (see [Linux Servers (SFTP)](#linux-servers-sftp)) |
| `%RCLONECONFIG%` | Opens the Add Remote dialog directly — pick a provider, fill the form (OAuth handled automatically for Google Drive / OneDrive / Dropbox / etc.), and the new remote appears as `cloud://<name>/` in any panel |

Example — adding a button that opens the cloud configuration dialog:

```xml
<Button>
    <Name>LPButton3</Name>
    <Content>%RCLONECONFIG%</Content>
    <Background>DarkGreen</Background>
    <Foreground>White</Foreground>
    <ToolTip>Add a new cloud storage remote</ToolTip>
</Button>
```

The `<Background></Background>` Parameter is the background color of the button

The `<Foreground></Foreground>` Parameter is the foreground color of the button

The `<HorizontalAlignment></HorizontalAlignment>` Parameter is the horizontal alignment of the text on the button
Valid values are Left, Center, Right

The `<VerticalAlignment></VerticalAlignment>` Parameter is the vertical alignment of the text on the button
Valid values are Top, Center, Bottom

The `<Margin></Margin>` Parameter is the margin around the button. The values are in the order Left, Top, Right, Bottom

The `<Shell></Shell>` Parameter is a boolean value that indicates whether the command should be executed in a shell or not
valid values are True or False

The `<Window></Window>` Parameter is a boolean value that indicates whether the command should be executed in a new window or not
valid values are True or False

The `<ToolTip></ToolTip>` Parameter is the text that will appear when the mouse hovers over the button for a few seconds


### Bookmarks

Quick-access folders are managed through **Bookmarks** (the button in the center panel), which
replaced the older fixed grid of drive-preset buttons. The dialog lists your saved folders and lets
you send any of them to the **Left** or **Right** panel, add the current folder of either panel, or
remove entries — all following the active Light/Dark theme.

Bookmarks are stored in `BOOKMARKS.MD`, a plain-Markdown file kept beside the executable so it ships
with the app and is easy to hand-edit. Each bookmark is one list line:

```markdown
- [Name](path)
```

`path` may be a local path or a `cloud://<remote>/<path>` URI. On first run (when `BOOKMARKS.MD` has
no entries) the app seeds a default set — **Home, Root, Desktop, Documents, Pictures** — with paths
resolved for the current user and OS.

### Terminal

**Terminal Here** on a panel's right-click menu opens a terminal in that panel's current folder. The
terminal it launches is controlled by the `<Terminal>` element in `Configuration.xml`, which you can
edit directly or from the **System Wide Settings** tab of the Button Configuration dialog:

```xml
<Terminal>
  <Command>wt.exe</Command>
  <Args>-d "%DIR%"</Args>
</Terminal>
```

- `<Command>` is the terminal executable. Leave it **blank** to let the app auto-detect a terminal
  for the current OS (Windows Terminal → PowerShell → cmd on Windows, Terminal.app on macOS, and the
  first available emulator on Linux).
- `<Args>` are passed to that command, with `%DIR%` replaced by the target folder. Quote it
  (`-d "%DIR%"`) if the path may contain spaces. The folder is also set as the launched process's
  working directory, so many terminals need no arguments at all.
- If a configured command can't start (e.g. it isn't installed), the app falls back to auto-detection.

This is separate from any terminal-launching command buttons you may have configured — those still
work exactly as before.

## Linux Servers (SFTP)

Either panel can show a folder on a Linux server (or anything else that speaks SSH: a NAS, a Mac, a
Windows machine running OpenSSH), and you can copy files to and from it like any other folder:
select files in the local panel, press **F5** or **copy →**, and they land in the server folder
showing in the other panel. Moving, deleting, making folders, renaming, compare and sync all work
too, with the usual progress window and overwrite prompts.

**Linux servers or Connect to Server?** [Connect to Server](#connect-to-server) opens SFTP, SMB, FTP
and WebDAV servers by saving each as an rclone remote, with its password kept (obscured) in rclone's
config. Linux servers are for the SSH machines you use every day: they live in DORI's own
`Configuration.xml` (easy to copy to another computer or hand to a colleague), and with `{ASK}` no
password is stored anywhere.

| Opening a server: DORI asks for the password | Files copied to the server |
|---|---|
| ![The password prompt for APPSERVER01](ScreenShots/Linux_Server_Login.png) | ![Local files on the left, the server's /var/app/drop on the right](ScreenShots/Linux_Server_Copied.png) |

### Adding a server

Click the **☁** button above either panel and choose **Linux servers…** (or give a command button
the Action `%SERVERS%`). Fill in:

| Field | |
|---|---|
| **Name** | What the server is called in DORI and in its paths: `sftp://APPSERVER01/…`. Letters, digits, `-`, `_` and `.` |
| **Host** | The server's DNS name (`VAPROSTERAPP01`, `app01.example.com`) or IP address |
| **Port** | 22 unless the server says otherwise |
| **User** | The account to log in as |
| **Password** | Tick **Ask for the password when connecting** (stored as `{ASK}`), type the password (stored as plain text), or leave it empty to use a key file or ssh-agent |
| **Key file** | Optional: a private key, such as `~/.ssh/id_ed25519` |
| **Start folder** | Optional: where the server opens, such as `/home/appuser` (otherwise `/`) |
| **Known hosts file** | Optional: such as `~/.ssh/known_hosts`. When set, DORI refuses a server whose host key isn't in it or has changed |

**Test connection** logs in and lists the start folder, **Save** writes the list to
`Configuration.xml`, and **Open in left/right panel** opens the server straight away.

| The ☁ menu | The Linux Servers dialog |
|---|---|
| ![The cloud button's menu, listing two servers](ScreenShots/Linux_Servers_Menu.png) | ![The Linux Servers dialog](ScreenShots/Linux_Servers_Dialog.png) |

### In Configuration.xml

The dialog writes the `<Servers>` section; you can also edit it by hand (DORI reads it again each
time the ☁ menu opens):

```xml
<Servers>
  <Server>
    <Name>VAPROSTERAPP01</Name>
    <Host>VAPROSTERAPP01</Host>
    <Port>22</Port>
    <User>appuser</User>
    <Password>{ASK}</Password>
    <StartPath>/var/app</StartPath>
  </Server>
  <Server>
    <Name>WEB02</Name>
    <Host>10.20.30.42</Host>
    <User>deploy</User>
    <Password></Password>
    <KeyFile>~/.ssh/id_ed25519</KeyFile>
    <KnownHostsFile>~/.ssh/known_hosts</KnownHostsFile>
  </Server>
</Servers>
```

`Name` defaults to `Host`, and `Port` to 22. `KeyFile`, `StartPath` and `KnownHostsFile` are optional.

### Passwords and `{ASK}`

- **`{ASK}`** (recommended): the first time the server is opened in a run of DORI, from the ☁ menu, a
  typed `sftp://` path, a restored tab or a bookmark, DORI asks for the password, tries it right
  away (a wrong one is reported in the same box, so you can type it again), and keeps it in memory
  until DORI closes. It is never written to disk: not to `Configuration.xml`, not to rclone's config,
  and not to any log. **Forget server passwords** in the ☁ menu makes DORI ask again. If the
  password stops working while DORI is open (changed, or the account locked), DORI forgets it and
  asks again the next time you open the server.
- **A password in the file** works, but it sits there as plain text.
- **No password**: DORI logs in with `KeyFile`, or with keys loaded in your ssh-agent.

### Paths

A server path is the server's own absolute path: `sftp://APPSERVER01/var/app/drop` is `/var/app/drop`
on APPSERVER01. Type one into a panel's path box, bookmark it, or keep it open in a tab, just like a
local folder.

### How it works, and what it needs

Servers are reached through [rclone](https://rclone.org/)'s SFTP support, the same rclone DORI uses for
cloud storage. If rclone isn't installed, DORI offers to download its own copy the first time you open
a server (see [Step 1 — Install rclone](#step-1--install-rclone)). A server is described to rclone
afresh with every request (an "on the fly" remote), so nothing about it is added to rclone's config.
DORI hides passwords in the rclone Diagnostics dialog's request log and in error messages.

Without a **Known hosts file**, DORI (like rclone) doesn't check the server's host key, which is fine
on a trusted network. Set it to your `~/.ssh/known_hosts` (after connecting once with `ssh`) to have
the key checked.

## Cloud Storage (rclone)

DORI can browse cloud storage — Google Drive, OneDrive, Dropbox, S3, Box, and ~40 other providers — through [rclone](https://rclone.org/). Remotes you've configured in rclone appear as `cloud://<remote>/<path>` URIs you can type into any panel's path box just like a local path.

### How it works

- DORI launches a local `rclone rcd` daemon on a random `127.0.0.1` port and talks to it over HTTP with a per-session user/password.
- All provider authentication (OAuth tokens, API keys) is stored by rclone in its own config file — DORI never handles credentials directly.
- The daemon is launched lazily on the first cloud-path operation and shut down automatically when DORI closes.

### Step 1 — Install rclone

You have three broad choices for getting rclone onto your system. Pick whichever is easiest — DORI uses whichever it finds first on your PATH, falling back to its own private copy.

1. **Install system-wide with a package manager** (recommended if you already use one).
2. **Download the official binary** from rclone.org and put it on your PATH manually.
3. **Let DORI download it for you** — opens the rclone Diagnostics dialog and click **Install rclone**. DORI downloads the pinned version (v1.68.2) into its private data directory. No admin rights needed; doesn't affect anything else on your system.

#### macOS

| Method | Command |
|---|---|
| Homebrew | `brew install rclone` |
| MacPorts | `sudo port install rclone` |
| Official install script | `curl https://rclone.org/install.sh \| sudo bash` |
| Manual zip | [rclone.org/downloads](https://rclone.org/downloads/) → pick `rclone-vX.Y.Z-osx-amd64.zip` (Intel) or `rclone-vX.Y.Z-osx-arm64.zip` (Apple Silicon), extract, move `rclone` to `/usr/local/bin/` and `chmod +x` it |

#### Linux

| Distribution | Command |
|---|---|
| Debian / Ubuntu | `sudo apt install rclone` |
| Fedora / RHEL | `sudo dnf install rclone` |
| Arch / Manjaro | `sudo pacman -S rclone` |
| openSUSE | `sudo zypper install rclone` |
| Alpine | `sudo apk add rclone` |
| Any distro (always current) | `curl https://rclone.org/install.sh \| sudo bash` |
| Snap | `sudo snap install rclone` |

Distro packages can lag the upstream release by months. If you need the latest features, use the official install script or manual zip.

#### Windows

| Method | Command |
|---|---|
| winget | `winget install Rclone.Rclone` |
| Chocolatey | `choco install rclone` |
| Scoop | `scoop install rclone` |
| Manual zip | [rclone.org/downloads](https://rclone.org/downloads/) → pick `rclone-vX.Y.Z-windows-amd64.zip` (64-bit) or `rclone-vX.Y.Z-windows-386.zip` (32-bit), extract, copy `rclone.exe` somewhere on your `PATH` (e.g. `C:\Program Files\rclone\`) |

After a manual install on Windows, add the folder containing `rclone.exe` to your `PATH` environment variable (System Properties → Advanced → Environment Variables), then open a fresh terminal so it picks up the change.

#### Verify the install

Open a terminal and run:

```bash
rclone version
```

You should see output like `rclone v1.68.2` — the exact version will depend on your install method. If you get "command not found", either rclone isn't installed, or its location isn't on your `PATH`. DORI will still work in that case — just use the **Install rclone** button in the Diagnostics dialog to get a private copy.

#### Using DORI's built-in installer

If you skip the above and open a panel with `cloud://…`, DORI will throw a clear error telling you rclone isn't installed. Open the diagnostics dialog (bind any button's `<Content>` to `%RCLONEDIAG%`), click **Install rclone**, and watch the progress bar — DORI downloads the pinned binary for your OS and architecture, extracts it, and sets it up. Subsequent cloud operations work normally.

### Step 2 — Configure a remote

Remotes are set up interactively by running `rclone config` in a terminal. Each remote gets a short name — that's what you'll use in DORI as `cloud://<name>/`.

**Example: Google Drive**

```bash
rclone config
```

Answer the prompts:

| Prompt | Answer |
|---|---|
| e/n/d/r/c/s/q | `n` — new remote |
| name | `gdrive` (or whatever you'd like; remember, it's case-sensitive) |
| Storage | select **Google Drive** (usually `drive`) |
| client_id | blank (uses rclone's default) |
| client_secret | blank |
| scope | `1` (full access) |
| service_account_file | blank |
| Edit advanced config? | `n` |
| Use auto config? | `y` — opens your browser for OAuth |
| Configure this as a Shared Drive? | `n` (unless it is) |
| Keep this "gdrive" remote? | `y` |
| e/n/d/r/c/s/q | `q` |

rclone's [Google Drive docs](https://rclone.org/drive/) cover edge cases like shared drives, service accounts, and using your own OAuth client ID.

**Other providers:** rclone supports a long list. Setup follows the same shape — run `rclone config`, pick the provider, fill in provider-specific details. See:
- [OneDrive](https://rclone.org/onedrive/)
- [Dropbox](https://rclone.org/dropbox/)
- [S3](https://rclone.org/s3/)
- [Full provider list](https://rclone.org/overview/)

### Step 3 — Where `rclone.conf` lives

| Platform | Default config path |
|---|---|
| macOS / Linux | `~/.config/rclone/rclone.conf` |
| Windows | `%APPDATA%\rclone\rclone.conf` |

If `RCLONE_CONFIG` is set, rclone uses that path instead. DORI's embedded binary reads the same file as a system-installed rclone, so setup done with either works everywhere.

**If you only have DORI's embedded rclone** (no system install), invoke it directly:
- macOS: `~/Library/Application\ Support/DirOpusReImagined/rclone/rclone config`
- Linux: `~/.local/share/DirOpusReImagined/rclone/rclone config`
- Windows: `%LOCALAPPDATA%\DirOpusReImagined\rclone\rclone.exe config`

The Diagnostics dialog's **Binary** row shows the exact path on your system.

### Step 4 — Access cloud resources in DORI

1. Click either panel's path text box.
2. Type `cloud://<remote-name>/` — the leading part must match the remote name in `rclone.conf` exactly (case-sensitive).
3. Press Enter.
4. Browse as you would any local folder — double-click directories, use breadcrumbs, use the back button.

**Examples:**

| URI | Opens |
|---|---|
| `cloud://gdrive/` | Root of the `gdrive` remote |
| `cloud://gdrive/Photos/2024` | A subfolder |
| `cloud://dropbox/Work` | A different remote |
| `cloud://onedrive/Documents` | Yet another |

You can have one panel on a local path and the other on a cloud path — copy between them as usual.

### Diagnostics dialog

Bind a custom button in `Configuration.xml` to open the rclone diagnostics dialog:

```xml
<Button>
    <Name>LPButton1</Name>
    <Content>%RCLONEDIAG%</Content>
    <Background>DarkBlue</Background>
    <Foreground>White</Foreground>
</Button>
```

(`%RCLONEDIAG%` is a built-in command — any button whose `<Content>` is exactly that string triggers the dialog.)

The dialog shows:
- **Binary** — path to rclone (or "not installed"), with an Install button when missing
- **Running** / **Endpoint** — daemon state and local URL
- **Config** — path to `rclone.conf`
- **Configured remotes** — list of remote names with their `cloud://` URIs, read via rclone's `config/listremotes` API
- **Recent rc requests** — last 100 outgoing API calls (method, endpoint, JSON body, any error responses)
- **rclone daemon log** — live stdout/stderr from the background `rclone rcd` process

### Caveats

- Cloud listings have network latency — expect ~200 ms–1 s per directory hop depending on provider. The UI stays responsive during these calls.
- Subdirectory count and directory size columns are blank for cloud entries to avoid a round-trip per row (local entries still show these).
- Double-clicking a cloud **file** to launch it is not yet supported (download-to-temp-and-launch is planned).
- ZIP archive creation targeting a cloud path is not yet supported.

### Supported cloud providers & their settings

DORI browses any storage backend that [rclone](https://rclone.org/) supports — the **Add Cloud Remote** dialog lists them and prompts for exactly the fields shown below. The list is generated from the bundled rclone version; newer rclone builds may add more.

Notes that apply throughout:

- **OAuth providers** (Google Drive, OneDrive, Dropbox, Box, pCloud, and others): just click **Add** and sign in through your browser — there are no fields to fill. `client_id` / `client_secret` are optional and only needed if you want to use your own API application instead of rclone's.
- Fields marked **(required)** must be supplied; the rest are optional (sensible defaults, or credentials that can come from the environment).
- Only the common setup fields are shown here. Every backend has additional **advanced** options — see each provider's linked rclone docs page for the full reference.
- After adding a remote named `myremote`, open it in any panel with `cloud://myremote/`.

#### 1Fichier

rclone type: `fichier` · docs: https://rclone.org/fichier/

**Settings:**

- `api_key` — Your API Key, get it from https://1fichier.com/console/params.pl.

#### Akamai NetStorage

rclone type: `netstorage` · docs: https://rclone.org/netstorage/

**Settings:**

- `host` **(required)** — Domain+path of NetStorage host to connect to.
- `account` **(required)** — Set the NetStorage account name
- `secret` **(required)** — Set the NetStorage account secret/G2O key for authentication.

#### Amazon S3 & S3-compatible (AWS, Wasabi, MinIO, Cloudflare R2, DigitalOcean Spaces, Backblaze, Ceph, and many more)

rclone type: `s3` · docs: https://rclone.org/s3/

**Settings:**

- `provider` — Choose your S3 provider.
- `env_auth` — Get AWS credentials from runtime (environment variables or EC2/ECS meta data if no env vars).
- `access_key_id` — AWS Access Key ID.
- `secret_access_key` — AWS Secret Access Key (password).
- `region` — Region to connect to.
- `endpoint` — Endpoint for S3 API.
- `location_constraint` — Location constraint - must be set to match the Region.
- `acl` — Canned ACL used when creating buckets and storing or copying objects.
- `server_side_encryption` — The server-side encryption algorithm used when storing this object in S3.
- `sse_kms_key_id` — If using KMS ID you must provide the ARN of Key.
- `storage_class` — The storage class to use when storing new objects in S3.
- `ibm_api_key` — IBM API Key to be used to obtain IAM token
- `ibm_resource_instance_id` — IBM service instance id
- `bucket_object_lock_enabled` — Enable Object Lock when creating new buckets.

#### Backblaze B2

rclone type: `b2` · docs: https://rclone.org/b2/

**Settings:**

- `account` **(required)** — Account ID or Application Key ID.
- `key` **(required)** — Application Key.
- `hard_delete` — Permanently delete files on remote removal, otherwise hide files.

#### Box

rclone type: `box` · docs: https://rclone.org/box/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `box_config_file` — Box App config.json location
- `access_token` — Box App Primary Access Token
- `box_sub_type` — null

#### Citrix Sharefile

rclone type: `sharefile` · docs: https://rclone.org/sharefile/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `root_folder_id` — ID of the root folder.

#### Cloudinary

rclone type: `cloudinary` · docs: https://rclone.org/cloudinary/

**Settings:**

- `cloud_name` **(required)** — Cloudinary Environment Name
- `api_key` **(required)** — Cloudinary API Key
- `api_secret` **(required)** — Cloudinary API Secret
- `upload_prefix` — Specify the API endpoint for environments out of the US
- `upload_preset` — Upload Preset to select asset manipulation on upload

#### DOI datasets

rclone type: `doi` · docs: https://rclone.org/doi/

**Settings:**

- `doi` **(required)** — The DOI or the doi.org URL.

#### Drime

rclone type: `drime` · docs: https://rclone.org/drime/

**Settings:**

- `access_token` — API Access token

#### Dropbox

rclone type: `dropbox` · docs: https://rclone.org/dropbox/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.

#### Enterprise File Fabric

rclone type: `filefabric` · docs: https://rclone.org/filefabric/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `url` **(required)** — URL of the Enterprise File Fabric to connect to.
- `root_folder_id` — ID of the root folder.
- `permanent_token` — Permanent Authentication Token.

#### FileLu Cloud Storage

rclone type: `filelu` · docs: https://rclone.org/filelu/

**Settings:**

- `key` **(required)** — Your FileLu Rclone key from My Account

#### Filen

rclone type: `filen` · docs: https://rclone.org/filen/

**Settings:**

- `email` **(required)** — Email of your Filen account
- `password` **(required)** — Password of your Filen account
- `api_key` **(required)** — API Key for your Filen account

#### Files.com

rclone type: `filescom` · docs: https://rclone.org/filescom/

**Settings:**

- `site` — Your site subdomain (e.g. mysite) or custom domain (e.g. myfiles.customdomain.com).
- `username` — The username used to authenticate with Files.com.
- `password` — The password used to authenticate with Files.com.

#### FTP

rclone type: `ftp` · docs: https://rclone.org/ftp/

**Settings:**

- `host` **(required)** — FTP host to connect to.
- `user` — FTP username.
- `port` — FTP port number.
- `pass` — FTP password.
- `tls` — Use Implicit FTPS (FTP over TLS).
- `explicit_tls` — Use Explicit FTPS (FTP over TLS).

#### Gofile

rclone type: `gofile` · docs: https://rclone.org/gofile/

**Settings:**

- `access_token` — API Access token

#### Google Cloud Storage (this is not Google Drive)

rclone type: `google cloud storage` · docs: https://rclone.org/googlecloudstorage/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `project_number` — Project number.
- `user_project` — User project.
- `service_account_file` — Service Account Credentials JSON file path.
- `anonymous` — Access public buckets and objects without credentials.
- `object_acl` — Access Control List for new objects.
- `bucket_acl` — Access Control List for new buckets.
- `bucket_policy_only` — Access checks should use bucket-level IAM policies.
- `location` — Location for the newly created buckets.
- `storage_class` — The storage class to use when storing objects in Google Cloud Storage.
- `env_auth` — Get GCP IAM credentials from runtime (environment variables or instance meta data if no env vars).

#### Google Drive

rclone type: `drive` · docs: https://rclone.org/drive/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — Google Application Client Id
- `client_secret` — OAuth Client Secret.
- `scope` — Comma separated list of scopes that rclone should use when requesting access from drive.
- `service_account_file` — Service Account Credentials JSON file path.

#### Google Photos

rclone type: `google photos` · docs: https://rclone.org/googlephotos/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `read_only` — Set to make the Google Photos backend read only.

#### Hadoop distributed file system

rclone type: `hdfs` · docs: https://rclone.org/hdfs/

**Settings:**

- `namenode` **(required)** — Hadoop name nodes and ports.
- `username` — Hadoop user name.

#### HiDrive

rclone type: `hidrive` · docs: https://rclone.org/hidrive/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `scope_access` — Access permissions that rclone should use when requesting access from HiDrive.

#### HTTP

rclone type: `http` · docs: https://rclone.org/http/

**Settings:**

- `url` **(required)** — URL of HTTP host to connect to.
- `no_escape` — Do not escape URL metacharacters in path names.

#### Huawei Drive

rclone type: `huaweidrive` · docs: https://rclone.org/huaweidrive/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.

#### iCloud Drive and Photos

rclone type: `iclouddrive` · docs: https://rclone.org/iclouddrive/

**Settings:**

- `service` **(required)** — iCloud service to use.
- `apple_id` **(required)** — Apple ID.
- `password` **(required)** — Password.

#### ImageKit.io

rclone type: `imagekit` · docs: https://rclone.org/imagekit/

**Settings:**

- `endpoint` **(required)** — You can find your ImageKit.io URL endpoint in your [dashboard](https://imagekit.io/dashboard/developer/api-keys)
- `public_key` **(required)** — You can find your ImageKit.io public key in your [dashboard](https://imagekit.io/dashboard/developer/api-keys)
- `private_key` **(required)** — You can find your ImageKit.io private key in your [dashboard](https://imagekit.io/dashboard/developer/api-keys)

#### Internet Archive

rclone type: `internetarchive` · docs: https://rclone.org/internetarchive/

**Settings:**

- `access_key_id` — IAS3 Access Key.
- `secret_access_key` — IAS3 Secret Key (password).
- `item_derive` — Whether to trigger derive on the IA item or not. If set to false, the item will not be derived by IA upon upload.

#### Internxt Drive

rclone type: `internxt` · docs: https://rclone.org/internxt/

**Settings:**

- `email` **(required)** — Email of your Internxt account.
- `pass` **(required)** — Password.

#### Jottacloud

rclone type: `jottacloud` · docs: https://rclone.org/jottacloud/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.

#### Koofr, Digi Storage and other Koofr-compatible storage providers

rclone type: `koofr` · docs: https://rclone.org/koofr/

**Settings:**

- `provider` — Choose your storage provider.
- `endpoint` **(required)** — The Koofr API endpoint to use.
- `user` **(required)** — Your user name.
- `password` **(required)** — Your password for rclone generate one at https://app.koofr.net/app/admin/preferences/password.
- `password` **(required)** — Your password for rclone generate one at https://storage.rcs-rds.ro/app/admin/preferences/password.
- `password` **(required)** — Your password for rclone (generate one at your service's settings page).

#### Linkbox

rclone type: `linkbox` · docs: https://rclone.org/linkbox/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `token` **(required)** — Token from https://www.linkbox.to/admin/account
- `email` **(required)** — Email for login
- `password` **(required)** — Password for login

#### Mail.ru Cloud

rclone type: `mailru` · docs: https://rclone.org/mailru/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `user` **(required)** — User name (usually email).
- `pass` **(required)** — Password.
- `speedup_enable` — Skip full upload if there is another file with same data hash.

#### Mega

rclone type: `mega` · docs: https://rclone.org/mega/

**Settings:**

- `user` **(required)** — User name.
- `pass` **(required)** — Password.
- `2fa` — The 2FA code of your MEGA account if the account is set up with one

#### Microsoft Azure Blob Storage

rclone type: `azureblob` · docs: https://rclone.org/azureblob/

**Settings:**

- `account` — Azure Storage Account Name.
- `env_auth` — Read credentials from runtime (environment variables, CLI or MSI).
- `key` — Storage Account Shared Key.
- `sas_url` — SAS URL for container level access only.
- `connection_string` — Storage Connection String.
- `tenant` — ID of the service principal's tenant. Also called its directory ID.
- `client_id` — The ID of the client in use.
- `client_secret` — One of the service principal's client secrets
- `client_certificate_path` — Path to a PEM or PKCS12 certificate file including the private key.
- `client_certificate_password` — Password for the certificate file (optional).

#### Microsoft Azure Files

rclone type: `azurefiles` · docs: https://rclone.org/azurefiles/

**Settings:**

- `account` — Azure Storage Account Name.
- `env_auth` — Read credentials from runtime (environment variables, CLI or MSI).
- `key` — Storage Account Shared Key.
- `sas_url` — SAS URL for container level access only.
- `connection_string` — Storage Connection String.
- `tenant` — ID of the service principal's tenant. Also called its directory ID.
- `client_id` — The ID of the client in use.
- `client_secret` — One of the service principal's client secrets
- `client_certificate_path` — Path to a PEM or PKCS12 certificate file including the private key.
- `client_certificate_password` — Password for the certificate file (optional).
- `share_name` — Azure Files Share Name.

#### Microsoft OneDrive

rclone type: `onedrive` · docs: https://rclone.org/onedrive/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `region` — Choose national cloud region for OneDrive.
- `tenant` — ID of the service principal's tenant. Also called its directory ID.

#### OpenDrive

rclone type: `opendrive` · docs: https://rclone.org/opendrive/

**Settings:**

- `username` **(required)** — Username.
- `password` **(required)** — Password.

#### OpenStack Swift (Rackspace Cloud Files, Blomp Cloud Storage, Memset Memstore, OVH)

rclone type: `swift` · docs: https://rclone.org/swift/

**Settings:**

- `env_auth` — Get swift credentials from environment variables in standard OpenStack form.
- `user` — User name to log in (OS_USERNAME).
- `key` — API key or password (OS_PASSWORD).
- `auth` — Authentication URL for server (OS_AUTH_URL).
- `user_id` — User ID to log in - optional - most swift systems use user and leave this blank (v3 auth) (OS_USER_ID).
- `domain` — User domain - optional (v3 auth) (OS_USER_DOMAIN_NAME)
- `tenant` — Tenant name - optional for v1 auth, this or tenant_id required otherwise (OS_TENANT_NAME or OS_PROJECT_NAME).
- `tenant_id` — Tenant ID - optional for v1 auth, this or tenant required otherwise (OS_TENANT_ID).
- `tenant_domain` — Tenant domain - optional (v3 auth) (OS_PROJECT_DOMAIN_NAME).
- `region` — Region name - optional (OS_REGION_NAME).
- `storage_url` — Storage URL - optional (OS_STORAGE_URL).
- `auth_token` — Auth Token from alternate authentication - optional (OS_AUTH_TOKEN).
- `application_credential_id` — Application Credential ID (OS_APPLICATION_CREDENTIAL_ID).
- `application_credential_name` — Application Credential Name (OS_APPLICATION_CREDENTIAL_NAME).
- `application_credential_secret` — Application Credential Secret (OS_APPLICATION_CREDENTIAL_SECRET).
- `auth_version` — AuthVersion - optional - set to (1,2,3) if your auth URL has no version (ST_AUTH_VERSION).
- `endpoint_type` — Endpoint type to choose from the service catalogue (OS_ENDPOINT_TYPE).
- `storage_policy` — The storage policy to use when creating a new container.

#### Oracle Cloud Infrastructure Object Storage

rclone type: `oracleobjectstorage` · docs: https://rclone.org/oracleobjectstorage/

**Settings:**

- `provider` **(required)** — Choose your Auth Provider
- `namespace` **(required)** — Object storage namespace
- `compartment` — Specify compartment OCID, if you need to list buckets.
- `region` **(required)** — Object storage Region
- `endpoint` — Endpoint for Object storage API.
- `config_file` — Path to OCI config file
- `config_profile` — Profile name inside the oci config file

#### Pcloud

rclone type: `pcloud` · docs: https://rclone.org/pcloud/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.

#### PikPak

rclone type: `pikpak` · docs: https://rclone.org/pikpak/

**Settings:**

- `user` **(required)** — Pikpak username.
- `pass` **(required)** — Pikpak password.

#### Pixeldrain Filesystem

rclone type: `pixeldrain` · docs: https://rclone.org/pixeldrain/

**Settings:**

- `api_key` — API key for your pixeldrain account.
- `root_folder_id` — Root of the filesystem to use.

#### premiumize.me

rclone type: `premiumizeme` · docs: https://rclone.org/premiumizeme/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.

#### Proton Drive

rclone type: `protondrive` · docs: https://rclone.org/protondrive/

**Settings:**

- `username` **(required)** — The username of your proton account
- `password` **(required)** — The password of your proton account.
- `2fa` — The 2FA code
- `otp_secret_key` — The OTP secret key

#### Put.io

rclone type: `putio` · docs: https://rclone.org/putio/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.

#### QingCloud Object Storage

rclone type: `qingstor` · docs: https://rclone.org/qingstor/

**Settings:**

- `env_auth` — Get QingStor credentials from runtime.
- `access_key_id` — QingStor Access Key ID.
- `secret_access_key` — QingStor Secret Access Key (password).
- `endpoint` — Enter an endpoint URL to connection QingStor API.
- `zone` — Zone to connect to.

#### Quatrix by Maytech

rclone type: `quatrix` · docs: https://rclone.org/quatrix/

**Settings:**

- `api_key` **(required)** — API key for accessing Quatrix account
- `host` **(required)** — Host name of Quatrix account

#### seafile

rclone type: `seafile` · docs: https://rclone.org/seafile/

**Settings:**

- `url` **(required)** — URL of seafile host to connect to.
- `user` **(required)** — User name (usually email address).
- `pass` — Password.
- `2fa` — Two-factor authentication ('true' if the account has 2FA enabled).
- `library` — Name of the library.
- `library_key` — Library password (for encrypted libraries only).

#### Shade FS

rclone type: `shade` · docs: https://rclone.org/shade/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `drive_id` **(required)** — The ID of your drive, see this in the drive settings. Individual rclone configs must be made per drive.
- `api_key` **(required)** — An API key for your account.

#### Sia Decentralized Cloud

rclone type: `sia` · docs: https://rclone.org/sia/

**Settings:**

- `api_url` — Sia daemon API URL, like http://sia.daemon.host:9980.
- `api_password` — Sia Daemon API Password.

#### SMB / CIFS

rclone type: `smb` · docs: https://rclone.org/smb/

**Settings:**

- `host` **(required)** — SMB server hostname to connect to.
- `user` — SMB username.
- `port` — SMB port number.
- `pass` — SMB password.
- `domain` — Domain name for NTLM authentication.
- `spn` — Service principal name.
- `use_kerberos` — Use Kerberos authentication.

#### SSH/SFTP

rclone type: `sftp` · docs: https://rclone.org/sftp/

**Settings:**

- `host` **(required)** — SSH host to connect to.
- `user` — SSH username.
- `port` — SSH port number.
- `pass` — SSH password, leave blank to use ssh-agent.
- `key_pem` — Raw PEM-encoded private key.
- `key_file` — Path to PEM-encoded private key file.
- `key_file_pass` — The passphrase to decrypt the PEM-encoded private key file.
- `pubkey` — SSH public certificate for public certificate based authentication.
- `pubkey_file` — Optional path to public key file.
- `key_use_agent` — When set forces the usage of the ssh-agent.
- `use_insecure_cipher` — Enable the use of insecure ciphers and key exchange methods.
- `disable_hashcheck` — Disable the execution of SSH commands to determine if remote file hashing is available.
- `ssh` — Path and arguments to external ssh binary.

#### Storj Decentralized Cloud Storage

rclone type: `storj` · docs: https://rclone.org/storj/

**Settings:**

- `provider` — Choose an authentication method.
- `access_grant` — Access grant.
- `satellite_address` — Satellite address.
- `api_key` — API key.
- `passphrase` — Encryption passphrase.

#### Sugarsync

rclone type: `sugarsync` · docs: https://rclone.org/sugarsync/

**Settings:**

- `app_id` — Sugarsync App ID.
- `access_key_id` — Sugarsync Access Key ID.
- `private_access_key` — Sugarsync Private Access Key.
- `hard_delete` — Permanently delete files if true

#### Uloz.to

rclone type: `ulozto` · docs: https://rclone.org/ulozto/

**Settings:**

- `app_token` — The application token identifying the app. An app API key can be either found in the API
- `username` — The username of the principal to operate as.
- `password` — The password for the user.

#### WebDAV

rclone type: `webdav` · docs: https://rclone.org/webdav/

**Settings:**

- `url` **(required)** — URL of http host to connect to.
- `vendor` — Name of the WebDAV site/service/software you are using.
- `user` — User name.
- `pass` — Password.
- `bearer_token` — Bearer token instead of user/pass (e.g. a Macaroon).

#### Yandex Disk

rclone type: `yandex` · docs: https://rclone.org/yandex/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.

#### Zoho

rclone type: `zoho` · docs: https://rclone.org/zoho/

**Authentication:** OAuth — click **Add** and sign in through your browser (no fields required). `client_id` / `client_secret` optional.

**Settings:**

- `client_id` — OAuth Client Id.
- `client_secret` — OAuth Client Secret.
- `region` — Zoho region to connect to.

## Building

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later

Verify your installation:

```bash
dotnet --version
```

### Clone the Repository

```bash
git clone https://github.com/Harlock123/DirOpusReImagined.git
cd DirOpusReImagined
```

### Build

```bash
dotnet build
```

The compiled output will be in `bin/Debug/net10.0/`.

### Run

```bash
dotnet run
```

Or run the compiled binary directly:

```bash
./bin/Debug/net10.0/DirOpusReImagined
```

On Windows:

```cmd
bin\Debug\net10.0\DirOpusReImagined.exe
```

### Publish All Platforms (Single-File Executables)

Build scripts are included that produce self-contained, single-file executables for all 6 supported platforms. No .NET runtime needed on the target machine.

**On macOS/Linux:**
```bash
./publish-all.sh
```

**On Windows (PowerShell):**
```powershell
.\publish-all.ps1
```

Output goes to `publish/<platform>/`:

| Platform | Runtime ID | Output |
|---|---|---|
| Windows Intel/AMD 64-bit | `win-x64` | `publish/win-x64/DirOpusReImagined.exe` |
| Windows Intel/AMD 32-bit | `win-x86` | `publish/win-x86/DirOpusReImagined.exe` |
| Windows ARM | `win-arm64` | `publish/win-arm64/DirOpusReImagined.exe` |
| macOS Intel | `osx-x64` | `publish/osx-x64/DirOpusReImagined.app` |
| macOS Apple Silicon | `osx-arm64` | `publish/osx-arm64/DirOpusReImagined.app` |
| Linux Intel/AMD | `linux-x64` | `publish/linux-x64/DirOpusReImagined` |
| Linux ARM | `linux-arm64` | `publish/linux-arm64/DirOpusReImagined` |

The `publish-all.sh` and `publish-all.ps1` scripts also produce per-platform zip files in `dist/` suitable for attaching to a GitHub release (`DirOpusReImagined-<version>-<rid>.zip`).

For macOS, `publish-all.sh` makes `DirOpusReImagined.app` (the icon and `packaging/macos/Info.plist`, with the config, bookmarks and `Assets` in `Contents/Resources`) and, on a Mac, signs it ad hoc; Apple silicon won't run an unsigned one, so build the macOS zips on a Mac (CI does, on a `macos-15` runner). `publish-all.ps1` still makes plain folders for macOS.

The app icon is drawn in `Assets/AppIcon.svg` (and `Assets/AppIcon-small.svg` for 16–24 px); `Assets/make-icons.sh` renders `AppIcon.ico`, `AppIcon.png` and `AppIcon.icns` from them.

### Publish a Single Platform

To build for just one platform:

```bash
dotnet publish -c Release -r <runtime-id> --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true \
    -o publish/<runtime-id>
```

Replace `<runtime-id>` with one of: `win-x64`, `win-x86`, `win-arm64`, `osx-x64`, `osx-arm64`, `linux-x64`, `linux-arm64`.

### Configuration

Make sure `Configuration.xml` is in the same directory as the executable when running. The application looks for it in the following order:

1. The current working directory
2. Platform-specific locations:
   - **Linux/Unix**: `~/.config/dori/Configuration.xml`
   - **macOS**: `~/Library/Application Support/dori/Configuration.xml`
   - **Windows**: `%APPDATA%\dori\Configuration.xml`

The `Assets` folder (containing button icons) must also be present alongside the executable.

### Opening in an IDE

- **JetBrains Rider**: Open `DirOpusReImagined.sln`
- **Visual Studio**: Open `DirOpusReImagined.sln`
- **VS Code**: Open the project folder and install the C# Dev Kit extension

## Changelog

Notable changes, most recent first. Dates reflect when the work was implemented.

### 0.3.0.0 (2026-12-22) — An app icon, a macOS app and install-desktop
- **DORI has its own icon** — its two file panels with a file being copied across — in the Windows `.exe`, on every window, in the macOS app and in the Linux launcher.
- **macOS: `DirOpusReImagined.app`**, built and signed (ad hoc) on a Mac, so Finder and the Dock show it with its icon and it opens without a Terminal window. Its settings and bookmarks live in `~/Library/Application Support/dori/`; the first start puts the defaults there. See [Install](#install) for the one-time **Open Anyway** step.
- **Linux: `DirOpusReImagined install-desktop`** adds DORI to the app launcher with its icon (`uninstall-desktop` removes it); the entry made by Open Folders in DORI from Other Programs now uses the icon too, and docks match DORI's windows to it.
- **`--version`** (or `-v`) prints the version and exits.
- Version 0.3.0 rather than 0.2.0: an old 2023 tag already has that name.

### 0.1.38.0 (2026-12-14) — Linux servers kept in Configuration.xml, {ASK} passwords & a user guide
- **Linux servers (SFTP).** Either panel can open a folder on a Linux (or any SSH) server as `sftp://<name>/<path>`, and files copy, move, compare and sync between it and the other panel like any other folder. Unlike Connect to Server, which saves an rclone remote, these servers are kept in a new `<Servers>` section of `Configuration.xml` (name, host, port, user, password, and optionally a key file, start folder and known-hosts file).
- **`{ASK}` passwords.** A server whose password is `{ASK}` asks for it the first time it is opened in each run, checks it on the spot, and keeps it only in memory, so passwords needn't sit in a config file. A server with no password logs in with a key file or ssh-agent.
- **The ☁ button lists your servers** above Connect to Server and your cloud remotes, and **Linux servers…** (also the new `%SERVERS%` button action) opens a dialog to add, edit, test and remove them and open one in either panel.
- **Passwords are hidden** in the rclone Diagnostics request log and in error messages.
- **Copy destinations on servers, clouds and archives use `/` on Windows too**, rather than gaining a `\` before the file name.
- **Fix: rclone on the PATH is found on Linux systems without `which`** (Arch, Omarchy and others). DORI now searches the PATH itself.
- **A PDF user guide** ([docs/manual](docs/manual/DORI-User-Guide.pdf)) with pictures, also shipped in every download and attached to every release.

### 0.1.37.0 (2026-11-17) — Scripts, previous versions, similar photos, PDF tools and more
- **Scripts and remote control**: a small command language (go, select, copy, if exists…) for buttons (`%SCRIPT%`), the Run Script window, and other programs (`DORI --cmd "…"`, `DORI --script file.dori`) talking to the running DORI.
- **Previous versions** from Btrfs (snapper, Timeshift), ZFS, Time Machine and Windows shadow copies: view, compare, browse, restore a copy or restore in place.
- **Find similar photos**: resized copies, re-saved JPEGs and burst shots, grouped with the best first, the rest marked and trashed in one go.
- **Remove photo details**: take out the location, or everything, from JPEG, PNG and WebP photos before sharing, without touching the picture.
- **PDF tools**: merge, split, take out pages and turn pages, into new files (PDFsharp 6.2, MIT).
- **Archives**: create .tar.zst, .tar.xz (with xz) and .7z (with 7-Zip, optionally with a password); browse .tar.xz and .tar.zst; **Extract Here** and **Test Archive**.
- **As administrator**: delete, copy, move, rename and make folders where you lack permission, and save from the viewer, after the system's password prompt.
- **Cloud**: copy a share link to a cloud file; mount a remote as a drive other programs can open.
- **Settings**: export and import everything as one .zip; keep settings with the program (portable) or in your user folder.
- **Translations and accessibility**: menus, buttons and dialogs in German, French and Spanish; screen readers hear the panels and the row under the cursor; a High Contrast theme.

### 0.1.36.0 (2026-11-17) — Find and replace, trash, slideshow, hex editor, servers and more
- **Find and replace in files** (Ctrl/Cmd+Shift+H): plain text, whole words or regular expressions across a selection or folder, with a preview of every changed line, only ticked files changed, and undo.
- **Trash**: see what's in the system trash, put items back where they came from, delete them for good, or empty it.
- **Viewer and slideshow**: ◀ ▶ (and the arrow keys) step through the panel's files in the F3 viewer; a full-screen slideshow of a folder's pictures with keys to label (1–7), delete to the trash and turn them.
- **Folders from other programs**: `DORI /folder` and other programs' "open" go to the running DORI as a new tab; Linux gets an "Open With → DORI" entry (optionally the default for folders), Windows an "Open in DORI" Explorer menu item.
- **Connect to Server**: SFTP, SMB, FTP and WebDAV servers from an address and login, saved as rclone remotes.
- **Drives and devices**: free space in the drive menu, a Drives and Devices window, eject for USB sticks, cards and discs, and an offer to open a drive when it's plugged in. System mounts such as `/proc/sys/fs/binfmt_misc` no longer appear as drives.
- **Check for updates** from GitHub, by hand or once a day (off until turned on).
- **Labels on the files**: on Linux and macOS, colour labels and tags are kept on the files too (Dolphin's tags, Finder tags), so other programs see them and DORI sees theirs.
- **Convert audio and video** with ffmpeg: MP3, AAC, Opus, FLAC, WAV, MP4, WebM or GIF, a part cut out, a smaller picture size; run in the operations queue.
- **Hex editor** (Shift+F3): whole files of any size, go to, find text or bytes, change bytes in place with undo.

### 0.1.35.0 (2026-11-16) — Folder tree, command line, password zips, disk images and more
- **Drag and drop with other programs**: drop files from other apps onto a panel to copy them in (Shift moves); files dragged out of a panel carry the system's file list for other programs.
- **Folder tree** beside each panel (Ctrl/Cmd+Shift+T, or the Tree button), following the panel.
- **Rename by file details**: `%TAKEN%` (photo date), `%DATE%`, `%EXT%`, `%FOLDER%` and music tags (`%ARTIST%`, `%TRACK%`…), with date formats.
- **Password-protected archives**: encrypted .zip, .7z and .rar open after asking for the password, and the zip buttons can make AES-256 password zips.
- **Quick edit** in the F3 viewer: change and save text files, including inside .zip and .tar archives and in the cloud.
- **Command line** under the panels: run a command in the active panel's folder with the button tokens, output in a window.
- **Saved sync jobs**: named one-way, mirror or two-way syncs, run by hand, from the command palette, or every day at a set time.
- **Disk images**: browse .iso files (ISO 9660, Joliet, UDF) like folders and copy files out.
- **Go to Folder** (Ctrl/Cmd+G) across bookmarks, tabs, recent folders and catalogues; Ctrl/Cmd+1…9 go to bookmarks.
- **Clipboard on Linux**: files copied in DORI no longer offer KDE apps a file list that Avalonia 11.3 sends empty or cut short (which could have pasted only some of the files); GNOME-style file managers are unaffected.

### 0.1.34.0 (2026-11-16) — Clipboard, folder rules, catalogues, nested archives and more
- **Copy, cut and paste files with other file managers** (Ctrl/Cmd+C, X, V, or right-click): files copied here paste in Explorer, Finder and Files, and the other way round, through the copy queue.
- **Natural sort**: `file2` before `file10`. On by default; can be turned off under Display in Edit Buttons….
- **Folder sizes that stay** (Ctrl/Cmd+Shift+S): measured sizes survive refreshes, sort by Size orders the folders, and the status bar counts selected folders.
- **Export Listing** (right-click → File Tools): the panel's rows as CSV, tab-separated, text or HTML, with exact bytes and full paths.
- **Folder rules** (right-click → File Tools): move, copy, trash, label or tag files in a folder by name and age, by hand or watching the folder.
- **Disk catalogues** (right-click → File Tools): browse and search a drive's contents while it's unplugged, and see what changed when it's back.
- **Speed limit and Start Later** in the File Operations window, for local copies and cloud transfers.
- **Archives inside archives** open, and changes to them are offered back into the outer archive.
- **Video frames** in the preview and Thumbnails view when ffmpeg is installed.
- **Securely Delete** (right-click → File Tools): overwrite, then delete — with a clear note on where that can't be relied on.
- Undo now moves colour labels and tags back when it reverses a rename or move.
- The speed shown when a copy resumes from a kept part no longer jumps up at the start.

### 0.1.33.0 (2026-11-16) — Disk usage, labels, git status, image tools, split & join and more
- **Disk usage** (right-click → Disk Usage…): what takes the space under a folder, largest first with bars; open folders to dig in, and go to any item in the panel.
- **Edits saved back into archives.** A file opened from inside a .zip or .tar in another program is watched, and when it is saved DORI offers to put it back into the archive.
- **Verify copies** now also checks copies into and out of archives.
- **Large copies carry on where they stopped.** Files are copied as `name.dori-part` and renamed when complete; a cancelled or failed copy keeps its part, and Retry (or copying again) continues from there after checking it.
- **Synced browsing** (⇄ Follow): the other panel follows into folders of the same name and back up.
- **Colour labels and tags** (right-click → Label): tinted rows, a Tags column, and `tag:name` in the filter box. Kept in `Labels.xml`, and moved with files DORI renames or moves.
- **Git status column**: Modified, Staged, Untracked, Ignored and so on for each file inside a git work tree, and the strongest state for folders.
- **Image tools** (right-click → File Tools): shrink, convert to JPEG/PNG/WebP and turn a batch of pictures, standing sideways photos upright, into new files.
- **`%ASK%` button token**: a button can ask for a value (`%ASK:Commit message%`) before it runs.
- **Split and join files** (right-click → File Tools): numbered pieces of any size with a `.sha256` file, and joining that checks the result.
- Message boxes grow to fit longer messages instead of cutting them off.

### 0.1.32.0 (2026-11-15) — Upright thumbnails
- **Thumbnails of photos taken with the camera on its side now show upright**, as the viewer and preview window already did. Thumbnails cached sideways by earlier versions are made again the first time each folder is shown.

### 0.1.31.0 (2026-11-15) — Undo deletes, compare files, flat view, duplicates, palette and more
- **Undo deletes.** Ctrl/Cmd+Z after a delete to the trash puts the items back where they were. DORI now notes where each item lands in the trash (the trash folders on Linux, including those on other drives; the Recycle Bin on Windows; Finder's Trash on macOS), never restores over something new, and lists anything no longer in the trash.
- **Compare two files** side by side (right-click → Compare Files…): changed, removed and added lines coloured, next/previous change, swap sides, ignore whitespace. Uses the same line matching as `diff`; files that aren't text are compared byte by byte.
- **Flat view** (the Flat button, right-click, or Ctrl/Cmd+Shift+F): every file in a folder and all the folders below it in one list, named by path, to sort, filter, select and copy across a whole tree. Copies keep each file's sub-folder.
- **Changeable keyboard shortcuts.** Any panel command can be given different keys, or none, in a `<Shortcuts>` section of `Configuration.xml`; the README lists every command.
- **Saved layouts** (Layouts ▾): both panels' tabs, columns, view and the button bank, saved under a name and restored in one click.
- **Find duplicate files** (right-click → Find Duplicates…): by size, then the first 64 KB, then SHA-256; mark all but the oldest, newest or shortest-path copy, then delete to the trash (undoable).
- **Saved filters** (the ▾ beside each filter box), and filters with several patterns (`*.cs;*.axaml`).
- **Command palette** (Ctrl/Cmd+Shift+A, or Commands…): find and run any command, any button in any bank, a saved layout or a saved filter by typing part of its name.
- **Set dates and permissions** on a whole selection (right-click): modified date and time, permissions in `chmod` notation (`755`, `u+x,go-w`, `u=rwX`) on Linux and macOS, or read-only on Windows, optionally for everything inside selected folders.
- **Photo details** in the viewer and preview window: camera, lens, date taken, exposure, flash and GPS position from EXIF (JPEG, TIFF, PNG, WebP), and photos taken with the camera on its side are shown upright.
- New screenshots of the main window in all four themes.

### 0.1.30.0 (2026-11-15) — Full command-button labels on hover
- **A command-button label cut short with "…" now shows in full when you hover over the button,** above the button's own tooltip if it has one. Buttons whose label fits behave as before.
- Buttons with a label but no command now show their label on hover too; before, they never showed a tooltip.

### 0.1.29.0 (2026-11-15) — Panel frame and button label fixes
- **Fixed: the active-panel frame stayed at its old size after the window was resized,** leaving a stray blue line across the panel until something redrew it. The panels drew from their size as last measured on screen, which updates a moment after a resize. They now use the size they were just given. The same fix applies to the thumbnail layout and to scrolling (how far you can scroll sideways, and how far Page Up / Page Down moves).
- **Fixed: command-button labels were cut off in short windows.** The buttons had padding above and below the text that left no room for it once the rows got thin. A label too long for its button now ends in "…" instead of being cut mid-letter.

### 0.1.28.0 (2026-11-15) — Archive writing, search, undo, checksums, button banks and more
- **Write into archives.** Copy or move files and folders into .zip, .tar, .tar.gz and .tgz archives, and delete, rename and make folders inside them. Each operation rewrites the archive once, into a temporary file that replaces the original only when complete, so a failure or cancel leaves it untouched. 7z and RAR stay read-only.
- **Fixed: copying and moving to or from cloud folders and archives** had failed since 0.1.19, because a path tidy-up turned `cloud://` into `cloud:/`.
- **Banks of command buttons.** Keep as many sets of the 36 buttons as you like, switched with tabs above them, the mouse wheel, or Alt+PageUp/PageDown. The button editor adds, renames, reorders and deletes banks. Existing config files read as one bank.
- **Search inside files** from the **Find** button: a name pattern, optional text to look for, live results, and a jump to any file found.
- **Undo** renames and moves with Ctrl/Cmd+Z. It checks the disk first and never overwrites.
- **Checksums** (right-click → Checksums…): compute MD5/SHA-1/SHA-256/SHA-512, compare, save and verify in the coreutils formats.
- **Recent folders** — the ◷ button (or Alt+↓) lists the folders either panel has shown, kept between sessions.
- **Choose which columns each panel shows** by right-clicking the header.
- **Symbolic links** show as links, can be followed or made from the right-click menu, and are copied as links. Folder walks no longer follow linked folders, so a link back to a parent can't loop forever.
- **Pause, resume and retry** queued operations; a retry runs only what didn't finish.
- **Refresh** with Ctrl/Cmd+R, and local folders now refresh by themselves when other programs change them.
- **Create Archive rebuilt**: .zip, .tar.gz or .tar, with a choice of compression, progress and Cancel.
- **Fixed** horizontal scrolling in the file panels, and a race in the archive entry cache.
- Moved to **.NET 10**; added an **xUnit test suite** (480+ tests), a GitHub Actions build that publishes every platform, and an MIT licence.

### 0.1.27.0 (2026-09-02) — Live preview window, image previews & a preview provider layer
- **Live preview window (F9).** A preview window that **follows the keyboard cursor**: move through a panel and it re-points itself at each file, rather than opening one file at a time. It tracks whichever panel you are driving, so switching panels retargets it without a second keystroke. It is a window rather than a docked pane, so it costs the file panels no space and can be sized and placed freely — including on a second monitor.
- **It does not steal keyboard focus,** so the arrow keys keep driving the panel while the preview updates. (`ShowActivated = false` alone turned out not to be enough — several window managers focus a newly mapped window regardless — so the main window takes its focus back explicitly.)
- **Refreshes are debounced** (200 ms) and in-flight reads are cancelled when the cursor moves on, so holding an arrow key scrolls a folder without reading every file it passes over.
- **Cloud files are never read automatically.** Arrowing through a remote folder would otherwise download each file in turn; the preview says so and leaves it to **F3** to open one deliberately.
- **Images now preview.** The viewer renders jpg/jpeg/png/gif/bmp/webp/ico/tiff alongside text and hex, reporting the source dimensions, format and file size. This applies to **F3** as well as the preview window.
- **Large images can no longer exhaust memory.** Dimensions are read from the file header rather than by decoding, so anything wider than 2048px is decoded straight down to that width — a 100-megapixel photo costs a few megabytes instead of the ~400 MB its full-resolution buffer would take.
- **New preview provider layer.** Preview content now comes from a small registry of providers (`FileSystem/Preview/`), chosen by **magic-number detection rather than file extension**, so a renamed or extension-less file still previews correctly. Adding a format — an archive listing, DOCX text, a PDF info card — means writing one provider class and registering it; the viewer needs no changes. Every file falls back to a text/hex preview, so nothing is ever left blank.
- **One viewer instead of two.** The unused `ImageViewer` window has been removed and the `<UseIntegratedImageViewer>` setting now opens the standard viewer, which already renders images. That setting was previously parsed but never acted on, so the integrated viewer was unreachable; it is now wired to double-click and remains **off by default**, leaving images going to the system default application unless you turn it on.
- **Syntax-highlighted text previews.** Recognised source files are coloured and line-numbered, covering ~70 extensions across 38 languages, via [SyntaxColorizer](https://github.com/Harlock123/SyntaxColorizer). The palette follows the app theme — Solarized Light/Dark, Dracula and Nord map to the matching syntax theme exactly, and plain Light/Dark fall back to the Visual Studio palettes. Files over 100 KB, and types with no known language, stay plain text so that tokenising cannot slow down arrow-key navigation.
- **The preview window remembers its size and position** across sessions (`<PreviewWidth>` / `<PreviewHeight>` / `<PreviewX>` / `<PreviewY>`), rather than resetting each time it is toggled. A saved position is validated against the screens actually present before it is used, so a window last closed on a monitor that is no longer attached does not reopen off-screen.
- **Media tag previews.** MP3, FLAC, WAV, MP4/M4A, Ogg, AVI, Matroska and WebM files now preview as their tags and stream details — title, artist, album, year, track, genre, duration, sample rate, channels and bitrate. Read natively with no new dependency: ID3v2 (2.2/2.3/2.4) with an ID3v1 fallback, FLAC metadata blocks, ISO base-media atoms, RIFF chunks and Ogg Vorbis/Opus headers are each a short, stable header. Nothing decodes audio, so the cost does not scale with the length of the track, and MP3 duration uses the Xing/Info frame count when present rather than estimating from the file size. AVI additionally reports resolution, frame rate and the video/audio codecs, naming the common FourCCs (`FMP4`, `DX50`, `XVID` and friends all being MPEG-4 Part 2) while keeping the raw code. Matroska and WebM are read through their EBML tree — resolution, codecs, channels, sample rate and tags — and are told apart by their DocType, since the two share a magic number.
- **Office and OpenDocument previews.** `.docx`, `.xlsx`, `.pptx` and their `.odt`/`.ods`/`.odp` equivalents now preview as their content: Word paragraphs as text, spreadsheet cells as an aligned grid (shared strings resolved, gaps in the row preserved), and presentations as a slide-by-slide outline. No new dependency — these formats are ZIP containers of XML, both of which the app already reads, and the parts are fetched through the archive layer so the entry cache is shared. Parsing ignores XML namespaces and matches element names, which keeps it working across OOXML versions and between Office and OpenDocument.
- **Archive listings.** Selecting a ZIP, 7z, RAR, TAR or compressed tarball now shows what is inside it: entry and folder counts, total uncompressed size, how much the compression saved, and the first 200 entries with their sizes. Reuses the existing archive reader, so it inherits the streaming fallback that compression-wrapped tarballs need and shares its entry cache with browsing. Archives whose contents identify a specific format are named as such — Word/Excel/PowerPoint documents, OpenDocument files, EPUBs, JARs and APKs are all ZIP containers, and a `.tar.gz` is reported as a gzip-compressed TAR rather than the bare gzip stream its header claims.
- **Double-click opens any file with the OS default application.** Previously this was gated on a configurable extension list: on Windows only listed types opened, and on Linux nothing happened at all for an ordinary file, because that list was only consulted on Windows — a `.jpg` with normal permissions was simply ignored. Now every file is handed to the operating system, which already knows what can open it. On Linux this uses `xdg-open` even for files carrying an execute bit, so a double-click never runs a binary the desktop would rather open in an editor. Files inside an archive are extracted to a temp copy first (as external tool buttons already did); files on a cloud remote report that they must be copied locally first. A launcher that fails — no registered handler, or no `xdg-open` — now says so instead of failing silently.
- **PDF info cards.** A PDF now previews as a summary — PDF version, page count, encryption, and whatever its `/Info` dictionary holds (title, author, subject, creator, producer, created/modified dates) — instead of falling through to a hex dump. Metadata is read by scanning, with no native dependency: rendering a page would mean shipping a ~10 MB PDFium binary per platform inside every single-file executable. A document that keeps its metadata in a compressed object stream reports the fields readable in the clear and says so, rather than guessing.
- **Previews read through the provider layer,** so images and text **inside archives** preview exactly like local files. (Archive entry streams are forward-only and the image decoder needs to seek, which previously failed outright; such sources are now buffered up to 64 MB.)
- **A panel now has keyboard focus at startup.** Previously nothing did, so the arrow keys, type-ahead and every F-key verb silently did nothing until you first clicked a panel.
- **Windows fixes:** the **File Permissions** dialog no longer surfaces a `PlatformNotSupportedException` on Windows — it now says plainly that Unix permission bits are unavailable and disables Apply — and the same unsupported call could be reached from a double-click during executable detection.
- **Build is warning-clean.** Fixed all 16 compiler and analyzer warnings (unused variables, nullable returns, obsolete Avalonia APIs, platform-compatibility calls), removed a dead code path in executable detection that made the Unix branch a no-op, and dropped the unused `Microsoft.CodeAnalysis.CSharp` package reference (a 2015-era prerelease) that nothing referenced.

### 0.1.26.0 (2026-08-17) — Thumbnail (icon) view
- **Panels can now show a grid of thumbnails instead of a list.** Each panel has its own **List / Thumbnails** toggle in its tab bar (the ▦ / ☰ button), so you can, say, browse a photo folder as tiles on one side while keeping a detail list on the other. Each panel remembers its choice across launches.
- **Real image thumbnails** are generated for jpg/jpeg/png/gif/bmp/webp/ico/tiff files and filled in progressively as they decode; folders and other file types show large generic icons. Generation runs in the background (bounded concurrency) so the UI stays responsive, and thumbnails are disk-cached (keyed by path, size and modified time) so revisiting a folder is instant.
- **Local folders only** — cloud (rclone) and archive folders switch to the tile layout but show icons rather than triggering per-file downloads/extraction.
- Full mouse and keyboard support in tile mode: click / Ctrl-click / Shift-click selection, drag-and-drop, double-click to open, right-click menu, and 2-D arrow-key navigation (Up/Down by a row, Left/Right by a tile, PageUp/Down by a screenful).

### 0.1.25.0 (2026-08-17) — Retry failed operations & bulk folder sizing
- **Retry a failed operation.** Each failed card in the **File Operations** window now has a **↻ Retry** button that re-runs the same work as a fresh operation (works for Copy, Move and Delete). A **Retry all failed** button in the window header re-queues every failed operation at once.
- **Calculate all folder sizes at once.** A new **Calculate All Folder Sizes** right-click item computes the recursive size of *every* folder in the panel, filling each row's size cell as it finishes — no more sizing folders one at a time. Runs off the UI thread; skipped for remote (cloud) panels where a recursive walk would be too expensive.

### 0.1.24.0 (2026-08-16) — Per-file conflict resolution
- **Copying or moving onto existing files now asks per item, not once for the whole batch.** When some of the items you're transferring already exist at the destination, a conflict dialog lists each collision and lets you choose **Skip**, **Overwrite**, or **Keep both** (copy under a new, auto-suggested name you can edit). Each row shows the destination vs. source **size and modified date**, with a hint for which side is newer, so you can decide informedly.
- **Apply-to-all** buttons — Overwrite all / Skip all / Keep both (all) — handle big batches in one click.
- **Keep-both names are collision-free.** Suggested names (`report (2).pdf`, …) are guaranteed not to clash with existing files or with anything else in the same transfer; if you hand-edit a name into a clash, the transfer is refused rather than silently overwriting.
- Applies to Copy, Move and drag-and-drop. Compare/Sync keep their own newer-wins logic and are unaffected.

### 0.1.23.0 (2026-08-16) — Compare/Sync on the background queue
- **Directory Compare/Sync now use the background queue too.** One-way (mirror) sync and two-way ("newer wins") sync no longer run behind their own blocking progress dialog — they enqueue on the same app-wide queue as Copy/Move/Delete and show up in the floating **File Operations** window. The app stays responsive, a sync can be stacked behind other transfers, and its progress/cancel/failure behaviour matches everything else.
- **Mirror-delete order preserved.** A one-way sync's "delete extras" step is enqueued ahead of its copies, so with the single-at-a-time queue the deletes still complete before the copies begin.
- **Removed the old modal transfer dialog.** With every file operation now on the queue, the previous per-transfer modal window (`TransferProgressWindow`) is gone. Every Copy, Move, Delete and Sync goes through one consistent progress UI.

### 0.1.22.0 (2026-08-16) — Background file operations & queue
- **Copy, Move and Delete now run in the background.** Instead of a blocking modal per transfer, operations run on an app-wide queue and appear in a floating **File Operations** window. The app stays responsive while a transfer runs, and you can **stack several operations** — they run one at a time, in the order started.
- **Live progress you can act on.** Each operation shows a progress bar, the current file, and transfer **speed / ETA**. A **✕** cancels just that operation; **Cancel all** stops everything; **Clear finished** tidies completed rows. Failures are shown **inline in red** and don't stop the rest of the queue.
- **Delete joined the queue too.** Deleting a selection no longer blocks behind its dialog — it enqueues like a transfer, runs off the UI thread, and reports any per-item failures inline (the network-share up-front "no Recycle Bin" confirmation is unchanged).
- **Optional verify-after-copy.** A new **Verify copies** setting (System Wide Settings, off by default) re-reads each copied file and compares checksums, **failing the copy if they differ** instead of reporting a false success. Applies to local disk and Windows/UNC network-share copies (where checksums are comparable); cloud copies aren't verified. It roughly doubles reading, so it's opt-in.
- *Note:* Compare/Sync still use their existing progress dialog for now.

### 0.1.21.0 (2026-07-23) — Batch rename with live preview
- **Rename is now a live, previewable batch tool.** The Rename dialog shows a **before→after table** for the whole selection that updates as you type, so you see every result — and every conflict — before committing. Build the new name from a Prefix / Basename / Suffix with two tokens: **`%NAME%`** (original name, no extension) and **`%ORD%`** (a sequence number, now with configurable **start, step, and zero-pad width** instead of the old fixed 4-digit pad).
- **Find / Replace, with regex.** Edit the existing name directly — literal find/replace, or tick **Regex** for patterns and `$1` capture groups, plus an **Ignore case** option. A **Case** option applies UPPER/lower/Title casing, and **Keep extension** preserves the original extension unless you turn it off (letting the pattern own the whole name).
- **Conflicts are caught before they happen.** The preview flags in red any two items that would resolve to the same name, or a name that would clobber an existing file; those rows are skipped and the rest still rename. Invalid names and bad regex patterns are flagged too.
- **Renames are collision-free.** Applied via a two-phase pass (each item to a temporary name, then to its final name), so **cascades** (`1,2,3 → 2,3,4`) and **swaps** (`a→b, b→a`) work instead of failing partway. The batch runs off the UI thread and reports any failures in a single summary.
- **Panel title strip removed.** The per-panel "LEFT Grid" / "RIGHT Grid" title band above each file list is gone — the path bar already identifies each panel — giving that vertical space back to the file list (a few more rows visible per panel).

### 0.1.20.0 (2026-07-22) — Network share fixes & crash reporting
- **Copying to a Windows network share now actually writes to the share** — copy or move to a UNC path (`\\SERVER\SHARE\FOLDER`) reported success but nothing arrived, and a second attempt claimed files would be overwritten even though the share was empty. The panel paths were being run through a blind "collapse double backslashes" cleanup that ate the UNC prefix itself, turning `\\SERVER\SHARE\FOLDER` into `\SERVER\SHARE\FOLDER` — which Windows resolves against the *current drive*. The transfer then silently created and filled `C:\SERVER\SHARE\FOLDER` on the local disk, and the "already exists" check read back from that same wrong location. Separator cleanup now preserves a leading UNC prefix (both `\\server\share` and `//server/share` forms) everywhere it is applied: transfers, the `%LPATH%`/`%RPATH%` button tokens, terminal launching, config start paths, and double-click launching of executables.
  - *If you hit this before upgrading*, the files that appeared to vanish are most likely sitting in `C:\SERVER\SHARE\FOLDER\` (substituting your own server and share names). Recover them from there, then delete the stray tree.
- **Unreachable destinations now fail loudly** — a transfer whose destination folder does not exist stops with a "Destination unavailable" message instead of creating the folder and reporting success. Previously any malformed or unmounted destination path would be brought into existence on the fly, which is what let the UNC bug look like it had worked. Applies to local destinations only, so a slow cloud backend can't false-negative and block a valid transfer.
- **Deleting on a network share no longer freezes and kills the app** — deleting a selection from a UNC share hung the window and then crashed the process with no error dialog. Three faults stacked up: network locations have **no Recycle Bin**, so every "Move to Trash" delete made a round of blocking network calls and then failed; the whole delete loop ran **on the UI thread**, so the window was frozen for the duration; and each failure fired an **unawaited modal dialog from inside that loop**, stacking one broken modal per item on top of an already-modal dialog until the process went down. Now: network locations are detected up front and you get a single "No Recycle Bin here — delete permanently?" confirmation (with Cancel) instead of a silent downgrade or a doomed trash attempt; the delete runs **off the UI thread** so the app stays responsive; and any failures are collected and reported in **one** summary dialog afterwards.
- **Delete builds cloud paths correctly** — deleting inside a `cloud://` remote on Windows spliced a backslash into the URI (`Path.Combine`), so the delete silently targeted a nonexistent key. Delete now uses the same scheme-aware path join as the rest of the app.
- **Crashes are no longer silent** — an exception escaping an `async void` event handler (which every button click handler is) killed the process outright: no dialog, no message, nothing to report. DORI now installs handlers for the Avalonia dispatcher, the app domain, and unobserved tasks at startup. A UI-thread fault is **recorded with a full stack trace and the app keeps running**, showing an "Unexpected error" dialog that names the log file; background and fatal faults are recorded on the way out. The delete dialog additionally wraps its own handler, so a fault there surfaces as a message rather than vanishing.
- **Where the crash log lives** — `%APPDATA%\dori\crash.log` on Windows, `~/Library/Application Support/dori/crash.log` on macOS, `~/.config/dori/crash.log` on Linux. Entries are appended with a timestamp and OS/architecture, so a crash can be reported after the fact.

### 0.1.18.0 (2026-07-21) — Keep rclone warm (optional)
- **Keep rclone running between launches** — a new opt-in setting in the button configuration dialog's **System Wide Settings** tab. When enabled, the background rclone daemon is left running when you close the app and re-attached on the next launch, so cloud folders skip the ~15-20s cold-start on every launch and load instantly instead. **Off by default** (it leaves a small rclone process running between launches).
- **Orphaned-daemon cleanup (always on)** — the app now records the rclone daemons it spawns and, on every startup, kills any that leaked from a previous crash or force-quit (sparing the one it will re-attach to when keep-warm is enabled). Only daemons this app started are ever touched. The daemon now logs to a file so a kept-warm process keeps logging after the app closes.

### 0.1.17.0 (2026-07-21) — Screenshot capture
- **Screenshot hotkey** — press **Ctrl+Shift+P** (**Cmd+Shift+P** on macOS) on any screen or dialog to render that window to a **PNG**. A save dialog opens pre-filled with a descriptive, spaces-free default filename derived from the window (e.g. `DORI_Main_Screen`, `Rename_Selected_File_s`), capped at 40 characters. Registered app-wide via a single tunnelling handler, so it works on every window and modal dialog — including inside the file grid and text boxes — intended as an aid for building documentation.
- **Layout fixes** — the General Help text no longer clips under the vertical scrollbar, and the file panels no longer overrun the button panel at the bottom (the per-panel tab bar height was not being accounted for when sizing the grids).
- **Click selection repaints immediately** — clicking a row now highlights it at once instead of waiting for the next mouse move; the panel was updating the selection without repainting the grid.
- **Cloud tab reliability** — a cloud folder restored from the previous session now loads on its own instead of sitting at "Loading…" until you navigate away and back. On a cold start the rclone daemon (and its OAuth token refresh) isn't ready when the tab first lists, so DORI now warms the client in the background and re-populates the panel once it's ready; the loading row also notes that the first cloud access can take ~20s, and the daemon-ready timeout was raised to 20s.

### 0.1.16.0 (2026-07-20) — Forward navigation, type-ahead & Trash
- **Forward navigation** — each panel now has a **Forward** button beside Back (and **Alt+←/Alt+→**), with per-tab history. A new navigation clears the forward stack, exactly like a web browser.
- **Type-ahead jump** — start typing a name in a focused panel to jump the cursor to the first matching row; repeating a letter cycles through matches. Layout-aware, resets after a short pause, and never interferes with the path/filter boxes.
- **Send to Trash** — deletes now go to the OS **trash / recycle bin** by default (recoverable), with a **"Move to Trash (recoverable)"** checkbox in the delete dialog to choose permanent deletion per-delete (remembered in `Configuration.xml`). Cross-platform: Windows Recycle Bin (`SHFileOperation`), macOS Finder Trash, and Linux `gio trash` with a freedesktop.org spec fallback. Applies to local files only — cloud deletes remain permanent.

### 0.1.15.0 (2026-07-20) — Folder tabs
- **Folder tabs per panel** — each side now has a tab bar above the file list. Open multiple folders per panel and switch between them; every tab keeps its own path, back-history, sort, and filter, all independent of the other tabs and the other panel.
- **New / close / switch** — the **＋** button opens a new tab cloning the current folder; close a tab with its **×** or a **middle-click** (the last tab can't be closed). Keyboard: **Ctrl/Cmd+T** new, **Ctrl/Cmd+W** close, **Ctrl/Cmd+Tab** (Shift for previous) or **Ctrl/Cmd+PageUp/PageDown** to cycle. Plain **Tab** still switches panels.
- **Persistence** — open tabs and the active tab are saved to `Configuration.xml` and restored on the next launch; paths that no longer resolve are dropped on load.

### 0.1.14.0 (2026-07-20) — Click-to-sort columns & named themes
- **Sort by clicking column headers** — click the **Name**, **Size**, or **Date** header to sort a panel by it; click again to reverse (an **▲/▼** marks the active column). **Right-click** a header for a menu that also sorts by **Type (extension)** and sets **Ascending/Descending**. Sorting is now **per-panel** and persists as you navigate; folders stay grouped first. Sorting runs on the typed underlying fields, so sizes order numerically and dates chronologically. The old Name/Size sort radios were retired in favor of the headers (reclaiming center-panel space).
- **Named themes** — in addition to Light/Dark/System, the Theme selector now offers **Dracula**, **Nord**, **Solarized Light**, and **Solarized Dark**. These are custom palettes layered on the existing semantic-token system (each inherits a light or dark base so standard controls stay consistent), and the choice persists like the others.

### 0.1.13.0 (2026-07-19) — Text/hex viewer & external tools on archived files
- **Text/Hex file viewer** — press **F3** (or right-click → **View**) to open a read-only viewer for the selected file. It auto-detects text vs binary, offers a Text ⇄ Hex toggle (offset · bytes · ASCII), honors BOMs for text, and caps large files at the first 256 KB with a truncation note. It reads through the provider layer, so it views files inside archives exactly like normal files.
- **Custom commands work on files inside archives** — external tools launched from the command buttons (e.g. "edit with VS Code") previously received an unusable `archive://…` path. Now the `%AF%`, `%LAF%`, `%LF1%`, `%RF1%`, `%LPAF%`, and `%RPAF%` tokens transparently **extract the archive entry to a temporary copy** and pass that real path to the tool. A one-time note explains that edits to the temp copy are not written back into the read-only archive; the temp folder is cleaned up on exit.

### 0.1.12.0 (2026-07-19) — Browse into archives
- **Browse archives like folders** — double-click a `.zip`, `.7z`, `.rar`, `.tar`, or `.tar.gz`/`.tgz` to open it in the panel and navigate its contents, including nested folders. Back/up steps out of the archive naturally.
- **Extract via the normal transfer pipeline** — copy or drag files and folders out of an archive to a normal folder; extraction reuses the existing progress dialog, cancel, and overwrite confirmation. Recursive folder extraction is supported.
- **Read-only by design** — writing *into* an archive (copy/move/drag in) is blocked up front with a clear message rather than failing partway; extract first, then modify.
- Built on a new `ArchiveFileProvider` behind the existing `IFileProvider`/`ProviderRegistry` abstraction (paths use an `archive://<file>!/<entry>` scheme), reading via the pure-managed **SharpCompress** library so it works on Windows, macOS, and Linux. Random-access formats (zip/7z/rar/tar) and compression-wrapped tarballs (gzip/bzip2) are both handled.

### 0.1.11.0 (2026-07-19) — Wildcard selection
- **Select / Deselect by pattern** — pick items by a wildcard or substring pattern (e.g. `*.jpg`, `proj*`, `report?`) instead of one at a time. Available from each panel's right-click menu ("Select by Pattern…", "Deselect by Pattern…") and via the orthodox **+** (select) and **-** (deselect) keys. A dialog collects the pattern and offers a **Files only** option to skip folders.
- **Invert selection** — flip the current selection with "Invert Selection" on the right-click menu or the **\*** key.
- Wildcard actions use the same matcher as the filter box and operate on the **displayed** rows, so they respect an active filter. The keys only fire while a file panel has focus, so typing in the path/filter boxes is unaffected, and each accepts both the number-pad and main-keyboard variants.

### 0.1.10.0 (2026-07-18) — Bookmarks, Open Terminal Here, Windows startup fix & center-panel declutter
- **Folder bookmarks** — a new **Bookmarks** button in the center panel opens a dialog that lists your saved folders and sends any one of them to the **Left** or **Right** panel (◀ Left / Right ▶). Bookmarks can be added from either panel's current folder (**◀ Set Left** / **Set Right ▶**) and removed inline. Everything persists to `BOOKMARKS.MD` beside the executable — a plain Markdown list (`- [Name](path)`) that ships with the app and is easy to hand-edit. The dialog follows the active Light/Dark theme.
- **Drive Presets replaced by Bookmarks** — the fixed grid of 10 drive-preset buttons was removed from the center panel to reduce clutter and stop it truncating on smaller displays. On first run (when `BOOKMARKS.MD` has no entries) the app synthesizes the same common presets as bookmarks — **Home, Root, Desktop, Documents, Pictures** — with paths resolved for the current user/OS, so nothing is lost. The stale `<DrivePresets>` sections and docs were removed from the config files and README.
- **Open Terminal Here** — a new **Terminal Here** entry on each panel's right-click menu opens a terminal in that panel's current folder (works on empty space too, so no need to activate the panel first). Cloud locations report a message instead of failing.
- **Cross-platform terminal detection** — with no configuration, the launcher picks a terminal per OS with no external helper process: Windows Terminal → PowerShell → cmd on Windows, Terminal.app on macOS, and the first available emulator on Linux (`x-terminal-emulator`, `gnome-terminal`, `konsole`, `xfce4-terminal`, `alacritty`, `kitty`, and more). A trailing-backslash quoting bug that broke Windows Terminal on paths like `C:\…\Folder\` was fixed by building arguments with `ArgumentList` and normalizing the path.
- **Configurable terminal + System Wide Settings tab** — a new `<Terminal>` element in `Configuration.xml` (`<Command>` + `<Args>`, with `%DIR%` substituted for the folder) overrides the terminal. It's editable from a new **System Wide Settings** tab added to the Button Configuration dialog. A configured command that can't start falls back to auto-detection.
- **Windows startup crash fixed** — the app threw at initialization in `MainWindow` when reading total physical memory. The `ComputerInfo` package shells out to `wmic`, which Microsoft has deprecated and removed from current Windows 11 builds, so the call failed to launch and the memory properties threw a type exception.
- **New cross-platform memory helper** — added `SystemInfo/PhysicalMemory.cs`, which reads true installed RAM through a native API per platform with no external process: `GlobalMemoryStatusEx` on Windows, `/proc/meminfo` on Linux, and `sysctlbyname("hw.memsize")` on macOS. It falls back to the .NET runtime's `GC.GetGCMemoryInfo()` and returns `0` on failure rather than throwing, so startup can no longer fail here.
- **Dependency removed** — dropped the `ComputerInfo` NuGet package entirely.
- **Sort order refreshes immediately** — switching the **Sort Options** between **Name** and **Size** now repopulates both file panels right away, matching the Show Hidden toggle. Previously the radios had no change handler, so the new sort order only took effect on the next unrelated refresh (navigation, toggling hidden, or a file operation).

### 0.1.9.0 (2026-07-17) — Light/Dark theming & General Help
- **Light / Dark / System theme** — a new **Theme** selector in the center panel switches the whole application between Light, Dark, and following the operating system. The choice is persisted to `Configuration.xml` and restored on the next launch. System mode tracks OS appearance changes live.
- **App-wide theming** — colors are driven by a central set of semantic tokens (with a curated Light and Dark value each) defined in `App.axaml`. The main window chrome, every dialog, and both Canvas-rendered file grids all switch together; standard controls adapt via Avalonia's Fluent theme.
- **Intelligible-by-design contrast** — file-row text color is computed per row from the actual row background (normal, selection, hover, drop target, and each compare state) using the WCAG relative-luminance formula, so text stays legible over any color in either theme without hand-tuning. This also fixed compare-row text always rendering dark.
- **General Help dialog** — a new **General Help** button in the center panel opens a scrollable reference enumerating the application's features and a full table of the keyboard navigation shortcuts, with a Dismiss button.
- **Center panel polish** — smaller section labels, the Sort **Name**/**Size** radios placed side by side, and a compact theme selector to reclaim vertical space.

### 0.1.8.0 (2026-07-17) — Keyboard-driven navigation & operations
- **Active panel** — the panel with keyboard focus is now the "active" panel and is drawn with a highlighted frame. Click a panel or press **Tab** to switch; keyboard operations act on the active panel.
- **Keyboard cursor & selection** — a keyboard cursor (the outlined row) moves with **↑/↓/PageUp/PageDown/Home/End** and scrolls into view. Explorer-style selection: plain arrows single-select, **Shift+**arrows extend a contiguous range from the anchor, **Ctrl/Cmd+**arrows move without selecting, **Space/Insert** toggle-and-advance, and **Ctrl/Cmd+A** selects all files. The status bar updates live as the selection changes.
- **Keyboard navigation** — **Enter** opens the cursor row (folders navigate in, files open/execute), **Backspace** goes up one directory level (history-aware, like the Back button), and **Tab** switches the active panel. These act only while a file panel has focus, so typing in the path and filter boxes is unaffected.
- **Keyboard file operations** — **F2** rename, **F5** copy, **F6** move, **F7** new folder, and **F8**/**Delete** delete, all targeting the active panel and reusing the existing dialogs (overwrite confirmation, transfer progress, delete confirmation, selection validation). Copy/Move always flow out of the active panel into the other, so Tab-then-F5 reverses the direction.

### 0.1.7.0 (2026-07-06) — Drag-and-drop, overwrite confirmation & dialog titles
- **Drag and drop** — drag the selected files/folders from one panel and drop them on the other to transfer them; drop **onto a folder row** (highlighted gold while hovered) to drop into that folder instead of the panel's current directory. **Copy** by default; hold **Shift** to **Move**. A multi-item selection drags as a set. Built on Avalonia's cross-platform drag/drop, so it works on Windows, macOS, and Linux, and reuses the same transfer pipeline as the Copy/Move buttons (progress, cancel, and local/cloud/cross-provider paths). Dropping a folder into itself or its own subtree, or back into the folder it already lives in, is refused. A floating **Copy/Move badge** follows the cursor during the drag so the current action (which flips as you hold/release Shift) is always visible. (Internal panel-to-panel only; dragging to/from the OS desktop is not included.)
- **Overwrite warning** — Copy, Move, and drag-and-drop now check the destination first and, if anything would be overwritten, ask for confirmation ("*N items already exist in the destination and will be overwritten. Copy anyway?*") before transferring. The existence check runs off the UI thread so it stays responsive for cloud targets.
- **Shift-to-Move fix** — holding Shift from the start of a drag now correctly begins a **Move** instead of doing nothing; the grid no longer blocks the drag when a modifier is held, and the drop's Copy/Move result matches the badge shown at release.
- **Read-only destination fix** — a drag-drop transfer could fail with "Read-only file system" when the drop panel's cached path was empty (the destination resolved to the filesystem root). Drops now resolve the destination from the panel's own path box — the same authoritative path the Copy/Move buttons use — and refuse to run against an empty base.
- **Move-overwrite fix** — a Move onto an existing file previously failed with "already exists" even after you confirmed the overwrite; Move now replaces the existing target (Copy already did), a directory move onto an existing folder merges the tree in file-by-file, and moving a file or folder onto itself is treated as a no-op so the existing-target cleanup can never delete the only copy.
- **Dialog titles** — message and confirmation dialogs now show a meaningful window title (e.g. *Error*, *Selection Required*, *Confirm Overwrite*, *Program Not Found*) instead of "MessageBox". The rclone "Delete remote?" prompt is now a real confirmation that actually cancels when you decline.

### 2026-06-17 — Recursive search & filter patterns
- **Recursive search** — a **Find** button on each panel's filter row opens a search window that recursively searches that panel's folder (local or cloud) for a name pattern. The pattern is a substring by default, or a wildcard (`*.jpg`, `report?`) when it contains `*`/`?`; options for match-case and including folders. The search runs off-thread with a live result count, current-folder status, and a **Cancel** button, and skips folders it can't read. Double-click a result to jump the panel to its folder.
- **Filter box now supports patterns** — the per-panel "Filter files…" box previously matched substrings only, so `*.jpg` matched nothing. It now uses the same matcher as search: wildcards (`*.jpg`, `report?`) when present, substring otherwise (`jpg` still works).
- **Right-panel layout fix** — corrected the panel width calculation that had drifted out of sync with the toolbar width, which was letting the right panel's clear-filter (X) button and scroll bar spill slightly past the window edge.

### 2026-06-15 — Inaccessible-folder handling & drive picker
- **Compare progress dialog** — a recursive (and especially content/cloud) compare now runs behind a small modal dialog with an animated progress bar, a live "current folder" line, and a **Cancel** button, instead of only changing the Cmp button to "…". (Also fixed a crash in the new dialog and the sync options dialog where their controls weren't being initialized.)
- **Content (hash) compare** — **right-click the Cmp button** for a menu offering *Quick compare* (name, size, time — the default left-click behavior) or *Content compare (hash)*. Content mode compares files by MD5 hash instead of size + timestamp, so a file edited and re-saved at the same size and time is correctly detected as changed. It's slower (it reads/hashes file contents); for cloud files it uses a server-side hash when the remote exposes one (e.g. Google Drive) and otherwise falls back to size + time for that file.
- **Content (hash) sync** — **right-click either Sync button** for *Quick sync* (the default left-click behavior) or *Content sync (hash)*. Content sync uses the same hash comparison to decide what to copy, so a content-identical file with only a newer timestamp is no longer recopied. The "never overwrite a newer destination" and opt-in mirror/delete rules are unchanged.
- **Two-way "newer wins" sync** — a new **⇄** button in the toolbar merges both panels in both directions: each file's newer version is copied to whichever side has the older (or missing) copy, recursively, and items present on only one side are copied to the other. Nothing is ever deleted, and files that exist on both sides with the same timestamp but different content are left untouched as conflicts. Left-click runs it; right-click offers a content (hash) variant.
- **Compare survives locked folders** — a recursive **Cmp** that hits a folder it can't read (permissions) no longer aborts with an error dialog. That folder is now colored **coral** and the rest of the comparison continues. The new color is documented in the Cmp button's legend tooltip, and one-way sync likewise skips any subfolder it can't read instead of failing the whole operation.
- **Drive / volume picker** — the drive button on each panel's path bar (to the right of the cloud button) now works: it lists the machine's ready drives and mounted volumes, and selecting one jumps that panel to its root. On Windows it shows drive letters; on macOS/Linux it shows `/` and real mounts (under `/Volumes`, `/media`, `/mnt`) while hiding synthetic system volumes.

### 2026-06-13 — Directory compare & sync
- **Compare panels** — a **Cmp** button color-codes the two panels against each other: green = only on this side, blue = newer, gray = older, khaki = same time but different size (or, for a folder, a subtree that differs). The comparison is **recursive** — a folder that looks identical at the top level but differs deep inside is flagged. Click **Cmp** again, or navigate, to clear.
- **One-way sync / mirror** — **Sync→** and **Sync←** buttons bring the destination panel up to date with the source. By default this copies only new, newer, and changed items and never overwrites a newer destination file; an options dialog adds an opt-in **mirror** mode that also deletes items existing only in the destination (with a permanent-deletion warning). Sync is **recursive and file-level**: it descends into shared folders and copies just the differing files rather than overwriting whole folders. It reuses the transfer progress dialog (current file, speed, ETA, cancel) and works for local, cloud, and cross-provider paths.
- **Cloud listing cache** — cloud directory listings are cached for 30 seconds, so revisiting a folder, hitting back, or refreshing after an operation is instant instead of re-fetching over the network. In-app changes (copy/move/delete/mkdir) clear the cache so your own edits show immediately.
- **Context-menu fix (macOS)** — the right-click menu on the file grid no longer flashes open and immediately closes; the grid now skips its canvas rebuild while the menu is showing.
- **Toolbar layout** — the Compare/Sync controls now sit on their own centered row in the middle column (below the panel-swap arrows) instead of overflowing the narrow nav strip and obscuring the right panel; the three buttons are sized and aligned consistently.

### 2026-06-12 — Cloud transfer progress, quick-pick remotes & listing fixes
- **Transfer progress dialog** — copy and move now run off the UI thread behind a progress window showing the current file, an overall progress bar, transfer speed, and ETA, with a **Cancel** button. Byte-level progress is reported across every path: local→local (a buffered counting stream), and cloud→cloud, cloud→local, and local→cloud (driven by rclone's async job with live `core/stats` polling, so the slow network leg reports real bytes instead of freezing).
- **Cloud remotes quick-pick** — a ☁ button on each panel's path bar lists the cloud remotes configured in rclone; selecting one navigates that panel straight to `cloud://<remote>/`, so there's no need to type the URI by hand. Includes friendly prompts when rclone isn't installed or no remotes are configured yet.
- **rclone crash fix (macOS)** — bumped the bundled rclone from `v1.68.2` to `v1.74.1` (older builds segfault during cgo on recent macOS). The binary resolver now smoke-tests rclone before using it and falls back to a working copy on your `PATH` instead of handing back one that crashes on every call.
- **Cloud listing reliability** — folders no longer intermittently disappear when browsing a remote: the filter baseline now captures the real listing rather than the transient "Loading…" placeholder from an async load. Folder/file ordering is now consistent regardless of how you navigated (folders first, then files by name — or by actual byte size in size mode, which previously sorted on the formatted size string). A transient `operations/list` failure now retries briefly and then surfaces a clear error instead of silently showing an empty folder.

### 2026-06-12 — Avalonia 11.3 upgrade & Linux HiDPI scaling
- Upgraded Avalonia from `11.0.0-preview4` to the current stable `11.3.17`, which scales natively to the desktop's fractional scaling on Linux (Wayland/X11) — the app now follows the system scale (e.g. 180%) correctly.
- Migrated the breaking APIs the upgrade introduced: `ItemsControl.Items` → `ItemsSource`, `Application.Current.Clipboard` → `TopLevel.Clipboard`, `PointerPoint.GetCurrentPoint(Visual)`, and `FluentTheme Mode` → `RequestedThemeVariant`.
- Removed the now-redundant `XamlNameReferenceGenerator` package (Avalonia 11.3 ships its own XAML name generator).
- Cleaned up stale `bin/Debug/net7.0` and duplicate asset entries from the project file.
- Note: an earlier same-day workaround that set `AVALONIA_GLOBAL_SCALE_FACTOR` from the system DPI was removed, as the upgrade makes it unnecessary (and it would otherwise double-scale).

### 2026-04-24 — Cloud "Add Remote"
- Added in-app "Add Remote" functionality and further rclone cloud integration enhancements.

### 2026-04-22 — rclone cloud provider & diagnostics
- Introduced an rclone-based cloud file provider and a diagnostics UI for inspecting remotes and logs.
- Expanded the README with detailed rclone installation instructions across macOS, Linux, and Windows.

### 2026-04-21 — File system abstraction & release packaging
- Introduced an extensible file system abstraction and updated file operations to use it.
- Added versioning and multi-platform release packaging to the publish scripts.

### 2026-04-19 — Navigation & path tools
- Added "Copy Path" and "Copy Full Path" context-menu options.
- Added a DriveInfo dialog for viewing mounted volumes and their details.
- Implemented path-history tracking for navigation, with cross-platform path handling and safer file execution.

### 2026-04-17 — Permissions & folder size
- Added a file permissions dialog with context-menu integration.
- Added a "Calculate Folder Size" context-menu option and improved file-execution checks.

### 2026-04-16 — Breadcrumb navigation
- Added breadcrumb navigation for the path bars and enhanced keyboard interactions.

### 2026-04-15 — Cross-platform config & publishing
- Centralized configuration/asset loading (`FindConfigurationFile`, `FindAssetsDirectory`) for cross-platform support.
- Added cross-platform publish scripts for single-file executables and documented their usage.
- Adjusted UI margins, heights, and padding for consistent spacing.

### 2026-04-13 — Cross-platform execution
- Refactored file handling for cross-platform execution and added human-readable file-size formatting.
- Expanded the README with setup, build, and deployment instructions.

