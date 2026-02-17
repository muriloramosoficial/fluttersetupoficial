# 🚀 Flutter Setup - Premium SDK Installer

[![Framework](https://img.shields.io/badge/Framework-.NET%208%20WinForms-blueviolet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Version](https://img.shields.io/badge/Version-1.1.2-blue)](https://github.com/muriloramosoficial/fluttersetup/releases)
[![UI Style](https://img.shields.io/badge/UI%20Style-React%20SaaS-00d8ff)](https://react.dev)
[![License](https://img.shields.io/badge/License-MIT-green)](LICENSE)

A high-performance, single-file installer for the Flutter SDK and Android command-line tools, featuring a modern "React-style" aesthetic and official branding.

> [!IMPORTANT]
> **Community Tool**: This installer is an independent community project and is **not** directly affiliated with, sponsored by, or endorsed by Google LLC or the official Flutter team. It is a tool created by the community, for the community.

---

## ✨ Features

- **🎯 Official Branding**: Integrated official Flutter logo lockup and blue branding palette.
- **🎨 Modern UI/UX**: High-fidelity, clean interface inspired by modern React marketing sites.
- **🏗️ Single-File Executable**: Fully portable, self-contained `win-x64` executable.
- **🛡️ Fortified Metadata**: Embedded assembly information (Company, Copyright, Trademark) to reduce SmartScreen warnings.
- **💰 Integrated Sponsor System**: Built-in `WebView2` ad unit required to unlock the installation button.
- **⚙️ Core Logic**: Automated download and extraction of Flutter and Android SDK command-line tools.
- **🚀 Rounded Design**: Premium highly-rounded button styles across all interaction states.

---

## 🛠️ Tech Stack

- **Core**: .NET 8 (Windows Forms)
- **Web UI**: Microsoft Edge WebView2 (for sponsor ads)
- **Packaging**: Self-contained Single-File Publish
- **Graphics**: GDI+ with custom `Region` rounding for UI components

---

## 🚀 Getting Started

### Prerequisites
- [Windows 10/11](https://www.microsoft.com/windows)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) (Included in Windows 11)

### 📦 How to Build

We provide a consolidated build system for one-click distribution.

1. Clone the repository:
   ```powershell
   git clone https://github.com/muriloramosoficial/fluttersetup.git
   cd fluttersetup
   ```

2. Run the build script:
   ```powershell
   ./build.ps1
   ```

3. Find your installer in the **`Publish`** folder:
   `./Publish/fluttersetup.exe`

---

## 🧩 Build Script Details (`build.ps1`)

The automated build process performs:
1. **Dynamic Icon Generation**: Converts official logo PNGs into professional Windows ICO files.
2. **Workspace Cleanup**: Removes old build artifacts and caches.
3. **Optimized Compilation**: Triggers `dotnet publish` with native library injection and single-file bundling.

---

## 💖 Support the Project

If this tool has helped you save time and set up your Flutter environment faster, consider supporting its continued development! Your donations help maintain the servers and keep the project independent.

- **PayPal**: [Donate via PayPal](https://www.paypal.com/donate?hosted_button_id=YOUR_ID_HERE)
- **Crypto (BTC)**: `YOUR_BTC_ADDRESS_HERE`
- **Buy Me a Coffee**: [buymeacoffee.com/yourhandle](https://www.buymeacoffee.com/yourhandle)

---

## 📝 License

Copyright © 2024 FlutterSetup Community. All rights reserved.
Flutter is a trademark of Google LLC.

---

<p align="center">
  Developed with ❤️ for the Flutter Community
</p>
