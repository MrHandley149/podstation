$ErrorActionPreference='Stop'
. "$PSScriptRoot/release-common.ps1"
$tag=$env:GITHUB_REF_NAME
$v=Get-ReleaseVersion $tag
if ($env:GITHUB_EVENT_NAME -ne 'push' -or $env:GITHUB_REF -cne "refs/tags/$tag" -or $env:GITHUB_REPOSITORY -ne 'MrHandley149/podstation') {throw 'Not a release tag push'}
$repo="repos/$env:GITHUB_REPOSITORY"
function Invoke-GitHubJson {
    $response = & gh api @args
    if($LASTEXITCODE){throw 'GitHub request failed'}
    return ($response | ConvertFrom-Json)
}
function Confirm-Target {
    $ref=Invoke-GitHubJson "$repo/commits/$tag"
    if($ref.sha -cne $env:GITHUB_SHA){throw 'Tag changed after verification'}
    $latest=Invoke-GitHubJson "$repo/releases/latest"
    if((Get-WindowsVersion $tag) -le (Get-WindowsVersion $latest.tag_name)){throw 'Only newer stable releases may be published'}
}
Confirm-Target
$files=@("PodStation-$v-Setup.exe",'SHA256SUMS.txt','LICENSE')
Push-Location "$PSScriptRoot/../build/release"
try {
    $expected=(Get-FileHash $files[0]).Hash.ToLowerInvariant()+'  '+$files[0]
    if((Get-Content SHA256SUMS.txt -Raw).Trim() -cne $expected){throw 'Checksum mismatch'}
    $notes="Unsigned Windows x64 installer. Check SHA256SUMS.txt before installing. Internet required. [Installation and tests](https://github.com/$env:GITHUB_REPOSITORY/blob/$tag/README.md) · [AI handover](https://github.com/$env:GITHUB_REPOSITORY/blob/$tag/HANDOVER.md)"
    $draft=Invoke-GitHubJson "$repo/releases" -X POST -f "tag_name=$tag" -f "name=PodStation $v · Poddstation" -f "body=$notes" -F draft=true -F prerelease=false -F generate_release_notes=true
    if (!$draft.id -or !$draft.draft -or $draft.tag_name -cne $tag) {throw 'Draft creation failed'}
    & gh release upload $tag @files --repo $env:GITHUB_REPOSITORY
    if($LASTEXITCODE){throw 'Upload failed. Inspect the draft.'}
    $url="$repo/releases/$($draft.id)"
    $check=Invoke-GitHubJson $url
    Assert-ReleaseAssets $check $tag $files
    Confirm-Target
    $published=Invoke-GitHubJson $url -X PATCH -F draft=false -f make_latest=true
    if($published.draft -or $published.tag_name -cne $tag){throw 'Publication could not be verified'}
    $published.html_url
}finally{Pop-Location}
