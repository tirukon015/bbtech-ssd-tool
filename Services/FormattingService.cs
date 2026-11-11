using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BBTechSSDTool.Models;
using BBTechSSDTool.Services.Native;

namespace BBTechSSDTool.Services
{
    public class FormattingService
    {
        private readonly DriveDetectionService _driveDetectionService;

        public FormattingService(DriveDetectionService driveDetectionService)
        {
            _driveDetectionService = driveDetectionService;
        }

        public async Task<bool> FormatDriveAsync(
            PhysicalDriveInfo targetDrive,
            FormatParameters parameters,
            IProgress<(int percent, string message)> progress,
            CancellationToken cancellationToken)
        {
            // Safety Check 1: System drive barrier
            if (targetDrive.IsSystemDrive)
            {
                progress.Report((0, "FATAL ERROR: Refusing to format the Windows System / Boot drive."));
                return false;
            }

            // Safety Check 2: Pre-execution drive re-validation
            progress.Report((5, "Re-validating physical drive hardware identity..."));
            bool stillMatches = _driveDetectionService.ValidateDriveStillMatches(targetDrive);
            if (!stillMatches)
            {
                progress.Report((0, "SAFETY ABORT: Physical drive changed, disconnected, or serial mismatch. Operation cancelled."));
                return false;
            }

            try
            {
                // Step 1: Clean and prepare partition table via Windows Storage PowerShell / DiskPart script
                progress.Report((15, $"Clearing existing partition tables on PhysicalDrive{targetDrive.DiskNumber}..."));
                await Task.Run(() => CleanAndInitializeDisk(targetDrive.DiskNumber, parameters.PartitionScheme), cancellationToken);

                // Step 2: Create primary partition and assign drive letter
                progress.Report((35, $"Creating {parameters.PartitionScheme} primary partition..."));
                string assignedLetter = await Task.Run(() => CreatePartitionAndAssignLetter(targetDrive.DiskNumber), cancellationToken);

                if (string.IsNullOrEmpty(assignedLetter))
                {
                    progress.Report((40, "Drive partition initialized, attempting volume lookup..."));
                    assignedLetter = await Task.Run(() => FindVolumeLetterForDisk(targetDrive.DiskNumber), cancellationToken);
                }

                // Step 3: Format the volume
                progress.Report((50, $"Formatting {assignedLetter} as {parameters.FileSystem} ({parameters.VolumeLabel})..."));
                await Task.Run(() => ExecuteFormat(assignedLetter, targetDrive.DiskNumber, parameters, progress, cancellationToken), cancellationToken);

                // Step 4: Rufus Bootable ISO deployment (if Disk or ISO image selected)
                if (parameters.BootSelection == BootSelectionMode.DiskOrIsoImage && !string.IsNullOrEmpty(parameters.IsoPath) && File.Exists(parameters.IsoPath))
                {
                    progress.Report((70, "Mounting ISO and deploying bootable installation files..."));
                    await Task.Run(() => TransferIsoFiles(parameters.IsoPath, assignedLetter, progress, cancellationToken), cancellationToken);
                }
                else if (parameters.BootSelection == BootSelectionMode.FreeDos)
                {
                    progress.Report((75, "Deploying FreeDOS boot files to drive..."));
                    await Task.Run(() => SetupFreeDos(assignedLetter), cancellationToken);
                }

                // Step 5: Extended label and icon files
                if (parameters.CreateExtendedLabelAndIcon && !string.IsNullOrEmpty(assignedLetter))
                {
                    progress.Report((85, "Creating autorun.inf and drive metadata icon..."));
                    await Task.Run(() => WriteExtendedMetadata(assignedLetter, parameters.VolumeLabel), cancellationToken);
                }

                // Step 6: Optional bad blocks scan
                if (parameters.CheckBadBlocks)
                {
                    progress.Report((90, $"Checking device surface for bad blocks ({parameters.BadBlockPasses} pass)..."));
                    await Task.Run(() => CheckBadBlocks(targetDrive.DiskNumber, parameters.BadBlockPasses, progress, cancellationToken), cancellationToken);
                }

                progress.Report((100, $"Format completed successfully! Disk {targetDrive.DiskNumber} ({assignedLetter}) is ready for use."));
                return true;
            }
            catch (OperationCanceledException)
            {
                progress.Report((0, "Operation was cancelled by user."));
                return false;
            }
            catch (Exception ex)
            {
                progress.Report((0, $"Formatting failed: {ex.Message}"));
                return false;
            }
        }

        private void CleanAndInitializeDisk(uint diskNumber, PartitionScheme scheme)
        {
            string partStyle = scheme == PartitionScheme.GPT ? "GPT" : "MBR";
            // Use PowerShell Clear-Disk & Initialize-Disk for highest reliability on Windows 10/11
            string script = $@"
                Clear-Disk -Number {diskNumber} -RemoveData -RemoveOEM -Confirm:$false -ErrorAction SilentlyContinue
                Start-Sleep -Milliseconds 500
                Initialize-Disk -Number {diskNumber} -PartitionStyle {partStyle} -ErrorAction Stop
            ";
            RunPowerShell(script);
        }

        private string CreatePartitionAndAssignLetter(uint diskNumber)
        {
            string script = $@"
                `$part = New-Partition -DiskNumber {diskNumber} -UseMaximumSize -AssignDriveLetter
                if (`$part -and `$part.DriveLetter) {{
                    Write-Output (`$part.DriveLetter + ':')
                }}
            ";
            string output = RunPowerShell(script);
            return output.Trim();
        }

        private string FindVolumeLetterForDisk(uint diskNumber)
        {
            string script = $@"
                `$part = Get-Partition -DiskNumber {diskNumber} | Where-Object {{ `$_.DriveLetter }} | Select-Object -First 1
                if (`$part -and `$part.DriveLetter) {{
                    Write-Output (`$part.DriveLetter + ':')
                }}
            ";
            string output = RunPowerShell(script);
            return output.Trim();
        }


    }
}
