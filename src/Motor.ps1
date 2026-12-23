$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
$dotnet=Join-Path $env:ProgramFiles 'dotnet\shared\Microsoft.NETCore.App'
$dir=Get-ChildItem $dotnet -Directory -Filter '8.0.*'|Sort-Object {[version]$_.Name} -Descending|Select-Object -First 1
Add-Type -Path "$PSHOME\Microsoft.CodeAnalysis.dll"
Add-Type -Path "$PSHOME\Microsoft.CodeAnalysis.CSharp.dll"
$refs=foreach($lib in (Get-ChildItem $dir.FullName -Filter '*.dll')){
 try{[void][Reflection.AssemblyName]::GetAssemblyName($lib.FullName);[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($lib.FullName)}catch{}
}
$tree=foreach($src in 'PawnWorker.cs','Ryzen.cs','FanFeedback.cs','Ally.cs','Version.cs'){[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText((Resolve-Path $src)))}
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create("AllyStudio.Motor",[Microsoft.CodeAnalysis.SyntaxTree[]]@($tree),[Microsoft.CodeAnalysis.MetadataReference[]]$refs,[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication))
$ms=[IO.MemoryStream]::new()
$resources=$c.CreateDefaultWin32Resources($true,$true,$null,$null)
try{$res=$c.Emit($ms,$null,$null,$resources)}finally{$resources.Dispose()}
if(!$res.Success){throw ($res.Diagnostics -join [Environment]::NewLine)}
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'AllyStudio.Motor.dll'),$ms.ToArray())
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.WindowsDesktop.App","version":"10.0.0"}}}'|Set-Content AllyStudio.Motor.runtimeconfig.json -Encoding ascii
}finally{Pop-Location}
