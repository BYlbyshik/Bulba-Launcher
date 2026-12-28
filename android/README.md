# Бульба for Android

The Android app reads the shared [catalog](../catalog.json) bundled in its APK. It lists Android releases of Orbit, AURA, Коробки, SIGIL and Bulba Launcher. It shows installed versions and available updates, lets you queue downloads, and hands each verified package to Android for confirmation. The launcher can open applications after installation. Android 8 or later is required for Bulba. Individual applications may require a newer version.

## Install

1. Download `Bulba-Launcher.apk` from the [official releases](https://github.com/BYlbyshik/Bulba-Launcher/releases).
2. Open the APK and confirm installation in Android.
3. Choose an application or a specific Orbit edition, then tap **Скачать**. For the first install, Android asks whether Бульба may request package installations. You can revoke this permission in system settings.
4. Confirm the selected APK in Android. Return to **Установлено** to launch the app or **Обновления** to check versions. The arrow at the top opens pending downloads.

**Orbit Complete**, **Orbit Mobile** (assistant) and **Orbit Messenger** are independent Preview packages. They can coexist. Each has a separate profile. The stable version of Orbit Mobile remains on its original application ID. Installing another edition does not transfer profiles.

## Release policy

The app requests public metadata from `api.github.com/repos/BYlbyshik` for the projects listed in the embedded catalog. It caches the public version data locally for one hour. The refresh button requests new data immediately. Stable releases use `vMAJOR.MINOR.PATCH`. Orbit previews use `android-MAJOR.MINOR.PATCH-preview.N` with the prerelease flag. Version selection is numeric and independent of release listing order. Only explicitly named packages are queried on the device. No account or personal token is needed.

Downloads must match the application's expected GitHub repository, tag, asset name, file size and SHA-256 digest. The launcher checks the application ID, package version and upgrade code before requesting installation. Android handles signing checks and user consent. These checks rely on the publisher's GitHub account and Android signing keys. No APK is installed silently. A download stays in the app's private cache. Cache files older than a day are cleaned on startup.

## Build and test

On Windows with PowerShell 7, JDK 17+ and Android SDK Platform 35 and Build Tools 35 or newer, run the following from the Android folder. A local debug keystore is required for a debug build.

```powershell
./Build.ps1 -Check
```

Provide `-Sdk` or `-PlatformJar` to select another SDK installation. Output is written to `build/Bulba-Launcher.apk`. `-Check` runs offline tests for release selection, redirects, file size and digest validation. On a disposable emulator with a 400 × 840 dp viewport, use the following command to verify the catalog, Orbit editions, details and installed versions.

```powershell
./tests/Check-Emulator.ps1 -Serial emulator-5554
```

For a new independent application ID only, initialize a separate release signer once with `New-Signer.ps1`. Existing publishers must retain their original signing key. The script refuses to replace an existing signing directory. Store a protected backup of the signing key and password separately. The Windows DPAPI file alone is tied to the originating user profile and machine. Never commit signing material.

```powershell
./Build.ps1 -Release -Check
```
