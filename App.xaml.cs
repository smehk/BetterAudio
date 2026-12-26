using MixerCore.CLI;
using MixerCore.DataModel;
using MixerCore.DataModel.WindowsAudio;
using MixerCore.Diagnosis;
using MixerCore.Extensibility;
using MixerCore.Extensibility.Hosting;
using MixerCore.Extensions;
using MixerCore.Interop;
using MixerCore.Interop.Helpers;
using MixerCore.Logic;
using MixerCore.UI.Helpers;
using MixerCore.UI.ViewModels;
using MixerCore.UI.Views;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace MixerCore
{
    public partial class App
    {
        public static bool IsShuttingDown { get; private set; }
        public static bool HasIdentity { get; private set; }
        public static bool HasDevIdentity { get; private set; }
        public static string PackageName { get; private set; }
        public static Version PackageVersion { get; private set; }
        public static TimeSpan Duration => s_appTimer.Elapsed;

        public BoardWindow FlyoutWindow { get; private set; }
        public DeviceCollectionViewModel CollectionViewModel { get; private set; }
        public DataModel.Audio.IAudioDeviceManager AudioDeviceManager => _deviceManager;

        private static readonly Stopwatch s_appTimer = Stopwatch.StartNew();
        private FlyoutViewModel _flyoutViewModel;

        private ShellNotifyIcon _trayIcon;
        private TaskbarIconSource _trayIconSource;
        private FocusLostService _focusLostService;
        private string _lastNotifiedDeviceId;
        private WindowHolder _mixerWindow;
        private WindowHolder _settingsWindow;
        internal void ShowPreferences() => _settingsWindow.OpenOrBringToFront();
        private ErrorReporter _errorReporter;
        private MediaPopupWindow _mediaPopup;
        private System.Windows.Threading.DispatcherTimer _mediaPopupDelayTimer;
        private Popup _trayHoverTooltipPopup;
        private Border _trayHoverTooltipBorder;
        private TextBlock _trayHoverTooltipText;
        private PipeServer _pipeServer;
        private CliHandler _cliHandler;
        private DataModel.Audio.IAudioDeviceManager _deviceManager;

        public static AppSettings Settings { get; private set; }
        public static VolumeUndoService UndoService { get; } = new VolumeUndoService();

        public void OpenMixerWindow()
        {
            _mixerWindow?.OpenOrBringToFront();
        }

        public void ShowQuickAudioConfirmation(string presetName, VolumeProfileService.ApplyProfileResult result)
        {
            if (!Settings.ShowQuickAudioConfirmation) return;

            // This toast already names the new default output. Windows reports the switch after
            // ApplyProfile returns, so recording it here keeps the "default device changed" toast quiet.
            var playback = result?.DefaultsApplied.FirstOrDefault(d => d.Role == VolumeProfileService.DefaultDeviceRole.Playback);
            if (playback != null)
            {
                _lastNotifiedDeviceId = playback.DeviceId;
            }

            // Title names the preset; the body says what actually changed (default
            // devices, device/app counts, anything that was not connected).
            _trayIcon?.ShowNotification(
                string.Format(MixerCore.Properties.Resources.QuickAudioToastTitleFormat, presetName),
                QuickAudioSummary.DescribeResult(result),
                Settings.QuickAudioNotificationSeconds * 1000);
        }

        private void EnsureTrayHoverTooltipPopup()
        {
            if (_trayHoverTooltipPopup != null)
            {
                return;
            }

            _trayHoverTooltipText = new TextBlock
            {
                Foreground = Brushes.White,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.NoWrap,
            };

            _trayHoverTooltipBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Background = new SolidColorBrush(Color.FromArgb(232, 28, 28, 30)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 14,
                    ShadowDepth = 2,
                    Opacity = 0.35,
                    Color = Colors.Black,
                },
                Child = _trayHoverTooltipText,
            };

            _trayHoverTooltipPopup = new Popup
            {
                AllowsTransparency = true,
                PopupAnimation = PopupAnimation.Fade,
                StaysOpen = true,
                Placement = PlacementMode.AbsolutePoint,
                IsHitTestVisible = false,
                Child = _trayHoverTooltipBorder,
            };
        }

        private void ShowTrayHoverTooltip(string text, Rect iconBounds)
        {
            EnsureTrayHoverTooltipPopup();

            if (string.IsNullOrWhiteSpace(text))
            {
                HideTrayHoverTooltip();
                return;
            }

            _trayHoverTooltipText.Text = text;
            _trayHoverTooltipPopup.IsOpen = false;

            _trayHoverTooltipBorder.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var desired = _trayHoverTooltipBorder.DesiredSize;
            var width = Math.Ceiling(desired.Width);
            var height = Math.Ceiling(desired.Height);

            var popupTop = iconBounds.Top - (_mediaPopup?.Height ?? 169) - height - 12;
            var popupLeft = iconBounds.Left + (iconBounds.Width / 2) - (width / 2);
            var workArea = SystemParameters.WorkArea;

            popupLeft = Math.Max(workArea.Left + 4, Math.Min(popupLeft, workArea.Right - width - 4));
            popupTop = Math.Max(workArea.Top + 4, Math.Min(popupTop, workArea.Bottom - height - 4));

            _trayHoverTooltipPopup.HorizontalOffset = popupLeft;
            _trayHoverTooltipPopup.VerticalOffset = popupTop;
            _trayHoverTooltipPopup.IsOpen = true;
        }

        private void HideTrayHoverTooltip()
        {
            if (_trayHoverTooltipPopup != null)
            {
                _trayHoverTooltipPopup.IsOpen = false;
            }
        }

        private string GetTrayTooltipTextOrEmpty()
        {
            if (Settings == null || CollectionViewModel == null || !Settings.ShowAppTooltips)
            {
                return string.Empty;
            }

            return CollectionViewModel.GetTrayToolTip();
        }

        private void RefreshTrayTooltipPresentation()
        {
            if (_trayIcon == null)
            {
                return;
            }

            if (_mediaPopup != null && _mediaPopup.IsShowing && Settings.MediaPopupEnabled)
            {
                if (Settings.ShowAppTooltips && _trayIcon.IsMouseOver)
                {
                    _trayIcon.SetTooltip(string.Empty);
                    ShowTrayHoverTooltip(CollectionViewModel.GetTrayToolTip(), _trayIcon.IconBounds);
                }
                else
                {
                    HideTrayHoverTooltip();
                    _trayIcon.SetTooltip(string.Empty);
                }

                return;
            }

            HideTrayHoverTooltip();
            _trayIcon.SetTooltip(GetTrayTooltipTextOrEmpty());
        }

        private void OnAppStartup(object sender, StartupEventArgs e)
        {
            // ══════════════════════════════════════════════════════════════
            // CLI INTERCEPT: If launched with CLI args, send to running instance and exit
            // ══════════════════════════════════════════════════════════════
            if (!e.Args.Contains("--preferences") && CliEntryPoint.TryHandleCliArgs(Environment.GetCommandLineArgs().Skip(1).ToArray()))
            {
                Shutdown();
                return;
            }

            // ══════════════════════════════════════════════════════════════
            // STARTUP PHASE 1: Core (fatal if fails — crash report + exit)
            // ══════════════════════════════════════════════════════════════

            Exit += (_, __) =>
            {
                IsShuttingDown = true;
            };
            HasIdentity = PackageHelper.CheckHasIdentity();
            HasDevIdentity = PackageHelper.HasDevIdentity();
            PackageVersion = PackageHelper.GetVersion(HasIdentity);
            PackageName = PackageHelper.GetFamilyName(HasIdentity);

            Settings = new AppSettings();
            _errorReporter = new ErrorReporter();
            UiLanguage.Apply(Settings.UiLanguage);
            CrashHandler.Initialize();

            if (SingleInstanceAppMutex.TakeExclusivity())
            {
                Exit += (_, __) => SingleInstanceAppMutex.ReleaseExclusivity();

                try
                {
                    ContinueStartup();
                    ReleaseUpdates.Start(this);
                }
                catch (Exception ex) when (IsCriticalFontLoadFailure(ex))
                {
                    ErrorReporter.LogWarning(ex);
                    OnCriticalFontLoadFailure();
                }
            }
            else
            {
                Shutdown();
            }
        }

        private void ContinueStartup()
        {
            // ══════════════════════════════════════════════════════════════
            // PHASE 1: Instant Tray Icon (0-500ms)
            // Show tray icon immediately with loading state
            // ══════════════════════════════════════════════════════════════
            ((UI.Themes.Manager)Resources["ThemeManager"]).Load();

            // Start audio device manager initialization in background (non-blocking)
            _deviceManager = WindowsAudioFactory.Create(AudioDeviceKind.Playback);
            CollectionViewModel = new DeviceCollectionViewModel(_deviceManager, Settings);

            // Show tray icon immediately (even before audio is ready)
            _trayIconSource = new TaskbarIconSource(CollectionViewModel, Settings);
            _trayIcon = new ShellNotifyIcon(_trayIconSource);
            _trayIcon.SetTooltip(string.Empty);
            _trayIcon.IsVisible = true; // Tray icon visible NOW
            Exit += (_, __) => _trayIcon.IsVisible = false;

            Trace.WriteLine($"Startup: Tray icon visible at {Duration.TotalMilliseconds:F0}ms");

            // ══════════════════════════════════════════════════════════════
            // PHASE 2: Audio Background Loading (500ms-2s)
            // When audio loads, connect to UI and initialize FlyoutWindow + features
            // ══════════════════════════════════════════════════════════════
            _deviceManager.Loaded += (_, __) =>
            {
                Trace.WriteLine($"Startup: Audio loaded at {Duration.TotalMilliseconds:F0}ms");

                // Connect audio data to tray icon
                CollectionViewModel.TrayPropertyChanged += RefreshTrayTooltipPresentation;
                Settings.AppTooltipsChanged += () => Dispatcher.BeginInvoke((Action)RefreshTrayTooltipPresentation);
                RefreshTrayTooltipPresentation(); // Update tooltip with real data

                // Initialize FlyoutWindow now that audio is ready
                _flyoutViewModel = new FlyoutViewModel(CollectionViewModel, () => _trayIcon.SetFocus(), Settings);
                FlyoutWindow = new BoardWindow(_flyoutViewModel);
                FlyoutWindow.Initialize();

                Trace.WriteLine($"Startup: FlyoutWindow initialized at {Duration.TotalMilliseconds:F0}ms");

                // Complete startup with all remaining features in parallel
                CompleteStartup();
            };
        }

        private void CompleteStartup()
        {
            // ══════════════════════════════════════════════════════════════
            // STARTUP PHASE 3: UI Components (critical for interaction)
            // ══════════════════════════════════════════════════════════════
            _mixerWindow = new WindowHolder(CreateMixerExperience);
            _settingsWindow = new WindowHolder(CreateSettingsExperience);
            if (Environment.GetCommandLineArgs().Contains("--preferences")) Dispatcher.InvokeAsync(ShowPreferences);

            _trayIcon.PrimaryInvoke += (_, type) =>
            {
                // Close media popup before opening flyout to avoid conflicts
                if (_mediaPopup != null && _mediaPopup.IsShowing)
                {
                    _mediaPopup.HidePopup();
                }
                _flyoutViewModel.OpenFlyout(type);
            };
            var chevron = new TrayChevronShortcut(new WindowInteropHelper(FlyoutWindow).Handle, () =>
            {
                _mediaPopupDelayTimer?.Stop();
                if (_mediaPopup?.IsShowing == true) _mediaPopup.HidePopup();
                _flyoutViewModel.ToggleFromChevron();
            }, _flyoutViewModel.DismissOutside);
            _trayIcon.TaskbarChanged += chevron.Refresh;
            MixerOptions.ChevronChanged += chevron.SetEnabled;
            chevron.SetEnabled(MixerOptions.Current.Chevron);
            Exit += (_, __) => chevron.Dispose();

            _trayIcon.SecondaryInvoke += (_, args) =>
            {
                // A pending hover delay would otherwise open the media popup over the menu.
                _mediaPopupDelayTimer?.Stop();
                if (_mediaPopup != null && _mediaPopup.IsShowing)
                {
                    _mediaPopup.HidePopup();
                }
                _trayIcon.ShowContextMenu(GetTrayContextMenuItems(), args.Point);
            };
            _trayIcon.TertiaryInvoke += (_, __) => CollectionViewModel.Default?.ToggleMute.Execute(null);
            _trayIcon.Scrolled += trayIconScrolled;
            // Tray icon is already visible from ContinueStartup

            CollectionViewModel.DefaultChanged += OnDefaultPlaybackDeviceChanged;
            _lastNotifiedDeviceId = CollectionViewModel.Default?.Id;
            _focusLostService = new FocusLostService(CollectionViewModel, Settings);
            _focusLostService.Start();
            Exit += (_, __) => _focusLostService.Stop();

            // The volume tick plays on its own thread; start it (and create its player there)
            // once startup is idle so the first tick of a launch neither stalls nor lags.
            // The file is not opened yet: that would create BetterAudio's audio session.
            Exit += (_, __) => UI.Controls.TickSoundPlayer.Shutdown();
            _ = Dispatcher.InvokeAsync(() =>
            {
                if (Settings.UseVolumeTickSound)
                {
                    UI.Controls.TickSoundPlayer.Prewarm();
                }
            }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);

            Trace.WriteLine($"Startup: UI components ready at {Duration.TotalMilliseconds:F0}ms");

            // ══════════════════════════════════════════════════════════════
            // STARTUP PHASE 4: Parallel Feature Loading (background)
            // Load non-critical features in parallel for maximum performance
            // ══════════════════════════════════════════════════════════════
            Task.Run(() =>
            {
                var tasks = new List<Task>();

                // Task 1: Addons
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        AddonManager.Load(shouldLoadInternalAddons: HasDevIdentity);
                        Dispatcher.BeginInvoke((Action)(() => Exit += (_, __) => AddonManager.Shutdown()));
                        Trace.WriteLine($"Startup: Addons loaded at {Duration.TotalMilliseconds:F0}ms");
                    }
                    catch (Exception ex) { Trace.WriteLine($"Startup: Addons failed to load: {ex.Message}"); }

#if DEBUG
                    try
                    {
                        Dispatcher.BeginInvoke((Action)(() => DebugHelpers.Add()));
                        Trace.WriteLine($"Startup: DebugHelpers loaded at {Duration.TotalMilliseconds:F0}ms");
                    }
                    catch (Exception ex) { Trace.WriteLine($"Startup: DebugHelpers failed: {ex.Message}"); }
#endif
                }));

                // Task 2: Hotkeys
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        Dispatcher.Invoke((Action)(() =>
                        {
                            Settings.FlyoutHotkeyTyped += () => _flyoutViewModel.OpenFlyout(InputType.Keyboard);
                            Settings.MixerHotkeyTyped += () => _flyoutViewModel.OpenFlyout(InputType.Keyboard);
                            Settings.SettingsHotkeyTyped += () => _settingsWindow.OpenOrBringToFront();
                            Settings.AbsoluteVolumeUpHotkeyTyped += AbsoluteVolumeIncrement;
                            Settings.AbsoluteVolumeDownHotkeyTyped += AbsoluteVolumeDecrement;
                            Settings.SwitchDeviceHotkeyTyped += CycleDefaultDevice;
                            Settings.QuickAudioPresetHotkeyTyped += ApplyQuickAudioPreset;
                            Settings.QuickAudioCycleHotkeyTyped += CycleQuickAudioPreset;
                            Settings.RegisterHotkeys();
                            RegisterDeviceHotkeys();
                        }));
                        Trace.WriteLine($"Startup: Hotkeys registered at {Duration.TotalMilliseconds:F0}ms");
                    }
                    catch (Exception ex) { Trace.WriteLine($"Startup: Hotkeys registration failed: {ex.Message}"); }
                }));

                // Task 3: Media popup hover wiring. The window itself is created on the first
                // hover with the feature on, so enabling it later works without a restart.
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        Dispatcher.Invoke((Action)InitializeMediaPopup, System.Windows.Threading.DispatcherPriority.Background);
                        Trace.WriteLine($"Startup: MediaPopup hover wired at {Duration.TotalMilliseconds:F0}ms");
                    }
                    catch (Exception ex) { Trace.WriteLine($"Startup: MediaPopup failed: {ex.Message}"); }
                }));

                // Task 4: Health monitoring
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        HealthMonitor.Start();
                        Trace.WriteLine($"Startup: HealthMonitor started at {Duration.TotalMilliseconds:F0}ms");
                    }
                    catch (Exception ex) { Trace.WriteLine($"Startup: HealthMonitor failed: {ex.Message}"); }
                }));

                // Task 6: CLI pipe server
                tasks.Add(Task.Run(() =>
                {
                    try
                    {
                        Dispatcher.Invoke((Action)(() =>
                        {
                            _cliHandler = new CliHandler(() => CollectionViewModel, () => Settings, () => _deviceManager);
                            _pipeServer = new PipeServer();
                            _pipeServer.CommandReceived += _cliHandler.ProcessCommand;
                            _pipeServer.Start();
                            Exit += (_, __) => _pipeServer?.Dispose();
                        }));
                        Trace.WriteLine($"Startup: PipeServer started at {Duration.TotalMilliseconds:F0}ms");
                    }
                    catch (Exception ex) { Trace.WriteLine($"Startup: PipeServer failed: {ex.Message}"); }
                }));

                // Wait for all parallel tasks to complete
                Task.WhenAll(tasks).ContinueWith(_ =>
                {
                    Trace.WriteLine($"Startup: All background tasks completed at {Duration.TotalMilliseconds:F0}ms");

                    // Display first-run and changelog on UI thread (must be sequential, not parallel)
                    Dispatcher.BeginInvoke((Action)(() =>
                    {
                        Trace.WriteLine($"Startup: Complete in {Duration.TotalMilliseconds:F0}ms");

                    }));
                });
            });
        }

        /// <summary>
        /// Sets up media popup hover behavior. The window and its delay timer are created on
        /// the first hover with the feature enabled.
        /// </summary>
        private void InitializeMediaPopup()
        {
            Settings.MediaPopupSettingsChanged += () =>
            {
                if (!Settings.MediaPopupEnabled)
                {
                    _mediaPopupDelayTimer?.Stop();
                    if (_mediaPopup != null && _mediaPopup.IsShowing)
                    {
                        _mediaPopup.HidePopup();
                    }
                }
            };

            _trayIcon.MouseHoverChanged += (_, isOver) =>
            {
                if (!Settings.MediaPopupEnabled) return;

                if (isOver)
                {
                    if (_mediaPopup == null)
                    {
                        _mediaPopup = new MediaPopupWindow(Settings);
                        _mediaPopup.PopupHidden += (__, ___) => RefreshTrayTooltipPresentation();
                        Trace.WriteLine("MediaPopup: Window created on first hover");
                    }

                    // Lazy-create timer on first hover
                    if (_mediaPopupDelayTimer == null)
                    {
                        _mediaPopupDelayTimer = new System.Windows.Threading.DispatcherTimer
                        {
                            Interval = TimeSpan.FromSeconds(Settings.MediaPopupHoverDelay)
                        };

                        Settings.MediaPopupSettingsChanged += () =>
                        {
                            if (_mediaPopupDelayTimer != null)
                            {
                                _mediaPopupDelayTimer.Interval = TimeSpan.FromSeconds(Settings.MediaPopupHoverDelay);
                            }
                        };

                        _mediaPopupDelayTimer.Tick += (s, e) =>
                        {
                            _mediaPopupDelayTimer.Stop();

                            // Don't show popup if flyout is open - avoid conflicts
                            if (_flyoutViewModel != null && _flyoutViewModel.State != FlyoutViewState.Hidden)
                            {
                                Trace.WriteLine("MediaPopup: Skipping show because flyout is open");
                                return;
                            }

                            var mediaService = DataModel.MediaSessionService.Instance;
                            if (Settings.MediaPopupShowOnlyWhenPlaying && !mediaService.IsMediaPlaying)
                            {
                                return;
                            }

                            if (!Settings.MediaPopupShowOnlyWhenPlaying && !mediaService.HasControllableSession)
                            {
                                return;
                            }

                            _mediaPopup.ShowPopup(_trayIcon.IconBounds);
                            RefreshTrayTooltipPresentation();
                        };

                        Trace.WriteLine("MediaPopup: Timer created on first hover (lazy init)");
                    }

                    // Don't start timer if flyout is open
                    if (_flyoutViewModel != null && _flyoutViewModel.State != FlyoutViewState.Hidden)
                    {
                        return;
                    }

                    if (_mediaPopup.IsShowing)
                    {
                        RefreshTrayTooltipPresentation();
                    }
                    else
                    {
                        _mediaPopupDelayTimer.Start();
                    }
                }
                else
                {
                    _mediaPopupDelayTimer?.Stop();
                    _mediaPopup?.StartHideTimer();
                    RefreshTrayTooltipPresentation();
                }
            };
        }

        private void trayIconScrolled(object _, int wheelDelta)
        {
            if (Settings.UseScrollWheelInTray && (!Settings.UseGlobalMouseWheelHook || _flyoutViewModel.State == FlyoutViewState.Hidden))
            {
                var hWndTray = WindowsTaskbar.GetTrayToolbarWindowHwnd();
                var hWndTooltip = User32.SendMessage(hWndTray, User32.TB_GETTOOLTIPS, IntPtr.Zero, IntPtr.Zero);

                // The tooltip shows szTip captured when it pops. Dismiss it before changing
                // volume, then re-show after the icon text updates so a reversed scroll
                // direction cannot display the stale (pre-change) volume.
                User32.SendMessage(hWndTooltip, User32.TTM_POP, IntPtr.Zero, IntPtr.Zero);
                User32.SendMessage(hWndTooltip, User32.TTM_ACTIVATE, (IntPtr)0, IntPtr.Zero);

                CollectionViewModel.Default?.IncrementVolume(Math.Sign(wheelDelta) * (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ? 1 : MixerOptions.Current.Step));

                _trayIcon?.SetTooltip(CollectionViewModel.GetTrayToolTip());
                User32.SendMessage(hWndTooltip, User32.TTM_ACTIVATE, (IntPtr)1, IntPtr.Zero);
                User32.SendMessage(hWndTooltip, User32.TTM_POPUP, IntPtr.Zero, IntPtr.Zero);
            }
        }

        private bool IsCriticalFontLoadFailure(Exception ex)
        {
            return ex.StackTrace.Contains("MS.Internal.Text.TextInterface.FontFamily.GetFirstMatchingFont") ||
                   ex.StackTrace.Contains("MS.Internal.Text.Line.Format");
        }

        private void OnCriticalFontLoadFailure()
        {
            Trace.WriteLine($"App OnCriticalFontLoadFailure");

            new Thread(() =>
            {
                if (MessageBox.Show(
                    MixerCore.Properties.Resources.CriticalFailureFontLookupHelpText,
                    MixerCore.Properties.Resources.CriticalFailureDialogHeaderText,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error,
                    MessageBoxResult.OK) == MessageBoxResult.OK)
                {
                    Trace.WriteLine($"App OnCriticalFontLoadFailure OK");
                }
                Environment.Exit(0);
            }).Start();

            // Stop execution because callbacks to the UI thread will likely cause another cascading font error.
            new AutoResetEvent(false).WaitOne();
        }

        private IEnumerable<ContextMenuItem> GetTrayContextMenuItems()
        {
            var options=MixerOptions.Current;
            options.Sync(CollectionViewModel);
            var devices=CollectionViewModel.AllDevices.ToArray();
            var current=CollectionViewModel.Default?.Id;
            var quick=options.Selected.Prepend(current).Where(id=>id!=null).Distinct()
                .Select(id=>devices.FirstOrDefault(d=>d.Id==id)).Where(d=>d!=null).Take(3).ToArray();
            string Label(DeviceViewModel dev) {
                var alias=options.Devices[dev.Id].Alias;
                return string.IsNullOrWhiteSpace(alias)?MixerOptions.Short(dev.DisplayName):alias;
            }
            ContextMenuItem Output(DeviceViewModel dev)=>new ContextMenuItem{
                DisplayName=devices.Count(x=>Label(x)==Label(dev))>1?dev.DisplayName:Label(dev),
                Glyph=dev.Id==current?"\uE73E":"\uE767",
                IsChecked=dev.Id==current,
                Command=new RelayCommand(()=>dev.MakeDefaultDevice())
            };
            var ret=quick.Select(Output).ToList();
            var others=devices.Except(quick).OrderBy(Label).Select(Output).ToList();
            if(others.Count>0)ret.Add(new ContextMenuItem{
                DisplayName="Autres sorties",Glyph="\uE712",Children=others
            });
            if(ret.Count==0)ret.Add(new ContextMenuItem{DisplayName="Aucune sortie disponible",IsEnabled=false});

            var hiddenByDevice = CollectionViewModel.AllDevices
                .Where(device => device.HiddenAppsCount > 0)
                .OrderBy(device => device.DisplayName)
                .ToList();

            if (hiddenByDevice.Any())
            {
                var hiddenChildren = hiddenByDevice.Select(device =>
                {
                    var perDeviceEntries = CollectionViewModel.GetHiddenAppsForDevice(device.Id);
                    var perDeviceChildren = perDeviceEntries.Select(entry => new ContextMenuItem
                    {
                        DisplayName = CollectionViewModel.GetHiddenAppLabel(entry),
                        Command = new RelayCommand(() => CollectionViewModel.UnhideAppOnDevice(device.Id, entry.AppId, entry.ExeName)),
                    }).ToList();

                    perDeviceChildren.Add(new ContextMenuSeparator());
                    perDeviceChildren.Add(new ContextMenuItem
                    {
                        DisplayName = MixerCore.Properties.Resources.RestoreHiddenAppsForDeviceAll,
                        Command = new RelayCommand(() => CollectionViewModel.UnhideAllAppsForDevice(device.Id)),
                    });

                    return new ContextMenuItem
                    {
                        DisplayName = string.Format(MixerCore.Properties.Resources.ContextMenuRestoreHiddenAppsForDeviceFormat, device.DisplayName, device.HiddenAppsCount),
                        Children = perDeviceChildren,
                    };
                }).ToList();

                hiddenChildren.Add(new ContextMenuSeparator());
                hiddenChildren.Add(new ContextMenuItem
                {
                    DisplayName = MixerCore.Properties.Resources.ContextMenuRestoreAllHiddenApps,
                    Command = new RelayCommand(() => CollectionViewModel.UnhideAllApps()),
                });

                ret.Add(new ContextMenuSeparator());
                ret.Add(new ContextMenuItem
                {
                    DisplayName = string.Format(MixerCore.Properties.Resources.ContextMenuHiddenAppsTitleFormat, hiddenByDevice.Sum(device => device.HiddenAppsCount)),
                    Glyph = "\xE738",
                    Children = hiddenChildren,
                });
            }

            var hiddenDevicesCount = CollectionViewModel.GetTotalHiddenDevicesCount();
            if (hiddenDevicesCount > 0)
            {
                var hiddenDevices = CollectionViewModel.GetHiddenDevices();
                var hiddenDeviceChildren = hiddenDevices.Select(entry => new ContextMenuItem
                {
                    DisplayName = entry.DisplayName ?? entry.DeviceId,
                    Command = new RelayCommand(() => CollectionViewModel.UnhideDevice(entry.DeviceId)),
                }).ToList();

                hiddenDeviceChildren.Add(new ContextMenuSeparator());
                hiddenDeviceChildren.Add(new ContextMenuItem
                {
                    DisplayName = MixerCore.Properties.Resources.ContextMenuRestoreAllHiddenDevices,
                    Command = new RelayCommand(() => CollectionViewModel.UnhideAllDevices()),
                });

                if (!hiddenByDevice.Any())
                {
                    ret.Add(new ContextMenuSeparator());
                }

                ret.Add(new ContextMenuItem
                {
                    DisplayName = string.Format(MixerCore.Properties.Resources.ContextMenuHiddenDevicesTitleFormat, hiddenDevicesCount),
                    Glyph = "\xE8EA",
                    Children = hiddenDeviceChildren,
                });
            }

            var addonItems = AddonManager.Host.TrayContextMenuItems?.OrderBy(x => x.NotificationAreaContextMenuItems.FirstOrDefault()?.DisplayName).SelectMany(ext => ext.NotificationAreaContextMenuItems);
            if (addonItems != null && addonItems.Any())
            {
                ret.Add(new ContextMenuSeparator());
                ret.AddRange(addonItems);
            }

            ret.AddRange(new List<ContextMenuItem>
                {
                    new ContextMenuSeparator(),
                    new ContextMenuItem { DisplayName = "Mélangeur", Glyph = "\xE9E9", IconData = PhosphorIconData.SlidersHorizontal, IconScale = 1.02, Command = new RelayCommand(() => _flyoutViewModel.OpenFlyout(InputType.Command)) },
                    new ContextMenuItem { DisplayName = "Paramètres", Glyph = "\xE713", IconData = PhosphorIconData.GearSix, IconScale = 0.96, Command = new RelayCommand(_settingsWindow.OpenOrBringToFront) },
                });

            ret.Add(new ContextMenuItem
            {
                        DisplayName = "Outils audio Windows",
                        Glyph = "\xE90F",
                        Children = new List<ContextMenuItem>
                        {
                            new ContextMenuItem { DisplayName = "Ancien mélangeur", Command =  new RelayCommand(LegacyControlPanelHelper.StartLegacyAudioMixer) },
                            new ContextMenuItem { DisplayName = "Lecture", Command = new RelayCommand(() => LegacyControlPanelHelper.Open("playback")) },
                            new ContextMenuItem { DisplayName = "Enregistrement", Command = new RelayCommand(() => LegacyControlPanelHelper.Open("recording")) },
                            new ContextMenuItem { DisplayName = "Sons système", Command = new RelayCommand(() => LegacyControlPanelHelper.Open("sounds")) },
                            new ContextMenuItem { DisplayName = "Paramètres de son", Command = new RelayCommand(() => SettingsPageHelper.Open("sound")) },
                            new ContextMenuItem {
                                DisplayName = "Volume des applications", Command = new RelayCommand(() => SettingsPageHelper.Open("apps-volume")) },
                        },
            });

            ret.Add(new ContextMenuSeparator());
            ret.Add(new ContextMenuItem { DisplayName = "Quitter", Glyph = "\xE7E8", IconData = PhosphorIconData.Power, IconScale = 0.95, Command = new RelayCommand(Shutdown) });
            return ret;
        }

        private Window CreateSettingsExperience()
        {
            return new PreferencesWindow();
        }

        private Window CreateMixerExperience() => new FullWindow { DataContext = new FullWindowViewModel(CollectionViewModel) };

        private void AbsoluteVolumeIncrement()
        {
            foreach (var device in CollectionViewModel.AllDevices.Where(d => !d.IsMuted || d.IsAbsMuted))
            {
                // in any case this device is not abs muted anymore
                device.IsAbsMuted = false;
                device.IncrementVolume(2);
            }
        }

        private void AbsoluteVolumeDecrement()
        {
            foreach (var device in CollectionViewModel.AllDevices.Where(d => !d.IsMuted))
            {
                // if device is not muted but will be muted by 
                bool wasMuted = device.IsMuted;
                // device.IncrementVolume(-2);
                device.Volume -= 2;
                // if device is muted by this absolute down
                // .IsMuted is not already updated
                if (!wasMuted == (device.Volume <= 0))
                {
                    device.IsAbsMuted = true;
                }
            }
        }

        private void CycleDefaultDevice()
        {
            var devices = _deviceManager.Devices;
            if (devices == null || devices.Count < 2) return;

            var current = _deviceManager.Default;
            var list = devices.ToList();
            var idx = current != null ? list.FindIndex(d => d.Id == current.Id) : -1;
            var next = list[(idx + 1) % list.Count];
            _deviceManager.Default = next;
            Trace.WriteLine($"CycleDefaultDevice: switched to '{next.DisplayName}'");

            if (Settings?.ShowDeviceSwitchNotification == true)
            {
                ShowDeviceChangeNotification(next.DisplayName);
            }
        }

        private void RegisterDeviceHotkeys()
        {
            HotkeyManager.Current.KeyPressed += OnDeviceHotkeyPressed;
            if (_deviceManager?.Devices != null)
            {
                foreach (var device in _deviceManager.Devices)
                {
                    var hotkey = Settings.GetDeviceHotkey(device.Id);
                    if (!hotkey.IsEmpty)
                    {
                        HotkeyManager.Current.Register(hotkey);
                    }
                }
            }
        }

        private void OnDeviceHotkeyPressed(Interop.Helpers.HotkeyData hotkey)
        {
            if (_deviceManager?.Devices == null) return;
            foreach (var device in _deviceManager.Devices)
            {
                if (hotkey.Equals(Settings.GetDeviceHotkey(device.Id)))
                {
                    _deviceManager.Default = device;
                    Trace.WriteLine($"DeviceHotkey: switched to '{device.DisplayName}'");

                    if (Settings?.ShowDeviceSwitchNotification == true)
                    {
                        ShowDeviceChangeNotification(device.DisplayName);
                    }
                    return;
                }
            }
        }

        private void OnDefaultPlaybackDeviceChanged(object sender, DeviceViewModel device)
        {
            var newId = device?.Id;
            if (DefaultDeviceChangePolicy.ShouldNotify(_lastNotifiedDeviceId, newId, Settings.NotifyOnDefaultDeviceChange))
            {
                _trayIcon?.ShowNotification(
                    MixerCore.Properties.Resources.DefaultDeviceChangedNotificationTitle,
                    device.DisplayName);
            }

            if (!string.IsNullOrEmpty(newId))
            {
                _lastNotifiedDeviceId = newId;
            }
        }

        public void ShowDeviceChangeNotification(string deviceName)
        {
            if (Settings?.NotifyOnDeviceHotkeyChange == true)
            {
                _trayIcon?.ShowNotification(
                    MixerCore.Properties.Resources.DefaultDeviceChangedNotificationTitle,
                    deviceName);
            }
        }

        private Rect? TryGetTrayIconBounds()
        {
            Rect bounds;
            if (_trayIcon != null && _trayIcon.TryGetIconBounds(out bounds))
            {
                return bounds;
            }

            return null;
        }

        private void ApplyQuickAudioPreset(string nameOrSlug)
        {
            try
            {
                var service = new VolumeProfileService(Settings);
                var profile = service.FindProfile(nameOrSlug);
                if (profile == null || CollectionViewModel == null) return;

                var result = service.ApplyProfile(profile, CollectionViewModel, _deviceManager as IAudioDeviceManagerWindowsAudio);
                ShowQuickAudioConfirmation(profile.Name, result);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"ApplyQuickAudioPreset failed: {ex.Message}");
            }
        }

        // "Next/previous preset" shortcuts: list order, wrapping, from the last applied preset.
        private void CycleQuickAudioPreset(int direction)
        {
            try
            {
                var service = new VolumeProfileService(Settings);
                var profile = service.GetCycleTarget(direction);
                if (profile == null || CollectionViewModel == null) return;

                var result = service.ApplyProfile(profile, CollectionViewModel, _deviceManager as IAudioDeviceManagerWindowsAudio);
                ShowQuickAudioConfirmation(profile.Name, result);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"CycleQuickAudioPreset failed: {ex.Message}");
            }
        }
    }
}



