# SPDX-License-Identifier: GPL-3.0-only
#Requires -Version 7.4
param([string]$Cache=(Join-Path $PSScriptRoot '.cache'),[switch]$Preview,[switch]$Render)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$work=Join-Path $root ('out\'+[guid]::NewGuid().ToString('N'))
$fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if(!(Test-Path -LiteralPath "$fw\csc.exe")){throw 'Run on Windows x64 with .NET Framework 4.8.'}
New-Item $work -ItemType Directory -Force | Out-Null
Copy-Item "$root\src\*" -Destination $work
$refs=@('/nologo','/codepage:65001','/platform:x64','/r:System.Management.dll','/r:Microsoft.CSharp.dll',
 '/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Net.Http.dll',
 '/r:System.IO.Compression.dll','/r:System.Xaml.dll',"/r:$fw\WPF\PresentationFramework.dll","/r:$fw\WPF\WindowsBase.dll","/r:$fw\WPF\PresentationCore.dll")
function Get-VerifiedDependency([string]$name,[string]$url,[string]$sha){
    if(!(Test-Path -LiteralPath $Cache)){New-Item -ItemType Directory -Path $Cache|Out-Null}
    $file=Join-Path $Cache $name
    if(!(Test-Path -LiteralPath $file)){
        Invoke-WebRequest -Uri $url -OutFile $file -TimeoutSec 180
    }
    $algorithm=if($sha.Length -eq 128){'SHA512'}else{'SHA256'}
    if((Get-FileHash $file -Algorithm $algorithm).Hash -ne $sha){throw "Check the $name download in $Cache."}
    return (Resolve-Path $file).Path
}
Push-Location $work
try{
    $editor=@('X20Read.cs','X20Live.cs','X20AMD.cs','X20Modell.cs','Ally.cs','Sprachen.cs',
     'Studio.cs','Kurven.cs','Watt.cs','Profile.cs','Pruefung.cs','Regler.cs','Gamepad.cs','Fenster.cs',
     'FanFeedback.cs','Anmeldung.cs','Aufgaben.cs','Dependencies.cs','Support.cs','Safety.cs','Version.cs')
    $resources=@('/resource:.\Sprachen.txt,Sprachen.txt','/resource:.\AllyStudio.ico,Studio.ico')
    & "$fw\csc.exe" /nologo /codepage:65001 /r:System.Drawing.dll /out:SymbolBuilder.exe .\Symbol.cs
    if($LASTEXITCODE){throw 'Icon compilation failed'}
    & .\SymbolBuilder.exe
    if($LASTEXITCODE){throw 'Icon build failed'}
    & "$fw\csc.exe" @refs /target:winexe /main:Studio4 /out:AllyStudio.exe /win32icon:.\AllyStudio.ico @resources @editor
    if($LASTEXITCODE){throw 'Editor build failed'}
    & "$fw\csc.exe" @refs /main:HoldRunner /out:HoldTest.exe @resources @editor "$root\tests\Haltetest.cs"
    if($LASTEXITCODE){throw 'Hold test build failed'}
    & .\HoldTest.exe
    if($LASTEXITCODE){throw 'Hold test failed'}
    $check=if($Render){'--render'}else{'--test'}
    & .\AllyStudio.exe $check|Out-String
    if($LASTEXITCODE){throw 'Offline tests failed'}
    if(!$Preview){
        & .\Motor.ps1
        & "$fw\csc.exe" /nologo /codepage:65001 /platform:x64 /target:winexe /out:AllyStudio.Hardware.exe /win32icon:.\AllyStudio.ico .\HardwareStart.cs .\Version.cs
        if($LASTEXITCODE){throw 'Hardware host build failed'}
        $runtime=Get-VerifiedDependency runtime.zip 'https://builds.dotnet.microsoft.com/dotnet/Runtime/10.0.16/dotnet-runtime-10.0.16-win-x64.zip' '49d59abed15d08c1369a9b8b4441dc472ef95a915d38c0c1090d0b2d6b5fa9e430cf4e6a410629afeab54dac4b3b0d102ebcdc07ae3930f5954dcf8fe0c30858'
        $desktop=Get-VerifiedDependency desktop.zip 'https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/10.0.16/windowsdesktop-runtime-10.0.16-win-x64.zip' '081637c3a6da892d79d44b7590bbfb5d773788999b91b56dc3a944bc292f5c52a158861b3d71f685037702604aec89e48b2d938407d44b582eb80513de361a76'
        $pawn=Get-VerifiedDependency PawnIO_setup.exe 'https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe' '1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032'
        if((Get-AuthenticodeSignature -LiteralPath $pawn).Status -ne 'Valid'){throw 'PawnIO signature could not be verified'}
        Copy-Item -LiteralPath $pawn -Destination .
        foreach($file in $runtime,$desktop){[IO.Compression.ZipFile]::ExtractToDirectory($file,"$work\Motor\Runtime")}
        $files=@('AllyStudio.exe','AllyStudio.Hardware.exe','AllyStudio.Motor.dll','AllyStudio.Motor.runtimeconfig.json','PawnIO_setup.exe')
        $files+=Get-ChildItem .\Motor\Runtime -Recurse -File|Sort-Object FullName|ForEach-Object {$_.FullName.Substring($work.Length+1)}
        $manifest=foreach($file in $files){(Get-FileHash -LiteralPath $file).Hash+' '+$file}
        $manifest+='A052DEDE96AE0E0BA4664B52F16200B33898B01F38E72F6DF673215059401EB5 Motor\GHelper.exe'
        $manifest|Set-Content -LiteralPath .\Payload.sha256 -Encoding utf8
        & "$fw\csc.exe" @refs /target:winexe /out:AllyStudio.Setup.exe /win32icon:.\AllyStudio.ico /resource:.\Payload.sha256,Payload.sha256 .\Aufgaben.cs .\Einrichtung.cs .\Ally.cs .\Version.cs
        if($LASTEXITCODE){throw 'Setup build failed'}
        & "$fw\csc.exe" @refs /main:DependencyTest /out:DependencyTest.exe @resources @editor "$root\tests\DependencyTest.cs"
        if($LASTEXITCODE){throw 'Dependency test build failed'}
    }
    "BUILD=$work"
}finally{Pop-Location}
