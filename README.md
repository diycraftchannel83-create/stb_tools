# STB Flash Tool — Wins Mediatama

Windows desktop application for technician-focused STB diagnostics, USB/driver inspection, board identification, and read-only firmware inspection.

## Current implementation

- WPF desktop application for Windows 10/11 x64.
- Windows Plug and Play USB enumeration through WMI, including VID/PID, Hardware IDs, PnP status and available signed-driver metadata.
- USB driver-problem scan and read-only Driver Store inspection through PnPUtil.
- Separate ADB and Fastboot diagnostic scans using locally supplied Android Platform Tools.
- Board identity assessment for model, PCB revision, SoC, RAM, eMMC and reported symptoms.
- Exact-text firmware metadata comparison for model, PCB revision, SoC, RAM and eMMC profile.
- Local firmware file inspection: SHA-256, optional trusted-checksum comparison, basic file-header identification and ZIP central-directory metadata listing.
- JSON Lines diagnostic log under `%LOCALAPPDATA%\WinsMediatama\STBFlashTool\logs`.
- JSON and TXT diagnostic report export, with USB inventory and driver problem results kept separately.
- Automated tests for board assessment, firmware metadata, SHA-256 and ZIP path warnings.
- Windows CI builds, tests and publishes a self-contained Windows x64 test package.

## Build and test

Install the .NET 10 SDK on Windows:

```powershell
dotnet restore src/STBFlashTool.App/STBFlashTool.App.csproj
dotnet build src/STBFlashTool.App/STBFlashTool.App.csproj -c Release
dotnet test tests/STBFlashTool.Tests/STBFlashTool.Tests.csproj -c Release
dotnet run --project src/STBFlashTool.App/STBFlashTool.App.csproj
```

## Download the Windows test package

After a successful GitHub Actions run:
1. Open the repository's Actions page.
2. Open the latest successful Windows Build run for this branch.
3. Download the `STBFlashTool-win-x64` artifact.
4. Extract it and run `STBFlashTool.App.exe`.

The package is self-contained for .NET runtime. Windows and hardware drivers are still provided by the PC. For ADB/Fastboot diagnostics, place official `adb.exe` and `fastboot.exe` in the `platform-tools` folder beside the executable. These binaries are intentionally not bundled.

## Safety boundaries

- Technician software only; there is no customer-ticket or customer-contact workflow.
- USB detection is diagnostic-only. USB PnP detection does not prove ADB/Fastboot availability.
- ADB commands are limited to device listing and version inspection; Fastboot commands are limited to device listing.
- Driver Store inspection is read-only; driver installation is not enabled.
- Firmware metadata matching is exact-text screening only and is NOT firmware approval.
- SHA-256 MATCH only means the file matches the checksum entered by the technician. It does not prove source authenticity or device compatibility.
- Firmware inspection does not extract archives, execute scripts, download firmware, inspect all binary structures, or write to a device.
- No firmware flashing, rooting, partition writing, bootloader modification, or driver installation is enabled.
- Never flash based only on model name, VID/PID, a metadata match, or a checksum supplied without trusted provenance.

## Known limitations and hardware validation

- USB PnP entries can represent multiple interfaces of one composite device; results are de-duplicated by PnP instance ID, not by physical parent container.
- Automatic USB connect/disconnect monitoring is not implemented; scan buttons perform on-demand enumeration.
- Driver catalog-signature and full package-to-hardware-ID validation are not implemented.
- The firmware inspector recognizes only selected common file signatures and lists ZIP metadata; it does not parse vendor-specific firmware containers or establish compatibility.
- Exact SoC, PCB revision, RAM/eMMC profile and recovery path must be established on the physical board.
- Physical validation on the exact ZTE ZXV10 B860H board revision has not yet been performed.

## Future flashing work

A future flashing module requires a confirmed chipset and board revision, trusted firmware provenance, cryptographic signature/hash verification, partition-layout validation, boot-chain compatibility, reliable recovery path and controlled hardware testing. Flashing must remain disabled until those prerequisites are independently verified.
