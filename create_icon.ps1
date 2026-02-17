Add-Type -AssemblyName System.Drawing

$pngPath = "$PSScriptRoot\flutter_logo.png"
if (-not (Test-Path $pngPath)) {
    $pngPath = "$PSScriptRoot\flutter_logo_lockup.png"
}
if (-not (Test-Path $pngPath)) {
    Write-Error "Flutter logo not found."
    exit 1
}

$bitmap = New-Object System.Drawing.Bitmap($pngPath)
$iconHandle = $bitmap.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($iconHandle)

$stream = [System.IO.File]::Create("$PSScriptRoot\flutter_icon.ico")
$icon.Save($stream)
$stream.Close()

$icon.Dispose()
$bitmap.Dispose()
Write-Host "Official icon generated from PNG!"
