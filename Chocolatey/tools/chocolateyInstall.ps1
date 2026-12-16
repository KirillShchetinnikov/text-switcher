$ErrorActionPreference = 'Stop'
$version = [version]$env:ChocolateyPackageVersion
$tag = 'v' + $version.ToString(3)
$repository = 'KirillShchetinnikov/text-switcher'
$tagsUrl = "https://api.github.com/repos/$repository/releases/tags"
try {
    $release = Invoke-RestMethod "$tagsUrl/$tag" -UserAgent 'TextSwitcher-Chocolatey'
} catch {
    if ($_.Exception.Response.StatusCode -ne 404) { throw }
    # Older releases were tagged with a trailing zero.
    $tag += '.0'
    $release = Invoke-RestMethod "$tagsUrl/$tag" -UserAgent 'TextSwitcher-Chocolatey'
}
$releaseUrl = "https://github.com/$repository/releases/download/$tag/TextSwitcher.zip"
$asset = @($release.assets | Where-Object { $_.browser_download_url -ceq $releaseUrl -and $_.state -eq 'uploaded' })
if ($asset.Count -ne 1 -or $asset[0].digest -notmatch '^sha256:[0-9a-f]{64}$') {
    throw "The Text Switcher release $tag does not have a verified archive."
}
Install-ChocolateyZipPackage -PackageName $env:ChocolateyPackageName -Url $releaseUrl `
    -UnzipLocation $PSScriptRoot -Checksum ($asset[0].digest.Substring(7)) -ChecksumType 'sha256'

# The 3.0.0 archive predates the executable rename.
foreach ($suffix in '.exe', '.exe.config') {
    $previous = Join-Path $PSScriptRoot ('Mahou' + $suffix)
    $current = Join-Path $PSScriptRoot ('TextSwitcher' + $suffix)
    if ((Test-Path -LiteralPath $previous -PathType Leaf) -and !(Test-Path -LiteralPath $current)) {
        Move-Item -LiteralPath $previous -Destination $current
    }
}
