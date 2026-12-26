using MixerCore.Diagnosis;
using MixerCore.Interop.Helpers;
using MixerCore.UI.Helpers;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Input;

namespace MixerCore.UI.ViewModels
{
    class MixerCoreAboutPageViewModel : SettingsPageViewModel, INotifyPropertyChanged
    {
        public ICommand OpenDiagnosticsCommand { get; }
        public ICommand ExportSettingsCommand { get; }
        public ICommand ImportSettingsCommand { get; }
        public string AboutText { get; }

        public bool IsMonkeyTickSoundUnlocked => _settings.MonkeyTickSoundUnlocked;

        public bool UseMonkeyTickSound
        {
            get => _settings.UseMonkeyTickSound;
            set
            {
                _settings.UseMonkeyTickSound = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UseMonkeyTickSound)));
            }
        }

        public string HealthSummary => HealthMonitor.GetHealthSummary();

        public new event PropertyChangedEventHandler PropertyChanged;

        private readonly Action _openDiagnostics;
        private readonly AppSettings _settings;

        public MixerCoreAboutPageViewModel(Action openDiagnostics, AppSettings settings) : base(null)
        {
            _settings = settings;
            _openDiagnostics = openDiagnostics;
            Glyph = "\xE946";
            Title = Properties.Resources.AboutTitle;
            Subtitle = Properties.Resources.TroubleshootMixerCoreText;
            AboutText = $"v{App.PackageVersion}  ·  " + (System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr" ? "Hors ligne" : "Offline");

            OpenDiagnosticsCommand = new RelayCommand(OpenDiagnostics);
            ExportSettingsCommand = new RelayCommand(() => DataModel.SettingsExportService.ExportWithDialog(_settings));
            ImportSettingsCommand = new RelayCommand(() =>
            {
                if (DataModel.SettingsExportService.ImportWithDialog(_settings))
                {
                    System.Windows.MessageBox.Show(
                        Properties.Resources.SettingsImportSuccess,
                        Properties.Resources.SettingsImportTitle,
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information);
                }
            });
        }

        public void UnlockMonkeyTickSound()
        {
            if (!_settings.MonkeyTickSoundUnlocked)
            {
                _settings.MonkeyTickSoundUnlocked = true;
                _settings.UseVolumeTickSound = true;
                _settings.UseMonkeyTickSound = true;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsMonkeyTickSoundUnlocked)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UseMonkeyTickSound)));
            }
        }

        private void OpenDiagnostics() => _openDiagnostics.Invoke();
    }
}
