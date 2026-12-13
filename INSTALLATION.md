# Installing Aether (Windows 11 x64)

## System Requirements
- **OS**: Windows 11 (x64, Build 22000 or newer recommended)
- **Prerequisites**: **None** — both the installer and portable builds are **self-contained** (.NET 8 runtime bundled). You do not need Visual Studio or the .NET SDK.

## Option 1: Windows Installer (`Aether-Setup-x64.exe`)
1. Download `Aether-Setup-x64.exe` from the [GitHub Releases](https://github.com/Kaustubh829/Aether/releases) page.
2. Verify the SHA-256 checksum against `SHA256SUMS.txt` (optional):
   ```powershell
   Get-FileHash .\Aether-Setup-x64.exe -Algorithm SHA256
   ```
3. Run `Aether-Setup-x64.exe` (installs per-user to `%LocalAppData%\Programs\Aether` — no administrator privileges required).
4. Choose optional Desktop shortcut and optional **Start automatically with Windows** (launches silently in the system tray).

## Option 2: Portable Edition (`Aether-Portable-x64.zip`)
1. Download `Aether-Portable-x64.zip` from the [GitHub Releases](https://github.com/Kaustubh829/Aether/releases) page.
2. Extract the entire archive to any folder (e.g. `Documents\Aether`).
3. Double-click **`Aether.exe`**.

## SmartScreen Notice (Unsigned Pre-Release)
`Aether.exe` and `Aether-Setup-x64.exe` in `v0.1.0` are **not digitally signed**. Windows Defender SmartScreen may show an *"Unknown publisher"* prompt on first run. Always verify the SHA-256 checksum against `SHA256SUMS.txt`.

## Uninstallation & Data Preservation
- Uninstall via **Windows Settings > Apps > Installed apps > Aether** (or the Start Menu uninstaller).
- Uninstalling removes the application binaries and startup entry, while **preserving** your personal SQLite database in `%LocalAppData%\Aether\aether_data.db`. Delete that folder manually only if you wish to erase all personal data.
