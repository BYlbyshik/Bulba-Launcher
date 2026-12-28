# Publish a project in Bulba

Publish a public, non-fork repository under [BYlbyshik](https://github.com/BYlbyshik). Starting with Bulba 1.1 on Windows and Android, the catalog lists new projects automatically. The name, description and GitHub links work even before the first release. Disabled repositories and forks are skipped. Existing built-in entries keep their edition and installer logic.

## Add an icon

Place a square PNG in the default branch. The clients try `icon.png`, `assets/icon.png`, `logo.png` and `assets/logo.png` in order. A custom icon path takes priority. A 256 or 512 pixel image works well. Each dimension must be at most 2048 pixels and the file must fit within 1 MiB. Use a relative path with letters, digits, periods, underscores, slashes or hyphens. Avoid spaces, parent directories and external URLs.

## Enable downloads

Add an optional `bulba.json` in the root of the default branch. Save it as UTF-8, up to 32 KiB. Replace this fictional example with your own package and filenames.

```json
{
  "name": "Luna",
  "description": "A pocket lunar calendar",
  "icon": "art/luna.png",
  "windows": { "asset": "Luna-*.exe" },
  "android": { "asset": "Luna-*.apk", "packageId": "dev.example.luna" }
}
```

- Omit either platform if the project only supports the other. The description is plain text. The display name, icon and description are optional.
- Publish a stable GitHub Release in that repository with a tag such as `v1.2.3`. Attach `Luna-1.2.3.exe` and `Luna-1.2.3.apk`. One asterisk expands to the version without the leading v. Exact names such as `Luna.apk` also work.
- Use the actual Android application ID. Keep the signing identity and increase the Android version code across releases. Android requires confirmation to install.
- Bulba checks the GitHub release URL, asset size and SHA-256 digest. The Windows client asks where to save a discovered EXE. You decide when to run it. A manifest cannot specify a remote server, launch command or installation directory.
- A project without a compatible asset remains accessible on GitHub.

## Refresh and offline use

Open the catalog with an internet connection or use its refresh button. Automatic checks reuse recent results for about an hour. On a slow connection or when the public API is rate-limited, the last saved catalog stays available. A newly published icon can take longer to appear than the project itself. GitHub serves both the [repository list](https://docs.github.com/en/rest/repos/repos#list-repositories-for-a-user) and release files. No third-party catalog server or sign-in is required.
