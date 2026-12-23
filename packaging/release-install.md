<!-- The start of every tagged release's notes (build.yml prepends it to GitHub's generated changelog). -->
## Install

One download per system, with everything inside (no .NET to install). Each comes with a sample `serverconfig.json`:
put your servers and credentials in it and keep it beside the program (on macOS, beside `ServerWatcher.app`).

- **Windows** (`win-x64`, `win-arm64`): unzip and run `ServerWatcher.exe`.
- **macOS** (`osx-arm64` for Apple silicon, `osx-x64` for Intel): untar and open `ServerWatcher.app`. It isn't signed with an Apple developer ID, so the first time macOS won't open it ("Apple could not verify ServerWatcher is free of malware"): choose **Done**, then open **System Settings › Privacy & Security**, scroll down to the note about ServerWatcher and click **Open Anyway** (and **Open Anyway** again, with your password). After that it opens like any other app. If macOS says instead that it "is damaged and can't be opened", it isn't: in Terminal, in the folder the app is in, clear the download mark once, then open it:
  ```bash
  xattr -dr com.apple.quarantine ServerWatcher.app
  ```
- **Linux** (`linux-x64`, `linux-arm64`): untar and run `./ServerWatcher`. To put it in the app launcher with its icon, run `./ServerWatcher install-desktop` once (`uninstall-desktop` takes it out).

`ServerWatcher --version` prints the version.
