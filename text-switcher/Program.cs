using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
namespace Mahou
{
	static class Program {
		internal const string ProductName = "Text Switcher";
		internal static readonly bool IsDevelopment = typeof(Program).Assembly.GetName().Name == "TextSwitcher.Dev";
		internal static string DisplayName { get { return IsDevelopment ? ProductName + " Dev" : ProductName; } }
		internal static string DisplayVersion {
			get {
				var version = typeof(Program).Assembly.GetName().Version;
				return version.Revision == 0 ? version.ToString(3) : version.ToString();
			}
		}
		internal const string RestartAfter = "--restart-after";

		[STAThread]
		static void Main(string[] args) {
			if (args.Length == 2 && args[0] == RestartAfter) {
				int processId;
				if (!Int32.TryParse(args[1], out processId) || processId <= 0)
					return;
				try {
					using (var previous = Process.GetProcessById(processId))
						if (!previous.WaitForExit(10000))
							return;
				} catch (ArgumentException) {
					// The previous instance has already exited.
				}
				args = new string[0];
			}
			if (IsDevelopment) {
				MMain.Run(new string[0], null, 0, false);
				return;
			}
			// The separate updater process must not initialize the tray, keyboard hooks or settings.
			if (ReleaseUpdate.RunInstaller(args))
				return;
			string stage = null;
			int installerId = 0;
			bool signalReady = false;
			if (args.Length >= 4 && args[0] == ReleaseUpdate.StartupFlag &&
			    Int32.TryParse(args[2], out installerId) && (args[3] == "ready" || args[3] == "cleanup")) {
				stage = args[1];
				signalReady = args[3] == "ready";
				var remaining = new string[args.Length - 4];
				Array.Copy(args, 4, remaining, 0, remaining.Length);
				args = remaining;
			}
			MMain.Run(args, stage, installerId, signalReady);
		}
	}

	class MMain {
		#region DLLs
		[DllImport("user32.dll")]
		public static extern uint RegisterWindowMessage(string message);
		[System.Runtime.InteropServices.DllImport("user32.dll")]
		static extern bool SetProcessDPIAware();
		#endregion
		#region Prevent another instance variables
		internal static bool IsDevelopment { get { return Program.IsDevelopment; } }
		static readonly string instanceSuffix = IsDevelopment ? ".Dev" : "";
		/// GGPU = Global GUID PC User
		public static string GGPU_Mutex = "Global\\" +"ec511418-1d57-4dbe-a0c3-c6022b33735b_" + Environment.UserDomainName + "_" + Environment.UserName + instanceSuffix;
		public static uint ao = RegisterWindowMessage("AlreadyOpenedMahou!" + instanceSuffix);
		public static uint re = RegisterWindowMessage("RestartMahou!" + instanceSuffix);
		#endregion
		#region All Main variables, arrays etc.
		public static List<KMHook.YuKey> c_word = new List<KMHook.YuKey>();
		public static List<List<KMHook.YuKey>> c_words = new List<List<KMHook.YuKey>>();
		public static IntPtr _evt_hookID = IntPtr.Zero;
		public static IntPtr _LDevt_hookID = IntPtr.Zero;
		public static WinAPI.WinEventDelegate _evt_proc = KMHook.EventHookCallback;
		public static WinAPI.WinEventDelegate _LDevt_proc = KMHook.LDEventHook;
		public static Locales.Locale[] locales = Locales.AllList();
		public static int PHLayouts = 0;
		public static string _language = "";
		public static Dictionary<Languages.Element, string> Lang = Languages.English;
		public static Configs MyConfs;
		public static MahouUI mahou;
		public static bool C_SWITCH = false;
		public static IntPtr MAHOU_HANDLE;
		public static RawInputForm rif;
		internal static string[] StartupArguments { get; private set; }
		public static System.Threading.Timer _logTimer = new System.Threading.Timer((_) => { try { Logging.UpdateLog(); } catch (Exception e) { Logging.Log(()=>"Error updating log, details:\r\n" + e.Message);}}, null, 20, 300);
		public static List<string> lcnmid = new List<string>();
		#endregion
		internal static void Run(string[] args, string updateStage, int installerId, bool signalReady) {
			StartupArguments = args;
			Application.EnableVisualStyles(); // at first enable styles.
			SetProcessDPIAware();
			//Catch any error during program runtime
			AppDomain.CurrentDomain.UnhandledException += (obj, arg) => {
				var e = (Exception)arg.ExceptionObject;
				Logging.Log(()=>"Unexpected error occurred, " + Program.DisplayName + " exited, error details:\r\n" + e.Message+"\r\n" + e.StackTrace, 1);
			};
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			if (System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "ru")
				Lang = Languages.Russian;
			using (var mutex = new Mutex(false, GGPU_Mutex)) {
				bool ownsMutex;
				try { ownsMutex = mutex.WaitOne(0, false); }
				catch (AbandonedMutexException) { ownsMutex = true; }
				if (!ownsMutex) {
					if (IsDevelopment) {
						WinAPI.PostMessage((IntPtr)0xffff, ao, 0, 0);
						return;
					}
					if (args.Length > 0) {
						var arg1 = args[0].ToUpper();
						if (arg1.StartsWith("/R") || arg1.StartsWith("-R") || arg1.StartsWith("R")) {
							WinAPI.PostMessage((IntPtr)0xffff, re, 0, 0);
							return;
						}
					}
					if (!IgnoreDuplicateLaunch()) {
						WinAPI.PostMessage((IntPtr)0xffff, ao, 0, 0);
					} else {
						Logging.Log(()=>"Ignored another exe launch.");
					}
					return;
				}
				if (IsDevelopment) {
					MahouUI.nPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Profile");
					Directory.CreateDirectory(MahouUI.nPath);
					C_SWITCH = true;
				} else {
					if (args.Length > 1) {
						var arg1 = args[0].ToUpperInvariant();
						if (arg1.StartsWith("/C") || arg1.StartsWith("-C") || arg1.StartsWith("C")) {
							try {
								MahouUI.nPath = Directory.CreateDirectory(args[1]).FullName;
								C_SWITCH = true;
							} catch (Exception e) {
								Logging.Log(() => "Can't open configuration directory: " + e.Message, 1);
							}
						}
					}
					if (!C_SWITCH)
						ProfileFiles.ImportAppData();
				}
				Configs.filePath = ProfileFiles.SettingsPath(MahouUI.nPath);
				bool firstDevRun = IsDevelopment && !File.Exists(ProfileFiles.ReadSettingsPath(MahouUI.nPath));
				MyConfs = new Configs();
				if (IsDevelopment) {
					var dictionary = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AS_dict.txt");
					var profileDictionary = Path.Combine(MahouUI.nPath, "AS_dict.txt");
					if (!File.Exists(profileDictionary) && File.Exists(dictionary))
						File.Copy(dictionary, profileDictionary);
					if (firstDevRun) {
						MyConfs.Write("Snippets", "SnippetsEnabled", "true");
						MyConfs.Write("AutoSwitch", "Enabled", "true");
						MyConfs.WriteToDisk();
					}
				} else if (!C_SWITCH && (Configs.forceAppData || MyConfs.ReadBool("Functions", "AppDataConfigs"))) {
					MahouUI.nPath = ProfileFiles.AppDataDirectory;
					var appDataSettings = ProfileFiles.SettingsPath(MahouUI.nPath);
					Directory.CreateDirectory(MahouUI.nPath);
					if (!File.Exists(appDataSettings))
						File.Copy(Configs.filePath, appDataSettings);
					if (Configs.filePath != appDataSettings) {
						Configs.filePath = appDataSettings;
						MyConfs = new Configs();
					}
					if (Configs.forceAppData && Configs.fine)
						MyConfs.Write("Functions", "AppDataConfigs", "true");
				}
				MahouUI.latest_save_dir = MahouUI.nPath;
				if (MyConfs.ReadBool("FirstStart", "First")) {
					if (System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "ru") {
						MyConfs.WriteSave("Appearence", "Language", "Русский");
						MahouUI.InitLanguage();
						MyConfs.WriteSave("Layouts", "SpecificLayout1", Lang[Languages.Element.SwitchBetween]);
						MyConfs.WriteSave("FirstStart", "First", "False");
						MyConfs.WriteSave("Timings", "ExcludedPrograms", "LA.exe SomeProg.exe");
					}
				} else {
					MahouUI.InitLanguage();
				}
				RefreshLCnMID();
				//for first run, add your locale 1 & locale 2 to settings
				if (MyConfs.Read("Layouts", "MainLayout1") == "" && MyConfs.Read("Layouts", "MainLayout2") == "") {
					Logging.Log(()=>"Initializing locales.");
					MyConfs.Write("Layouts", "MainLayout1", lcnmid[0]);
					if (lcnmid.Count > 1)
						MyConfs.Write("Layouts", "MainLayout2", lcnmid[1]);
					MyConfs.WriteToDisk();
				}
				mahou = new MahouUI();
				var workArea = Screen.PrimaryScreen.WorkingArea;
				mahou.Location = new System.Drawing.Point(
					workArea.Left + (workArea.Width - mahou.Width) / 2,
					workArea.Top + (workArea.Height - mahou.Height) / 2
				);
				rif = new RawInputForm();
				Locales.IfLessThan2();
				if (MyConfs.Read("Layouts", "MainLayout1") == "" && MyConfs.Read("Layouts", "MainLayout2") == "") {
					mahou.cbb_MainLayout1.SelectedIndex = 0;
					if (lcnmid.Count > 1)
						mahou.cbb_MainLayout2.SelectedIndex = 1;
				}
				_evt_hookID = WinAPI.SetWinEventHook(WinAPI.EVENT_SYSTEM_FOREGROUND, WinAPI.EVENT_SYSTEM_FOREGROUND,
				                                     IntPtr.Zero, _evt_proc, 0, 0, WinAPI.WINEVENT_OUTOFCONTEXT);
				_LDevt_hookID = WinAPI.SetWinEventHook(WinAPI.EVENT_OBJECT_FOCUS, WinAPI.EVENT_OBJECT_FOCUS,
				                                     IntPtr.Zero, _LDevt_proc, 0, 0, WinAPI.WINEVENT_OUTOFCONTEXT);
				if (args.Length != 0) {
					if (args[0] == "_!_updated_!_") {
						Logging.Log(()=>Program.DisplayName + " updated.");
						mahou.ToggleVisibility();
						MessageBox.Show(Lang[Languages.Element.UpdateComplete], Lang[Languages.Element.UpdateComplete],
						                MessageBoxButtons.OK, MessageBoxIcon.Information);
					}
					if (args[0] == "_!_silent_updated_!_") {
						Logging.Log(()=>Program.DisplayName + " silently updated.");
						mahou.icon.trIcon.Visible = true;
						mahou.icon.trIcon.ShowBalloonTip(1000, Lang[Languages.Element.UpdateComplete], mahou.Text, ToolTipIcon.Info);
						mahou.icon.trIcon.BalloonTipClicked += (_, __) => mahou.ToggleVisibility();
						if (!MahouUI.TrayIconVisible)
							KMHook.DoLater(() => mahou.Invoke((MethodInvoker)delegate { mahou.icon.trIcon.Visible = false; }), 1005);
					}
				}
				MyConfs.WriteToDisk();
//				if (!string.IsNullOrEmpty(MahouUI.MainLayout1))
				MahouUI.GlobalLayout = MahouUI.currentLayout = Locales.GetCurrentLocale();
				Logging.Log(()=>"Starting dedicated keyboard events processing thread...");
				Threads.Run(KMHook.ListenKeyboardThread, TaskCreationOptions.LongRunning);
				mahou.ScheduleStartupUpdateCheck();
				mahou.InitializeSettingsSync();
				mahou.InitializeAutomaticBackup();
				if (updateStage != null) {
					EventHandler startupComplete = null;
					startupComplete = (_, __) => {
						Application.Idle -= startupComplete;
						try { ReleaseUpdate.FinishStartup(updateStage, installerId, signalReady); }
						catch (Exception error) { Logging.Log(() => "Could not finish the update: " + error.Message, 1); }
					};
					Application.Idle += startupComplete;
				}
				Application.Run();
				mutex.ReleaseMutex();
			}
		}
		static bool IgnoreDuplicateLaunch() {
			var appData = ProfileFiles.AppDataDirectory;
			var path = ProfileFiles.ReadSettingsPath(File.Exists(Path.Combine(appData, ".force"))
				? appData : AppDomain.CurrentDomain.BaseDirectory);
			try {
				bool ignore;
				return File.Exists(path) && Boolean.TryParse(new INI(File.ReadAllText(path))
					.GetValue("Hidden", "IGNORE_exe_launch_show_window"), out ignore) && ignore;
			} catch (IOException) { return false; }
			catch (UnauthorizedAccessException) { return false; }
		}
        public static void RefreshLCnMID() {
        	MMain.locales = Locales.AllList();
        	lcnmid.Clear();
			foreach (var lc in locales) {	
				lcnmid.Add(lc.Lang + "(" + lc.uId + ")");
			}
        }
		public static bool MahouActive() {
			var ActHandle = WinAPI.GetForegroundWindow();
			if (ActHandle == IntPtr.Zero) {
				return false;
			}
			var active = mahou.SettingsHandle == ActHandle;
			Logging.Log(()=>Program.DisplayName + " is active = ["+active+"]" + ", settings handle [" + mahou.SettingsHandle +"], foreground handle ["+ActHandle+"]");
			return active;
		}
	}
}
