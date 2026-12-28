[CmdletBinding()]
param(
    [string]$Sdk = $env:ANDROID_SDK_ROOT,
    [string]$PlatformJar,
    [string]$Output = (Join-Path $PSScriptRoot 'build/Bulba-Launcher.apk'),
    [switch]$Release,
    [switch]$Check,
    [string]$SigningFolder = (Join-Path $env:LOCALAPPDATA 'BulbaSigning/Android')
)
$ErrorActionPreference='Stop'
function Invoke-BulbaBuildTool([string]$program,[string[]]$arguments) {
    & $program @arguments
    if ($LASTEXITCODE) {throw "$program failed ($LASTEXITCODE)"}
}
if(!$Sdk){$Sdk=Join-Path $env:LOCALAPPDATA 'Android/Sdk'}
$tools=Get-ChildItem "$Sdk/build-tools" -Directory |Where-Object {$_.Name -match '^\d+\.\d+\.\d+$'}|Sort-Object {[version]$_.Name} -Descending|Select-Object -First 1 -ExpandProperty FullName
if(!$PlatformJar){
    $p=Get-ChildItem "$Sdk/platforms" -Directory|Where-Object {$_.Name -match '^android-\d+$'}|Sort-Object {[int]$_.Name.Substring(8)} -Descending|Select-Object -First 1 -ExpandProperty FullName
    $PlatformJar=Join-Path $p 'android.jar'
}
$android=(Resolve-Path -LiteralPath $PlatformJar).Path
$out=[IO.Path]::GetFullPath($Output)
$work=Join-Path ([IO.Path]::GetTempPath()) ('bulba-'+[Guid]::NewGuid().ToString('N'))
$classes="$work/classes"
New-Item -ItemType Directory -Force -Path $classes,"$work/dex","$work/assets",([IO.Path]::GetDirectoryName($out))|Out-Null
Copy-Item -LiteralPath "$PSScriptRoot/../catalog.json" -Destination "$work/assets/catalog.json"
$catalog=Get-Content "$work/assets/catalog.json" -Raw|ConvertFrom-Json
$expected=@('orbit','aura','im','boxes','sigil','bulba','noxis')
$listed=@($catalog.apps|Where-Object {$_.android}|ForEach-Object {$_.id})
if(Compare-Object $expected $listed){throw 'Review Android package mappings and manifest queries for catalog changes.'}
& javac -version
$sources=@(Get-ChildItem "$PSScriptRoot/src" -Filter '*.java' -File -Recurse|Select-Object -ExpandProperty FullName)
Invoke-BulbaBuildTool 'javac' (@('--release','11','-encoding','UTF-8','-classpath',$android,'-d',$classes)+$sources)
Invoke-BulbaBuildTool 'jar' @('cf',"$work/classes.jar",'-C',$classes,'.')
if($Check){
    & "$PSScriptRoot/tests/Check-Icons.ps1"
    Invoke-BulbaBuildTool 'javac' @('--release','11','-encoding','UTF-8','-classpath',$classes,'-d',$classes,"$PSScriptRoot/tests/ReleaseChecks.java")
    Invoke-BulbaBuildTool 'java' @('-cp',$classes,'dev.bylbyshik.bulba.ReleaseChecks')
}
Invoke-BulbaBuildTool "$tools/d8.bat" @('--min-api','26','--lib',$android,'--output',"$work/dex","$work/classes.jar")
# Stage resources under an ASCII temporary path for aapt2 on Windows.
Copy-Item -LiteralPath "$PSScriptRoot/res" -Destination "$work/res" -Recurse
Copy-Item -LiteralPath "$PSScriptRoot/AndroidManifest.xml" -Destination "$work/AndroidManifest.xml"
Invoke-BulbaBuildTool "$tools/aapt2.exe" @('compile','--dir',"$work/res",'-o',"$work/res.zip")
Invoke-BulbaBuildTool "$tools/aapt2.exe" @('link','-I',$android,"$work/res.zip",'-A',"$work/assets",'--manifest',"$work/AndroidManifest.xml",
    '--min-sdk-version','26','--target-sdk-version','35','--version-code','10200','--version-name','1.2.0','-o',"$work/unsigned.apk")
Invoke-BulbaBuildTool 'jar' @('uf',"$work/unsigned.apk",'-C',"$work/dex",'classes.dex')
Invoke-BulbaBuildTool "$tools/zipalign.exe" @('-f','-P','16','4',"$work/unsigned.apk","$work/aligned.apk")
if($Release){
    $key=Join-Path $SigningFolder 'Bulba.p12'
    $passwordFile=Join-Path $SigningFolder 'password.dpapi'
    if(!(Test-Path $key -PathType Leaf) -or !(Test-Path $passwordFile -PathType Leaf)){
        throw 'Missing release signer. Only for a brand new app, initialize it once with New-Signer.ps1.'
    }
    $password=Get-Content -LiteralPath $passwordFile -Raw|ConvertTo-SecureString
    $sign=@('--ks',$key,'--ks-key-alias','bulba','--ks-pass','env:BULBA_LOCAL_APK_KEY','--key-pass','env:BULBA_LOCAL_APK_KEY')
}else{
    $key=Join-Path $HOME '.android/debug.keystore'
    if(!(Test-Path $key -PathType Leaf)){throw 'Missing Android debug keystore.'}
    $sign=@('--ks',$key,'--ks-key-alias','androiddebugkey','--ks-pass','pass:android','--key-pass','pass:android')
}
try {
    if($Release){$env:BULBA_LOCAL_APK_KEY=[Net.NetworkCredential]::new('',$password).Password}
    Invoke-BulbaBuildTool "$tools/apksigner.bat" (@('sign')+$sign+@('--v4-signing-enabled','false','--out',$out,"$work/aligned.apk"))
} finally {
    if ($Release) { $env:BULBA_LOCAL_APK_KEY=$null; $password.Dispose() }
}
Invoke-BulbaBuildTool "$tools/apksigner.bat" @('verify','--verbose',$out)
Get-FileHash $out -Algorithm SHA256|Format-List Path,Hash
