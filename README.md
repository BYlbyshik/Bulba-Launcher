# 🥔 Bulba Launcher

**[Download for Windows x64](https://github.com/BYlbyshik/Bulba-Launcher/releases/latest/download/Bulba-Launcher.exe) · [Download for Android](https://github.com/BYlbyshik/Bulba-Launcher/releases/latest/download/Bulba-Launcher.apk) · [Release history](https://github.com/BYlbyshik/Bulba-Launcher/releases)**

Explore BYlbyshik’s public projects, read their source and install apps from GitHub Releases. Bulba works on Windows and Android, with a Russian interface and an offline catalog. GitHub hosts the projects and downloads. No Bulba account or separate server is needed.

![Bulba Launcher on Windows](docs/windows.png)

## Automatic catalog

Bulba checks [public repositories](https://github.com/BYlbyshik?tab=repositories) on GitHub and keeps the last successful catalog for offline use. The built-in apps work on the first launch, too. To publish a new app, put `icon.png` in the repository root. Add [a small bulba.json file](docs/catalog.md) for a custom icon path or verified downloads. No separate catalog service is needed.

## Built-in apps

| Project | Windows | Android |
| --- | --- | --- |
| [Orbit](https://github.com/BYlbyshik/orbit-launcher) | Launcher, Messenger or Complete | Mobile Assistant, Messenger, Complete or Classic |
| [AURA](https://github.com/BYlbyshik/AURA) | Music player with setup and portable editions | Music player |
| [ImLauncher](https://github.com/BYlbyshik/ImLauncher) | Game and modpack manager, beta | [Android beta](https://github.com/BYlbyshik/ImLauncher/releases/tag/android-v0.3.1) |
| [NOXIS](https://github.com/BYlbyshik/NOXIS) | Desktop client installer | ARM64 test APK |
| [Boxes (Коробки)](https://github.com/BYlbyshik/box-inventory) | Home inventory | Inventory with QR labels |
| [DiskScope](https://github.com/BYlbyshik/DiskScope) | Disk map, requires .NET 8 Desktop Runtime x64 | — |
| [SIGIL](https://github.com/BYlbyshik/SIGIL) | — | Printable patterns for messages |
| [Bulba Launcher](https://github.com/BYlbyshik/Bulba-Launcher) | App catalog and updates | App catalog and updates |

Click the ginger kitten in the Windows banner or tap the illustration on Bulba’s Android details page to send a little heart. Look for a [second kitten](docs/kitten.png) when your apps are up to date.

## On Windows

- **Главная** shows every project, including repositories without installers. Filter by Windows or Android. Press **Ctrl+F** to search names, descriptions, platforms or languages. Select a card for project details. The Android filter links to releases that you can install on your phone.
- **Исходный код** lists repositories with their primary language and last push date when available. Choose **Файлы** to browse the default branch and read README files and source code in Bulba. **URL для Git** copies the HTTPS clone URL. **Esc** returns to the parent folder or previous list.
- **Релизы** shows recent compatible Windows packages by publication date. Select one to read its notes or choose a version. The project links at the top open the complete release history on GitHub, including Android.

The read-only browser requests folders and files as you open them. It displays UTF-8 text up to 256 KiB. Open GitHub to view binary assets, larger files and other branches. Browsing does not execute repository code. GitHub's public API rate limits apply.

Run `Bulba-Launcher.exe` on Windows 10 or 11 x64. Keep the executable in a folder you can reopen. It includes the .NET runtime. Choose **Настройки** to change the destination of new portable installs or turn off desktop shortcuts. **Загрузки** shows progress and lets you cancel active downloads. Up to two packages can download at once.

- NOXIS opens its own Windows x64 installer. Download the optional [Windows and Linux servers](https://github.com/BYlbyshik/NOXIS/releases) separately.
- Orbit opens its own installer with the selected edition. Confirm the destination and shortcuts there. Run the installer again to change editions without removing the Windows profile.
- Bulba places portable apps in per-version directories and tracks them in `%LOCALAPPDATA%\Bulba\preferences.json`. Use the app details to reinstall a version, move old versions to the Recycle Bin or remove a managed install. Back up files you saved inside an app directory before removing it.
- Bulba detects registered Orbit installs and recognizes some existing AURA and ImLauncher installations. Use the original updater for external portable apps. AURA Portable uses AURA's normal data directory. For file associations, protocol registration and automatic discovery from Orbit, choose **Полная установка** on the AURA page. To use the portable build instead, choose **Портативная**.
- **Обновления** lists available updates. When Bulba itself is updated, the replacement opens after other jobs finish. Reopen the new copy from its desktop shortcut or version directory later.

## On Android

Open the APK and confirm installation with Android. Choose a package in the catalog and tap **Скачать**. Android may ask you to allow installs from Bulba. Each package needs your confirmation in the system installer. See the [Android guide](android/README.md) for permissions, supported versions and build steps.

<p align="center">
  <img src="docs/android.png" width="31%" alt="Android app catalog">
  <img src="docs/editions.png" width="31%" alt="Orbit edition selection">
  <img src="docs/platforms.png" width="31%" alt="ImLauncher Beta and NOXIS in the Android catalog">
</p>

**Keep your existing Orbit profile.** Select Classic for the former stable Orbit Mobile. For a Preview install, choose the same edition. The original all-in-one Preview upgrades to Complete. The four packages have independent profiles and can coexist. [Orbit edition guide](https://github.com/BYlbyshik/orbit-launcher#orbit-mobile).

## Icons and platform support

Bulba bundles the original project artwork so icons are visible offline before installation. Windows reads the installed application's executable icon in the background. Android asks the package manager for each installed edition. If the file is missing, Bulba keeps showing the bundled icon. Browsing the catalog never downloads a whole application just to obtain its icon.

| Windows catalog entry | Bundled source |
| --- | --- |
| Orbit Launcher and Messenger | [Orbit 3.0.14 edition artwork](https://github.com/BYlbyshik/orbit-launcher/blob/v3.0.14/Installer/EditionIcons.cs) from the Windows installer |
| AURA | Icon group 103 from the [0.3.11 portable player](https://github.com/BYlbyshik/AURA/releases/tag/v0.3.11) |
| ImLauncher | Icon group 101 from the [Beta 23 application](https://github.com/BYlbyshik/ImLauncher/releases/tag/v0.2.0-beta.23) |
| NOXIS | [0.11.5 desktop icon](https://github.com/BYlbyshik/NOXIS/blob/v0.11.5/icon.ico) |
| Boxes | [1.4.0 desktop icon](https://github.com/BYlbyshik/box-inventory/blob/v1.4.0/Desktop/BoxInventory.ico) |
| DiskScope | [1.3.0 desktop icon](https://github.com/BYlbyshik/DiskScope/blob/v1.3.0/DiskScope.ico) |
| SIGIL | [Android vector](android/res/drawable/app_sigil.xml) shared with the Android catalog |

See the [Android icon sources](android/README.md#official-icons). On Windows, the SIGIL page lets you copy the Android release link. The Android catalog features ImLauncher Beta alongside NOXIS. DiskScope remains in the Windows section. NOXIS currently requires an ARM64 Android device.

## Where the files come from

The two clients bundle [catalog.json](catalog.json) and look up public release metadata for the supported apps on GitHub. They check the release URL, byte count and SHA-256 digest before installation. Android also checks the APK package name and version. A match with GitHub's metadata is an integrity check. It does not provide independent publisher authentication. No GitHub token or Bulba account is required.

## Build and test

For the Windows client use a .NET 8 compatible SDK on Windows with PowerShell 7.

```powershell
./windows/Build.ps1 -Test
```

The self-contained executable goes to `artifacts/windows`. Local checks cover project discovery, icon fallback, offline catalog recovery, release selection, invalid downloads, ZIP paths, saved library preferences and desktop layouts. The optional `--check-feed` switch checks public release metadata, the Bulba repository and its README, then renders screenshots from live results. The optional `--check-install` switch downloads DiskScope and ImLauncher to a fresh temporary folder, creates shortcuts in that folder and reopens its test library without launching the packages. Both write a report in the current directory.

Android builds use the Android SDK and a JDK. Keep your signing material outside the checkout. See [building the APK](android/README.md).

[Third-party notices](notices/README.md)
