# Windows only. Run once before the very first release. Never replace a release signing key.
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$folder=Join-Path $env:LOCALAPPDATA 'BulbaSigning/Android'
$signer=Join-Path $folder 'Bulba.p12'
$password=Join-Path $folder 'password.dpapi'
if(Test-Path -LiteralPath $folder){throw 'Bulba signing directory already exists. This tool cannot rotate or replace keys.'}
New-Item -ItemType Directory -Path $folder |Out-Null
$bytes=[byte[]]::new(48)
$random=[Security.Cryptography.RandomNumberGenerator]::Create()
try{
    $random.GetBytes($bytes)
    $env:BULBA_LOCAL_APK_KEY=[Convert]::ToBase64String($bytes)
    $secret=ConvertTo-SecureString $env:BULBA_LOCAL_APK_KEY -AsPlainText -Force
    ConvertFrom-SecureString $secret | Out-File -LiteralPath $password -Encoding ascii -NoNewline -NoClobber
    if(Test-Path -LiteralPath $signer){throw 'Existing signer detected.'}
    & keytool -genkeypair -storetype PKCS12 -keystore $signer -alias bulba -keyalg RSA -keysize 3072 -validity 15000 -dname 'CN=Bulba Launcher' -storepass:env BULBA_LOCAL_APK_KEY -keypass:env BULBA_LOCAL_APK_KEY
    if($LASTEXITCODE){throw 'Failed to generate signing key.'}
}finally{
    if($secret){$secret.Dispose()}
    $random.Dispose()
    [Array]::Clear($bytes,0,$bytes.Length)
    $env:BULBA_LOCAL_APK_KEY=$null
}
'Created the dedicated Bulba Android signer. Back it up securely before publishing.'
