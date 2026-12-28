# Disposable synthetic APK only. No signing key access, no Internet permission, no GitHub writes.
[CmdletBinding()]
param([string]$PlatformJar,[string]$Sdk=$env:ANDROID_SDK_ROOT)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$work=Join-Path ([IO.Path]::GetTempPath()) ('bulba-fixture-'+[Guid]::NewGuid().ToString('N'))
$android=Join-Path $work 'android'
New-Item $android -ItemType Directory -Force | Out-Null
Copy-Item -LiteralPath "$root/../catalog.json" -Destination $work
Copy-Item -LiteralPath "$root/res","$root/src","$root/Build.ps1" -Destination $android -Recurse
$src="$android/src/dev/bylbyshik/bulba"
Copy-Item -LiteralPath "$PSScriptRoot/DiscoveryFixture.java" -Destination $src
$activity=Get-Content "$src/BulbaActivity.java" -Raw
$activity=$activity.Replace('Discovery::read','new DiscoveryFixture()').Replace('Catalog.releases(','DiscoveryFixture.releases(')
if(!$activity.Contains('new DiscoveryFixture()') -or !$activity.Contains('DiscoveryFixture.releases(')){throw 'Review test hooks'}
[IO.File]::WriteAllText("$src/BulbaActivity.java",$activity)
$manifest=Get-Content "$root/AndroidManifest.xml" -Raw
$manifest=$manifest.Replace('package="dev.bylbyshik.bulba"','package="dev.bylbyshik.bulba.fixture"')
$manifest=$manifest.Replace('android:name=".BulbaActivity"','android:name="dev.bylbyshik.bulba.BulbaActivity"')
$manifest=$manifest.Replace('android:name=".ApkProvider"','android:name="dev.bylbyshik.bulba.ApkProvider"')
$manifest=$manifest.Replace('dev.bylbyshik.bulba.packages','dev.bylbyshik.bulba.fixture.packages')
$manifest=$manifest.Replace('<uses-permission android:name="android.permission.INTERNET"/>','')
$manifest=$manifest.Replace('<uses-permission android:name="android.permission.REQUEST_INSTALL_PACKAGES"/>','')
$manifest=$manifest.Replace('android:label="Бульба"','android:testOnly="true" android:label="Бульба · Тест"')
if($manifest.Contains('uses-permission') -or !$manifest.Contains('testOnly="true"')){throw 'Unexpected fixture permissions'}
[IO.File]::WriteAllText("$android/AndroidManifest.xml",$manifest)
& "$android/Build.ps1" -PlatformJar $PlatformJar -Sdk $Sdk -Output "$root/build/DiscoveryFixture.apk"
