using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using BBTechSSDTool.Models;
using BBTechSSDTool.Services;

namespace BBTechSSDTool.ViewModels
{
    public enum AppView
    {
        Dashboard,
        Format,
        HealthDetails
    }

    public class MainViewModel : ViewModelBase
    {
        private readonly DriveDetectionService _driveDetectionService;
        private readonly FormattingService _formattingService;
        private CancellationTokenSource? _quickFormatCts;
        private readonly DispatcherTimer _quickFormatTimer;
        private DateTime _quickFormatStartTime;

        public ObservableCollection<PhysicalDriveInfo> Drives { get; } = new();

        private PhysicalDriveInfo? _selectedDrive;
        public PhysicalDriveInfo? SelectedDrive
        {
            get => _selectedDrive;
            set => SetProperty(ref _selectedDrive, value);
        }

        private AppView _currentView = AppView.Dashboard;
        public AppView CurrentView
        {
            get => _currentView;
            set
            {
                if (SetProperty(ref _currentView, value))
                {
                    OnPropertyChanged(nameof(IsDashboardView));
                    OnPropertyChanged(nameof(IsFormatView));
                    OnPropertyChanged(nameof(IsHealthDetailsView));
                }
            }
        }

        public bool IsDashboardView => CurrentView == AppView.Dashboard;
        public bool IsFormatView => CurrentView == AppView.Format;
        public bool IsHealthDetailsView => CurrentView == AppView.HealthDetails;

        private FormatViewModel? _formatViewModel;
        public FormatViewModel? FormatViewModel
        {
            get => _formatViewModel;
            set => SetProperty(ref _formatViewModel, value);
        }

        private HealthDetailsViewModel? _healthDetailsViewModel;
        public HealthDetailsViewModel? HealthDetailsViewModel
        {
            get => _healthDetailsViewModel;
            set => SetProperty(ref _healthDetailsViewModel, value);
        }

        private bool _isScanning;
        public bool IsScanning
        {
            get => _isScanning;
            set => SetProperty(ref _isScanning, value);
        }

        private string _statusText = "Ready";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        public string AppTitle => "BBTech SSD Tool";
        public string AppVersion => "v1.0.0";
        public bool IsElevated => App.IsAdmin;


        // Commands
        public ICommand RefreshDrivesCommand { get; }
        public ICommand ElevateCommand { get; }
        public ICommand OpenFormatCommand { get; }
        public ICommand OpenHealthDetailsCommand { get; }
        public ICommand BackToDashboardCommand { get; }
        public ICommand ToggleSettingsCommand { get; }


        public MainViewModel(DriveDetectionService driveDetectionService, FormattingService formattingService)
        {
            _driveDetectionService = driveDetectionService;
            _formattingService = formattingService;

            _quickFormatTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _quickFormatTimer.Tick += (s, e) =>
            {
                var span = DateTime.Now - _quickFormatStartTime;
                QuickFormatElapsed = span.ToString(@"hh\:mm\:ss");
            };

            RefreshDrivesCommand = new RelayCommand(async () => await ScanDrivesAsync());
            ElevateCommand = new RelayCommand(() => App.RestartAsAdministrator());
            OpenFormatCommand = new RelayCommand(driveObj =>
            {
                if (driveObj is PhysicalDriveInfo drive)
                    NavigateToFormat(drive);
            });
            OpenHealthDetailsCommand = new RelayCommand(driveObj =>
            {
                if (driveObj is PhysicalDriveInfo drive)
                    NavigateToHealthDetails(drive);
            });
            BackToDashboardCommand = new RelayCommand(NavigateToDashboard);
            ToggleSettingsCommand = new RelayCommand(() => IsSettingsDialogOpen = !IsSettingsDialogOpen);

            RequestQuickFormatCommand = new RelayCommand(driveObj =>
            {
                if (driveObj is PhysicalDriveInfo drive && !drive.IsSystemDrive)
                {
                    QuickFormatTargetDrive = drive;
                    IsQuickFormatConfirmationOpen = true;
                }
            });

            ConfirmQuickFormatCommand = new RelayCommand(async () => await ExecuteQuickFormatAsync(), () => !IsQuickFormatting);
            CancelQuickFormatCommand = new RelayCommand(() =>
            {
                if (!IsQuickFormatting)
                {
                    IsQuickFormatConfirmationOpen = false;
                    QuickFormatTargetDrive = null;
                }
            });

            // Initial drive scan
            _ = ScanDrivesAsync();
        }

        public async Task ScanDrivesAsync()
        {
            if (IsScanning) return;
            IsScanning = true;
            StatusText = "Scanning physical storage devices & querying SMART telemetry...";

            try
            {
                var detected = await Task.Run(() => _driveDetectionService.GetAllDrives());
                Drives.Clear();
                foreach (var d in detected)
                {
                    Drives.Add(d);
                }

                StatusText = $"{Drives.Count} drive(s) detected. Hardware telemetry up to date.";
            }
            catch (Exception ex)
            {
                StatusText = $"Scan error: {ex.Message}";
            }
            finally
            {
                IsScanning = false;
            }
        }


        public void NavigateToFormat(PhysicalDriveInfo drive)
        {
            SelectedDrive = drive;
            FormatViewModel = new FormatViewModel(drive, _formattingService, NavigateToDashboard);
            CurrentView = AppView.Format;
        }

        public void NavigateToHealthDetails(PhysicalDriveInfo drive)
        {
            SelectedDrive = drive;
            HealthDetailsViewModel = new HealthDetailsViewModel(drive, NavigateToDashboard);
            CurrentView = AppView.HealthDetails;
        }

        public void NavigateToDashboard()
        {
            CurrentView = AppView.Dashboard;
            _ = ScanDrivesAsync();
        }
    }
}
