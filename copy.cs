using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace ActivityAlertStarter
{
    internal enum AlertPosition
    {
        TopLeft = 1,
        TopCenter = 2,
        TopRight = 3,
        MiddleLeft = 4,
        MiddleCenter = 5,
        MiddleRight = 6,
        BottomLeft = 7,
        BottomCenter = 8,
        BottomRight = 9
    }

    internal static class AlertPositioning
    {
        public static Point GetLocation(Rectangle workingArea, Size popupSize, AlertPosition position)
        {
            int left = workingArea.Left + 12;
            int centerX = workingArea.Left + ((workingArea.Width - popupSize.Width) / 2);
            int right = workingArea.Right - popupSize.Width - 12;

            int top = workingArea.Top + 12;
            int middleY = workingArea.Top + ((workingArea.Height - popupSize.Height) / 2);
            int bottom = workingArea.Bottom - popupSize.Height - 12;

            return position switch
            {
                AlertPosition.TopLeft => new Point(left, top),
                AlertPosition.TopCenter => new Point(centerX, top),
                AlertPosition.TopRight => new Point(right, top),
                AlertPosition.MiddleLeft => new Point(left, middleY),
                AlertPosition.MiddleCenter => new Point(centerX, middleY),
                AlertPosition.MiddleRight => new Point(right, middleY),
                AlertPosition.BottomLeft => new Point(left, bottom),
                AlertPosition.BottomCenter => new Point(centerX, bottom),
                _ => new Point(right, bottom)
            };
        }
    }

    internal static class ScreenSelectionHelper
    {
        public static List<string> GetDefaultSelection()
        {
            Screen[] screens = Screen.AllScreens;
            var selected = new List<string>();
            if (screens.Length == 0)
                return selected;

            selected.Add(screens[GetPrimaryScreenIndex(screens)].DeviceName);
            return selected;
        }

        public static List<string> NormalizeSelection(IReadOnlyList<string> preferredDeviceNames)
        {
            Screen[] screens = Screen.AllScreens;
            var normalized = new List<string>();
            if (screens.Length == 0)
                return normalized;

            for (int i = 0; i < preferredDeviceNames.Count; i++)
            {
                string wanted = preferredDeviceNames[i];
                for (int j = 0; j < screens.Length; j++)
                {
                    string deviceName = screens[j].DeviceName;
                    if (string.Equals(wanted, deviceName, StringComparison.OrdinalIgnoreCase) &&
                        !ContainsDevice(normalized, deviceName))
                    {
                        normalized.Add(deviceName);
                    }
                }
            }

            if (normalized.Count == 0)
                normalized.Add(screens[GetPrimaryScreenIndex(screens)].DeviceName);

            return normalized;
        }

        public static Rectangle GetWorkingArea(string? preferredDeviceName)
        {
            Screen[] screens = Screen.AllScreens;
            if (screens.Length == 0)
                return new Rectangle(0, 0, 1280, 720);

            if (!string.IsNullOrWhiteSpace(preferredDeviceName))
            {
                for (int i = 0; i < screens.Length; i++)
                {
                    if (string.Equals(screens[i].DeviceName, preferredDeviceName, StringComparison.OrdinalIgnoreCase))
                        return screens[i].WorkingArea;
                }
            }

            return screens[GetPrimaryScreenIndex(screens)].WorkingArea;
        }

        private static bool ContainsDevice(IReadOnlyList<string> names, string deviceName)
        {
            for (int i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], deviceName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static int GetPrimaryScreenIndex(Screen[] screens)
        {
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i].Primary)
                    return i;
            }

            return 0;
        }
    }

    internal static class AlertTheme
    {
        public static readonly Color Red = Color.FromArgb(220, 50, 47);
        public static readonly Color Yellow = Color.FromArgb(255, 214, 10);
        public static readonly Color Green = Color.FromArgb(0, 160, 60);

        public static Color GetProgressColor(double completionRatio)
        {
            if (completionRatio >= 1.0)
                return Green;
            if (completionRatio < 0.4)
                return Red;
            return Yellow;
        }

        public static Color GetForegroundColor(Color background)
        {
            return background == Yellow ? Color.Black : Color.White;
        }
    }

    internal sealed class PersistedActivityState
    {
        public string LastActivityName { get; set; } = "Actividad";
        public int ReminderEveryMinutes { get; set; } = 30;
        public int AlertFontSize { get; set; } = 24;
        public AlertPosition AlertPosition { get; set; } = AlertPosition.BottomRight;
        public bool CloseOnClick { get; set; } = true;
        public bool CloseOnTimeout { get; set; } = true;
        public int TimeoutSeconds { get; set; } = 5;
        public List<string> SelectedScreenDeviceNames { get; set; } = new();
    }

    internal static class ActivityStateStore
    {
        private const string FileName = "ActivityAlertState.json";
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
        public static string? LastResolvedPath { get; private set; }

        public static PersistedActivityState Load()
        {
            List<string> paths = GetCandidatePaths();
            for (int i = 0; i < paths.Count; i++)
            {
                if (!File.Exists(paths[i]))
                    continue;

                try
                {
                    string json = File.ReadAllText(paths[i]);
                    PersistedActivityState? state = JsonSerializer.Deserialize<PersistedActivityState>(json);
                    if (state is not null)
                    {
                        LastResolvedPath = paths[i];
                        return state;
                    }
                }
                catch
                {
                    // Si falla, prueba la siguiente ruta.
                }
            }

            return new PersistedActivityState();
        }

        public static void Save(PersistedActivityState state)
        {
            string json = JsonSerializer.Serialize(state, JsonOptions);
            List<string> paths = GetCandidatePaths();

            for (int i = 0; i < paths.Count; i++)
            {
                try
                {
                    string? dir = Path.GetDirectoryName(paths[i]);
                    if (!string.IsNullOrWhiteSpace(dir))
                        Directory.CreateDirectory(dir);

                    File.WriteAllText(paths[i], json);
                    LastResolvedPath = paths[i];
                    return;
                }
                catch
                {
                    // Intenta siguiente ruta.
                }
            }

            throw new IOException("No fue posible guardar el estado de ActivityAlert.");
        }

        private static List<string> GetCandidatePaths()
        {
            var candidates = new List<string>
            {
                Path.Combine(@"C:\", FileName),
                Path.Combine(AppContext.BaseDirectory, FileName)
            };

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(localAppData))
                candidates.Add(Path.Combine(localAppData, "ActivityAlert", FileName));

            if (Debugger.IsAttached)
                candidates.Insert(0, Path.Combine(Environment.CurrentDirectory, FileName));

            return candidates;
        }
    }

    internal sealed class ActivityReminderEventArgs : EventArgs
    {
        public string ActivityName { get; }
        public TimeSpan Elapsed { get; }
        public int IntervalMinutes { get; }

        public ActivityReminderEventArgs(string activityName, TimeSpan elapsed, int intervalMinutes)
        {
            ActivityName = activityName;
            Elapsed = elapsed;
            IntervalMinutes = intervalMinutes;
        }
    }

    internal sealed class ActivityTrackerEngine : IDisposable
    {
        private readonly Stopwatch _runningStopwatch = new();
        private readonly System.Windows.Forms.Timer _heartbeat = new() { Interval = 1000 };
        private TimeSpan _elapsedBeforeRun;
        private long _lastReminderBucket = -1;
        private bool _disposed;

        public string ActivityName { get; private set; } = "Actividad";
        public int ReminderEveryMinutes { get; private set; } = 30;
        public bool IsRunning => _runningStopwatch.IsRunning;

        public event EventHandler<ActivityReminderEventArgs>? ReminderDue;

        public ActivityTrackerEngine()
        {
            _heartbeat.Tick += (_, _) => CheckReminder();
        }

        public void StartNew(string activityName, int reminderEveryMinutes)
        {
            ActivityName = string.IsNullOrWhiteSpace(activityName) ? "Actividad" : activityName.Trim();
            ReminderEveryMinutes = Math.Clamp(reminderEveryMinutes, 1, 720);
            _elapsedBeforeRun = TimeSpan.Zero;
            _lastReminderBucket = -1;
            _runningStopwatch.Reset();
            _runningStopwatch.Start();
            _heartbeat.Start();
        }

        public void Pause()
        {
            if (!_runningStopwatch.IsRunning)
                return;

            _elapsedBeforeRun += _runningStopwatch.Elapsed;
            _runningStopwatch.Reset();
            _heartbeat.Stop();
        }

        public void Resume()
        {
            if (_runningStopwatch.IsRunning)
                return;

            _runningStopwatch.Start();
            _heartbeat.Start();
        }

        public void StopAndReset()
        {
            _runningStopwatch.Reset();
            _heartbeat.Stop();
            _elapsedBeforeRun = TimeSpan.Zero;
            _lastReminderBucket = -1;
        }

        public TimeSpan GetElapsed()
        {
            return _elapsedBeforeRun + _runningStopwatch.Elapsed;
        }

        public static string BuildAlertText(string activityName, TimeSpan elapsed)
        {
            int hours = (int)Math.Floor(elapsed.TotalHours);
            return $"{activityName} - {hours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
        }

        private void CheckReminder()
        {
            if (!_runningStopwatch.IsRunning)
                return;

            TimeSpan elapsed = GetElapsed();
            if (elapsed.TotalMinutes < ReminderEveryMinutes)
                return;

            long bucket = (long)(elapsed.TotalMinutes / ReminderEveryMinutes);
            if (bucket <= _lastReminderBucket)
                return;

            _lastReminderBucket = bucket;
            ReminderDue?.Invoke(this, new ActivityReminderEventArgs(ActivityName, elapsed, ReminderEveryMinutes));
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _heartbeat.Stop();
            _heartbeat.Dispose();
            _runningStopwatch.Stop();
            GC.SuppressFinalize(this);
        }
    }

    internal sealed class ActivityReminderPopup : Form
    {
        private static readonly Dictionary<string, ActivityReminderPopup> CurrentByScreen = new(StringComparer.OrdinalIgnoreCase);

        private readonly string _screenDeviceName;
        private readonly System.Windows.Forms.Timer _closeTimer = new();
        private readonly Font _titleFont;
        private readonly Font _timeFont;
        private readonly EventHandler _closeClickHandler;
        private readonly MouseEventHandler _closeMouseUpHandler;
        private bool _allowClickToClose;
        private string _titleText = "Recordatorio";
        private string _timeText = "00:00:00";
        private AlertPosition _position;

        private ActivityReminderPopup(
            string titleText,
            string timeText,
            int fontSize,
            AlertPosition position,
            bool allowClickToClose,
            int? timeoutSeconds,
            string screenDeviceName,
            Color backgroundColor,
            Color textColor)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            Opacity = 0.97;

            _screenDeviceName = screenDeviceName;
            _position = position;
            _titleText = titleText;
            _timeText = timeText;
            _titleFont = new Font("Consolas", Math.Max(12, fontSize * 0.6f), FontStyle.Bold, GraphicsUnit.Pixel);
            _timeFont = new Font("Consolas", Math.Max(16, fontSize), FontStyle.Bold, GraphicsUnit.Pixel);
            BackColor = backgroundColor;
            ForeColor = textColor;

            _closeClickHandler = (_, _) => Close();
            _closeMouseUpHandler = (_, _) => Close();

            _closeTimer.Tick += (_, _) =>
            {
                _closeTimer.Stop();
                Close();
            };

            ApplyClickCloseRule(allowClickToClose);
            ApplyTimeoutRule(timeoutSeconds);
            ResizeAndPosition();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;

            var top = new Rectangle(10, 10, Width - 20, 24);
            var mid = new Rectangle(10, 40, Width - 20, Height - 50);

            using var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            using var brush = new SolidBrush(ForeColor);
            e.Graphics.DrawString(_titleText, _titleFont, brush, top, sf);
            e.Graphics.DrawString(_timeText, _timeFont, brush, mid, sf);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _closeTimer.Stop();
            _closeTimer.Dispose();
            _titleFont.Dispose();
            _timeFont.Dispose();
            CurrentByScreen.Remove(_screenDeviceName);
            base.OnFormClosed(e);
        }

        public static void ShowOrUpdate(
            string titleText,
            string timeText,
            int fontSize,
            AlertPosition position,
            bool allowClickToClose,
            int? timeoutSeconds,
            IReadOnlyList<string> targetScreens,
            Color backgroundColor,
            Color textColor)
        {
            List<string> screens = ScreenSelectionHelper.NormalizeSelection(targetScreens);
            for (int i = 0; i < screens.Count; i++)
            {
                string screen = screens[i];
                if (CurrentByScreen.TryGetValue(screen, out ActivityReminderPopup? popup) && !popup.IsDisposed)
                {
                    popup._titleText = titleText;
                    popup._timeText = timeText;
                    popup._position = position;
                    popup.BackColor = backgroundColor;
                    popup.ForeColor = textColor;
                    popup.ApplyClickCloseRule(allowClickToClose);
                    popup.ApplyTimeoutRule(timeoutSeconds);
                    popup.ResizeAndPosition();
                    popup.BringToFront();
                }
                else
                {
                    popup = new ActivityReminderPopup(
                        titleText, timeText, fontSize, position, allowClickToClose, timeoutSeconds,
                        screen, backgroundColor, textColor);
                    CurrentByScreen[screen] = popup;
                    popup.Show();
                }
            }
        }

        public static void CloseIfOpen()
        {
            var snapshot = new List<ActivityReminderPopup>(CurrentByScreen.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!snapshot[i].IsDisposed)
                    snapshot[i].Close();
            }

            CurrentByScreen.Clear();
        }

        private void ResizeAndPosition()
        {
            Size = new Size(330, 130);
            Rectangle wa = ScreenSelectionHelper.GetWorkingArea(_screenDeviceName);
            Location = AlertPositioning.GetLocation(wa, Size, _position);
            Invalidate();
        }

        private void ApplyTimeoutRule(int? timeoutSeconds)
        {
            _closeTimer.Stop();
            if (timeoutSeconds is > 0)
            {
                _closeTimer.Interval = timeoutSeconds.Value * 1000;
                _closeTimer.Start();
            }
        }

        private void ApplyClickCloseRule(bool allowClickToClose)
        {
            if (_allowClickToClose == allowClickToClose)
                return;

            _allowClickToClose = allowClickToClose;
            Click -= _closeClickHandler;
            MouseUp -= _closeMouseUpHandler;

            if (_allowClickToClose)
            {
                Cursor = Cursors.Hand;
                Click += _closeClickHandler;
                MouseUp += _closeMouseUpHandler;
            }
            else
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
