$ErrorActionPreference='Stop'
. "$PSScriptRoot/release-common.ps1"
function Expect-Failure([scriptblock]$Test){
    try { & $Test }catch{ return }
    throw 'Expected rejection'
}
foreach($invalid in 'v1.2-rc1','V1.2','v01.2','v1','v65535.2','v1.2.3.4','v1.2/path') {
    Expect-Failure { Get-ReleaseVersion $invalid }
}
if ((Get-WindowsVersion 'v1.2') -ne [version]'1.2.0.0' -or (Get-WindowsVersion 'v1.2.3') -ne [version]'1.2.3.0') {throw 'Version normalization failed'}
$file=Join-Path $PSScriptRoot '../LICENSE'
$item=@{name='LICENSE';state='uploaded';digest=('sha256:'+(Get-FileHash $file).Hash)}
$release=@{tag_name='v1.2';draft=$true;prerelease=$false;assets=@($item)}
Assert-ReleaseAssets $release v1.2 @($file)
Expect-Failure {Assert-ReleaseAssets $release v1.3 @($file)}
$release.draft=$false
Expect-Failure {Assert-ReleaseAssets $release v1.2 @($file)}
$release.draft=$true
$item.digest='sha256:wrong'
Expect-Failure {Assert-ReleaseAssets $release v1.2 @($file)}
$release.assets=@()
Expect-Failure {Assert-ReleaseAssets $release v1.2 @($file)}
'Release safeguard tests passed'
