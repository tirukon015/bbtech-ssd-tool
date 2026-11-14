# Changelog

All notable changes to **BBTech SSD Tool** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [1.0.0] - 2026-11-14

### Added
- **7-Tier Universal Storage Diagnostic Engine**:
  - Direct HD Sentinel `.hdd`/`.sta` telemetry parsing.
  - Native NVMe SMART Log Page 0x02 query via `IOCTL_STORAGE_QUERY_PROPERTY`.
  - Direct ATA SMART command execution via `SMART_RCV_DRIVE_DATA`.
  - SCSI SAT-16 translation pass-through for USB bridge enclosures (JMicron, ASMedia, Realtek).
  - WMI `MSFT_StorageReliabilityCounter` and `MSFT_PhysicalDisk` fallbacks.
  - Verified controller operational status evaluation.
- **Hardware Discovery & Plug-and-Play Monitoring**:
  - Win32 `WM_DEVICECHANGE` window message hooks.
  - Auto-detection of drive insertion and removal without manual reload.
  - Partition mapping and logical drive letter resolution.
- **Rufus-Grade Formatting Interface**:
  - GPT (UEFI) and MBR (Legacy BIOS) partition table initialization.
  - Filesystem support: NTFS, FAT32, exFAT, Large FAT32.
  - Configurable cluster allocation unit sizes (512B to 64KB).
  - Multi-pass surface bad block verification.
  - Bootable ISO image extraction and Windows To Go setup.
- **1-Click Quick Format Flow**:
  - Instant one-click confirmation modal with system drive safeguards.
  - Real-time elapsed time counter (`hh:mm:ss`) and progress percentage.
- **Technician Preferences Panel**:
  - Customizable card action visibility (`Quick Format`, `Rufus Format`).
  - Default filesystem and partition scheme presets.
  - Default volume label configuration.
- **Modern High-Contrast Dark Interface**:
  - High-contrast color palette optimized for workshop laptops and bright environments.
  - Responsive layout supporting 1366x768 up to 4K displays.
- **Self-Contained Deployment**:
  - Single standalone executable deployment.
  - Portable HD Sentinel telemetry assets bundled locally.

### Security
- UAC elevation requirement configured in `app.manifest` (`requireAdministrator`).
- System drive guard strictly preventing formatting or wiping of the active OS disk (`C:\`).
