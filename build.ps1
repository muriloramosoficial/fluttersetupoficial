# Flutter Setup Build Script
Write-Host "Creating branding icon..." -ForegroundColor Cyan
powershell -ExecutionPolicy Bypass -File create_icon.ps1

Write-Host "Cleaning previous builds..." -ForegroundColor Cyan
dotnet clean

Write-Host "Publishing Flutter Setup to ./Publish folder..." -ForegroundColor Cyan
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --output ./Publish

if ($?) {
    Write-Host "Unblocking executable..." -ForegroundColor Cyan
    Unblock-File -Path "./Publish/fluttersetup.exe"
    Write-Host "`nSuccessfully built! Executable is in the 'Publish' folder." -ForegroundColor Green
    explorer.exe "Publish"
} else {
    Write-Host "`nBuild failed. Check errors above." -ForegroundColor Red
}
