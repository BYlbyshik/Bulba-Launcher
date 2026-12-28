# Digests refer to the unmodified tagged resources documented in android/README.md.
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot '..'
$icons=@{
    'drawable/app_assistant.xml'='44020ACFDFFE6EB08988E0C751C04F43AC08EA211F0C2C79CFE8411F1ACB1141'
    'drawable/app_complete.xml'='DC3B268BA8CAEEE26ED35B8D395393CEAE5A972AB1AD57DBF7FCF0BD9D4911E5'
    'drawable/app_messenger.xml'='BB90A51975CBECF7C870455B4B73A84916C0C48D66B2239C594C991998B6DC84'
    'drawable/app_aura.xml'='16FC8447942EB6A168548DC3F62D399338359515DE975C2283903FBD17CCB40D'
    'drawable/app_boxes.xml'='0BC716C0FECEEF3350BCF29FD1DB48DE7C841AEBE69AACC6669754970B9822B0'
    'drawable/app_sigil.xml'='11803BB88012D4F886E5F7C6301A5DCDCD493228195C7A6CA634BA56DB371303'
    'drawable-nodpi/noxis_background.png'='28DB6D01E161386BD916FB909C8E473F99BCDCCC1371322D8F7029152201A772'
    'drawable-nodpi/noxis_foreground.png'='A52E6D647212B34849704ADE980E65D4C26C9AF7BF21B6A47A3CBFEB81A902F8'
    'drawable-nodpi/app_im.png'='6876B46ED9598B14CEF69DCECBC66BB621F33863E4362566ECA739C34ADD7B26'
    'drawable-nodpi/app_disk.png'='A9AC712911E5EEC0101D91834ED2DF7DE0F968CA4C0C6B43FAE55941FB01A99C'
}
foreach($entry in $icons.GetEnumerator()){
    if((Get-FileHash -LiteralPath "$root/res/$($entry.Key)" -Algorithm SHA256).Hash -ne $entry.Value){
        throw "Unexpected icon bytes: $($entry.Key)"
    }
}
$expected=@('app.aura.music','dev.sigil.android','inventory.boxes','com.kgstudio.noxis',
    'dev.orbit.launcher.mobile','dev.orbit.launcher.mobile.preview',
    'dev.orbit.launcher.mobile.assistant.preview','dev.orbit.launcher.mobile.messenger.preview')
$manifest=[xml](Get-Content "$root/AndroidManifest.xml" -Raw)
$queries=@($manifest.SelectNodes('/manifest/queries/package')|ForEach-Object {$_.GetAttribute('android:name')})
if(Compare-Object $expected $queries){throw 'Review Android package visibility for the catalog'}
$projects=@((Get-Content -Raw "$root/../catalog.json"|ConvertFrom-Json).apps|Where-Object {$_.windows -and !$_.android})
foreach($project in $projects){
    if(!(Test-Path -LiteralPath "$root/res/drawable-nodpi/app_$($project.id).png")){throw "Missing Windows icon: $($project.id)"}
}
'PASS original app resources, Windows projects and Android package visibility'
