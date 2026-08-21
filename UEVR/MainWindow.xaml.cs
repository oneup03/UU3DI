using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

using System.Diagnostics;
using System.Security.Policy;
using System.Windows.Threading;
using System.Reflection;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Windows.Markup;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.IO;
using System.Threading;

using Microsoft.Extensions.Configuration.Ini;
using Microsoft.Extensions.Configuration;
using System.ComponentModel;
using static UEVR.SharedMemory;
using System.Threading.Channels;
using System.Security.Principal;
using System.Windows.Media.Animation;

namespace UEVR {
    class GameSettingEntry : INotifyPropertyChanged {
        private string _key = "";
        private string _value = "";
        private string _tooltip = "";

        public string Key { get => _key; set => SetProperty(ref _key, value); }
        public string Value { 
            get => _value; 
            set { 
                SetProperty(ref _value, value); 
                OnPropertyChanged(nameof(ValueAsBool)); 
            } 
        }

        public string Tooltip { get => _tooltip; set => SetProperty(ref _tooltip, value); }

        public int KeyAsInt { get { return Int32.Parse(Key); } set { Key = value.ToString(); } }
        public bool ValueAsBool { 
            get => Boolean.Parse(Value);
            set { 
                Value = value.ToString().ToLower();
            } 
        }

        public Dictionary<string, string> ComboValues { get; set; } = new Dictionary<string, string>();

        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null) {
            if (Equals(storage, value)) return false;
            if (propertyName == null) return false;

            storage = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected virtual void OnPropertyChanged(string propertyName) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    };

    enum RenderingMethod {
        [Description("Native Stereo")]
        NativeStereo = 0,
        [Description("Synchronized Sequential")]
        SyncedSequential = 1,
        [Description("Alternating/AFR")]
        Alternating = 2,
        [Description("Alternate Frame Warping")]
        AlternateFrameWarping = 3
    };

    enum SyncedSequentialMethods {
        SkipTick = 0,
        SkipDraw = 1,
    };

    class ComboMapping {

        public static Dictionary<string, string> RenderingMethodValues = new Dictionary<string, string>(){
            {"0", "Native Stereo" },
            {"1", "Synchronized Sequential" },
            {"2", "Alternating/AFR" },
            {"3", "Alternate Frame Warping" }
        };

        public static Dictionary<string, string> SyncedSequentialMethodValues = new Dictionary<string, string>(){
            {"0", "Skip Tick" },
            {"1", "Skip Draw" },
        };

        public static Dictionary<string, string> Flat3DOutputModeValues = new Dictionary<string, string>(){
            {"0", "Side by Side" },
            {"1", "Top and Bottom" },
            {"2", "Row Interlaced" },
            {"3", "Column Interlaced" },
            {"4", "Checkerboard" },
            {"5", "LeiaSR (SR display)" },
            {"6", "Frame Packed 720p60" },
            {"7", "Frame Packed 1080p24" },
            {"8", "Frame Packed 1080p60" },
            {"9", "Dual Display" },
            {"10", "Dual Display (Flip)" },
            {"11", "Katanga (VR shared texture)" },
            {"12", "Anaglyph Red/Cyan" },
            {"13", "Anaglyph Red/Cyan (Dubois)" },
            {"14", "Anaglyph Red/Cyan (Deghosted)" },
            {"15", "Anaglyph Red/Cyan (Compromise)" },
            {"16", "Anaglyph Green/Magenta" },
            {"17", "Anaglyph Green/Magenta (Dubois)" },
            {"18", "Anaglyph Green/Magenta (Deghosted)" },
            {"19", "Anaglyph Blue/Amber" },
        };

        public static Dictionary<string, string> Flat3DRenderResolutionValues = new Dictionary<string, string>(){
            {"0", "Auto (In-Game Resolution)" },
            {"1", "100% of Display" },
            {"2", "75% of Display" },
            {"3", "67% of Display" },
            {"4", "50% of Display" },
            {"5", "33% of Display" },
        };

        public static Dictionary<string, string> Flat3DVSyncValues = new Dictionary<string, string>(){
            {"0", "Use In-Game Setting" },
            {"1", "Force On" },
            {"2", "No-Tear Fast" },
        };

        public static Dictionary<string, string> Flat3DCrosshairModeValues = new Dictionary<string, string>(){
            {"0", "Off" },
            {"1", "Game Crosshair" },
            {"2", "Laser Sight" },
        };

        public static Dictionary<string, string> Flat3DCursorModeValues = new Dictionary<string, string>(){
            {"0", "None" },
            {"1", "GUI Depth" },
            {"2", "Geometry (Under Cursor)" },
        };

        public static Dictionary<string, string> Flat3DHUDDepthModeValues = new Dictionary<string, string>(){
            {"0", "Flat (GUI Depth)" },
            {"1", "Depth-Adaptive (Auto-Classified)" },
            {"2", "World Markers (Auto-Detected)" },
        };

        public static Dictionary<string, string> Flat3DDepthSourceValues = new Dictionary<string, string>(){
            {"0", "Per-Draw Capture (Default)" },
            {"1", "Engine Pool (SceneDepthZ)" },
            {"2", "DSV Observer (D3D12)" },
            {"3", "DLSS Depth" },
        };

        public static Dictionary<string, Dictionary<string, string>> KeyEnums = new Dictionary<string, Dictionary<string, string>>() {
            { "VR_RenderingMethod", RenderingMethodValues },
            { "VR_SyncedSequentialMethod", SyncedSequentialMethodValues },
            { "VR_Flat3D_OutputMode", Flat3DOutputModeValues },
            { "VR_Flat3D_RenderResolution", Flat3DRenderResolutionValues },
            { "VR_Flat3D_VSyncOverride", Flat3DVSyncValues },
            { "VR_Flat3D_CrosshairMode", Flat3DCrosshairModeValues },
            { "VR_Flat3D_CursorMode", Flat3DCursorModeValues },
            { "VR_Flat3D_HUDDepthMode", Flat3DHUDDepthModeValues },
            { "VR_Flat3D_DepthSource", Flat3DDepthSourceValues },
        };
    };

    class MandatoryConfig {
        public static Dictionary<string, string> Entries = new Dictionary<string, string>() {
            { "VR_RenderingMethod", ((int)RenderingMethod.NativeStereo).ToString() },
            { "VR_SyncedSequentialMethod", ((int)SyncedSequentialMethods.SkipDraw).ToString() },
            { "VR_UncapFramerate", "true" },
            { "VR_Compatibility_SkipPostInitProperties", "false" }
        };
    };

    class GameSettingTooltips {
        public static string VR_RenderingMethod =
        "Native Stereo: The default, most performant, and best looking rendering method (when it works). Runs through the native UE stereo pipeline. Can cause rendering bugs or crashes on some games.\n" +
        "Synchronized Sequential: A form of AFR. Can fix many rendering bugs. It is fully synchronized with none of the usual AFR artifacts. Causes TAA/temporal effect ghosting.\n" +
        "Alternating/AFR: The most basic form of AFR with all of the usual desync/artifacts. Should generally not be used unless the other two are causing issues.\n" +
        "Alternate Frame Warping: Renders one eye per frame and reprojects the other from color + depth + motion vectors (near-2x scene performance with same-game-state eyes). D3D12 only; motion vectors come from DLSS (enable it in-game) with a raw-buffer fallback. Requires the real PDAFWPlugin.dll next to UEVRBackend.dll - without it, falls back to plain AFR. Warms up for ~90 frames as Synchronized Sequential after switching; warp artifacts are tunable in the Unreal tab (Framewarp Mode, Ghosting Fix).";

        public static string VR_SyncedSequentialMethod =
        "Requires \"Synced Sequential\" rendering to be enabled.\n" +
        "Skip Tick: Skips the engine tick on the next frame. Usually works well but sometimes causes issues.\n" +
        "Skip Draw: Skips the viewport draw on the next frame. Works with least issues but particle effects can play slower in some cases.\n";

        public static string VR_Flat3D_OutputMode =
        "How the stereo pair is packed into the screen image.\n" +
        "Side by Side / Top and Bottom: for 3D TVs/projectors set to that mode, and most VR video players.\n" +
        "Row/Column Interlaced, Checkerboard: passive 3D displays. Drawn in real display pixels - run borderless fullscreen at the display's native resolution or the pattern breaks.\n" +
        "LeiaSR: glasses-free Leia/Dimenco panels (needs a running SRService; falls back to Side by Side).\n" +
        "Frame Packed 720p60/1080p24/1080p60: HDMI 1.4 '3D' for 3D TVs - emits Top-and-Bottom with the blanking gap and auto-applies the matching display timing.\n" +
        "Dual Display (Flip): one eye to each of two side-by-side monitors (Flip mirrors the left eye).\n" +
        "Katanga: publishes the pair as a shared texture for VR/Frame-Sequential viewers; forces a normal window.\n" +
        "Anaglyph (Red/Cyan, Green/Magenta, Blue/Amber + Dubois/Deghosted/Compromise): colored 3D glasses on any screen.";

        public static string VR_Flat3D_RenderResolution =
        "Per-eye 3D render resolution as a fraction of the display's native size (output is always held at native). Lower it to cut GPU cost without breaking interlaced/checkerboard modes.\n" +
        "Auto: keep the game's own requested resolution.";

        public static string VR_Flat3D_VSyncOverride =
        "No-Tear Fast (default): overrides the game's VSync - presents run uncapped at interval 0 with the tearing flag stripped, so a flip-model (DX12) swapchain still flips on vblank only. Tear-free AND both eyes of an AFR-family pair land every refresh. t.MaxFPS auto-caps at 2x refresh under Synced/AFR/AFW, 1x under Native.\n" +
        "Force On: classic tear-free vsync at the display rate.\n" +
        "Use In-Game Setting: leave the game's vsync alone.\n" +
        "(DX11 exclusive-fullscreen can still tear at interval 0 - use Force On there, or run borderless windowed.)";

        public static string VR_Flat3D_DepthSource =
        "Scene-depth source for Adaptive Crosshair, HUD Depth, and Auto-Convergence.\n" +
        "Per-Draw Capture (default): safe API-level capture; works on most titles but is blind to depth allocated once at load (features stay flat there).\n" +
        "Engine Pool (SceneDepthZ): reads the engine's own scene depth; fixes load-time-depth titles (e.g. SMT V: Vengeance) but installs an engine hook that crashes a few games (e.g. Jedi: Survivor). Enable per-game.\n" +
        "DSV Observer (D3D12 only): watches depth-stencil views at the API level, no engine hook (safe where Engine Pool crashes), sees depth allocated at any time.\n" +
        "DLSS Depth (D3D12 only): snapshots the exact depth the game feeds DLSS (needs in-game DLSS on); the natural choice with Alternate Frame Warping.";

        public static string VR_Flat3D_HUDDepthMode =
        "Depth handling for the game's 2D UI.\n" +
        "Flat (GUI Depth): the whole UI sits on one plane at GUI Depth.\n" +
        "Depth-Adaptive (Auto-Classified): UI that moves with the camera (waypoints, nameplates) is placed at the scene depth beneath it while static HUD stays flat. Needs a working scene depth source.\n" +
        "World Markers (Auto-Detected): hooks the engine's world-to-screen projection and puts UI at each marker's true 3D position (coverage depends on the game).";

        public static string VR_Flat3D_CrosshairMode =
        "Off: no crosshair handling.\n" +
        "Game Crosshair: re-projects the game's own reticle to the aimed depth (extracts a small region of its UI).\n" +
        "Laser Sight: a separate depth-aware dot, classic 3D-Vision style.";

        public static string VR_Flat3D_CursorMode =
        "Replaces the flat system cursor (which the OS draws at screen depth in one eye only) with a proper per-eye cursor when the game shows one.\n" +
        "None: leave the cursor alone.\n" +
        "GUI Depth: at the UI plane.\n" +
        "Geometry (Under Cursor): lands on the scene surface under the tip (needs a scene depth source; falls back to GUI depth over full-screen menus).";

        public static Dictionary<string, string> Entries = new Dictionary<string, string>() {
            { "VR_RenderingMethod", VR_RenderingMethod },
            { "VR_SyncedSequentialMethod", VR_SyncedSequentialMethod },
            { "VR_Flat3D_OutputMode", VR_Flat3D_OutputMode },
            { "VR_Flat3D_RenderResolution", VR_Flat3D_RenderResolution },
            { "VR_Flat3D_VSyncOverride", VR_Flat3D_VSyncOverride },
            { "VR_Flat3D_DepthSource", VR_Flat3D_DepthSource },
            { "VR_Flat3D_HUDDepthMode", VR_Flat3D_HUDDepthMode },
            { "VR_Flat3D_CrosshairMode", VR_Flat3D_CrosshairMode },
            { "VR_Flat3D_CursorMode", VR_Flat3D_CursorMode },
        };
    }

    public class ValueTemplateSelector : DataTemplateSelector {
        public DataTemplate? ComboBoxTemplate { get; set; }
        public DataTemplate? TextBoxTemplate { get; set; }
        public DataTemplate? CheckboxTemplate { get; set; }

        public override DataTemplate? SelectTemplate(object item, DependencyObject container) {
            var keyValuePair = (GameSettingEntry)item;
            if (ComboMapping.KeyEnums.ContainsKey(keyValuePair.Key)) {
                return ComboBoxTemplate;
            } else if (keyValuePair.Value.ToLower().Contains("true") || keyValuePair.Value.ToLower().Contains("false")) {
                return CheckboxTemplate;
            } else {
                return TextBoxTemplate;
            }
        }
    }

    public partial class MainWindow : Window {
        // variables
        // process list
        private List<Process> m_processList = new List<Process>();
        private MainWindowSettings m_mainWindowSettings = new MainWindowSettings();

        private string m_lastSelectedProcessName = new string("");
        private int m_lastSelectedProcessId = 0;

        private SharedMemory.Data? m_lastSharedData = null;
        private bool m_connected = false;

        private DispatcherTimer m_updateTimer = new DispatcherTimer {
            Interval = new TimeSpan(0, 0, 1)
        };

        private IConfiguration? m_currentConfig = null;
        private string? m_currentConfigPath = null;

        private ExecutableFilter m_executableFilter = new ExecutableFilter();
        private string? m_commandLineAttachExe = null;
        private bool m_ignoreFutureVDWarnings = false;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern void SwitchToThisWindow(IntPtr hWnd, bool fAltTab);

        private string excludedProcessesFile = "excluded.txt";

        public MainWindow() {
            InitializeComponent();

            // Grab the command-line arguments
            string[] args = Environment.GetCommandLineArgs();

            // Parse and handle arguments
            foreach (string arg in args) {
                if (arg.StartsWith("--attach=")) {
                    m_commandLineAttachExe = arg.Split('=')[1];
                }
            }
        }

        public static bool IsAdministrator() {
            WindowsIdentity identity = WindowsIdentity.GetCurrent();
            WindowsPrincipal principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        private void MainWindow_Loaded(object sender, RoutedEventArgs e) {
            if (!IsAdministrator()) {
                m_nNotificationsGroupBox.Visibility = Visibility.Visible;
                m_restartAsAdminButton.Visibility = Visibility.Visible;
                m_adminExplanation.Visibility = Visibility.Visible;
            }

            FillProcessList();
            m_nullifyVRPluginsCheckbox.IsChecked = m_mainWindowSettings.NullifyVRPluginsCheckbox;
            m_autoInjectCheckbox.IsChecked = m_mainWindowSettings.AutoInject;
            m_ignoreFutureVDWarnings = m_mainWindowSettings.IgnoreFutureVDWarnings;
            m_focusGameOnInjectionCheckbox.IsChecked = m_mainWindowSettings.FocusGameOnInjection;

            m_updateTimer.Tick += (sender, e) => Dispatcher.Invoke(MainWindow_Update);
            m_updateTimer.Start();
        }

        private static bool IsExecutableRunning(string executableName) {
            return Process.GetProcesses().Any(p => p.ProcessName.Equals(executableName, StringComparison.OrdinalIgnoreCase));
        }

        private void RestartAsAdminButton_Click(object sender, RoutedEventArgs e) {
            // Get the path of the current executable
            var mainModule = Process.GetCurrentProcess().MainModule;
            if (mainModule == null) {
                return;
            }

            var exePath = mainModule.FileName;
            if (exePath == null) {
                return;
            }

            // Create a new process with administrator privileges
            var processInfo = new ProcessStartInfo {
                FileName = exePath,
                Verb = "runas",
                UseShellExecute = true,
            };

            try {
                // Attempt to start the process
                Process.Start(processInfo);
            } catch (Win32Exception ex) {
                // Handle the case when the user cancels the UAC prompt or there's an error
                MessageBox.Show($"Error: {ex.Message}\n\nThe application will continue running without administrator privileges.", "Failed to Restart as Admin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Close the current application instance
            Application.Current.Shutdown();
        }

        private DateTime m_lastAutoInjectTime = DateTime.MinValue;

        private void Update_InjectStatus() {
            if (m_connected) {
                m_injectButton.Content = "Terminate Connected Process";
                return;
            }

            DateTime now = DateTime.Now;
            TimeSpan oneSecond = TimeSpan.FromSeconds(1);

            if (m_commandLineAttachExe == null) {
                if (m_lastSelectedProcessId == 0) {
                    m_injectButton.Content = "Inject";
                    return;
                }

                try {
                    var verifyProcess = Process.GetProcessById(m_lastSelectedProcessId);

                    if (verifyProcess == null || verifyProcess.HasExited || verifyProcess.ProcessName != m_lastSelectedProcessName) {
                        var processes = Process.GetProcessesByName(m_lastSelectedProcessName);

                        if (processes == null || processes.Length == 0 || !AnyInjectableProcesses(processes)) {
                            m_injectButton.Content = "Waiting for Process";
                            return;
                        }
                    }

                    m_injectButton.Content = "Inject";
                } catch (ArgumentException) {
                    var processes = Process.GetProcessesByName(m_lastSelectedProcessName);

                    if (processes == null || processes.Length == 0 || !AnyInjectableProcesses(processes)) {
                        m_injectButton.Content = "Waiting for Process";
                        return;
                    }

                    m_injectButton.Content = "Inject";
                }
            } else {
                m_injectButton.Content = "Waiting for " + m_commandLineAttachExe.ToLower() + "...";

                var processes = Process.GetProcessesByName(m_commandLineAttachExe.ToLower().Replace(".exe", ""));

                if (processes.Count() == 0) {
                    return;
                }

                Process? process = null;

                foreach (Process p in processes) {
                    if (IsInjectableProcess(p)) {
                        m_lastSelectedProcessId = p.Id;
                        m_lastSelectedProcessName = p.ProcessName;
                        process = p;
                    }
                }

                if (process == null) {
                    return;
                }

                if (now - m_lastAutoInjectTime > oneSecond) {
                    if (m_nullifyVRPluginsCheckbox.IsChecked == true) {
                        IntPtr nullifierBase;
                        if (Injector.InjectDll(process.Id, "UEVRPluginNullifier.dll", out nullifierBase) && nullifierBase.ToInt64() > 0) {
                            if (!Injector.CallFunctionNoArgs(process.Id, "UEVRPluginNullifier.dll", nullifierBase, "nullify", true)) {
                                //MessageBox.Show("Failed to nullify VR plugins.");
                            }
                        } else {
                            //MessageBox.Show("Failed to inject plugin nullifier.");
                        }
                    }

                    // UU3D always runs the 3D Display (flat3d) runtime — the backend
                    // provides the runtime itself, so no VR API DLL is injected.
                    string runtimeName = "flat3d";
                    bool needsRuntimeDll = false;

                    if (!needsRuntimeDll || Injector.InjectDll(process.Id, runtimeName)) {
                        InitializeConfig(process.ProcessName);

                        try {
                            if (m_currentConfig != null) {
                                if (m_currentConfig["Frontend_RequestedRuntime"] != runtimeName) {
                                    m_currentConfig["Frontend_RequestedRuntime"] = runtimeName;
                                    RefreshConfigUI();
                                    SaveCurrentConfig();
                                }
                            }
                        } catch (Exception) {

                        }

                        Injector.InjectDll(process.Id, ResolveBackendDllForInjection(m_lastSelectedProcessName));
                    }

                    m_lastAutoInjectTime = now;
                    m_commandLineAttachExe = null; // no need anymore.
                    FillProcessList();
                    if (m_focusGameOnInjectionCheckbox.IsChecked == true)
                    {
                        SwitchToThisWindow(process.MainWindowHandle, true);
                    }
                }
            }
        }

        private void Hide_ConnectionOptions() {
            m_openGameDirectoryBtn.Visibility = Visibility.Collapsed;
        }

        private void Show_ConnectionOptions() {
            m_openGameDirectoryBtn.Visibility = Visibility.Visible;
        }

        private DateTime lastInjectorStatusUpdate = DateTime.MinValue;
        private DateTime lastFrontendSignal = DateTime.MinValue;

        private void Update_InjectorConnectionStatus() {
            var data = SharedMemory.GetData();
            DateTime now = DateTime.Now;
            TimeSpan oneSecond = TimeSpan.FromSeconds(1);

            if (data != null) {
                m_connectionStatus.Text = UEVRConnectionStatus.Connected;
                m_connectionStatus.Text += ": " + data?.path;
                m_connectionStatus.Text += "\nThread ID: " + data?.mainThreadId.ToString();
                m_lastSharedData = data;
                m_connected = true;
                Show_ConnectionOptions();

                if (data?.signalFrontendConfigSetup == true && (now - lastFrontendSignal > oneSecond)) {
                    SharedMemory.SendCommand(SharedMemory.Command.ConfigSetupAcknowledged);
                    RefreshCurrentConfig();

                    lastFrontendSignal = now;
                }
            } else {
                if (m_connected && !string.IsNullOrEmpty(m_commandLineAttachExe))
                {
                    // If we launched with an attached game exe, we shut ourselves down once that game closes.
                    Application.Current.Shutdown();
                    return;
                }
                
                m_connectionStatus.Text = UEVRConnectionStatus.NoInstanceDetected;
                m_connected = false;
                Hide_ConnectionOptions();
            }

            lastInjectorStatusUpdate = now;
        }

        // --- Backend variant (Legacy / Modern) ---------------------------------
        //
        // UU3D ships two backends in one package: the legacy build at the package
        // root and the modern one under modern\. Legacy is the more stable of the
        // two and the default; modern is the one likely to handle newer titles.
        //
        // The choice is per game profile and lives in the profile directory, in a
        // frontend-owned file rather than in config.txt. The backend never reads
        // it, and an unknown key in config.txt would not survive anyway - the
        // backend writes back only the values it declares, so anything it does not
        // know about is dropped the next time it saves. (Frontend_RequestedRuntime
        // works precisely because the backend does declare it.) Keeping it in the
        // profile directory also means it travels with profile export/import.
        private const string BackendVariantLegacy = "Legacy";
        private const string BackendVariantModern = "Modern";
        private const string ModernBackendDll = "modern\\UEVRBackend.dll";
        private const string LegacyBackendDll = "UEVRBackend.dll";

        // Set while pushing a loaded value into the radios, so their Checked
        // handler does not write the file straight back out again.
        private bool m_suppressBackendVariantSave = false;

        // Non-creating on purpose - GetGlobalGameDir creates the directory, and
        // merely reading a setting should not bring a profile into existence.
        private string GetFrontendSettingsPath(string gameName) {
            return GetGlobalDir() + "\\" + gameName + "\\frontend.txt";
        }

        private string LoadBackendVariant(string gameName) {
            try {
                var path = GetFrontendSettingsPath(gameName);

                if (System.IO.File.Exists(path)) {
                    foreach (var line in System.IO.File.ReadAllLines(path)) {
                        var parts = line.Split('=', 2);

                        if (parts.Length == 2 && parts[0].Trim() == "Backend") {
                            var value = parts[1].Trim();

                            if (value == BackendVariantModern) {
                                return BackendVariantModern;
                            }
                        }
                    }
                }
            } catch (Exception) {
                // An unreadable settings file just means "use the default".
            }

            return BackendVariantLegacy;
        }

        private void SaveBackendVariant(string gameName, string variant) {
            try {
                // Creating here is fine and necessary: saving is a deliberate act
                // for a game the user has selected.
                GetGlobalGameDir(gameName);
                System.IO.File.WriteAllText(GetFrontendSettingsPath(gameName), "Backend=" + variant + Environment.NewLine);
            } catch (Exception) {
            }
        }

        private string SelectedBackendVariant() {
            return m_backendModernRadio.IsChecked == true ? BackendVariantModern : BackendVariantLegacy;
        }

        // Reflect the selected game's saved choice in the radios without
        // triggering a save.
        private void RefreshBackendVariantUI(string gameName) {
            m_suppressBackendVariantSave = true;

            try {
                if (LoadBackendVariant(gameName) == BackendVariantModern) {
                    m_backendModernRadio.IsChecked = true;
                } else {
                    m_backendLegacyRadio.IsChecked = true;
                }
            } finally {
                m_suppressBackendVariantSave = false;
            }
        }

        private void BackendVariant_Changed(object sender, RoutedEventArgs e) {
            if (m_suppressBackendVariantSave || string.IsNullOrEmpty(m_lastSelectedProcessName)) {
                return;
            }

            SaveBackendVariant(m_lastSelectedProcessName, SelectedBackendVariant());
        }

        // Only warn once per session about a missing modern\ backend: the
        // auto-inject path below runs on a timer, so a MessageBox here would
        // reappear every tick.
        private bool m_warnedMissingModernBackend = false;

        // Path handed to Injector.InjectDll, which resolves relative paths against
        // the frontend's own directory.
        //
        // Reads the profile rather than the radio buttons on purpose. The
        // auto-inject path never touches the UI, so consulting the controls there
        // would use whatever the last manually-selected game happened to leave
        // behind. The radios are an editor for the stored value, not the value.
        // Writes as well as reads, hence the name: on first injection it
        // materialises the default into frontend.txt.
        private string ResolveBackendDllForInjection(string gameName) {
            if (string.IsNullOrEmpty(gameName)) {
                return LegacyBackendDll;
            }

            var variant = LoadBackendVariant(gameName);

            // Give the profile an explicit choice the first time it is injected,
            // by any path including auto-inject, so the setting is visible in the
            // profile folder, editable by hand, and carried by profile
            // export/import instead of being implied by an absent file.
            //
            // Only ever written when absent. A missing file already means Legacy,
            // so this can only ever write Legacy - it can never overwrite a
            // stored Modern with the fallback below.
            if (!System.IO.File.Exists(GetFrontendSettingsPath(gameName))) {
                SaveBackendVariant(gameName, variant);
            }

            if (variant != BackendVariantModern) {
                return LegacyBackendDll;
            }

            if (System.IO.File.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, ModernBackendDll))) {
                return ModernBackendDll;
            }

            // Fall back for this injection but deliberately leave the profile
            // alone - rewriting it to Legacy here would quietly discard the
            // user's choice, and it becomes correct again once they update the
            // package.
            if (!m_warnedMissingModernBackend) {
                m_warnedMissingModernBackend = true;

                MessageBox.Show(
                    "The Modern backend is selected for this game, but " + ModernBackendDll + " is not present next to the injector.\n\n" +
                    "This usually means the UU3D package predates the split into Legacy and Modern backends. " +
                    "Falling back to the Legacy backend; your saved choice has been kept.");
            }

            return LegacyBackendDll;
        }

        private string GetGlobalDir() {
            string directory = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            directory += "\\UU3D";

            if (!System.IO.Directory.Exists(directory)) {
                System.IO.Directory.CreateDirectory(directory);
            }

            return directory;
        }

        private string GetGlobalGameDir(string gameName) {
            string directory = GetGlobalDir() + "\\" + gameName;

            if (!System.IO.Directory.Exists(directory)) {
                System.IO.Directory.CreateDirectory(directory);
            }

            return directory;
        }

        private void NavigateToDirectory(string directory) {
            string windowsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string explorerPath = System.IO.Path.Combine(windowsDirectory, "explorer.exe");
            Process.Start(explorerPath, "\"" + directory + "\"");
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
            if (e.ChangedButton == MouseButton.Left) {
                this.DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) {
            this.Close();
        }

        private string GetGlobalDirPath() {
            string directory = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            directory += "\\UU3D";
            return directory;
        }

        private void OpenGlobalDir_Clicked(object sender, RoutedEventArgs e) {
            string directory = GetGlobalDirPath();

            if (!System.IO.Directory.Exists(directory)) {
                System.IO.Directory.CreateDirectory(directory);
            }

            NavigateToDirectory(directory);
        }

        private void OpenGameDir_Clicked(object sender, RoutedEventArgs e) {
            if (m_lastSharedData == null) {
                return;
            }

            var directory = System.IO.Path.GetDirectoryName(m_lastSharedData?.path);
            if (directory == null) {
                return;
            }

            NavigateToDirectory(directory);
        }
        private void ExportConfig_Clicked(object sender, RoutedEventArgs e) {
            if (!m_connected) {
                MessageBox.Show("Inject into a game first!");
                return;
            }

            if (m_lastSharedData == null) {
                MessageBox.Show("No game connection detected.");
                return;
            }

            var dir = GetGlobalGameDir(m_lastSelectedProcessName);
            if (dir == null) {
                return;
            }

            if (!Directory.Exists(dir)) {
                MessageBox.Show("Directory does not exist.");
                return;
            }

            var exportedConfigsDir = GetGlobalDirPath() + "\\ExportedConfigs";

            if (!Directory.Exists(exportedConfigsDir)) {
                Directory.CreateDirectory(exportedConfigsDir);
            }

            GameConfig.CreateZipFromDirectory(dir, exportedConfigsDir + "\\" + m_lastSelectedProcessName + ".zip");
            NavigateToDirectory(exportedConfigsDir);
        }

        private void ImportConfig_Clicked(object sender, RoutedEventArgs e) {
            var importPath = GameConfig.BrowseForImport(GetGlobalDirPath());

            if (importPath == null) {
                return;
            }

            var gameName = System.IO.Path.GetFileNameWithoutExtension(importPath);
            if (gameName == null) {
                MessageBox.Show("Invalid filename");
                return;
            }

            var globalDir = GetGlobalDirPath();
            var gameGlobalDir = globalDir + "\\" + gameName;

            try {
                if (!Directory.Exists(gameGlobalDir)) {
                    Directory.CreateDirectory(gameGlobalDir);
                }

                bool wantsExtract = true;

                if (GameConfig.ZipContainsDLL(importPath)) {
                    string message = "The selected config file includes a DLL (plugin), which may execute actions on your system.\n" +
                                     "Only import configs with DLLs from trusted sources to avoid potential risks.\n" +
                                     "Do you still want to proceed with the import?";
                    var dialog = new YesNoDialog("DLL Warning", message);
                    dialog.ShowDialog();

                    wantsExtract = dialog.DialogResultYes;
                }

                if (wantsExtract) {
                    var finalGameName = GameConfig.ExtractZipToDirectory(importPath, gameGlobalDir, gameName);

                    if (finalGameName == null) {
                        MessageBox.Show("Failed to extract the ZIP file.");
                        return;
                    }

                    var finalDirectory = System.IO.Path.Combine(globalDir, finalGameName);
                    NavigateToDirectory(finalDirectory);

                    RefreshCurrentConfig();


                    if (m_connected) {
                        SharedMemory.SendCommand(SharedMemory.Command.ReloadConfig);
                    }
                }
            } catch (Exception ex) {
                MessageBox.Show("An error occurred: " + ex.Message);
            }
        }

        private bool m_virtualDesktopWarned = false;
        private bool m_virtualDesktopChecked = false;
        private void Check_VirtualDesktop() {
            if (m_virtualDesktopWarned || m_ignoreFutureVDWarnings) {
                return;
            }

            if (IsExecutableRunning("VirtualDesktop.Streamer")) {
                m_virtualDesktopWarned = true;
                var dialog = new VDWarnDialog();
                dialog.ShowDialog();

                if (dialog.DialogResultOK) {
                    if (dialog.HideFutureWarnings) {
                        m_ignoreFutureVDWarnings = true;
                    }
                }
            }
        }

        // --- Auto inject ------------------------------------------------------
        //
        // Global opt-in; each title opts in by having a profile directory under
        // %APPDATA%\UU3D, which it gets the first time it is selected here.
        //
        // Once a second: look at every injectable process (IsInjectableProcess
        // already requires a main window), and inject the first one that has a
        // profile and has been visible for the grace period. Then stay idle
        // until that process exits, so this never injects twice or fights a
        // session that is already running.
        private static readonly TimeSpan m_autoInjectGrace = TimeSpan.FromSeconds(20);
        private Dictionary<int, DateTime> m_autoInjectFirstSeen = new Dictionary<int, DateTime>();
        private int m_autoInjectDormantPid = 0;

        // The opt-in test. Requires config.txt and not just the directory: the
        // directory is created the moment a name is selected in the process
        // dropdown (ComboBox_SelectionChanged -> InitializeConfig ->
        // GetGlobalGameDir), and that dropdown routinely lands on some random
        // process, so directory existence only means "seen once". config.txt is
        // written by SaveCurrentConfig - on injection, or when a setting is
        // changed - and by the backend itself, so it means the game was actually
        // set up.
        //
        // Also avoids GetGlobalGameDir, which would create the very directory it
        // is testing for and enrol every process this scanner looks at.
        private bool HasProfile(string gameName) {
            try {
                var dir = GetGlobalDir() + "\\" + gameName;

                return System.IO.Directory.Exists(dir) && System.IO.File.Exists(dir + "\\config.txt");
            } catch (Exception) {
                return false;
            }
        }

        private void AutoInject_Update() {
            if (m_autoInjectCheckbox.IsChecked != true) {
                m_autoInjectFirstSeen.Clear();
                m_autoInjectDormantPid = 0;
                return;
            }

            // --attach= owns the injection when it is in play; letting both run
            // would race for the same process.
            if (!string.IsNullOrEmpty(m_commandLineAttachExe)) {
                return;
            }

            // Idle until the game we injected into is gone.
            if (m_autoInjectDormantPid != 0) {
                try {
                    var p = Process.GetProcessById(m_autoInjectDormantPid);

                    if (p != null && !p.HasExited) {
                        return;
                    }
                } catch (Exception) {
                    // Gone - GetProcessById throws once the pid is invalid.
                }

                m_autoInjectDormantPid = 0;
                m_autoInjectFirstSeen.Clear();
            }

            // A live backend connection means a session is already running,
            // whether we started it or the user injected by hand.
            if (m_connected) {
                return;
            }

            var now = DateTime.Now;
            var alive = new HashSet<int>();

            foreach (var process in Process.GetProcesses()) {
                try {
                    if (!IsInjectableProcess(process) || !HasProfile(process.ProcessName)) {
                        continue;
                    }

                    alive.Add(process.Id);

                    if (!m_autoInjectFirstSeen.TryGetValue(process.Id, out var firstSeen)) {
                        m_autoInjectFirstSeen[process.Id] = now;
                        continue;
                    }

                    if (now - firstSeen < m_autoInjectGrace) {
                        continue;
                    }

                    m_lastSelectedProcessId = process.Id;
                    m_lastSelectedProcessName = process.ProcessName;
                    InitializeConfig(process.ProcessName);

                    // Show the backend this game is actually being injected with.
                    // Skipping this leaves the radios on whatever the last
                    // manually-selected game had - and since BackendVariant_Changed
                    // writes to m_lastSelectedProcessName, which now points here, a
                    // click would edit THIS game while displaying another one's
                    // value. Injection itself reads the profile, so this is only
                    // about keeping the UI honest.
                    RefreshBackendVariantUI(process.ProcessName);

                    if (m_nullifyVRPluginsCheckbox.IsChecked == true) {
                        IntPtr nullifierBase;
                        if (Injector.InjectDll(process.Id, "UEVRPluginNullifier.dll", out nullifierBase) && nullifierBase.ToInt64() > 0) {
                            Injector.CallFunctionNoArgs(process.Id, "UEVRPluginNullifier.dll", nullifierBase, "nullify", true);
                        }
                    }

                    Injector.InjectDll(process.Id, ResolveBackendDllForInjection(m_lastSelectedProcessName));

                    m_autoInjectDormantPid = process.Id;
                    m_autoInjectFirstSeen.Clear();

                    if (m_focusGameOnInjectionCheckbox.IsChecked == true) {
                        try {
                            SwitchToThisWindow(process.MainWindowHandle, true);
                        } catch (Exception) {
                        }
                    }

                    return;
                } catch (Exception) {
                    // Access-denied or exited mid-enumeration; just skip it.
                }
            }

            // Drop pids that went away, so a game closed during its grace period
            // starts a fresh countdown next time rather than injecting instantly.
            foreach (var pid in m_autoInjectFirstSeen.Keys.Where(k => !alive.Contains(k)).ToList()) {
                m_autoInjectFirstSeen.Remove(pid);
            }
        }

        private void MainWindow_Update() {
            Update_InjectorConnectionStatus();
            Update_InjectStatus();
            AutoInject_Update();

            if (m_virtualDesktopChecked == false) {
                m_virtualDesktopChecked = true;
                Check_VirtualDesktop();
            }
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e) {
            m_mainWindowSettings.NullifyVRPluginsCheckbox = m_nullifyVRPluginsCheckbox.IsChecked == true;
            m_mainWindowSettings.AutoInject = m_autoInjectCheckbox.IsChecked == true;
            m_mainWindowSettings.IgnoreFutureVDWarnings = m_ignoreFutureVDWarnings;
            m_mainWindowSettings.FocusGameOnInjection = m_focusGameOnInjectionCheckbox.IsChecked == true;

            m_mainWindowSettings.Save();
        }

        private string m_lastDisplayedWarningProcess = "";
        private string[] m_discouragedPlugins = {
            "OpenVR",
            "OpenXR",
            "Oculus"
        };

        private string? AreVRPluginsPresent_InEngineDir(string enginePath) {
            string pluginsPath = enginePath + "\\Binaries\\ThirdParty";

            if (!Directory.Exists(pluginsPath)) {
                return null;
            }

            foreach (string discouragedPlugin in m_discouragedPlugins) {
                string pluginPath = pluginsPath + "\\" + discouragedPlugin;

                if (Directory.Exists(pluginPath)) {
                    return pluginsPath;
                }
            }

            return null;
        }

        private string? AreVRPluginsPresent(string gameDirectory) {
            try {
                var parentPath = gameDirectory;

                for (int i = 0; i < 10; ++i) {
                    parentPath = System.IO.Path.GetDirectoryName(parentPath);

                    if (parentPath == null) {
                        return null;
                    }

                    if (Directory.Exists(parentPath + "\\Engine")) {
                        return AreVRPluginsPresent_InEngineDir(parentPath + "\\Engine");
                    }
                }
            } catch (Exception ex) {
                Console.WriteLine($"Exception caught: {ex}");
            }

            return null;
        }

        private bool IsUnrealEngineGame(string gameDirectory, string targetName) {
            try {
                if (targetName.ToLower().EndsWith("-win64-shipping")) {
                    return true;
                }

                if (targetName.ToLower().EndsWith("-wingdk-shipping")) {
                    return true;
                }

                // Check if going up the parent directories reveals the directory "\Engine\Binaries\ThirdParty".
                var parentPath = gameDirectory;
                for (int i = 0; i < 10; ++i) {  // Limit the number of directories to move up to prevent endless loops.
                    if (parentPath == null) {
                        return false;
                    }

                    if (Directory.Exists(parentPath + "\\Engine\\Binaries\\ThirdParty")) {
                        return true;
                    }

                    if (Directory.Exists(parentPath + "\\Engine\\Binaries\\Win64")) {
                        return true;
                    }

                    parentPath = System.IO.Path.GetDirectoryName(parentPath);
                }
            } catch (Exception ex) {
                Console.WriteLine($"Exception caught: {ex}");
            }

            return false;
        }

        private string IniToString(IConfiguration config) {
            string result = "";

            foreach (var kv in config.AsEnumerable()) {
                result += kv.Key + "=" + kv.Value + "\n";
            }

            return result;
        }

        private void SaveCurrentConfig() {
            try {
                if (m_currentConfig == null || m_currentConfigPath == null) {
                    return;
                }

                var iniStr = IniToString(m_currentConfig);
                Debug.Print(iniStr);

                File.WriteAllText(m_currentConfigPath, iniStr);

                if (m_connected) {
                    SharedMemory.SendCommand(SharedMemory.Command.ReloadConfig);
                }
            } catch(Exception ex) {
                MessageBox.Show(ex.ToString());
            }
        }

        private void TextChanged_Value(object sender, RoutedEventArgs e) {
            try {
                if (m_currentConfig == null || m_currentConfigPath == null) {
                    return;
                }

                var textBox = (TextBox)sender;
                var keyValuePair = (GameSettingEntry)textBox.DataContext;

                // For some reason the TextBox.text is updated but thne keyValuePair.Value isn't at this point.
                bool changed = m_currentConfig[keyValuePair.Key] != textBox.Text || keyValuePair.Value != textBox.Text;
                var newValue = textBox.Text;

                if (changed) {
                    RefreshCurrentConfig();
                }

                m_currentConfig[keyValuePair.Key] = newValue;
                RefreshConfigUI();

                if (changed) {
                    SaveCurrentConfig();
                }
            } catch(Exception ex) { 
                Console.WriteLine(ex.ToString()); 
            }
        }

        private void ComboChanged_Value(object sender, RoutedEventArgs e) {
            try {
                if (m_currentConfig == null || m_currentConfigPath == null) {
                    return;
                }

                var comboBox = (ComboBox)sender;
                var keyValuePair = (GameSettingEntry)comboBox.DataContext;

                bool changed = m_currentConfig[keyValuePair.Key] != keyValuePair.Value;
                var newValue = keyValuePair.Value;

                if (changed) {
                    RefreshCurrentConfig();
                }

                m_currentConfig[keyValuePair.Key] = newValue;
                RefreshConfigUI();

                if (changed) {
                    SaveCurrentConfig();
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.ToString());
            }
        }

        private void CheckChanged_Value(object sender, RoutedEventArgs e) {
            try {
                if (m_currentConfig == null || m_currentConfigPath == null) {
                    return;
                }

                var checkbox = (CheckBox)sender;
                var keyValuePair = (GameSettingEntry)checkbox.DataContext;

                bool changed = m_currentConfig[keyValuePair.Key] != keyValuePair.Value;
                string newValue = keyValuePair.Value;

                if (changed) {
                    RefreshCurrentConfig();
                }

                m_currentConfig[keyValuePair.Key] = newValue;
                RefreshConfigUI();

                if (changed) {
                    SaveCurrentConfig();
                }
            } catch (Exception ex) {
                Console.WriteLine(ex.ToString());
            }
        }

        private void RefreshCurrentConfig() {
            if (m_currentConfig == null || m_currentConfigPath == null) {
                return;
            }

            InitializeConfig_FromPath(m_currentConfigPath);
        }

        private void RefreshConfigUI() {
            if (m_currentConfig == null) {
                return;
            }

            var vanillaList = m_currentConfig.AsEnumerable().ToList();
            vanillaList.Sort((a, b) => a.Key.CompareTo(b.Key));

            List<GameSettingEntry> newList = new List<GameSettingEntry>();

            foreach (var kv in vanillaList) {
                if (!string.IsNullOrEmpty(kv.Key) && !string.IsNullOrEmpty(kv.Value)) {
                    Dictionary<string, string> comboValues = new Dictionary<string, string>();
                    string tooltip = "";

                    if (ComboMapping.KeyEnums.ContainsKey(kv.Key)) {
                        var valueList = ComboMapping.KeyEnums[kv.Key];

                        if (valueList != null && valueList.ContainsKey(kv.Value)) {
                            comboValues = valueList;
                        }
                    }

                    if (GameSettingTooltips.Entries.ContainsKey(kv.Key)) {
                        tooltip = GameSettingTooltips.Entries[kv.Key];
                    }

                    newList.Add(new GameSettingEntry { Key = kv.Key, Value = kv.Value, ComboValues = comboValues, Tooltip = tooltip });
                }
            }

            if (m_iniListView.ItemsSource == null) {
                m_iniListView.ItemsSource = newList;
            } else {
                foreach (var kv in newList) {
                    var source = (List<GameSettingEntry>)m_iniListView.ItemsSource;

                    var elements = source.FindAll(el => el.Key == kv.Key);

                    if (elements.Count() == 0) {
                        // Just set the entire list, we don't care.
                        m_iniListView.ItemsSource = newList;
                        break;
                    } else {
                        elements[0].Value = kv.Value;
                        elements[0].ComboValues = kv.ComboValues;
                        elements[0].Tooltip = kv.Tooltip;
                    }
                }
            }

            m_iniListView.Visibility = Visibility.Visible;
        }

        private void InitializeConfig_FromPath(string configPath) {
            var builder = new ConfigurationBuilder().AddIniFile(configPath, optional: true, reloadOnChange: false);

            m_currentConfig = builder.Build();
            m_currentConfigPath = configPath;

            foreach (var entry in MandatoryConfig.Entries) {
                if (m_currentConfig.AsEnumerable().ToList().FindAll(v => v.Key == entry.Key).Count() == 0) {
                    m_currentConfig[entry.Key] = entry.Value;
                }
            }

            RefreshConfigUI();
        }

        private void InitializeConfig(string gameName) {
            var configDir = GetGlobalGameDir(gameName);
            var configPath = configDir + "\\config.txt";

            InitializeConfig_FromPath(configPath);
        }

        private bool m_isFirstProcessFill = true;

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            //ComboBoxItem comboBoxItem = ((sender as ComboBox).SelectedItem as ComboBoxItem);

            try {
                var box = (sender as ComboBox);
                if (box == null || box.SelectedIndex < 0 || box.SelectedIndex > m_processList.Count) {
                    return;
                }

                var p = m_processList[box.SelectedIndex];
                if (p == null || p.HasExited) {
                    return;
                }

                m_lastSelectedProcessName = p.ProcessName;
                m_lastSelectedProcessId = p.Id;

                // Show the backend this game's profile last used, defaulting to
                // Legacy for a profile that has never been injected.
                RefreshBackendVariantUI(m_lastSelectedProcessName);

                // Search for the VR plugins inside the game directory
                // and warn the user if they exist.
                if (m_lastDisplayedWarningProcess != m_lastSelectedProcessName && p.MainModule != null) {
                    m_lastDisplayedWarningProcess = m_lastSelectedProcessName;

                    var gamePath = p.MainModule.FileName;
                    
                    if (gamePath != null) {
                        var gameDirectory = System.IO.Path.GetDirectoryName(gamePath);

                        if (gameDirectory != null) {
                            var pluginsDir = AreVRPluginsPresent(gameDirectory);

                            if (pluginsDir != null) {
                                MessageBox.Show("VR plugins have been detected in the game install directory.\n" +
                                                "You may want to delete or rename these as they will cause issues with the mod.\n" +
                                                "You may also want to pass -nohmd as a command-line option to the game. This can sometimes work without deleting anything.");
                                var result = MessageBox.Show("Do you want to open the plugins directory now?", "Confirmation", MessageBoxButton.YesNo);

                                switch (result) {
                                    case MessageBoxResult.Yes:
                                        NavigateToDirectory(pluginsDir);
                                        break;
                                    case MessageBoxResult.No:
                                        break;
                                };
                            }

                            Check_VirtualDesktop();

                            m_iniListView.ItemsSource = null; // Because we are switching processes.
                            InitializeConfig(p.ProcessName);

                            if (!IsUnrealEngineGame(gameDirectory, m_lastSelectedProcessName) && !m_isFirstProcessFill) {
                                MessageBox.Show("Warning: " + m_lastSelectedProcessName + " does not appear to be an Unreal Engine title");
                            }
                        }

                        m_lastDefaultProcessListName = GenerateProcessName(p);
                    }
                }
            } catch (Exception ex) {
                Console.WriteLine($"Exception caught: {ex}");
            }
        }

        private void ComboBox_DropDownOpened(object sender, System.EventArgs e) {
            m_lastSelectedProcessName = "";
            m_lastSelectedProcessId = 0;

            FillProcessList();
            Update_InjectStatus();

            m_isFirstProcessFill = false;
        }

        private void Donate_Clicked(object sender, RoutedEventArgs e) {
            Process.Start(new ProcessStartInfo("https://patreon.com/praydog") { UseShellExecute = true });
        }

        private void Documentation_Clicked(object sender, RoutedEventArgs e) {
            Process.Start(new ProcessStartInfo("https://praydog.github.io/uevr-docs/") { UseShellExecute = true });
        }
        private void Discord_Clicked(object sender, RoutedEventArgs e) {
            Process.Start(new ProcessStartInfo("http://flat2vr.com") { UseShellExecute = true });
        }
        private void GitHub_Clicked(object sender, RoutedEventArgs e) {
            Process.Start(new ProcessStartInfo("https://github.com/praydog/UEVR") { UseShellExecute = true });
        }

        private void Inject_Clicked(object sender, RoutedEventArgs e) {
            // "Terminate Connected Process"
            if (m_connected) {
                try {
                    var pid = m_lastSharedData?.pid;

                    if (pid != null) {
                        var target = Process.GetProcessById((int)pid);

                        if (target == null || target.HasExited) {
                            return;
                        }

                        target.WaitForInputIdle(100);

                        SharedMemory.SendCommand(SharedMemory.Command.Quit);

                        if (target.WaitForExit(2000)) {
                            return;
                        }

                        target.Kill();
                    }
                } catch(Exception) {

                }

                return;
            }

            var selectedProcessName = m_processListBox.SelectedItem;

            if (selectedProcessName == null) {
                return;
            }

            var index = m_processListBox.SelectedIndex;
            var process = m_processList[index];

            if (process == null) {
                return;
            }

            // Double check that the process we want to inject into exists
            // this can happen if the user presses inject again while
            // the previous combo entry is still selected but the old process
            // has died.
            try {
                var verifyProcess = Process.GetProcessById(m_lastSelectedProcessId);

                if (verifyProcess == null || verifyProcess.HasExited || verifyProcess.ProcessName != m_lastSelectedProcessName) {
                    var processes = Process.GetProcessesByName(m_lastSelectedProcessName);

                    if (processes == null || processes.Length == 0 || !AnyInjectableProcesses(processes)) {
                        return;
                    }

                    foreach (var candidate in processes) {
                        if (IsInjectableProcess(candidate)) {
                            process = candidate;
                            break;
                        }
                    }

                    m_processList[index] = process;
                    m_processListBox.Items[index] = GenerateProcessName(process);
                    m_processListBox.SelectedIndex = index;
                }
            } catch(Exception ex) {
                MessageBox.Show(ex.Message);
                return;
            }

            // UU3D always runs the 3D Display (flat3d) runtime — the backend
            // provides the runtime itself, so no VR API DLL is injected.
            string runtimeName = "flat3d";
            bool needsRuntimeDll = false;

            if (m_nullifyVRPluginsCheckbox.IsChecked == true) {
                IntPtr nullifierBase;
                if (Injector.InjectDll(process.Id, "UEVRPluginNullifier.dll", out nullifierBase) && nullifierBase.ToInt64() > 0) {
                    if (!Injector.CallFunctionNoArgs(process.Id, "UEVRPluginNullifier.dll", nullifierBase, "nullify", true)) {
                        MessageBox.Show("Failed to nullify VR plugins.");
                    }
                } else {
                    MessageBox.Show("Failed to inject plugin nullifier.");
                }
            }

            if (!needsRuntimeDll || Injector.InjectDll(process.Id, runtimeName)) {
                try {
                    if (m_currentConfig != null) {
                        if (m_currentConfig["Frontend_RequestedRuntime"] != runtimeName) {
                            m_currentConfig["Frontend_RequestedRuntime"] = runtimeName;
                            RefreshConfigUI();
                            SaveCurrentConfig();
                        }
                    }
                } catch (Exception) {

                }

                Injector.InjectDll(process.Id, ResolveBackendDllForInjection(m_lastSelectedProcessName));
            }

            if (m_focusGameOnInjectionCheckbox.IsChecked == true)
            {
                SwitchToThisWindow(process.MainWindowHandle, true);
            }
        }

        private string GenerateProcessName(Process p) {
            return p.ProcessName + " (pid: " + p.Id + ")" + " (" + p.MainWindowTitle + ")";
        }

        [DllImport("kernel32.dll", SetLastError = true, CallingConvention = CallingConvention.Winapi)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWow64Process([In] IntPtr hProcess, [Out] out bool wow64Process);

        private bool IsInjectableProcess(Process process) {
        
            try {
                if (Environment.Is64BitOperatingSystem) {
                    try {
                        bool isWow64 = false;
                        if (IsWow64Process(process.Handle, out isWow64) && isWow64) {
                            return false;
                        }
                    } catch {
                        // If we threw an exception here, then the process probably can't be accessed anyways.
                        return false;
                    }
                }

                if (process.MainWindowTitle.Length == 0) {
                    return false;
                }

                if (process.Id == Process.GetCurrentProcess().Id) {
                    return false;
                }

                if (!m_executableFilter.IsValidExecutable(process.ProcessName.ToLower())) {
                    return false;
                }

                foreach (ProcessModule module in process.Modules) {
                    if (module.ModuleName == null) {
                        continue;
                    }

                    string moduleLow = module.ModuleName.ToLower();
                    if (moduleLow == "d3d11.dll" || moduleLow == "d3d12.dll") {
                        return true ;
                    }
                }

                // Check if the excluded processes file exists
                if (File.Exists(excludedProcessesFile)) {
                    
                    List<string> excludedProcesses = new List<string>();
    
                    // Read excluded process names from the text file
                    excludedProcesses = File.ReadAllLines(excludedProcessesFile).ToList();
    
                    // Check if the process name is in the excluded list
                    if (excludedProcesses.Contains(process.ProcessName)) {
                        return false;
                    }
                    
                }

                return false;
            } catch(Exception ex) {
                Console.WriteLine(ex.ToString());
                return false;
            }
        }

        private bool AnyInjectableProcesses(Process[] processList) {
            foreach (Process process in processList) {
                if (IsInjectableProcess(process)) {
                    return true;
                }
            }

            return false;
        }
        private SemaphoreSlim m_processSemaphore = new SemaphoreSlim(1, 1); // create a semaphore with initial count of 1 and max count of 1
        private string? m_lastDefaultProcessListName = null;

        private async void FillProcessList() {
            // Allow the previous running FillProcessList task to finish first
            if (m_processSemaphore.CurrentCount == 0) {
                return;
            }

            await m_processSemaphore.WaitAsync();

            try {
                m_processList.Clear();
                m_processListBox.Items.Clear();

                await Task.Run(() => {
                    // get the list of processes
                    Process[] processList = Process.GetProcesses();

                    // loop through the list of processes
                    foreach (Process process in processList) {
                        if (!IsInjectableProcess(process)) {
                            continue;
                        }

                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            m_processList.Add(process);
                            m_processList.Sort((a, b) => a.ProcessName.CompareTo(b.ProcessName));
                            m_processListBox.Items.Clear();

                            foreach (Process p in m_processList) {
                                string processName = GenerateProcessName(p);
                                m_processListBox.Items.Add(processName);

                                if (m_processListBox.SelectedItem == null && m_processListBox.Items.Count > 0) {
                                    if (m_lastDefaultProcessListName == null || m_lastDefaultProcessListName == processName) {
                                        m_processListBox.SelectedItem = m_processListBox.Items[m_processListBox.Items.Count - 1];
                                        m_lastDefaultProcessListName = processName;
                                    }
                                }
                            }
                        });
                    }

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        m_processListBox.Items.Clear();

                        foreach (Process process in m_processList) {
                            string processName = GenerateProcessName(process);
                            m_processListBox.Items.Add(processName);

                            if (m_processListBox.SelectedItem == null && m_processListBox.Items.Count > 0) {
                                if (m_lastDefaultProcessListName == null || m_lastDefaultProcessListName == processName) {
                                    m_processListBox.SelectedItem = m_processListBox.Items[m_processListBox.Items.Count - 1];
                                    m_lastDefaultProcessListName = processName;
                                }
                            }
                        }
                    });
                });
            } finally {
                m_processSemaphore.Release();
            }
        }
    }
}
