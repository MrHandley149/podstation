$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$work=Join-Path $PSScriptRoot ('build\'+[guid]::NewGuid().ToString('N'))
$bin=Join-Path $work 'app'
New-Item -ItemType Directory -Path $bin | Out-Null
$web="$work\web.zip"
Invoke-WebRequest -UseBasicParsing https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg -OutFile $web
if((Get-FileHash $web).Hash -ne 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'){throw 'WebView2 integrity check failed'}
Expand-Archive $web "$work\web"
Copy-Item "$work\web\lib\net462\Microsoft.Web.WebView2.Core.dll","$work\web\lib\net462\Microsoft.Web.WebView2.Wpf.dll","$work\web\runtimes\win-x64\native\WebView2Loader.dll",WebView2-LICENSE.txt,WebView2-NOTICE.txt,requirements.txt,downloads.txt -Destination $bin
foreach($f in 'main.xaml settings.xaml locale.txt allowance.py catalogue.py cost_gate.py engine.py jingle.py owner_checks.py profiles.py runtime_paths.py studio.py redaktor.ps1'.Split(' ')){Copy-Item "src\$f" $bin}
$refs=@("/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\WindowsBase.dll",'/r:System.Xaml.dll','/r:System.Web.Extensions.dll')
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 "/out:$bin\Poddstation.exe" @refs src\App.cs src\Locale.cs src\Settings.cs src\About.cs
if($LASTEXITCODE){throw 'App build failed'}
foreach($tool in 'Usage','Saldo'){
 & "$fx\csc.exe" /nologo /target:exe /platform:x64 "/out:$bin\$tool.exe" @refs "/r:$bin\Microsoft.Web.WebView2.Core.dll" "/r:$bin\Microsoft.Web.WebView2.Wpf.dll" "src\$tool.cs"
 if($LASTEXITCODE){throw 'Helper build failed'}
}
Compress-Archive -Path "$bin\*" -DestinationPath "$work\payload.zip"
& "$fx\csc.exe" /nologo /target:exe /platform:x64 /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll "/resource:$work\payload.zip,payload" /out:build\PodStation-1.1-Setup.exe Setup.cs
if($LASTEXITCODE){throw 'Setup build failed'}
Get-FileHash build\PodStation-1.1-Setup.exe
