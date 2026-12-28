[CmdletBinding()]
param([string]$Packages,[string]$RuntimeVersion,[switch]$Test)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $out=Join-Path (Split-Path $PSScriptRoot) 'artifacts/windows'
    $props=@('-p:PublishSingleFile=true','-p:IncludeNativeLibrariesForSelfExtract=true','-p:EnableCompressionInSingleFile=true','-p:SelfContained=true')
    if($RuntimeVersion){$props+="-p:BulbaRuntimeVersion=$RuntimeVersion"}
    $source=@()
    if($Packages){$source=@('--source',$Packages,'--packages',$Packages)}
    dotnet restore Bulba.csproj -r win-x64 @props @source
    if($LASTEXITCODE){throw 'Restore failed'}
    dotnet publish Bulba.csproj -c Release -r win-x64 -o $out --no-restore @props --nologo
    if($LASTEXITCODE){throw 'Publish failed'}
    $file=Join-Path $out 'Bulba-Launcher.exe'
    if($Test){
        $testdir=Join-Path $env:TEMP ('bulba-smoke-'+[guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $testdir | Out-Null
        $proc=Start-Process -FilePath $file -ArgumentList '--self-test' -WorkingDirectory $testdir -PassThru -WindowStyle Hidden
        if(!$proc.WaitForExit(60000)){throw "Timeout in $testdir"}
        "Reports and screenshots in $testdir"
        Get-Content -LiteralPath (Join-Path $testdir 'report.txt')
        if($proc.ExitCode -ne 0){throw 'Self-test failed'}
    }
    Get-FileHash $file
}finally{Pop-Location}
