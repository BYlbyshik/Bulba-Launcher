# Digests refer to the unmodified tagged resources documented in android/README.md.
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot '..'
$icons=@{
    'drawable/app_assistant.xml'='5FE1BB85EF7E7BCB4B79804BB2480926ECC8757C101D3B3D489A6F34360DE570'
    'drawable/app_complete.xml'='11B44A40BF1B5A518D1EBE954C5FF0F67631730636EF57DECD9A5C83772E28CF'
    'drawable/app_messenger.xml'='802F7B60A36667AFF5A13B496F2C8CE996964B023D73F2CF2D215B7A6851B81D'
    'drawable/orbit_mark.xml'='53572A47E75A2B2B7EB70195852AE681DB3AEB0C68A7AFDFDEBE124EFDE7383E'
    'drawable/orbit_assistant.xml'='40019724ADD2D2409530675233EBBA4B07EA215367817171AA4282E76B47D2C5'
    'drawable/orbit_messenger.xml'='C9E2DD4F4EF9149651044C6C7FDBF0496189D81960886F62116D9D4589CB5CBD'
    'drawable/orbit_messenger_mono.xml'='C20411F380C37BCBE45BEB4C539E723188CF03C3F8CE9892C6C1948974C5A9C2'
    'values/orbit_launcher_colors.xml'='A3225F88CFF1A42A41B10625DEA98B3D208ED993620654D65F32A0AEA3199034'
    'drawable/app_aura.xml'='16FC8447942EB6A168548DC3F62D399338359515DE975C2283903FBD17CCB40D'
    'drawable/app_boxes.xml'='0BC716C0FECEEF3350BCF29FD1DB48DE7C841AEBE69AACC6669754970B9822B0'
    'drawable/app_sigil.xml'='11803BB88012D4F886E5F7C6301A5DCDCD493228195C7A6CA634BA56DB371303'
    'drawable-nodpi/noxis_background.png'='28DB6D01E161386BD916FB909C8E473F99BCDCCC1371322D8F7029152201A772'
    'drawable-nodpi/noxis_foreground.png'='A52E6D647212B34849704ADE980E65D4C26C9AF7BF21B6A47A3CBFEB81A902F8'
    'drawable-nodpi/app_im.png'='3E0FE3A69463329B8D14B4B474B3FAEC806A0B61845F86164848F13AD8BA16F0'
    'drawable-nodpi/app_disk.png'='A9AC712911E5EEC0101D91834ED2DF7DE0F968CA4C0C6B43FAE55941FB01A99C'
}
foreach($entry in $icons.GetEnumerator()){
    if((Get-FileHash -LiteralPath "$root/res/$($entry.Key)" -Algorithm SHA256).Hash -ne $entry.Value){
        throw "Unexpected icon bytes: $($entry.Key)"
    }
}
$expected=@('app.aura.music','ru.imcraft.imlauncher','dev.sigil.android','inventory.boxes','com.kgstudio.noxis',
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
