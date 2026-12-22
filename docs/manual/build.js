// The DORI (DirOpusReImagined) user guide, as a Word document: node build.js VERSION OUT.docx
// Pictures come from the repository's ScreenShots/ folder, taken from the running app.
const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, ImageRun, Table, TableRow, TableCell, WidthType, ShadingType, BorderStyle,
  HeadingLevel, AlignmentType, LevelFormat, Footer, Header, PageNumber, PageBreak, Bookmark, InternalHyperlink,
  TabStopType, TabStopPosition,
} = require("docx");

const version = process.argv[2] || "0.1.28";
const out = process.argv[3] || "DORI-User-Guide.docx";
const images = path.join(__dirname, "..", "..", "ScreenShots");
const today = new Date().toLocaleDateString("en-US", { year: "numeric", month: "long", day: "numeric" });

const FONT = "Arial";
const MONO = "Courier New";
const ACCENT = "2F6DB5";
const INK = "1D2330";
const MUTED = "5F6778";
const TEXT_WIDTH = 9360; // 6.5 in of US Letter between 1 in margins

// ───────────── inline text: **bold**, `code`, *italic* ─────────────
function runs(text, base = {}) {
  const parts = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`|\*[^*]+\*)/g;
  let at = 0, m;
  while ((m = re.exec(text))) {
    if (m.index > at) parts.push(new TextRun({ text: text.slice(at, m.index), ...base }));
    const t = m[0];
    if (t.startsWith("**")) parts.push(new TextRun({ text: t.slice(2, -2), bold: true, ...base }));
    else if (t.startsWith("`")) parts.push(new TextRun({ text: t.slice(1, -1), font: MONO, size: 19, color: "7A3E00", ...base }));
    else parts.push(new TextRun({ text: t.slice(1, -1), italics: true, ...base }));
    at = m.index + t.length;
  }
  if (at < text.length) parts.push(new TextRun({ text: text.slice(at), ...base }));
  return parts;
}

const body = [];
const contents = [];
let chapter = 0;

const P = (text, opts = {}) => body.push(new Paragraph({ children: runs(text), spacing: { after: 120, line: 276 }, ...opts }));
const Note = (text) => body.push(new Paragraph({
  children: runs(text, { color: INK }), spacing: { before: 60, after: 160, line: 276 },
  shading: { type: ShadingType.CLEAR, fill: "EAF1FA", color: "auto" },
  border: { left: { style: BorderStyle.SINGLE, size: 18, color: ACCENT, space: 8 } }, indent: { left: 160, right: 160 },
}));
function H1(text) {
  chapter++;
  const id = `ch${chapter}`;
  contents.push({ id, text: `${chapter}. ${text}` });
  // The break belongs to the heading: a separate page-break paragraph left a blank page whenever the
  // chapter before ended exactly at the foot of a page.
  body.push(new Paragraph({ heading: HeadingLevel.HEADING_1, pageBreakBefore: true, children: [new Bookmark({ id, children: [new TextRun(`${chapter}. ${text}`)] })] }));
}
const H2 = (text) => body.push(new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(text)] }));
const H3 = (text) => body.push(new Paragraph({ heading: HeadingLevel.HEADING_3, children: [new TextRun(text)] }));
const Bullets = (items, level = 0) => items.forEach((t) => {
  if (Array.isArray(t)) return Bullets(t, level + 1);
  body.push(new Paragraph({ children: runs(t), numbering: { reference: "bullets", level }, spacing: { after: 60, line: 264 } }));
});
const Steps = (items) => {
  const ref = `steps${body.length}`;
  numberings.push({ reference: ref, levels: [{ level: 0, format: LevelFormat.DECIMAL, text: "%1.", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 360 } } } }] });
  items.forEach((t) => body.push(new Paragraph({ children: runs(t), numbering: { reference: ref, level: 0 }, spacing: { after: 60, line: 264 } })));
};
const Code = (lines) => {
  lines.forEach((l, i) => body.push(new Paragraph({
    children: [new TextRun({ text: l === "" ? " " : l, font: MONO, size: 18, color: INK })],
    shading: { type: ShadingType.CLEAR, fill: "F1F3F6", color: "auto" },
    spacing: { before: i === 0 ? 80 : 0, after: i === lines.length - 1 ? 160 : 0, line: 240 }, indent: { left: 160, right: 160 },
    keepNext: i < lines.length - 1, keepLines: true,
  })));
};

let figure = 0;
function Img(file, caption, widthIn = 6.5) {
  const full = path.join(images, file);
  const data = fs.readFileSync(full);
  const w = data.readUInt32BE(16), h = data.readUInt32BE(20); // PNG IHDR
  const width = Math.round(widthIn * 96);
  const height = Math.round(width * h / w);
  figure++;
  body.push(new Paragraph({
    alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120, after: 60 },
    children: [new ImageRun({ type: "png", data, transformation: { width, height }, altText: { title: caption, description: caption, name: file } })],
  }));
  body.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 }, children: [new TextRun({ text: `Figure ${figure}. `, bold: true, size: 18, color: MUTED }), ...runs(caption, { size: 18, color: MUTED })] }));
}

function TableOf(headers, rows, widths) {
  const total = widths.reduce((a, b) => a + b, 0);
  const border = { style: BorderStyle.SINGLE, size: 4, color: "C9CED6" };
  const borders = { top: border, bottom: border, left: border, right: border };
  const cell = (text, i, head) => new TableCell({
    borders, width: { size: widths[i], type: WidthType.DXA },
    shading: head ? { type: ShadingType.CLEAR, fill: "DCE7F5", color: "auto" } : undefined,
    margins: { top: 60, bottom: 60, left: 100, right: 100 },
    children: [new Paragraph({ children: runs(text, head ? { bold: true, size: 19 } : { size: 19 }), spacing: { after: 0, line: 252 } })],
  });
  body.push(new Table({
    width: { size: total, type: WidthType.DXA }, columnWidths: widths,
    rows: [new TableRow({ tableHeader: true, children: headers.map((h, i) => cell(h, i, true)) }), ...rows.map((r) => new TableRow({ cantSplit: true, children: r.map((c, i) => cell(c, i, false)) }))],
  }));
  body.push(new Paragraph({ spacing: { after: 120 }, children: [] }));
}

const numberings = [{
  reference: "bullets",
  levels: [0, 1, 2].map((level) => ({
    level, format: LevelFormat.BULLET, text: ["•", "–", "·"][level], alignment: AlignmentType.LEFT,
    style: { paragraph: { indent: { left: 540 + level * 360, hanging: 300 } } },
  })),
}];

// ═════════════════════════════ the guide ═════════════════════════════
H1("About this guide");
P("This guide describes **DORI** (DirOpusReImagined), a two-panel file manager for Windows, macOS and Linux inspired by Directory Opus on the Amiga. It walks through the window and the everyday work of copying, comparing and viewing files, then the places DORI reaches beyond your own disks: archives, **Linux servers over SFTP**, other servers, and cloud storage. A chapter near the end lists DORI's many other tools.");
P("The pictures were taken from DORI itself. The Linux server in them is a test server running on the same computer, which is why its address is 127.0.0.1 and its port 2299; yours will have its own name and port 22.");
TableOf(["Convention", "Meaning"], [
  ["**copy →**", "A button, menu item or other control in the window."],
  ["F5", "A key to press."],
  ["Ctrl+A", "Hold Ctrl and press A (Cmd+A on a Mac)."],
  ["`Configuration.xml`", "Something you type or see: a file, a folder, a path or a setting."],
], [2600, 6760]);

H1("Introduction");
H2("What DORI is");
P("DORI shows two folders side by side, each in its own **panel**. You pick files in one panel and copy, move, compare or sync them into the folder showing in the other, the way Directory Opus did on the Amiga. Either panel can show a folder on your computer, inside an archive, on a Linux server, or in cloud storage, and they all behave the same.");
Img("Linux_Server_Main.png", "A local folder on the left, and /var/app/drop on the Linux server APPSERVER01 on the right.", 5.6);
Bullets([
  "**Two panels with folder tabs**, each with its own path, history, sorting and filter, a folder tree and a flat view of everything below a folder.",
  "**File operations** in the background: copy, move, delete to the trash (with undo), rename one or many, new folders and archives, with progress, a speed limit, and per-file overwrite choices.",
  "**Compare and sync** two folders, by date and size or by content, and saved sync jobs that run by themselves.",
  "**Viewing and previews** of text (with syntax colours and quick editing), images, PDFs, Office documents, media and archives, and a hex editor.",
  "**Archives** (.zip, .7z, .rar and the tar family) open like folders.",
  "**Linux servers over SFTP**, kept in your settings, with passwords asked for when you connect rather than stored; plus SFTP, SMB, FTP and WebDAV servers through Connect to Server.",
  "**Cloud storage**: Google Drive, OneDrive, Dropbox, S3 and 40 more, through rclone.",
  "**Banks of command buttons**, a command line, a command palette, scripts, bookmarks, layouts and themes, and some thirty tools from checksums to PDF merging.",
]);

H1("Installing and starting DORI");
H2("Downloading");
P("Each release on GitHub (github.com/Harlock123/DirOpusReImagined, **Releases**) has one zip file per system.");
TableOf(["System", "File"], [
  ["Windows (Intel/AMD 64-bit, 32-bit, ARM)", "`DirOpusReImagined-<version>-win-x64.zip`, `-win-x86.zip`, `-win-arm64.zip`"],
  ["macOS (Apple silicon, Intel)", "`…-osx-arm64.zip`, `…-osx-x64.zip`"],
  ["Linux (Intel/AMD, ARM)", "`…-linux-x64.zip`, `…-linux-arm64.zip`"],
], [3400, 5960]);
Steps([
  "Unzip it anywhere. On Windows and Linux the folder holds the program, `Configuration.xml` (your settings), the `Assets` folder and this guide, `DORI-User-Guide.pdf`. On macOS it holds `DirOpusReImagined.app` and this guide.",
  "Run `DirOpusReImagined.exe` on Windows, or `./DirOpusReImagined` on Linux. On Linux, `./DirOpusReImagined install-desktop` puts DORI in the app launcher with its icon (run it again if you move the program; `uninstall-desktop` takes it out).",
  "On macOS, open `DirOpusReImagined.app` (drag it to Applications if you like). It isn't signed with an Apple developer ID, so the first time macOS won't open it: choose **Done**, open **System Settings › Privacy & Security**, scroll down to the note about DirOpusReImagined and click **Open Anyway**. If macOS says instead that the app is damaged, it isn't: in Terminal, in the folder the app is in, run `xattr -dr com.apple.quarantine DirOpusReImagined.app` once.",
]);
P("On macOS the app keeps nothing inside itself: its first start copies the default `Configuration.xml` and `BOOKMARKS.MD` to `~/Library/Application Support/dori/`, and DORI uses them there. `DirOpusReImagined --version` prints the version on any system.");
P("Nothing else needs installing: .NET is inside the program. rclone, which DORI uses for servers and cloud storage, is offered as a download the first time you need it. **Check for Updates** (right-click → File Tools) says when a newer DORI is out.");
H2("Where your settings are kept");
P("DORI reads `Configuration.xml` from the first of these places that has one, and saves to the same file:");
Steps([
  "The folder you started DORI from.",
  "The folder the program is in (a copy kept on a USB stick carries its settings with it: **portable mode**).",
  "Your own settings folder: `~/.config/dori/` on Linux, `%APPDATA%\\dori\\` on Windows, `~/Library/Application Support/dori/` on macOS.",
]);
P("**Settings…** (right-click → File Tools) changes the common settings, moves them between portable and your settings folder, exports and imports them as one .zip, and picks the language: English, German, French or Spanish.");

H1("The main window");
P("From top to bottom: each panel's navigation bar, the filter rows, the tab bars, the two file lists with the centre column between them, the command line, the button bank, and the status bar.");
TableOf(["Part", "What it does"], [
  ["**◀ / ▶**", "Back and forward through the folders this tab has shown (Alt+← / Alt+→)."],
  ["**◷**", "Recent folders."],
  ["Path bar", "Where the panel is, as clickable steps. Click it to type a path: a folder, `sftp://server/path` or `cloud://remote/path`, then Enter."],
  ["**☁**", "Linux servers, Connect to Server and cloud remotes (chapters 11 to 13)."],
  ["Drive button", "Drives and volumes, their free space, and Eject."],
  ["Filter row", "Shows only names matching what you type (`*.jpg`, or text in the name); ▾ has saved filters, **Find** searches below the folder, **x** clears."],
  ["Tab bar", "Folder tabs, **+** for a new one, ▦ for thumbnails, **Tree** for a folder tree beside the panel, **Flat** for every file below the folder in one list."],
  ["Centre column", "General Help, Bookmarks, Theme, the selection and file buttons (**← all**, **copy →** …), **Show Hidden**, and above them swap, clone, **Cmp**, **Sync** and **⇄**."],
  ["Command line", "Runs a command in the active panel's folder (Ctrl+Shift+L); button tokens such as `%AF%` work in it."],
  ["Button bank", "Your 36 command buttons, with a tab per bank, **Edit Buttons…**, **Layouts**, **Follow** and **Commands…** (chapter 15)."],
  ["Status bar", "Folders and files in each panel, what's selected and its size, and free space."],
], [2000, 7360]);
H2("The active panel");
P("The panel you last clicked, or moved to with Tab, is the **active panel** (it has a highlighted frame). Keys act on it, and F5 and F6 copy and move from it into the other panel.");

H1("Moving around");
Bullets([
  "Double-click a folder (or press Enter) to go into it; Backspace goes up.",
  "Click any step of the path bar to jump there, or click the path bar and type a path.",
  "Start typing a name to jump to it; type the same letter again to move to the next match.",
  "**Go to Folder** (Ctrl+G) lists bookmarks, tabs, recent folders and drives; type part of a name to narrow it.",
  "Ctrl+T opens a new tab on the same folder, Ctrl+W closes it, Ctrl+Tab moves to the next one. Tabs are remembered when DORI closes.",
  "**Follow** links the panels: going into a folder in one takes the other into the folder of the same name.",
]);
H2("Keys");
TableOf(["Key", "Action"], [
  ["↑ / ↓, Page Up / Down, Home / End", "Move the cursor (and select that row)"],
  ["Shift + the above", "Extend the selection"],
  ["Space or Insert", "Select or unselect the cursor row, and move down"],
  ["Ctrl+A", "Select all files"],
  ["Enter / Backspace", "Open / go up"],
  ["Tab", "Switch panels"],
  ["F2 / F3 / Shift+F3 / F9", "Rename / view / hex editor / live preview"],
  ["F5 / F6", "Copy / move to the other panel"],
  ["F7 / F8 or Delete", "New folder / delete"],
  ["Ctrl+Z", "Undo the last rename, move or delete"],
  ["Ctrl+R", "Refresh"],
  ["Ctrl+G / Ctrl+Shift+A", "Go to folder / the command palette"],
  ["Ctrl+Shift+T / Ctrl+Shift+F", "Folder tree / flat view"],
  ["+ / - / *", "Select by pattern / unselect by pattern / invert"],
  ["Ctrl+Shift+P", "Save a picture of the window you're in"],
], [3600, 5760]);
P("Every key can be changed in the `<Shortcuts>` section of `Configuration.xml`; the README lists the command names.");

H1("Selecting files");
Bullets([
  "Click selects one item; Ctrl+click adds or removes one; Shift+click selects a range.",
  "**← all** / **all →** select every file in a panel; **← clear** / **clear →** unselect.",
  "Press + to select by a pattern such as `*.log` or `report*`, - to unselect by a pattern, * to invert.",
  "The status bar shows how many items are selected and their total size.",
]);

H1("Working with files");
H2("Copy and move");
P("Select files or folders in one panel and click **copy →** or **move →** (or **← copy** / **← move** the other way), or press F5 / F6 in the active panel. You can also drag them onto the other panel or onto a folder in it: dragging copies, Shift+drag moves.");
P("Copies run in the background in the **File Operations** window, with progress, speed and time left. Pause, resume, cancel or retry them, set a speed limit, or start them later.");
Img("Operations_Window.png", "The File Operations window.", 4.2);
P("When files already exist where they are going, DORI lists them with both sizes and dates and asks, file by file or for all: **Skip**, **Overwrite** or **Keep both**.");
Img("Conflict_Dialog.png", "Choosing what to do with files that already exist.", 4.6);
H2("Delete, rename, new folders and undo");
Bullets([
  "**del** (F8 or Delete) sends the selection to the trash, after asking; you can delete permanently instead. Files on servers and in the cloud are deleted outright.",
  "**ren** (F2) renames one file, or many at once with a pattern, with a preview of the new names.",
  "**mkdir** (F7) makes a folder; **zip** makes an archive of the selection (.zip, .tar.gz, .tar and more).",
  "Ctrl+Z undoes the last rename, move or delete to the trash, up to fifty steps back.",
  "Double-click a file to open it with the program your system uses for it.",
]);
Img("Rename_Dialog.png", "Renaming several files with a pattern.", 5);

H1("Comparing and syncing folders");
P("**Cmp** colours both panels against each other, looking into subfolders too: green is only on this side, blue is newer, grey is older, khaki has the same date but a different size, and coral couldn't be read. Right-click **Cmp** to compare by content instead. Click it again to clear the colours.");
Bullets([
  "**Sync→** and **Sync←** bring the other side up to date: they copy what is new, newer or changed, and never overwrite a newer file. Mirror mode also removes what exists only on the destination.",
  "**⇄** syncs both ways, newest wins, and deletes nothing.",
  "**Saved Sync Jobs** (right-click → File Tools) keeps a sync under a name, to run from the command palette or every day at a set time.",
  "All of them work between any two places: local, server or cloud.",
]);

H1("Viewing and previewing");
P("**F3** opens the selected file in a viewer: text (with syntax colours, and **Edit** for quick changes), hex for anything else, and pictures, stepping through the panel's files without closing. **F9** opens a preview window that follows the cursor. **Shift+F3** opens a hex editor for any file, however large.");
Bullets([
  "Pictures show at their size and format; PDFs as an information card; Word, Excel and PowerPoint files (and OpenDocument) as their text; music and video as their tags; archives as a list of what's inside.",
  "Files on servers and in the cloud aren't downloaded as you move over them; press F3 to open one.",
]);

H1("Archives");
P("Double-click a .zip, .7z, .rar, .tar, .tar.gz, .tar.bz2, .tar.xz or .tar.zst to open it like a folder. Copy or drag files out of it to extract them, or use **Extract Here** (right-click → File Tools). Files can also be added to, renamed in and deleted from .zip and .tar archives.");

H1("Linux servers (SFTP)");
P("Either panel can show a folder on a **Linux server**, or anything else you can reach with SSH (a NAS, a Mac, Windows with OpenSSH), and you work with it like any other folder: copy files to it from the other panel, copy them back, move, delete, rename, make folders, compare and sync.");
P("A server is opened as `sftp://NAME/path`, where NAME is the name you give it in DORI and the path is the server's own: `sftp://APPSERVER01/var/app/drop` is `/var/app/drop` on APPSERVER01.");
Note("**Linux servers or Connect to Server?** Connect to Server (chapter 12) opens SFTP, SMB, FTP and WebDAV servers by saving each as an rclone remote, with its password kept, obscured, in rclone's settings. Linux servers are for the SSH machines you use every day: they live in DORI's own `Configuration.xml`, which is easy to copy to another computer, and with **{ASK}** no password is stored anywhere.");
H2("Adding a server");
Steps([
  "Click **☁** above either panel and choose **Linux servers…** (the first time, **Add a Linux server…**). It is also on the right-click menu under File Tools, and in the command palette.",
  "Click **New** and fill in the fields (below).",
  "Click **Test connection**. With a password asked for when connecting, DORI asks for it and tries it; it isn't kept from a test.",
  "Click **Save**. The servers are written to the `<Servers>` section of `Configuration.xml`.",
  "Click **Open in left panel** or **Open in right panel** to go there now.",
]);
Img("Linux_Servers_Dialog.png", "The Linux Servers dialog, with two servers.", 5.4);
TableOf(["Field", "What to put in it"], [
  ["**Name**", "What DORI calls the server, used in its paths: `sftp://APPSERVER01/…`. Letters, digits, `-`, `_` and `.`."],
  ["**Host**", "The server's DNS name (for example `VAPROSTERAPP01` or `app01.example.com`) or its IP address."],
  ["**Port**", "22, unless the server's administrator says otherwise."],
  ["**User**", "The account to log in as."],
  ["**Password**", "Leave **Ask for the password when connecting** ticked (recommended), or untick it and type the password, or leave it empty to log in with a key."],
  ["**Key file**", "Optional: your private key, such as `~/.ssh/id_ed25519`. With no password and no key file, keys in your ssh-agent are tried."],
  ["**Start folder**", "Optional: the folder the server opens at, such as `/home/appuser`. Otherwise `/`."],
  ["**Known hosts file**", "Optional: such as `~/.ssh/known_hosts`. When set, DORI checks the server's identity (host key) against it and refuses a server that isn't listed or has changed."],
], [2200, 7160]);
H2("Opening a server");
P("Click **☁** and choose the server: your Linux servers come first, with their user and host, then Connect to Server and your cloud remotes. You can also type `sftp://NAME/` or a full path into the path bar, keep a server open in a tab (it reopens next time), or bookmark a server folder.");
Img("Linux_Servers_Menu.png", "The ☁ menu, listing two Linux servers.", 5);
H2("Passwords and {ASK}");
P("A server whose password is **{ASK}** (the ticked box) asks for it the first time you open it in each run of DORI:");
Img("Linux_Server_Login.png", "DORI asking for APPSERVER01's password while the right panel connects.");
Bullets([
  "DORI tries the password at once. If the server turns it down, the box says so and you can type it again; **Cancel** leaves the panel empty.",
  "Once it works, DORI keeps it **in memory only** until DORI closes, so you are asked once per run, not for every folder or copy. It is never written to `Configuration.xml`, to rclone's settings or to any log.",
  "**Forget server passwords** on the ☁ menu makes DORI ask again. If a password stops working while DORI is open (changed, or the account locked), DORI forgets it and asks the next time you open the server.",
  "A password typed into the dialog without the box ticked is saved in `Configuration.xml` as plain text. Only do this on a computer nobody else uses.",
]);
Img("Linux_Server_Wrong_Password.png", "A mistyped password, caught before the panel tries to list anything.", 4.2);
H2("Copying files to a server");
Steps([
  "Open the local folder in one panel and the server folder in the other.",
  "Select the files or folders to send in the local panel.",
  "Click **copy →** (or **← copy**), press F5, or drag them across.",
]);
P("They are copied in the background with progress in the File Operations window, and the server panel shows them when they're done. Copying the other way, from the server panel into a local folder, works the same.");
Img("Linux_Server_Copied.png", "Three files copied from the local folder on the left to /var/app/drop on APPSERVER01.");
Note("The files land with the permissions of the account you log in as, so that account must be allowed to write to the folder. If it isn't, the copy fails with *permission denied* and the File Operations window offers to retry.");
H2("In Configuration.xml");
P("The dialog writes this section, and you can edit it by hand too (DORI reads it again each time the ☁ menu opens):");
Code([
  "<Servers>",
  "  <Server>",
  "    <Name>VAPROSTERAPP01</Name>",
  "    <Host>VAPROSTERAPP01</Host>",
  "    <Port>22</Port>",
  "    <User>appuser</User>",
  "    <Password>{ASK}</Password>",
  "    <StartPath>/var/app</StartPath>",
  "  </Server>",
  "  <Server>",
  "    <Name>WEB02</Name>",
  "    <Host>10.20.30.42</Host>",
  "    <User>deploy</User>",
  "    <Password></Password>",
  "    <KeyFile>~/.ssh/id_ed25519</KeyFile>",
  "    <KnownHostsFile>~/.ssh/known_hosts</KnownHostsFile>",
  "  </Server>",
  "</Servers>",
]);
P("`Name` defaults to `Host` and `Port` to 22; `KeyFile`, `StartPath` and `KnownHostsFile` can be left out.");
H2("What it needs");
P("DORI reaches servers through **rclone** (rclone.org), as it does cloud storage. If rclone isn't installed, DORI offers to download its own copy the first time you open a server; nothing needs administrator rights. The server only needs SSH with SFTP, which every Linux server with SSH has.");

H1("Other servers: Connect to Server");
P("**☁ → Connect to Server…** opens an **SFTP**, **SMB** (Windows share), **FTP/FTPS** or **WebDAV** server from its address and login. Paste a whole address, such as `sftp://me@host:2222/var/www`, `smb://nas/photos`, `\\\\nas\\photos` or `https://cloud.example.com/dav`, and the boxes fill themselves. The server is checked before the panel opens, then saved as an rclone remote, so it is listed under ☁ next time, with its password kept by rclone, obscured.");

H1("Cloud storage");
P("Through rclone, DORI opens Google Drive, OneDrive, Dropbox, Amazon S3, Box and about forty other services as `cloud://REMOTE/path`, and they behave like any other folder.");
Steps([
  "Give a command button the Action `%RCLONECONFIG%` (chapter 15) and click it.",
  "Pick the provider and fill in its fields. For Google Drive, OneDrive, Dropbox and others that sign in through the browser, just click **Add** and sign in.",
  "Click **☁** in either panel and choose the remote.",
]);
Img("Add_rclone_Remote_GoogleDrive.png", "Adding a Google Drive remote.", 4.8);
P("The ☁ menu can also **mount a remote as a drive** other programs can open, and the right-click menu copies a **share link** to a cloud file. The `%RCLONEDIAG%` button opens rclone's diagnostics: where rclone is, its state and log, your remotes (each with a **Delete**), and **Install rclone**.");
Img("rclone_Diagnostics.png", "The rclone Diagnostics dialog.", 5.2);

H1("Bookmarks and the terminal");
P("**Bookmarks** in the centre column lists your saved folders. Send one to the left or right panel, add either panel's folder, or remove one. Local, `sftp://` and `cloud://` folders can all be bookmarked, and Ctrl+1 to Ctrl+9 jump to the first nine.");
Img("Bookmarks.png", "The Bookmarks dialog.", 4.2);
P("**Terminal Here** on a panel's right-click menu opens a terminal in that panel's folder. Set your own terminal in the **System Wide Settings** tab of the button editor.");

H1("Buttons, commands and scripts");
P("The 36 buttons under the panels run programs of your choosing on the selected files. Keep as many **banks** of 36 as you like, with a tab for each. **Edit Buttons…** sets the text, colours, tooltip, the program (**Action**) and its arguments (**Args**), in which these are replaced:");
TableOf(["In Args", "Becomes"], [
  ["`%FD%`", "The selected file or folder (left panel first, then right)"],
  ["`%AF%`", "All selected files, left panel first"],
  ["`%LF1%` / `%RF1%`", "The first selected file in the left / right panel"],
  ["`%LPATH%` / `%RPATH%`", "The folder showing in the left / right panel"],
  ["`%ASK%`, `%ASK:Question%`", "Asks you for a value before running"],
], [2800, 6560]);
P("An Action that is one of these opens part of DORI instead of a program:");
TableOf(["Action", "Opens"], [
  ["`%SERVERS%`", "The Linux Servers dialog (chapter 11)"],
  ["`%RCLONECONFIG%`", "Add a cloud remote (chapter 13)"],
  ["`%RCLONEDIAG%`", "rclone diagnostics"],
  ["`%BUTTONCONFIG%`", "The button editor"],
  ["`%DRIVEINFO%`", "Drive information"],
  ["`%SCRIPT%`", "Runs a DORI script"],
], [2800, 6560]);
Img("AddEditCmdButtonDefinition.png", "The button editor.", 4.4);
Bullets([
  "**Commands…** (Ctrl+Shift+A), the command palette, lists everything DORI can run, every button in every bank, layouts and saved sync jobs; type part of a name and press Enter.",
  "**Layouts** saves both panels' tabs, views and the button bank under a name, to switch back in one click.",
  "The **command line** runs a command in the active panel's folder.",
  "**Scripts**: a small command language (`go ~/Pictures; select *.jpg; copy`) for buttons, the Run Script window, and other programs (`DORI --cmd \"…\"`).",
]);

H1("More tools");
P("Most of these are on a panel's right-click menu, many under **File Tools**, and all are in the command palette.");
TableOf(["Tool", "What it does"], [
  ["Checksums", "MD5, SHA-1, SHA-256 or SHA-512 of the selected files, and compares with a hash you paste."],
  ["Find Duplicates", "Files with identical contents, below the folder or across both panels."],
  ["Find Similar Photos", "Resized copies, re-saved JPEGs and burst shots, the best of each group first."],
  ["Compare Files", "Two files side by side, differences coloured."],
  ["Disk Usage", "What takes the space below a folder, largest first."],
  ["Folder Sizes", "Measures folders so they sort by size (Ctrl+Shift+S)."],
  ["Labels and tags", "Colours and tags on files, also kept by the system (Finder tags, xdg tags)."],
  ["Git column", "Each file's git state inside a repository."],
  ["Find and Replace", "Across files, with a preview and undo (Ctrl+Shift+H)."],
  ["Image Tools", "Resize, turn and convert pictures into new files."],
  ["Remove Photo Details", "Takes the location, or every detail, out of photos."],
  ["PDF Tools", "Merge, split, take out pages and turn pages."],
  ["Convert Audio and Video", "MP3, AAC, Opus, FLAC, MP4, WebM or GIF, with ffmpeg."],
  ["Split and Join", "Cuts a file into pieces and puts them back, checked."],
  ["Export Listing", "The panel's rows as CSV, text or a web page."],
  ["Folder Rules", "Tidy a folder by itself: move, copy or trash matching files."],
  ["Disk Catalogues", "Browse and search a drive while it isn't connected."],
  ["Previous Versions", "Older copies from Btrfs, ZFS, Time Machine or Windows snapshots."],
  ["Trash", "Put back, delete for good, or empty."],
  ["Securely Delete", "Overwrites files before deleting them."],
  ["Set Dates & Permissions", "For many files at once."],
  ["As Administrator", "Delete, copy, move or rename where you lack permission, after the system's password prompt."],
  ["Drives and Devices", "Every drive's space, and Eject."],
], [2600, 6760]);

H1("Themes and display");
P("The **Theme** picker in the centre column switches everything between Light, Dark, System (following your computer), Dracula, Nord, Solarized Light, Solarized Dark and High Contrast; the choice is remembered.");
Img("DORI_Main_Screen_Dracula.png", "The Dracula theme.");
Bullets([
  "Click a column heading to sort by it, again to reverse; right-click one to sort by type or hide columns.",
  "**Show Hidden** shows hidden files and folders.",
  "Screen readers hear the panels and the row under the cursor; **Fonts Larger** on the right-click menu, and the `--scale` option, make everything bigger.",
  "**General Help** lists the features and every key.",
]);

H1("Questions and answers");
H3("The server says the login was turned down.");
P("The user name or password is wrong, or the account needs a key instead. Check **User** in the Linux Servers dialog and type the password again. For a key, untick the password box, leave Password empty and set **Key file**.");
H3("The server's name couldn't be found, or it didn't answer.");
P("Check **Host**: try the full name (`app01.example.com`) or the IP address. Servers inside a company network often need the VPN to be connected.");
H3("I opened a server, cancelled the password, and the panel is empty.");
P("Open it again from the ☁ menu, or press Enter in the path bar, and DORI asks again.");
H3("Does DORI keep my server password?");
P("Not with {ASK}: only in memory, until DORI closes. A password typed into the Linux Servers dialog with the ask box unticked is saved as plain text in `Configuration.xml`; one given to Connect to Server is kept, obscured, in rclone's settings.");
H3("Can I run commands on the server?");
P("Not from the panel; DORI moves files. Use a terminal: `ssh user@host`, or a command button that runs one.");
H3("DORI says rclone isn't installed.");
P("Click **Download** when DORI offers it, or use **Install rclone** in the `%RCLONEDIAG%` dialog. An rclone already on your PATH is used as it is.");

H1("Licence and acknowledgements");
P("DORI (DirOpusReImagined) is open source under the MIT licence, by Lonnie Watson.");
Bullets([
  "Inspired by Directory Opus 4 on the Amiga, by Jonathan Potter.",
  "Built with .NET 10 and Avalonia. Archives through SharpCompress; syntax colouring through SyntaxColorizer; PDFs through PDFsharp.",
  "Servers and cloud storage through rclone (rclone.org, MIT licence), which DORI runs but doesn't include.",
]);
// ───────────── the title page and contents ─────────────
const cover = fs.readFileSync(path.join(images, "Linux_Server_Main.png"));
const coverW = 560, coverH = Math.round(coverW * cover.readUInt32BE(20) / cover.readUInt32BE(16));
const titlePage = [
  new Paragraph({ spacing: { before: 1000 }, children: [new TextRun({ text: "DORI", font: FONT, size: 72, bold: true, color: INK })] }),
  new Paragraph({ spacing: { after: 240 }, border: { bottom: { style: BorderStyle.SINGLE, size: 12, color: ACCENT, space: 8 } }, children: [new TextRun({ text: "DirOpusReImagined · User Guide", font: FONT, size: 40, color: ACCENT })] }),
  new Paragraph({ spacing: { after: 120 }, children: [new TextRun({ text: "A two-panel file manager for Windows, macOS and Linux: your disks, archives, Linux servers and the cloud, side by side.", size: 26, color: MUTED, italics: true })] }),
  new Paragraph({ spacing: { before: 360 }, alignment: AlignmentType.CENTER, children: [new ImageRun({ type: "png", data: cover, transformation: { width: coverW, height: coverH }, altText: { title: "DORI", description: "A local folder and a Linux server side by side", name: "cover" } })] }),
  new Paragraph({ spacing: { before: 480 }, children: [new TextRun({ text: `Version ${version}`, size: 24, bold: true, color: INK })] }),
  new Paragraph({ children: [new TextRun({ text: today, size: 22, color: MUTED })] }),
  new Paragraph({ children: [new PageBreak()] }),
  new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun("Contents")] }),
  ...contents.map((c) => new Paragraph({
    spacing: { after: 80 },
    children: [new InternalHyperlink({ anchor: c.id, children: [new TextRun({ text: c.text, color: INK, size: 23 })] })],
  })),
];
const doc = new Document({
  creator: "DORI",
  title: "DORI User Guide",
  description: `User guide for DORI (DirOpusReImagined) ${version}`,
  styles: {
    default: { document: { run: { font: FONT, size: 22, color: INK } } },
    paragraphStyles: [
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true, run: { font: FONT, size: 36, bold: true, color: ACCENT }, paragraph: { spacing: { before: 120, after: 200 }, keepNext: true, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true, run: { font: FONT, size: 28, bold: true, color: INK }, paragraph: { spacing: { before: 280, after: 120 }, keepNext: true, outlineLevel: 1 } },
      { id: "Heading3", name: "Heading 3", basedOn: "Normal", next: "Normal", quickFormat: true, run: { font: FONT, size: 23, bold: true, color: INK }, paragraph: { spacing: { before: 200, after: 80 }, keepNext: true, outlineLevel: 2 } },
    ],
  },
  numbering: { config: numberings },
  sections: [{
    properties: { page: { size: { width: 12240, height: 15840 }, margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 } }, titlePage: true },
    headers: {
      default: new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT, children: [new TextRun({ text: "DORI · User Guide", size: 16, color: MUTED })] })] }),
      first: new Header({ children: [new Paragraph({ children: [] })] }),
    },
    footers: {
      default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [new TextRun({ children: ["Page ", PageNumber.CURRENT, " of ", PageNumber.TOTAL_PAGES], size: 16, color: MUTED })] })] }),
      first: new Footer({ children: [new Paragraph({ children: [] })] }),
    },
    children: [...titlePage, ...body],
  }],
});

Packer.toBuffer(doc).then((buf) => {
  fs.writeFileSync(out, buf);
  console.log(`Wrote ${out}: ${chapter} chapters, ${figure} figures.`);
});
