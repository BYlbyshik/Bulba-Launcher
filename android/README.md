# Bulba Launcher for Android

The Android app reads the shared [catalog](../catalog.json) bundled in its APK. It lists Android releases of Orbit, AURA, ImLauncher Beta, Boxes (Коробки), SIGIL, NOXIS and Bulba Launcher. It shows installed versions and available updates, lets you queue downloads, and hands each verified package to Android for confirmation. Built-in applications can be opened from Bulba after installation. Projects discovered at runtime cannot supply launch commands. Android 8 or later is required for Bulba. Individual applications may require a newer version.

## Install

1. Download `Bulba-Launcher.apk` from the [official releases](https://github.com/BYlbyshik/Bulba-Launcher/releases).
2. Open the APK and confirm installation in Android.
3. Choose an application or a specific Orbit edition, then tap **Скачать**. For the first install, Android asks whether Bulba may request package installations. You can revoke this permission in system settings.
4. Confirm the selected APK in Android. Return to **Установлено** to launch the app or **Обновления** to check versions. The arrow at the top opens pending downloads.

**Orbit Complete**, **Orbit Mobile** (assistant), **Orbit Messenger** and **Orbit Classic** can coexist. Each has a separate profile. From 3.0.15, Classic updates the original Orbit Mobile package and the other three stable APKs update their matching Preview packages. Bulba picks the stable asset for each existing ID once published. Installing another edition does not transfer profiles.

**[ImLauncher Beta](https://github.com/BYlbyshik/ImLauncher/releases/tag/android-v0.3.1)** supports Android 8 and later. Its own card in the catalog shows the beta channel. Bulba detects `ru.imcraft.imlauncher` and compares its installed numeric version with the latest matching Android beta. Version 0.3.1 has Android version code 4.

<img src="../docs/imlauncher.png" width="300" alt="ImLauncher Beta download in Bulba for Android">

**NOXIS** currently ships as a test build for ARM64 phones. Bulba shows the project on all devices and only offers the APK when Android reports `arm64-v8a` support. The **Для Windows** section links to the DiskScope project. Bulba skips APK requests for Windows-only entries.

## Official icons

The catalog, edition picker, downloads, installed apps, updates and details screens use Android's `PackageManager.getApplicationIcon` for the individual installed package. The launcher checks package changes when you return to it. When a package has not been installed or its resources are unavailable, Bulba uses the release artwork bundled in its own APK. Icons work offline. Browsing never downloads another APK to obtain its icon. New repositories use cached PNG thumbnails, with a 1 MiB download limit and a maximum source size of 2048 × 2048 pixels.

| Edition | Package | Original release resource |
| --- | --- | --- |
| AURA | `app.aura.music` | [v0.3.11 · ic_aura.xml](https://github.com/BYlbyshik/AURA/blob/v0.3.11/android/app/src/main/res/drawable/ic_aura.xml) |
| SIGIL | `dev.sigil.android` | [v1.0.1 · ic_sigil.xml](https://github.com/BYlbyshik/SIGIL/blob/v1.0.1/app/src/main/res/drawable/ic_sigil.xml) |
| Коробки | `inventory.boxes` | [v1.4.0 · box_icon.xml](https://github.com/BYlbyshik/box-inventory/blob/v1.4.0/res/drawable/box_icon.xml) |
| Orbit Classic | `dev.orbit.launcher.mobile` | [android-3.0.14-preview.2 · orbit_mark.xml](https://github.com/BYlbyshik/orbit-launcher/blob/android-3.0.14-preview.2/mobile/android/res/mipmap-anydpi-v26/orbit_mark.xml) |
| Orbit Complete | `dev.orbit.launcher.mobile.preview` | [android-3.0.14-preview.2 · orbit_mark.xml](https://github.com/BYlbyshik/orbit-launcher/blob/android-3.0.14-preview.2/mobile/android/res/mipmap-anydpi-v26/orbit_mark.xml) |
| Orbit Messenger | `dev.orbit.launcher.mobile.messenger.preview` | [android-3.0.14-preview.2 · orbit_messenger.xml](https://github.com/BYlbyshik/orbit-launcher/blob/android-3.0.14-preview.2/mobile/android/res/mipmap-anydpi-v26/orbit_messenger.xml) |
| Orbit Mobile assistant | `dev.orbit.launcher.mobile.assistant.preview` | [android-3.0.14-preview.2 · orbit_assistant.xml](https://github.com/BYlbyshik/orbit-launcher/blob/android-3.0.14-preview.2/mobile/android/res/mipmap-anydpi-v26/orbit_assistant.xml) |
| NOXIS | `com.kgstudio.noxis` | [v0.11.5 · Android build configuration](https://github.com/BYlbyshik/NOXIS/blob/v0.11.5/buildozer.spec) and [ARM64 APK](https://github.com/BYlbyshik/NOXIS/releases/tag/v0.11.5) |
| ImLauncher | `ru.imcraft.imlauncher` | [android-v0.3.1 · imlauncher.png](https://github.com/BYlbyshik/ImLauncher/blob/android-v0.3.1/android/app/src/main/res/drawable-nodpi/imlauncher.png) |
| DiskScope | Windows | [v1.3.0 · DiskScope.ico](https://github.com/BYlbyshik/DiskScope/blob/v1.3.0/DiskScope.ico) |

- The Android vector resources are byte-for-byte copies from the tags above. The adaptive Orbit icons include their original [foreground layers](https://github.com/BYlbyshik/orbit-launcher/tree/android-3.0.14-preview.2/mobile/android/res/drawable) and [background colors](https://github.com/BYlbyshik/orbit-launcher/blob/android-3.0.14-preview.2/mobile/android/res/values/launcher_colors.xml). Complete and Classic share one adaptive icon.
- Orbit Messenger uses its original adaptive wrapper with the updated [gradient foreground](https://github.com/BYlbyshik/orbit-launcher/blob/android-3.0.15/mobile/android/res/drawable/orbit_messenger.xml) and [monochrome layer](https://github.com/BYlbyshik/orbit-launcher/blob/android-3.0.15/mobile/android/res/drawable/orbit_messenger_mono.xml) from Android 3.0.15.
- NOXIS uses the original `res/mipmap/icon_background.png` and `icon_foreground.png` layers with the APK's 108 dp adaptive icon bounds. The source APK SHA-256 is `f0161d8378638284b91c90d7695765f9b53c9ed206d33fb66b86105ac5b6afea`.
- ImLauncher uses the original PNG from its Android release. DiskScope uses the 48-pixel bitmap from its ICO, saved as a lossless PNG.
- [Check-Icons.ps1](tests/Check-Icons.ps1) checks the resource digests and package visibility rules offline with `Build.ps1 -Check`. Update the tagged links and the corresponding digests together when changing a snapshot.

## Release policy

The embedded catalog stays available offline. Bulba also checks the public repositories owned by BYlbyshik, skipping forks, disabled projects and duplicates. New entries appear under **Ещё на GitHub**. A repository can supply an optional `bulba.json` in its default branch with `name`, `description`, a relative PNG path in `icon`, and an `android` object containing `packageId` and an APK pattern in `asset`. For example, `Moon-*.apk` matches `Moon-1.2.3.apk` in `v1.2.3`. Projects without a matching installable release link to GitHub. Artwork falls back to `icon.png`, `assets/icon.png`, `logo.png`, `assets/logo.png` and finally an initial.

Bulba caches the public catalog, thumbnails and release metadata for one hour. A manual refresh has a 15-second cooldown. Bulba limits public API checks to 48 per hour on the device. Each scan reads up to five 100-entry pages, 42 raw resources and eight additional release feeds. Opening a project can request its release feed separately. A failed listing keeps the previous catalog. Only named package IDs from the catalog are queried. No access token or blanket package visibility permission is required.

Stable releases use `vMAJOR.MINOR.PATCH`. Stable Orbit for Android can also use `android-MAJOR.MINOR.PATCH`. Preview releases use `android-MAJOR.MINOR.PATCH-preview.N` with the prerelease flag. Version selection is numeric and independent of release listing order.

Only ImLauncher uses prerelease tags of the form `android-vMAJOR.MINOR.PATCH` with `ImLauncher-Android-MAJOR.MINOR.PATCH-beta.apk`. Its APK declares a numeric version name without the beta suffix. Windows ZIP files and unrelated prereleases are ignored.

Downloads must match the application's expected GitHub repository, tag, asset name, file size and SHA-256 digest. The launcher checks the application ID, package version and upgrade code before requesting installation. Android handles signing checks and user consent. These checks rely on the publisher's GitHub account and Android signing keys. No APK is installed silently. A download stays in the app's private cache. Cache files older than a day are cleaned on startup.

## Build and test

On Windows with PowerShell 7, JDK 17+ and Android SDK Platform 35 and Build Tools 35 or newer, run the following from the Android folder. A local debug keystore is required for a debug build.

```powershell
./Build.ps1 -Check
```

Provide `-Sdk` or `-PlatformJar` to select another SDK installation. Output is written to `build/Bulba-Launcher.apk`. `-Check` runs offline tests for release selection, redirects, file size and digest validation. On a disposable emulator with a 400 × 840 dp viewport, use the following command to verify the catalog, Orbit editions, details and installed versions.

```powershell
./tests/Check-Emulator.ps1 -Serial emulator-5554
# Optional offline fixture with a separate application ID and no network or install permissions.
./tests/Build-Fixture.ps1
./tests/Check-Emulator.ps1 -Serial emulator-5554 -DiscoveryFixture
```

For a new independent application ID only, initialize a separate release signer once with `New-Signer.ps1`. Existing publishers must retain their original signing key. The script refuses to replace an existing signing directory. Store a protected backup of the signing key and password separately. The Windows DPAPI file alone is tied to the originating user profile and machine. Never commit signing material.

```powershell
./Build.ps1 -Release -Check
```
