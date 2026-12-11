using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Reflection;

namespace GameTimer
{
    public class GameProcessItem
    {
        public string ProcessName { get; set; } = string.Empty;
        public string WindowTitle { get; set; } = string.Empty;
        public string DisplayName => $"{WindowTitle} ({ProcessName}.exe)";
    }

    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private bool _isRunning = false;
        private bool _hasInitialWarned = false;
        private int _lastMinuteWarning = -1;
        private DateTime _targetEndTime;
        private DateTime _targetWarnTime;
        private int _warnMinutes;
        private string _selectedProcessName = "AUTO";
        private bool _isAutoDetectMode = false;
        private bool _isShuttingDown = false;

        // Common non-game background apps to ignore during auto-detection
        private static readonly HashSet<string> IgnoredProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "explorer", "chrome", "msedge", "firefox", "brave", "opera",
            "discord", "spotify", "steam", "battle.net", "epicgameslauncher",
            "devenv", "code", "notepad", "taskmgr", "applicationframehost",
            "systemsettings", "textinputhost", "shellexperiencehost"
        };

        private readonly HashSet<int> _targetProcessIds = new();
        private readonly HashSet<int> _announcedWarningMinutes = new();
        private DateTime _lastProcessPollUtc = DateTime.MinValue;

        private static readonly SolidColorBrush GrayBrush = CreateFrozenBrush("#E5E7EB");
        private static readonly SolidColorBrush DarkGrayBrush = CreateFrozenBrush("#374151");
        private static readonly SolidColorBrush RedBrush = CreateFrozenBrush("#DC2626");
        private static readonly SolidColorBrush PaleRedBrush = CreateFrozenBrush("#FEE2E2");
        private static readonly SolidColorBrush AmberBrush = CreateFrozenBrush("#D97706");
        private static readonly SolidColorBrush PaleAmberBrush = CreateFrozenBrush("#FEF3C7");
        private static readonly SolidColorBrush BlueBrush = CreateFrozenBrush("#2563EB");
        private static readonly SolidColorBrush GreenBrush = CreateFrozenBrush("#10B981");
        private static readonly SolidColorBrush StopBrush = CreateFrozenBrush("#EF4444");

        private static SolidColorBrush CreateFrozenBrush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        public MainWindow()
        {
            InitializeComponent();
            InitializeVersionDisplay();
            InitializeTimeDropdowns();

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += Timer_Tick;

            LoadRunningProcesses();
        }

        private void InitializeVersionDisplay()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            string version = assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion
                ?.Split('+')[0]
                .Trim()
                ?? "1.0.0";

            if (string.IsNullOrWhiteSpace(version))
            {
                version = "1.0.0";
            }

            Title = $"Game Curfew Timer v{version}";
            LblVersion.Text = $"Version: v{version}";
        }

        private void InitializeTimeDropdowns()
        {
            CmbHour.SelectionChanged += CmbHour_SelectionChanged;

            // Populate warning options (in minutes)
            int[] warnOptions = { 5, 10, 15, 20, 30, 45, 60 };
            foreach (int mins in warnOptions)
            {
                CmbWarnMinutes.Items.Add($"{mins} min");
            }
            CmbWarnMinutes.SelectedItem = "15 min";

            RefreshAvailableEndTimes(DateTime.Now);
        }

        private void RefreshAvailableEndTimes(DateTime now, bool preserveSelection = true)
        {
            string? selectedHour = preserveSelection ? CmbHour.SelectedItem?.ToString() : null;
            string? selectedMinute = preserveSelection ? CmbMinute.SelectedItem?.ToString() : null;

            _availableEndTimes.Clear();

            DateTime earliest = now;
            earliest = earliest.AddSeconds(-earliest.Second).AddMilliseconds(-earliest.Millisecond);
            earliest = earliest.AddMinutes(5 - (earliest.Minute % 5));

            if (earliest <= now)
            {
                earliest = earliest.AddMinutes(5);
            }

            DateTime latest = now.Add(MaximumSessionDuration);

            for (DateTime candidate = earliest; candidate <= latest; candidate = candidate.AddMinutes(5))
            {
                _availableEndTimes.Add(candidate);
            }

            CmbHour.SelectionChanged -= CmbHour_SelectionChanged;
            CmbHour.Items.Clear();

            foreach (var hour in _availableEndTimes
                         .Select(time => time.Hour)
                         .Distinct())
            {
                CmbHour.Items.Add(hour.ToString("D2"));
            }

            CmbHour.SelectionChanged += CmbHour_SelectionChanged;

            if (CmbHour.Items.Contains(selectedHour))
            {
                CmbHour.SelectedItem = selectedHour;
            }
            else
            {
                CmbHour.SelectedIndex = 0;
            }

            RefreshAvailableMinutes(selectedMinute);
        }

        private void CmbHour_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            RefreshAvailableMinutes();
        }

        private void RefreshAvailableMinutes(string? preferredMinute = null)
        {
            CmbMinute.Items.Clear();

            if (!int.TryParse(CmbHour.SelectedItem?.ToString(), out int selectedHour))
                return;

            foreach (var minute in _availableEndTimes
                         .Where(time => time.Hour == selectedHour)
                         .Select(time => time.Minute)
                         .Distinct()
                         .OrderBy(minute => minute))
            {
                CmbMinute.Items.Add(minute.ToString("D2"));
            }

            if (CmbMinute.Items.Contains(preferredMinute))
            {
                CmbMinute.SelectedItem = preferredMinute;
            }
            else
            {
                CmbMinute.SelectedIndex = 0;
            }
        }

        private void LoadRunningProcesses(string? preferredProcess = null)
        {
            string currentProcessName = Process.GetCurrentProcess().ProcessName;
            var items = new Dictionary<string, GameProcessItem>(StringComparer.OrdinalIgnoreCase);

            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(process.MainWindowTitle) &&
                        !process.ProcessName.Equals(currentProcessName, StringComparison.OrdinalIgnoreCase) &&
                        !items.ContainsKey(process.ProcessName))
                    {
                        items.Add(process.ProcessName, new GameProcessItem
                        {
                            ProcessName = process.ProcessName,
                            WindowTitle = process.MainWindowTitle
                        });
                    }
                }
                catch
                {
                    // Process may exit while its snapshot is being inspected.
                }
                finally
                {
                    process.Dispose();
                }
            }

            var processItems = items.Values
                .OrderBy(item => item.WindowTitle)
                .ToList();

            if (!processItems.Any(i => i.ProcessName.Equals("Wow", StringComparison.OrdinalIgnoreCase)))
            {
                processItems.Insert(0, new GameProcessItem
                {
                    ProcessName = "Wow",
                    WindowTitle = "World of Warcraft (Not Running)"
                });
            }

            processItems.Insert(0, new GameProcessItem
            {
                ProcessName = "AUTO",
                WindowTitle = "Auto-Detect Game (Even if started later)"
            });

            CmbProcesses.ItemsSource = processItems;

            var target = processItems.FirstOrDefault(i => i.ProcessName.Equals(preferredProcess ?? "AUTO", StringComparison.OrdinalIgnoreCase))
                         ?? processItems.First();

            CmbProcesses.SelectedItem = target;
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            string? currentSelection = (CmbProcesses.SelectedItem as GameProcessItem)?.ProcessName;
            LoadRunningProcesses(currentSelection);
            LblStatus.Text = "Status: Process list refreshed.";
        }

        private void BtnDetect_Click(object sender, RoutedEventArgs e)
        {
            string currentProcessName = Process.GetCurrentProcess().ProcessName;
            Process? candidate = null;

            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(process.MainWindowTitle) &&
                        !process.ProcessName.Equals(currentProcessName, StringComparison.OrdinalIgnoreCase) &&
                        !IgnoredProcesses.Contains(process.ProcessName) &&
                        (candidate == null || process.WorkingSet64 > candidate.WorkingSet64))
                    {
                        candidate?.Dispose();
                        candidate = process;
                    }
                    else
                    {
                        process.Dispose();
                    }
                }
                catch
                {
                    process.Dispose();
                }
            }

            if (candidate != null)
            {
                try
                {
                    LoadRunningProcesses(candidate.ProcessName);
                    LblStatus.Foreground = GreenBrush;
                    LblStatus.Text = $"Detected: {candidate.MainWindowTitle} ({candidate.ProcessName}.exe)";
                }
                finally
                {
                    candidate.Dispose();
                }
            }
            else
            {
                LoadRunningProcesses();
                MessageBox.Show("No active game window could be automatically detected. Please select your game from the dropdown list.",
                                "No Game Found", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BtnToggle_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRunning)
            {
                if (CmbProcesses.SelectedItem is not GameProcessItem selectedGame)
                {
                    MessageBox.Show("Please select a target game from the dropdown.", "No Target Selected", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string? originallySelectedHour = CmbHour.SelectedItem?.ToString();
                string? originallySelectedMinute = CmbMinute.SelectedItem?.ToString();
                string warnText = CmbWarnMinutes.SelectedItem?.ToString() ?? "15 min";
                _warnMinutes = int.Parse(warnText.Split(' ')[0]);

                DateTime now = DateTime.Now;
                RefreshAvailableEndTimes(now);

                int.TryParse(originallySelectedHour, out int originalHour);
                int.TryParse(originallySelectedMinute, out int originalMinute);

                _targetEndTime = _availableEndTimes.FirstOrDefault(time =>
                    time.Hour == originalHour && time.Minute == originalMinute);

                if (_targetEndTime == default)
                {
                    ShowWarningWindow(
                        "Session Time Limit",
                        "A game session can be no longer than 2 hours 30 minutes. The end time dropdown has been updated; please choose a valid time.",
                        false,
                        12);
                    return;
                }

                TimeSpan selectedDuration = _targetEndTime - now;
                if (selectedDuration <= TimeSpan.Zero || selectedDuration > MaximumSessionDuration)
                {
                    ShowWarningWindow(
                        "Session Time Limit",
                        "A game session can be no longer than 2 hours 30 minutes. The timer was limited to 2 hours 30 minutes and the dropdowns were updated.",
                        false,
                        12);
                    RefreshAvailableEndTimes(now);
                    return;
                }

                if (selectedGame.ProcessName == "AUTO")
                {
                    _isAutoDetectMode = true;
                    _selectedProcessName = string.Empty;
                }
                else
                {
                    _isAutoDetectMode = false;
                    _selectedProcessName = selectedGame.ProcessName;
                }

                _targetProcessIds.Clear();
                _announcedWarningMinutes.Clear();
                _lastProcessPollUtc = DateTime.MinValue;

                if (!_isAutoDetectMode)
                {
                    RefreshTargetProcessIds();
                }

                _targetWarnTime = _targetEndTime.AddMinutes(-_warnMinutes);
                _hasInitialWarned = false;
                _lastMinuteWarning = -1;
                _isRunning = true;

                // Lock UI controls
                CmbProcesses.IsEnabled = false;
                BtnRefresh.IsEnabled = false;
                BtnDetect.IsEnabled = false;
                CmbHour.IsEnabled = false;
                CmbMinute.IsEnabled = false;
                CmbWarnMinutes.IsEnabled = false;

                BtnToggle.Content = "Stop Timer";
                BtnToggle.Background = StopBrush;
                LblStatus.Foreground = BlueBrush;
                LblStatus.Text = $"Tracking '{_selectedProcessName}.exe' | End: {_targetEndTime:HH:mm}";

                UpdateCountdownDisplay(_targetEndTime - now);
                UpdateProcessSessionTime();
                _timer.Start();
            }
            else
            {
                ResetUI("Status: Stopped");
            }
        }

        private void TryAutoDetectRunningGame()
        {
            if (!_isAutoDetectMode || !string.IsNullOrEmpty(_selectedProcessName))
                return;

            string currentProcessName = Process.GetCurrentProcess().ProcessName;

            Process? candidate = null;
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(process.MainWindowTitle) ||
                        process.ProcessName.Equals(currentProcessName, StringComparison.OrdinalIgnoreCase) ||
                        IgnoredProcesses.Contains(process.ProcessName) ||
                        process.WorkingSet64 <= 150 * 1024 * 1024)
                    {
                        process.Dispose();
                        continue;
                    }

                    if (candidate == null || process.WorkingSet64 > candidate.WorkingSet64)
                    {
                        candidate?.Dispose();
                        candidate = process;
                    }
                    else
                    {
                        process.Dispose();
                    }
                }
                catch
                {
                    process.Dispose();
                }
            }

            if (candidate != null)
            {
                try
                {
                    _targetProcessIds.Clear();
                    _targetProcessIds.Add(candidate.Id);
                    _selectedProcessName = candidate.ProcessName;
                    LblStatus.Text = $"Locked onto '{_selectedProcessName}.exe' | End: {_targetEndTime:HH:mm}";
                }
                finally
                {
                    candidate.Dispose();
                }
            }
        }

        private void RefreshTargetProcessIds()
        {
            _targetProcessIds.Clear();
            if (string.IsNullOrWhiteSpace(_selectedProcessName))
                return;

            foreach (Process process in Process.GetProcessesByName(_selectedProcessName))
            {
                try
                {
                    _targetProcessIds.Add(process.Id);
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            DateTime utcNow = DateTime.UtcNow;
            if (utcNow - _lastProcessPollUtc >= TimeSpan.FromSeconds(5))
            {
                _lastProcessPollUtc = utcNow;
                TryAutoDetectRunningGame();
                if (!_isAutoDetectMode)
                {
                    RefreshTargetProcessIds();
                }
            }

            DateTime now = DateTime.Now;
            TimeSpan remaining = _targetEndTime - now;

            // 1. Check if time is up
            if (remaining <= TimeSpan.Zero)
            {
                _timer.Stop();
                if (!_isAutoDetectMode)
                {
                    RefreshTargetProcessIds();
                }

                LblCountdown.Text = "00:00:00";
                LblStatus.Text = $"Closing '{_selectedProcessName}.exe' gracefully...";
                await CloseTargetProcessGracefullyAsync();
                ResetUI($"Status: '{_selectedProcessName}.exe' closed. Good night!");
                return;
            }

            // Update big countdown display
            UpdateCountdownDisplay(remaining);
            UpdateProcessSessionTime();

            // 2. Initial configured warning
            if (!_hasInitialWarned && now >= _targetWarnTime)
            {
                _hasInitialWarned = true;
                int minsLeft = (int)Math.Ceiling(remaining.TotalMinutes);
                TriggerWarningAlert(
                    $"{minsLeft} minute(s) remaining until curfew ({_targetEndTime:HH:mm})!\nFinish your quest or dungeon and prepare to log out.",
                    isUrgent: false
                );
            }

            if (remaining.TotalMinutes <= 5.0)
            {
                int currentMinuteCeiling = (int)Math.Ceiling(remaining.TotalMinutes);

                if (currentMinuteCeiling >= 1 &&
                    _announcedWarningMinutes.Add(currentMinuteCeiling) &&
                    !(currentMinuteCeiling == 5 && _warnMinutes == 5 && _hasInitialWarned))
                {
                    _lastMinuteWarning = currentMinuteCeiling;
                    TriggerWarningAlert(
                        $"FINAL COUNTDOWN: Less than {currentMinuteCeiling} minute(s) left!\nSave your progress or log out now.",
                        isUrgent: true
                    );
                }
            }
        }

        private void UpdateCountdownDisplay(TimeSpan remaining)
        {
            LblCountdown.Text = remaining.ToString(@"hh\:mm\:ss");

            if (remaining.TotalMinutes <= 5.0)
            {
                if (WindowState == WindowState.Minimized)
                {
                    WindowState = WindowState.Normal;
                }

                Activate();

                CountdownBorder.Background = PaleRedBrush;
                LblCountdown.Foreground = RedBrush;
                LblStatus.Foreground = RedBrush;
                LblStatus.Text = $"FINAL 5 MINUTES! Closing '{_selectedProcessName}.exe' at {_targetEndTime:HH:mm}!";
            }
            else if (DateTime.Now >= _targetWarnTime)
            {
                CountdownBorder.Background = PaleAmberBrush;
                LblCountdown.Foreground = AmberBrush;
            }
            else
            {
                CountdownBorder.Background = GrayBrush;
                LblCountdown.Foreground = DarkGrayBrush;
            }
        }

        private void UpdateProcessSessionTime()
        {
            if (string.IsNullOrEmpty(_selectedProcessName))
            {
                LblSessionTime.Text = "Game Session: Waiting for game...";
                return;
            }

            foreach (int processId in _targetProcessIds)
            {
                try
                {
                    using Process process = Process.GetProcessById(processId);
                    TimeSpan uptime = DateTime.Now - process.StartTime;
                    if (uptime < TimeSpan.Zero) uptime = TimeSpan.Zero;
                    LblSessionTime.Text = $"Game Session: {uptime:hh\\:mm\\:ss}";
                    return;
                }
                catch (ArgumentException)
                {
                    // Process exited and the cache will be refreshed on the next poll.
                }
                catch
                {
                    LblSessionTime.Text = "Game Session: Active (protected)";
                    return;
                }
            }

            LblSessionTime.Text = "Game Session: Not running";
        }

        private void TriggerWarningAlert(string message, bool isUrgent)
        {
            if (_targetProcessIds.Count == 0)
                return;

            SystemSounds.Exclamation.Play();

            if (isUrgent)
            {
                SystemSounds.Hand.Play();
            }

            ShowWarningWindow("Game Time Limit Warning", message, isUrgent, isUrgent ? 8 : 12);
        }

        private void ShowWarningWindow(string title, string message, bool isUrgent, int autoCloseSeconds)
        {
            if (_warningWindow == null)
            {
                _warningWindow = new WarningWindow(this);
                _warningWindow.Closed += (_, _) =>
                {
                    _warningWindow = null;
                };
            }

            _warningWindow.ShowWarning(title, message, isUrgent, autoCloseSeconds);
        }

        private async Task CloseTargetProcessGracefullyAsync()
        {
            if (_targetProcessIds.Count == 0)
                return;

            var processIds = _targetProcessIds.ToArray();

            foreach (int processId in processIds)
            {
                try
                {
                    using Process process = Process.GetProcessById(processId);
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        process.CloseMainWindow();
                    }
                }
                catch (ArgumentException)
                {
                    // Process already exited.
                }
                catch
                {
                    // Fall through to the bounded kill pass.
                }
            }

            for (int i = 0; i < 8; i++)
            {
                await Task.Delay(1000);

                bool anyRunning = false;
                foreach (int processId in processIds)
                {
                    try
                    {
                        using Process process = Process.GetProcessById(processId);
                        if (!process.HasExited)
                        {
                            anyRunning = true;
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process already exited.
                    }
                }

                if (!anyRunning)
                    return;
            }

            foreach (int processId in processIds)
            {
                try
                {
                    using Process process = Process.GetProcessById(processId);
                    if (!process.HasExited)
                    {
                        process.Kill();
                    }
                }
                catch (ArgumentException)
                {
                    // Process already exited.
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to close {_selectedProcessName}: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ResetUI(string statusText)
        {
            _timer.Stop();
            _warningWindow?.Close();
            _warningWindow = null;
            _isRunning = false;
            _isAutoDetectMode = false;
            _selectedProcessName = string.Empty;
            _targetProcessIds.Clear();
            _announcedWarningMinutes.Clear();
            _hasInitialWarned = false;
            _lastMinuteWarning = -1;
            _lastProcessPollUtc = DateTime.MinValue;
            _isShuttingDown = false;

            CmbProcesses.IsEnabled = true;
            BtnRefresh.IsEnabled = true;
            BtnDetect.IsEnabled = true;
            CmbHour.IsEnabled = true;
            CmbMinute.IsEnabled = true;
            CmbWarnMinutes.IsEnabled = true;

            RefreshAvailableEndTimes(DateTime.Now);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            _warningWindow?.Close();

            if (_isShuttingDown)
            {
                base.OnClosing(e);
                return;
            }

            if (_isRunning)
            {
                e.Cancel = true;

                string targetDescription = string.IsNullOrWhiteSpace(_selectedProcessName)
                    ? "the selected game"
                    : $"'{_selectedProcessName}.exe'";

                MessageBoxResult result = MessageBox.Show(
                    $"Closing GameTimer will also hard-close {targetDescription} immediately.\n\nDo you want to close the timer and the game?",
                    "Close GameTimer",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No,
                    MessageBoxOptions.DefaultDesktopOnly);

                if (result != MessageBoxResult.Yes)
                    return;

                _isShuttingDown = true;
                _timer.Stop();

                if (!_isAutoDetectMode)
                {
                    RefreshTargetProcessIds();
                }
                else if (!string.IsNullOrWhiteSpace(_selectedProcessName))
                {
                    RefreshTargetProcessIds();
                }

                CloseTargetProcessHard();
                Application.Current.Shutdown();
                base.OnClosing(e);
                return;
            }

            base.OnClosing(e);
        }

        private void CloseTargetProcessHard()
        {
            HashSet<int> processIds = new(_targetProcessIds);

            if (!string.IsNullOrWhiteSpace(_selectedProcessName))
            {
                foreach (Process process in Process.GetProcessesByName(_selectedProcessName))
                {
                    try
                    {
                        processIds.Add(process.Id);
                    }
                    finally
                    {
                        process.Dispose();
                    }
                }
            }

            foreach (int processId in processIds)
            {
                try
                {
                    using Process process = Process.GetProcessById(processId);
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch (ArgumentException)
                {
                    // Process already exited.
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Failed to hard-close {_selectedProcessName}: {ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private static readonly TimeSpan MaximumSessionDuration = TimeSpan.FromMinutes(150);
        private readonly List<DateTime> _availableEndTimes = new();
        private WarningWindow? _warningWindow;
    }
}
