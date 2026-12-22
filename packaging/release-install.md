<!-- The start of every tagged release's notes (build.yml prepends it to GitHub's generated changelog). -->
## Install

One zip per system, with everything inside (no .NET to install). The user guide is `DORI-User-Guide.pdf`.

- **Windows** (`win-x64`, `win-arm64`, `win-x86`): unzip and run `DirOpusReImagined.exe`. `Configuration.xml` beside it is yours to edit.
- **macOS** (`osx-arm64` for Apple silicon, `osx-x64` for Intel): unzip and open `DirOpusReImagined.app` (drag it to Applications if you like). It isn't signed with an Apple developer ID, so the first time macOS won't open it ("Apple could not verify DirOpusReImagined is free of malware"): choose **Done**, then open **System Settings › Privacy & Security**, scroll down to the note about DirOpusReImagined and click **Open Anyway** (and **Open Anyway** again, with your password). After that it opens like any other app. If macOS says instead that it "is damaged and can't be opened", it isn't: in Terminal, in the folder the app is in, clear the download mark once, then open it:
  ```bash
  xattr -dr com.apple.quarantine DirOpusReImagined.app
  ```
  The first start puts the default settings in `~/Library/Application Support/dori/`, where you can edit them.
- **Linux** (`linux-x64`, `linux-arm64`): unzip and run `./DirOpusReImagined`. To put it in the app launcher with its icon, run `./DirOpusReImagined install-desktop` once (`uninstall-desktop` takes it out). `Configuration.xml` beside it is yours to edit.
