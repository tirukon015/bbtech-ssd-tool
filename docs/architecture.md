# BBTech SSD Tool — Architecture & Technical Specifications

## 1. Executive Architecture Summary

BBTech SSD Tool is structured around the **Model-View-ViewModel (MVVM)** design pattern with zero third-party framework dependencies, utilizing native WPF data binding and Windows APIs.

```
+-----------------------------------------------------------------+
|                       Views (XAML UI Layer)                     |
|      MainWindow   |   DashboardView   |   HealthDetailsView     |
|                   |   FormatView      |   PreferencesModal      |
+-----------------------------------------------------------------+
                                |
                         Data Bindings
                                v
+-----------------------------------------------------------------+
|                   ViewModels (State & Command Layer)            |
|       MainViewModel     |   FormatViewModel                     |
|       HealthDetailsVM   |   RelayCommand / ViewModelBase        |
+-----------------------------------------------------------------+
                                |
                           Invokes
                                v
+-----------------------------------------------------------------+
|                    Services & Storage Engines                   |
|   DriveDetectionService  |  HealthEngineService (7-Tier)        |
|   FormattingService      |  HDSentinelDataService               |
+-----------------------------------------------------------------+
                                |
                             P/Invoke
                                v
+-----------------------------------------------------------------+
|                   Native Win32 & Storage IOCTL                  |
|    CreateFileW / DeviceIoControl (kernel32.dll)                 |
|    IOCTL_STORAGE_QUERY_PROPERTY / NVMe Log Page 0x02            |
|    SMART_RCV_DRIVE_DATA / SCSI_PASS_THROUGH (SAT-16)            |
|    WMI (root\cimv2, root\Microsoft\Windows\Storage)             |
+-----------------------------------------------------------------+
```

---

## 2. The 7-Tier Universal Health Engine

To prevent `"UNAVAILABLE"` health states common in basic diagnostic utilities, BBTech SSD Tool executes a sequential fallback hierarchy:

1. **Tier 1 — HD Sentinel Telemetry (`.hdd`, `.sta`, `.dat`)**:
   Reads local diagnostic state files to determine health percentage, performance index, power-on hours, and estimated remaining lifetime.
2. **Tier 2 — Direct NVMe SMART Log Page 0x02**:
   Sends `IOCTL_STORAGE_QUERY_PROPERTY` with `STORAGE_PROTOCOL_SPECIFIC_DATA` requesting NVMe health info. Extracts critical warnings, available spare percentage, percentage used (endurance wear), host read/write totals, and temperature.
3. **Tier 3 — Direct ATA SMART Pass-through**:
   Issues `SMART_RCV_DRIVE_DATA` via `DeviceIoControl` to standard SATA/IDE controllers. Evaluates critical attributes (0x05 Reallocated Sectors, 0x0A Spin Retry, 0xBB Uncorrectable Errors, 0xC5 Pending Sectors).
4. **Tier 4 — SCSI SAT-16 Enclosure Pass-through**:
   Sends SCSI-to-ATA Translation (SAT-16) command frames to query SATA SSDs mounted behind USB bridge chipsets (Realtek RTL9210, ASMedia ASM2362, JMicron JMS583).
5. **Tier 5 — Windows MSFT_StorageReliabilityCounter**:
   WMI query to `root\Microsoft\Windows\Storage` retrieving wear percentage, read/write error counts, and operational temperature.
6. **Tier 6 — Windows MSFT_PhysicalDisk Subsystem**:
   Queries physical disk operational status and health state reported by the Windows storage driver subsystem.
7. **Tier 7 — Verified Storage Controller Fallback**:
   Evaluates controller accessibility, media readiness, and geometry validation when low-level SMART is blocked by restrictive proprietary controllers.

---

## 3. Formatting & Rufus Partition Engine

The formatting subsystem provides two distinct execution paths:

- **1-Click Quick Format**: Rapid format of non-system drives using PowerShell `Format-Volume` with instant confirmation.
- **Rufus-Grade Formatting**:
  - Full partition table initialization (GPT or MBR) via `diskpart` script automation.
  - Multi-filesystem formatting: NTFS, FAT32, exFAT, Large FAT32.
  - Configurable cluster allocation unit sizes (512B to 64KB).
  - Optional multi-pass surface verification to detect bad blocks before deployment.
  - ISO image bootable extraction and Windows To Go preparation.
  - Hardened system drive guard: Disk 0 and the active Windows installation volume (`C:\`) cannot be selected or wiped.
