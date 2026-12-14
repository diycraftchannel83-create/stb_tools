# STB Flash Tool — Wins Mediatama

Windows desktop application for USB diagnostics and repair-workflow management for ZTE ZXV10 B860H and additional STB profiles.

## Safety

- USB detection is diagnostic-only.
- No firmware flashing, rooting, partition writing, or bootloader modification is performed by the initial USB/driver modules.
- A device model name or VID/PID alone is not sufficient to approve firmware compatibility.
- Driver installation requires a verified INF package, matching hardware ID, valid Windows signature, and explicit technician confirmation.

## Planned stack

- C# / .NET 10 / WPF (Windows x64)
- SQLite
- Windows Plug and Play / WMI
- Android Platform Tools (ADB/Fastboot), diagnostic commands only

## Current status

Repository initialized. Implementation will be added incrementally and validated with GitHub Actions on Windows runners.