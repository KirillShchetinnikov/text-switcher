$files = 'TextSwitcher.exe', 'TextSwitcher.exe.config', 'jkl.dll', 'jklx86.dll', 'jkl.exe', 'jklx86.exe'
foreach ($file in $files) {
    $path = Join-Path $PSScriptRoot $file
    if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
}
$confirmation = Read-Host 'Delete Text Switcher settings, history and snippets? [y/N]'
if ($confirmation -eq 'y') {
    foreach ($file in 'TextSwitcher.ini', 'Mahou.ini', 'snippets.txt', 'history.txt') {
        $path = Join-Path $PSScriptRoot $file
        if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
    }
}
