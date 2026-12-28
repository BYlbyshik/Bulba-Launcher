# Run against a caller-provided disposable emulator. No physical device or personal profile.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Serial,
    [int]$AdbPort=5037,
    [string]$Adb=(Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe'),
    [string]$Apk=(Join-Path $PSScriptRoot '../build/Bulba-Launcher.apk'),
    [string]$Results=(Join-Path $PSScriptRoot '../build/checks')
)
$ErrorActionPreference='Stop'
function Invoke-BulbaAdb{
    & $Adb -P $AdbPort -s $Serial @args
    if($LASTEXITCODE){throw "adb command failed ($LASTEXITCODE)"}
}
function Read-BulbaScreen {
    Invoke-BulbaAdb shell uiautomator dump /data/local/tmp/bulba-ui.xml | Out-Null
    $doc=[xml]((Invoke-BulbaAdb shell cat /data/local/tmp/bulba-ui.xml) -join '')
    if(!$doc.SelectNodes("//node[@package='dev.bylbyshik.bulba']").Count){throw 'Bulba is not visible'}
    return $doc
}
function Assert-BulbaIcon([xml]$screen,[string]$name,[string]$packageId) {
    $source='из каталога'
    if($packageId -and (Invoke-BulbaAdb shell pm list packages $packageId | Where-Object {$_ -eq "package:$packageId"})){
        $source='с устройства'
    }
    if(!$screen.SelectSingleNode("//node[@content-desc='Значок $name $source']")){throw "Missing $name icon ($source)"}
}
function Save-BulbaScreen([string]$name) {
    Invoke-BulbaAdb shell screencap -p /data/local/tmp/bulba-screen.png
    Invoke-BulbaAdb pull /data/local/tmp/bulba-screen.png (Join-Path $Results "$name.png") | Out-Null
}
function Open-BulbaPage([string]$title){
    $node=(Read-BulbaScreen).SelectSingleNode("//node[@text='$title' or @content-desc='$title']")
    if(!$node -or $node.bounds -notmatch '\[(\d+),(\d+)\]\[(\d+),(\d+)\]'){throw "Missing $title"}
    $x=([int]$Matches[1]+[int]$Matches[3]) -shr 1
    $y=([int]$Matches[2]+[int]$Matches[4]) -shr 1
    Invoke-BulbaAdb shell input tap $x $y
    Start-Sleep -Milliseconds 400
}
if($Serial -notmatch '^(emulator-|127\.0\.0\.1:)[0-9]+$' -or
   (Invoke-BulbaAdb shell getprop ro.kernel.qemu).Trim() -ne '1'){throw 'Only a disposable Android emulator is supported'}
New-Item $Results -ItemType Directory -Force | Out-Null
Invoke-BulbaAdb install -r (Resolve-Path $Apk).Path
Invoke-BulbaAdb shell am start -W -S -n dev.bylbyshik.bulba/.BulbaActivity
Start-Sleep -Seconds 4
$catalog=Read-BulbaScreen
foreach($name in 'Orbit','AURA','Коробки') {
    if(!$catalog.SelectSingleNode("//node[@text='$name']")){throw "Missing $name in catalog"}
}
Assert-BulbaIcon $catalog 'Orbit Complete' 'dev.orbit.launcher.mobile.preview'
Assert-BulbaIcon $catalog 'AURA' 'app.aura.music'
Assert-BulbaIcon $catalog 'Коробки' 'inventory.boxes'
Assert-BulbaIcon $catalog 'SIGIL' 'dev.sigil.android'
Save-BulbaScreen 'catalog'
if($catalog.SelectSingleNode("//node[@package='dev.bylbyshik.bulba']").bounds -notmatch '\[0,0\]\[(\d+),(\d+)\]'){throw 'Unknown screen bounds'}
$x=[int]($Matches[1]/2)
$top=[int]([int]$Matches[2]*.18)
$bottom=[int]([int]$Matches[2]*.83)
Invoke-BulbaAdb shell input swipe $x $bottom $x $top 420
Start-Sleep -Milliseconds 700
$desktop=Read-BulbaScreen
Assert-BulbaIcon $desktop 'NOXIS' 'com.kgstudio.noxis'
foreach($name in 'DiskScope','ImLauncher'){
    Assert-BulbaIcon $desktop $name ''
    if(!$desktop.SelectSingleNode("//node[@content-desc='Открыть $name на GitHub']")){throw "No project link for $name"}
}
Save-BulbaScreen 'windows'
Open-BulbaPage 'NOXIS'
$noxis=Read-BulbaScreen
Assert-BulbaIcon $noxis 'NOXIS' 'com.kgstudio.noxis'
if((Invoke-BulbaAdb shell getprop ro.product.cpu.abilist) -notmatch 'arm64-v8a'){
    if(!$noxis.SelectSingleNode("//node[contains(@text,'не поддерживает приложения ARM64')]") -or
       $noxis.SelectSingleNode("//node[starts-with(@text,'Скачать')]")){throw 'Wrong ARM64 requirement'}
}
Save-BulbaScreen 'noxis'
Open-BulbaPage 'Назад'
Invoke-BulbaAdb shell input swipe $x $top $x $bottom 420
Start-Sleep -Milliseconds 700
Open-BulbaPage 'Orbit'
$editions=Read-BulbaScreen
foreach($name in 'Orbit Complete','Orbit Mobile','Orbit Messenger') {
    if(!$editions.SelectSingleNode("//node[@text='$name']")){throw "Missing $name"}
}
Assert-BulbaIcon $editions 'Orbit Complete' 'dev.orbit.launcher.mobile.preview'
Assert-BulbaIcon $editions 'Orbit Mobile' 'dev.orbit.launcher.mobile.assistant.preview'
Assert-BulbaIcon $editions 'Orbit Mobile' 'dev.orbit.launcher.mobile'
Assert-BulbaIcon $editions 'Orbit Messenger' 'dev.orbit.launcher.mobile.messenger.preview'
if($editions.SelectNodes("//node[starts-with(@content-desc,'Значок Orbit Mobile ')]").Count -ne 2){throw 'Expected both Mobile editions'}
Save-BulbaScreen 'orbit'
Open-BulbaPage 'Orbit Messenger'
Assert-BulbaIcon (Read-BulbaScreen) 'Orbit Messenger' 'dev.orbit.launcher.mobile.messenger.preview'
Save-BulbaScreen 'messenger'
Open-BulbaPage 'Назад'
Open-BulbaPage 'AURA'
$aura=Read-BulbaScreen
Assert-BulbaIcon $aura 'AURA' 'app.aura.music'
if(!$aura.SelectSingleNode("//node[@text='Источник']")){throw 'Missing source'}
Save-BulbaScreen 'aura'
Open-BulbaPage 'Назад'
Open-BulbaPage 'Установлено'
if(!(Read-BulbaScreen).SelectSingleNode("//node[starts-with(@text,'Установлено') and contains(@text,'1.0.2')]")){throw 'Missing installed version'}
Save-BulbaScreen 'installed'
Open-BulbaPage 'О Бульбе'
if(!(Read-BulbaScreen).SelectSingleNode("//node[@text='Bulba-Launcher']")){throw 'Missing Bulba details'}
Save-BulbaScreen 'bulba'
Open-BulbaPage 'Назад'
Open-BulbaPage 'Обновления'
if(!(Read-BulbaScreen).SelectSingleNode("//node[@text='Обновления']")){throw 'Missing updates page'}
Save-BulbaScreen 'updates'
'PASS installed and bundled icons, ARM64 gate, Windows links, editions, app details, installed versions and mascot screens'
