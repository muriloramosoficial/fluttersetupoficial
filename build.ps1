# Flutter Setup Build Script
Write-Host "Creating branding icon..." -ForegroundColor Cyan
powershell -ExecutionPolicy Bypass -File create_icon.ps1

Write-Host "Cleaning previous builds (Deep Clean)..." -ForegroundColor Cyan
if (Test-Path "bin") { Remove-Item -Path "bin" -Recurse -Force }
if (Test-Path "obj") { Remove-Item -Path "obj" -Recurse -Force }
if (Test-Path "Publish") { Remove-Item -Path "Publish" -Recurse -Force }

Write-Host "Publishing Flutter Setup to ./Publish folder..." -ForegroundColor Cyan
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --output ./Publish

if ($?) {
    Write-Host "Unblocking executable..." -ForegroundColor Cyan
    Unblock-File -Path "./Publish/fluttersetup.exe"
    Write-Host "`nSuccessfully built! Executable is in the 'Publish' folder." -ForegroundColor Green
    
    # Final metadata check
    $v = (Get-Item "Publish\fluttersetup.exe").VersionInfo
    Write-Host "--- Metadata Verification ---" -ForegroundColor Yellow
    Write-Host "Company: $($v.CompanyName)"
    Write-Host "Product: $($v.ProductName)"
    Write-Host "Version: $($v.FileVersion)"
    Write-Host "---"
    
    explorer.exe "Publish"
} else {
    Write-Host "`nBuild failed. Check errors above." -ForegroundColor Red
}
