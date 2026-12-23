# AGENTS.md

Notes for anyone, human or AI agent, changing this code. `README.md` covers the features, the config file format
and the password tool; this file covers how the code fits together and how to change it safely.

## What this is

A desktop monitor in C# on .NET 9 (`net9.0`) and Avalonia 11.2 that tests SSH logins and optional website checks
against a list of servers, with an SFTP file browser and a password encryption tool. It uses MVVM with
`CommunityToolkit.Mvvm`, and `SSH.NET` for SSH and SFTP. It runs on Windows, Linux and macOS.

## Commands

```bash
dotnet build ServerWatcher.sln -warnaserror       # no global.json: a .NET 9 or 10 SDK; CI uses 10.0.401
dotnet test ServerWatcher.sln                     # xUnit, ServerWatcher.Tests
dotnet run --project ServerWatcher/ServerWatcher.csproj
./publish-linux.sh                                # self-contained single file for linux-x64, into publish/linux-x64
./publish-macos.sh                                # the same for osx-x64
publish-windows.bat                               # the same for win-x64
```

`ServerWatcher --version` prints `ServerWatcher <version>` and exits; `install-desktop` / `uninstall-desktop` add it
to (or take it out of) the Linux app launcher. The version is `<Version>` in `ServerWatcher/ServerWatcher.csproj`.

CI (`.github/workflows/build.yml`) builds with warnings as errors, runs the tests and publishes win-x64, win-arm64,
linux-x64, linux-arm64, osx-x64 and osx-arm64 as single files; pushes to `master` refresh the `latest`
pre-release and a `v*` tag makes a release, whose notes start with `packaging/release-install.md`.

## Layout

- `ServerWatcher/Program.cs`, `App.axaml(.cs)`, `ViewLocator.cs`: the standard Avalonia MVVM start-up, plus
  `--version` and the desktop-entry commands in `Program.Main`, before Avalonia starts.
- `ServerWatcher/Desktop/DesktopEntry.cs`: the Linux desktop entry `install-desktop` writes.
- `ServerWatcher/Models/`: `AppConfiguration` (servers and credential groups), `ServerConfig`, `CredentialGroup`,
  `ServerStatus` (the live SSH and website state of one row) and `RemoteFileInfo`.
- `ServerWatcher/Services/`:
  - `ConfigurationService.cs` loads and saves `serverconfig.json` from the program's folder (`ConfigFolder`), and
    decrypts each password on load.
  - `SshConnectionService.cs` tests a login (`SshClient`) and lists a server's `Path` (`SftpClient`), with a
    10-second timeout on port 22.
  - `WebsiteCheckService.cs` checks a server's `WebSite` URL with `HttpClient`, also with a 10-second timeout.
  - `PasswordEncryptionService.cs` encrypts and decrypts passwords with AES.
- `ServerWatcher/ViewModels/`: `MainWindowViewModel` holds the commands (test all, test one, open the file
  browser, open the website, open the password tool) and resolves host names to IP addresses.
  `FileBrowserViewModel` and `PasswordEncryptionViewModel` back the other two windows.
- `ServerWatcher/Views/`: `MainWindow`, `FileBrowserWindow` and `PasswordEncryptionWindow`.
- `ServerWatcher/serverconfig.json`: a sample config with placeholder hosts, copied to the output folder.

## Rules that keep it working

- **The config lives beside the executable.** `serverconfig.json` is read from the folder of
  `Environment.ProcessPath` (`ConfigurationService.ConfigFolder`), not `AppContext.BaseDirectory`: the single-file
  publish uses `IncludeAllContentForSelfExtract`, which makes `AppContext.BaseDirectory` the temporary folder it
  unpacks to. In a macOS bundle it is the folder that holds `ServerWatcher.app`, so editing the config never
  breaks the bundle's signature. The project copies it to the output and the csproj sets `ExcludeFromSingleFile`,
  keeping it a separate file in single-file publishes. Keep both settings.
- **One self-extracting file.** Publish with `PublishSingleFile`, self-contained, `IncludeNativeLibrariesForSelfExtract`
  and `IncludeAllContentForSelfExtract` (keep the second even though the SDK warns about it), as the publish scripts
  and CI do. CI checks the output is the program and `serverconfig.json` only.
- **The icon** is drawn in `ServerWatcher/Assets/AppIcon.svg` (a server stack with status lights and a heartbeat)
  and `AppIcon-small.svg` (on a pixel grid for 16 to 24 px). `Assets/make-icons.sh` renders them into
  `AppIcon.ico` (the .exe's `ApplicationIcon`, and every window's `Icon`), `AppIcon.png` (embedded, for
  `install-desktop`) and `AppIcon.icns`; commit what it writes. A new window needs `Icon="/Assets/AppIcon.ico"`. On
  macOS CI (on a `macos-15` runner; the rest on Linux) puts the program in `ServerWatcher.app` with `AppIcon.icns`
  and `packaging/macos/Info.plist`, then `codesign --force --sign -` seals the whole bundle ad hoc and
  `codesign --verify --deep --strict` checks it; the arm64 build must start there (`--version`). There's no
  developer ID or notarization, so users click **Open Anyway** in System Settings › Privacy & Security the first
  time; the fallback is `xattr -dr com.apple.quarantine ServerWatcher.app` (README and release notes). On Linux,
  `install-desktop` writes `~/.local/share/applications/serverwatcher.desktop` and the PNG; its `StartupWMClass` is
  the window's X11 class, the assembly name `ServerWatcher`.
- **Encrypted and plain passwords both work.** On load, a password that fails to decrypt is kept as plain text.
  Don't make decryption failures fatal, or existing configs break.
- **The key is fixed in code.** `PasswordEncryptionService` derives its AES key from a passphrase in the source
  and uses a fixed IV. Changing either makes every encrypted password in existing configs unreadable.
- **Never commit real hosts or passwords.** Keep `serverconfig.json` in the repository as placeholders only.
- **Network work stays off the UI thread.** The services wrap blocking `SSH.NET` calls in `Task.Run`; keep new
  network calls asynchronous.
- **Compiled bindings.** `AvaloniaUseCompiledBindingsByDefault` is on, so each view needs an `x:DataType`, and
  binding mistakes fail the build.

## Making a change

- Run the tests, and check network changes by running the app against a server you control (the tests don't
  touch the network).
- Update `README.md` (features, config format, project structure) to match.
- The `publish/` folder is ignored by git; don't commit builds.
