# 🥔 Бульба · Bulba Launcher

**[Download for Windows x64](https://github.com/BYlbyshik/Bulba-Launcher/releases/latest/download/Bulba-Launcher.exe) · [Download for Android](https://github.com/BYlbyshik/Bulba-Launcher/releases/latest/download/Bulba-Launcher.apk) · [Release history](https://github.com/BYlbyshik/Bulba-Launcher/releases)**

One catalog for the BYlbyshik apps you use on your PC and phone. Search on Windows, choose an edition of Orbit, check installed versions and download updates from the original GitHub repositories. The interface is in Russian.

![Bulba Launcher on Windows](docs/windows.png)

## Choose an app

| Project | Windows | Android |
| --- | --- | --- |
| [Orbit](https://github.com/BYlbyshik/orbit-launcher) | Launcher, Messenger or Complete | Mobile, Messenger or Complete in Preview, plus the stable app |
| [AURA](https://github.com/BYlbyshik/AURA) | Music player with setup and portable editions | Music player |
| [ImLauncher](https://github.com/BYlbyshik/ImLauncher) | Game and modpack manager, beta | — |
| [Коробки](https://github.com/BYlbyshik/box-inventory) | Home inventory | Inventory with QR labels |
| [DiskScope](https://github.com/BYlbyshik/DiskScope) | Disk map, requires .NET 8 Desktop Runtime x64 | — |
| [SIGIL](https://github.com/BYlbyshik/SIGIL) | — | Printable patterns for messages |

Click the ginger kitten in the Windows banner or tap the illustration on Bulba’s Android details page to send a little heart. Look for a [second kitten](docs/kitten.png) when your apps are up to date.

## On Windows

Run `Bulba-Launcher.exe` on Windows 10 or 11 x64. Keep the executable in a folder you can reopen. It includes the .NET runtime. Choose **Настройки** to change the destination of new portable installs or turn off desktop shortcuts. **Загрузки** shows progress and lets you cancel active downloads. Up to two packages can download at once.

- Orbit opens its own installer with the selected edition. Confirm the destination and shortcuts there. Run the installer again to change editions without removing the Windows profile.
- Bulba places portable apps in per-version directories and tracks them in `%LOCALAPPDATA%\Bulba\preferences.json`. Use the app details to reinstall a version, move old versions to the Recycle Bin or remove a managed install. Back up files you saved inside an app directory before removing it.
- Bulba detects registered Orbit installs and recognizes some existing AURA and ImLauncher installations. Use the original updater for external portable apps. AURA Portable uses AURA's normal data directory. For file associations, protocol registration and automatic discovery from Orbit, choose **Полная установка** on the AURA page. To use the portable build instead, choose **Портативная**.
- **Обновления** lists available updates. When Bulba itself is updated, the replacement opens after other jobs finish. Reopen the new copy from its desktop shortcut or version directory later.

## On Android

Open the APK and confirm installation with Android. Choose a package in the catalog and tap **Скачать**. Android may ask you to allow installs from Bulba. Each package needs your confirmation in the system installer. See the [Android guide](android/README.md) for permissions, supported versions and build steps.

<p align="center">
  <img src="docs/android.png" width="31%" alt="Android app catalog">
  <img src="docs/editions.png" width="31%" alt="Orbit edition selection">
  <img src="docs/friends.png" width="31%" alt="Bulba hugs a ginger kitten">
</p>

**Existing Orbit Preview users should choose Complete** to keep their profile. The other two editions have separate local identities and their own data directories. They can be installed together.

## Where the files come from

The two clients bundle [catalog.json](catalog.json) and look up public release metadata for the supported apps on GitHub. They check the release URL, byte count and SHA-256 digest before installation. Android also checks the APK package name and version. A match with GitHub's metadata is an integrity check. It does not provide independent publisher authentication. No GitHub token or Bulba account is required.

## Build and test

For the Windows client use a .NET 8 compatible SDK on Windows with PowerShell 7.

```powershell
./windows/Build.ps1 -Test
```

The self-contained executable goes to `artifacts/windows`. Local checks cover release selection, invalid downloads, ZIP paths, saved library preferences and desktop layouts. The optional `--check-feed` switch checks public release metadata. The optional `--check-install` switch downloads DiskScope and ImLauncher to a fresh temporary folder, creates shortcuts in that folder and reopens its test library without launching the packages. Both write a report in the current directory.

Android builds use the Android SDK and a JDK. Keep your signing material outside the checkout. See [building the APK](android/README.md).

[Third-party notices](notices/README.md)
