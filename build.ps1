# Flutter Setup Build Script
Write-Host "Creating branding icon..." -ForegroundColor Cyan
powershell -ExecutionPolicy Bypass -File create_icon.ps1

Write-Host "Cleaning previous builds..." -ForegroundColor Cyan
dotnet clean

Write-Host "Cleaning previous builds..." -ForegroundColor Cyan
dotnet clean -c Release

Write-Host "Publishing Flutter Setup to ./Publish folder..." -ForegroundColor Cyan
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:AssemblyVersion=1.1.0.0 -p:FileVersion=1.1.0.0 -p:Version=1.1.0 -p:Authors="Murilo Ramos" -p:Company="FlutterSetup Community Org" -p:Product="Flutter Setup" -p:Description="Premium Flutter SDK Installer" -p:Copyright="Copyright © 2024 FlutterSetup Community" --output ./Publish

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
