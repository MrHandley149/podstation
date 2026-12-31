param([Parameter(Mandatory)][string]$Tag)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/release-common.ps1"
$v=Get-ReleaseVersion $Tag
$win=(Get-WindowsVersion $Tag).ToString()
$root=Split-Path $PSScriptRoot
$stage=Join-Path $root "build/tag-$v"
New-Item -ItemType Directory -Path $stage | Out-Null
Copy-Item "$root/src" $stage -Recurse
foreach($file in 'Setup.cs','build.ps1','verify.ps1','WebView2-LICENSE.txt','WebView2-NOTICE.txt','requirements.txt','downloads.txt','LICENSE'){
    Copy-Item (Join-Path $root $file) $stage
}
# Only stamp temporary copies. Do not rewrite protocol versions or the tagged source.
foreach($file in 'Setup.cs','src/App.cs','src/About.cs','src/engine.py','build.ps1','verify.ps1'){
    $path=Join-Path $stage $file
    $s=[IO.File]::ReadAllText($path)
    if($file -eq 'src/engine.py'){
        $s=$s.Replace('Poddstation/1.1',"Poddstation/$v")
    }else{
        $s=$s.Replace('1.1.0.0','@WINVERSION@').Replace('1.1',$v).Replace('@WINVERSION@',$win)
    }
    [IO.File]::WriteAllText($path,$s,[Text.UTF8Encoding]::new($file -ne 'src/engine.py'))
}
Push-Location $stage
try {
    & ./build.ps1
    & ./verify.ps1
    $file="PodStation-$v-Setup.exe"
    $exe=Get-Item "./build/$file"
    if ($exe.VersionInfo.FileVersion -ne $win) {throw 'Installer version mismatch'}
    $app=@(Get-ChildItem ./build -Recurse -Filter Poddstation.exe)
    if ($app.Count -ne 1 -or $app[0].VersionInfo.ProductVersion -ne $v) {throw 'App version mismatch'}
    & $exe.FullName --self-test
    if ($LASTEXITCODE) {throw 'Installer self-test failed'}
    $out=New-Item -ItemType Directory -Path "$root/build/release"
    Copy-Item $exe.FullName,./LICENSE $out.FullName
    $hash=(Get-FileHash $exe.FullName).Hash.ToLowerInvariant()
    "$hash  $file" | Set-Content "$out/SHA256SUMS.txt" -Encoding ascii
    if ($env:GITHUB_STEP_SUMMARY) {"Verified unsigned Windows x64 build for $Tag at $env:GITHUB_SHA. SHA-256 $hash" >> $env:GITHUB_STEP_SUMMARY}
}finally{Pop-Location}
