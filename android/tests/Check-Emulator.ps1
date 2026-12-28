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
Save-BulbaScreen 'catalog'
Open-BulbaPage 'Orbit'
$editions=Read-BulbaScreen
foreach($name in 'Orbit Complete','Orbit Mobile','Orbit Messenger') {
    if(!$editions.SelectSingleNode("//node[@text='$name']")){throw "Missing $name"}
}
Save-BulbaScreen 'orbit'
Open-BulbaPage 'Назад'
Open-BulbaPage 'AURA'
if(!(Read-BulbaScreen).SelectSingleNode("//node[@text='Источник']")){throw 'Missing source'}
Save-BulbaScreen 'aura'
Open-BulbaPage 'Назад'
Open-BulbaPage 'Установлено'
if(!(Read-BulbaScreen).SelectSingleNode("//node[starts-with(@text,'Установлено') and contains(@text,'1.0.1')]")){throw 'Missing installed version'}
Save-BulbaScreen 'installed'
Open-BulbaPage 'О Бульбе'
if(!(Read-BulbaScreen).SelectSingleNode("//node[@text='Bulba-Launcher']")){throw 'Missing Bulba details'}
Save-BulbaScreen 'bulba'
Open-BulbaPage 'Назад'
Open-BulbaPage 'Обновления'
if(!(Read-BulbaScreen).SelectSingleNode("//node[@text='Обновления']")){throw 'Missing updates page'}
Save-BulbaScreen 'updates'
'PASS Android catalog, editions, app details, installed versions and mascot screens'
