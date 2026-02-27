using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;

namespace BatteryAlert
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
                    if (!string.Equals(wanted, deviceName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (!ContainsDevice(normalized, deviceName))
                        normalized.Add(deviceName);
                    break;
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

        public static int GetPrimaryScreenIndex(Screen[] screens)
        {
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i].Primary)
                    return i;
            }

            return 0;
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
    }

    internal sealed class ChargeAlertRule
    {
        public int Percentage { get; set; }
        public bool Enabled { get; set; }
        public bool CanDelete { get; }
        public bool ShowOnRise { get; set; }
        public bool ShowOnFall { get; set; }
        public bool ShowWhenPlugged { get; set; }
        public bool ShowWhenUnplugged { get; set; }

        public ChargeAlertRule(
            int percentage,
            bool enabled,
            bool canDelete,
            bool showOnRise = true,
            bool showOnFall = false,
            bool showWhenPlugged = true,
            bool showWhenUnplugged = false)
        {
            Percentage = percentage;
            Enabled = enabled;
            CanDelete = canDelete;
            ShowOnRise = showOnRise;
            ShowOnFall = showOnFall;
            ShowWhenPlugged = showWhenPlugged;
            ShowWhenUnplugged = showWhenUnplugged;
        }
    }

    internal static class AlertColorPalette
    {
        public static readonly Color Red = Color.FromArgb(220, 50, 47);
        public static readonly Color Yellow = Color.FromArgb(255, 214, 10);
        public static readonly Color Green = Color.FromArgb(0, 160, 60);

        public static Color GetBackgroundColor(int percentage, int redLimit, int greenStart)
        {
            redLimit = Math.Clamp(redLimit, 0, 100);
            greenStart = Math.Clamp(greenStart, 0, 100);

            if (greenStart < redLimit)
                (redLimit, greenStart) = (greenStart, redLimit);

            if (percentage >= 100)
                return Green;

            if (percentage >= greenStart)
                return Green;

            // El limite inferior se considera inicio de amarillo (coincide con el slider).
            if (percentage < redLimit)
                return Red;

            return Yellow;
        }

        public static Color GetForegroundColor(Color background)
        {
            if (background == Yellow)
                return Color.Black;

            return Color.White;
        }
    }

    internal sealed class PersistedAlertRule
    {
        public int Percentage { get; set; }
        public bool Enabled { get; set; } = true;
        public bool ShowOnRise { get; set; } = true;
        public bool ShowOnFall { get; set; } = false;
        public bool ShowWhenPlugged { get; set; } = true;
        public bool ShowWhenUnplugged { get; set; } = false;
    }

    internal sealed class PersistedAppState
    {
        public int AlertFontPixelSize { get; set; } = 5;
        public bool Test2Enabled { get; set; } = false;

        public bool Close100OnlyOnUnplug { get; set; } = true;
        public bool Close100OnClick { get; set; } = false;
        public bool Close100OnTimeout { get; set; } = false;
        public int Close100TimeoutSeconds { get; set; } = 5;

        public bool CloseOtherOnClick { get; set; } = true;
        public bool CloseOtherOnTimeout { get; set; } = false;
        public int CloseOtherTimeoutSeconds { get; set; } = 5;

        public int RedAlertMax { get; set; } = 20;
        public int GreenAlertMin { get; set; } = 81;
        public AlertPosition AlertPosition { get; set; } = AlertPosition.BottomRight;

        public List<string> SelectedScreenDeviceNames { get; set; } = new();
        public List<PersistedAlertRule> ChargeAlerts { get; set; } = new();
    }

    internal static class AppStateStore
    {
        private const string FileName = "BatteryAlertState.json";
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };
        public static string? LastResolvedPath { get; private set; }

        public static PersistedAppState Load()
        {
            List<string> candidatePaths = GetCandidatePaths();
            for (int i = 0; i < candidatePaths.Count; i++)
            {
                string path = candidatePaths[i];
                if (!File.Exists(path))
                    continue;

                try
                {
                    string json = File.ReadAllText(path);
                    PersistedAppState? state = JsonSerializer.Deserialize<PersistedAppState>(json);
                    if (state is not null)
                    {
                        LastResolvedPath = path;
                        return state;
                    }
                }
                catch
                {
                    // Prueba la siguiente ruta candidata.
                }
            }

            return new PersistedAppState();
        }

        public static void Save(PersistedAppState state)
        {
            string json = JsonSerializer.Serialize(state, JsonOptions);
            List<string> candidatePaths = GetCandidatePaths();
            Exception? lastError = null;

            for (int i = 0; i < candidatePaths.Count; i++)
            {
                string path = candidatePaths[i];
                try
                {
                    string? dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrWhiteSpace(dir))
                        Directory.CreateDirectory(dir);

                    File.WriteAllText(path, json);
                    LastResolvedPath = path;
                    return;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                }
            }

            if (lastError is not null)
                throw lastError;

            throw new IOException("No fue posible guardar la configuración.");
        }

        public static string GetPathForDisplay()
        {
            if (!string.IsNullOrWhiteSpace(LastResolvedPath))
                return LastResolvedPath;

            List<string> candidates = GetCandidatePaths();
            if (candidates.Count > 0)
                return candidates[0];

            return Path.Combine(Environment.CurrentDirectory, FileName);
        }

        private static List<string> GetCandidatePaths()
        {
            var candidates = new List<string>();

            if (Debugger.IsAttached)
            {
                string? projectRoot = FindProjectRoot(AppContext.BaseDirectory);
                if (string.IsNullOrWhiteSpace(projectRoot))
                    projectRoot = FindProjectRoot(Environment.CurrentDirectory);

                if (!string.IsNullOrWhiteSpace(projectRoot))
                    AddUniquePath(candidates, Path.Combine(projectRoot, FileName));
                else
                    AddUniquePath(candidates, Path.Combine(AppContext.BaseDirectory, FileName));
            }
            else
            {
                // Requisito original: para ejecutable compilado, usar la raíz de C:\.
                AddUniquePath(candidates, Path.Combine(@"C:\", FileName));

                // Fallbacks para equipos donde C:\ está protegido sin permisos de administrador.
                AddUniquePath(candidates, Path.Combine(AppContext.BaseDirectory, FileName));

                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrWhiteSpace(localAppData))
                    AddUniquePath(candidates, Path.Combine(localAppData, "BatteryAlert", FileName));
            }

            if (candidates.Count == 0)
                AddUniquePath(candidates, Path.Combine(Environment.CurrentDirectory, FileName));

            return candidates;
        }

        private static void AddUniquePath(List<string> paths, string path)
        {
            for (int i = 0; i < paths.Count; i++)
            {
                if (string.Equals(paths[i], path, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            paths.Add(path);
        }

        private static string? FindProjectRoot(string startDirectory)
        {
            if (string.IsNullOrWhiteSpace(startDirectory))
                return null;

            DirectoryInfo? current = new DirectoryInfo(startDirectory);
            while (current is not null)
            {
                string csprojPath = Path.Combine(current.FullName, "BatteryAlert.csproj");
                if (File.Exists(csprojPath))
                    return current.FullName;

                current = current.Parent;
            }

            return null;
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // Evita doble ejecucion (single instance)
            using var mutex = new Mutex(true, "BatteryAlert_SingleInstance", out bool isNew);
            if (!isNew)
            {
                MessageBox.Show("El programa ya se está ejecutando.", "BatteryAlert",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ApplicationConfiguration.Initialize();
            Application.Run(new TrayAppContext());
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly NotifyIcon _tray;
        private readonly PowerSettingListener _powerSettingListener;
        private SettingsForm? _settingsForm;
        private AlertsForm? _alertsForm;
        private PreviewAlertType _previewAlertType = PreviewAlertType.None;

        private int _lastPercent = -1;
        private bool _wasPlugged = false;
        private bool _test2Enabled = false;
        private int _alertFontPixelSize = 5;
        private bool _close100OnlyOnUnplug = true;
        private bool _close100OnClick = false;
        private bool _close100OnTimeout = false;
        private int _close100TimeoutSeconds = 5;
        private bool _closeOtherOnClick = true;
        private bool _closeOtherOnTimeout = false;
        private int _closeOtherTimeoutSeconds = 5;
        private int _redAlertMax = 20;
        private int _greenAlertMin = 81;
        private AlertPosition _alertPosition = AlertPosition.BottomRight;
        private List<string> _selectedScreenDeviceNames = new();
        private readonly List<ChargeAlertRule> _chargeAlerts = new();
        private readonly Dictionary<int, DateTime> _lastNotifiedByPercent = new();

        private enum PreviewAlertType
        {
            None,
            Battery,
            Full
        }

        public TrayAppContext()
        {
            LoadPersistedState();
            PersistState(); // asegura crear archivo al iniciar

            _tray = new NotifyIcon
            {
                Text = "BatteryAlert",
                Icon = BatteryTrayIconFactory.Create(0, Color.Goldenrod),
                Visible = true,
                ContextMenuStrip = BuildMenu()
            };

            _powerSettingListener = new PowerSettingListener();
            _powerSettingListener.PowerChanged += (_, _) => CheckBattery();

            CheckBattery(); // chequeo inicial
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Configuraciones", null, (_, _) => OpenSettings());
            menu.Items.Add("Alertas", null, (_, _) => OpenAlerts());
            menu.Items.Add("Salir", null, (_, _) => Exit());
            return menu;
        }

        private void Exit()
        {
            _powerSettingListener.Dispose();
            _settingsForm?.Close();
            _alertsForm?.Close();
            YellowTestPopup.CloseIfOpen();
            CustomChargePopup.CloseIfOpen();
            GreenPopup.CloseIfOpen();
            ScreenIdentifyPopup.CloseIfOpen();

            Icon? currentIcon = _tray.Icon;
            _tray.Visible = false;
            _tray.Dispose();
            currentIcon?.Dispose();

            Application.Exit();
        }

        private void OpenSettings()
        {
            if (_settingsForm is { IsDisposed: false })
            {
                _settingsForm.SyncState(
                    _test2Enabled,
                    _alertFontPixelSize,
                    _close100OnlyOnUnplug,
                    _close100OnClick,
                    _close100OnTimeout,
                    _close100TimeoutSeconds,
                    _closeOtherOnClick,
                    _closeOtherOnTimeout,
                    _closeOtherTimeoutSeconds,
                    _alertPosition,
                    GetSelectedScreenNumbers());
                _settingsForm.BringToFront();
                _settingsForm.Activate();
                return;
            }

            _settingsForm = new SettingsForm(
                onRun100Alert: RunManual100AlertTest,
                onSetTest2Enabled: enabled =>
                {
                    _test2Enabled = enabled;
                    if (!enabled)
                        YellowTestPopup.CloseIfOpen();
                    PersistState();
                },
                onSetAlertFontPixelSize: size =>
                {
                    _alertFontPixelSize = size;
                    YellowTestPopup.UpdateFontSizeIfOpen(size);
                    CustomChargePopup.UpdateFontSizeIfOpen(size);
                    GreenPopup.UpdateFontSizeIfOpen(size);
                    PersistState();
                },
                onSetClose100OnlyOnUnplug: enabled =>
                {
                    _close100OnlyOnUnplug = enabled;
                    PersistState();
                },
                onSetClose100OnClick: enabled =>
                {
                    _close100OnClick = enabled;
                    PersistState();
                },
                onSetClose100OnTimeout: enabled =>
                {
                    _close100OnTimeout = enabled;
                    PersistState();
                },
                onSetClose100TimeoutSeconds: seconds =>
                {
                    _close100TimeoutSeconds = Math.Max(1, seconds);
                    PersistState();
                },
                onSetCloseOtherOnClick: enabled =>
                {
                    _closeOtherOnClick = enabled;
                    PersistState();
                },
                onSetCloseOtherOnTimeout: enabled =>
                {
                    _closeOtherOnTimeout = enabled;
                    PersistState();
                },
                onSetCloseOtherTimeoutSeconds: seconds =>
                {
                    _closeOtherTimeoutSeconds = Math.Max(1, seconds);
                    PersistState();
                },
                onSetAlertPosition: position =>
                {
                    _alertPosition = position;
                    YellowTestPopup.UpdatePositionIfOpen(position);
                    CustomChargePopup.UpdatePositionIfOpen(position);
                    GreenPopup.UpdatePositionIfOpen(position);
                    PersistState();
                },
                onSetAlertScreens: SetSelectedScreensByNumbers,
                onIdentifyScreens: () => ScreenIdentifyPopup.ShowAll(),
                onShowBatteryPreview: ShowBatteryPreviewFromSettings,
                onShowFullPreview: ShowFullPreviewFromSettings,
                onHideAllPreviews: HideAllPreviewAlerts,
                onResetSettings: ResetSettingsToDefaults,
                onResetAlerts: ResetAlertsToDefault,
                onGetStatePath: AppStateStore.GetPathForDisplay);

            _settingsForm.SyncState(
                _test2Enabled,
                _alertFontPixelSize,
                _close100OnlyOnUnplug,
                _close100OnClick,
                _close100OnTimeout,
                _close100TimeoutSeconds,
                _closeOtherOnClick,
                _closeOtherOnTimeout,
                _closeOtherTimeoutSeconds,
                _alertPosition,
                GetSelectedScreenNumbers());
            _settingsForm.FormClosed += (_, _) =>
            {
                HideAllPreviewAlerts();
                _settingsForm = null;
            };
            _settingsForm.Show();
        }

        private void OpenAlerts()
        {
            if (_alertsForm is { IsDisposed: false })
            {
                _alertsForm.SyncRules(GetAlertRulesSnapshot());
                _alertsForm.BringToFront();
                _alertsForm.Activate();
                return;
            }

            _alertsForm = new AlertsForm(
                getRules: GetAlertRulesSnapshot,
                onAddRule: AddAlertRule,
                onSetEnabled: SetAlertRuleEnabled,
                onSetShowWhenPlugged: SetAlertRuleShowWhenPlugged,
                onSetShowWhenUnplugged: SetAlertRuleShowWhenUnplugged,
                onDeleteRule: DeleteAlertRule,
                getColorThresholds: GetColorThresholds,
                onSetColorThresholds: SetColorThresholds);
            _alertsForm.SyncRules(GetAlertRulesSnapshot());
            _alertsForm.FormClosed += (_, _) => _alertsForm = null;
            _alertsForm.Show();
        }

        private void CheckBattery()
        {
            var s = PowerStatusReader.GetStatus();
            int percent = s.BatteryPercent;
            bool plugged = s.IsPlugged;
            bool percentChanged = _lastPercent >= 0 && percent != _lastPercent;

            UpdateTrayIcon(percent, plugged);

            if (_previewAlertType == PreviewAlertType.None)
            {
                if (!plugged)
                    GreenPopup.CloseIfOpenOnUnplug();

                if (_test2Enabled && percentChanged)
                    YellowTestPopup.ShowOrUpdate(
                        $"BATERIA AL {percent}%",
                        timeoutSeconds: percent == 99 ? 5 : null,
                        _alertFontPixelSize,
                        _alertPosition,
                        allowClickToClose: true,
                        targetScreens: NormalizeSelectedScreens());

                TriggerConfiguredChargeAlerts(percent, plugged);
            }

            _lastPercent = percent;
            _wasPlugged = plugged;
        }

        private void TriggerAutomaticBatteryFullAlert()
        {
            CustomChargePopup.CloseIfOpen();
            bool plugged = PowerStatusReader.GetStatus().IsPlugged;
            var behavior = ResolveGreenAlertBehavior(plugged, isManualTest: false);
            GreenPopup.ShowPersistent(
                "BATERIA CARGADA AL 100%",
                _alertFontPixelSize,
                behavior.CloseOnUnplug,
                behavior.AllowClickToClose,
                behavior.TimeoutSeconds,
                _alertPosition,
                NormalizeSelectedScreens());
        }

        private void TriggerConfiguredChargeAlerts(int currentPercent, bool plugged)
        {
            if (_chargeAlerts.Count == 0 || _lastPercent < 0 || currentPercent == _lastPercent)
                return;

            bool rising = currentPercent > _lastPercent;
            bool chargingContext = plugged || _wasPlugged;
            bool batteryContext = !plugged || !_wasPlugged;
            int? thresholdToNotify = null;
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                ChargeAlertRule rule = _chargeAlerts[i];
                if (!rule.Enabled)
                    continue;

                bool crossedThreshold = rising
                    ? _lastPercent < rule.Percentage && currentPercent >= rule.Percentage
                    : _lastPercent > rule.Percentage && currentPercent <= rule.Percentage;
                if (!crossedThreshold)
                    continue;

                // Reglas simplificadas:
                // - Enchufado => solo cruces al subir.
                // - Bateria => solo cruces al bajar.
                bool modeAllowed = rising
                    ? (rule.ShowWhenPlugged && chargingContext)
                    : (rule.ShowWhenUnplugged && batteryContext);
                if (!modeAllowed)
                    continue;

                if (!CanNotifyFor(rule.Percentage))
                    continue;

                if (!thresholdToNotify.HasValue || rule.Percentage > thresholdToNotify.Value)
                    thresholdToNotify = rule.Percentage;
            }

            if (!thresholdToNotify.HasValue)
                return;

            if (thresholdToNotify.Value >= 100)
            {
                TriggerAutomaticBatteryFullAlert();
                return;
            }

            TriggerAutomaticCustomAlert(thresholdToNotify.Value);
        }

        private bool CanNotifyFor(int percentage)
        {
            DateTime now = DateTime.Now;
            if (_lastNotifiedByPercent.TryGetValue(percentage, out DateTime last) &&
                now - last <= TimeSpan.FromMinutes(30))
            {
                return false;
            }

            _lastNotifiedByPercent[percentage] = now;
            return true;
        }

        private void TriggerAutomaticCustomAlert(int percentage)
        {
            var behavior = ResolveOtherAlertBehavior();
            Color background = AlertColorPalette.GetBackgroundColor(percentage, _redAlertMax, _greenAlertMin);
            Color foreground = AlertColorPalette.GetForegroundColor(background);

            CustomChargePopup.ShowOrUpdate(
                $"BATERIA AL {percentage}%",
                timeoutSeconds: behavior.TimeoutSeconds,
                preferredPixelSize: _alertFontPixelSize,
                position: _alertPosition,
                allowClickToClose: behavior.AllowClickToClose,
                targetScreens: NormalizeSelectedScreens(),
                backgroundColor: background,
                textColor: foreground);
        }

        private void RunManual100AlertTest()
        {
            bool plugged = PowerStatusReader.GetStatus().IsPlugged;
            var behavior = ResolveGreenAlertBehavior(plugged, isManualTest: true);
            GreenPopup.ShowPersistent(
                "BATERIA CARGADA AL 100%",
                _alertFontPixelSize,
                behavior.CloseOnUnplug,
                behavior.AllowClickToClose,
                behavior.TimeoutSeconds,
                _alertPosition,
                NormalizeSelectedScreens());
        }

        private (bool CloseOnUnplug, bool AllowClickToClose, int? TimeoutSeconds) ResolveGreenAlertBehavior(
            bool plugged,
            bool isManualTest)
        {
            int? timeout = _close100OnTimeout ? Math.Max(1, _close100TimeoutSeconds) : null;
            bool closeOnUnplug = _close100OnlyOnUnplug;
            bool allowClick = _close100OnClick;

            // En test manual y sin cargador, permite cierre con clic si no hay otras reglas de cierre.
            if (isManualTest && !plugged && !allowClick && timeout is null)
                allowClick = true;

            return (closeOnUnplug, allowClick, timeout);
        }

        private (bool CloseOnUnplug, bool AllowClickToClose, int? TimeoutSeconds) ResolveOtherAlertBehavior()
        {
            int? timeout = _closeOtherOnTimeout ? Math.Max(1, _closeOtherTimeoutSeconds) : null;
            return (false, _closeOtherOnClick, timeout);
        }

        private void ShowBatteryPreviewFromSettings()
        {
            _previewAlertType = PreviewAlertType.Battery;
            int percent = Math.Clamp(PowerStatusReader.GetStatus().BatteryPercent, 0, 100);
            YellowTestPopup.ShowOrUpdate(
                $"BATERIA AL {percent}%",
                timeoutSeconds: null,
                preferredPixelSize: _alertFontPixelSize,
                position: _alertPosition,
                allowClickToClose: false,
                targetScreens: NormalizeSelectedScreens());
        }

        private void ShowFullPreviewFromSettings()
        {
            _previewAlertType = PreviewAlertType.Full;
            GreenPopup.ShowPersistent(
                "BATERIA CARGADA AL 100%",
                _alertFontPixelSize,
                closeOnUnplug: false,
                allowClickToClose: false,
                timeoutSeconds: null,
                position: _alertPosition,
                targetScreens: NormalizeSelectedScreens());
        }

        private void HideAllPreviewAlerts()
        {
            _previewAlertType = PreviewAlertType.None;
            YellowTestPopup.CloseIfOpen();
            GreenPopup.CloseIfOpen();
        }

        private void SetSelectedScreensByNumbers(IReadOnlyList<int> screenNumbers)
        {
            Screen[] screens = Screen.AllScreens;
            var next = new List<string>();

            if (screens.Length > 0)
            {
                for (int i = 0; i < screenNumbers.Count; i++)
                {
                    int index = screenNumbers[i] - 1;
                    if (index < 0 || index >= screens.Length)
                        continue;

                    string deviceName = screens[index].DeviceName;
                    if (!ContainsDevice(next, deviceName))
                        next.Add(deviceName);
                }
            }

            _selectedScreenDeviceNames = ScreenSelectionHelper.NormalizeSelection(next);
            YellowTestPopup.UpdateScreensIfOpen(_selectedScreenDeviceNames);
            CustomChargePopup.UpdateScreensIfOpen(_selectedScreenDeviceNames);
            GreenPopup.UpdateScreensIfOpen(_selectedScreenDeviceNames);
            PersistState();
        }

        private IReadOnlyList<int> GetSelectedScreenNumbers()
        {
            Screen[] screens = Screen.AllScreens;
            var selected = new List<int>();
            if (screens.Length == 0)
                return selected;

            List<string> normalized = NormalizeSelectedScreens();
            for (int i = 0; i < screens.Length; i++)
            {
                if (ContainsDevice(normalized, screens[i].DeviceName))
                    selected.Add(i + 1);
            }

            if (selected.Count == 0)
                selected.Add(ScreenSelectionHelper.GetPrimaryScreenIndex(screens) + 1);

            return selected;
        }

        private List<string> NormalizeSelectedScreens()
        {
            _selectedScreenDeviceNames = ScreenSelectionHelper.NormalizeSelection(_selectedScreenDeviceNames);
            return new List<string>(_selectedScreenDeviceNames);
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

        private IReadOnlyList<ChargeAlertRule> GetAlertRulesSnapshot()
        {
            var snapshot = new List<ChargeAlertRule>();
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                var source = _chargeAlerts[i];
                snapshot.Add(new ChargeAlertRule(
                    source.Percentage,
                    source.Enabled,
                    source.CanDelete,
                    source.ShowOnRise,
                    source.ShowOnFall,
                    source.ShowWhenPlugged,
                    source.ShowWhenUnplugged));
            }

            return snapshot;
        }

        private void AddAlertRule(int percentage)
        {
            int clamped = Math.Clamp(percentage, 1, 100);
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage == clamped)
                    return;
            }

            var defaults = GetDefaultRuleBehavior(clamped);
            _chargeAlerts.Add(new ChargeAlertRule(
                clamped,
                enabled: true,
                canDelete: clamped != 100,
                showOnRise: defaults.ShowOnRise,
                showOnFall: defaults.ShowOnFall,
                showWhenPlugged: defaults.ShowWhenPlugged,
                showWhenUnplugged: defaults.ShowWhenUnplugged));
            SortAlertRules();
            _alertsForm?.SyncRules(GetAlertRulesSnapshot());
            PersistState();
        }

        private void SetAlertRuleEnabled(int percentage, bool enabled)
        {
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage != percentage)
                    continue;

                _chargeAlerts[i].Enabled = enabled;
                _alertsForm?.SyncRules(GetAlertRulesSnapshot());
                PersistState();
                return;
            }
        }

        private void SetAlertRuleShowOnRise(int percentage, bool enabled)
        {
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage != percentage || percentage == 100)
                    continue;

                _chargeAlerts[i].ShowOnRise = enabled;
                if (!_chargeAlerts[i].ShowOnRise && !_chargeAlerts[i].ShowOnFall)
                    _chargeAlerts[i].ShowOnFall = true;

                _alertsForm?.SyncRules(GetAlertRulesSnapshot());
                PersistState();
                return;
            }
        }

        private void SetAlertRuleShowOnFall(int percentage, bool enabled)
        {
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage != percentage || percentage == 100)
                    continue;

                _chargeAlerts[i].ShowOnFall = enabled;
                if (!_chargeAlerts[i].ShowOnRise && !_chargeAlerts[i].ShowOnFall)
                    _chargeAlerts[i].ShowOnRise = true;

                _alertsForm?.SyncRules(GetAlertRulesSnapshot());
                PersistState();
                return;
            }
        }

        private void SetAlertRuleShowWhenPlugged(int percentage, bool enabled)
        {
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage != percentage || percentage == 100)
                    continue;

                _chargeAlerts[i].ShowWhenPlugged = enabled;
                if (!_chargeAlerts[i].ShowWhenPlugged && !_chargeAlerts[i].ShowWhenUnplugged)
                    _chargeAlerts[i].ShowWhenUnplugged = true;

                _alertsForm?.SyncRules(GetAlertRulesSnapshot());
                PersistState();
                return;
            }
        }

        private void SetAlertRuleShowWhenUnplugged(int percentage, bool enabled)
        {
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage != percentage || percentage == 100)
                    continue;

                _chargeAlerts[i].ShowWhenUnplugged = enabled;
                if (!_chargeAlerts[i].ShowWhenPlugged && !_chargeAlerts[i].ShowWhenUnplugged)
                    _chargeAlerts[i].ShowWhenPlugged = true;

                _alertsForm?.SyncRules(GetAlertRulesSnapshot());
                PersistState();
                return;
            }
        }

        private void DeleteAlertRule(int percentage)
        {
            if (percentage == 100)
                return;

            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage != percentage)
                    continue;

                _chargeAlerts.RemoveAt(i);
                _lastNotifiedByPercent.Remove(percentage);
                _alertsForm?.SyncRules(GetAlertRulesSnapshot());
                PersistState();
                return;
            }
        }

        private void SortAlertRules()
        {
            _chargeAlerts.Sort((a, b) => a.Percentage.CompareTo(b.Percentage));
        }

        private (int RedLimit, int GreenStart) GetColorThresholds()
        {
            return (_redAlertMax, _greenAlertMin);
        }

        private void SetColorThresholds(int redLimit, int greenStart)
        {
            _redAlertMax = Math.Clamp(redLimit, 0, 100);
            _greenAlertMin = Math.Clamp(greenStart, 0, 100);
            if (_greenAlertMin < _redAlertMax)
                _greenAlertMin = _redAlertMax;
            PersistState();
        }

        private void ResetSettingsToDefaults()
        {
            _test2Enabled = false;
            _alertFontPixelSize = 5;
            _close100OnlyOnUnplug = true;
            _close100OnClick = false;
            _close100OnTimeout = false;
            _close100TimeoutSeconds = 5;
            _closeOtherOnClick = true;
            _closeOtherOnTimeout = false;
            _closeOtherTimeoutSeconds = 5;
            _redAlertMax = 20;
            _greenAlertMin = 81;
            _alertPosition = AlertPosition.BottomRight;
            _selectedScreenDeviceNames = ScreenSelectionHelper.GetDefaultSelection();

            HideAllPreviewAlerts();
            ScreenIdentifyPopup.CloseIfOpen();
            YellowTestPopup.CloseIfOpen();
            CustomChargePopup.UpdateFontSizeIfOpen(_alertFontPixelSize);
            CustomChargePopup.UpdatePositionIfOpen(_alertPosition);
            CustomChargePopup.UpdateScreensIfOpen(_selectedScreenDeviceNames);
            GreenPopup.UpdateFontSizeIfOpen(_alertFontPixelSize);
            GreenPopup.UpdatePositionIfOpen(_alertPosition);
            GreenPopup.UpdateScreensIfOpen(_selectedScreenDeviceNames);

            _alertsForm?.SyncRules(GetAlertRulesSnapshot());
            _settingsForm?.SyncState(
                _test2Enabled,
                _alertFontPixelSize,
                _close100OnlyOnUnplug,
                _close100OnClick,
                _close100OnTimeout,
                _close100TimeoutSeconds,
                _closeOtherOnClick,
                _closeOtherOnTimeout,
                _closeOtherTimeoutSeconds,
                _alertPosition,
                GetSelectedScreenNumbers());

            PersistState();
        }

        private void ResetAlertsToDefault()
        {
            _chargeAlerts.Clear();
            _chargeAlerts.Add(new ChargeAlertRule(
                100,
                enabled: true,
                canDelete: false,
                showOnRise: true,
                showOnFall: false,
                showWhenPlugged: true,
                showWhenUnplugged: false));
            _lastNotifiedByPercent.Clear();
            CustomChargePopup.CloseIfOpen();

            _alertsForm?.SyncRules(GetAlertRulesSnapshot());
            PersistState();
        }

        private void LoadPersistedState()
        {
            PersistedAppState state = AppStateStore.Load();

            _test2Enabled = state.Test2Enabled;
            _alertFontPixelSize = Math.Clamp(state.AlertFontPixelSize, 2, 12);
            _close100OnlyOnUnplug = state.Close100OnlyOnUnplug;
            _close100OnClick = state.Close100OnClick;
            _close100OnTimeout = state.Close100OnTimeout;
            _close100TimeoutSeconds = Math.Max(1, state.Close100TimeoutSeconds);
            _closeOtherOnClick = state.CloseOtherOnClick;
            _closeOtherOnTimeout = state.CloseOtherOnTimeout;
            _closeOtherTimeoutSeconds = Math.Max(1, state.CloseOtherTimeoutSeconds);
            _redAlertMax = Math.Clamp(state.RedAlertMax, 0, 100);
            _greenAlertMin = Math.Clamp(state.GreenAlertMin, 0, 100);
            if (_greenAlertMin < _redAlertMax)
                _greenAlertMin = _redAlertMax;

            _alertPosition = Enum.IsDefined(typeof(AlertPosition), state.AlertPosition)
                ? state.AlertPosition
                : AlertPosition.BottomRight;

            IReadOnlyList<string> savedScreens = state.SelectedScreenDeviceNames ?? new List<string>();
            _selectedScreenDeviceNames = ScreenSelectionHelper.NormalizeSelection(savedScreens);

            _chargeAlerts.Clear();
            var usedPercentages = new HashSet<int>();
            IReadOnlyList<PersistedAlertRule> savedRules = state.ChargeAlerts ?? new List<PersistedAlertRule>();
            for (int i = 0; i < savedRules.Count; i++)
            {
                int percentage = Math.Clamp(savedRules[i].Percentage, 1, 100);
                if (!usedPercentages.Add(percentage))
                    continue;

                _chargeAlerts.Add(new ChargeAlertRule(
                    percentage,
                    enabled: savedRules[i].Enabled,
                    canDelete: percentage != 100,
                    showOnRise: savedRules[i].ShowOnRise,
                    showOnFall: savedRules[i].ShowOnFall,
                    showWhenPlugged: savedRules[i].ShowWhenPlugged,
                    showWhenUnplugged: savedRules[i].ShowWhenUnplugged));

                EnsureRulePairs(_chargeAlerts[^1]);
            }

            if (!usedPercentages.Contains(100))
            {
                _chargeAlerts.Add(new ChargeAlertRule(
                    100,
                    enabled: true,
                    canDelete: false,
                    showOnRise: true,
                    showOnFall: false,
                    showWhenPlugged: true,
                    showWhenUnplugged: false));
            }

            ForceRule100Behavior();

            SortAlertRules();
        }

        private PersistedAppState BuildPersistedState()
        {
            var state = new PersistedAppState
            {
                AlertFontPixelSize = _alertFontPixelSize,
                Test2Enabled = _test2Enabled,
                Close100OnlyOnUnplug = _close100OnlyOnUnplug,
                Close100OnClick = _close100OnClick,
                Close100OnTimeout = _close100OnTimeout,
                Close100TimeoutSeconds = _close100TimeoutSeconds,
                CloseOtherOnClick = _closeOtherOnClick,
                CloseOtherOnTimeout = _closeOtherOnTimeout,
                CloseOtherTimeoutSeconds = _closeOtherTimeoutSeconds,
                RedAlertMax = _redAlertMax,
                GreenAlertMin = _greenAlertMin,
                AlertPosition = _alertPosition,
                SelectedScreenDeviceNames = NormalizeSelectedScreens()
            };

            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                state.ChargeAlerts.Add(new PersistedAlertRule
                {
                    Percentage = _chargeAlerts[i].Percentage,
                    Enabled = _chargeAlerts[i].Enabled,
                    ShowOnRise = _chargeAlerts[i].ShowOnRise,
                    ShowOnFall = _chargeAlerts[i].ShowOnFall,
                    ShowWhenPlugged = _chargeAlerts[i].ShowWhenPlugged,
                    ShowWhenUnplugged = _chargeAlerts[i].ShowWhenUnplugged
                });
            }

            return state;
        }

        private void PersistState()
        {
            try
            {
                AppStateStore.Save(BuildPersistedState());
            }
            catch
            {
                // Evita que errores de IO detengan la app.
            }
        }

        private static void EnsureRulePairs(ChargeAlertRule rule)
        {
            if (!rule.ShowOnRise && !rule.ShowOnFall)
                rule.ShowOnRise = true;

            if (!rule.ShowWhenPlugged && !rule.ShowWhenUnplugged)
                rule.ShowWhenPlugged = true;
        }

        private static (bool ShowOnRise, bool ShowOnFall, bool ShowWhenPlugged, bool ShowWhenUnplugged)
            GetDefaultRuleBehavior(int percentage)
        {
            if (percentage < 50)
                return (ShowOnRise: false, ShowOnFall: true, ShowWhenPlugged: false, ShowWhenUnplugged: true);

            if (percentage > 50)
                return (ShowOnRise: true, ShowOnFall: false, ShowWhenPlugged: true, ShowWhenUnplugged: false);

            return (ShowOnRise: true, ShowOnFall: true, ShowWhenPlugged: true, ShowWhenUnplugged: true);
        }

        private void ForceRule100Behavior()
        {
            for (int i = 0; i < _chargeAlerts.Count; i++)
            {
                if (_chargeAlerts[i].Percentage != 100)
                    continue;

                _chargeAlerts[i].ShowOnRise = true;
                _chargeAlerts[i].ShowOnFall = false;
                _chargeAlerts[i].ShowWhenPlugged = true;
                _chargeAlerts[i].ShowWhenUnplugged = false;
                return;
            }
        }

        private void UpdateTrayIcon(int percent, bool plugged)
        {
            percent = Math.Clamp(percent, 0, 100);
            Color color = GetBatteryColor(percent);

            Icon nextIcon = BatteryTrayIconFactory.Create(percent, color);
            Icon? previous = _tray.Icon;
            _tray.Icon = nextIcon;
            previous?.Dispose();

            string powerText = plugged ? "Conectado" : "Desconectado";
            _tray.Text = $"BatteryAlert - {percent}% ({powerText})";
        }

        private Color GetBatteryColor(int percent)
        {
            return AlertColorPalette.GetBackgroundColor(percent, _redAlertMax, _greenAlertMin);
        }
    }

    internal sealed class SettingsForm : Form
    {
        private readonly Action _onRun100Alert;
        private readonly Action<bool> _onSetTest2Enabled;
        private readonly Action<int> _onSetAlertFontPixelSize;
        private readonly Action<bool> _onSetClose100OnlyOnUnplug;
        private readonly Action<bool> _onSetClose100OnClick;
        private readonly Action<bool> _onSetClose100OnTimeout;
        private readonly Action<int> _onSetClose100TimeoutSeconds;
        private readonly Action<bool> _onSetCloseOtherOnClick;
        private readonly Action<bool> _onSetCloseOtherOnTimeout;
        private readonly Action<int> _onSetCloseOtherTimeoutSeconds;
        private readonly Action<AlertPosition> _onSetAlertPosition;
        private readonly Action<IReadOnlyList<int>> _onSetAlertScreens;
        private readonly Action _onIdentifyScreens;
        private readonly Action _onShowBatteryPreview;
        private readonly Action _onShowFullPreview;
        private readonly Action _onHideAllPreviews;
        private readonly Action _onResetSettings;
        private readonly Action _onResetAlerts;
        private readonly Func<string> _onGetStatePath;
        private readonly CheckBox _test2Check;
        private readonly TextBox _statePathTextBox;
        private readonly NumericUpDown _fontSizeNumeric;
        private readonly CheckBox _closeOnlyOnUnplug100Check;
        private readonly CheckBox _closeOnClick100Check;
        private readonly CheckBox _closeOnTimeout100Check;
        private readonly NumericUpDown _timeoutSeconds100Numeric;
        private readonly Label _timeout100SuffixLabel;
        private readonly CheckBox _closeOnClickOtherCheck;
        private readonly CheckBox _closeOnTimeoutOtherCheck;
        private readonly NumericUpDown _timeoutSecondsOtherNumeric;
        private readonly Label _timeoutOtherSuffixLabel;
        private readonly Label _warningOtherLabel;
        private readonly Button _previewBatteryButton;
        private readonly Button _previewFullButton;
        private readonly CheckBox[] _positionChecks = new CheckBox[9];
        private readonly Panel _screenChecksPanel;
        private readonly List<CheckBox> _screenChecks = new();
        private readonly bool _showDeveloperOptions;
        private bool _isSyncingScreenChecks;
        private PreviewMode _previewMode = PreviewMode.None;
        private bool _isSyncingPositionChecks;

        private enum PreviewMode
        {
            None,
            Battery,
            Full
        }

        public SettingsForm(
            Action onRun100Alert,
            Action<bool> onSetTest2Enabled,
            Action<int> onSetAlertFontPixelSize,
            Action<bool> onSetClose100OnlyOnUnplug,
            Action<bool> onSetClose100OnClick,
            Action<bool> onSetClose100OnTimeout,
            Action<int> onSetClose100TimeoutSeconds,
            Action<bool> onSetCloseOtherOnClick,
            Action<bool> onSetCloseOtherOnTimeout,
            Action<int> onSetCloseOtherTimeoutSeconds,
            Action<AlertPosition> onSetAlertPosition,
            Action<IReadOnlyList<int>> onSetAlertScreens,
            Action onIdentifyScreens,
            Action onShowBatteryPreview,
            Action onShowFullPreview,
            Action onHideAllPreviews,
            Action onResetSettings,
            Action onResetAlerts,
            Func<string> onGetStatePath)
        {
            _onRun100Alert = onRun100Alert;
            _onSetTest2Enabled = onSetTest2Enabled;
            _onSetAlertFontPixelSize = onSetAlertFontPixelSize;
            _onSetClose100OnlyOnUnplug = onSetClose100OnlyOnUnplug;
            _onSetClose100OnClick = onSetClose100OnClick;
            _onSetClose100OnTimeout = onSetClose100OnTimeout;
            _onSetClose100TimeoutSeconds = onSetClose100TimeoutSeconds;
            _onSetCloseOtherOnClick = onSetCloseOtherOnClick;
            _onSetCloseOtherOnTimeout = onSetCloseOtherOnTimeout;
            _onSetCloseOtherTimeoutSeconds = onSetCloseOtherTimeoutSeconds;
            _onSetAlertPosition = onSetAlertPosition;
            _onSetAlertScreens = onSetAlertScreens;
            _onIdentifyScreens = onIdentifyScreens;
            _onShowBatteryPreview = onShowBatteryPreview;
            _onShowFullPreview = onShowFullPreview;
            _onHideAllPreviews = onHideAllPreviews;
            _onResetSettings = onResetSettings;
            _onResetAlerts = onResetAlerts;
            _onGetStatePath = onGetStatePath;
            _showDeveloperOptions = Debugger.IsAttached;

            Text = "Configuraciones";
            Icon = AppIconProvider.Get();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = _showDeveloperOptions ? new Size(980, 800) : new Size(980, 650);

            var alertsGroup = new GroupBox
            {
                Text = "Alertas",
                Dock = DockStyle.Top,
                Height = 340,
                Padding = new Padding(14)
            };

            var fontSizeLabel = new Label
            {
                Text = "Tamaño de fuente:",
                AutoSize = true,
                Location = new Point(20, 42)
            };

            int fontNumericX = fontSizeLabel.Left +
                TextRenderer.MeasureText(fontSizeLabel.Text, fontSizeLabel.Font).Width + 14;

            _fontSizeNumeric = new NumericUpDown
            {
                Minimum = 2,
                Maximum = 12,
                Value = 5,
                Width = 80,
                Location = new Point(fontNumericX, fontSizeLabel.Top - 4)
            };
            _fontSizeNumeric.ValueChanged += OnAlertFontSizeChanged;

            _previewBatteryButton = new Button
            {
                Text = "Previsualizar alerta",
                Width = 150,
                Height = 30,
                Location = new Point(_fontSizeNumeric.Right + 18, 28)
            };
            _previewBatteryButton.Click += OnPreviewBatteryClick;

            _previewFullButton = new Button
            {
                Text = "Previsualizar 100%",
                Width = 170,
                Height = 30,
                Location = new Point(_previewBatteryButton.Right + 12, 28)
            };
            _previewFullButton.Click += OnPreviewFullClick;

            var alert100Group = new GroupBox
            {
                Text = "Alerta 100%",
                Location = new Point(20, 72),
                Size = new Size(442, 120)
            };

            _closeOnlyOnUnplug100Check = new CheckBox
            {
                Text = "Desaparecer alerta si se desconecta el cargador",
                AutoSize = true,
                Location = new Point(16, 26),
                Checked = true
            };
            _closeOnlyOnUnplug100Check.CheckedChanged += OnCloseOnlyOnUnplug100Changed;

            _closeOnClick100Check = new CheckBox
            {
                Text = "Desaparecer alerta al hacerle click",
                AutoSize = true,
                Location = new Point(16, 54),
                Checked = false
            };
            _closeOnClick100Check.CheckedChanged += OnCloseOnClick100Changed;

            _closeOnTimeout100Check = new CheckBox
            {
                Text = "Desaparecer a los",
                AutoSize = true,
                Location = new Point(16, 82),
                Checked = false
            };
            _closeOnTimeout100Check.CheckedChanged += OnCloseOnTimeout100Changed;

            _timeoutSeconds100Numeric = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 600,
                Value = 5,
                Width = 70,
                Location = new Point(220, _closeOnTimeout100Check.Top + 1)
            };
            _timeoutSeconds100Numeric.ValueChanged += OnTimeoutSeconds100Changed;

            _timeout100SuffixLabel = new Label
            {
                Text = "segundos.",
                AutoSize = true,
                Location = new Point(298, _closeOnTimeout100Check.Top + 6)
            };

            alert100Group.Controls.Add(_closeOnlyOnUnplug100Check);
            alert100Group.Controls.Add(_closeOnClick100Check);
            alert100Group.Controls.Add(_closeOnTimeout100Check);
            alert100Group.Controls.Add(_timeoutSeconds100Numeric);
            alert100Group.Controls.Add(_timeout100SuffixLabel);

            var otherAlertsGroup = new GroupBox
            {
                Text = "Otras alertas",
                Location = new Point(472, 72),
                Size = new Size(480, 190)
            };

            _closeOnClickOtherCheck = new CheckBox
            {
                Text = "Desaparecer alerta al hacerle click",
                AutoSize = true,
                Location = new Point(16, 28),
                Checked = true
            };
            _closeOnClickOtherCheck.CheckedChanged += OnCloseOnClickOtherChanged;

            _closeOnTimeoutOtherCheck = new CheckBox
            {
                Text = "Desaparecer a los",
                AutoSize = true,
                Location = new Point(16, 56),
                Checked = false
            };
            _closeOnTimeoutOtherCheck.CheckedChanged += OnCloseOnTimeoutOtherChanged;

            _timeoutSecondsOtherNumeric = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 600,
                Value = 5,
                Width = 70,
                Location = new Point(220, _closeOnTimeoutOtherCheck.Top + 1),
                Enabled = false
            };
            _timeoutSecondsOtherNumeric.ValueChanged += OnTimeoutSecondsOtherChanged;

            _timeoutOtherSuffixLabel = new Label
            {
                Text = "segundos.",
                AutoSize = true,
                Location = new Point(298, _closeOnTimeoutOtherCheck.Top + 6),
                Enabled = false
            };

            _warningOtherLabel = new Label
            {
                Text = "Precaución: Si desactiva las dos opciones, la alerta solo desaparecerá si cierra el programa.",
                ForeColor = Color.FromArgb(200, 30, 30),
                AutoSize = true,
                MaximumSize = new Size(430, 0),
                Location = new Point(16, 90),
                Visible = false
            };

            var statePathLabel = new Label
            {
                Text = "Ruta de guardado:",
                AutoSize = true,
                Location = new Point(20, 276)
            };

            _statePathTextBox = new TextBox
            {
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(182, 272),
                Size = new Size(748, 24),
                ShortcutsEnabled = true,
                TabStop = false
            };

            alertsGroup.Controls.Add(fontSizeLabel);
            alertsGroup.Controls.Add(_fontSizeNumeric);
            alertsGroup.Controls.Add(_previewBatteryButton);
            alertsGroup.Controls.Add(_previewFullButton);
            otherAlertsGroup.Controls.Add(_closeOnClickOtherCheck);
            otherAlertsGroup.Controls.Add(_closeOnTimeoutOtherCheck);
            otherAlertsGroup.Controls.Add(_timeoutSecondsOtherNumeric);
            otherAlertsGroup.Controls.Add(_timeoutOtherSuffixLabel);
            otherAlertsGroup.Controls.Add(_warningOtherLabel);
            alertsGroup.Controls.Add(alert100Group);
            alertsGroup.Controls.Add(otherAlertsGroup);
            alertsGroup.Controls.Add(statePathLabel);
            alertsGroup.Controls.Add(_statePathTextBox);

            var displayGroup = new GroupBox
            {
                Text = "Ajustes de visualización",
                Dock = DockStyle.Top,
                Height = 286,
                Padding = new Padding(12)
            };

            var positionSubGroup = new GroupBox
            {
                Text = "Posición",
                Location = new Point(12, 22),
                Size = new Size(902, 120)
            };

            var positionGrid = new TableLayoutPanel
            {
                RowCount = 3,
                ColumnCount = 3,
                Location = new Point(18, 24),
                Size = new Size(210, 90)
            };
            positionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            positionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            positionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            positionGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            positionGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            positionGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34f));

            for (int i = 1; i <= 9; i++)
            {
                var check = new CheckBox
                {
                    Text = i.ToString(),
                    Tag = i,
                    AutoSize = false,
                    Size = new Size(44, 24),
                    Margin = new Padding(0, -1, 0, 0),
                    CheckAlign = ContentAlignment.MiddleLeft,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Anchor = AnchorStyles.None
                };
                check.CheckedChanged += OnPositionCheckChanged;
                _positionChecks[i - 1] = check;

                int row = (i - 1) / 3;
                int col = (i - 1) % 3;
                positionGrid.Controls.Add(check, col, row);
            }

            var legendPanel = new Panel
            {
                Location = new Point(244, 24),
                Size = new Size(638, 90)
            };

            var legendRow1 = new Label
            {
                Font = new Font("Consolas", 9f, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 0),
                Size = new Size(638, 28),
                Text = "1: Arriba izquierda   2: Arriba centro      3: Arriba derecha"
            };

            var legendRow2 = new Label
            {
                Font = new Font("Consolas", 9f, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 30),
                Size = new Size(638, 28),
                Text = "4: Medio izquierda    5: Centro             6: Medio derecha"
            };

            var legendRow3 = new Label
            {
                Font = new Font("Consolas", 9f, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 60),
                Size = new Size(638, 28),
                Text = "7: Abajo izquierda    8: Abajo centro       9: Abajo derecha"
            };

            legendPanel.Controls.Add(legendRow1);
            legendPanel.Controls.Add(legendRow2);
            legendPanel.Controls.Add(legendRow3);

            positionSubGroup.Controls.Add(positionGrid);
            positionSubGroup.Controls.Add(legendPanel);

            var screenSubGroup = new GroupBox
            {
                Text = "Alerta en Pantalla",
                Location = new Point(12, 146),
                Size = new Size(902, 126)
            };

            _screenChecksPanel = new Panel
            {
                Location = new Point(16, 24),
                Size = new Size(860, 40)
            };

            var identifyScreensButton = new Button
            {
                Text = "Identificar pantallas",
                Width = 190,
                Height = 30,
                Location = new Point(16, 78)
            };
            identifyScreensButton.Click += (_, _) => _onIdentifyScreens();

            screenSubGroup.Controls.Add(_screenChecksPanel);
            screenSubGroup.Controls.Add(identifyScreensButton);

            displayGroup.Controls.Add(positionSubGroup);
            displayGroup.Controls.Add(screenSubGroup);

            var developerGroup = new GroupBox
            {
                Text = "Desarrollador",
                Dock = DockStyle.Fill,
                Padding = new Padding(14)
            };

            var runAlertButton = new Button
            {
                Text = "Lanzar alerta del 100%",
                Width = 220,
                Height = 34,
                Location = new Point(20, 36)
            };
            runAlertButton.Click += (_, _) => _onRun100Alert();

            _test2Check = new CheckBox
            {
                Text = "Comprobar funcionamiento de detección de batería",
                AutoSize = true,
                Location = new Point(260, 45)
            };
            _test2Check.CheckedChanged += OnTest2CheckedChanged;

            var resetSettingsButton = new Button
            {
                Text = "Reiniciar configuraciones",
                Width = 220,
                Height = 34,
                Location = new Point(20, 80)
            };
            resetSettingsButton.Click += (_, _) => _onResetSettings();

            var resetAlertsButton = new Button
            {
                Text = "Reiniciar alertas",
                Width = 220,
                Height = 34,
                Location = new Point(20, 118)
            };
            resetAlertsButton.Click += (_, _) => _onResetAlerts();

            developerGroup.Controls.Add(runAlertButton);
            developerGroup.Controls.Add(_test2Check);
            developerGroup.Controls.Add(resetSettingsButton);
            developerGroup.Controls.Add(resetAlertsButton);

            if (_showDeveloperOptions)
            {
                Controls.Add(developerGroup);
            }
            else
            {
                _onSetTest2Enabled(false);
            }
            Controls.Add(displayGroup);
            Controls.Add(alertsGroup);
            ApplyClose100OptionsUi();
            ApplyOtherCloseOptionsUi();
            UpdateStatePathText();
            SetPreviewMode(PreviewMode.None);
            RebuildScreenChecks(new[] { 1 });
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            FormClosed += OnSettingsFormClosed;

            FormClosing += (_, _) =>
            {
                _onHideAllPreviews();
                ScreenIdentifyPopup.CloseIfOpen();
                SetPreviewMode(PreviewMode.None);
            };
        }

        public void SyncState(
            bool test2Enabled,
            int alertFontPixelSize,
            bool close100OnlyOnUnplug,
            bool close100OnClick,
            bool close100OnTimeout,
            int close100TimeoutSeconds,
            bool closeOtherOnClick,
            bool closeOtherOnTimeout,
            int closeOtherTimeoutSeconds,
            AlertPosition alertPosition,
            IReadOnlyList<int> selectedScreenNumbers)
        {
            _test2Check.CheckedChanged -= OnTest2CheckedChanged;
            _test2Check.Checked = _showDeveloperOptions && test2Enabled;
            _test2Check.CheckedChanged += OnTest2CheckedChanged;

            int clamped = Math.Clamp(alertFontPixelSize, (int)_fontSizeNumeric.Minimum, (int)_fontSizeNumeric.Maximum);
            _fontSizeNumeric.ValueChanged -= OnAlertFontSizeChanged;
            _fontSizeNumeric.Value = clamped;
            _fontSizeNumeric.ValueChanged += OnAlertFontSizeChanged;

            _closeOnlyOnUnplug100Check.CheckedChanged -= OnCloseOnlyOnUnplug100Changed;
            _closeOnClick100Check.CheckedChanged -= OnCloseOnClick100Changed;
            _closeOnTimeout100Check.CheckedChanged -= OnCloseOnTimeout100Changed;
            _timeoutSeconds100Numeric.ValueChanged -= OnTimeoutSeconds100Changed;
            _closeOnClickOtherCheck.CheckedChanged -= OnCloseOnClickOtherChanged;
            _closeOnTimeoutOtherCheck.CheckedChanged -= OnCloseOnTimeoutOtherChanged;
            _timeoutSecondsOtherNumeric.ValueChanged -= OnTimeoutSecondsOtherChanged;

            _closeOnlyOnUnplug100Check.Checked = close100OnlyOnUnplug;
            _closeOnClick100Check.Checked = close100OnClick;
            _closeOnTimeout100Check.Checked = close100OnTimeout;
            _timeoutSeconds100Numeric.Value = Math.Clamp(
                close100TimeoutSeconds,
                (int)_timeoutSeconds100Numeric.Minimum,
                (int)_timeoutSeconds100Numeric.Maximum);

            _closeOnClickOtherCheck.Checked = closeOtherOnClick;
            _closeOnTimeoutOtherCheck.Checked = closeOtherOnTimeout;
            _timeoutSecondsOtherNumeric.Value = Math.Clamp(
                closeOtherTimeoutSeconds,
                (int)_timeoutSecondsOtherNumeric.Minimum,
                (int)_timeoutSecondsOtherNumeric.Maximum);

            _closeOnlyOnUnplug100Check.CheckedChanged += OnCloseOnlyOnUnplug100Changed;
            _closeOnClick100Check.CheckedChanged += OnCloseOnClick100Changed;
            _closeOnTimeout100Check.CheckedChanged += OnCloseOnTimeout100Changed;
            _timeoutSeconds100Numeric.ValueChanged += OnTimeoutSeconds100Changed;
            _closeOnClickOtherCheck.CheckedChanged += OnCloseOnClickOtherChanged;
            _closeOnTimeoutOtherCheck.CheckedChanged += OnCloseOnTimeoutOtherChanged;
            _timeoutSecondsOtherNumeric.ValueChanged += OnTimeoutSecondsOtherChanged;
            ApplyClose100OptionsUi();
            ApplyOtherCloseOptionsUi();
            UpdateStatePathText();
            SetPositionSelection(alertPosition);
            RebuildScreenChecks(selectedScreenNumbers);
        }

        private void UpdateStatePathText()
        {
            string path;
            try
            {
                path = _onGetStatePath();
            }
            catch
            {
                path = "(No disponible)";
            }

            _statePathTextBox.Text = path;
            _statePathTextBox.SelectionStart = 0;
            _statePathTextBox.SelectionLength = 0;
        }

        private void OnTest2CheckedChanged(object? sender, EventArgs e)
        {
            _onSetTest2Enabled(_test2Check.Checked);
        }

        private void OnAlertFontSizeChanged(object? sender, EventArgs e)
        {
            _onSetAlertFontPixelSize((int)_fontSizeNumeric.Value);
        }

        private void OnCloseOnlyOnUnplug100Changed(object? sender, EventArgs e)
        {
            _onSetClose100OnlyOnUnplug(_closeOnlyOnUnplug100Check.Checked);
            ApplyClose100OptionsUi();
        }

        private void OnCloseOnClick100Changed(object? sender, EventArgs e)
        {
            _onSetClose100OnClick(_closeOnClick100Check.Checked);
            ApplyClose100OptionsUi();
        }

        private void OnCloseOnTimeout100Changed(object? sender, EventArgs e)
        {
            _onSetClose100OnTimeout(_closeOnTimeout100Check.Checked);
            ApplyClose100OptionsUi();
        }

        private void OnTimeoutSeconds100Changed(object? sender, EventArgs e)
        {
            _onSetClose100TimeoutSeconds((int)_timeoutSeconds100Numeric.Value);
        }

        private void OnCloseOnClickOtherChanged(object? sender, EventArgs e)
        {
            _onSetCloseOtherOnClick(_closeOnClickOtherCheck.Checked);
            ApplyOtherCloseOptionsUi();
        }

        private void OnCloseOnTimeoutOtherChanged(object? sender, EventArgs e)
        {
            _onSetCloseOtherOnTimeout(_closeOnTimeoutOtherCheck.Checked);
            ApplyOtherCloseOptionsUi();
        }

        private void OnTimeoutSecondsOtherChanged(object? sender, EventArgs e)
        {
            _onSetCloseOtherTimeoutSeconds((int)_timeoutSecondsOtherNumeric.Value);
        }

        private void OnPreviewBatteryClick(object? sender, EventArgs e)
        {
            if (_previewMode == PreviewMode.Battery)
            {
                _onHideAllPreviews();
                SetPreviewMode(PreviewMode.None);
                return;
            }

            _onHideAllPreviews();
            _onShowBatteryPreview();
            SetPreviewMode(PreviewMode.Battery);
        }

        private void OnPreviewFullClick(object? sender, EventArgs e)
        {
            if (_previewMode == PreviewMode.Full)
            {
                _onHideAllPreviews();
                SetPreviewMode(PreviewMode.None);
                return;
            }

            _onHideAllPreviews();
            _onShowFullPreview();
            SetPreviewMode(PreviewMode.Full);
        }

        private void SetPreviewMode(PreviewMode mode)
        {
            _previewMode = mode;
            _previewBatteryButton.Text = mode == PreviewMode.Battery ? "Ocultar alerta" : "Previsualizar alerta";
            _previewFullButton.Text = mode == PreviewMode.Full ? "Ocultar 100%" : "Previsualizar 100%";
        }

        private void RebuildScreenChecks(IReadOnlyList<int> selectedScreenNumbers)
        {
            _isSyncingScreenChecks = true;
            _screenChecksPanel.Controls.Clear();
            _screenChecks.Clear();

            Screen[] screens = Screen.AllScreens;
            int count = Math.Max(1, screens.Length);

            bool anySelected = false;
            int x = 0;
            for (int i = 1; i <= count; i++)
            {
                bool isSelected = ContainsNumber(selectedScreenNumbers, i);
                if (count == 1)
                    isSelected = true;

                var check = new CheckBox
                {
                    Text = i.ToString(),
                    AutoSize = true,
                    Checked = isSelected,
                    Enabled = count > 1,
                    Location = new Point(x, 8)
                };
                check.CheckedChanged += OnScreenCheckChanged;

                _screenChecks.Add(check);
                _screenChecksPanel.Controls.Add(check);
                anySelected |= check.Checked;
                x += 58;
            }

            if (!anySelected && _screenChecks.Count > 0)
                _screenChecks[0].Checked = true;

            _isSyncingScreenChecks = false;
            _onSetAlertScreens(GetCheckedScreenNumbers());
        }

        private void OnScreenCheckChanged(object? sender, EventArgs e)
        {
            if (_isSyncingScreenChecks || sender is not CheckBox changed)
                return;

            if (!changed.Checked && CountCheckedScreens() == 0)
            {
                _isSyncingScreenChecks = true;
                changed.Checked = true;
                _isSyncingScreenChecks = false;
                return;
            }

            _onSetAlertScreens(GetCheckedScreenNumbers());
        }

        private IReadOnlyList<int> GetCheckedScreenNumbers()
        {
            var selected = new List<int>();
            for (int i = 0; i < _screenChecks.Count; i++)
            {
                if (_screenChecks[i].Checked)
                    selected.Add(i + 1);
            }

            if (selected.Count == 0 && _screenChecks.Count > 0)
                selected.Add(1);

            return selected;
        }

        private int CountCheckedScreens()
        {
            int count = 0;
            for (int i = 0; i < _screenChecks.Count; i++)
            {
                if (_screenChecks[i].Checked)
                    count++;
            }

            return count;
        }

        private static bool ContainsNumber(IReadOnlyList<int> numbers, int value)
        {
            for (int i = 0; i < numbers.Count; i++)
            {
                if (numbers[i] == value)
                    return true;
            }

            return false;
        }

        private void OnDisplaySettingsChanged(object? sender, EventArgs e)
        {
            if (IsDisposed)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action(RefreshScreenChecksFromSystem));
                }
                catch (ObjectDisposedException)
                {
                    // Ignorar si la ventana se cerro mientras se propagaba el evento.
                }

                return;
            }

            RefreshScreenChecksFromSystem();
        }

        private void RefreshScreenChecksFromSystem()
        {
            if (IsDisposed)
                return;

            RebuildScreenChecks(GetCheckedScreenNumbers());
        }

        private void OnSettingsFormClosed(object? sender, FormClosedEventArgs e)
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        }

        private void OnPositionCheckChanged(object? sender, EventArgs e)
        {
            if (_isSyncingPositionChecks || sender is not CheckBox changed)
                return;

            if (!changed.Checked)
            {
                // Evita quedarse sin ninguna posicion seleccionada.
                if (Array.Exists(_positionChecks, c => c.Checked))
                    return;

                _isSyncingPositionChecks = true;
                changed.Checked = true;
                _isSyncingPositionChecks = false;
                return;
            }

            if (changed.Tag is not int selected)
                return;

            SetPositionSelection((AlertPosition)selected);
            _onSetAlertPosition((AlertPosition)selected);
        }

        private void SetPositionSelection(AlertPosition position)
        {
            _isSyncingPositionChecks = true;
            int selected = (int)position;
            for (int i = 0; i < _positionChecks.Length; i++)
                _positionChecks[i].Checked = (i + 1) == selected;
            _isSyncingPositionChecks = false;
        }

        private void ApplyClose100OptionsUi()
        {
            _closeOnClick100Check.Enabled = true;
            _closeOnTimeout100Check.Enabled = true;
            _timeoutSeconds100Numeric.Enabled = _closeOnTimeout100Check.Checked;
            _timeout100SuffixLabel.Enabled = _closeOnTimeout100Check.Checked;
        }

        private void ApplyOtherCloseOptionsUi()
        {
            _closeOnClickOtherCheck.Enabled = true;
            _closeOnTimeoutOtherCheck.Enabled = true;
            _timeoutSecondsOtherNumeric.Enabled = _closeOnTimeoutOtherCheck.Checked;
            _timeoutOtherSuffixLabel.Enabled = _closeOnTimeoutOtherCheck.Checked;

            _warningOtherLabel.Visible =
                !_closeOnClickOtherCheck.Checked &&
                !_closeOnTimeoutOtherCheck.Checked;
        }
    }

    internal sealed class AlertsForm : Form
    {
        private readonly Func<IReadOnlyList<ChargeAlertRule>> _getRules;
        private readonly Action<int> _onAddRule;
        private readonly Action<int, bool> _onSetEnabled;
        private readonly Action<int, bool> _onSetShowWhenPlugged;
        private readonly Action<int, bool> _onSetShowWhenUnplugged;
        private readonly Action<int> _onDeleteRule;
        private readonly Func<(int RedLimit, int GreenStart)> _getColorThresholds;
        private readonly Action<int, int> _onSetColorThresholds;
        private readonly NumericUpDown _percentNumeric;
        private readonly Panel _rulesPanel;
        private readonly DualThumbColorSlider _colorSlider;
        private readonly ToolTip _toolTip;
        private bool _isSyncingThresholds;

        public AlertsForm(
            Func<IReadOnlyList<ChargeAlertRule>> getRules,
            Action<int> onAddRule,
            Action<int, bool> onSetEnabled,
            Action<int, bool> onSetShowWhenPlugged,
            Action<int, bool> onSetShowWhenUnplugged,
            Action<int> onDeleteRule,
            Func<(int RedLimit, int GreenStart)> getColorThresholds,
            Action<int, int> onSetColorThresholds)
        {
            _getRules = getRules;
            _onAddRule = onAddRule;
            _onSetEnabled = onSetEnabled;
            _onSetShowWhenPlugged = onSetShowWhenPlugged;
            _onSetShowWhenUnplugged = onSetShowWhenUnplugged;
            _onDeleteRule = onDeleteRule;
            _getColorThresholds = getColorThresholds;
            _onSetColorThresholds = onSetColorThresholds;
            _toolTip = new ToolTip
            {
                ShowAlways = true
            };

            Text = "Alertas";
            Icon = AppIconProvider.Get();
            ShowIcon = true;
            ShowInTaskbar = true;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 590);

            var percentLabel = new Label
            {
                Text = "Porcentaje:",
                AutoSize = true,
                Location = new Point(16, 20)
            };

            _percentNumeric = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 100,
                Value = 100,
                Width = 90,
                Location = new Point(140, 16)
            };

            var addButton = new Button
            {
                Text = "Agregar",
                Width = 120,
                Height = 36,
                Location = new Point(246, 12)
            };
            addButton.Click += (_, _) =>
            {
                _onAddRule((int)_percentNumeric.Value);
                SyncRules(_getRules());
            };

            _rulesPanel = new Panel
            {
                AutoScroll = true,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(16, 62),
                Size = new Size(728, 360)
            };

            _colorSlider = new DualThumbColorSlider
            {
                Location = new Point(16, 436),
                Size = new Size(728, 76)
            };
            _colorSlider.ValueChanged += (_, _) =>
            {
                if (_isSyncingThresholds)
                    return;

                _onSetColorThresholds(_colorSlider.LowerValue, _colorSlider.UpperValue);
                SyncRules(_getRules());
            };

            var label0 = new Label
            {
                Text = "0%",
                AutoSize = true,
                Location = new Point(_colorSlider.Left, _colorSlider.Bottom + 2)
            };

            var label50 = new Label
            {
                Text = "50%",
                AutoSize = true,
                Location = new Point(_colorSlider.Left + (_colorSlider.Width / 2) - 12, _colorSlider.Bottom + 2)
            };

            var label100 = new Label
            {
                Text = "100%",
                AutoSize = true,
                Location = new Point(_colorSlider.Right - 32, _colorSlider.Bottom + 2)
            };

            Controls.Add(percentLabel);
            Controls.Add(_percentNumeric);
            Controls.Add(addButton);
            Controls.Add(_rulesPanel);
            Controls.Add(_colorSlider);
            Controls.Add(label0);
            Controls.Add(label50);
            Controls.Add(label100);

            SyncThresholdsFromState();
        }

        public void SyncRules(IReadOnlyList<ChargeAlertRule> rules)
        {
            var thresholds = _getColorThresholds();
            SyncThresholdsFromState();

            _rulesPanel.SuspendLayout();
            _rulesPanel.Controls.Clear();

            int y = 8;
            int panelUsableWidth = _rulesPanel.ClientSize.Width - 20 - SystemInformation.VerticalScrollBarWidth;
            int rowWidth = Math.Max(620, panelUsableWidth);
            for (int i = 0; i < rules.Count; i++)
            {
                ChargeAlertRule rule = rules[i];
                var row = new Panel
                {
                    Location = new Point(8, y),
                    Size = new Size(rowWidth, 52)
                };

                var check = new CheckBox
                {
                    Checked = rule.Enabled,
                    AutoSize = true,
                    Location = new Point(2, 10)
                };
                int percentage = rule.Percentage;
                check.CheckedChanged += (_, _) => _onSetEnabled(percentage, check.Checked);

                Color chipBack = AlertColorPalette.GetBackgroundColor(rule.Percentage, thresholds.RedLimit, thresholds.GreenStart);
                Color chipFore = AlertColorPalette.GetForegroundColor(chipBack);
                var valueChip = new Label
                {
                    Text = $"{rule.Percentage}%",
                    AutoSize = true,
                    Location = new Point(30, 9),
                    BackColor = chipBack,
                    ForeColor = chipFore,
                    Padding = new Padding(4, 2, 4, 2)
                };

                row.Controls.Add(check);
                row.Controls.Add(valueChip);

                if (rule.Percentage != 100)
                {
                    int deleteLeft = rule.CanDelete ? rowWidth - 42 : rowWidth - 8;
                    int optionsStart = valueChip.Right + 14;
                    int optionsEnd = deleteLeft - 8;
                    int optionsWidth = Math.Max(210, optionsEnd - optionsStart);
                    int third = optionsWidth / 3;
                    int powerThirdStart = optionsStart + (third * 2);
                    int powerGroupWidth = 112;
                    int powerGroupX = powerThirdStart + Math.Max(0, (third - powerGroupWidth) / 2);
                    int maxPowerGroupX = optionsEnd - powerGroupWidth;
                    if (powerGroupX > maxPowerGroupX)
                        powerGroupX = maxPowerGroupX;
                    if (powerGroupX < optionsStart + third + 10)
                        powerGroupX = optionsStart + third + 10;

                    var showPluggedCheck = new CheckBox
                    {
                        AutoSize = false,
                        Size = new Size(22, 24),
                        CheckAlign = ContentAlignment.MiddleCenter,
                        Checked = rule.ShowWhenPlugged,
                        Location = new Point(powerGroupX, 13)
                    };
                    _toolTip.SetToolTip(showPluggedCheck, "Muestra alerta al subir cuando el equipo esta conectado.");
                    showPluggedCheck.CheckedChanged += (_, _) => _onSetShowWhenPlugged(percentage, showPluggedCheck.Checked);
                    Control pluggedLabel = CreatePlugIconControl(
                        showPluggedCheck,
                        new Point(showPluggedCheck.Right + 4, 14),
                        "Muestra alerta al subir cuando el equipo esta conectado.");

                    var showOnBatteryCheck = new CheckBox
                    {
                        AutoSize = false,
                        Size = new Size(22, 24),
                        CheckAlign = ContentAlignment.MiddleCenter,
                        Checked = rule.ShowWhenUnplugged,
                        Location = new Point(showPluggedCheck.Right + 62, 13)
                    };
                    _toolTip.SetToolTip(showOnBatteryCheck, "Muestra alerta al bajar cuando el equipo esta desconectado.");
                    showOnBatteryCheck.CheckedChanged += (_, _) => _onSetShowWhenUnplugged(percentage, showOnBatteryCheck.Checked);
                    var batteryLabel = CreateSymbolLabel(
                        "🔋",
                        new Point(showOnBatteryCheck.Right + 2, 14),
                        new Font("Segoe UI Emoji", 10f, FontStyle.Regular),
                        showOnBatteryCheck,
                        "Muestra alerta al bajar cuando el equipo esta desconectado.");

                    row.Controls.Add(showPluggedCheck);
                    row.Controls.Add(pluggedLabel);
                    row.Controls.Add(showOnBatteryCheck);
                    row.Controls.Add(batteryLabel);
                }

                if (rule.CanDelete)
                {
                    var deleteButton = new Button
                    {
                        Text = "X",
                        Width = 34,
                        Height = 30,
                        Location = new Point(rowWidth - 42, 5),
                        FlatStyle = FlatStyle.Standard,
                        ForeColor = Color.FromArgb(200, 30, 30)
                    };
                    deleteButton.Click += (_, _) =>
                    {
                        _onDeleteRule(percentage);
                        SyncRules(_getRules());
                    };
                    row.Controls.Add(deleteButton);
                }
                _rulesPanel.Controls.Add(row);
                y += 56;
            }

            _rulesPanel.ResumeLayout();
        }

        private void SyncThresholdsFromState()
        {
            var thresholds = _getColorThresholds();
            _isSyncingThresholds = true;
            _colorSlider.SetValues(thresholds.RedLimit, thresholds.GreenStart, raiseEvent: false);
            _isSyncingThresholds = false;
        }

        private Label CreateSymbolLabel(string symbol, Point location, Font font, CheckBox ownerCheck, string tooltipText)
        {
            var label = new Label
            {
                Text = symbol,
                AutoSize = true,
                Font = font,
                Location = location,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            void SyncLabelColor()
            {
                label.ForeColor = ownerCheck.Checked
                    ? Color.FromArgb(0, 120, 215)
                    : Color.FromArgb(40, 40, 40);
            }

            SyncLabelColor();
            ownerCheck.CheckedChanged += (_, _) => SyncLabelColor();
            label.Click += (_, _) => ownerCheck.Checked = !ownerCheck.Checked;
            _toolTip.SetToolTip(label, tooltipText);
            return label;
        }

        private Control CreatePlugIconControl(CheckBox ownerCheck, Point location, string tooltipText)
        {
            var icon = new PictureBox
            {
                Location = location,
                Size = new Size(16, 16),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            icon.Paint += (_, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Color ink = ownerCheck.Checked
                    ? Color.FromArgb(0, 120, 215)
                    : Color.Black;
                using var pen = new Pen(ink, 1.6f);

                // Icono enchufe compacto negro (estilo previo).
                g.DrawRectangle(pen, 4, 5, 8, 6);
                g.DrawLine(pen, 6, 2, 6, 5);
                g.DrawLine(pen, 10, 2, 10, 5);
                g.DrawLine(pen, 8, 11, 8, 14);
            };

            ownerCheck.CheckedChanged += (_, _) => icon.Invalidate();
            icon.Click += (_, _) => ownerCheck.Checked = !ownerCheck.Checked;
            _toolTip.SetToolTip(icon, tooltipText);
            return icon;
        }
    }

    internal sealed class DualThumbColorSlider : Control
    {
        private const int TrackPadding = 16;
        private const int TrackHeight = 8;
        private const int ThumbRadius = 9;

        private int _lowerValue = 20;
        private int _upperValue = 81;
        private DragHandle _dragHandle = DragHandle.None;

        public int Minimum { get; set; } = 0;
        public int Maximum { get; set; } = 100;
        public int LowerValue => _lowerValue;
        public int UpperValue => _upperValue;

        public event EventHandler? ValueChanged;

        private enum DragHandle
        {
            None,
            Lower,
            Upper
        }

        public DualThumbColorSlider()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            Cursor = Cursors.Hand;
            BackColor = SystemColors.Control;
        }

        public void SetValues(int lower, int upper, bool raiseEvent)
        {
            int min = Math.Clamp(Math.Min(lower, upper), Minimum, Maximum);
            int max = Math.Clamp(Math.Max(lower, upper), Minimum, Maximum);
            if (min == _lowerValue && max == _upperValue)
                return;

            _lowerValue = min;
            _upperValue = max;
            Invalidate();

            if (raiseEvent)
                ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            int lowerX = ValueToX(_lowerValue);
            int upperX = ValueToX(_upperValue);
            int lowerDistance = Math.Abs(e.X - lowerX);
            int upperDistance = Math.Abs(e.X - upperX);

            if (lowerDistance <= upperDistance)
                _dragHandle = DragHandle.Lower;
            else
                _dragHandle = DragHandle.Upper;

            Capture = true;
            UpdateFromMouse(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragHandle == DragHandle.None)
                return;

            UpdateFromMouse(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragHandle = DragHandle.None;
            Capture = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int left = TrackPadding;
            int right = Width - TrackPadding;
            int trackY = 36;
            int lowerX = ValueToX(_lowerValue);
            int upperX = ValueToX(_upperValue);

            using var redBrush = new SolidBrush(AlertColorPalette.Red);
            using var yellowBrush = new SolidBrush(AlertColorPalette.Yellow);
            using var greenBrush = new SolidBrush(AlertColorPalette.Green);
            using var borderPen = new Pen(Color.FromArgb(35, 35, 35), 1f);

            DrawSegment(g, redBrush, left, lowerX, trackY);
            DrawSegment(g, yellowBrush, lowerX, upperX, trackY);
            DrawSegment(g, greenBrush, upperX, right, trackY);

            DrawThumb(g, lowerX, trackY, borderPen);
            DrawThumb(g, upperX, trackY, borderPen);

            using var valueFont = new Font("Consolas", 8f, FontStyle.Bold);
            if (Math.Abs(lowerX - upperX) < 34)
            {
                DrawValue(g, valueFont, $"{_lowerValue}%", lowerX - 20, trackY - 26, Color.Black);
                DrawValue(g, valueFont, $"{_upperValue}%", upperX + 6, trackY - 26, Color.Black);
            }
            else
            {
                DrawValue(g, valueFont, $"{_lowerValue}%", lowerX - 12, trackY - 26, Color.Black);
                DrawValue(g, valueFont, $"{_upperValue}%", upperX - 12, trackY - 26, Color.Black);
            }
        }

        private void UpdateFromMouse(int mouseX)
        {
            int value = XToValue(mouseX);
            if (_dragHandle == DragHandle.Lower)
            {
                SetValues(Math.Min(value, _upperValue), _upperValue, raiseEvent: true);
            }
            else if (_dragHandle == DragHandle.Upper)
            {
                SetValues(_lowerValue, Math.Max(value, _lowerValue), raiseEvent: true);
            }
        }

        private int ValueToX(int value)
        {
            int left = TrackPadding;
            int right = Width - TrackPadding;
            if (right <= left || Maximum <= Minimum)
                return left;

            double ratio = (value - Minimum) / (double)(Maximum - Minimum);
            return left + (int)Math.Round((right - left) * ratio);
        }

        private int XToValue(int x)
        {
            int left = TrackPadding;
            int right = Width - TrackPadding;
            if (right <= left || Maximum <= Minimum)
                return Minimum;

            double ratio = (x - left) / (double)(right - left);
            ratio = Math.Clamp(ratio, 0d, 1d);
            return Math.Clamp(Minimum + (int)Math.Round((Maximum - Minimum) * ratio), Minimum, Maximum);
        }

        private static void DrawSegment(Graphics g, Brush brush, int x1, int x2, int y)
        {
            int start = Math.Min(x1, x2);
            int width = Math.Abs(x2 - x1);
            if (width <= 0)
                return;

            g.FillRectangle(brush, start, y - (TrackHeight / 2), width, TrackHeight);
        }

        private static void DrawThumb(Graphics g, int x, int y, Pen borderPen)
        {
            var rect = new Rectangle(x - ThumbRadius, y - ThumbRadius, ThumbRadius * 2, ThumbRadius * 2);
            using var fill = new SolidBrush(Color.White);
            g.FillEllipse(fill, rect);
            g.DrawEllipse(borderPen, rect);
        }

        private static void DrawValue(Graphics g, Font font, string text, int x, int y, Color color)
        {
            using var brush = new SolidBrush(color);
            g.DrawString(text, font, brush, x, y);
        }
    }

    internal sealed class CustomChargePopup : Form
    {
        private static readonly Dictionary<string, CustomChargePopup> CurrentByScreen = new(StringComparer.OrdinalIgnoreCase);

        private readonly System.Windows.Forms.Timer _closeTimer;
        private readonly string _screenDeviceName;
        private readonly EventHandler _closeClickHandler;
        private readonly MouseEventHandler _closeMouseUpHandler;
        private string _text;
        private int _pixelScale = 5;
        private int _preferredPixelSize;
        private AlertPosition _position;
        private bool _allowClickToClose;
        private int? _timeoutSeconds;
        private Color _textColor;

        private CustomChargePopup(
            string text,
            int preferredPixelSize,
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

            _screenDeviceName = screenDeviceName;
            _text = text;
            _preferredPixelSize = preferredPixelSize;
            _position = position;
            _textColor = textColor;
            BackColor = backgroundColor;
            Opacity = 0.98;

            _closeClickHandler = (_, _) => Close();
            _closeMouseUpHandler = (_, _) => Close();
            ResizeAndPosition(_text);
            ApplyClickCloseRule(allowClickToClose);

            _closeTimer = new System.Windows.Forms.Timer();
            _closeTimer.Tick += (_, _) =>
            {
                _closeTimer.Stop();
                Close();
            };
            ApplyTimeoutRule(timeoutSeconds);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _closeTimer.Stop();
            _closeTimer.Dispose();
            CurrentByScreen.Remove(_screenDeviceName);
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var textBounds = Rectangle.Inflate(ClientRectangle, -14, -12);
            PixelFontRenderer.DrawCentered(e.Graphics, _text, _textColor, textBounds, _pixelScale);
        }

        private void ResizeAndPosition(string text)
        {
            var wa = ScreenSelectionHelper.GetWorkingArea(_screenDeviceName);

            int scale = Math.Max(2, _preferredPixelSize);
            Size textSize = PixelFontRenderer.Measure(text, scale);
            int width = textSize.Width + 36;
            int height = textSize.Height + 28;

            int maxWidth = wa.Width - 24;
            if (width > maxWidth)
            {
                scale = PixelFontRenderer.FitPixelSize(
                    text,
                    maxWidth - 36,
                    Math.Max(36, wa.Height - 80),
                    spacingUnits: 1,
                    minPixelSize: 2,
                    maxPixelSize: Math.Max(2, _preferredPixelSize));
                textSize = PixelFontRenderer.Measure(text, scale);
                width = textSize.Width + 36;
                height = textSize.Height + 28;
            }

            width = Math.Min(width, maxWidth);
            _pixelScale = scale;
            Size = new Size(width, height);
            Location = AlertPositioning.GetLocation(wa, Size, _position);
            Invalidate();
        }

        private void UpdatePopup(
            string text,
            int? timeoutSeconds,
            int preferredPixelSize,
            AlertPosition position,
            bool allowClickToClose,
            Color backgroundColor,
            Color textColor)
        {
            _text = text;
            _preferredPixelSize = preferredPixelSize;
            _position = position;
            _textColor = textColor;
            BackColor = backgroundColor;
            ResizeAndPosition(text);
            ApplyClickCloseRule(allowClickToClose);
            ApplyTimeoutRule(timeoutSeconds);
        }

        private void ApplyTimeoutRule(int? timeoutSeconds)
        {
            _timeoutSeconds = timeoutSeconds;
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

        public static void ShowOrUpdate(
            string text,
            int? timeoutSeconds,
            int preferredPixelSize,
            AlertPosition position,
            bool allowClickToClose,
            IReadOnlyList<string> targetScreens,
            Color backgroundColor,
            Color textColor)
        {
            List<string> screens = ScreenSelectionHelper.NormalizeSelection(targetScreens);
            CloseScreensNotIn(screens);

            for (int i = 0; i < screens.Count; i++)
            {
                string screenDevice = screens[i];
                if (CurrentByScreen.TryGetValue(screenDevice, out CustomChargePopup? popup) && !popup.IsDisposed)
                {
                    popup.UpdatePopup(
                        text,
                        timeoutSeconds,
                        preferredPixelSize,
                        position,
                        allowClickToClose,
                        backgroundColor,
                        textColor);
                    popup.BringToFront();
                    popup.Activate();
                    continue;
                }

                popup = new CustomChargePopup(
                    text,
                    preferredPixelSize,
                    position,
                    allowClickToClose,
                    timeoutSeconds,
                    screenDevice,
                    backgroundColor,
                    textColor);
                CurrentByScreen[screenDevice] = popup;
                popup.Show();
            }
        }

        public static void UpdateFontSizeIfOpen(int preferredPixelSize)
        {
            foreach (var pair in CurrentByScreen)
            {
                CustomChargePopup popup = pair.Value;
                if (popup.IsDisposed)
                    continue;

                popup._preferredPixelSize = preferredPixelSize;
                popup.ResizeAndPosition(popup._text);
            }
        }

        public static void UpdatePositionIfOpen(AlertPosition position)
        {
            foreach (var pair in CurrentByScreen)
            {
                CustomChargePopup popup = pair.Value;
                if (popup.IsDisposed)
                    continue;

                popup._position = position;
                popup.ResizeAndPosition(popup._text);
            }
        }

        public static void UpdateScreensIfOpen(IReadOnlyList<string> targetScreens)
        {
            if (CurrentByScreen.Count == 0)
                return;

            List<string> screens = ScreenSelectionHelper.NormalizeSelection(targetScreens);
            CloseScreensNotIn(screens);

            CustomChargePopup? template = null;
            foreach (var pair in CurrentByScreen)
            {
                if (!pair.Value.IsDisposed)
                {
                    template = pair.Value;
                    break;
                }
            }

            if (template is null)
                return;

            for (int i = 0; i < screens.Count; i++)
            {
                string screenDevice = screens[i];
                if (CurrentByScreen.ContainsKey(screenDevice))
                    continue;

                var popup = new CustomChargePopup(
                    template._text,
                    template._preferredPixelSize,
                    template._position,
                    template._allowClickToClose,
                    template._timeoutSeconds,
                    screenDevice,
                    template.BackColor,
                    template._textColor);
                CurrentByScreen[screenDevice] = popup;
                popup.Show();
            }
        }

        public static void CloseIfOpen()
        {
            var snapshot = new List<CustomChargePopup>(CurrentByScreen.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!snapshot[i].IsDisposed)
                    snapshot[i].Close();
            }

            CurrentByScreen.Clear();
        }

        private static void CloseScreensNotIn(IReadOnlyList<string> targetScreens)
        {
            var toClose = new List<CustomChargePopup>();
            foreach (var pair in CurrentByScreen)
            {
                if (!ContainsDevice(targetScreens, pair.Key))
                    toClose.Add(pair.Value);
            }

            for (int i = 0; i < toClose.Count; i++)
            {
                if (!toClose[i].IsDisposed)
                    toClose[i].Close();
            }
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
    }

    internal static class AppIconProvider
    {
        public static Icon Get()
        {
            // Prioriza el icono embebido para que funcione aun si solo se distribuye el .exe.
            string[] resourceNames = typeof(AppIconProvider).Assembly.GetManifestResourceNames();
            for (int i = 0; i < resourceNames.Length; i++)
            {
                string resourceName = resourceNames[i];
                if (!resourceName.EndsWith("battery-8bit.ico", StringComparison.OrdinalIgnoreCase))
                    continue;

                using Stream? stream = typeof(AppIconProvider).Assembly.GetManifestResourceStream(resourceName);
                if (stream is null)
                    continue;

                using var loadedFromResource = new Icon(stream);
                return (Icon)loadedFromResource.Clone();
            }

            string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "battery-8bit.ico");
            if (File.Exists(iconPath))
            {
                using var loadedFromFile = new Icon(iconPath);
                return (Icon)loadedFromFile.Clone();
            }

            return SystemIcons.Application;
        }
    }

    internal sealed class PowerSettingListener : NativeWindow, IDisposable
    {
        private const int WM_POWERBROADCAST = 0x0218;
        private const int PBT_POWERSETTINGCHANGE = 0x8013;
        private const int DEVICE_NOTIFY_WINDOW_HANDLE = 0x00000000;

        private static readonly Guid GuidBatteryPercentageRemaining = new("A7AD8041-B45A-4CAE-87A3-EECBB468A9E1");
        private static readonly Guid GuidAcDcPowerSource = new("5D3E9A59-E9D5-4B00-A6BD-FF34FF516548");

        private IntPtr _batteryNotifyHandle = IntPtr.Zero;
        private IntPtr _acDcNotifyHandle = IntPtr.Zero;
        private bool _disposed;

        public event EventHandler? PowerChanged;

        public PowerSettingListener()
        {
            CreateHandle(new CreateParams());

            _batteryNotifyHandle = Register(GuidBatteryPercentageRemaining);
            _acDcNotifyHandle = Register(GuidAcDcPowerSource);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_POWERBROADCAST &&
                m.WParam.ToInt32() == PBT_POWERSETTINGCHANGE &&
                IsTrackedNotification(m.LParam))
            {
                PowerChanged?.Invoke(this, EventArgs.Empty);
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            Unregister(ref _batteryNotifyHandle);
            Unregister(ref _acDcNotifyHandle);

            if (Handle != IntPtr.Zero)
                DestroyHandle();

            GC.SuppressFinalize(this);
        }

        private static bool IsTrackedNotification(IntPtr lParam)
        {
            if (lParam == IntPtr.Zero)
                return false;

            var setting = Marshal.PtrToStructure<POWERBROADCAST_SETTING_HEADER>(lParam);
            return setting.PowerSetting == GuidBatteryPercentageRemaining ||
                   setting.PowerSetting == GuidAcDcPowerSource;
        }

        private IntPtr Register(Guid guid)
        {
            IntPtr handle = RegisterPowerSettingNotification(Handle, ref guid, DEVICE_NOTIFY_WINDOW_HANDLE);
            if (handle == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "No se pudo registrar notificacion de energia.");

            return handle;
        }

        private static void Unregister(ref IntPtr handle)
        {
            if (handle == IntPtr.Zero)
                return;

            UnregisterPowerSettingNotification(handle);
            handle = IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POWERBROADCAST_SETTING_HEADER
        {
            public Guid PowerSetting;
            public uint DataLength;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr RegisterPowerSettingNotification(
            IntPtr hRecipient,
            ref Guid powerSettingGuid,
            int flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterPowerSettingNotification(IntPtr handle);
    }

    internal static class PowerStatusReader
    {
        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps);

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;       // 0=offline,1=online,255=unknown
            public byte BatteryFlag;
            public byte BatteryLifePercent; // 0-100, 255=unknown
            public byte SystemStatusFlag;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        public static (int BatteryPercent, bool IsPlugged) GetStatus()
        {
            if (!GetSystemPowerStatus(out var s))
                return (0, false);

            int pct = (s.BatteryLifePercent == 255) ? 0 : s.BatteryLifePercent;
            bool plugged = s.ACLineStatus == 1;
            return (pct, plugged);
        }
    }

    internal static class PixelFontRenderer
    {
        private const int GlyphWidth = 5;
        private const int GlyphHeight = 7;

        private static readonly IReadOnlyDictionary<char, string[]> Glyphs =
            new Dictionary<char, string[]>
            {
                [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" },
                ['?'] = new[] { "01110", "10001", "00010", "00100", "00100", "00000", "00100" },
                ['%'] = new[] { "11001", "11010", "00100", "01000", "10110", "00110", "00000" },
                ['0'] = new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
                ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
                ['2'] = new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
                ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
                ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
                ['5'] = new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
                ['6'] = new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" },
                ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
                ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
                ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00010", "11100" },
                ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
                ['Á'] = new[] { "00100", "01110", "10001", "11111", "10001", "10001", "10001" },
                ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
                ['C'] = new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" },
                ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
                ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
                ['É'] = new[] { "00100", "11111", "10000", "11110", "10000", "10000", "11111" },
                ['G'] = new[] { "01111", "10000", "10000", "10111", "10001", "10001", "01110" },
                ['I'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" },
                ['Í'] = new[] { "00100", "11111", "00100", "00100", "00100", "00100", "11111" },
                ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
                ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
                ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
                ['Ó'] = new[] { "00100", "01110", "10001", "10001", "10001", "10001", "01110" },
                ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
                ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
                ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
                ['Ú'] = new[] { "00100", "10001", "10001", "10001", "10001", "10001", "01110" }
            };

        public static Size Measure(string text, int pixelSize, int spacingUnits = 1)
        {
            text ??= string.Empty;
            if (text.Length == 0)
                return new Size(0, 0);

            int widthUnits = (text.Length * GlyphWidth) + ((text.Length - 1) * spacingUnits);
            return new Size(widthUnits * pixelSize, GlyphHeight * pixelSize);
        }

        public static int FitPixelSize(
            string text,
            int maxWidth,
            int maxHeight,
            int spacingUnits = 1,
            int minPixelSize = 1,
            int maxPixelSize = 16)
        {
            text ??= string.Empty;
            if (text.Length == 0)
                return minPixelSize;

            int widthUnits = (text.Length * GlyphWidth) + ((text.Length - 1) * spacingUnits);
            int sizeByWidth = Math.Max(1, maxWidth / Math.Max(1, widthUnits));
            int sizeByHeight = Math.Max(1, maxHeight / GlyphHeight);

            int fit = Math.Min(sizeByWidth, sizeByHeight);
            return Math.Clamp(fit, minPixelSize, maxPixelSize);
        }

        public static void Draw(
            Graphics graphics,
            string text,
            Color color,
            Point origin,
            int pixelSize,
            int spacingUnits = 1)
        {
            text ??= string.Empty;
            if (text.Length == 0)
                return;

            using var brush = new SolidBrush(color);
            int cursorX = origin.X;

            foreach (char raw in text)
            {
                char ch = Normalize(raw);
                if (!Glyphs.TryGetValue(ch, out var glyph))
                    glyph = Glyphs['?'];

                for (int row = 0; row < GlyphHeight; row++)
                {
                    string rowData = glyph[row];
                    for (int col = 0; col < GlyphWidth; col++)
                    {
                        if (rowData[col] != '1')
                            continue;

                        graphics.FillRectangle(
                            brush,
                            cursorX + (col * pixelSize),
                            origin.Y + (row * pixelSize),
                            pixelSize,
                            pixelSize);
                    }
                }

                cursorX += (GlyphWidth + spacingUnits) * pixelSize;
            }
        }

        public static void DrawCentered(
            Graphics graphics,
            string text,
            Color color,
            Rectangle bounds,
            int pixelSize,
            int spacingUnits = 1)
        {
            Size size = Measure(text, pixelSize, spacingUnits);
            int x = bounds.X + ((bounds.Width - size.Width) / 2);
            int y = bounds.Y + ((bounds.Height - size.Height) / 2);
            Draw(graphics, text, color, new Point(x, y), pixelSize, spacingUnits);
        }

        private static char Normalize(char ch)
        {
            char up = char.ToUpperInvariant(ch);
            return up switch
            {
                'À' or 'Ä' or 'Â' => 'Á',
                'È' or 'Ë' or 'Ê' => 'É',
                'Ì' or 'Ï' or 'Î' => 'Í',
                'Ò' or 'Ö' or 'Ô' => 'Ó',
                'Ù' or 'Ü' or 'Û' => 'Ú',
                'Ñ' => 'N',
                _ => up
            };
        }
    }

    internal static class BatteryTrayIconFactory
    {
        public static Icon Create(int percent, Color numberColor)
        {
            using var bitmap = new Bitmap(64, 64);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);

                string numberText = percent.ToString();
                var bounds = new Rectangle(2, 2, 60, 60);

                int numberScale = PixelFontRenderer.FitPixelSize(
                    numberText,
                    bounds.Width - 8,
                    bounds.Height - 8,
                    spacingUnits: 1,
                    minPixelSize: 5,
                    maxPixelSize: 12);

                Size numberSize = PixelFontRenderer.Measure(numberText, numberScale);
                int numberX = bounds.X + ((bounds.Width - numberSize.Width) / 2);
                int numberY = bounds.Y + ((bounds.Height - numberSize.Height) / 2);

                Color shadowColor = Color.FromArgb(215, 0, 0, 0);
                PixelFontRenderer.Draw(graphics, numberText, shadowColor, new Point(numberX + 1, numberY + 1), numberScale);
                PixelFontRenderer.Draw(graphics, numberText, numberColor, new Point(numberX, numberY), numberScale);
            }

            IntPtr hIcon = bitmap.GetHicon();
            try
            {
                using Icon fromHandle = Icon.FromHandle(hIcon);
                return (Icon)fromHandle.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }

    internal sealed class ScreenIdentifyPopup : Form
    {
        private static readonly List<ScreenIdentifyPopup> Current = new();

        private readonly string _text;
        private readonly System.Windows.Forms.Timer _timer;

        private ScreenIdentifyPopup(string text, Rectangle workingArea)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(30, 30, 30);
            Opacity = 0.94;
            Cursor = Cursors.Hand;

            _text = text;

            const int width = 190;
            const int height = 140;
            Size = new Size(width, height);
            Location = new Point(
                workingArea.Left + ((workingArea.Width - width) / 2),
                workingArea.Top + ((workingArea.Height - height) / 2));

            Click += (_, _) => CloseIfOpen();
            MouseUp += (_, _) => CloseIfOpen();

            _timer = new System.Windows.Forms.Timer { Interval = 10000 };
            _timer.Tick += (_, _) =>
            {
                _timer.Stop();
                CloseIfOpen();
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var bounds = Rectangle.Inflate(ClientRectangle, -16, -16);
            int pixelSize = PixelFontRenderer.FitPixelSize(_text, bounds.Width, bounds.Height, minPixelSize: 6, maxPixelSize: 12);
            PixelFontRenderer.DrawCentered(e.Graphics, _text, Color.White, bounds, pixelSize);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            Current.Remove(this);
            base.OnFormClosed(e);
        }

        public static void ShowAll()
        {
            CloseIfOpen();

            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                var popup = new ScreenIdentifyPopup((i + 1).ToString(), screens[i].WorkingArea);
                Current.Add(popup);
                popup.Show();
            }
        }

        public static void CloseIfOpen()
        {
            var snapshot = new List<ScreenIdentifyPopup>(Current);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!snapshot[i].IsDisposed)
                    snapshot[i].Close();
            }

            Current.Clear();
        }
    }

    internal sealed class YellowTestPopup : Form
    {
        private static readonly Dictionary<string, YellowTestPopup> CurrentByScreen = new(StringComparer.OrdinalIgnoreCase);

        private readonly System.Windows.Forms.Timer _closeAt99Timer;
        private readonly string _screenDeviceName;
        private readonly EventHandler _closeClickHandler;
        private readonly MouseEventHandler _closeMouseUpHandler;
        private string _text;
        private int _pixelScale = 5;
        private int _preferredPixelSize;
        private AlertPosition _position;
        private bool _allowClickToClose;
        private int? _timeoutSeconds;

        private YellowTestPopup(
            string text,
            int preferredPixelSize,
            AlertPosition position,
            bool allowClickToClose,
            string screenDeviceName)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;

            BackColor = Color.FromArgb(255, 214, 10); // amarillo
            Opacity = 0.98;

            _screenDeviceName = screenDeviceName;
            _text = text;
            _preferredPixelSize = preferredPixelSize;
            _position = position;
            _closeClickHandler = (_, _) => Close();
            _closeMouseUpHandler = (_, _) => Close();
            ResizeAndPosition(_text);
            ApplyClickCloseRule(allowClickToClose);

            _closeAt99Timer = new System.Windows.Forms.Timer { Interval = 5000 };
            _closeAt99Timer.Tick += (_, _) =>
            {
                _closeAt99Timer.Stop();
                Close();
            };
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _closeAt99Timer.Stop();
            _closeAt99Timer.Dispose();
            CurrentByScreen.Remove(_screenDeviceName);
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var textBounds = Rectangle.Inflate(ClientRectangle, -14, -12);
            PixelFontRenderer.DrawCentered(e.Graphics, _text, Color.Black, textBounds, _pixelScale);
        }

        private void ResizeAndPosition(string text)
        {
            var wa = ScreenSelectionHelper.GetWorkingArea(_screenDeviceName);

            int scale = Math.Max(2, _preferredPixelSize);
            Size textSize = PixelFontRenderer.Measure(text, scale);
            int width = textSize.Width + 36;
            int height = textSize.Height + 28;

            int maxWidth = wa.Width - 24;
            if (width > maxWidth)
            {
                scale = PixelFontRenderer.FitPixelSize(
                    text,
                    maxWidth - 36,
                    Math.Max(36, wa.Height - 80),
                    spacingUnits: 1,
                    minPixelSize: 2,
                    maxPixelSize: Math.Max(2, _preferredPixelSize));
                textSize = PixelFontRenderer.Measure(text, scale);
                width = textSize.Width + 36;
                height = textSize.Height + 28;
            }

            width = Math.Min(width, maxWidth);
            _pixelScale = scale;
            Size = new Size(width, height);
            Location = AlertPositioning.GetLocation(wa, Size, _position);
            Invalidate();
        }

        private void UpdateTextAndAutoCloseRule(
            string text,
            int? timeoutSeconds,
            int preferredPixelSize,
            AlertPosition position,
            bool allowClickToClose)
        {
            _text = text;
            _preferredPixelSize = preferredPixelSize;
            _position = position;
            ResizeAndPosition(text);
            ApplyClickCloseRule(allowClickToClose);
            ApplyAutoCloseRule(timeoutSeconds);
        }

        private void ApplyAutoCloseRule(int? timeoutSeconds)
        {
            _timeoutSeconds = timeoutSeconds;
            if (timeoutSeconds is > 0)
            {
                _closeAt99Timer.Stop();
                _closeAt99Timer.Interval = timeoutSeconds.Value * 1000;
                _closeAt99Timer.Start();
            }
            else
            {
                _closeAt99Timer.Stop();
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

        public static void ShowOrUpdate(
            string text,
            int? timeoutSeconds,
            int preferredPixelSize,
            AlertPosition position,
            bool allowClickToClose,
            IReadOnlyList<string> targetScreens)
        {
            List<string> screens = ScreenSelectionHelper.NormalizeSelection(targetScreens);
            CloseScreensNotIn(screens);

            for (int i = 0; i < screens.Count; i++)
            {
                string screenDevice = screens[i];
                if (CurrentByScreen.TryGetValue(screenDevice, out YellowTestPopup? popup) && !popup.IsDisposed)
                {
                    popup.UpdateTextAndAutoCloseRule(text, timeoutSeconds, preferredPixelSize, position, allowClickToClose);
                    popup.BringToFront();
                    popup.Activate();
                    continue;
                }

                popup = new YellowTestPopup(text, preferredPixelSize, position, allowClickToClose, screenDevice);
                CurrentByScreen[screenDevice] = popup;
                popup.Show();
                popup.ApplyAutoCloseRule(timeoutSeconds);
            }
        }

        public static void UpdateFontSizeIfOpen(int preferredPixelSize)
        {
            foreach (var pair in CurrentByScreen)
            {
                YellowTestPopup popup = pair.Value;
                if (popup.IsDisposed)
                    continue;

                popup._preferredPixelSize = preferredPixelSize;
                popup.ResizeAndPosition(popup._text);
            }
        }

        public static void UpdatePositionIfOpen(AlertPosition position)
        {
            foreach (var pair in CurrentByScreen)
            {
                YellowTestPopup popup = pair.Value;
                if (popup.IsDisposed)
                    continue;

                popup._position = position;
                popup.ResizeAndPosition(popup._text);
            }
        }

        public static void UpdateScreensIfOpen(IReadOnlyList<string> targetScreens)
        {
            if (CurrentByScreen.Count == 0)
                return;

            List<string> screens = ScreenSelectionHelper.NormalizeSelection(targetScreens);
            CloseScreensNotIn(screens);

            YellowTestPopup? template = null;
            foreach (var pair in CurrentByScreen)
            {
                if (!pair.Value.IsDisposed)
                {
                    template = pair.Value;
                    break;
                }
            }

            if (template is null)
                return;

            for (int i = 0; i < screens.Count; i++)
            {
                string screenDevice = screens[i];
                if (CurrentByScreen.ContainsKey(screenDevice))
                    continue;

                var popup = new YellowTestPopup(
                    template._text,
                    template._preferredPixelSize,
                    template._position,
                    template._allowClickToClose,
                    screenDevice);
                CurrentByScreen[screenDevice] = popup;
                popup.Show();
                popup.ApplyAutoCloseRule(template._timeoutSeconds);
            }
        }

        public static void CloseIfOpen()
        {
            var snapshot = new List<YellowTestPopup>(CurrentByScreen.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!snapshot[i].IsDisposed)
                {
                    snapshot[i]._closeAt99Timer.Stop();
                    snapshot[i].Close();
                }
            }

            CurrentByScreen.Clear();
        }

        private static void CloseScreensNotIn(IReadOnlyList<string> targetScreens)
        {
            var toClose = new List<YellowTestPopup>();
            foreach (var pair in CurrentByScreen)
            {
                if (!ContainsDevice(targetScreens, pair.Key))
                    toClose.Add(pair.Value);
            }

            for (int i = 0; i < toClose.Count; i++)
            {
                if (!toClose[i].IsDisposed)
                    toClose[i].Close();
            }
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
    }

    internal sealed class GreenPopup : Form
    {
        private static readonly Dictionary<string, GreenPopup> CurrentByScreen = new(StringComparer.OrdinalIgnoreCase);

        private string _text;
        private int _pixelScale = 4;
        private int _preferredPixelSize;
        private AlertPosition _position;
        private readonly string _screenDeviceName;
        private bool _closeOnUnplug;
        private bool _allowClickToClose;
        private int? _timeoutSeconds;
        private readonly System.Windows.Forms.Timer _closeTimer;
        private readonly EventHandler _closeClickHandler;
        private readonly MouseEventHandler _closeMouseUpHandler;

        private GreenPopup(
            string text,
            int preferredPixelSize,
            bool closeOnUnplug,
            bool allowClickToClose,
            int? timeoutSeconds,
            AlertPosition position,
            string screenDeviceName)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;

            BackColor = Color.FromArgb(0, 160, 60); // verde
            Opacity = 0.96;

            _closeClickHandler = (_, _) => Close();
            _closeMouseUpHandler = (_, _) => Close();
            _closeTimer = new System.Windows.Forms.Timer();
            _closeTimer.Tick += (_, _) =>
            {
                _closeTimer.Stop();
                Close();
            };
            _screenDeviceName = screenDeviceName;
            _text = text;
            _preferredPixelSize = preferredPixelSize;
            _position = position;
            ApplyCloseBehavior(closeOnUnplug, allowClickToClose, timeoutSeconds);
            ResizeAndPosition(text);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _closeTimer.Stop();
            _closeTimer.Dispose();
            CurrentByScreen.Remove(_screenDeviceName);
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var textBounds = Rectangle.Inflate(ClientRectangle, -14, -12);
            PixelFontRenderer.DrawCentered(e.Graphics, _text, Color.White, textBounds, _pixelScale);
        }

        private void ResizeAndPosition(string text)
        {
            var wa = ScreenSelectionHelper.GetWorkingArea(_screenDeviceName);

            int scale = Math.Max(2, _preferredPixelSize);
            Size textSize = PixelFontRenderer.Measure(text, scale);
            int width = textSize.Width + 42;
            int height = textSize.Height + 30;

            int maxWidth = wa.Width - 24;
            if (width > maxWidth)
            {
                scale = PixelFontRenderer.FitPixelSize(
                    text,
                    maxWidth - 42,
                    Math.Max(40, wa.Height - 80),
                    spacingUnits: 1,
                    minPixelSize: 2,
                    maxPixelSize: Math.Max(2, _preferredPixelSize));
                textSize = PixelFontRenderer.Measure(text, scale);
                width = textSize.Width + 42;
                height = textSize.Height + 30;
            }

            width = Math.Min(width, maxWidth);
            _pixelScale = scale;
            Size = new Size(width, height);
            Location = AlertPositioning.GetLocation(wa, Size, _position);
            Invalidate();
        }

        private void UpdateText(
            string text,
            int preferredPixelSize,
            bool closeOnUnplug,
            bool allowClickToClose,
            int? timeoutSeconds,
            AlertPosition position)
        {
            _text = text;
            _preferredPixelSize = preferredPixelSize;
            _position = position;
            ApplyCloseBehavior(closeOnUnplug, allowClickToClose, timeoutSeconds);
            ResizeAndPosition(text);
        }

        private void ApplyCloseBehavior(bool closeOnUnplug, bool allowClickToClose, int? timeoutSeconds)
        {
            _closeOnUnplug = closeOnUnplug;
            _timeoutSeconds = timeoutSeconds;
            ApplyClickCloseRule(allowClickToClose);
            ApplyTimeoutRule(timeoutSeconds);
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

        private void ApplyTimeoutRule(int? timeoutSeconds)
        {
            _closeTimer.Stop();
            if (timeoutSeconds is > 0)
            {
                _closeTimer.Interval = timeoutSeconds.Value * 1000;
                _closeTimer.Start();
            }
        }

        public static void ShowPersistent(
            string text,
            int preferredPixelSize,
            bool closeOnUnplug,
            bool allowClickToClose,
            int? timeoutSeconds,
            AlertPosition position,
            IReadOnlyList<string> targetScreens)
        {
            List<string> screens = ScreenSelectionHelper.NormalizeSelection(targetScreens);
            CloseScreensNotIn(screens);

            for (int i = 0; i < screens.Count; i++)
            {
                string screenDevice = screens[i];
                if (CurrentByScreen.TryGetValue(screenDevice, out GreenPopup? popup) && !popup.IsDisposed)
                {
                    popup.UpdateText(text, preferredPixelSize, closeOnUnplug, allowClickToClose, timeoutSeconds, position);
                    popup.BringToFront();
                    popup.Activate();
                    continue;
                }

                popup = new GreenPopup(
                    text,
                    preferredPixelSize,
                    closeOnUnplug,
                    allowClickToClose,
                    timeoutSeconds,
                    position,
                    screenDevice);
                CurrentByScreen[screenDevice] = popup;
                popup.Show();
            }
        }

        public static void UpdateFontSizeIfOpen(int preferredPixelSize)
        {
            foreach (var pair in CurrentByScreen)
            {
                GreenPopup popup = pair.Value;
                if (popup.IsDisposed)
                    continue;

                popup._preferredPixelSize = preferredPixelSize;
                popup.ResizeAndPosition(popup._text);
            }
        }

        public static void UpdatePositionIfOpen(AlertPosition position)
        {
            foreach (var pair in CurrentByScreen)
            {
                GreenPopup popup = pair.Value;
                if (popup.IsDisposed)
                    continue;

                popup._position = position;
                popup.ResizeAndPosition(popup._text);
            }
        }

        public static void UpdateScreensIfOpen(IReadOnlyList<string> targetScreens)
        {
            if (CurrentByScreen.Count == 0)
                return;

            List<string> screens = ScreenSelectionHelper.NormalizeSelection(targetScreens);
            CloseScreensNotIn(screens);

            GreenPopup? template = null;
            foreach (var pair in CurrentByScreen)
            {
                if (!pair.Value.IsDisposed)
                {
                    template = pair.Value;
                    break;
                }
            }

            if (template is null)
                return;

            for (int i = 0; i < screens.Count; i++)
            {
                string screenDevice = screens[i];
                if (CurrentByScreen.ContainsKey(screenDevice))
                    continue;

                var popup = new GreenPopup(
                    template._text,
                    template._preferredPixelSize,
                    template._closeOnUnplug,
                    template._allowClickToClose,
                    template._timeoutSeconds,
                    template._position,
                    screenDevice);
                CurrentByScreen[screenDevice] = popup;
                popup.Show();
            }
        }

        public static void CloseIfOpen()
        {
            var snapshot = new List<GreenPopup>(CurrentByScreen.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!snapshot[i].IsDisposed)
                    snapshot[i].Close();
            }

            CurrentByScreen.Clear();
        }

        public static void CloseIfOpenOnUnplug()
        {
            var snapshot = new List<GreenPopup>(CurrentByScreen.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] is { IsDisposed: false, _closeOnUnplug: true })
                    snapshot[i].Close();
            }
        }

        private static void CloseScreensNotIn(IReadOnlyList<string> targetScreens)
        {
            var toClose = new List<GreenPopup>();
            foreach (var pair in CurrentByScreen)
            {
                if (!ContainsDevice(targetScreens, pair.Key))
                    toClose.Add(pair.Value);
            }

            for (int i = 0; i < toClose.Count; i++)
            {
                if (!toClose[i].IsDisposed)
                    toClose[i].Close();
            }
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
    }
}

