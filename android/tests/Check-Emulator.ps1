# Run against a caller-provided disposable emulator. No physical device or personal profile.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Serial,
    [int]$AdbPort=5037,
    [switch]$DiscoveryFixture,
    [string]$Adb=(Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe'),
    [string]$Apk=(Join-Path $PSScriptRoot '../build/Bulba-Launcher.apk'),
    [string]$Results=(Join-Path $PSScriptRoot '../build/checks')
)
$ErrorActionPreference='Stop'
$package=if($DiscoveryFixture){'dev.bylbyshik.bulba.fixture'}else{'dev.bylbyshik.bulba'}
function Invoke-BulbaAdb{
    & $Adb -P $AdbPort -s $Serial @args
    if($LASTEXITCODE){throw "adb command failed ($LASTEXITCODE)"}
}
function Read-BulbaScreen {
    Invoke-BulbaAdb shell uiautomator dump /data/local/tmp/bulba-ui.xml | Out-Null
    $doc=[xml]((Invoke-BulbaAdb shell cat /data/local/tmp/bulba-ui.xml) -join '')
    if(!$doc.SelectNodes("//node[@package='$package']").Count){throw 'Bulba is not visible'}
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
function Test-BulbaImLauncher {
    $screen=Read-BulbaScreen
    Assert-BulbaIcon $screen 'ImLauncher' 'ru.imcraft.imlauncher'
    if(!$screen.SelectSingleNode("//node[@text='Beta']")){throw 'Missing ImLauncher beta badge'}
    Open-BulbaPage 'ImLauncher'
    $detail=Read-BulbaScreen
    Assert-BulbaIcon $detail 'ImLauncher' 'ru.imcraft.imlauncher'
    if(!$detail.SelectSingleNode("//node[@text='Beta']") -or !$detail.SelectSingleNode("//node[@text='Источник']")){
        throw 'Missing Android ImLauncher details'
    }
    if($DiscoveryFixture){
        if(!$detail.SelectSingleNode("//node[@text='0.3.1']") -or
           !$detail.SelectSingleNode("//node[starts-with(@text,'Скачать') or @text='Открыть']")){
            throw 'ImLauncher beta was not selected'
        }
        Save-BulbaScreen 'fixture-imlauncher'
    }else{Save-BulbaScreen 'imlauncher'}
    Open-BulbaPage 'Назад'
}
if($Serial -notmatch '^(emulator-|127\.0\.0\.1:)[0-9]+$' -or
   (Invoke-BulbaAdb shell getprop ro.kernel.qemu).Trim() -ne '1'){throw 'Only a disposable Android emulator is supported'}
New-Item $Results -ItemType Directory -Force | Out-Null
if($DiscoveryFixture){
    $fixtureApk=(Resolve-Path "$PSScriptRoot/../build/DiscoveryFixture.apk").Path
    Invoke-BulbaAdb install -r -t $fixtureApk
    Invoke-BulbaAdb shell am start -W -S -n dev.bylbyshik.bulba.fixture/dev.bylbyshik.bulba.BulbaActivity
    Start-Sleep -Seconds 3
    Open-BulbaPage 'Orbit'
    if((Read-BulbaScreen).SelectNodes("//node[starts-with(@text,'3.0.15') or contains(@text,'→  3.0.15')]").Count -ne 4){
        throw 'Stable release does not match all four profiles'
    }
    Save-BulbaScreen 'fixture-stable'
    Open-BulbaPage 'Назад'
    Invoke-BulbaAdb shell input swipe 380 1390 380 650 620
    Start-Sleep -Milliseconds 700
    Test-BulbaImLauncher
    Invoke-BulbaAdb shell input swipe 380 1280 380 750 520
    Start-Sleep -Milliseconds 700
    $discovered=Read-BulbaScreen
    Assert-BulbaIcon $discovered 'Луна' ''
    Assert-BulbaIcon $discovered 'Samples' ''
    foreach($title in 'Луна','Samples','Справочник'){
        if($discovered.SelectNodes("//node[@text='$title']").Count -ne 1){throw "Missing or duplicate fixture $title"}
    }
    if(!$discovered.SelectSingleNode("//node[@content-desc='Проект Handbook']")){throw 'Missing initials fallback'}
    if($discovered.SelectSingleNode("//node[@text='Other' or @text='Private' or @text='aura' or starts-with(@text,'Skipped')]")){
        throw 'Unexpected hidden project'
    }
    Save-BulbaScreen 'fixture-catalog'
    Open-BulbaPage 'Луна'
    $moon=Read-BulbaScreen
    if(!$moon.SelectSingleNode("//node[starts-with(@text,'Скачать')]") -or !$moon.SelectSingleNode("//node[@text='1.2.3']")){
        throw 'Manifest-backed install not offered'
    }
    Save-BulbaScreen 'fixture-apk'
    Open-BulbaPage 'Назад'
    Open-BulbaPage 'Справочник'
    $handbook=Read-BulbaScreen
    if($handbook.SelectSingleNode("//node[starts-with(@text,'Скачать')]") -or !$handbook.SelectSingleNode("//node[starts-with(@text,'Все выпуски на GitHub')]")){
        throw 'Unsafe manifest accepted or release link missing'
    }
    Save-BulbaScreen 'fixture-links'
    'PASS synthetic owner, pagination, duplicate, private, fork, icon paths, APK manifest, website fallback and stable migration'
    return
}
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
if($catalog.SelectSingleNode("//node[@package='$package']").bounds -notmatch '\[0,0\]\[(\d+),(\d+)\]'){throw 'Unknown screen bounds'}
$x=[int]($Matches[1]/2)
$top=[int]([int]$Matches[2]*.18)
$bottom=[int]([int]$Matches[2]*.83)
Invoke-BulbaAdb shell input swipe $x $bottom $x ([int]($bottom*.47)) 620
Start-Sleep -Milliseconds 700
Test-BulbaImLauncher
Assert-BulbaIcon (Read-BulbaScreen) 'NOXIS' 'com.kgstudio.noxis'
Open-BulbaPage 'NOXIS'
$noxis=Read-BulbaScreen
Assert-BulbaIcon $noxis 'NOXIS' 'com.kgstudio.noxis'
if((Invoke-BulbaAdb shell getprop ro.product.cpu.abilist) -notmatch 'arm64-v8a'){
    if(!$noxis.SelectSingleNode("//node[contains(@text,'не поддерживает приложения ARM64')]") -or
       $noxis.SelectSingleNode("//node[starts-with(@text,'Скачать')]")){throw 'Wrong ARM64 requirement'}
}
Save-BulbaScreen 'noxis'
Open-BulbaPage 'Назад'
for($attempt=0;$attempt -lt 6;$attempt++){
    $desktop=Read-BulbaScreen
    if($desktop.SelectSingleNode("//node[@content-desc='Открыть DiskScope на GitHub']")){break}
    Invoke-BulbaAdb shell input swipe $x $bottom $x $top 420
    Start-Sleep -Milliseconds 700
}
Assert-BulbaIcon $desktop 'DiskScope' ''
if(!$desktop.SelectSingleNode("//node[@content-desc='Открыть DiskScope на GitHub']")){throw 'Missing DiskScope project link'}
Save-BulbaScreen 'windows'
Open-BulbaPage 'Каталог'
Open-BulbaPage 'Orbit'
$editions=Read-BulbaScreen
foreach($name in 'Orbit Complete','Orbit Mobile','Orbit Messenger') {
    if(!$editions.SelectSingleNode("//node[@text='$name']")){throw "Missing $name"}
}
Assert-BulbaIcon $editions 'Orbit Complete' 'dev.orbit.launcher.mobile.preview'
Assert-BulbaIcon $editions 'Orbit Mobile' 'dev.orbit.launcher.mobile.assistant.preview'
Assert-BulbaIcon $editions 'Orbit Classic' 'dev.orbit.launcher.mobile'
Assert-BulbaIcon $editions 'Orbit Messenger' 'dev.orbit.launcher.mobile.messenger.preview'
if($editions.SelectNodes("//node[starts-with(@content-desc,'Значок Orbit ')]").Count -ne 4){throw 'Expected all four editions'}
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
if(!(Read-BulbaScreen).SelectSingleNode("//node[starts-with(@text,'Установлено') and contains(@text,'1.2.0')]")){throw 'Missing installed version'}
Save-BulbaScreen 'installed'
Open-BulbaPage 'О Бульбе'
if(!(Read-BulbaScreen).SelectSingleNode("//node[@text='Bulba-Launcher']")){throw 'Missing Bulba details'}
Save-BulbaScreen 'bulba'
Open-BulbaPage 'Назад'
$updates=(Read-BulbaScreen).SelectSingleNode("//node[starts-with(@text,'Обновления')]")
Open-BulbaPage $updates.text
if(!(Read-BulbaScreen).SelectSingleNode("//node[@text='Обновления']")){throw 'Missing updates page'}
Save-BulbaScreen 'updates'
'PASS installed and bundled icons, ARM64 gate, Windows links, editions, app details, installed versions and mascot screens'
