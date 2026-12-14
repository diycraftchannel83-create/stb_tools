# STB Flash Tool — Wins Mediatama

Windows desktop application for technician-focused STB hardware diagnostics, USB/driver inspection, board identification, and cautious firmware metadata comparison.

## Current implementation

- WPF desktop shell for Windows 10/11 x64.
- Windows Plug and Play USB enumeration through WMI.
- USB VID/PID extraction and basic PnP problem-code reporting.
- Separate ADB and Fastboot diagnostic scans using Android Platform Tools.
- Driver-problem scanner and read-only Driver Store inspection through PnPUtil.
- Board identity assessment form for model, PCB revision, SoC, RAM, eMMC, and symptoms.
- Firmware metadata checker compares exact model, PCB revision, SoC, RAM, and eMMC profile strings against the identified board.
- JSON Lines diagnostic log under `%LOCALAPPDATA%\\WinsMediatama\\STBFlashTool\\logs`.
- JSON and TXT diagnostic report export.
- Automated diagnostic-service tests for board assessment, metadata matching, SHA-256 checks, and ZIP path warnings.\n- Windows GitHub Actions build and test workflow.

## Build

Install the .NET 10 SDK on Windows, then run:

```powershell
dotnet restore src/STBFlashTool.App/STBFlashTool.App.csproj
dotnet build src/STBFlashTool.App/STBFlashTool.App.csproj -c Release
dotnet run --project src/STBFlashTool.App/STBFlashTool.App.csproj
```

## ADB and Fastboot

Place the official Android Platform Tools executables in a `platform-tools` directory next to the built application executable. The binaries are intentionally not committed to this repository.

## Safety boundaries

- This is technician software; there is no customer-ticket or customer-contact workflow.
- USB detection is diagnostic-only.
- ADB commands are limited to device listing and version inspection.
- Fastboot commands are limited to device listing.
- Driver Store inspection is read-only.
- Firmware metadata comparison is exact-text screening only; a match is NOT firmware approval.
- Never flash based only on model name, VID/PID, or metadata text comparison.
- Before any future firmware-writing feature, independently validate trusted firmware provenance, cryptographic hash/signature, exact PCB and SoC, RAM/eMMC profile, partition layout, boot chain, and recovery path.
- No firmware flashing, rooting, partition writing, bootloader modification, or driver installation is enabled.
- Do not infer an eMMC, SoC, or board revision from USB enumeration alone.

## Known limitations

- USB PnP entries can represent multiple interfaces of one composite device; current results are de-duplicated by PnP instance ID, not by physical parent container.\n- ADB/Fastboot detection depends on compatible platform-tools binaries supplied locally and the STB exposing the relevant protocol.
- WMI polling/event monitoring and automatic connect/disconnect refresh are not yet implemented.
- Driver provider/version/catalog-signature enrichment is not yet implemented.
- Firmware metadata checker does not parse firmware binaries, verify signatures, inspect partition maps, or establish compatibility.
- Hardware validation must be performed on the exact target board revision before any recovery procedure is considered.