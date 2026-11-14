# Contributing to BBTech SSD Tool

Thank you for your interest in contributing to **BBTech SSD Tool**! This document provides guidelines for reporting issues, proposing new features, and submitting pull requests.

---

## 🛠 Development Environment Setup

- **Operating System**: Windows 10 (1809+) or Windows 11 (x64)
- **Framework**: .NET 8.0 SDK (x64)
- **IDE**: Visual Studio 2022 (Community or higher) or VS Code with C# Dev Kit
- **Privileges**: Administrator privileges are required to debug low-level storage IOCTL queries (`CreateFileW` on `\\.\PhysicalDriveX`).

### Building from Source

```powershell
# Clone the repository
git clone https://github.com/tirukon015/bbtech-ssd-tool.git
cd bbtech-ssd-tool

# Restore dependencies and build
dotnet restore
dotnet build --configuration Release
```

---

## 📐 Coding Conventions

- **MVVM Pattern**: Maintain clear separation between Views (XAML), ViewModels (business state and commands), and Services (native APIs and storage queries).
- **Naming Conventions**: PascalCase for public members, classes, and methods; camelCase prefixed with `_` for private fields.
- **Safety First**: Low-level disk formatting and partition operations must ALWAYS include guard checks against wiping system disks (`Disk 0` / OS volume).
- **Commit Messages**: Follow [Conventional Commits](https://www.conventionalcommits.org/):
  - `feat:` for new capabilities
  - `fix:` for bug fixes
  - `refactor:` for code restructuring without behavioral change
  - `docs:` for documentation updates
  - `chore:` for build tooling or maintenance

---

## 📬 Submitting a Pull Request

1. Fork the repository and create a feature branch (`git checkout -b feature/awesome-feature`).
2. Commit your changes with descriptive messages.
3. Verify that the project builds cleanly without warnings.
4. Push to your branch and open a Pull Request against `main`.
