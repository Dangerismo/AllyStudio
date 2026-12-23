# SPDX-License-Identifier: GPL-3.0-only
#Requires -Version 7.4
param([Parameter(Mandatory)][string]$Build)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$work=(Resolve-Path -LiteralPath $Build).Path
if([IO.Path]::GetDirectoryName($work) -ne (Join-Path $root 'out')){throw 'Use the BUILD folder printed by Build.ps1.'}
$name='AllyStudio-v1.0.0-win-x64'
$archive=Join-Path $work "$name.zip"
$dest=Join-Path $work 'clean install'
$manifest=[ordered]@{}
foreach($line in Get-Content -LiteralPath "$work\Payload.sha256"){
    $file=$line.Substring(65).Replace('\','/')
    if($file -eq 'Motor/GHelper.exe'){continue}
    if($file -notin @('AllyStudio.exe','AllyStudio.Hardware.exe','AllyStudio.Motor.dll','AllyStudio.Motor.runtimeconfig.json','PawnIO_setup.exe') -and !$file.StartsWith('Motor/Runtime/')){throw $file}
    $manifest[$file]=$line.Substring(0,64)
}
$manifest['AllyStudio.Setup.exe']=(Get-FileHash "$work\AllyStudio.Setup.exe").Hash
$zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
try{
    foreach($file in $manifest.Keys){
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $work $file),$file,[IO.Compression.CompressionLevel]::Optimal)
    }
    foreach($file in 'README.md','Guide.md','Liesmich.md','THIRD-PARTY.md','LICENSE','docs/fans.png','docs/power.png','docs/fans-de.png','docs/power-de.png','docs/Testing.md'){
        $path=Join-Path $root $file
        $manifest[$file]=(Get-FileHash -LiteralPath $path).Hash
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$path,$file)
    }
}finally{$zip.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory($archive,$dest)
foreach($file in $manifest.Keys){
    if((Get-FileHash -LiteralPath (Join-Path $dest $file)).Hash -ne $manifest[$file]){throw "Digest mismatch for $file"}
}
if((Get-ChildItem -LiteralPath $dest -Recurse -File).Count -ne $manifest.Count){throw 'Unexpected file'}
if(Test-Path "$dest\Motor\GHelper.exe"){throw 'Do not redistribute the upstream binary.'}
if((Get-AuthenticodeSignature "$dest\PawnIO_setup.exe").Status -ne 'Valid'){throw 'Installer signature'}
Push-Location $dest
try{
    & .\AllyStudio.exe --test|Out-String
    if($LASTEXITCODE){throw 'Clean installation test failed'}
    & .\Motor\Runtime\dotnet.exe --list-runtimes
    if($LASTEXITCODE){throw 'Runtime test failed'}
    & .\Motor\Runtime\dotnet.exe .\AllyStudio.Motor.dll --invalid
    if($LASTEXITCODE -ne 2){throw 'Invalid arguments were not rejected'}
}finally{Pop-Location}
$sha=(Get-FileHash $archive).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$archive.sha256","$sha  $name.zip"+[Environment]::NewLine)
"Verified $($manifest.Count) files"
"$sha  $archive"
