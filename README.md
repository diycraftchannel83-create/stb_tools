# STB Flash Tool — Wins Mediatama

Windows desktop application for USB diagnostics and repair-workflow management for ZTE ZXV10 B860H and additional STB profiles.

## Current implementation

- WPF desktop shell for Windows 10/11 x64.
- Windows Plug and Play USB enumeration through WMI.
- USB VID/PID extraction and basic PnP problem-code reporting.
- Separate ADB and Fastboot diagnostic scans using Android Platform Tools.
- Driver-problem scanner and read-only Driver Store inspection through PnPUtil.
- JSON Lines diagnostic log under `%LOCALAPPDATA%\\WinsMediatama\\STBFlashTool\\logs`.
- Windows GitHub Actions build workflow.

## Build

Install the .NET 10 SDK on Windows, then run:

```powershell
dotnet restore src/STBFlashTool.App/STBFlashTool.App.csproj
dotnet build src/STBFlashTool.App/STBFlashTool.App.csproj -c Release
dotnet run --project src/STBFlashTool.App/STBFlashTool.App.csproj
```

## ADB and Fastboot

Place the official Android Platform Tools executables here:

```text
src/STBFlashTool.App/bin/Release/net10.0-windows/platform-tools/adb.exe
src/STBFlashTool.App/bin/Release/net10.0-windows/platform-tools/fastboot.exe
```

For local development, create a `platform-tools` directory next to the built application executable and copy `adb.exe` and `fastboot.exe` into it. The binaries are intentionally not committed to this repository.

## Safety boundaries

- USB detection is diagnostic-only.
- ADB commands are limited to device listing and version inspection.
- Fastboot commands are limited to device listing.
- Driver Store inspection is read-only.
- No firmware flashing, rooting, partition writing, bootloader modification, or driver installation is enabled in this initial patch.
- A device model name or VID/PID alone is not sufficient to approve firmware compatibility.
- Any future driver installation must validate the package signature/catalog, architecture, exact target Hardware ID, and require explicit technician confirmation.
- Do not infer an eMMC, SoC, or board revision from USB enumeration alone.

## Known limitations

- USB PnP entries can represent multiple interfaces of one composite device; current results are de-duplicated by PnP instance ID, not by physical parent container.
- WMI polling/event monitoring and automatic connect/disconnect refresh are not yet implemented.
- Driver provider/version/catalog-signature enrichment is not yet implemented.
- SQLite customer/ticket storage, Board Identification, diagnostic rules, installer, and firmware compatibility checks are planned follow-up work.
- Build and hardware validation must run on a Windows machine; this repository patch has not yet been confirmed by a successful Actions run.
