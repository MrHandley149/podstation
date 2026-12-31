function Get-ReleaseVersion([string]$Tag) {
    if ($Tag -cnotmatch '^v(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})(?:\.(0|[1-9][0-9]{0,4}))?\z') {
        throw 'Use a stable version tag like v1.2 or v1.2.1'
    }
    $number=$Tag.Substring(1)
    foreach ($n in $number.Split('.')) { if ([int]$n -gt 65534) {throw 'Version exceeds Windows limits'} }
    return $number
}

function Get-WindowsVersion([string]$Tag) {
    $v=Get-ReleaseVersion $Tag
    if ($v.Split('.').Count -eq 2) { $v+='.0' }
    return [version]($v+'.0')
}

function Assert-ReleaseAssets($Release, [string]$Tag, [string[]]$Files) {
    if ($Release.tag_name -cne $Tag -or $Release.draft -ne $true -or $Release.prerelease -ne $false) { throw 'Unexpected release state' }
    if ($Release.assets.Count -ne $Files.Count) { throw 'Unexpected release asset count' }
    foreach ($file in $Files) {
        $items=@($Release.assets | Where-Object name -CEQ ([IO.Path]::GetFileName($file)))
        if ($items.Count -ne 1 -or $items[0].state -ne 'uploaded' -or $items[0].digest -ne ('sha256:'+(Get-FileHash $file).Hash)) {throw "Asset verification failed for $file"}
    }
}
