using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using WpfComboBox = System.Windows.Controls.ComboBox;
using WpfTextBox = System.Windows.Controls.TextBox;
using WpfTextBlock = System.Windows.Controls.TextBlock;
using WpfVisibility = System.Windows.Visibility;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Net;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Reflection;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Web;
using System.Threading.Tasks;

namespace Mahou {
	public partial class MahouUI : Form {
		#region Variables
		// Hotkeys, HKC => HotKey Convert
		public Hotkey Mainhk, ExitHk, HKCLast, HKCSelection, HKCLine, HKSymIgn, HKConMorWor,
			  	      HKTitleCase, HKRandomCase, HKSwapCase, HKTransliteration, HKRestart, 
			  	      HKToggleLP, HKShowST, HKToggleMahou, HKUpperCase, HKLowerCase, HKCycleCase,
			  	      HKSelCustConv, HKShCMenuUM;
		public List<Hotkey> SpecificSwitchHotkeys = new List<Hotkey>();
		/// <summary>
		/// Hotkey OK to fire action bools.
		/// </summary>
		public bool hksTTCOK, hksTRCOK, hksTSCOK, hksTrslOK, hkShWndOK, hkcwdsOK, hklOK, 
					hksOK, hklineOK, hkSIOK, hkExitOK, hkToglLPOK, hkShowTSOK, hkToggleMahouOK, hkUcOK, hklcOK, hkccOK,
					hkSCCok, hkSCMUM, hkCLLCS_toOK;
		public static string nPath = AppDomain.CurrentDomain.BaseDirectory, CustomSound, CustomSound2, Redefines;
		public static int ACT_Match = 0, TrayHoverMahouMM = 0, explorer_pid = -1, explorer_not_found_tries = 0;
		public static volatile bool LoggingEnabled;
		public static bool dummy, CapsLockDisablerTimer, LangPanelUpperArrow, mouseLTUpperArrow, caretLTUpperArrow,
						   ShiftInHotkey, AltInHotkey, CtrlInHotkey, WinInHotkey, AutoStartAsAdmin, UseJKL, AutoSwitchEnabled, ReadOnlyNA,
						   SoundEnabled, UseCustomSound, SoundOnAutoSwitch, SoundOnConvLast, SoundOnSnippets, SoundOnLayoutSwitch,
						   UseCustomSound2, SoundOnAutoSwitch2, SoundOnConvLast2, SoundOnSnippets2, SoundOnLayoutSwitch2, TrOnDoubleClick,
						   TrEnabled, TrBorderAero, OnceSpecific, WriteInputHistory, UsePaste,
						   WriteInputHistoryByDate, WriteInputHistoryHourly, MahouMM = false,
						   hk_result, multi_continue = true, ZxZ = true, configs_loading, AutoSwitchUsePaste;
		public static List<int> HKBlockAlt = new List<int>();
		public static bool BlockAltUpNOW = false;
		static bool snip_checking, as_checking, check_ASD_size = true;
		public static bool ENABLED = true, reload_snip = false;
		#region Timers
		static Timer overlay_excluder;
		static Timer tmr = new Timer();
		static Timer stimer = new Timer();
		public Timer ICheck = new Timer();
		public Timer ScrlCheck = new Timer();
		public Timer crtCheck = new Timer();
		public Timer capsCheck = new Timer();
		public Timer flagsCheck = new Timer();
		public Timer persistentLayout1Check = new Timer();
		public Timer persistentLayout2Check = new Timer();
		public Timer langPanelRefresh = new Timer();
		public Timer res = new Timer();
		public Timer resC = new Timer();
		#endregion
		#region [Hidden]
		public static bool __setlayoutForce, __setlayoutOnlyWM, nomemoryflush, LibreCtrlAltShiftV, __selection, __selection_nomouse, CycleCaseReset,
							OVEXDisabled, ClipBackOnlyText, MahouMMTrayHoverLostFocusClose, CycleCaseSaveBase, cmdbackfix;
		public static string ReselectCustoms, AutoCopyTranslation = "", CycleCaseBase;
		static string CycleCaseOrder = "TULSR", tas, ncs;
		static int arm;
		public static int __pasteRestoreDelay = 300, __pasteKeyPressDelay;
		static Timer armt = new Timer();
		#endregion
		static uint lastTrayFlagLayout = 0;
		public static Bitmap FLAG, ITEXT;
		public string SnippetsExpandType = "", SnippetsExpKeyOther = "";
		int titlebar = 12;
		public static int SnippetsCount, AutoSwitchCount, InputHistoryBackSpaceWriteType;
		public int DoubleHKInterval = 200, SelectedTextGetMoreTriesCount, DelayAfterBackspaces;
		#region Temporary variables
		/// <summary> Translate Panel Colors</summary>
		public static Color TrFore, TrBack, TrBorder;
		public static Font TrText, TrTitle;
		public static int TrTransparency, Layout1ModifierKey, Layout2ModifierKey, LayoutDModifierKey, LayoutSModifierKey;
		public static uint LayoutSModifierLayout;
		/// <summary> In memory settings, for timers/hooks.</summary>
		public static bool DiffAppearenceForLayouts, LDForCaretOnChange, LDForMouseOnChange, ScrollTip, AddOneSpace,
					TrayFlags, TrayText, SymIgnEnabled, TrayIconVisible, SnippetsEnabled, ChangeLayouByKey, EmulateLS,
					RePress, BlockHKWithCtrl, blueIcon, SwitchBetweenLayouts, SelectedTextGetMoreTries, ReSelect,
					ConvertSelectionLS, ConvertSelectionLSPlus, MCDSSupport, OneLayoutWholeWord,
					MouseTTAlways, OneLayout, MouseLangTooltipEnabled, CaretLangTooltipEnabled, QWERTZ_fix, 
					SnippetSpaceAfter, SnippetsSwitchToGuessLayout,
					AutoSwitchSpaceAfter, AutoSwitchSwitchToGuessLayout, GuessKeyCodeFix,
					LDForCaret, LDForMouse, LDUseWindowsMessages, RemapCapslockAsF18, Add1NL, PersistentLayoutOnWindowChange, PersistentLayoutOnlyOnce,
					PersistentLayoutForLayout1, PersistentLayoutForLayout2, UseDelayAfterBackspaces;
		/// <summary> Temporary modifiers of hotkeys. </summary>
		string Mainhk_tempMods, ExitHk_tempMods, HKCLast_tempMods, HKCSelection_tempMods, 
			    HKCLine_tempMods, HKSymIgn_tempMods, HKConMorWor_tempMods, HKTitleCase_tempMods,
 				HKRandomCase_tempMods, HKSwapCase_tempMods, HKTransliteration_tempMods, HKRestart_tempMods,
 				HKToggleLangPanel_tempMods, HKShowSelectionTranslate_tempMods, HKToggleMahou_tempMods, HKToUpper_tempMods,
 				HKToLower_tempMods, HKCycleCase_tempMods, HKSelCustConv_tempMods, HKShCMenuUM_tempMods;
		/// <summary> Temporary key of hotkeys. </summary>
		int Mainhk_tempKey, ExitHk_tempKey, HKCLast_tempKey, HKCSelection_tempKey,
			    HKCLine_tempKey, HKSymIgn_tempKey, HKConMorWor_tempKey, HKTitleCase_tempKey,
 				HKRandomCase_tempKey, HKSwapCase_tempKey, HKTransliteration_tempKey, HKRestart_tempKey,
 				HKToggleLangPanel_tempKey, HKShowSelectionTranslate_tempKey, HKToggleMahou_tempKey, HKToUpper_tempKey,
 				HKToLower_tempKey, HKCycleCase_tempKey, HKSelCustConv_tempKey, HKShCMenuUM_tempKey;
		/// <summary> Temporary Enabled of hotkeys. </summary>
		bool Mainhk_tempEnabled, ExitHk_tempEnabled, HKCLast_tempEnabled, HKCSelection_tempEnabled,
			    HKCLine_tempEnabled, HKSymIgn_tempEnabled, HKConMorWor_tempEnabled, HKTitleCase_tempEnabled,
 				HKRandomCase_tempEnabled, HKSwapCase_tempEnabled, HKTransliteration_tempEnabled, HKRestart_tempEnabled,
 				HKToggleLangPanel_tempEnabled, HKShowSelectionTranslate_tempEnabled, HKToggleMahou_tempEnabled,
 				HKToUpper_tempEnabled, HKToLower_tempEnabled, HKCycleCase_tempEnabled, HKShCMenuUM_tempEnabled;
		public static bool HKSelCustConv_tempEnabled;
		/// <summary> Temporary Double of hotkeys. </summary>
		bool Mainhk_tempDouble, ExitHk_tempDouble, HKCLast_tempDouble, HKCSelection_tempDouble,
			    HKCLine_tempDouble, HKSymIgn_tempDouble, HKConMorWor_tempDouble, HKTitleCase_tempDouble,
 				HKRandomCase_tempDouble, HKSwapCase_tempDouble, HKTransliteration_tempDouble,
 				HKToggleLangPanel_tempDouble, HKShowSelectionTranslate_tempDouble, HKToggleMahou_tempDouble,
 				HKToUpper_tempDouble, HKToLower_tempDouble, HKCycleCase_tempDouble, HKSelCustConv_tempDouble, HKShCMenuUM_tempDouble;
		/// <summary> Temporary colors of LangDisplays appearece. </summary>
		public static Color LDMouseFore_temp, LDCaretFore_temp, LDMouseBack_temp, LDCaretBack_temp, 
		 	  Layout1Fore_temp, Layout2Fore_temp, Layout1Back_temp, Layout2Back_temp;
		/// <summary> Temporary fonts of LangDisplays appearece. </summary>
		public static Font LDMouseFont_temp, LDCaretFont_temp, Layout1Font_temp, Layout2Font_temp;
		/// <summary> Temporary use flags of LangDisplays appearece. </summary>
		public static bool LDMouseUseFlags_temp, LDCaretUseFlags_temp;
		/// <summary> Temporary transparent backgrounds of LangDisplays appearece. </summary>
		public static bool LDMouseTransparentBack_temp, LDCaretTransparentBack_temp,
     		 Layout1TransparentBack_temp, Layout2TransparentBack_temp;
		/// <summary> Temporary positions of LangDisplays appearece. </summary>
		public static int LDMouseY_Pos_temp, LDCaretY_Pos_temp, LDMouseX_Pos_temp, LDCaretX_Pos_temp, 
		 	  Layout1Y_Pos_temp, Layout2Y_Pos_temp, Layout1X_Pos_temp, Layout2X_Pos_temp,
		 	  MCDS_Xpos_temp, MCDS_Ypos_temp, MCDS_TopIndent_temp, MCDS_BottomIndent_temp;
		/// <summary> Temporary sizes of LangDisplays appearece. </summary>
		public static int LDMouseHeight_temp, LDCaretHeight_temp, LDMouseWidth_temp, LDCaretWidth_temp, 
		 	  Layout1Height_temp, Layout2Height_temp, Layout1Width_temp, Layout2Width_temp;
		/// <summary>
		/// Temporary list boxes indexes before and after settings loaded.
		/// </summary>
		public int tmpHotkeysIndex, tmpLangTTAppearenceIndex;
		/// <summary> Temporary hotkey key of hotkey in txt_Hotkey. </summary>
		int txt_Hotkey_tempKey;
		/// <summary> Temporary hotkey modifiers of hotkey in txt_Hotkey. </summary>
		string txt_Hotkey_tempModifiers;
		/// <summary> Temporary persistent layout's processes. </summary>
		public string PersistentLayout1Processes, PersistentLayout2Processes;
		/// <summary> Temporary layouts, etc.. </summary>
		public static string Layout1, Layout2, Layout3, Layout4, 
			MainLayout1, MainLayout2, EmulateLSType, Layout1TText, Layout2TText;
		/// <summary> Temporary specific keys. </summary>
		public int Key1, Key2, Key3, Key4;
		/// <summary> LangPanel temporary bool variables. </summary>
		public static bool LangPanelDisplay, LangPanelBorderAero, langPanelRefreshAfrerApply;
		/// <summary> LangPanel temporary int variables. </summary>
		public int LangPanelRefreshRate, LangPanelTransparency;
		/// <summary> LangPanel temporary color variables. </summary>
		public Color LangPanelForeColor, LangPanelBackColor, LangPanelBorderColor;
		/// <summary> LangPanel temporary position variable. </summary>
		public Point LangPanelPosition;
		/// <summary> LangPanel temporary font variable. </summary>
		public Font LangPanelFont;
		/// <summary> Static last layout for LangPanel. </summary>
		public static uint lastLayoutLangPanel = 0;
		#endregion
		public TrayIcon icon;
		public LangDisplay mouseLangDisplay = new LangDisplay();
		public LangDisplay caretLangDisplay = new LangDisplay();
		public LangPanel _langPanel;
		public TranslatePanel _TranslatePanel;
		uint latestL = 0, latestCL = 0;
		static string decim = ",";
		public static uint currentLayout, GlobalLayout;
		public static uint MAIN_LAYOUT1, MAIN_LAYOUT2, CTRL_ALT_TemporaryLayout;
		bool onepass = true, onepassC = true;
		/// <summary>
		/// Has a lot of values/keys taken from dynamic controls:<br/>
		/// txt_keyN - HotkeyBox,<br/> 
		/// ^---> ADDONS: _mods - to get modifiers, _key - to get keyCode.<br/>
		/// chk_winN - Use Win modifier in hotkey, <br/>
		/// lbl_arrN - Arrow label, [has no values]<br/>
		/// cbb_typN - Switch type(To specific layout or switch between).
		/// </summary>

		public static Dictionary<string, string> TrSetsValues = new Dictionary<string, string>();
		static string latestSwitch = "null";
		const string SYNC_HOST = "https://hastebin.com";
		const string SYNC_HOST2 = "https://0x0.st";
		const string SYNC_HOST3 = "https://pixeldrain.com/api/file";
		const string SYNC_SEP = "#------>";
		readonly string[] SYNC_NAMES = { ProfileFiles.SettingsName, "snippets.txt", "history.txt", "TSDict.txt", ProfileFiles.MenuName };
		readonly string[] SYNC_TYPES = { "ini", "sni", "his", "tdi", "mm" };
		// From more configs
		ColorDialog clrd = new ColorDialog();
		FontDialog fntd = new FontDialog();
		public static FontConverter fcv = new FontConverter();
		public static string snipfile = Path.Combine(MahouUI.nPath, "snippets.txt");
		public static string AS_dictfile = Path.Combine(MahouUI.nPath, "AS_dict.txt");
		public static string latest_save_dir = "";
		public static string AutoSwitchDictionaryRaw = "";
		public static bool AutoSwitchDictionaryTooBig = false;
		public static Point LDC_lp = new Point(0,0);
		public static int LD_MouseSkipMessagesCount = 0;
		public static List<IntPtr> PERSISTENT_LAYOUT1_HWNDs = new List<IntPtr>(); 
		public static List<IntPtr> NOT_PERSISTENT_LAYOUT1_HWNDs = new List<IntPtr>(); 
		public static List<IntPtr> PERSISTENT_LAYOUT2_HWNDs = new List<IntPtr>(); 
		public static List<IntPtr> NOT_PERSISTENT_LAYOUT2_HWNDs = new List<IntPtr>(); 
		#endregion
		public MahouUI() {
			if (!MMain.IsDevelopment) DeleteTrash();
			MMain.MAHOU_HANDLE = Handle;
			InitializeSettingsFields();
			persistentLayout1Programs = new PersistentLayoutProgramList(this, grb_PersistentLayout1);
			persistentLayout2Programs = new PersistentLayoutProgramList(this, grb_PersistentLayout2);
			InitializeProgramExclusionEditor();
			InitializeSleepSettings();
			if (MMain.C_SWITCH) {
				chk_AppDataConfigs.IsEnabled = false;
			}
			if (MMain.IsDevelopment) {
				chk_AutoStart.IsEnabled = cbb_AutostartType.IsEnabled = false;
				chk_GetLayoutFromJKL.IsEnabled = false;
				chk_StartupUpdatesCheck.IsEnabled = btn_CheckForUpdates.IsEnabled = false;
			}
			// Visual designer always wants to put that string into resources, blast it!
			txt_Snippets.Text = "-><"+KMHook.__ANY__+">====><"+KMHook.__ANY__+">__cursorhere()</"+KMHook.__ANY__+"><====\r\n->textswitcher\r\n====>" + KMHook.exps[0] + "<====\r\n->eml\r\n====>BladeMight@" +
	"gmail.com<====\r\n->nowtime====>__date(HH:mm:ss)<====\r\n->nowdate====>__date(dd/MM/yyyy)<====\r\n->datepretty====>__date(dd, ddd MMM)<===="+
	"\r\n->textswitcherver====>__version()<====\r\n->textswitchertitle====>__title()<====\r\n->env_system====>__system()<====\r\n->date_esc====>\\__date(HH:mm:ss)<====";
			// Switch to more secure connection.
			ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
			nud_LangTTPositionX.Minimum = nud_LangTTPositionY.Minimum = -100;
           	LoadConfigs();
			InitializeListBoxes();
			// Set minnimum values because they're ALWAYS restores to 0 after Form Editor is used.
		    nud_CapsLockRefreshRate.Minimum = nud_DoubleHK2ndPressWaitTime.Minimum =
		        nud_LangTTCaretRefreshRate.Minimum = nud_LangTTMouseRefreshRate.Minimum =
				nud_ScrollLockRefreshRate.Minimum =	nud_TrayFlagRefreshRate.Minimum = 
		    	nud_PersistentLayout1Interval.Minimum = nud_PersistentLayout2Interval.Minimum =	1;
			Text = Program.DisplayName + " " + Program.DisplayVersion;
			if (MMain.IsDevelopment && ____.commit != "") {
				Text += " <"+____.commit+">";
				MMain.MyConfs.Write("Updates", "LatestCommit", ____.commit);
				MMain.MyConfs.WriteToDisk();
			}
			else if (MMain.IsDevelopment) {
				var commit = MMain.MyConfs.Read("Updates", "LatestCommit");
				if (commit.Length == 7)
					Text += " <"+commit+">";
			}
			BuildSettingsWindow();
			RegisterHotkeys();
			Memory.Flush();
		}
		static NotifyIcon[] Ticons;
		static Timer ttmr;
		static bool[] nvisible;
		public static void NCS_tray() {
			var icons = new []{Properties.Resources.num, Properties.Resources.caps, Properties.Resources.scr};
			var icons_on = new []{Properties.Resources.num_on, Properties.Resources.caps_on, Properties.Resources.scr_on};
			if (Ticons == null)
				Ticons = new NotifyIcon[3];
			if (nvisible != null) {
				if (String.IsNullOrEmpty(ncs) && (nvisible[0] || nvisible[1] || nvisible[2])) {
					NCS_destroy(); return;
				} else {
					var visible = new []{ncs.Contains("N"), ncs.Contains("C"), ncs.Contains("S")};
					for (int v = 0; v<3; v++) {
						if (Ticons[v] == null) continue;
						if (!visible[v] || !nvisible[v]) { // if one of them off, remove 
							Ticons[v].Visible = false;
						}
					}
				}
			}
			nvisible = new []{ncs.Contains("N"), ncs.Contains("C"), ncs.Contains("S")};
			var Tstates = new bool[3]{Control.IsKeyLocked(Keys.NumLock), Control.IsKeyLocked(Keys.CapsLock), Control.IsKeyLocked(Keys.Scroll)};
			for (int v = 0; v < 3; v++) {
				if (!nvisible[v])continue;
				NotifyIcon t;
				if (Ticons[v] == null) t = new NotifyIcon(); else t = Ticons[v];
				t.Text = Program.DisplayName + " · " + new[] { "Num Lock", "Caps Lock", "Scroll Lock" }[v];
				if (Tstates[v])
					t.Icon = Icon.FromHandle(icons_on[v].GetHicon());
				else
					t.Icon = Icon.FromHandle(icons[v].GetHicon());
				Ticons[v] = t;
			}
			for(int v = 2; v >=0; v--) { 
				if (!nvisible[v])continue;
				Ticons[v].Visible = true; 
			}
			if (ttmr == null) {
				ttmr = new Timer();
				ttmr.Tick += (_, __) => {
					var tTstates = new bool[3]{Control.IsKeyLocked(Keys.NumLock), Control.IsKeyLocked(Keys.CapsLock), Control.IsKeyLocked(Keys.Scroll)};
					int diff = 0;
					for (int v = 0; v < 3; v++) {
						if (!nvisible[v])continue;
						var t = Ticons[v];
						if (Tstates[v] == tTstates[v])continue;
						diff++;
						if (tTstates[v])
							t.Icon = Icon.FromHandle(icons_on[v].GetHicon());
						else
							t.Icon = Icon.FromHandle(icons[v].GetHicon());
					}
					if (diff >0) 
						Tstates = tTstates;
				};
				ttmr.Interval = 50;
				ttmr.Start();
			}
		}
		public static void NCS_destroy() {
			if (ttmr != null) {
				ttmr.Stop();
				ttmr.Dispose();
				ttmr = null;
			}
			if (Ticons != null) {
				for (int v = 0; v<3; v++) {
					if (Ticons[v] == null) continue;
					if (Ticons[v].Visible) Ticons[v].Visible = false;
					Ticons[v].Dispose();
				}
				Ticons = null;
			}
		}
		public static double xr = 1, yr = 1;
		public static void DPISCALE_CONTROL(Control c) {
			int ww = Convert.ToInt32(Convert.ToDouble(c.Width)*xr);
			int hh = Convert.ToInt32(Convert.ToDouble(c.Height)*yr);
			c.Width = ww;
			c.Height = hh;
//			Debug.WriteLine(ww + " x " + hh);
		}
		public static void DPIPOS_CONTROL(Control c) {
			int xx = Convert.ToInt32(Convert.ToDouble(c.Location.X)*xr);
			int yy = Convert.ToInt32(Convert.ToDouble(c.Location.Y)*yr);
			c.Location = new Point(xx, yy);
//			Debug.WriteLine(xx + " p " + yy);
		}
		public static Control[] ALLCONTROLS(Control c) {
			if (c == null) {return new Control[]{};}
			List<Control> ctrls = new List<Control>();
			foreach (Control con in c.Controls) {
				ctrls.Add(con);
				ctrls.AddRange(ALLCONTROLS(con));
			}
			return ctrls.ToArray();
		}
		public static void DPISCALE(Control cxx, bool nox = false) {
			float dx, dy;
			Graphics g = cxx.CreateGraphics();
			try { dx = g.DpiX; dy = g.DpiY; }
			finally { g.Dispose(); }
			var es = Convert.ToSingle(96);
			if (dx.Equals(es) && dy.Equals(es)) { return; }
			xr = dx/96;
			yr = dx/96;
			Control[] Cons = new Control[]{cxx /*, _TranslatePanel, _langPanel, caretLangDisplay, mouseLangDisplay*/};
			foreach(Control x in Cons) {
				var cs = ALLCONTROLS(x);
				if (!nox) {
					DPIPOS_CONTROL(x);
					DPISCALE_CONTROL(x);
				}
				foreach (var c in cs) {
					DPIPOS_CONTROL(c);
					DPISCALE_CONTROL(c);
				}
			}
		}
		public static void chrome_window_alt_fix() {
			var last = Locales.ActiveWindow();
			var f = new Form();
			f.FormBorderStyle = FormBorderStyle.None;
			f.MaximizeBox = f.MinimizeBox = false;
			f.TopMost = true;
			f.Width = f.Height = 1;
			f.Location = new Point(0, 0);
			f.Show();
			WinAPI.SetForegroundWindow(f.Handle);
			KInputs.MakeInput(new [] {
		                  	KInputs.AddKey(Keys.LMenu, false),
		                  	KInputs.AddKey(Keys.RMenu, false)});
			System.Threading.Thread.Sleep(1);
			f.Dispose();
			WinAPI.SetForegroundWindow(last);
		}
		#region WndProc(Hotkeys) & Functions
		protected override void WndProc(ref Message m) {
			if (keepAwake != null && m.Msg == KeepAwake.WM_POWERBROADCAST && m.WParam.ToInt32() == KeepAwake.PBT_APMRESUMEAUTOMATIC)
				keepAwake.Resume();
			if (m.Msg == MMain.ao) { // ao = Already Opened
				ToggleVisibility();
        		Logging.Log(()=>"Another instance detected, closing it.");
			}
			if (m.Msg == MMain.re) { // Restart Mahou
				Logging.Log(()=>"Restarting " + Program.DisplayName + " from command line...");
				Restart();
			}
//			Logging.Log(()=>"MSG: "+m.Msg+", LP: "+m.LParam+", WP: "+m.WParam+", KMS: "+KMHook.self+" 0x312");
			if (m.Msg == WinAPI.WM_HOTKEY) {
				int hotkeyId = m.WParam.ToInt32();
				var exclusions = ENABLED ? KMHook.GetProgramExclusions() : ExcludedFeatures.None;
				if (IsProgramHotkeyExcluded(hotkeyId, exclusions))
					return;
				if (HKBlockAlt.Contains(hotkeyId)) {
					BlockAltUpNOW = true;
				}
				var id = (Hotkey.HKID)m.WParam.ToInt32();
				var mods = (int)m.LParam & 0xFFFF;
				if (mods == WinAPI.MOD_ALT) { // Experimental fix for [only Alt] + something.
					if (Locales.ActiveWindowClassName(40).Contains("Chrome_WidgetWin")) {
						chrome_window_alt_fix();
					} else
						KInputs.MakeInput(new [] {
					                  	KInputs.AddKey(Keys.LMenu, false),
					                  	KInputs.AddKey(Keys.RMenu, false),
					                  	KInputs.AddKey(Keys.LMenu, true)});
					
				}
				if (m.WParam.ToInt32() == 774) {
					AutoSwitchEnabled = !AutoSwitchEnabled;
					ShowTooltip(MMain.Lang[Languages.Element.tab_AutoSwitch] + ": "+ (AutoSwitchEnabled?"ON":"OFF"), 1000);
					if (AutoSwitchEnabled && (KMHook.as_corrects == null)) {
						if (File.Exists(AS_dictfile)) {
							AutoSwitchDictionaryRaw = File.ReadAllText(AS_dictfile);
							AutoSwitchDictionaryTooBig = AutoSwitchDictionaryRaw.Length > 710000;
							ChangeAutoSwitchDictionaryTextBox();
							UpdateSnippetCountLabel(AutoSwitchDictionaryRaw, lbl_AutoSwitchWordsCount, false);
						}
						KMHook.ReInitSnippets();
						Debug.WriteLine("Reinit AutoSwitch Dictionary");
					}
					Debug.WriteLine("ToggleAutoSwitch..$" + AutoSwitchEnabled);
				}
				#region Convert multiple words 
				if (m.WParam.ToInt32() >= 100 && m.WParam.ToInt32() <= 109 && KMHook.waitfornum) {
					int wordnum = m.WParam.ToInt32() - 100;
					if (wordnum == 0) wordnum = 10;
					Logging.Log(()=>"Attempt to convert " + wordnum + " word(s).");
					var words = new List<KMHook.YuKey>();
					try {
						var wasLocale = Locales.GetCurrentLocale();
						if (MahouUI.UseJKL && !KMHook.JKLERR)
							wasLocale = MahouUI.currentLayout;
						var desl = KMHook.GetNextLayout(wasLocale).uId;
						for(int w = MMain.c_words.Count-wordnum; w != MMain.c_words.Count; w++) {
							var mt = KMHook.LayoutKeyReplace(MMain.c_words[w], (int)(wasLocale>>16), (int)(desl>>16)).ToArray();
							words.AddRange(mt);
						}
						Logging.Log(()=>"Full character count in all " + wordnum + " last word(s) is " + words.Count + ".");
					} catch {
						Logging.Log(()=>"Converting " + wordnum + " word(s) impossible it is bigger that entered words.");
					}
					FlushConvertMoreWords();
					KMHook.ConvertLast(words, true);
				} else if (KMHook.waitfornum) { FlushConvertMoreWords(); }
				#endregion
				var key = (Keys)(((int)m.LParam >> 16) & 0xFFFF);	
				#region Redefines
				if (LLHook.redefines.len > 0) {
					for (int i = 0; i < LLHook.redefines.len; i++) {
						if (key == LLHook.redefines[i].v) {
							KMHook.skip_up = LLHook.redefines[i].v;
						}
					}
				}
				#endregion
				#region SpecificKeys			
				var specific = false;
				if (hotkeyId >= 201 && hotkeyId <= 299) {
					specific = true;
					if (!OnceSpecific) {
						OnceSpecific = true;
						var si = m.WParam.ToInt32() - 200;
						if (si > activeSpecificKeys.Count) return;
						var assignment = activeSpecificKeys[si - 1];
						var type = assignment.Layout;
						try {
							if (type == MMain.Lang[Languages.Element.SwitchBetween]) {
								KMHook.ChangeLayout();
							} else KMHook.ChangeToLayout(Locales.ActiveWindow(), Locales.GetLocaleFromString(type).uId);
							if (key == Keys.CapsLock) {
								KMHook.DoSelf(() => {
									if (Control.IsKeyLocked(Keys.CapsLock)) {
										KMHook.KeybdEvent(Keys.CapsLock, 0);
										KMHook.KeybdEvent(Keys.CapsLock, 2);
								    }
				                }, "specific_keys_capslock");
							}
						} catch (Exception e) {
							Logging.Log(()=>"Possibly layout switch type was not selected for " + HotkeyReadable(assignment.Modifiers, key)
							            + ". Layout string: ["+type+"]. Exception: " + e.Message + "\r\n" + e.StackTrace, 2);
						}
					}
				}
				#endregion
				if ((exclusions & ExcludedFeatures.Conversion) == 0 && !specific) {
					var clcs = Hotkey.GetMods(HKCSelection_tempMods) == Hotkey.GetMods(HKCLast_tempMods) &&
								HKCSelection_tempKey == HKCLast_tempKey && 
								HKCLast_tempEnabled && HKCSelection_tempEnabled;
					var cllcs = Hotkey.GetMods(HKCSelection_tempMods) == Hotkey.GetMods(HKCLine_tempMods) &&
								HKCSelection_tempKey == HKCLine_tempKey && 
								HKCSelection_tempEnabled && HKCLine_tempEnabled;
					if (clcs && HKCSelection_tempDouble == HKCLast_tempDouble)
						Hotkey.CallHotkey(HKCLast, id, ref hksOK, KMHook.ConvertSelection); // Use HKCLast id for cs if hotkeys are the same
					else if (!cllcs)
						Hotkey.CallHotkey(HKCSelection, id, ref hksOK, KMHook.ConvertSelection);
					var clcl = false; // Convert Line + Convert Last
					var conv = false;
					if (Hotkey.GetMods(HKCLine_tempMods) == Hotkey.GetMods(HKCLast_tempMods) &&
					    HKCLine_tempKey == HKCLast_tempKey && HKCLine_tempDouble != HKCLast_tempDouble) {
						clcl = true;
						var lastcl = hklineOK;
						Hotkey.CallHotkey(HKCLine, Hotkey.HKID.ConvertLastLine, ref hklineOK, () => {
		                  	ConvertLastLine();
							Debug.WriteLine("DISPOSING STIMER");
							stimer.Dispose();
							conv = true;
						});
						if (!lastcl && !conv) {
							stimer = new Timer();
							stimer.Interval = DoubleHKInterval + 50;
							stimer.Tick += (_, __) => {
								if (!hklineOK && !conv) // Even here !conv because of time delay!
									Hotkey.CallHotkey(HKCLast, id, ref hklOK, () => KMHook.ConvertLast(MMain.c_word));
								Debug.WriteLine("STOPING STIMER");
								stimer.Stop();
								Debug.WriteLine("DISPOSING STIMER");
								stimer.Dispose();
							};
							Debug.WriteLine("STARTIN STIMER");
							stimer.Start();
						}
					}
					if (!clcl && !clcs && cllcs && (id == Hotkey.HKID.ConvertSelection || id == Hotkey.HKID.ConvertLastLine)) {
						if (HKCSelection_tempDouble == HKCLine_tempDouble) {
							Hotkey.CallHotkey(HKCSelection, id, ref hksOK, KMHook.ConvertSelection);
							Debug.WriteLine("HAAAAAAAAAA!" + hk_result);
							if (!hk_result) {
								Hotkey.CallHotkey(HKCSelection, id, ref hksOK, ConvertLastLine);
								Debug.WriteLine("HAAAAAAAAAAX!" + hk_result);
							}
						} else if (HKCSelection_tempDouble && !HKCLine_tempDouble) {
							if (!hkCLLCS_toOK) {
								hksOK = true;
								hkCLLCS_toOK = true;
//								Debug.WriteLine("hklineOK NOT");
								KMHook.doublekey.Interval = MMain.mahou.DoubleHKInterval;
								KMHook.doublekey.Start();
								var clcst = new Timer();
								clcst.Interval = MMain.mahou.DoubleHKInterval+25;
								clcst.Tick += (_, __) => { 
									if (hkCLLCS_toOK) {
										Debug.WriteLine("HK NOK" + ((int)id) + " " + HKCLine.ID);
										if (id == Hotkey.HKID.ConvertSelection) {
											Hotkey.CallHotkey(HKCLine, Hotkey.HKID.ConvertLastLine, ref hkCLLCS_toOK, ConvertLastLine);
											hkCLLCS_toOK = false;
										}
									}
									clcst.Stop(); clcst.Dispose(); };
								clcst.Start();
							} else {
								Hotkey.CallHotkey(HKCSelection, id, ref hksOK, KMHook.ConvertSelection);
								hkCLLCS_toOK = false;
							}
						}
					} else {
						Debug.WriteLine("HK CLL TR2");
						Hotkey.CallHotkey(HKCLine, id, ref hklineOK, ConvertLastLine);
					}
					if (!clcl && !cllcs) {
						if (clcs && HKCSelection_tempDouble && !HKCLast_tempDouble) {
							if (!hklOK) {
								hklOK = true;
//								Debug.WriteLine("hklOK NOT");
								KMHook.doublekey.Interval = MMain.mahou.DoubleHKInterval;
								KMHook.doublekey.Start();
								var clcst = new Timer();
								clcst.Interval = MMain.mahou.DoubleHKInterval+25;
								clcst.Tick += (_, __) => { 
									if (!hklOK) {
										Hotkey.CallHotkey(HKCLast, id, ref hklOK, () => KMHook.ConvertLast(MMain.c_word));
									}
									clcst.Stop(); clcst.Dispose(); };
								clcst.Start();
							} else
								Hotkey.CallHotkey(HKCLast, id, ref hklOK, KMHook.ConvertSelection);
						} 
					}
					Hotkey.CallHotkey(HKCLast, id, ref hklOK, () => KMHook.ConvertLast(MMain.c_word));
				}
				if ((exclusions & ExcludedFeatures.Hotkeys) == 0 && !specific) {
					Hotkey.CallHotkey(HKCycleCase, id, ref hkccOK, ()=>CycleCase());
					Hotkey.CallHotkey(HKTitleCase, id, ref hksTTCOK, ()=>KMHook.SelectionConversion(KMHook.ConvT.Title));
					Hotkey.CallHotkey(HKSwapCase, id, ref hksTSCOK, ()=>KMHook.SelectionConversion(KMHook.ConvT.Swap));
					Hotkey.CallHotkey(HKUpperCase, id, ref hkUcOK, ()=>KMHook.SelectionConversion(KMHook.ConvT.Upper));
					Hotkey.CallHotkey(HKLowerCase, id, ref hklcOK, ()=>KMHook.SelectionConversion(KMHook.ConvT.Lower));
					Hotkey.CallHotkey(HKRandomCase, id, ref hksTRCOK, ()=>KMHook.SelectionConversion(KMHook.ConvT.Random));
					Hotkey.CallHotkey(HKConMorWor, id, ref hkcwdsOK, PrepareConvertMoreWords);
					Hotkey.CallHotkey(HKTransliteration, id, ref hksTrslOK, ()=>KMHook.SelectionConversion(KMHook.ConvT.Transliteration));
					Hotkey.CallHotkey(HKSelCustConv, id, ref hkSCCok, ()=>KMHook.SelectionConversion(KMHook.ConvT.Custom));
					Hotkey.CallHotkey(HKShCMenuUM, id, ref hkSCMUM, ShowContextMenuUnderMouse);
					ShiftInHotkey = Hotkey.ContainsModifier(((int)m.LParam & 0xFFFF), (int)WinAPI.MOD_SHIFT) ? true : false;
					AltInHotkey = Hotkey.ContainsModifier(((int)m.LParam & 0xFFFF), (int)WinAPI.MOD_ALT) ? true : false;
					CtrlInHotkey = Hotkey.ContainsModifier(((int)m.LParam & 0xFFFF), (int)WinAPI.MOD_CONTROL) ? true : false;
					WinInHotkey = Hotkey.ContainsModifier(((int)m.LParam & 0xFFFF), (int)WinAPI.MOD_WIN) ? true : false;
					KMHook.csdoing = false;
				}
				if (HKSymIgn.Enabled) {
					Hotkey.CallHotkey(HKSymIgn, id, ref hkSIOK, ToggleSymIgn);
				}
				Hotkey.CallHotkey(HKRestart, id, ref dummy, Restart);
				Hotkey.CallHotkey(Mainhk, id, ref hkShWndOK, ToggleVisibility);
				Hotkey.CallHotkey(HKToggleLP, id, ref hkToglLPOK, ToggleLangPanel);
				Hotkey.CallHotkey(ExitHk, id, ref hkExitOK, ExitProgram);
				Hotkey.CallHotkey(HKShowST, id, ref hkShowTSOK, () => ShowSelectionTranslation());
				Hotkey.CallHotkey(HKToggleMahou, id, ref hkToggleMahouOK, ToggleMahou);
//				if (m.WParam.ToInt32() <= (int)Hotkey.HKID.TransliterateSelection)
//					KMHook.ClearModifiers();
				UpdateLDs();
			}
			base.WndProc(ref m);
		}
		static void ToggleSymIgn() {
			SymIgnEnabled = !SymIgnEnabled;
			MMain.MyConfs.WriteSave("Functions", "SymbolIgnoreModeEnabled", SymIgnEnabled.ToString());
			MMain.mahou.RefreshAllIcons();
		}
		static void ConvertLastLine() {
			var line = new List<KMHook.YuKey>();
			var wasLocale = Locales.GetCurrentLocale();
			if (MahouUI.UseJKL && !KMHook.JKLERR)
				wasLocale = MahouUI.currentLayout;
			var desl = KMHook.GetNextLayout(wasLocale).uId;
			for(int w = 0; w!= MMain.c_words.Count; w++) {
				var mt = KMHook.LayoutKeyReplace(MMain.c_words[w], (int)(wasLocale>>16), (int)(desl>>16)).ToArray();
				line.AddRange(mt);
				foreach(var x in mt) {
					Debug.WriteLine("KK: " + x.key);
				}
			}
			KMHook.ConvertLast(line, true);
		}
		static bool tooltip = true;
		public static void ShowTooltip(string text, int time) {
			if (tooltip) {
				tooltip = false;
				var s = new Form();
				s.FormBorderStyle = FormBorderStyle.None;
				s.MinimumSize = new Size(2,2);
				s.TopMost = true;
				var i = new TextBox();
				i.ReadOnly = true;
				i.TabStop = false;
				i.Text = Program.DisplayName + ": " + text;
				i.Size = TextRenderer.MeasureText(i.Text, i.Font);
				if (text.Contains("\r\n")) {
					i.Multiline = true;
				}
				i.AutoSize = true;
				i.Height = i.Font.Height*(i.Multiline?2:1)+10;
				i.BorderStyle = BorderStyle.None;
				s.BackColor = i.BackColor = Color.Black;
				i.ForeColor = Color.White;
				i.TextAlign = HorizontalAlignment.Left;
				s.Size = new Size(i.Size.Width+1, i.Size.Height-6);
				s.Controls.Add(i);
				i.Location = new Point(0,0);
				s.Show();
				s.Activate();
				s.Location = new Point(Cursor.Position.X, Cursor.Position.Y-20);
				var t = new Timer();
				t.Interval = time;
				t.Tick += (_,__) => {
					tooltip = true;
					s.Close();
					s.Dispose();
					t.Stop();
					t.Dispose();
				};
				t.Start();
			}
		}
		public static void CCReset(string info = "") {
			if (CycleCaseSaveBase) {
				Debug.WriteLine("CC [B]ase reset by: " +info);
				CycleCaseBase = "";
			}
			if (CycleCaseReset) {
				CCPos = 0;
				if (!string.IsNullOrEmpty(info)) {
					Logging.Log(()=>"CCPos reset, "+info);
					Debug.WriteLine("CCPos reset, "+info);
				}
			}
		}
		public static int CCPos = 0;
		public void CycleCase(bool hotkey=true) {
			if (CCPos >= CycleCaseOrder.Length)
				CCPos = 0;
			var a = char.ToUpper(CycleCaseOrder[CCPos]);
			var done = false;
			switch (a) {
				case 'T':
					KMHook.SelectionConversion(KMHook.ConvT.Title); break;
				case 'U':
					KMHook.SelectionConversion(KMHook.ConvT.Upper); break;
				case 'L':
					KMHook.SelectionConversion(KMHook.ConvT.Lower); break;
				case 'S':
					KMHook.SelectionConversion(KMHook.ConvT.Swap); break;
				case 'R':
					KMHook.SelectionConversion(KMHook.ConvT.Random); break;
				case 'B':
					var cbe = String.IsNullOrEmpty(CycleCaseBase);
					var r = CycleCaseSaveBase?(cbe?"Emtpy, needs saving first":"???"):"not enabled";
					if (!CycleCaseSaveBase || cbe) { 
						if (hotkey) {
							Debug.WriteLine("Skip CC [B]: "+r);
							CCPos++;
							CycleCase(hotkey);
							done = true;
						}
						break;
					}
					if (!cbe) {
						Debug.WriteLine("CC [B]: Inputting: " + CycleCaseBase);
						KMHook.DoSelf(() => {
							KMHook.ClearModifiers();
							if (MahouUI.UsePaste) {
								KMHook.PasteText(CycleCaseBase, "Base");
							} else {
								KInputs.MakeInput(KInputs.AddString(CycleCaseBase));
							}
							MahouUI.hk_result = true;
							KMHook.ReSelect(CycleCaseBase.Length, "B");
		                }, "Cycle Case [B]ase restore");
					} break;
				default:
					Logging.Log(()=>"I have no idea what: " + a + " means..."); break;
			}
			Debug.WriteLine("Hail to the ["+a+"]");
			if (!done) CCPos++;
		}
		public static Point last_CR = new Point(0, 0);
		public void ToggleMahou() {
			if (ENABLED) {
				ENABLED = false;
				PreExit(false);
				RegisterHotkeys();
				MMain.c_word.Clear();
				MMain.c_words.Clear();
				KMHook.c_snip.Clear();
				InitLangDisplays(true);
				if (_langPanel != null) _langPanel.HideWnd();
				Text = Text.Replace(" ["+MMain.Lang[Languages.Element.Disabled]+"]", "");
				Text += " ["+MMain.Lang[Languages.Element.Disabled]+"]";
				icon.trIcon.Text = icon.trIcon.Text.Replace(" ["+MMain.Lang[Languages.Element.Disabled]+"]", "");
				icon.trIcon.Text += " ["+MMain.Lang[Languages.Element.Disabled]+"]";
				icon.Image = TrayIcon.DefaultImage;
				Icon = TrayIcon.WindowImage;
				blueIcon = false;
			} else {
				ENABLED = true;
				RegisterHotkeys();
				MMain.rif.RegisterRawInputDevices(MMain.rif.Handle);
				if (LLHook._ACTIVE) {
					LLHook.Set();
				}
				InitLangDisplays();
				if (LangPanelDisplay && _langPanel != null) _langPanel.ShowInactiveTopmost();
				ToggleTimers();
				if (Hchk_NCStray.IsOn) NCS_tray();
				if (UseJKL)
					jklXHidServ.Init();
				Text = Text.Replace(" ["+MMain.Lang[Languages.Element.Disabled]+"]", "");
				icon.trIcon.Text = icon.trIcon.Text.Replace(" ["+MMain.Lang[Languages.Element.Disabled]+"]", "");
				RefreshAllIcons(true);
			}
			icon.CheckEnDis(ENABLED);
			Logging.Log(()=>"Switched " + Program.DisplayName + " enabled state to: ["+ENABLED+"].");
		}
		public static void ShowSelectionTranslation(bool mouse = false) {
			if (!TrEnabled) return;
//			var dum = new Point(0,0);
//			var pos = CaretPos.GetCaretPointToScreen(out dum);
//			Debug.WriteLine(pos.X);
//			if (mouse || pos.Equals(new Point(77777,77777)) || pos == last_CR)
//				pos = Cursor.Position;
			var pos = Cursor.Position;
			pos.Y += 10;
			var str = KMHook.GetClipStr().Replace("\n", "𝕃𝔅");
			Debug.WriteLine(str);
			if (!string.IsNullOrEmpty(str)) {
				if (!TranslatePanel.running) {
					MMain.mahou._TranslatePanel.ShowTranslation(str, pos);
					MahouUI.hk_result = true;
				}
			}
			if (ACT_Match < 1) 
				KMHook.RestoreClipBoard();
			else
				ACT_Match--;
			if (!mouse) last_CR = pos;
		}
		/// <summary>
		/// Restores temporary variables from settings.
		/// </summary>
		void LoadTemps() {
			//This creates(silently) new config file if existed one disappeared o_O
			// Restores temps
			#region Hotkey enableds
			Mainhk_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ToggleMainWindow_Enabled");
			HKCLast_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ConvertLastWord_Enabled");
			HKCSelection_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ConvertSelectedText_Enabled");
			HKCLine_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ConvertLastLine_Enabled");
			HKConMorWor_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ConvertLastWords_Enabled");
			HKSymIgn_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ToggleSymbolIgnoreMode_Enabled");
			HKTitleCase_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToTitleCase_Enabled");
			HKRandomCase_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToRandomCase_Enabled");
			HKSwapCase_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToSwapCase_Enabled");
			HKToUpper_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "SelectedToUpper_Enabled");
			HKToLower_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "SelectedToLower_Enabled");
			HKTransliteration_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextTransliteration_Enabled");
			ExitHk_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ExitMahou_Enabled");
			HKRestart_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "RestartMahou_Enabled");
			HKToggleLangPanel_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ToggleLangPanel_Enabled");
			HKShowSelectionTranslate_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ShowSelectionTranslate_Enabled");
			HKToggleMahou_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ToggleMahou_Enabled");
			HKCycleCase_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "CycleCase_Enabled");
			HKSelCustConv_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToCustomConv_Enabled");
			HKShCMenuUM_tempEnabled = MMain.MyConfs.ReadBool("Hotkeys", "ShowCMenuUnderMouse_Enabled");
			#endregion
			#region Hotkey doubles
			Mainhk_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ToggleMainWindow_Double");
			HKCLast_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ConvertLastWord_Double");
			HKCSelection_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ConvertSelectedText_Double");
			HKCLine_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ConvertLastLine_Double");
			HKConMorWor_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ConvertLastWords_Double");
			HKSymIgn_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ToggleSymbolIgnoreMode_Double");
			HKTitleCase_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToTitleCase_Double");
			HKRandomCase_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToRandomCase_Double");
			HKSwapCase_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToSwapCase_Double");
			HKToUpper_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "SelectedToUpper_Double");
			HKToLower_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "SelectedToLower_Double");
			HKTransliteration_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextTransliteration_Double");
			ExitHk_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ExitMahou_Double");
			HKToggleLangPanel_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ToggleLangPanel_Double");
			HKShowSelectionTranslate_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ShowSelectionTranslate_Double");
			HKToggleMahou_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ToggleMahou_Double");
			HKCycleCase_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "CycleCase_Double");
			HKSelCustConv_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "SelectedTextToCustomConv_Double");
			HKShCMenuUM_tempDouble = MMain.MyConfs.ReadBool("Hotkeys", "ShowCMenuUnderMouse_Double");
			#endregion
			#region Hotkey modifiers
			Mainhk_tempMods = MMain.MyConfs.Read("Hotkeys", "ToggleMainWindow_Modifiers");
			HKCLast_tempMods = MMain.MyConfs.Read("Hotkeys", "ConvertLastWord_Modifiers");
			HKCSelection_tempMods = MMain.MyConfs.Read("Hotkeys", "ConvertSelectedText_Modifiers");
			HKCLine_tempMods = MMain.MyConfs.Read("Hotkeys", "ConvertLastLine_Modifiers");
			HKConMorWor_tempMods = MMain.MyConfs.Read("Hotkeys", "ConvertLastWords_Modifiers");
			HKSymIgn_tempMods = MMain.MyConfs.Read("Hotkeys", "ToggleSymbolIgnoreMode_Modifiers");
			HKTitleCase_tempMods = MMain.MyConfs.Read("Hotkeys", "SelectedTextToTitleCase_Modifiers");
			HKRandomCase_tempMods = MMain.MyConfs.Read("Hotkeys", "SelectedTextToRandomCase_Modifiers");
			HKSwapCase_tempMods = MMain.MyConfs.Read("Hotkeys", "SelectedTextToSwapCase_Modifiers");
			HKToUpper_tempMods = MMain.MyConfs.Read("Hotkeys", "SelectedToUpper_Modifiers");
			HKToLower_tempMods = MMain.MyConfs.Read("Hotkeys", "SelectedToLower_Modifiers");
			HKTransliteration_tempMods = MMain.MyConfs.Read("Hotkeys", "SelectedTextTransliteration_Modifiers");
			ExitHk_tempMods = MMain.MyConfs.Read("Hotkeys", "ExitMahou_Modifiers");
			HKRestart_tempMods = MMain.MyConfs.Read("Hotkeys", "RestartMahou_Modifiers");
			HKToggleLangPanel_tempMods = MMain.MyConfs.Read("Hotkeys", "ToggleLangPanel_Modifiers");
			HKShowSelectionTranslate_tempMods = MMain.MyConfs.Read("Hotkeys", "ShowSelectionTranslate_Modifiers");
			HKToggleMahou_tempMods = MMain.MyConfs.Read("Hotkeys", "ToggleMahou_Modifiers");
			HKCycleCase_tempMods = MMain.MyConfs.Read("Hotkeys", "CycleCase_Modifiers");
			HKSelCustConv_tempMods = MMain.MyConfs.Read("Hotkeys", "SelectedTextToCustomConv_Mods");
			HKShCMenuUM_tempMods = MMain.MyConfs.Read("Hotkeys", "ShowCMenuUnderMouse_Mods");
			#endregion
			#region Hotkey keys
			Mainhk_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ToggleMainWindow_Key");
			HKCLast_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ConvertLastWord_Key");
			HKCSelection_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ConvertSelectedText_Key");		
			HKCLine_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ConvertLastLine_Key");
			HKConMorWor_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ConvertLastWords_Key");
			HKSymIgn_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ToggleSymbolIgnoreMode_Key");
			HKTitleCase_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "SelectedTextToTitleCase_Key");
			HKRandomCase_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "SelectedTextToRandomCase_Key");
			HKSwapCase_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "SelectedTextToSwapCase_Key");
			HKToUpper_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "SelectedToUpper_Key");
			HKToLower_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "SelectedToLower_Key");
			HKTransliteration_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "SelectedTextTransliteration_Key");
			ExitHk_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ExitMahou_Key");
			HKRestart_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "RestartMahou_Key");
			HKToggleLangPanel_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ToggleLangPanel_Key");
			HKShowSelectionTranslate_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ShowSelectionTranslate_Key");
			HKToggleMahou_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ToggleMahou_Key");
			HKCycleCase_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "CycleCase_Key");
			HKSelCustConv_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "SelectedTextToCustomConv_Key");
			HKShCMenuUM_tempKey = MMain.MyConfs.ReadInt("Hotkeys", "ShowCMenuUnderMouse_Key");
			#endregion
			#region Lang Display colors
			LDMouseFore_temp = GetColor(MMain.MyConfs.Read("Appearence", "MouseLTForeColor")); 
			LDCaretFore_temp = GetColor(MMain.MyConfs.Read("Appearence", "CaretLTForeColor")); 
			LDMouseBack_temp = GetColor(MMain.MyConfs.Read("Appearence", "MouseLTBackColor")); 
			LDCaretBack_temp = GetColor(MMain.MyConfs.Read("Appearence", "CaretLTBackColor")); 
			Layout1Fore_temp = GetColor(MMain.MyConfs.Read("Appearence", "Layout1ForeColor")); 
			Layout2Fore_temp = GetColor(MMain.MyConfs.Read("Appearence", "Layout2ForeColor")); 
			Layout1Back_temp = GetColor(MMain.MyConfs.Read("Appearence", "Layout1BackColor")); 
			Layout2Back_temp = GetColor(MMain.MyConfs.Read("Appearence", "Layout2BackColor")); 
			LDMouseFont_temp = GetFont(MMain.MyConfs.Read("Appearence", "MouseLTFont"));
			LDCaretFont_temp = GetFont(MMain.MyConfs.Read("Appearence", "CaretLTFont"));
			Layout1Font_temp = GetFont(MMain.MyConfs.Read("Appearence", "Layout1Font")); 
			Layout2Font_temp = GetFont(MMain.MyConfs.Read("Appearence", "Layout2Font"));
			// Transparent background colors
			LDMouseTransparentBack_temp = MMain.MyConfs.ReadBool("Appearence", "MouseLTTransparentBackColor");
			LDCaretTransparentBack_temp = MMain.MyConfs.ReadBool("Appearence", "CaretLTTransparentBackColor");
			Layout1TransparentBack_temp = MMain.MyConfs.ReadBool("Appearence", "Layout1TransparentBackColor");
			Layout2TransparentBack_temp = MMain.MyConfs.ReadBool("Appearence", "Layout2TransparentBackColor");
			#endregion
			#region Lang Display poisitions & sizes
			LDMouseY_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "MouseLTPositionY");
			LDCaretY_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "CaretLTPositionY");
			LDMouseX_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "MouseLTPositionX");
			LDCaretX_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "CaretLTPositionX");
		    Layout1Y_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "Layout1PositionY");
			Layout2Y_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "Layout2PositionY");
			Layout1X_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "Layout1PositionX");
			Layout2X_Pos_temp = MMain.MyConfs.ReadInt("Appearence", "Layout2PositionX");
			
			LDMouseHeight_temp = MMain.MyConfs.ReadInt("Appearence", "MouseLTHeight");		
			LDCaretHeight_temp = MMain.MyConfs.ReadInt("Appearence", "CaretLTHeight");
			LDMouseWidth_temp = MMain.MyConfs.ReadInt("Appearence", "MouseLTWidth");
			LDCaretWidth_temp = MMain.MyConfs.ReadInt("Appearence", "CaretLTWidth");
		    Layout1Height_temp = MMain.MyConfs.ReadInt("Appearence", "Layout1Height");
			Layout2Height_temp = MMain.MyConfs.ReadInt("Appearence", "Layout2Height");
			Layout1Width_temp = MMain.MyConfs.ReadInt("Appearence", "Layout1Width");
			Layout2Width_temp = MMain.MyConfs.ReadInt("Appearence", "Layout2Width");
			// MCDS
//			MCDS_Xpos_temp = MMain.MyConfs.ReadInt("Appearence", "MCDS_Pos_X");
//			MCDS_Ypos_temp = MMain.MyConfs.ReadInt("Appearence", "MCDS_Pos_Y");
//			MCDS_TopIndent_temp = MMain.MyConfs.ReadInt("Appearence", "MCDS_Top");
//			MCDS_BottomIndent_temp = MMain.MyConfs.ReadInt("Appearence", "MCDS_Bottom");
			// Use Flags
			LDMouseUseFlags_temp = MMain.MyConfs.ReadBool("Appearence", "MouseLTUseFlags");
			LDCaretUseFlags_temp = MMain.MyConfs.ReadBool("Appearence", "CaretLTUseFlags");
			// Diff text for layouts
			Layout1TText = MMain.MyConfs.Read("Appearence", "Layout1LTText");
			Layout2TText = MMain.MyConfs.Read("Appearence", "Layout2LTText");
			#endregion
		}
		void SaveFromTemps() {
			UpdateHotkeyTemps();
			#region Hotkey enableds
			MMain.MyConfs.Write("Hotkeys", "ToggleMainWindow_Enabled", Mainhk_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWord_Enabled", HKCLast_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertSelectedText_Enabled", HKCSelection_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastLine_Enabled", HKCLine_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWords_Enabled", HKConMorWor_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleSymbolIgnoreMode_Enabled", HKSymIgn_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToTitleCase_Enabled", HKTitleCase_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToRandomCase_Enabled", HKRandomCase_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToSwapCase_Enabled", HKSwapCase_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedToUpper_Enabled", HKToUpper_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedToLower_Enabled", HKToLower_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextTransliteration_Enabled", HKTransliteration_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ExitMahou_Enabled", ExitHk_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "RestartMahou_Enabled", HKRestart_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleLangPanel_Enabled", HKToggleLangPanel_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ShowSelectionTranslate_Enabled", HKShowSelectionTranslate_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleMahou_Enabled", HKToggleMahou_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "CycleCase_Enabled", HKCycleCase_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToCustomConv_Enabled", HKSelCustConv_tempEnabled.ToString());
			MMain.MyConfs.Write("Hotkeys", "ShowCMenuUnderMouse_Enabled", HKShCMenuUM_tempEnabled.ToString());
			#endregion
			#region Hotkey doubles
			MMain.MyConfs.Write("Hotkeys", "ToggleMainWindow_Double", Mainhk_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWord_Double", HKCLast_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertSelectedText_Double", HKCSelection_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastLine_Double", HKCLine_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWords_Double", HKConMorWor_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleSymbolIgnoreMode_Double", HKSymIgn_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToTitleCase_Double", HKTitleCase_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToRandomCase_Double", HKRandomCase_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToSwapCase_Double", HKSwapCase_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedToUpper_Double", HKToUpper_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedToLower_Double", HKToLower_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextTransliteration_Double", HKTransliteration_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ExitMahou_Double", ExitHk_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleLangPanel_Double", HKToggleLangPanel_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ShowSelectionTranslate_Double", HKShowSelectionTranslate_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleMahou_Double", HKToggleMahou_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "CycleCase_Double", HKCycleCase_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToCustomConv_Double", HKSelCustConv_tempDouble.ToString());
			MMain.MyConfs.Write("Hotkeys", "ShowCMenuUnderMouse_Double", HKShCMenuUM_tempDouble.ToString());
			#endregion
			#region Hotkey modifiers
			MMain.MyConfs.Write("Hotkeys", "ToggleMainWindow_Modifiers", Mainhk_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWord_Modifiers", HKCLast_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ConvertSelectedText_Modifiers", HKCSelection_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ConvertLastLine_Modifiers", HKCLine_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWords_Modifiers", HKConMorWor_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ToggleSymbolIgnoreMode_Modifiers", HKSymIgn_tempMods);
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToTitleCase_Modifiers", HKTitleCase_tempMods);
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToRandomCase_Modifiers", HKRandomCase_tempMods);
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToSwapCase_Modifiers", HKSwapCase_tempMods);
			MMain.MyConfs.Write("Hotkeys", "SelectedToUpper_Modifiers", HKToUpper_tempMods);
			MMain.MyConfs.Write("Hotkeys", "SelectedToLower_Modifiers", HKToLower_tempMods);
			MMain.MyConfs.Write("Hotkeys", "SelectedTextTransliteration_Modifiers", HKTransliteration_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ExitMahou_Modifiers", ExitHk_tempMods);
			MMain.MyConfs.Write("Hotkeys", "RestartMahou_Modifiers", HKRestart_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ToggleLangPanel_Modifiers", HKToggleLangPanel_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ShowSelectionTranslate_Modifiers", HKShowSelectionTranslate_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ToggleMahou_Modifiers", HKToggleMahou_tempMods);
			MMain.MyConfs.Write("Hotkeys", "CycleCase_Modifiers", HKCycleCase_tempMods);
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToCustomConv_Mods", HKSelCustConv_tempMods);
			MMain.MyConfs.Write("Hotkeys", "ShowCMenuUnderMouse_Mods", HKShCMenuUM_tempMods);
			#endregion
			#region Hotkey keys
			MMain.MyConfs.Write("Hotkeys", "ToggleMainWindow_Key", Mainhk_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWord_Key", HKCLast_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertSelectedText_Key", HKCSelection_tempKey.ToString());		
			MMain.MyConfs.Write("Hotkeys", "ConvertLastLine_Key", HKCLine_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ConvertLastWords_Key", HKConMorWor_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleSymbolIgnoreMode_Key", HKSymIgn_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToTitleCase_Key", HKTitleCase_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToRandomCase_Key", HKRandomCase_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToSwapCase_Key", HKSwapCase_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedToUpper_Key", HKToUpper_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedToLower_Key", HKToLower_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextTransliteration_Key", HKTransliteration_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ExitMahou_Key", ExitHk_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "RestartMahou_Key", HKRestart_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleLangPanel_Key", HKToggleLangPanel_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ShowSelectionTranslate_Key", HKShowSelectionTranslate_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ToggleMahou_Key", HKToggleMahou_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "CycleCase_Key", HKCycleCase_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "SelectedTextToCustomConv_Key", HKSelCustConv_tempKey.ToString());
			MMain.MyConfs.Write("Hotkeys", "ShowCMenuUnderMouse_Key", HKShCMenuUM_tempKey.ToString());
			#endregion
			UpdateLangDisplayTemps();
			#region Lang Display colors
			MMain.MyConfs.Write("Appearence", "MouseLTForeColor", ColorTranslator.ToHtml(LDMouseFore_temp));
			MMain.MyConfs.Write("Appearence", "CaretLTForeColor", ColorTranslator.ToHtml(LDCaretFore_temp));
			MMain.MyConfs.Write("Appearence", "MouseLTBackColor", ColorTranslator.ToHtml(LDMouseBack_temp));
			MMain.MyConfs.Write("Appearence", "CaretLTBackColor", ColorTranslator.ToHtml(LDCaretBack_temp));
			MMain.MyConfs.Write("Appearence", "Layout1ForeColor", ColorTranslator.ToHtml(Layout1Fore_temp));
			MMain.MyConfs.Write("Appearence", "Layout2ForeColor", ColorTranslator.ToHtml(Layout2Fore_temp));
			MMain.MyConfs.Write("Appearence", "Layout1BackColor", ColorTranslator.ToHtml(Layout1Back_temp));
			MMain.MyConfs.Write("Appearence", "Layout2BackColor", ColorTranslator.ToHtml(Layout2Back_temp));
			MMain.MyConfs.Write("Appearence", "MouseLTFont", fcv.ConvertToString(LDMouseFont_temp));
			MMain.MyConfs.Write("Appearence", "CaretLTFont", fcv.ConvertToString(LDCaretFont_temp));
			MMain.MyConfs.Write("Appearence", "Layout1Font", fcv.ConvertToString(Layout1Font_temp));
			MMain.MyConfs.Write("Appearence", "Layout2Font", fcv.ConvertToString(Layout2Font_temp));
			// Transparent background colors
			MMain.MyConfs.Write("Appearence", "MouseLTTransparentBackColor", LDMouseTransparentBack_temp.ToString());
			MMain.MyConfs.Write("Appearence", "CaretLTTransparentBackColor", LDCaretTransparentBack_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout1TransparentBackColor", Layout1TransparentBack_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout2TransparentBackColor", Layout2TransparentBack_temp.ToString());
			#endregion
			#region Lang Display poisitions & sizes
			MMain.MyConfs.Write("Appearence", "MouseLTPositionY", LDMouseY_Pos_temp.ToString());
			MMain.MyConfs.Write("Appearence", "CaretLTPositionY", LDCaretY_Pos_temp.ToString());
			MMain.MyConfs.Write("Appearence", "MouseLTPositionX", LDMouseX_Pos_temp.ToString());
			MMain.MyConfs.Write("Appearence", "CaretLTPositionX", LDCaretX_Pos_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout1PositionY", Layout1Y_Pos_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout2PositionY", Layout2Y_Pos_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout1PositionX", Layout1X_Pos_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout2PositionX", Layout2X_Pos_temp.ToString());
			
			MMain.MyConfs.Write("Appearence", "MouseLTHeight", LDMouseHeight_temp.ToString());		
			MMain.MyConfs.Write("Appearence", "CaretLTHeight", LDCaretHeight_temp.ToString());
			MMain.MyConfs.Write("Appearence", "MouseLTWidth", LDMouseWidth_temp.ToString());
			MMain.MyConfs.Write("Appearence", "CaretLTWidth", LDCaretWidth_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout1Height", Layout1Height_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout2Height", Layout2Height_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout1Width", Layout1Width_temp.ToString());
			MMain.MyConfs.Write("Appearence", "Layout2Width", Layout2Width_temp.ToString());
			// MCDS
//			MMain.MyConfs.Write("Appearence", "MCDS_Pos_X", MCDS_Xpos_temp.ToString());
//			MMain.MyConfs.Write("Appearence", "MCDS_Pos_Y", MCDS_Ypos_temp.ToString());
//			MMain.MyConfs.Write("Appearence", "MCDS_Top", MCDS_TopIndent_temp.ToString());
//			MMain.MyConfs.Write("Appearence", "MCDS_Bottom", MCDS_BottomIndent_temp.ToString());
			// Use Flags
			MMain.MyConfs.Write("Appearence", "MouseLTUseFlags", LDMouseUseFlags_temp.ToString());
			MMain.MyConfs.Write("Appearence", "CaretLTUseFlags", LDCaretUseFlags_temp.ToString());
			// Diff text for layouts
			MMain.MyConfs.Write("Appearence", "Layout1LTText", Layout1TText);
			MMain.MyConfs.Write("Appearence", "Layout2LTText", Layout2TText);
			#endregion
			Logging.Log(()=>"Saved from temps.");
		}
		/// <summary>
		/// Update save paths for logs, snippets, autoswitch dictionary, configs.
		/// </summary>
		void UpdateSaveLoadPaths(bool appdata = false) {
			if (!MMain.C_SWITCH) { 
				if (Configs.forceAppData || appdata)
					nPath = ProfileFiles.AppDataDirectory;
			}
			snipfile = Path.Combine(nPath, "snippets.txt");
			AS_dictfile = Path.Combine(nPath, "AS_dict.txt");
			Configs.filePath = ProfileFiles.SettingsPath(nPath);
			MMain.MyConfs = new Configs();
		}
		/// <summary>
		/// Saves current settings to INI.
		/// </summary>
		bool SaveConfigs() {
			var previousDirectory = nPath;
			var previousPath = Configs.filePath;
			var previousConfigs = MMain.MyConfs;
			var wasForced = Configs.forceAppData;
			bool saved = false;
			try {
				saved = TrySaveConfigs();
			} catch (IOException error) {
				Configs.ShowSaveError(error);
			} catch (UnauthorizedAccessException error) {
				Configs.ShowSaveError(error);
			}
			if (saved) {
				LoadConfigs();
				ScheduleSettingsSync();
				ScheduleAutomaticBackup();
				return true;
			}
			nPath = previousDirectory;
			Configs.filePath = previousPath;
			MMain.MyConfs = previousConfigs;
			if (wasForced != Configs.forceAppData) {
				Configs.forceAppData = wasForced;
				var marker = Path.Combine(ProfileFiles.AppDataDirectory, ".force");
				try {
					if (wasForced) ProfileFiles.WriteAtomic(marker, new byte[0]);
					else File.Delete(marker);
				} catch (Exception error) { Configs.ShowSaveError(error); }
			}
			return false;
		}
		bool TrySaveConfigs() {
			if (Configs.forceAppData && !chk_AppDataConfigs.IsOn) {
				File.Delete(Path.Combine(ProfileFiles.AppDataDirectory, ".force"));
				Configs.forceAppData = false;
			}
			bool only_load = false;
			if (!MMain.C_SWITCH) {
				if (chk_AppDataConfigs.IsOn) {
					Directory.CreateDirectory(ProfileFiles.AppDataDirectory);
					nPath = ProfileFiles.AppDataDirectory;
				}
				else {
					nPath = AppDomain.CurrentDomain.BaseDirectory;
				}
			}
			Logging.Log(()=>"Base path: " + nPath);
			AutoStartAsAdmin = (cbb_AutostartType.SelectedIndex != 0);
			if (!MMain.IsDevelopment) {
				if (chk_AutoStart.IsOn) {
					if (!AutoStartExist(AutoStartAsAdmin))
						CreateAutoStart();
				} else if (AutoStartExist(AutoStartAsAdmin)) {
					AutoStartRemove(AutoStartAsAdmin);
				}
			}
			var exist = File.Exists(ProfileFiles.ReadSettingsPath(nPath));
			if (latest_save_dir != nPath && exist) only_load = true;
			if (!exist) {
				Configs.filePath = ProfileFiles.SettingsPath(nPath);
				Logging.Log(()=>"Creating new configs file ["+ Configs.filePath + "].");
				if (!Configs.CreateConfigsFile(true)) return false;
			}
			if (!(bool)DoInMainConfigs(() =>
				MMain.MyConfs.ReadBool("Functions", "AppDataConfigs") == chk_AppDataConfigs.IsOn ||
				MMain.MyConfs.WriteSave("Functions", "AppDataConfigs", chk_AppDataConfigs.IsOn.ToString(), true)))
				return false;
			if (!only_load) {
				tmpLangTTAppearenceIndex = lsb_LangTTAppearenceForList.SelectedIndex;
				tmpHotkeysIndex = lsb_Hotkeys.SelectedIndex;
				#region Functions
				MMain.MyConfs.Write("Functions", "AutoStartAsAdmin", AutoStartAsAdmin.ToString());
				MMain.MyConfs.Write("Functions", "TrayIconVisible", chk_TrayIcon.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "ConvertSelectionLayoutSwitching", chk_CSLayoutSwitching.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "ReSelect", chk_ReSelect.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "RePress", chk_RePress.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "AddOneSpaceToLastWord", chk_AddOneSpace.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "AddOneEnterToLastWord", chk_Add1NL.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "ConvertSelectionLayoutSwitchingPlus", chk_CSLayoutSwitchingPlus.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "ScrollTip", chk_HighlightScroll.IsOn.ToString());
				MMain.MyConfs.Write("Updates", "CheckAtStartup", chk_StartupUpdatesCheck.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "Logging", chk_Logging.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "TrayFlags", (cbb_TrayDislpayType.SelectedIndex == 1).ToString());
				MMain.MyConfs.Write("Functions", "TrayText", (cbb_TrayDislpayType.SelectedIndex == 2).ToString());
				MMain.MyConfs.Write("Functions", "CapsLockTimer", chk_CapsLockDTimer.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "BlockMahouHotkeysWithCtrl", chk_BlockHKWithCtrl.IsOn.ToString());
//				MMain.MyConfs.Write("Functions", "MCDServerSupport", chk_MCDS_support.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "OneLayoutWholeWord", chk_OneLayoutWholeWord.IsOn.ToString());
				MMain.MyConfs.Write("Appearence", "MouseLTAlways", chk_MouseTTAlways.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "GuessKeyCodeFix", chk_GuessKeyCodeFix.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "RemapCapslockAsF18", chk_RemapCapsLockAsF18.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "UseJKL", chk_GetLayoutFromJKL.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "ReadOnlyNA", chk_ReadOnlyNA.IsOn.ToString());
				MMain.MyConfs.Write("Functions", "WriteInputHistory", chk_WriteInputHistory.IsOn.ToString());
				try { MMain.MyConfs.Write("Functions", "WriteInputHistoryBackSpaceType", cbb_BackSpaceType.SelectedIndex.ToString()); } catch { }
				#endregion
				#region Layouts
				MMain.MyConfs.Write("Layouts", "SwitchBetweenLayouts", chk_SwitchBetweenLayouts.IsOn.ToString());
				MMain.MyConfs.Write("Layouts", "EmulateLayoutSwitch", chk_EmulateLS.IsOn.ToString());
				MMain.MyConfs.Write("Layouts", "ChangeToSpecificLayoutByKey", chk_SpecificLS.IsOn.ToString());
				// Specific keys sets
				SaveSpecificKeySets();
				// Specific keys type
				MMain.MyConfs.Write("Layouts", "SpecificKeysType", cbb_SpecKeysType.SelectedIndex.ToString());
				// Keys 
				MMain.MyConfs.Write("Layouts", "SpecificKey1", cbb_Key1.SelectedIndex.ToString());
				MMain.MyConfs.Write("Layouts", "SpecificKey2", cbb_Key2.SelectedIndex.ToString());
				MMain.MyConfs.Write("Layouts", "SpecificKey3", cbb_Key3.SelectedIndex.ToString());
				MMain.MyConfs.Write("Layouts", "SpecificKey4", cbb_Key4.SelectedIndex.ToString());
				try {
					try { MMain.MyConfs.Write("Layouts", "EmulateLayoutSwitchType", cbb_EmulateType.SelectedItem.ToString()); } catch { }
					// Main Layouts
					try { MMain.MyConfs.Write("Layouts", "MainLayout1", cbb_MainLayout1.SelectedItem.ToString()); } catch {  }
					try { MMain.MyConfs.Write("Layouts", "MainLayout2", cbb_MainLayout2.SelectedItem.ToString()); } catch { }
					// Layouts
					try { MMain.MyConfs.Write("Layouts", "SpecificLayout1", cbb_Layout1.SelectedItem.ToString()); } catch { }
					try { MMain.MyConfs.Write("Layouts", "SpecificLayout2", cbb_Layout2.SelectedItem.ToString()); } catch { }
					try { MMain.MyConfs.Write("Layouts", "SpecificLayout3", cbb_Layout3.SelectedItem.ToString()); } catch { }
					try { MMain.MyConfs.Write("Layouts", "SpecificLayout4", cbb_Layout4.SelectedItem.ToString()); } catch { }
				} catch { Logging.Log(()=>"Some settings in layouts tab failed to save, they are skipped."); }
				MMain.MyConfs.Write("Layouts", "OneLayout", chk_OneLayout.IsOn.ToString());
				MMain.MyConfs.Write("Layouts", "QWERTZfix", chk_qwertz.IsOn.ToString());
				MMain.MyConfs.Write("Layouts", "CTRL_ALT_TemporaryChangeLayout", txt_LCTRLLALTTempLayout.Text);
				#endregion
				#region Persistent Layout
				MMain.MyConfs.Write("PersistentLayout", "OnlyOnWindowChange", chk_OnlyOnWindowChange.IsOn.ToString());
				MMain.MyConfs.Write("PersistentLayout", "ChangeOnlyOnce", chk_ChangeLayoutOnlyOnce.IsOn.ToString());
				MMain.MyConfs.Write("PersistentLayout", "ActivateForLayout1", chk_PersistentLayout1Active.IsOn.ToString());
				MMain.MyConfs.Write("PersistentLayout", "ActivateForLayout2", chk_PersistentLayout2Active.IsOn.ToString());
				MMain.MyConfs.Write("PersistentLayout", "Layout1CheckInterval", nud_PersistentLayout1Interval.Value.ToString());
				MMain.MyConfs.Write("PersistentLayout", "Layout2CheckInterval", nud_PersistentLayout2Interval.Value.ToString());
				MMain.MyConfs.Write("PersistentLayout", "Layout1Processes", persistentLayout1Programs.Save());
				MMain.MyConfs.Write("PersistentLayout", "Layout2Processes", persistentLayout2Programs.Save());
				#endregion
				#region Appearence
				MMain.MyConfs.Write("Appearence", "DisplayLangTooltipForMouse", chk_LangTooltipMouse.IsOn.ToString());
				MMain.MyConfs.Write("Appearence", "DisplayLangTooltipForCaret", chk_LangTooltipCaret.IsOn.ToString());
				MMain.MyConfs.Write("Appearence", "DisplayLangTooltipForMouseOnChange", chk_LangTTMouseOnChange.IsOn.ToString());
				MMain.MyConfs.Write("Appearence", "DisplayLangTooltipForCaretOnChange", chk_LangTTCaretOnChange.IsOn.ToString());
				MMain.MyConfs.Write("Appearence", "DifferentColorsForLayouts", chk_LangTTDiffLayoutColors.IsOn.ToString());
				try {
				MMain.MyConfs.Write("Appearence", "Language", cbb_Language.SelectedItem.ToString());
				} catch { 
					Logging.Log(()=>"Language saving failed, restored to English.");
					MMain.MyConfs.Write("Appearence", "Language", "English");
				}
				MMain.MyConfs.Write("Appearence", "MouseLTUpperArrow", mouseLTUpperArrow.ToString());
				MMain.MyConfs.Write("Appearence", "CaretLTUpperArrow", caretLTUpperArrow.ToString());
				MMain.MyConfs.Write("Appearence", "WindowsMessages", chk_LDMessages.IsOn.ToString());
				#endregion
				#region Timings
				if (LDUseWindowsMessages)
					MMain.MyConfs.Write("Timings", "LangTooltipForMouseSkipMessages", nud_LangTTMouseRefreshRate.Value.ToString());
				else
					MMain.MyConfs.Write("Timings", "LangTooltipForMouseRefreshRate", nud_LangTTMouseRefreshRate.Value.ToString());
				MMain.MyConfs.Write("Timings", "UsePasteInCS", chk_CSUsePaste.IsOn.ToString());
				MMain.MyConfs.Write("Timings", "LangTooltipForCaretRefreshRate", nud_LangTTCaretRefreshRate.Value.ToString());
				MMain.MyConfs.Write("Timings", "DoubleHotkey2ndPressWait", nud_DoubleHK2ndPressWaitTime.Value.ToString());
				MMain.MyConfs.Write("Timings", "FlagsInTrayRefreshRate", nud_TrayFlagRefreshRate.Value.ToString());
				MMain.MyConfs.Write("Timings", "ScrollLockStateRefreshRate", nud_ScrollLockRefreshRate.Value.ToString());
				MMain.MyConfs.Write("Timings", "CapsLockDisableRefreshRate", nud_CapsLockRefreshRate.Value.ToString());
				MMain.MyConfs.Write("Timings", "ScrollLockStateRefreshRate", nud_ScrollLockRefreshRate.Value.ToString());
				MMain.MyConfs.Write("Timings", "SelectedTextGetMoreTries", chk_SelectedTextGetMoreTries.IsOn.ToString());
				MMain.MyConfs.Write("Timings", "SelectedTextGetMoreTriesCount", nud_SelectedTextGetTriesCount.Value.ToString());
				MMain.MyConfs.Write("Timings", "DelayAfterBackspaces", nud_DelayAfterBackspaces.Value.ToString());
				MMain.MyConfs.Write("Timings", "UseDelayAfterBackspaces", chk_UseDelayAfterBackspaces.IsOn.ToString());
				#region Excluded
				SaveProgramExclusions();
				#endregion
				#endregion
				#region Snippets
				MMain.MyConfs.Write("Snippets", "SnippetsEnabled", chk_Snippets.IsOn.ToString());
				MMain.MyConfs.Write("Snippets", "SpaceAfter", chk_SnippetsSpaceAfter.IsOn.ToString());
				MMain.MyConfs.Write("Snippets", "SwitchToGuessLayout", chk_SnippetsSwitchToGuessLayout.IsOn.ToString());
				if (SnippetsEnabled)
					File.WriteAllText(snipfile, txt_Snippets.Text, Encoding.UTF8);
				MMain.MyConfs.Write("Snippets", "SnippetExpandKey", cbb_SnippetExpandKeys.SelectedItem == null ? "null" : cbb_SnippetExpandKeys.SelectedItem.ToString());
				MMain.MyConfs.Write("Snippets", "SnippetsExpKeyOther", ReadSnippetExpansionKey());
				SaveNCRSets();
				#endregion
				#region AutoSwitch
				MMain.MyConfs.Write("AutoSwitch", "Enabled", chk_AutoSwitch.IsOn.ToString());
				MMain.MyConfs.Write("AutoSwitch", "SpaceAfter", chk_AutoSwitchSpaceAfter.IsOn.ToString());
				MMain.MyConfs.Write("AutoSwitch", "SwitchToGuessLayout", chk_AutoSwitchSwitchToGuessLayout.IsOn.ToString());
				if (AutoSwitchEnabled && !string.IsNullOrEmpty(AutoSwitchDictionaryRaw) && !AutoSwitchDictionaryTooBig)
					File.WriteAllText(AS_dictfile, AutoSwitchDictionaryRaw, Encoding.UTF8);
				MMain.MyConfs.Write("AutoSwitch", "UsePaste", chk_ASUsePaste.IsOn.ToString());
				#endregion
				#region Appearence & Hotkeys
				SaveFromTemps();
				#endregion
				#region LangPanel
				MMain.MyConfs.Write("LangPanel", "Display", chk_DisplayLangPanel.IsOn.ToString());
				MMain.MyConfs.Write("LangPanel", "RefreshRate", nud_LPRefreshRate.Value.ToString());
				MMain.MyConfs.Write("LangPanel", "Transparency", nud_LPTransparency.Value.ToString());
				MMain.MyConfs.Write("LangPanel", "ForeColor", ColorTranslator.ToHtml(btn_LPFore.SwatchColor));
				MMain.MyConfs.Write("LangPanel", "BackColor", ColorTranslator.ToHtml(btn_LPBack.SwatchColor));
				MMain.MyConfs.Write("LangPanel", "BorderColor", ColorTranslator.ToHtml(btn_LPBorderColor.SwatchColor));
				MMain.MyConfs.Write("LangPanel", "BorderAeroColor", chk_LPAeroColor.IsOn.ToString());
				MMain.MyConfs.Write("LangPanel", "Font", fcv.ConvertToString(btn_LPFont.PreviewFont));
				MMain.MyConfs.Write("LangPanel", "UpperArrow", chk_LPUpperArrow.IsOn.ToString());
				MMain.MyConfs.Write("LangPanel", "Flag", chk_LPDisplayFlag.IsOn.ToString());
				MMain.MyConfs.Write("LangPanel", "LayoutText", chk_LPDisplayLayoutText.IsOn.ToString());
				MMain.MyConfs.Write("LangPanel", "NoBorder", chk_LPDisableBorder.IsOn.ToString());
				MMain.MyConfs.Write("LangPanel", "TransparentBG", chk_LPTransparentBG.IsOn.ToString());
				MMain.MyConfs.Write("LangPanel", "BGPadding", nud_LPBGPadding.Value.ToString());
				#endregion
				#region Translate Panel
				MMain.MyConfs.Write("TranslatePanel", "Enabled", chk_TrEnable.IsOn.ToString());
				MMain.MyConfs.Write("TranslatePanel", "UseGS", TranslatePanel.useGS.ToString());
				MMain.MyConfs.Write("TranslatePanel", "UseNA", TranslatePanel.useNA.ToString());
				MMain.MyConfs.Write("TranslatePanel", "Transparency", nud_TrTransparency.Value.ToString());
				MMain.MyConfs.Write("TranslatePanel", "OnDoubleClick", chk_TrOnDoubleClick.IsOn.ToString());
				MMain.MyConfs.Write("TranslatePanel", "FG", ColorTranslator.ToHtml(btn_TrFG.SwatchColor));
				MMain.MyConfs.Write("TranslatePanel", "BG", ColorTranslator.ToHtml(btn_TrBG.SwatchColor));
				MMain.MyConfs.Write("TranslatePanel", "BorderC", ColorTranslator.ToHtml(btn_TrBorderC.SwatchColor));
				MMain.MyConfs.Write("TranslatePanel", "BorderAero", chk_TrUseAccent.IsOn.ToString());
				MMain.MyConfs.Write("TranslatePanel", "TextFont", fcv.ConvertToString(btn_TrTextFont.PreviewFont));
				MMain.MyConfs.Write("TranslatePanel", "TitleFont", fcv.ConvertToString(btn_TrTitleFont.PreviewFont));
				MMain.MyConfs.Write("TranslatePanel", "Transcription", chk_TrTranscription.IsOn.ToString());
				MMain.MyConfs.Write("TranslatePanel", "SourceText", chk_TrSrc.IsOn.ToString());
				SaveTrSets();
				#endregion
				#region Sync
				MMain.MyConfs.Write("Sync", "BBools", string.Join("|", bin(chk_Mini.IsOn), bin(chk_Stxt.IsOn), bin(chk_Htxt.IsOn), bin(chk_Ttxt.IsOn), bin(chk_andPROXY.IsOn), bin(chk_Mmm.IsOn)));
				MMain.MyConfs.Write("Sync", "RBools", string.Join("|", bin(chk_rMini.IsOn), bin(chk_rStxt.IsOn), bin(chk_rHtxt.IsOn), bin(chk_rTtxt.IsOn), bin(chk_andPROXY2.IsOn), bin(chk_rMmm.IsOn)));
				MMain.MyConfs.Write("Sync", "BLast", txt_backupId.Text);
				MMain.MyConfs.Write("Sync", "RLast", txt_restoreId.Text);
				MMain.MyConfs.Write("Sync", "PixelDrainAPIKey", Safify(txt_PDApiKey.Password));
				MMain.MyConfs.Write("Sync", "ZxZ", ZxZ.ToString());
				#endregion
				#region Proxy
				MMain.MyConfs.Write("Proxy", "ServerPort", txt_ProxyServerPort.Text);
				MMain.MyConfs.Write("Proxy", "UserName", txt_ProxyLogin.Text);
				MMain.MyConfs.Write("Proxy", "Password", Convert.ToBase64String(Encoding.Unicode.GetBytes(txt_ProxyPassword.Password)));
				#endregion
				#region Sounds
				MMain.MyConfs.Write("Sounds", "Enabled", chk_EnableSnd.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "OnAutoSwitch", chk_SndAutoSwitch.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "OnSnippets", chk_SndSnippets.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "OnConvertLast", chk_SndLast.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "OnLayoutSwitch", chk_SndLayoutSwitch.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "UseCustomSound", chk_UseCustomSnd.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "CustomSound", txt_CustomSound.Text);
				MMain.MyConfs.Write("Sounds", "OnAutoSwitch2", chk_SndAutoSwitch2.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "OnSnippets2", chk_SndSnippets2.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "OnConvertLast2", chk_SndLast2.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "OnLayoutSwitch2", chk_SndLayoutSwitch2.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "UseCustomSound2", chk_UseCustomSnd2.IsOn.ToString());
				MMain.MyConfs.Write("Sounds", "CustomSound2", txt_CustomSound2.Text);
				#endregion
				SaveSleepSettings();
				SaveTrayMenuSettings();
				saveHidden();
				if (!MMain.MyConfs.WriteToDisk(true)) return false;
				Logging.Log(()=>"All configurations saved.");
			}
			return true;
		}
		object DoInMainConfigs(Func<object> act) {
			if (Configs.forceAppData || MMain.C_SWITCH) return (object)true;
			var last = Configs.filePath; // Last configs file
			Configs.filePath = ProfileFiles.ReadSettingsPath(AppDomain.CurrentDomain.BaseDirectory);
			if (!Configs.Readable()) {
				Configs.filePath = last;
				return (object)true;
			}
			Configs.filePath = ProfileFiles.SettingsPath(AppDomain.CurrentDomain.BaseDirectory);
			MMain.MyConfs = new Configs();
			object rsl = act();
			if (chk_AppDataConfigs.IsOn) {
				Directory.CreateDirectory(ProfileFiles.AppDataDirectory);
				Configs.filePath = ProfileFiles.SettingsPath(ProfileFiles.AppDataDirectory);
				MMain.MyConfs = new Configs();
			}
			return rsl;
		}
		void ChangeAutoSwitchDictionaryTextBox() {
			if (AutoSwitchDictionaryTooBig) {
				txt_AutoSwitchDictionary.IsReadOnly = true;
				txt_AutoSwitchDictionary.Text = MMain.Lang[Languages.Element.AutoSwitchDictionaryTooBigToDisplay];
			} else {
				txt_AutoSwitchDictionary.IsReadOnly = false;
				txt_AutoSwitchDictionary.Text = AutoSwitchDictionaryRaw;
			}
		}
		Color GetColor(string color_html) {
			Color color = SystemColors.WindowText;
			try { 
				color = ColorTranslator.FromHtml(color_html);
			} catch  (Exception e) {
				WrongColorLog(color_html, e.Message + "\r\n" + e.StackTrace);
			}
			return color;
		}
		Font GetFont(string font_raw, bool remstyle = false) {
			Font font = SystemFonts.DefaultFont;
			font_raw = FontDecimReplace(font_raw);
			try {
				if (remstyle) {
					if (!font_raw.Contains("style=")) font_raw = font_raw.Replace("; style", "");
				}
				font = (Font)fcv.ConvertFromString(font_raw);
			} catch (Exception e) {
				WrongFontLog(font_raw, e.Message + "\r\n" + e.StackTrace);
			}
			return font;
		}
		string FontDecimReplace(string font_raw) {
			var pattern = @"(?:([.,]))([0-9]+pt)";
			var repl = font_raw;
			var mt = new Regex(pattern).Match(repl);
//			Debug.WriteLine("DECIM REPL FONT :" +mt.Groups[1] + " == " + decim);
			if (mt.Groups[1].Value != decim && !string.IsNullOrEmpty(mt.Groups[1].Value)) {
				repl = Regex.Replace(font_raw, pattern, decim+"$2");
				Logging.Log(()=>"Replaced decimal in font " + font_raw + ", with: " + decim + " => " + repl);
			}
			return repl;
		}
		void parseRedefines() {
			LLHook.redefines.Clear();
			LLHook.redefines_excl_mods.Clear();
			var pon = Redefines.Split('|');
			for (int i = 0; i != pon.Length; i++) {
				var pyon = pon[i].Split(new[]{'<'}, 2);
				var kin = pyon[0].Split(new[]{'>'}, 2);
				if (String.IsNullOrEmpty(pon[i])) {
					Logging.Log(()=>"[REDEF] > Ignore empty: #"+i);
			    	continue;
			    }
				if (kin.Length < 2) { 
					Debug.WriteLine("Syntax error, expected: \">\"");
					continue;
				}
				Keys k, k2;
				try {
					k = KMHook.strparsekey(kin[0])[0];
				} catch { Logging.Log(()=>"[REDEF] > Can't parse key: " + kin[0]); continue; }
				try {
					k2 = KMHook.strparsekey(kin[1])[0];
				} catch { Logging.Log(()=>"[REDEF] > Can't parse key: " + kin[1]); continue; }
				var sn = (pyon.Length<2?"":pyon[1]);
				Logging.Log(()=>"[REDEF] > +Redefine: " + k +" => " +k2 + " <= " + sn);
				LLHook.redefines.Add(k, k2);
				LLHook.redefines_excl_mods.Add(sn);
			}
		}
		void saveHidden() {
			MMain.MyConfs.Write("Hidden", "cmdbackfix", Hchk_cmdbackfix.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "DARKTHEME", Hchk_DARK.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "ChangeLayoutOnTrayLMB", Hchk_LMBTrayLayoutChange.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "ToggleEnabledOnTrayLMB", Hchk_LMBTrayToggleEnabled.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "DisableMemoryFlush", Hchk_DisableMemFlush.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "SymbolClear", Htxt_SymbolClear.Text);
			MMain.MyConfs.Write("Hidden", "LibreCtrlAltShiftV", Hchk_LibrePasteFixCASV.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "CycleCaseOrder", Htxt_CycleCaseOrder.Text);
			MMain.MyConfs.Write("Hidden", "CycleCaseReset", Hchk_CycleCaseReset.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "__selection", Hchk___selection.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "__selection_nomouse", Hchk___selection_nomouse.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "OverlayExcludedInterval", Hnud_OverlayExcludedInterval.Value.ToString());
			MMain.MyConfs.Write("Hidden", "AutoCopyTranslation", Htxt_AutoCopyTranslation.Text);
			MMain.MyConfs.Write("Hidden", "AS_IngoreBack", Hchk_ASIgnoreBack.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "AS_IngoreDel", Hchk_ASIgnoreDel.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "AS_IngoreLS", Hchk_ASIgnoreLS.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "AS_IngoreRules", Htxt_AutoSwitchIngoreRules.Text.ToUpper());
			MMain.MyConfs.Write("Hidden", "AS_IngoreLSTimeout", Hnud_ASIgnoreTimeout.Value.ToString());
			MMain.MyConfs.Write("Hidden", "NCS_tray", Hchk_NCStray.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "NCS", Htxt_NCS.Text.ToUpper());
			MMain.MyConfs.Write("Hidden", "ToggleAutoSwitchHK", Htxt_AutoSwitchHotkeyStr.Text);
			MMain.MyConfs.Write("Hidden", "AutoRestartMins", Hnud_AutoRestartMins.Value.ToString());
			MMain.MyConfs.Write("Hidden", "__setlayout_FORCED", Hchk___setlayoutForce.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "__setlayout_ONLYWM", Hchk___setlayoutOnlyWM.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "ReSelectCustoms", Htxt_ReselectCustoms.Text);
			MMain.MyConfs.Write("Hidden", "ChangeLayoutOnTrayLMB+DoubleClick", Hchk_LMBTrayLayoutChangeDC.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "TrayHoverMahouMM", Hnud_TrayHoverMM.Value.ToString());
			MMain.MyConfs.Write("Hidden", "Redefines", Htxt_Redefines.Text.Replace("\r\n", "|").Replace("\n", "|").Replace("\r", "|"));
			MMain.MyConfs.Write("Hidden", "ClipBackOnlyText", Hchk_ClipBackOnlyText.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "AutoSwitchEndingSymbols", Htxt_ASEndSymbols.Text);
			MMain.MyConfs.Write("Hidden", "CycleCaseSaveBase", Hchk_SaveBase.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "IGNORE_exe_launch_show_window", Hchk_DontToggleMWexe.IsOn.ToString());
			MMain.MyConfs.Write("Hidden", "__pasteKeyPressDelay", Hnud___pasteKeyPressDelay.Value.ToString());
			MMain.MyConfs.Write("Hidden", "__pasteRestoreDelay", Hnud___pasteRestoreDelay.Value.ToString());
			try { MMain.MyConfs.Write("Hidden", "Layout_1_Modifier_Key", (
					String.IsNullOrEmpty(Htxt_LayoutModifier_1.Text)?0:
					((int)KMHook.strparsekey(Htxt_LayoutModifier_1.Text)[0])
				).ToString()); }
			catch { Logging.Log(()=>"Layout modifier 1 parse error, can't recognize that key:"+Htxt_LayoutModifier_1.Text, 1); }
			try { MMain.MyConfs.Write("Hidden", "Layout_2_Modifier_Key", (
					String.IsNullOrEmpty(Htxt_LayoutModifier_2.Text)?0:
					((int)KMHook.strparsekey(Htxt_LayoutModifier_2.Text)[0])
				).ToString()); }
			catch { Logging.Log(()=>"Layout modifier 2 parse error, can't recognize that key:"+Htxt_LayoutModifier_2.Text, 1); }
			try { MMain.MyConfs.Write("Hidden", "Layout_D_Modifier_Key", (
					String.IsNullOrEmpty(Htxt_LayoutModifier_D.Text)?0:
					((int)KMHook.strparsekey(Htxt_LayoutModifier_D.Text)[0])
				).ToString()); }
			catch { Logging.Log(()=>"Layout modifier D parse error, can't recognize that key:"+Htxt_LayoutModifier_D.Text, 1); }
			try { MMain.MyConfs.Write("Hidden", "Layout_S_Modifier_Key", (
					String.IsNullOrEmpty(Htxt_LayoutModifier_S.Text)?0:
					((int)KMHook.strparsekey(Htxt_LayoutModifier_S.Text)[0])
				).ToString()); }
			catch { Logging.Log(()=>"Layout modifier S parse error, can't recognize that key:"+Htxt_LayoutModifier_S.Text, 1); }
			try { MMain.MyConfs.Write("Hidden", "Layout_S_Modifier_Layout", 
					String.IsNullOrEmpty(Htxt_LayoutModifier_S_LAYOUT.Text)? "0" :
					Htxt_LayoutModifier_S_LAYOUT.Text ); }
			catch { Logging.Log(()=>"Layout modifier S layout parse error, can't recognize that layout:"+Htxt_LayoutModifier_S_LAYOUT.Text, 1); }
//			NCS_destroy();
		}
		string KeynameReplace(string input) {
			var x = input.ToLower().Replace("menu", "alt").Replace("control", "ctrl")
				.Replace("d0", "0").Replace("d1", "1")
				.Replace("d2", "2").Replace("d3", "3")
				.Replace("d4", "4").Replace("d5", "5")
				.Replace("d6", "6").Replace("d7", "7")
				.Replace("d8", "8").Replace("d9", "9")
				.Replace("capital", "capsLock")
				.Replace("return", "enter");
			x = x[0].ToString().ToUpperInvariant() + x.Substring(1);
			return x;
		}
		void loadHidden() {
			Hchk_LMBTrayLayoutChange.IsOn = MMain.MyConfs.ReadBool("Hidden", "ChangeLayoutOnTrayLMB");
			Hchk_LMBTrayToggleEnabled.IsOn = MMain.MyConfs.ReadBool("Hidden", "ToggleEnabledOnTrayLMB");
			Hchk_DisableMemFlush.IsOn = nomemoryflush = MMain.MyConfs.ReadBool("Hidden", "DisableMemoryFlush");
			Htxt_SymbolClear.Text = KMHook.symbolclear = MMain.MyConfs.Read("Hidden", "SymbolClear");
			Hchk_LibrePasteFixCASV.IsOn = LibreCtrlAltShiftV = MMain.MyConfs.ReadBool("Hidden", "LibreCtrlAltShiftV");
			Htxt_CycleCaseOrder.Text = CycleCaseOrder = MMain.MyConfs.Read("Hidden", "CycleCaseOrder");
			Hchk_CycleCaseReset.IsOn = CycleCaseReset = MMain.MyConfs.ReadBool("Hidden", "CycleCaseReset");
			Hchk___selection.IsOn = __selection = MMain.MyConfs.ReadBool("Hidden", "__selection");
			Hchk___selection_nomouse.IsOn = __selection_nomouse = MMain.MyConfs.ReadBool("Hidden", "__selection_nomouse");
			Hnud_OverlayExcludedInterval.Value = MMain.MyConfs.ReadInt("Hidden", "OverlayExcludedInterval");
			Htxt_AutoCopyTranslation.Text = AutoCopyTranslation = MMain.MyConfs.Read("Hidden", "AutoCopyTranslation");
			Hchk_ASIgnoreBack.IsOn = KMHook.AS_IGN_BACK = MMain.MyConfs.ReadBool("Hidden", "AS_IngoreBack");
			Hchk_ASIgnoreDel.IsOn = KMHook.AS_IGN_DEL = MMain.MyConfs.ReadBool("Hidden", "AS_IngoreDel");
			Hchk_ASIgnoreLS.IsOn = KMHook.AS_IGN_LS = MMain.MyConfs.ReadBool("Hidden", "AS_IngoreLS");
			Htxt_AutoSwitchIngoreRules.Text = KMHook.AS_IGN_RULES = MMain.MyConfs.Read("Hidden", "AS_IngoreRules").ToUpper();
			Hnud_ASIgnoreTimeout.Value = KMHook.AS_IGN_TIMEOUT = MMain.MyConfs.ReadInt("Hidden", "AS_IngoreLSTimeout");
			Hchk_NCStray.IsOn = MMain.MyConfs.ReadBool("Hidden", "NCS_tray");
			Htxt_NCS.Text = ncs = MMain.MyConfs.Read("Hidden", "NCS").ToUpper();
			Htxt_AutoSwitchHotkeyStr.Text = tas = MMain.MyConfs.Read("Hidden", "ToggleAutoSwitchHK");
			Hnud_AutoRestartMins.Value = arm = MMain.MyConfs.ReadInt("Hidden", "AutoRestartMins");
			Hchk___setlayoutForce.IsOn = __setlayoutForce = MMain.MyConfs.ReadBool("Hidden", "__setlayout_FORCED");
			Hchk___setlayoutOnlyWM.IsOn = __setlayoutOnlyWM = MMain.MyConfs.ReadBool("Hidden", "__setlayout_ONLYWM");
			Htxt_ReselectCustoms.Text = ReselectCustoms = MMain.MyConfs.Read("Hidden", "ReSelectCustoms");
			Hchk_LMBTrayLayoutChangeDC.IsOn = MMain.MyConfs.ReadBool("Hidden", "ChangeLayoutOnTrayLMB+DoubleClick");
			TrayHoverMahouMM = MMain.MyConfs.ReadInt("Hidden", "TrayHoverMahouMM");
			Htxt_Redefines.Text = (Redefines = MMain.MyConfs.Read("Hidden", "Redefines")).Replace("|", Environment.NewLine);
			ClipBackOnlyText = Hchk_ClipBackOnlyText.IsOn = MMain.MyConfs.ReadBool("Hidden", "ClipBackOnlyText");
			KMHook.AS_END_symbols = Htxt_ASEndSymbols.Text = MMain.MyConfs.Read("Hidden", "AutoSwitchEndingSymbols");
			MahouMMTrayHoverLostFocusClose = MMain.MyConfs.ReadBool("Hidden", "MahouMMTrayHoverLostFocusClose");
			CycleCaseSaveBase = Hchk_SaveBase.IsOn = MMain.MyConfs.ReadBool("Hidden", "CycleCaseSaveBase");
			Layout1ModifierKey = MMain.MyConfs.ReadInt("Hidden", "Layout_1_Modifier_Key");
			Layout2ModifierKey = MMain.MyConfs.ReadInt("Hidden", "Layout_2_Modifier_Key");
			LayoutDModifierKey = MMain.MyConfs.ReadInt("Hidden", "Layout_D_Modifier_Key");
			LayoutSModifierKey = MMain.MyConfs.ReadInt("Hidden", "Layout_S_Modifier_Key");
			Htxt_LayoutModifier_S_LAYOUT.Text = MMain.MyConfs.Read("Hidden", "Layout_S_Modifier_Layout");
			Hchk_DontToggleMWexe.IsOn = MMain.MyConfs.ReadBool("Hidden", "IGNORE_exe_launch_show_window");
			Hnud___pasteKeyPressDelay.Value = __pasteKeyPressDelay = MMain.MyConfs.ReadInt("Hidden", "__pasteKeyPressDelay");
			Hnud___pasteRestoreDelay.Value = __pasteRestoreDelay = MMain.MyConfs.ReadInt("Hidden", "__pasteRestoreDelay");
			int ti = 0;
			Int32.TryParse(Regex.Replace(Htxt_LayoutModifier_S_LAYOUT.Text, @"[^0-9]+", ""), out ti);
			LayoutSModifierLayout = (uint)ti;
			Hchk_DARK.IsOn = MMain.MyConfs.ReadBool("Hidden", "DARKTHEME");
			Hchk_cmdbackfix.IsOn = cmdbackfix = MMain.MyConfs.ReadBool("Hidden", "cmdbackfix");
			try { var k = (Keys)Layout1ModifierKey; Htxt_LayoutModifier_1.Text = k==Keys.None?"":KeynameReplace(k.ToString()); } catch { Logging.Log(()=>"Layout modifier 1 key code is not valid key."); }
			try { var k = (Keys)Layout2ModifierKey; Htxt_LayoutModifier_2.Text = k==Keys.None?"":KeynameReplace(k.ToString()); } catch { Logging.Log(()=>"Layout modifier 2 key code is not valid key."); }
			try { var k = (Keys)LayoutDModifierKey; Htxt_LayoutModifier_D.Text = k==Keys.None?"":KeynameReplace(k.ToString()); } catch { Logging.Log(()=>"Layout modifier D key code is not valid key."); }
			try { var k = (Keys)LayoutSModifierKey; Htxt_LayoutModifier_S.Text = k==Keys.None?"":KeynameReplace(k.ToString()); } catch { Logging.Log(()=>"Layout modifier D key code is not valid key."); }
			parseRedefines();
			Hnud_TrayHoverMM.Value = TrayHoverMahouMM;
			if (arm > 0 && armt != null) {
				armt = new Timer();
				armt.Interval = 1000 * arm * 60;
				armt.Tick += (_, __) => Restart();
				armt.Start();
			}
		}
		/// <summary>
		/// Refresh all controls state from configs.
		/// </summary>
		void LoadConfigs() {
			configs_loading = true;
			LoggingEnabled = chk_Logging.IsOn = MMain.MyConfs.ReadBool("Functions", "Logging");
			TrayIconVisible = chk_TrayIcon.IsOn = MMain.MyConfs.ReadBool("Functions", "TrayIconVisible");
			loadHidden();
			SwitchBetweenLayouts = chk_SwitchBetweenLayouts.IsOn = MMain.MyConfs.ReadBool("Layouts", "SwitchBetweenLayouts");
			LDForMouse = chk_LangTooltipMouse.IsOn = MMain.MyConfs.ReadBool("Appearence", "DisplayLangTooltipForMouse");
			LDForCaret = chk_LangTooltipCaret.IsOn = MMain.MyConfs.ReadBool("Appearence", "DisplayLangTooltipForCaret");
			SoundEnabled = chk_EnableSnd.IsOn = MMain.MyConfs.ReadBool("Sounds", "Enabled");
			LDUseWindowsMessages = chk_LDMessages.IsOn = MMain.MyConfs.ReadBool("Appearence", "WindowsMessages");
			LD_MouseSkipMessagesCount = MMain.MyConfs.ReadInt("Timings", "LangTooltipForMouseSkipMessages");
			InitializeTrayIcon();
			decim = (string)Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\International", "sDecimal", null);
			chk_AppDataConfigs.IsOn = !MMain.IsDevelopment && (bool)DoInMainConfigs(() => MMain.MyConfs.ReadBool("Functions", "AppDataConfigs"));
			UpdateSaveLoadPaths(chk_AppDataConfigs.IsOn);
			InitLanguage();
			SnippetsExpKeyOther = MMain.MyConfs.Read("Snippets", "SnippetsExpKeyOther");
			RefreshLanguage();
			#region Functions
			MMain.MyConfs = new Configs();
			LoadSleepSettings();
			LoadTrayMenuSettings();
			AutoStartAsAdmin = MMain.MyConfs.ReadBool("Functions", "AutoStartAsAdmin");
			chk_AutoStart.IsOn = AutoStartExist(AutoStartAsAdmin);
			lbl_TaskExist.Visibility = AutoStartExist(true) ? WpfVisibility.Visible : WpfVisibility.Collapsed;
			lbl_LinkExist.Visibility = AutoStartExist(false) ? WpfVisibility.Visible : WpfVisibility.Collapsed;
			ConvertSelectionLS = chk_CSLayoutSwitching.IsOn = MMain.MyConfs.ReadBool("Functions", "ConvertSelectionLayoutSwitching");
			ReSelect = chk_ReSelect.IsOn = MMain.MyConfs.ReadBool("Functions", "ReSelect");
			RePress = chk_RePress.IsOn = MMain.MyConfs.ReadBool("Functions", "RePress");
			AddOneSpace = chk_AddOneSpace.IsOn = MMain.MyConfs.ReadBool("Functions", "AddOneSpaceToLastWord");
			Add1NL = chk_Add1NL.IsOn = MMain.MyConfs.ReadBool("Functions", "AddOneEnterToLastWord");
			ConvertSelectionLSPlus = chk_CSLayoutSwitchingPlus.IsOn = MMain.MyConfs.ReadBool("Functions", "ConvertSelectionLayoutSwitchingPlus");
			ScrollTip = chk_HighlightScroll.IsOn = MMain.MyConfs.ReadBool("Functions", "ScrollTip");
			chk_StartupUpdatesCheck.IsOn = !MMain.IsDevelopment && MMain.MyConfs.ReadBool("Updates", "CheckAtStartup");
			latest_save_dir = nPath;
			TrayFlags = MMain.MyConfs.ReadBool("Functions", "TrayFlags");
			TrayText = MMain.MyConfs.ReadBool("Functions", "TrayText");
			CapsLockDisablerTimer = chk_CapsLockDTimer.IsOn = MMain.MyConfs.ReadBool("Functions", "CapsLockTimer");
			BlockHKWithCtrl = chk_BlockHKWithCtrl.IsOn = MMain.MyConfs.ReadBool("Functions", "BlockMahouHotkeysWithCtrl");
			SymIgnEnabled = MMain.MyConfs.ReadBool("Functions", "SymbolIgnoreModeEnabled");
//			MCDSSupport = chk_MCDS_support.IsOn = MMain.MyConfs.ReadBool("Functions", "MCDServerSupport");
			OneLayoutWholeWord = chk_OneLayoutWholeWord.IsOn = MMain.MyConfs.ReadBool("Functions", "OneLayoutWholeWord");
			MouseLangTooltipEnabled = MMain.MyConfs.ReadBool("Appearence", "DisplayLangTooltipForMouse");
			CaretLangTooltipEnabled = MMain.MyConfs.ReadBool("Appearence", "DisplayLangTooltipForCaret");
			GuessKeyCodeFix = chk_GuessKeyCodeFix.IsOn = MMain.MyConfs.ReadBool("Functions", "GuessKeyCodeFix");
			RemapCapslockAsF18 = chk_RemapCapsLockAsF18.IsOn = MMain.MyConfs.ReadBool("Functions", "RemapCapslockAsF18");
			UseJKL = chk_GetLayoutFromJKL.IsOn = !MMain.IsDevelopment && MMain.MyConfs.ReadBool("Functions", "UseJKL");
			ReadOnlyNA = chk_ReadOnlyNA.IsOn = MMain.MyConfs.ReadBool("Functions", "ReadOnlyNA");
			WriteInputHistory = chk_WriteInputHistory.IsOn = MMain.MyConfs.ReadBool("Functions", "WriteInputHistory");
			WriteInputHistoryByDate = MMain.MyConfs.ReadBool("Functions", "WriteInputHistoryByDate");
			WriteInputHistoryHourly = MMain.MyConfs.ReadBool("Functions", "WriteInputHistoryHourly");
			#endregion
			#region Layouts
			EmulateLS = chk_EmulateLS.IsOn = MMain.MyConfs.ReadBool("Layouts", "EmulateLayoutSwitch");
			ChangeLayouByKey = chk_SpecificLS.IsOn = MMain.MyConfs.ReadBool("Layouts", "ChangeToSpecificLayoutByKey");
			MainLayout1 = MMain.MyConfs.Read("Layouts", "MainLayout1");
			MainLayout2 = MMain.MyConfs.Read("Layouts", "MainLayout2");
			MAIN_LAYOUT1 = Locales.GetLocaleFromString(MainLayout1).uId;
			MAIN_LAYOUT2 = Locales.GetLocaleFromString(MainLayout2).uId;
			KMHook.last_switch_layout = 0;
			Layout1 = MMain.MyConfs.Read("Layouts", "SpecificLayout1");
			Layout2 = MMain.MyConfs.Read("Layouts", "SpecificLayout2");
			Layout3 = MMain.MyConfs.Read("Layouts", "SpecificLayout3");
			Layout4 = MMain.MyConfs.Read("Layouts", "SpecificLayout4");
			TestLayout(Layout1, 1);
			TestLayout(Layout2, 2);
			TestLayout(Layout3, 3);
			TestLayout(Layout4, 4);
			Layout1 = MMain.MyConfs.Read("Layouts", "SpecificLayout1");
			Layout2 = MMain.MyConfs.Read("Layouts", "SpecificLayout2");
			Layout3 = MMain.MyConfs.Read("Layouts", "SpecificLayout3");
			Layout4 = MMain.MyConfs.Read("Layouts", "SpecificLayout4");
			Key1 = MMain.MyConfs.ReadInt("Layouts", "SpecificKey1");
			Key2 = MMain.MyConfs.ReadInt("Layouts", "SpecificKey2");
			Key3 = MMain.MyConfs.ReadInt("Layouts", "SpecificKey3");
			Key4 = MMain.MyConfs.ReadInt("Layouts", "SpecificKey4");
			OneLayout = chk_OneLayout.IsOn = MMain.MyConfs.ReadBool("Layouts", "OneLayout");
			QWERTZ_fix = chk_qwertz.IsOn = MMain.MyConfs.ReadBool("Layouts", "QWERTZfix");
			txt_LCTRLLALTTempLayout.Text = MMain.MyConfs.Read("Layouts", "CTRL_ALT_TemporaryChangeLayout");
			UInt32.TryParse(txt_LCTRLLALTTempLayout.Text, out CTRL_ALT_TemporaryLayout);
			LoadSpecKeySetsValues();
			#endregion
			#region Persistent Layout
			PersistentLayoutOnWindowChange = chk_OnlyOnWindowChange.IsOn = MMain.MyConfs.ReadBool("PersistentLayout", "OnlyOnWindowChange");
			PersistentLayoutOnlyOnce = chk_ChangeLayoutOnlyOnce.IsOn = MMain.MyConfs.ReadBool("PersistentLayout", "ChangeOnlyOnce");
			KMHook.PLC_HWNDs.Clear();
			KMHook.ConHost_HWNDs.Clear();
			PERSISTENT_LAYOUT1_HWNDs.Clear();
			NOT_PERSISTENT_LAYOUT1_HWNDs.Clear();
			PERSISTENT_LAYOUT2_HWNDs.Clear();
			NOT_PERSISTENT_LAYOUT2_HWNDs.Clear();
			PersistentLayoutForLayout1 = chk_PersistentLayout1Active.IsOn = MMain.MyConfs.ReadBool("PersistentLayout", "ActivateForLayout1");
			PersistentLayoutForLayout2 = chk_PersistentLayout2Active.IsOn = MMain.MyConfs.ReadBool("PersistentLayout", "ActivateForLayout2");
			nud_PersistentLayout1Interval.Value = MMain.MyConfs.ReadInt("PersistentLayout", "Layout1CheckInterval");
			nud_PersistentLayout2Interval.Value = MMain.MyConfs.ReadInt("PersistentLayout", "Layout2CheckInterval");
			PersistentLayout1Processes = MMain.MyConfs.Read("PersistentLayout", "Layout1Processes").Replace("^cr^lf", Environment.NewLine);
			PersistentLayout2Processes = MMain.MyConfs.Read("PersistentLayout", "Layout2Processes").Replace("^cr^lf", Environment.NewLine);
			persistentLayout1Programs.Load(PersistentLayout1Processes);
			persistentLayout2Programs.Load(PersistentLayout2Processes);
			#endregion
			#region Appearence
			LDForMouseOnChange = chk_LangTTMouseOnChange.IsOn = MMain.MyConfs.ReadBool("Appearence", "DisplayLangTooltipForMouseOnChange");
			LDForCaretOnChange = chk_LangTTCaretOnChange.IsOn = MMain.MyConfs.ReadBool("Appearence", "DisplayLangTooltipForCaretOnChange");
			DiffAppearenceForLayouts = chk_LangTTDiffLayoutColors.IsOn = MMain.MyConfs.ReadBool("Appearence", "DifferentColorsForLayouts");
			MouseTTAlways = chk_MouseTTAlways.IsOn = MMain.MyConfs.ReadBool("Appearence", "MouseLTAlways");
			mouseLTUpperArrow = MMain.MyConfs.ReadBool("Appearence", "MouseLTUpperArrow");
			caretLTUpperArrow = MMain.MyConfs.ReadBool("Appearence", "CaretLTUpperArrow");
			#endregion
			#region Timings
			nud_LangTTCaretRefreshRate.Value = MMain.MyConfs.ReadInt("Timings", "LangTooltipForCaretRefreshRate");
			nud_DoubleHK2ndPressWaitTime.Value = DoubleHKInterval =  MMain.MyConfs.ReadInt("Timings", "DoubleHotkey2ndPressWait");
			nud_TrayFlagRefreshRate.Value = MMain.MyConfs.ReadInt("Timings", "FlagsInTrayRefreshRate");
			nud_ScrollLockRefreshRate.Value = MMain.MyConfs.ReadInt("Timings", "ScrollLockStateRefreshRate");
			nud_CapsLockRefreshRate.Value = MMain.MyConfs.ReadInt("Timings", "CapsLockDisableRefreshRate");
			nud_ScrollLockRefreshRate.Value = MMain.MyConfs.ReadInt("Timings", "ScrollLockStateRefreshRate");
			SelectedTextGetMoreTries = chk_SelectedTextGetMoreTries.IsOn = MMain.MyConfs.ReadBool("Timings", "SelectedTextGetMoreTries");
			nud_SelectedTextGetTriesCount.Value = MMain.MyConfs.ReadInt("Timings", "SelectedTextGetMoreTriesCount");
			nud_DelayAfterBackspaces.Value = DelayAfterBackspaces = MMain.MyConfs.ReadInt("Timings", "DelayAfterBackspaces");
			UseDelayAfterBackspaces = chk_UseDelayAfterBackspaces.IsOn = MMain.MyConfs.ReadBool("Timings", "UseDelayAfterBackspaces");
			#region Excluded
			UsePaste = chk_CSUsePaste.IsOn = MMain.MyConfs.ReadBool("Timings", "UsePasteInCS");
			LoadProgramExclusions();
			KMHook.LastWindows.Clear();
			#endregion
			SelectedTextGetMoreTriesCount = (int)nud_SelectedTextGetTriesCount.Value;
			#endregion
			#region LangPanel
			LangPanelDisplay = chk_DisplayLangPanel.IsOn = MMain.MyConfs.ReadBool("LangPanel", "Display");
			nud_LPRefreshRate.Value = LangPanelRefreshRate = MMain.MyConfs.ReadInt("LangPanel", "RefreshRate");
			nud_LPTransparency.Value = LangPanelTransparency = MMain.MyConfs.ReadInt("LangPanel", "Transparency");
			btn_LPFore.SwatchColor = LangPanelForeColor = GetColor(MMain.MyConfs.Read("LangPanel", "ForeColor"));
			btn_LPBack.SwatchColor = LangPanelBackColor = GetColor(MMain.MyConfs.Read("LangPanel", "BackColor"));
			btn_LPBorderColor.SwatchColor = LangPanelBorderColor = GetColor(MMain.MyConfs.Read("LangPanel", "BorderColor"));
			LangPanelBorderAero = chk_LPAeroColor.IsOn = MMain.MyConfs.ReadBool("LangPanel", "BorderAeroColor");
			btn_LPFont.PreviewFont = LangPanelFont = GetFont(MMain.MyConfs.Read("LangPanel", "Font"));
			LangPanelUpperArrow = chk_LPUpperArrow.IsOn = MMain.MyConfs.ReadBool("LangPanel", "UpperArrow");
			LangPanel.display_flag =  chk_LPDisplayFlag.IsOn = MMain.MyConfs.ReadBool("LangPanel", "Flag");
			LangPanel.display_layoutname = chk_LPDisplayLayoutText.IsOn = MMain.MyConfs.ReadBool("LangPanel", "LayoutText");
			LangPanel.disableBorder = chk_LPDisableBorder.IsOn = MMain.MyConfs.ReadBool("LangPanel", "NoBorder");
			LangPanel.transparentBG = chk_LPTransparentBG.IsOn = MMain.MyConfs.ReadBool("LangPanel", "TransparentBG");
			nud_LPBGPadding.Value = LangPanel.bg_padding =  MMain.MyConfs.ReadInt("LangPanel", "BGPadding");
			#endregion
			#region Translate Panel
			TrEnabled = chk_TrEnable.IsOn = MMain.MyConfs.ReadBool("TranslatePanel", "Enabled");
			TranslatePanel.useGS = MMain.MyConfs.ReadBool("TranslatePanel", "UseGS");
			TranslatePanel.useNA = MMain.MyConfs.ReadBool("TranslatePanel", "UseNA");
			TrOnDoubleClick = chk_TrOnDoubleClick.IsOn = MMain.MyConfs.ReadBool("TranslatePanel", "OnDoubleClick");
			nud_TrTransparency.Value = TrTransparency = MMain.MyConfs.ReadInt("TranslatePanel", "Transparency");
			btn_TrFG.SwatchColor = TrFore = GetColor(MMain.MyConfs.Read("TranslatePanel", "FG"));
			btn_TrBG.SwatchColor = TrBack = GetColor(MMain.MyConfs.Read("TranslatePanel", "BG"));
			btn_TrBorderC.SwatchColor = TrBorder = GetColor(MMain.MyConfs.Read("TranslatePanel", "BorderC"));
			TrBorderAero = chk_TrUseAccent.IsOn = MMain.MyConfs.ReadBool("TranslatePanel", "BorderAero");
			LoadTrSetsValues();
			RefreshComboboxes();
			if (TrEnabled) {
				if (_TranslatePanel == null)
	               	_TranslatePanel = new TranslatePanel();
               _TranslatePanel.SetTitle(MMain.Lang[Languages.Element.Translation]);
               chk_TrTranscription.IsOn = TranslatePanel.TRANSCRIPTION = MMain.MyConfs.ReadBool("TranslatePanel", "Transcription");
               chk_TrSrc.IsOn = TranslatePanel.SOURCE = MMain.MyConfs.ReadBool("TranslatePanel", "SourceText");
			} else {
				if (_TranslatePanel != null)
					_TranslatePanel.Dispose();
			}
			TrText = btn_TrTextFont.PreviewFont = GetFont(MMain.MyConfs.Read("TranslatePanel", "TextFont"));
			TrTitle = btn_TrTitleFont.PreviewFont = GetFont(MMain.MyConfs.Read("TranslatePanel", "TitleFont"));
			#endregion
			#region Snippets
			SnippetsEnabled = chk_Snippets.IsOn = MMain.MyConfs.ReadBool("Snippets", "SnippetsEnabled");
			SnippetSpaceAfter = chk_SnippetsSpaceAfter.IsOn = MMain.MyConfs.ReadBool("Snippets", "SpaceAfter");
			SnippetsSwitchToGuessLayout = chk_SnippetsSwitchToGuessLayout.IsOn = MMain.MyConfs.ReadBool("Snippets", "SwitchToGuessLayout");
			SnippetsExpandType = MMain.MyConfs.Read("Snippets", "SnippetExpandKey");
			cbb_SnippetExpandKeys.SelectedIndex = cbb_SnippetExpandKeys.Items.IndexOf(SnippetsExpandType);
			LoadNCRSets();
			#endregion
			#region AutoSwitch
			AutoSwitchEnabled = chk_AutoSwitch.IsOn = MMain.MyConfs.ReadBool("AutoSwitch", "Enabled");
			AutoSwitchSpaceAfter = chk_AutoSwitchSpaceAfter.IsOn = MMain.MyConfs.ReadBool("AutoSwitch", "SpaceAfter");
			AutoSwitchSwitchToGuessLayout = chk_AutoSwitchSwitchToGuessLayout.IsOn = MMain.MyConfs.ReadBool("AutoSwitch", "SwitchToGuessLayout");
			check_ASD_size = true;
			if(AutoSwitchEnabled && SnippetsEnabled)
				if (File.Exists(AS_dictfile) && !AutoSwitchDictionaryTooBig) {
					AutoSwitchDictionaryRaw = File.ReadAllText(AS_dictfile);
					AutoSwitchDictionaryTooBig = AutoSwitchDictionaryRaw.Length > 710000;
					ChangeAutoSwitchDictionaryTextBox();
					UpdateSnippetCountLabel(AutoSwitchDictionaryRaw, lbl_AutoSwitchWordsCount, false);
				}
			MahouUIActivated((object)1, new EventArgs());
			if (SnippetsEnabled) {
				if (!File.Exists(snipfile))
					File.WriteAllText(snipfile, txt_Snippets.Text, Encoding.UTF8);
				if (File.Exists(snipfile)) {
					txt_Snippets.Text = File.ReadAllText(snipfile);
					UpdateSnippetCountLabel(txt_Snippets.Text, lbl_SnippetsCount);
					KMHook.ReInitSnippets();
					KMHook.DoLater( () => {
					               	if (KMHook.snipps.Length != SnippetsCount || KMHook.as_corrects.Length != AutoSwitchCount)
					               		KMHook.ReInitSnippets();
					               }, 650);
				}
			}
			AutoSwitchUsePaste = chk_ASUsePaste.IsOn = MMain.MyConfs.ReadBool("AutoSwitch", "UsePaste");
			#endregion
			LoadTemps();
			#region DICT reload
			KMHook.ReloadTSDict();
			if (QWERTZ_fix) {
				KMHook.ReloadLayReplDict();
				KMHook.ReloadASsymDiffDict();
			}
			if (HKSelCustConv_tempEnabled) {
				KMHook.ReloadCusRepDict();
			}
			KMHook.LayoutKeyReplaceInit();
			#endregion
			#region Appearence & Hotkeys
			UpdateLangDisplayControlsSwitch();
			UpdateHotkeyControlsSwitch();
			#endregion
			#region Proxy
			txt_ProxyServerPort.Text = MMain.MyConfs.Read("Proxy", "ServerPort");
			txt_ProxyLogin.Text = MMain.MyConfs.Read("Proxy", "UserName");
			try {
				txt_ProxyPassword.Password = Encoding.Unicode.GetString(Convert.FromBase64String(MMain.MyConfs.Read("Proxy", "Password")));
			} catch { Logging.Log(()=>"Password invalidly encoded, reset to none.", 2); }
			#endregion
			#region Sounds
			SoundOnAutoSwitch = chk_SndAutoSwitch.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnAutoSwitch");
			SoundOnSnippets = chk_SndSnippets.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnSnippets");
			SoundOnConvLast = chk_SndLast.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnConvertLast");
			SoundOnLayoutSwitch = chk_SndLayoutSwitch.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnLayoutSwitch");
			UseCustomSound = chk_UseCustomSnd.IsOn = MMain.MyConfs.ReadBool("Sounds", "UseCustomSound");
			CustomSound = txt_CustomSound.Text = MMain.MyConfs.Read("Sounds", "CustomSound");
			SoundOnAutoSwitch2 = chk_SndAutoSwitch2.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnAutoSwitch2");
			SoundOnSnippets2 = chk_SndSnippets2.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnSnippets2");
			SoundOnConvLast2 = chk_SndLast2.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnConvertLast2");
			SoundOnLayoutSwitch2 = chk_SndLayoutSwitch2.IsOn = MMain.MyConfs.ReadBool("Sounds", "OnLayoutSwitch2");
			UseCustomSound2 = chk_UseCustomSnd2.IsOn = MMain.MyConfs.ReadBool("Sounds", "UseCustomSound2");
			CustomSound2 = txt_CustomSound2.Text = MMain.MyConfs.Read("Sounds", "CustomSound2");
			CustomSoundsCheck();
			#endregion
			#region Sync
			var bbools = MMain.MyConfs.Read("Sync", "BBools");
			bool m, s, h, t, p, mm;
			SetBools(bbools, '|', out m, out s, out h, out t, out p, out mm);
			chk_Mini.IsOn = m;
			chk_Stxt.IsOn = s;
			chk_Htxt.IsOn = h;
			chk_Ttxt.IsOn = t;
			chk_andPROXY.IsOn = p;
			chk_Mmm.IsOn = mm;
			var rbools = MMain.MyConfs.Read("Sync", "RBools");
			SetBools(rbools, '|', out m, out s, out h, out t, out p, out mm);
			chk_rMini.IsOn = m;
			chk_rStxt.IsOn = s;
			chk_rHtxt.IsOn = h;
			chk_rTtxt.IsOn = t;
			chk_andPROXY2.IsOn = p;
			chk_rMmm.IsOn = mm;
			var blast = MMain.MyConfs.Read("Sync", "BLast");
			if (!string.IsNullOrEmpty(blast)) {
				txt_backupId.Text = blast;
				txt_backupId.IsEnabled = true;
			}
			var rlast = MMain.MyConfs.Read("Sync", "RLast");
			if (!string.IsNullOrEmpty(rlast))
				txt_restoreId.Text = rlast;
			chk_ZxZ.IsOn = ZxZ = MMain.MyConfs.ReadBool("Sync", "ZxZ");
			txt_PDApiKey.Password = Safify(MMain.MyConfs.Read("Sync", "PixelDrainAPIKey"));
			grb_backup.IsEnabled = txt_PDApiKey.Password != "";
			#endregion
			LLHook._ACTIVE = (AutoSwitchEnabled || RemapCapslockAsF18 || SnippetsExpandType != "Space" || MahouMM || LLHook.redefines.len > 0);
			if (LLHook._ACTIVE)
				LLHook.Set();
			else
				LLHook.UnSet();
			InitializeHotkeys();
			InitializeTimers();
			langPanelRefreshAfrerApply = true;
			InitializeLangPanel();
			ToggleDependentControlsEnabledState();
			RefreshAllIcons(true);
			if (_langPanel != null) {
				_langPanel.UpdateApperence(LangPanelBackColor, LangPanelForeColor, LangPanelTransparency, LangPanelFont);
				if (LangPanelDisplay && ENABLED)
					_langPanel.ShowInactiveTopmost();
				else 
					_langPanel.HideWnd();
			}
			// Restore last positon
			lsb_LangTTAppearenceForList.SelectedIndex = tmpLangTTAppearenceIndex;
			lsb_Hotkeys.SelectedIndex = tmpHotkeysIndex;
			if (UseJKL) {
				if (!jklXHidServ.jklExist()) {
					SetSettingsWarning(chk_GetLayoutFromJKL, true);
					SettingsControls.SetToolTip(chk_GetLayoutFromJKL, jklXHidServ.jklInfoStr);
				} else {
					SetSettingsWarning(chk_GetLayoutFromJKL, false);
					SettingsControls.SetToolTip(chk_GetLayoutFromJKL, MMain.Lang[Languages.Element.TT_UseJKL]);
				}
				jklXHidServ.Init();
			}
			else {
				jklXHidServ.Destroy();
				SetSettingsWarning(chk_GetLayoutFromJKL, false);
				SettingsControls.SetToolTip(chk_GetLayoutFromJKL, MMain.Lang[Languages.Element.TT_UseJKL]);
			}
			UnregisterHotkeys();
			RegisterHotkeys();
			if (Hchk_NCStray.IsOn && ENABLED) {
				NCS_tray();
			} else {
				NCS_destroy();
			}
			Memory.Flush();
			configs_loading = false;
			RememberSettings();
			Logging.Log(()=>"All configurations loaded.");
		}
		void CustomSoundsCheck() {
			if (txt_CustomSound == null ||
			    txt_CustomSound2 == null) return;
			if (CustomSound == null ||
			    CustomSound2 == null)  return;
			var lbCSh = txt_CustomSound.Text;
			var lbCSh2 = txt_CustomSound2.Text;
			var cspoe = false;
			if (CustomSound.IndexOf('\\') == -1) cspoe = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, CustomSound));
			if (!File.Exists(replaceenv(CustomSound, "%mahou_dir%", () => nPath)) &&
			    !File.Exists(CustomSound.Replace(".\\", nPath)) && !cspoe) {
				SetSettingsWarning(txt_CustomSound, true);
				lbCSh = MMain.Lang[Languages.Element.Not] + " " + MMain.Lang[Languages.Element.Exist] + ":\r\n["+txt_CustomSound.Text+"]";
			} else
				SetSettingsWarning(txt_CustomSound, false);
			cspoe = false;
			if (CustomSound2.IndexOf('\\') == -1) cspoe = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, CustomSound2));
			if (!File.Exists(replaceenv(CustomSound2, "%mahou_dir%", () => nPath)) &&
			    !File.Exists(CustomSound2.Replace(".\\", nPath)) && !cspoe) {
				SetSettingsWarning(txt_CustomSound2, true);
				lbCSh2 = MMain.Lang[Languages.Element.Not] + " " + MMain.Lang[Languages.Element.Exist] + ":\r\n["+txt_CustomSound2.Text+"]";
			} else
				SetSettingsWarning(txt_CustomSound2, false);
			SettingsControls.SetToolTip(txt_CustomSound, lbCSh);
			SettingsControls.SetToolTip(txt_CustomSound2, lbCSh2);
		}
		public static void SuspendResumeDraw(Control c, bool suspend = true) {
			int WM_SETREDRAW = 11;
			var msg = Message.Create(c.Handle, WM_SETREDRAW, suspend ? IntPtr.Zero : new IntPtr(1), IntPtr.Zero); // new IntPtr(1) = true, IntPtr.Zero = false
		    NativeWindow w = NativeWindow.FromHandle(c.Handle);
		    w.DefWndProc(ref msg);
		    if (!suspend) {
			    c.Invalidate();
			    c.Refresh();
		    }
		}
		Tuple<int, Color, int, string> GetSnippetsCount(string snippets) {
			if (String.IsNullOrEmpty(snippets)) return new Tuple<int, Color, int, string>(0, Color.Black, 0, "");
			Logging.Log(()=>"Starting counting snippets...");
			Stopwatch watch = null;
			if (MahouUI.LoggingEnabled) {
				watch = new Stopwatch();
				watch.Start();
			}
			// This regex is ~x8 slower than the way above. 
//			var matches = Regex.Matches(snippets, "(->)|(====>)|(<====)", RegexOptions.Compiled);
			var com = 0;
			var ci = 0;
			var cia = 0;
			var cic = 0;
			var cir = new bool[snippets.Length];
			var ciar = new bool[snippets.Length];
			var cicr = new bool[snippets.Length];
			bool in_exp = false, ci_st = false;
			var cil = -1;
			var l = 0;
			for (int k = 0; k < snippets.Length-1; k++) {
				// Do not try to store snippets[k] & snippets[k+n] to string variable, that will be significally slower.
				// with string.Concat() ~x15 slower, with string.Format() ~x45 slower.			
				var cml = KMHook.SnippetsLineCommented(snippets, k);
				if(cml.Item1) { 
					com++;
					k+= cml.Item2;
					continue;
				}
				if(!in_exp && !ci_st && cil == -1 && (snippets[k].Equals('-') && snippets[k+1].Equals('>'))) {
					ci_st = true;
					ci++;
					cil = l;
					cir[cil] = true;
				}
				if (k+4 < snippets.Length) {
					if(ci_st && !in_exp && snippets[k].Equals('=') && snippets[k+1].Equals('=') &&
					   snippets[k+2].Equals('=') && snippets[k+3].Equals('=') &&
					   snippets[k+4].Equals('>')) {
						cia++;
						ciar[cil] = true;
						in_exp = true;
						ci_st = false;
					} 
					if(in_exp && snippets[k].Equals('<') && snippets[k+1].Equals('=') &&
					   snippets[k+2].Equals('=') && snippets[k+3].Equals('=') &&
					   snippets[k+4].Equals('=')) {
						cic++;
						cicr[cil] = true;
						in_exp = false;
						cil = -1;
					}
				}
				if (snippets[k] == '\n') {
					l++;
				}
			}
			var err = new StringBuilder();
			Logging.Log(()=>"Snippets word count details: " + cic + ", " + cia + ", " + ci + "<com> " + com);
			for(int k = 0; k != cir.Length; k++) {
				if (cir[k] != ciar[k] || cir[k] != cicr[k] || ciar[k] != cicr[k]) {
					err.Append((k+1)).Append(" ");
				}
			}
			Debug.WriteLine("err " + err);
			var result = ci+cia+cic;
			if (MahouUI.LoggingEnabled) {
				watch.Stop();
				Logging.Log(()=>"Snippets with length ["+snippets.Length+"], snippets count ["+result/3+"], errors ["+(result % 3 != 0)+"], elapsed ["+watch.Elapsed.TotalMilliseconds+"] ms.");
			}
			Memory.Flush();
			if (result %3 == 0)
				return new Tuple<int, Color, int, string>(result/3, Color.Orange, com, "");
			return new Tuple<int, Color, int, string>(ci , Color.Red, com, err.ToString());
		}
		void TestLayout(string layout, int id) {
			if ((layout == Languages.English[Languages.Element.SwitchBetween] && MMain.Lang == Languages.Russian) ||
			    (layout == Languages.Russian[Languages.Element.SwitchBetween] && MMain.Lang == Languages.English)) {
				MMain.MyConfs.WriteSave("Layouts", "SpecificLayout" + id, MMain.Lang[Languages.Element.SwitchBetween]);
			}
		}
		/// <summary>
		/// Refreshes comboboxes items.
		/// </summary>
		void RefreshComboboxes() {
			cbb_AutostartType.SelectedIndex = AutoStartAsAdmin ? 1 : 0;
			MMain.locales = Locales.AllList();
			MMain.RefreshLCnMID();
			cbb_BackSpaceType.Items.Clear();
			cbb_BackSpaceType.Items.Add(MMain.Lang[Languages.Element.InputHistoryBackSpaceWriteType1]);
			cbb_BackSpaceType.Items.Add(MMain.Lang[Languages.Element.InputHistoryBackSpaceWriteType2]);
			cbb_TrayDislpayType.Items.Clear();
			cbb_TrayDislpayType.Items.Add(MMain.Lang[Languages.Element.JustIcon]);
			cbb_TrayDislpayType.Items.Add(MMain.Lang[Languages.Element.ContryFlags]);
			cbb_TrayDislpayType.Items.Add(MMain.Lang[Languages.Element.TextLayout]);
			cbb_TrMethod.Items.Clear();
			cbb_TrMethod.Items.Add(MMain.Lang[Languages.Element.Direct]);
			cbb_TrMethod.Items.Add(MMain.Lang[Languages.Element.WebScript]);
			cbb_TrMethod.Items.Add(MMain.Lang[Languages.Element.DirectV2]);
			if (TranslatePanel.useGS)
				cbb_TrMethod.SelectedIndex = 1;
			else if (TranslatePanel.useNA)
				cbb_TrMethod.SelectedIndex = 2;
			else
				cbb_TrMethod.SelectedIndex = 0;
			if (TrayFlags)
				cbb_TrayDislpayType.SelectedIndex = 1;
			else if (TrayText)
				cbb_TrayDislpayType.SelectedIndex = 2;
			else 
				cbb_TrayDislpayType.SelectedIndex = 0;
			InputHistoryBackSpaceWriteType = cbb_BackSpaceType.SelectedIndex = MMain.MyConfs.ReadInt("Functions", "WriteInputHistoryBackSpaceType");
			RefreshSpecificKeyOptions();
			cbb_Layout1.Items.Clear();
			cbb_Layout2.Items.Clear();
			cbb_Layout3.Items.Clear();
			cbb_Layout4.Items.Clear();
			cbb_MainLayout1.Items.Clear();
			cbb_MainLayout2.Items.Clear();
			cbb_Layout1.Items.Add(MMain.Lang[Languages.Element.SwitchBetween]);
			cbb_Layout2.Items.Add(MMain.Lang[Languages.Element.SwitchBetween]);
			cbb_Layout3.Items.Add(MMain.Lang[Languages.Element.SwitchBetween]);
			cbb_Layout4.Items.Add(MMain.Lang[Languages.Element.SwitchBetween]);
			SettingsControls.AddItems(cbb_Layout1, MMain.lcnmid.ToArray());
			SettingsControls.AddItems(cbb_Layout2, MMain.lcnmid.ToArray());
			SettingsControls.AddItems(cbb_Layout3, MMain.lcnmid.ToArray());
			SettingsControls.AddItems(cbb_Layout4, MMain.lcnmid.ToArray());
			SettingsControls.AddItems(cbb_MainLayout1, MMain.lcnmid.ToArray());
			SettingsControls.AddItems(cbb_MainLayout2, MMain.lcnmid.ToArray());
			cbb_SpecKeysType.SelectedIndex = MMain.MyConfs.ReadInt("Layouts", "SpecificKeysType");
			try {
				cbb_Language.SelectedIndex = cbb_Language.Items.IndexOf(MMain._language);
				EmulateLSType = MMain.MyConfs.Read("Layouts", "EmulateLayoutSwitchType");
				cbb_Layout1.SelectedIndex = cbb_Layout1.Items.IndexOf(Layout1);
				cbb_Layout2.SelectedIndex = cbb_Layout2.Items.IndexOf(Layout2);
				cbb_Layout3.SelectedIndex = cbb_Layout3.Items.IndexOf(Layout3);
				cbb_Layout4.SelectedIndex = cbb_Layout4.Items.IndexOf(Layout4);
				cbb_Key1.SelectedIndex = Key1;
				cbb_Key2.SelectedIndex = Key2;
				cbb_Key3.SelectedIndex = Key3;
				cbb_Key4.SelectedIndex = Key4;
				cbb_EmulateType.SelectedIndex = cbb_EmulateType.Items.IndexOf(EmulateLSType);
				SelectMainLayout(ref cbb_MainLayout1, MainLayout1);
				SelectMainLayout(ref cbb_MainLayout2, MainLayout2);
				if (cbb_MainLayout1.SelectedIndex == cbb_MainLayout2.SelectedIndex) { cbb_MainLayout2.SelectedIndex = 1; }
			} catch (Exception e){
//				MessageBox.Show(MMain.Msgs[9], MMain.Msgs[5], MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				RefreshComboboxes();
				cbb_MainLayout1.SelectedIndex = 0;
				cbb_MainLayout2.SelectedIndex = 1;
				Logging.Log(()=>"Locales indexes select failed, error message:\n" + e.Message +"\n"+e.StackTrace+"\n", 1);
			}
			Logging.Log(()=>"Locales for ALL comboboxes refreshed.");
		}
		void SelectMainLayout(ref WpfComboBox cbb, string lstr) {
			var a = -1;
			for (int i = 0; i != MMain.lcnmid.Count; i++) {
				var l = Locales.GetLocaleFromString(lstr).uId;
				var l2 = Locales.GetLocaleFromString(MMain.lcnmid[i]).uId;
				if (l == l2) { a = i; break; }
			}
			if (a == -1) { a = 0; }
			var name = cbb.Name;
			Logging.Log(()=>"Setting " + name + " selected index to " + a + " " + MMain.lcnmid[a]);
			cbb.SelectedIndex = a;
		}
		/// <summary>
		/// Toggles some controls enabled state based on some checkboxes checked state. 
		/// </summary>
		void ToggleDependentControlsEnabledState() {
			// Functions tab
			chk_CSLayoutSwitchingPlus.IsEnabled = chk_CSLayoutSwitching.IsOn;
//			chk_OneLayoutWholeWord.IsEnabled = !chk_CSLayoutSwitching.IsOn;
			if (chk_CSLayoutSwitching.IsOn && chk_OneLayoutWholeWord.IsOn)
				chk_CSLayoutSwitchingPlus.IsEnabled = false;
			SetSettingsWarning(chk_CSLayoutSwitching, !chk_OneLayoutWholeWord.IsOn);
			SetSettingsWarning(chk_CSLayoutSwitchingPlus, !chk_OneLayoutWholeWord.IsOn);
			lbl_TrayDislpayType.IsEnabled = cbb_TrayDislpayType.IsEnabled = chk_TrayIcon.IsOn;
			lnk_OpenHistory.IsEnabled = lbl_BackSpaceType.IsEnabled = cbb_BackSpaceType.IsEnabled = chk_WriteInputHistory.IsOn;
			lnk_OpenLogs.IsEnabled = chk_Logging.IsOn;
			// Sync tab
			chk_andPROXY.IsEnabled = chk_Mini.IsOn;
			chk_andPROXY2.IsEnabled = chk_rMini.IsOn;
			// Layouts tab
			lbl_SetsCount.IsEnabled = pan_KeySets.IsEnabled = btn_AddSet.IsEnabled = btn_SubSet.IsEnabled =
				lbl_KeysType.IsEnabled = cbb_SpecKeysType.IsEnabled = chk_SpecificLS.IsOn;
			cbb_MainLayout1.IsEnabled = cbb_MainLayout2.IsEnabled =
				lbl_LayoutNum1.IsEnabled = lbl_LayoutNum2.IsEnabled = chk_SwitchBetweenLayouts.IsOn;
			lbl_EmuType.IsEnabled = cbb_EmulateType.IsEnabled = chk_EmulateLS.IsOn;
			grb_Keys.IsEnabled = grb_Layouts.IsEnabled = chk_SpecificLS.IsOn;
//			if (chk_EmulateLS.IsOn) {
//				chk_SwitchBetweenLayouts.IsEnabled = chk_SwitchBetweenLayouts.IsOn = false;
//			} else { chk_SwitchBetweenLayouts.IsEnabled = true; }
			// Appearence tab
			chk_LangTTCaretOnChange.IsEnabled = chk_LangTooltipCaret.IsOn;
			lbl_LangTTBackgroundColor.IsEnabled = btn_LangTTBackgroundColor.IsEnabled =
				!chk_LangTTTransparentColor.IsOn;
			lbl_LangTTBackgroundColor.IsEnabled = btn_LangTTBackgroundColor.IsEnabled =
				chk_LangTTTransparentColor.IsEnabled = lbl_LangTTForegroundColor.IsEnabled = btn_LangTTForegroundColor.IsEnabled =
				btn_LangTTFont.IsEnabled = !chk_LangTTUseFlags.IsOn;
			if (!chk_LangTooltipMouse.IsOn)
				chk_MouseTTAlways.IsEnabled = chk_LangTTMouseOnChange.IsEnabled = false;
			else {
				chk_MouseTTAlways.IsEnabled = !chk_LangTTMouseOnChange.IsOn;
				chk_LangTTMouseOnChange.IsEnabled = !chk_MouseTTAlways.IsOn;
			}
			// Snippets tab
			lbl_NCR.IsEnabled = lbl_NCRCount.IsEnabled = pan_NoConvertRules.IsEnabled = btn_NCRAdd.IsEnabled = btn_NCR_Sub.IsEnabled = lbl_SnippetsCount.IsEnabled = lbl_SnippetExpandKey.IsEnabled = cbb_SnippetExpandKeys.IsEnabled = txt_Snippets.IsEnabled = chk_SnippetsSwitchToGuessLayout.IsEnabled = chk_SnippetsSpaceAfter.IsEnabled = lnk_SnipOpen.IsEnabled = chk_Snippets.IsOn;
			// Auto Switch tab
			chk_ASUsePaste.IsEnabled = lbl_AutoSwitchWordsCount.IsEnabled = btn_UpdateAutoSwitchDictionary.IsEnabled = txt_AutoSwitchDictionary.IsEnabled = chk_AutoSwitchSwitchToGuessLayout.IsEnabled = chk_AutoSwitchSpaceAfter.IsEnabled = chk_AutoSwitch.IsOn;
			// Persistent Layout tab
			chk_ChangeLayoutOnlyOnce.IsEnabled = chk_OnlyOnWindowChange.IsOn;
			persistentLayout1Programs.Editor.IsEnabled = chk_PersistentLayout1Active.IsOn;
			persistentLayout2Programs.Editor.IsEnabled = chk_PersistentLayout2Active.IsOn;
			if (chk_OnlyOnWindowChange.IsOn || !chk_PersistentLayout1Active.IsOn)
				lbl_PersistentLayout1Interval.IsEnabled = nud_PersistentLayout1Interval.IsEnabled = false;
			else
				lbl_PersistentLayout1Interval.IsEnabled = nud_PersistentLayout1Interval.IsEnabled = true;
			if (chk_OnlyOnWindowChange.IsOn || !chk_PersistentLayout2Active.IsOn)
				lbl_PersistentLayout2Interval.IsEnabled = nud_PersistentLayout2Interval.IsEnabled = false;
			else
				lbl_PersistentLayout2Interval.IsEnabled = nud_PersistentLayout2Interval.IsEnabled = true;
			// Language Panel tab
			grb_LPConfig.IsEnabled = chk_DisplayLangPanel.IsOn;
			btn_LPBorderColor.IsEnabled = !chk_LPAeroColor.IsOn;
			// Hotkeys tab
			chk_DoubleHotkey.IsEnabled = chk_WinInHotKey.IsEnabled = txt_Hotkey.IsEnabled = chk_HotKeyEnabled.IsOn;
			chk_DoubleHotkey.IsEnabled = chk_HotKeyEnabled.IsOn && lsb_Hotkeys.SelectedIndex != 13;
			// Timings tab
			nud_DelayAfterBackspaces.IsEnabled = chk_UseDelayAfterBackspaces.IsOn;
			nud_SelectedTextGetTriesCount.IsEnabled = chk_SelectedTextGetMoreTries.IsOn;
			lbl_ScrollLockRefreshRate.IsEnabled = nud_ScrollLockRefreshRate.IsEnabled = chk_HighlightScroll.IsOn;
			lbl_CapsLockRefreshRate.IsEnabled = nud_CapsLockRefreshRate.IsEnabled = chk_CapsLockDTimer.IsOn;
			lbl_FlagTrayRefreshRate.IsEnabled = nud_TrayFlagRefreshRate.IsEnabled = cbb_TrayDislpayType.SelectedIndex == 1;
			lbl_LangTTCaretRefreshRate.IsEnabled = nud_LangTTCaretRefreshRate.IsEnabled = chk_LangTooltipCaret.IsOn;
			lbl_LangTTMouseRefreshRate.IsEnabled = nud_LangTTMouseRefreshRate.IsEnabled = LDUseWindowsMessages || chk_LangTooltipMouse.IsOn;
			lbl_LangTTCaretRefreshRate.IsEnabled = !chk_LDMessages.IsOn;
			// Sounds tab
			txt_CustomSound.IsEnabled = btn_SelectSnd.IsEnabled = chk_UseCustomSnd.IsOn;
			txt_CustomSound2.IsEnabled = btn_SelectSnd2.IsEnabled = chk_UseCustomSnd2.IsOn;
			grb_Sound1.IsEnabled = grb_Sound2.IsEnabled = chk_EnableSnd.IsOn;
			chk_SndAutoSwitch.IsEnabled = !chk_SndAutoSwitch2.IsOn;
			chk_SndAutoSwitch2.IsEnabled = !chk_SndAutoSwitch.IsOn;
			if (chk_SndAutoSwitch.IsOn == chk_SndAutoSwitch2.IsOn) chk_SndAutoSwitch2.IsOn = false;
			chk_SndLast.IsEnabled = !chk_SndLast2.IsOn;
			chk_SndLast2.IsEnabled = !chk_SndLast.IsOn;
			if (chk_SndLast.IsOn == chk_SndLast2.IsOn) chk_SndLast2.IsOn = false;
			chk_SndSnippets.IsEnabled = !chk_SndSnippets2.IsOn;
			chk_SndSnippets2.IsEnabled = !chk_SndSnippets.IsOn;
			if (chk_SndSnippets.IsOn == chk_SndSnippets2.IsOn) chk_SndSnippets2.IsOn = false;
			chk_SndLayoutSwitch.IsEnabled = !chk_SndLayoutSwitch2.IsOn;
			chk_SndLayoutSwitch2.IsEnabled = !chk_SndLayoutSwitch.IsOn;
			if (chk_SndLayoutSwitch.IsOn == chk_SndLayoutSwitch2.IsOn) chk_SndLayoutSwitch2.IsOn = false;
			// Translation tab
			btn_TrBorderC.IsEnabled = !chk_TrUseAccent.IsOn;
			grb_TrConfs.IsEnabled = chk_TrEnable.IsOn;
			// Lang Panel tab
			chk_LPAeroColor.IsEnabled = btn_LPBorderColor.IsEnabled = !chk_LPDisableBorder.IsOn;
			btn_LPBack.IsEnabled = !chk_LPTransparentBG.IsOn;
		}
		/// <summary>
		/// Toggles visibility of main window.
		/// </summary>
		public void ToggleVisibility() {
			SetSettingsVisible(!SettingsVisible);
		}
		public void ToggleLangPanel() {
			if (_langPanel.Visible) {
				chk_DisplayLangPanel.IsOn = LangPanelDisplay = _langPanel.Visible = false;
				MMain.MyConfs.WriteSave("LangPanel", "Display", "false");
				langPanelRefresh.Stop();
			}
			else {
				chk_DisplayLangPanel.IsOn = LangPanelDisplay = _langPanel.Visible = true;
				MMain.MyConfs.WriteSave("LangPanel", "Display", "true");
				langPanelRefresh.Start();
			}
		}
		/// <summary>
		/// Restarts Mahou.
		/// </summary>
		public void Restart() {
			using (var current = Process.GetCurrentProcess())
			using (Process.Start(new ProcessStartInfo {
				FileName = Application.ExecutablePath,
				Arguments = Program.RestartAfter + " " + current.Id,
				WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
				UseShellExecute = false
			})) { }
			ExitProgram();
		}
		/// <summary>
		/// Refreshes all icon's images and tray icon visibility.
		/// </summary>
		public void RefreshAllIcons(bool force = false) {
			var fong = false;
			try {
				var p = Process.GetProcessesByName("explorer");
				if (explorer_pid != p[0].Id && explorer_pid != -1) {
					fong = true;
				}
//				Debug.WriteLine(p[0].Id + " " + force);
				explorer_pid = p[0].Id;
				explorer_not_found_tries = 0;
			} catch(Exception e) {
				fong = true;
				explorer_not_found_tries++;
			}
			if (explorer_not_found_tries > 5) {
				fong = false;
				if (explorer_not_found_tries < 15) {
					Logging.Log(()=>"explorer.exe process not found: "+explorer_not_found_tries +" times. Tray icon etc. unavailable.", 2);
				}
			}
			if (fong) {
				force = true;
				icon.trIcon.Visible = false;
				System.Threading.Thread.Sleep(1000);
				icon.trIcon.Visible = true;
			}
			bool symbolIgnore = ENABLED && HKSymIgn_tempEnabled && SymIgnEnabled;
			if (ENABLED && (TrayFlags || TrayText)) {
				ChangeTrayIconToFlag(force);
			} else {
				var image = symbolIgnore ? TrayIcon.SymbolIgnoreImage : TrayIcon.DefaultImage;
				if (icon.Image != image)
					icon.Image = image;
			}
			if (blueIcon != symbolIgnore) {
				blueIcon = symbolIgnore;
				Icon = symbolIgnore ? TrayIcon.SymbolIgnoreImage : TrayIcon.WindowImage;
			}
			if (TrayIconVisible && !icon.trIcon.Visible) {
				icon.Show();
			} else if(!TrayIconVisible && icon.trIcon.Visible) {
				icon.Hide();
			}
		}
		public static void IfDispose(ref Bitmap disposable) {
			if (disposable != null) disposable.Dispose();
			disposable = null;
		}
		public static void RefreshFLAG(bool force = false) {
			Debug.WriteLine("aLIVe");
			// No need for update when no display wrapper
			if (!TrayIconVisible && !LDCaretUseFlags_temp && !LDMouseUseFlags_temp && !LangPanelDisplay && !force) return;
			IfDispose(ref FLAG);
			if (!ENABLED) {
				Debug.WriteLine("NOT ENABLED");
				//FLAG = new Bitmap(Properties.Resources.MahouTrayHD.ToBitmap());
				return;
			}
			if (force) {
				IfDispose(ref FLAG);
				IfDispose(ref ITEXT);
			}
			Debug.WriteLine("STIlL");
			uint lcraw = 0;
			if (!UseJKL || KMHook.JKLERR)
				lcraw = Locales.GetCurrentLocale();
			else
				lcraw = MahouUI.currentLayout;
			var ol = false;
			int lcid = (int)(lcraw>>16);
			if (MMain.mahou != null) 
				ol = MahouUI.OneLayout;
			else 
				ol = MMain.MyConfs.ReadBool("Layouts", "OneLayout");
			if (ol)
				lcid = (int)(MahouUI.GlobalLayout>>16);
			if (lcid > 0) { 
				var flagname = "jp";
				CultureInfo clangname; 
				try {
					clangname = new CultureInfo(lcid);
				} catch {
					clangname = new CultureInfo((int)(lcraw&0xffff));
				}
				flagname = clangname.ThreeLetterISOLanguageName.Substring(0, 2).ToLower();
				var flagpth = Path.Combine(MahouUI.nPath, "Flags\\" + flagname + ".png");
				Debug.WriteLine("UpDATe?"+flagname+", "+(flagname != latestSwitch || (TrayText && ITEXT == null) || (TrayFlags && FLAG == null)));
				if (flagname != latestSwitch || (TrayText && ITEXT == null) || (TrayFlags && FLAG == null) || force) {
					Logging.Log(()=>"Changed flag to " + flagname + " lcid " + lcid);
					Debug.WriteLine("Changed flag to " + flagname + " lcid " + lcid);
					if (File.Exists(flagpth)) {
						FLAG = new Bitmap(Image.FromFile(flagpth));
					}
					else
						switch (flagname) {
							case "ru":
								FLAG = new Bitmap(Properties.Resources.ru);
								break;
							case "en":
								FLAG = new Bitmap(Properties.Resources.en);
								break;
							case "es":
								FLAG = new Bitmap(Properties.Resources.es);
								break;
							case "jp":
								FLAG = new Bitmap(Properties.Resources.jp);
								break;
							case "bu":
								FLAG = new Bitmap(Properties.Resources.bu);
								break;
							case "uk":
								FLAG = new Bitmap(Properties.Resources.uk);
								break;
							case "po":
								FLAG = new Bitmap(Properties.Resources.po);
								break;
							case "sw":
								FLAG = new Bitmap(Properties.Resources.sw);
								break;
							case "zh":
								FLAG = new Bitmap(Properties.Resources.zh);
								break;
							case "be":
								FLAG = new Bitmap(Properties.Resources.be);
								break;
							case "de":
								FLAG = new Bitmap(Properties.Resources.de);
								break;
							case "sp":
								FLAG = new Bitmap(Properties.Resources.sp);
								break;
							case "it":
								FLAG = new Bitmap(Properties.Resources.it);
								break;
							case "fr":
								FLAG = new Bitmap(Properties.Resources.fr);
								break;
							case "la":
								FLAG = new Bitmap(Properties.Resources.la);
								break;
							case "hy":
								FLAG = new Bitmap(Properties.Resources.hy);
								break;
							case "ka":
								FLAG = new Bitmap(Properties.Resources.ka);
								break;
							case "el":
								FLAG = new Bitmap(Properties.Resources.el);
								break;
							default:
								FLAG = new Bitmap(Properties.Resources.MahouTrayHD.ToBitmap());
								Logging.Log(()=>"Missing flag for language [" + flagname + " / " + lcid + "].", 2);
								break;
						}
					if (TrayText) {
						Debug.WriteLine("Drawing the text layout *icon* in tray.");
						var n2 = true;
						var t = char.ToUpper(flagname[0]) + flagname.Substring(1);
						var bg = LDCaretBack_temp;
						var fg = LDCaretFore_temp;
						var fn = LDCaretFont_temp;
						if (lcid == (MAIN_LAYOUT2>>16)) {
							bg = Layout2Back_temp;
							if (Layout2TransparentBack_temp) {
								bg = Color.Transparent;
							}
							fg = Layout2Fore_temp;
							fn = Layout2Font_temp;
							if (!String.IsNullOrEmpty(Layout2TText)) t = Layout2TText;
							n2 = false;	
						} else if (lcid == (MAIN_LAYOUT1>>16)) {
							bg = Layout1Back_temp;
							if (Layout1TransparentBack_temp) {
								bg = Color.Transparent;
							}
							fg = Layout1Fore_temp;
							fn = Layout1Font_temp;
							if (!String.IsNullOrEmpty(Layout1TText)) t = Layout1TText;
							n2 = false;	
			            }
						Debug.WriteLine("D" + n2);
						var b = new Bitmap(16, 16);
						var g = Graphics.FromImage(b);
						var sf = new StringFormat(){ LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center };
						var sb = new SolidBrush(fg);
						g.Clear(bg);
						g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SystemDefault;
						g.DrawString(t, fn, sb, new PointF(8, 8), sf);
						g.Dispose();
						sf.Dispose();
						sb.Dispose();
						IfDispose(ref ITEXT);
						ITEXT = new Bitmap(b);
						if (n2 && LDCaretUseFlags_temp) {
							IfDispose(ref ITEXT);
							ITEXT = new Bitmap(FLAG);
						}
						b.Dispose();
					}
					latestSwitch = flagname;
				}
			} else
				Logging.Log(()=>"Layout id was ["+lcid+"].", 2);
			if (FLAG != null) {
				if (FLAG.Size.Height != FLAG.Size.Width) {
					FLAG = CenterImage(FLAG, 16, 16);
				}
			}
		}
		/// <summary>
		/// Changes tray icon image to country flag based on current layout.
		/// </summary>
		void ChangeTrayIconToFlag(bool force = false) {
			try {
				uint lcid = 0;
				if (OneLayout)
					lcid = GlobalLayout;
				else if (!UseJKL || KMHook.JKLERR)
					lcid = Locales.GetCurrentLocale();
				else 
					lcid = MahouUI.currentLayout;
	//			Debug.WriteLine("refresh?"+ (lastTrayFlagLayout != lcid || force));
				if (lastTrayFlagLayout != lcid || force) {
					RefreshFLAG(force);
					var layout = TrayText && ITEXT != null ? ITEXT : FLAG;
					if (layout == null) {
						icon.Image = TrayIcon.DefaultImage;
					} else {
						using (var bitmap = new Bitmap(layout))
							icon.SetLayoutImage(bitmap);
					}
					lastTrayFlagLayout = lcid;
				}
			} catch(Exception e) {
				Logging.Log(()=>"[TrICON] > Can't change tray icon, error: " + e.Message + "\r\n" + e.StackTrace, 1);
			}
		}
		public static Bitmap CenterImage(Bitmap image, int maxWidth, int maxHeight) {
		    var ratioX = (double)maxWidth / image.Width;
		    var ratioY = (double)maxHeight / image.Height;
		    var ratio = Math.Min(ratioX, ratioY);
		    var newWidth = (int)(image.Width * ratio);
		    var newHeight = (int)(image.Height * ratio);
		    var newImage = new Bitmap(maxWidth, maxHeight);
		    using (var graphics = Graphics.FromImage(newImage)) {
		        int y = (maxHeight/2) - newHeight / 2;
		        int x = (maxWidth / 2) - newWidth / 2;
		        graphics.DrawImage(image, x, y, newWidth, newHeight);
		    }
		    return newImage;
		}
		/// <summary>
		/// Initializes UI language.
		/// </summary>
		public static void InitLanguage() {
			MMain._language = MMain.MyConfs.Read("Appearence", "Language");
			if (MMain._language == "English")
				MMain.Lang = Languages.English;
			else if (MMain._language == "Русский")
				MMain.Lang = Languages.Russian;
		}
		/// <summary>
		/// Initializes language tooltips.
		/// </summary>
		public void InitLangDisplays(bool destroyonly = false, bool lc = false) {
			if (mouseLangDisplay == null)
				mouseLangDisplay = new LangDisplay();
			if (caretLangDisplay == null)
				caretLangDisplay = new LangDisplay();
			if (destroyonly || !ENABLED) {
				mouseLangDisplay.Dispose();
				mouseLangDisplay = null;
				caretLangDisplay.Dispose();
				caretLangDisplay = null;
				return; 
			}
			if (LDForMouse) {
				mouseLangDisplay.mouseDisplay = true;
				mouseLangDisplay.DisplayFlag = LDMouseUseFlags_temp;
			} else if (lc) {
				mouseLangDisplay.Visible = false;
			}
			if (LDForCaret) {
				caretLangDisplay.caretDisplay = true;
				caretLangDisplay.DisplayFlag = LDCaretUseFlags_temp;
				if (mouseLangDisplay != null) {
					caretLangDisplay.AddOwnedForm(mouseLangDisplay); //Prevents flickering when tooltips are one on another
				}
				caretLangDisplay.Visible = true;
			} else if (lc) {
				caretLangDisplay.Visible = false;
			}
			if (LDUseWindowsMessages) {
				nud_LangTTMouseRefreshRate.Maximum = 100;
				nud_LangTTMouseRefreshRate.Minimum = 0;
				nud_LangTTMouseRefreshRate.Increment = 1;
				nud_LangTTMouseRefreshRate.Value = LD_MouseSkipMessagesCount;
				lbl_LangTTMouseRefreshRate.Text = MMain.Lang[Languages.Element.LD_MouseSkipMessages];
			} else {
				nud_LangTTMouseRefreshRate.Maximum = 2500;
				nud_LangTTMouseRefreshRate.Minimum = 1;
				nud_LangTTMouseRefreshRate.Increment = 25;
				nud_LangTTMouseRefreshRate.Value = MMain.MyConfs.ReadInt("Timings", "LangTooltipForMouseRefreshRate");
			}
		}
		void LastWindowChangeLayout() {
			if (KMHook.LastWindows.Count > 0) {
				KMHook.LastWindow lw = KMHook.LastWindows[KMHook.LastWindows.Count-1];
				if (lw.hwnd != IntPtr.Zero) {
					Logging.Log(()=>"[LastWindow]: " + lw.hwnd.ToString("X"));
					WinAPI.SetForegroundWindow(lw.hwnd);
					var limit = 10;
					while (limit > 0) {
						if (Locales.ActiveWindow() == lw.hwnd) break;
						System.Threading.Thread.Sleep(5);
						limit--;
					}
					Logging.Log(()=>"[LastWindow]: Found window: " + (limit == 10) + " limit: " + limit + " title: " + lw.title + " class: " + lw.cls);
				}
			}
			KMHook.ChangeLayout(true);
		}
		static Timer thmm;
		static bool thmmr, thmme, start_skip = true;
		/// <summary>
		/// Initializes tray icon.
		/// </summary>
		void InitializeTrayIcon() {
			if (icon == null) {
				icon = new TrayIcon(TrayIconVisible);
				icon.SetMenuTheme(new SettingsPalette(Hchk_DARK.IsOn));
				Disposed += (_, __) => icon.Dispose();
				icon.Exit += (_, __) => ExitProgram();
				icon.ShowHide += (_, __) => ToggleVisibility();
				icon.EnaDisable += (_, __) => ToggleMahou();
				icon.KeepAwakeToggled += (_, __) => ToggleSleepPrevention();
				icon.Restart += (_, __) => Restart();
				icon.ChangeLt += (_, __) => LastWindowChangeLayout();
				icon.SwBe.Checked = SwitchBetweenLayouts;
				icon.SwitchBL += (_, __) => {
					icon.SwBe.Checked = chk_SwitchBetweenLayouts.IsOn = SwitchBetweenLayouts = !SwitchBetweenLayouts;
					MMain.MyConfs.WriteSave("Layouts", "SwitchBetweenLayouts", SwitchBetweenLayouts.ToString());
				};
				icon.TTMouse += (_, __) => {
					icon.TTOM.Checked = chk_LangTooltipMouse.IsOn = LDForMouse = !LDForMouse;
					MMain.MyConfs.WriteSave("Appearence", "DisplayLangTooltipForMouse", LDForMouse.ToString());
					InitLangDisplays();
					if (!LDUseWindowsMessages) ToggleTimers();
				};
				icon.TTCaret += (_, __) => {
					icon.TTOC.Checked = chk_LangTooltipCaret.IsOn = LDForCaret = !LDForCaret;
					MMain.MyConfs.WriteSave("Appearence", "DisplayLangTooltipForCaret", LDForCaret.ToString());
					InitLangDisplays();
					if (!LDUseWindowsMessages) ToggleTimers();
				};
				icon.EnableSound += (_, __) => {
					icon.EnSo.Checked = chk_EnableSnd.IsOn = SoundEnabled = !SoundEnabled;
					MMain.MyConfs.WriteSave("Sounds", "Enabled", SoundEnabled.ToString());
				};
				icon.ConvertClip += (_, __) => {
					var t = KMHook.ConvertText(KMHook.GetClipboard(2));
					KMHook.RestoreClipBoard(t);
				};
				icon.TransliClip += (_, __) => {
					var t = KMHook.TransliterateText(KMHook.GetClipboard(2));
					KMHook.RestoreClipBoard(t);
				};
			}
			icon.TTOM.Checked = LDForMouse;
			icon.TTOC.Checked = LDForCaret;
			icon.EnSo.Checked = SoundEnabled;
			icon.MLBActReset();
			if (Hchk_LMBTrayLayoutChange.IsOn) {
					if (Hchk_LMBTrayLayoutChangeDC.IsOn) {
						var cc = 0; bool tx = false; Timer t = null;
						icon.MLBAct += (_, __) => {
							cc++;
							Debug.WriteLine("CC" + cc);
							if (cc > 1) {
								ToggleVisibility();
								cc = 0;
								if (t != null) {
									t.Stop();
									t.Dispose();
									tx = false;
								}
							}
							else if (!tx) {
								tx = true;
								t = new Timer(); bool fign = false;
								t.Tick += (x, xx) => { 
									if (!fign) { fign = true; return; }
									if (cc == 1) { LastWindowChangeLayout(); }
									cc = 0; 
									t.Stop(); t.Dispose(); tx = false; };
								t.Interval = SystemInformation.DoubleClickTime;
								t.Start();
							}
						};
					} else
						icon.MLBAct += (_, __) => LastWindowChangeLayout();
				} else if (Hchk_LMBTrayToggleEnabled.IsOn)
					icon.MLBAct += (_, __) => ToggleMahou();
				else
					icon.MLBAct += (_, __) => ToggleVisibility();
			try { ProfileFiles.ImportMenu(nPath); }
			catch (IOException e) { Logging.Log(() => e.Message, 1); }
			catch (UnauthorizedAccessException e) { Logging.Log(() => e.Message, 1); }
			var mm = ProfileFiles.ReadMenuPath(nPath);
			if (File.Exists(mm)) {
				MahouMM = true;
				makemenu(File.ReadAllText(mm));
			} else MahouMM = false;
			if (MahouMM && TrayHoverMahouMM > 0) {
				var now_p = new Point(7777,7777);
				if (thmm == null) {
					thmm = new Timer();
					thmm.Interval = TrayHoverMahouMM;
					thmm.Tick += (_, __) => {
						Debug.WriteLine("Tick tick tick");
						thmm.Stop(); // doesn't work..
						thmmr = false;  // either
						if (now_p.Equals(Cursor.Position) && !icon.trIcon.ContextMenuStrip.Visible && !now_p.Equals(new Point(7777,7777))) {
							Debug.WriteLine("You haven't moved from: " +now_p.X+"/"+now_p.Y+ " for "+TrayHoverMahouMM+"ms.");
							ShowMahouMMMenuUnderMouse();
							thmme = true; // prevents timer tick to go on and on
							var t = new Timer(){Interval = 60}; // reset after 60ms
							t.Tick += (z,zz) => { thmme = false; };
							t.Start();
						}
						now_p = new Point(7777,7777);
					};
					icon.trIcon.MouseMove += (_, __) => {
						if (thmme) { return; }
						if (start_skip) { start_skip = false; return; }
						Debug.WriteLine("MOMO:"+Cursor.Position.X);
						now_p = Cursor.Position;
						if (thmmr) {
							thmmr = false;
							thmm.Stop();
						}
						if (!thmmr) { 
							thmm.Start();
							thmmr = true;
						} 
					};
					icon.trIcon.MouseClick += (_, __) => {
						Debug.WriteLine("CLI");
						thmm.Stop(); thmmr = false;
					};
				} else {
					thmm.Start();
					thmmr = true;
				}
			} else {
				if (thmm != null) {
					thmm.Stop();
					thmmr = false;
				}
			}
		}
		/// <summary>
		/// Initializes list boxes.
		/// </summary>
		void InitializeListBoxes() {
			lsb_Hotkeys.SelectedIndex = 0;
			lsb_LangTTAppearenceForList.SelectedIndex = 0;
		}
		void InitializeLangPanel() {
			if (_langPanel == null)
				_langPanel = new LangPanel();
			int x = -7, y = -7;
			try { 
				var getXY = new Regex(@"(X|Y)(\d+)");
				var xy = MMain.MyConfs.Read("LangPanel", "Position");
				var _xy = getXY.Matches(xy);
				Logging.Log(()=>"XY: " + _xy[0].Groups[2].Value + " / " + _xy[1].Groups[2].Value);
				x = Convert.ToInt32(_xy[0].Groups[2].Value);
				y = Convert.ToInt32(_xy[1].Groups[2].Value);
			} catch (Exception e) { Logging.Log(()=>"Erro during latest x/y position get, details:\r\n" + e.Message + "\r\n" + e.StackTrace, 1); }
			_langPanel.Location = new Point(x, y);
			_langPanel.UpdateApperence(LangPanelBackColor, LangPanelForeColor, LangPanelTransparency, LangPanelFont);
			if (LangPanelDisplay && ENABLED) {
				_langPanel.ShowInactiveTopmost();
				langPanelRefresh.Start();
			}
		}
		/// <summary>
		/// Initializes all hotkeys.
		/// </summary>
		public void InitializeHotkeys() {
			Mainhk = new Hotkey(Mainhk_tempEnabled, (uint)Mainhk_tempKey,
			                    Hotkey.GetMods(Mainhk_tempMods), (int)Hotkey.HKID.ToggleVisibility, Mainhk_tempDouble);
			HKCLast = new Hotkey(HKCLast_tempEnabled, (uint)HKCLast_tempKey, 
				Hotkey.GetMods(HKCLast_tempMods), (int)Hotkey.HKID.ConvertLastWord, HKCLast_tempDouble);			
			HKCSelection = new Hotkey(HKCSelection_tempEnabled, (uint)HKCSelection_tempKey, 
				Hotkey.GetMods(HKCSelection_tempMods), (int)Hotkey.HKID.ConvertSelection, HKCSelection_tempDouble);			
			HKCLine = new Hotkey(HKCLine_tempEnabled, (uint)HKCLine_tempKey, 
				Hotkey.GetMods(HKCLine_tempMods), (int)Hotkey.HKID.ConvertLastLine, HKCLine_tempDouble);			
			HKSymIgn = new Hotkey(HKSymIgn_tempEnabled, (uint)HKSymIgn_tempKey, 
				Hotkey.GetMods(HKSymIgn_tempMods), (int)Hotkey.HKID.ToggleSymbolIgnoreMode, HKSymIgn_tempDouble);			
			HKConMorWor = new Hotkey(HKConMorWor_tempEnabled, (uint)HKConMorWor_tempKey, 
				Hotkey.GetMods(HKConMorWor_tempMods), (int)Hotkey.HKID.ConvertMultipleWords, HKConMorWor_tempDouble);			
			HKTitleCase = new Hotkey(HKTitleCase_tempEnabled, (uint)HKTitleCase_tempKey, 
				Hotkey.GetMods(HKTitleCase_tempMods), (int)Hotkey.HKID.ToTitleSelection, HKTitleCase_tempDouble);			
			HKRandomCase = new Hotkey(HKRandomCase_tempEnabled, (uint)HKRandomCase_tempKey, 
				Hotkey.GetMods(HKRandomCase_tempMods), (int)Hotkey.HKID.ToRandomSelection, HKRandomCase_tempDouble);			
			HKSwapCase = new Hotkey(HKSwapCase_tempEnabled, (uint)HKSwapCase_tempKey,
				Hotkey.GetMods(HKSwapCase_tempMods), (int)Hotkey.HKID.ToSwapSelection, HKSwapCase_tempDouble);			
			HKUpperCase = new Hotkey(HKToUpper_tempEnabled, (uint)HKToUpper_tempKey,
				Hotkey.GetMods(HKToUpper_tempMods), (int)Hotkey.HKID.ToUpperSelection, HKToUpper_tempDouble);		
			HKLowerCase = new Hotkey(HKToLower_tempEnabled, (uint)HKToLower_tempKey,
				Hotkey.GetMods(HKToLower_tempMods), (int)Hotkey.HKID.ToLowerSelection, HKToLower_tempDouble);		
			HKTransliteration = new Hotkey(HKTransliteration_tempEnabled, (uint)HKTransliteration_tempKey, 
				Hotkey.GetMods(HKTransliteration_tempMods), (int)Hotkey.HKID.TransliterateSelection, HKTransliteration_tempDouble);
			ExitHk = new Hotkey(ExitHk_tempEnabled, (uint)ExitHk_tempKey, 
			    Hotkey.GetMods(ExitHk_tempMods), (int)Hotkey.HKID.Exit, ExitHk_tempDouble);
			HKRestart = new Hotkey(HKRestart_tempEnabled, (uint)HKRestart_tempKey, 
			    Hotkey.GetMods(HKRestart_tempMods), (int)Hotkey.HKID.Restart, false);
			HKToggleLP = new Hotkey(HKToggleLangPanel_tempEnabled, (uint)HKToggleLangPanel_tempKey, 
			    Hotkey.GetMods(HKToggleLangPanel_tempMods), (int)Hotkey.HKID.ToggleLangPanel, HKToggleLangPanel_tempDouble);
			HKShowST = new Hotkey(HKShowSelectionTranslate_tempEnabled, (uint)HKShowSelectionTranslate_tempKey, 
			    Hotkey.GetMods(HKShowSelectionTranslate_tempMods), (int)Hotkey.HKID.ShowSelectionTranslation, HKShowSelectionTranslate_tempDouble);
			HKToggleMahou = new Hotkey(HKToggleMahou_tempEnabled, (uint)HKToggleMahou_tempKey, 
			    Hotkey.GetMods(HKToggleMahou_tempMods), (int)Hotkey.HKID.ToggleMahou, HKToggleMahou_tempDouble);
			HKCycleCase = new Hotkey(HKCycleCase_tempEnabled, (uint)HKCycleCase_tempKey, 
			    Hotkey.GetMods(HKCycleCase_tempMods), (int)Hotkey.HKID.CycleCase, HKCycleCase_tempDouble);
			HKSelCustConv = new Hotkey(HKSelCustConv_tempEnabled, (uint)HKSelCustConv_tempKey, 
			    Hotkey.GetMods(HKSelCustConv_tempMods), (int)Hotkey.HKID.CustomConversion, HKSelCustConv_tempDouble);
			HKShCMenuUM = new Hotkey(HKShCMenuUM_tempEnabled, (uint)HKShCMenuUM_tempKey, 
			    Hotkey.GetMods(HKShCMenuUM_tempMods), (int)Hotkey.HKID.ShowCMenuUnderMouse, HKShCMenuUM_tempDouble);
			Logging.Log(()=>"Hotkeys initialized.");
		}
		public bool HasHotkey(Hotkey thishk) {
			if (thishk == Mainhk || 
				thishk == HKCLast ||
				thishk == HKCSelection ||
				thishk == HKCLine ||
				thishk == HKSymIgn ||
				thishk == HKConMorWor ||
				thishk == HKTitleCase ||
				thishk == HKRandomCase ||
				thishk == HKSwapCase ||		
				thishk == HKUpperCase ||	
				thishk == HKLowerCase ||	
				thishk == HKTransliteration ||
				thishk == ExitHk ||
				thishk == HKRestart ||
				thishk == HKToggleLP ||
				thishk == HKShowST)
				return true;
			foreach (Hotkey hk in SpecificSwitchHotkeys) {
				if (thishk == hk)
					return true;
				
			}
			return false;
		}
		void WrongColorLog(string color, string err = "") {
			Logging.Log(()=>"["+color+"]is not color, it is skipped." + (!string.IsNullOrEmpty(err) ? ("\r\nError: " + err) : ""), 2);
		}
		void WrongFontLog(string font, string err = "") {
			Logging.Log(()=>"["+font+"]is not font, or its missing from system, it is skipped." + (!string.IsNullOrEmpty(err) ? ("\r\nError: " + err) : ""), 2);
		}
		/// <summary>
		/// Initializes timers.
		/// </summary>
		void InitializeTimers() {
			#region Reset Timers
			crtCheck.Stop();
			ICheck.Stop();
			ScrlCheck.Stop();
			res.Stop();
			resC.Stop();
			capsCheck.Stop();
			flagsCheck.Stop();
			persistentLayout1Check.Stop();
			persistentLayout2Check.Stop();
			langPanelRefresh.Stop();
			ICheck = new Timer();
			crtCheck = new Timer();
			ScrlCheck = new Timer();
			res = new Timer();
			resC = new Timer();
			capsCheck = new Timer();
			flagsCheck = new Timer();
			persistentLayout1Check = new Timer();
			persistentLayout2Check = new Timer();
			langPanelRefresh = new Timer();
			KMHook.doublekey = new Timer();
			#endregion
			crtCheck.Interval = MMain.MyConfs.ReadInt("Timings", "LangTooltipForCaretRefreshRate");
			crtCheck.Tick += (_, __) => UpdateCaredLD();
			ICheck.Interval = MMain.MyConfs.ReadInt("Timings", "LangTooltipForMouseRefreshRate");
			ICheck.Tick += (_, __) => UpdateMouseLD();
			res.Interval = (ICheck.Interval + crtCheck.Interval) * 2;
			resC.Interval = (ICheck.Interval + crtCheck.Interval) * 2;
			res.Tick += (_, __) => {
				onepass = true;
				mouseLangDisplay.HideWnd();
				if (LDUseWindowsMessages)
					UpdateMouseLD();
				res.Stop();
			};
			resC.Tick += (_, __) => {
				onepassC = true;
				caretLangDisplay.HideWnd();
				if (LDUseWindowsMessages)
					UpdateCaredLD();
				resC.Stop();
			};
			ScrlCheck.Interval = MMain.MyConfs.ReadInt("Timings", "ScrollLockStateRefreshRate");
			ScrlCheck.Tick += (_, __) => {
				if (ScrollTip && !KMHook.alt) {
					KMHook.DoSelf(() => {
		              	var l = currentLayout;
		              	if (!UseJKL || KMHook.JKLERR)
		              		l = Locales.GetCurrentLocale();
						if (l == MahouUI.MAIN_LAYOUT1) {
							if (!Control.IsKeyLocked(Keys.Scroll)) { // Turn on 
								KMHook.KeybdEvent(Keys.Scroll, 0);
								KMHook.KeybdEvent(Keys.Scroll, 2);
							}
						} else {
							if (Control.IsKeyLocked(Keys.Scroll)) {
								KMHook.KeybdEvent(Keys.Scroll, 0);
								KMHook.KeybdEvent(Keys.Scroll, 2);
							}
						}
	                }, "scroll_check_timer");
				}
			};
			capsCheck.Tick += (_, __) => KMHook.DoSelf(() => {
				if (Control.IsKeyLocked(Keys.CapsLock)) {
					KMHook.KeybdEvent(Keys.CapsLock, 0);
					KMHook.KeybdEvent(Keys.CapsLock, 2);
				}
			}, "caps_check_timer");
			capsCheck.Interval = MMain.MyConfs.ReadInt("Timings", "CapsLockDisableRefreshRate");
			KMHook.doublekey.Tick += (_, __) => {
				if (hklOK)
					hklOK = false;
				if (hksOK)
					hksOK = false;
				if (hklineOK)
					hklineOK = false;
				if (hkSIOK)
					hkSIOK = false;
				if (hkShWndOK)
					hkShWndOK = false;
				if (hkExitOK)
					hkExitOK = false;
				if (hkcwdsOK)
					hkcwdsOK = false;
				if (hksTRCOK)
					hksTRCOK = false;
				if (hksTrslOK)
					hksTrslOK = false;
				if (hksTTCOK)
					hksTTCOK = false;
				if (hksTSCOK)
					hksTSCOK = false;
				if (hkUcOK)
					hkUcOK = false;
				if (hklcOK)
					hklcOK = false;
				if (hkccOK)
					hkccOK = false;
				if (hkShowTSOK)
					hkShowTSOK = false;
				if (hkToggleMahouOK)
					hkToggleMahouOK = false;
				KMHook.doublekey.Stop();
			};
			flagsCheck.Interval = MMain.MyConfs.ReadInt("Timings", "FlagsInTrayRefreshRate");
			flagsCheck.Tick += (_,__) => RefreshAllIcons();			
			titlebar = RectangleToScreen(ClientRectangle).Top - Top;
			tmr.Interval = 3000;
			persistentLayout1Check.Interval = MMain.MyConfs.ReadInt("PersistentLayout", "Layout1CheckInterval");
			persistentLayout2Check.Interval = MMain.MyConfs.ReadInt("PersistentLayout", "Layout2CheckInterval");
			persistentLayout1Check.Tick += (_, __) => PersistentLayoutCheck(PersistentLayout1Processes, MAIN_LAYOUT1);
			persistentLayout2Check.Tick += (_, __) => PersistentLayoutCheck(PersistentLayout2Processes, MAIN_LAYOUT2);
			langPanelRefresh.Interval = LangPanelRefreshRate;
			langPanelRefresh.Tick += (_, __) => {
				uint loc = 0;
				try {
					if (!OneLayout)
						loc = currentLayout == 0 ? Locales.GetCurrentLocale() : currentLayout;
					else
						loc = GlobalLayout;
					if (loc > 0 && loc != lastLayoutLangPanel || langPanelRefreshAfrerApply) {
						if (langPanelRefreshAfrerApply) langPanelRefreshAfrerApply = false;
						RefreshFLAG();
						_langPanel.ChangeLayout(FLAG, MMain.locales[Array.FindIndex(MMain.locales, l => l.uId == loc)].Lang);
						lastLayoutLangPanel = loc;
					}
				} catch (Exception e) { Logging.Log(()=>"Error in LangPanel Refresh, loc: "+loc+ ",  details:\r\n" + e.Message + "\r\n" + e.StackTrace); }
			};
			InitLangDisplays(false, true);
			ToggleTimers();
		}
		public void UpdateMouseLD() {
			if (mouseLangDisplay == null) {
				Logging.Log(()=>"mouseLangDisplay was null when trying to update it.", 2);
				InitLangDisplays();
				return;
			}
			if (LDForMouseOnChange) {
				var cLuid = Locales.GetCurrentLocale();
				if (UseJKL && !KMHook.JKLERR)
					cLuid = currentLayout;
				if (onepass) {
					latestL = cLuid;
					onepass = false;
				}
				if (latestL != cLuid) {
					latestL = cLuid;
					mouseLangDisplay.ShowInactiveTopmost();
					res.Start();
				} 
			} else {
				if ((ICheckings.IsICursor() || MouseTTAlways) && !mouseLangDisplay.Empty) {
					mouseLangDisplay.ShowInactiveTopmost();
					mouseLangDisplay.Visible = true;
				} else
					mouseLangDisplay.HideWnd();
			}
			if (mouseLangDisplay.Visible) {
				mouseLangDisplay.Location = new Point(Cursor.Position.X + LDMouseX_Pos_temp, Cursor.Position.Y + LDMouseY_Pos_temp);
				mouseLangDisplay.RefreshLang();
			}
		}
		public void UpdateCaredLD() {
			if (caretLangDisplay == null) {
				Logging.Log(()=>"caretLangDisplay was null when trying to update it.", 2);
				InitLangDisplays();
				return;
			}
			if (KMHook.IsProgramExcluded(ExcludedFeatures.CaretIndicator)) {
				caretLangDisplay.HideWnd();
				return;
			}
			var crtOnly = new Point(0,0);
			var curCrtPos = CaretPos.GetCaretPointToScreen(out crtOnly);
			uint cLuid = 0;
			var notTwo = false;
			if (LDForCaretOnChange || DiffAppearenceForLayouts) {
				cLuid = Locales.GetCurrentLocale();
				if (UseJKL && !KMHook.JKLERR)
					cLuid = currentLayout;
			}
			if (caretLangDisplay == null) return;
			if (LDForCaretOnChange && cLuid != 0) {
				if (onepassC) {
//					Debug.WriteLine("OPC!" + cLuid);
					latestCL = cLuid;
					onepassC = false;
				}
//				Debug.WriteLine("L"+latestCL+", CL"+cLuid);
				if (latestCL != cLuid) {
					latestCL = cLuid;
					caretLangDisplay.ShowInactiveTopmost();
					resC.Start();
				}
			} else {
				if (/*KMHook.ff_chr_wheeled ||*/ caretLangDisplay.Empty ||
				    (crtOnly.X >= 77777 && crtOnly.Y >= 77777)) // 77777x77777 is null/none point
					caretLangDisplay.HideWnd();
				else
					caretLangDisplay.ShowInactiveTopmost();
			}
			if (caretLangDisplay.Visible) {
				var LDC_np = new Point(0,0);
				if (DiffAppearenceForLayouts && cLuid != 0) {
					if (cLuid == MahouUI.MAIN_LAYOUT1) {
						LDC_np = new Point(curCrtPos.X + Layout1X_Pos_temp, 
						                                      curCrtPos.Y + Layout1Y_Pos_temp);
					} else if (cLuid == MahouUI.MAIN_LAYOUT2) {
						LDC_np = new Point(curCrtPos.X + Layout2X_Pos_temp, 
						                                      curCrtPos.Y + Layout2Y_Pos_temp);
					} else notTwo = true;
				} else notTwo = true;
				if (notTwo)
					LDC_np = new Point(curCrtPos.X + LDCaretX_Pos_temp, 
					                                      curCrtPos.Y + LDCaretY_Pos_temp);
				caretLangDisplay.RefreshLang();
				if (LDC_lp != LDC_np) 
					caretLangDisplay.Location = LDC_np;
				LDC_lp = LDC_np;
			}
		}
		public void UpdateLDs() {
			if (!ENABLED) return;
//			if (LDUseWindowsMessages) {
				if (LDForCaret)
					UpdateCaredLD();
				if (LDForMouse)
					UpdateMouseLD();
//			}
		}
		public void PersistentLayoutCheck(string ProcessNames, uint Layout, string ProcName = "") {
			try {
				var actProcName = "";
				var plh = PERSISTENT_LAYOUT1_HWNDs;
				var nplh = NOT_PERSISTENT_LAYOUT1_HWNDs;
				if (Layout == MAIN_LAYOUT2) {
					plh = PERSISTENT_LAYOUT2_HWNDs;
					nplh = NOT_PERSISTENT_LAYOUT2_HWNDs;
				}
				var hwnd = WinAPI.GetForegroundWindow();
				if (nplh.Contains(hwnd)) {
					Logging.Log(()=>"Already known hwnd which shouldn't have persistent layout.");
					return;
			    }
				if (!plh.Contains(hwnd)) {
					if (!String.IsNullOrEmpty(ProcName))
						actProcName = ProcName;
					else 
						actProcName = Locales.ActiveWindowProcess().ProcessName;
					actProcName = actProcName.ToLower().Replace(" ", "_") + ".exe";
					Logging.Log(()=>"Checking active window's process name: ["+actProcName+"] with processes: ["+ProcessNames+"], for layout: ["+Layout+"].");
					if (ProcessNames.ToLower().Replace(Environment.NewLine, " ").Contains(actProcName)) {
						SetPersistentLayout(Layout);
						plh.Add(hwnd);
					} else {
						nplh.Add(hwnd);
					}
				} else {
					Logging.Log(()=>"Already known hwnd which needs to have persistent layout, setting layout " + Layout);
					SetPersistentLayout(Layout);
				}
			} catch(Exception e) { Logging.Log(()=>"Exception in Persistent layout("+Layout+") check, error messages & stack:\r\n"+e.Message+"+\r\n"+e.StackTrace, 1); }
		}
		void SetPersistentLayout(uint layout) {
			uint CurrentLayout = currentLayout;
			if (!UseJKL || KMHook.JKLERR)
				CurrentLayout = Locales.GetCurrentLocale();
			Logging.Log(()=>"Checking current layout: ["+CurrentLayout+"] with selected persistent layout: ["+layout+"].");
			if (CurrentLayout != layout) {
				KMHook.ChangeToLayout(Locales.ActiveWindow(), layout);
				Logging.Log(()=>"Layout was different, changing to: ["+layout+"].");
			}
		}
		/// <summary>
		/// Toggles timers state.
		/// </summary>
		public void ToggleTimers() {
			if (!Configs.fine || !ENABLED) return;
			if (!LDUseWindowsMessages) {
				if (LDForMouse)
					ICheck.Start();
				else
					ICheck.Dispose();
				if (LDForCaret)
					crtCheck.Start();
				else
					crtCheck.Dispose();
			}
			if (MMain.MyConfs.ReadBool("Functions", "ScrollTip"))
				ScrlCheck.Start();
			else
				ScrlCheck.Dispose();
			if (MMain.MyConfs.ReadBool("Functions", "CapsLockTimer"))
				capsCheck.Start();
			else
				capsCheck.Dispose();
			if ((MMain.MyConfs.ReadBool("Functions", "TrayFlags") || MMain.MyConfs.ReadBool("Functions", "TrayText")) && TrayIconVisible)
				flagsCheck.Start();
			else
				flagsCheck.Dispose();
			if (!PersistentLayoutOnWindowChange) {
				if (PersistentLayoutForLayout1)
					persistentLayout1Check.Start();
				else
					persistentLayout1Check.Dispose();
				if (PersistentLayoutForLayout2)
					persistentLayout2Check.Start();
				else
					persistentLayout2Check.Dispose();
			}
			if (LangPanelDisplay && !langPanelRefresh.Enabled)
				langPanelRefresh.Start();
			else
				langPanelRefresh.Dispose();
		}
		void AutoStartTask(bool deleteonly = false) {
			var xml = @"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo>
    <Description>Starts Text Switcher with the highest available privileges.</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
    </LogonTrigger>
    <BootTrigger>
      <Enabled>true</Enabled>
    </BootTrigger>
  </Triggers>
  <Principals>
    <Principal id=""Author"">
      <UserId>" + Environment.UserDomainName + "\\" + Environment.UserName + @"</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>true</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <IdleSettings>
      <StopOnIdleEnd>true</StopOnIdleEnd>
      <RestartOnIdle>false</RestartOnIdle>
    </IdleSettings>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <WakeToRun>false</WakeToRun>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Actions Context=""Author"">
    <Exec>
      <Command>" + "\"" + Assembly.GetExecutingAssembly().Location + "\"" + @"</Command>
    </Exec>
  </Actions>
</Task>";
			var xml_path = Path.Combine(Path.GetTempPath(), "TextSwitcherStartup.xml");
			File.WriteAllText(xml_path, xml);
			var pif = new ProcessStartInfo { 
				FileName = "schtasks.exe",
				WindowStyle = ProcessWindowStyle.Hidden,
				Arguments = "/delete /TN TextSwitcherStartup /f",
				CreateNoWindow = true,
				Verb = "runas"
			};
			Process.Start(pif).WaitForExit();
			if (!deleteonly) {
				pif.Arguments = "/create /xml \"" + xml_path + "\" /TN TextSwitcherStartup";
				Process.Start(pif).WaitForExit();
			}
			File.Delete(xml_path);
		}
		static Assembly _NAudio;
		public static void SoundPlay(bool second = false) {
			if (SoundEnabled) {
				byte[] snd = second ? Properties.Resources.snd2 : Properties.Resources.snd;
				bool ucs = second ? UseCustomSound2 : UseCustomSound;
				string csf = second ? CustomSound2 : CustomSound;
				if (csf.StartsWith(".\\", StringComparison.InvariantCulture)) csf.Replace(".\\", AppDomain.CurrentDomain.BaseDirectory);
				if (csf.IndexOf('\\') == -1) csf = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, csf);
				if (ucs) { if (File.Exists(csf)) { snd = File.ReadAllBytes(csf); } }
				var audio = new MemoryStream(snd);
				if (miniaudio.Play(snd)) return;
				var NAudio = Path.Combine(nPath, "NAudio.dll");
				if (!File.Exists(NAudio)) NAudio = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "NAudio.dll");
				if (!File.Exists(NAudio)) NAudio = Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "libs"), "NAudio.dll");
				if (File.Exists(NAudio)) {
					if (_NAudio == null)
						_NAudio = Assembly.Load(File.ReadAllBytes(NAudio));
					Logging.Log(()=>"[Sound] Using: [" + NAudio + "] [" + _NAudio.FullName + "] to play audio...");
					Type readerType = _NAudio.GetType("NAudio.Wave.WaveFileReader");
					Type waveOutType = _NAudio.GetType("NAudio.Wave.WaveOutEvent");
					object reader = Activator.CreateInstance(readerType,
											new object[] { audio });
					object waveOut = Activator.CreateInstance(waveOutType);
					MethodInfo initMethod = waveOutType.GetMethod("Init", new[]
											{ _NAudio.GetType("NAudio.Wave.IWaveProvider") });
					EventInfo stoppedEvent = waveOutType.GetEvent("PlaybackStopped");
					Type handlerType = stoppedEvent.EventHandlerType;
					Action<object, object> cleanupAction = (s, e) => {
						Debug.WriteLine("Cleanup!");
					    var m = waveOutType.GetMethod("Dispose"); if (m != null) m.Invoke(waveOut, null);
					    var k = readerType.GetMethod("Dispose"); if (k != null) k.Invoke(reader, null);
					    audio.Dispose();
					};
					Delegate dynamicHandler = Delegate.CreateDelegate(handlerType, cleanupAction.Target, cleanupAction.Method);
					stoppedEvent.AddEventHandler(waveOut, dynamicHandler);
					initMethod.Invoke(waveOut, new[] { reader });
					MethodInfo playMethod = waveOutType.GetMethod("Play");
					playMethod.Invoke(waveOut, null);
					audio.Dispose();
				} else {
					try {
						Logging.Log(()=>"[Sound] Using: [System.Media.Soundplayer] to play audio...");
						Threads.Run(() => {
							using(var sp = new System.Media.SoundPlayer(audio)) {
								sp.PlaySync();
								audio.Dispose();
							}
                        });
					} catch (Exception e) {
						Logging.Log(()=>"[Sound] Error during SoundPlayer playback: "+e.Message + "\n" + e.StackTrace, 1);
						// Most likely won't be able to play non-PCM WAV on windows 7 through mciSS
						snd = second ? Properties.Resources.snd2pcm16 : Properties.Resources.sndpcm16;
						var fn = "TextSwitcher-sound" + GetRandomString(4) +".wav";
						var tff = Path.Combine(Path.GetTempPath(), fn);
						var tf = tff;
						if (!File.Exists(csf)) {
							File.WriteAllBytes(tf, snd);
						} else tf = csf;
						Logging.Log(()=>"[Sound] Using: [mciSendString] to play the file: [" + tf + "]");
						Threads.Run(() => {
							WinAPI.mciSendString("play \"" + tf + "\" wait", null, 0, 0);
							WinAPI.mciSendString("close \"" + tf + "\"", null, 0, 0);
							if (File.Exists(tff)) File.Delete(tff);
						});
						audio.Dispose();
					}
				}
			}
		}
		public string SelectGetWavFile() {
			bool supportMoreFormats = File.Exists(miniaudio.DllPath());
			var chooser = new Microsoft.Win32.OpenFileDialog {
				DefaultExt = ".wav",
				Filter = supportMoreFormats ? "Audio Files|*.wav;*.mp3;*.flac" : "Wave sound|*.wav"
			};
			return chooser.ShowDialog(settingsWindow) == true ? chooser.FileName : "";
		}
		/// <summary>
		/// Creates startup shortcut/task v3.0+v2.0.
		/// </summary>
		void CreateAutoStart() {
			if (AutoStartAsAdmin) {
				AutoStartRemove(true);
				AutoStartTask();
//				if (AutoStartExist(false))
//					AutoStartRemove(false);
				Logging.Log(()=>"Startup task created.");
			} else {
				AutoStartRemove(false);
				var exelocation = Assembly.GetExecutingAssembly().Location;
	 			var shortcutLocation = Path.Combine(
	 				                       Environment.GetFolderPath(Environment.SpecialFolder.Startup),
					"Text Switcher.lnk");
	 			if (File.Exists(shortcutLocation))
	 				return;
	 			Type t = Type.GetTypeFromCLSID(new Guid("72C24DD5-D70A-438B-8A42-98424B88AFB8")); //Windows Script Host Shell Object
	 			dynamic shell = Activator.CreateInstance(t);
	 			try {
	 				var lnk = shell.CreateShortcut(shortcutLocation);
	 				try {
	 					lnk.TargetPath = exelocation;
	 					lnk.WorkingDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
	 					lnk.IconLocation = exelocation + ", 0";
					lnk.Description = Program.ProductName;
	 					lnk.Save();
	 				} finally {
	 					Marshal.FinalReleaseComObject(lnk);
	 				}
				} finally {
					Marshal.FinalReleaseComObject(shell);
	 			}
//				if (AutoStartExist(true))
//					AutoStartRemove(true);
				Logging.Log(()=>"Startup shortcut created.");
			}
		}
		bool AutoStartExist(bool admin) {
			if (MMain.IsDevelopment) return false;
			if (admin) {
				var pif = new Process {
					StartInfo = new ProcessStartInfo {
						FileName = "cmd.exe",
						Arguments = "/c schtasks.exe /query /TN TextSwitcherStartup >NUL 2>&1 && echo Y",
						RedirectStandardOutput = true,
						CreateNoWindow = true,
						UseShellExecute = false
					}
				};
				pif.Start();
				while (!pif.StandardOutput.EndOfStream) {
					var l = pif.StandardOutput.ReadLine();
					if (l.Contains("Y")) {
						Debug.WriteLine("Task exist!");
						pif.StartInfo.Arguments = "/c schtasks.exe /query /TN TextSwitcherStartup /fo LIST /v";
						pif.Start();
						Debug.WriteLine("Checking task path...");
						while (!pif.StandardOutput.EndOfStream) {
							l = pif.StandardOutput.ReadLine();
							if (l.Contains(Assembly.GetExecutingAssembly().Location)) {
								Debug.WriteLine("Task path OK! in: " + l);
								pif.Dispose();
								return true;
							}
						}
					}
				}
				Debug.WriteLine("Task path wrong!");
				pif.Dispose();
				return false;
			}
			var lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Text Switcher.lnk");
			bool actual = false;
			if (File.Exists(lnk)) {
 				Type t = Type.GetTypeFromCLSID(new Guid("72C24DD5-D70A-438B-8A42-98424B88AFB8")); //Windows Script Host Shell Object
	 			dynamic shell = Activator.CreateInstance(t);
	 			try {
	 				var slnk = shell.CreateShortcut(lnk);
	 				try {
	 					if (slnk.TargetPath == Assembly.GetExecutingAssembly().Location)
	 						actual = true;
	 				} finally {
	 					Marshal.FinalReleaseComObject(slnk);
	 				}
				} finally {
					Marshal.FinalReleaseComObject(shell);
	 			}
			}
			Debug.WriteLine("Actual: " + actual);
			return actual;
		}
		/// <summary>
		/// Remove startup with Windows.
		/// </summary>
		void AutoStartRemove(bool admin) {
			if (admin) {
				AutoStartTask(true);
				Logging.Log(()=>"Startup task removed.");
			} else {
				if (File.Exists(Path.Combine(
					    Environment.GetFolderPath(Environment.SpecialFolder.Startup),
					    "Text Switcher.lnk"))) {
					File.Delete(Path.Combine(
						Environment.GetFolderPath(Environment.SpecialFolder.Startup),
						"Text Switcher.lnk"));
				}
				Logging.Log(()=>"Startup shortcut removed.");
			}
		}
		void PreExit(bool hideicon = true) {
			if (UseJKL && !KMHook.JKLERR)
				jklXHidServ.Destroy();
			if (hideicon) {
				keepAwake.Stop();
				icon.Hide();
			}
			LLHook.UnSet();
			UnregisterHotkeys();
			WinAPI.UnregisterHotKey(Handle, 774);
			MMain.rif.RegisterRawInputDevices(IntPtr.Zero, WinAPI.RawInputDeviceFlags.Remove);
			if (tmr != null) { tmr.Stop(); tmr.Dispose(); }
			if (res != null) { res.Stop(); res.Dispose(); }
			if (resC != null) { resC.Stop(); resC.Dispose(); }
			if (stimer != null) { stimer.Stop(); stimer.Dispose(); }
			if (ICheck != null) { ICheck.Stop(); ICheck.Dispose(); }
			if (crtCheck != null) { crtCheck.Stop(); crtCheck.Dispose(); }
			if (ScrlCheck != null) { ScrlCheck.Stop(); ScrlCheck.Dispose(); }
			if (capsCheck != null) { capsCheck.Stop(); capsCheck.Dispose(); }
			if (flagsCheck != null) { flagsCheck.Stop(); flagsCheck.Dispose(); }
			if (langPanelRefresh != null) { langPanelRefresh.Stop(); langPanelRefresh.Dispose(); }
			if (persistentLayout1Check != null) { persistentLayout1Check.Stop(); persistentLayout1Check.Dispose(); }
			if (persistentLayout2Check != null) { persistentLayout2Check.Stop(); persistentLayout2Check.Dispose(); }
			NCS_destroy();
		}
		/// <summary>Exits Mahou.</summary>
		public void ExitProgram() {
			Logging.Log(()=>"Exit by user demand.");
			ENABLED = false;
			try { PreExit(); }
			finally { Application.ExitThread(); }
		}
		/// <summary>
		/// Registers keys 1->9 & 0 on keyboard as hotkey to be used as word count selector for Convert Multiple Words Count.
		/// </summary>
		void PrepareConvertMoreWords() {
			for (int i = 0; i <= 9; i++) {
//				Debug.WriteLine("Registering +"+(Keys)(((int)Keys.D0)+i) + " i " +(i+100));
				WinAPI.RegisterHotKey(Handle, 100+i, WinAPI.MOD_NO_REPEAT, ((int)Keys.D0)+i);
			}
			KMHook.waitfornum = true;
		}
		/// <summary>
		/// Unregisters keys 1->9 & 0 on keyboard that were used for Convert Multiple Words Count function.
		/// </summary>
		public void FlushConvertMoreWords() {
			for (int i = 100; i <= 109; i++) {
//				Debug.WriteLine("Unregistering +"+i);
				WinAPI.UnregisterHotKey(Handle, i);
			}
			KMHook.waitfornum = false;
		}
		/// <summary>
		/// Unregisters Mahou hotkeys.
		/// </summary>
		/// <param name="noglobal">Keeps *global hotkeys*(the one's that goes after TransliterateSelection in HKID enum) alive if true.</param>
		public void UnregisterHotkeys(int noglobal = 0) {
			foreach (int id in Enum.GetValues(typeof(Hotkey.HKID))) {
				if (noglobal == 1 && (id > (int)Hotkey.HKID.TransliterateSelection)) break;
				if (noglobal == 2 && (id > (int)Hotkey.HKID.ShowSelectionTranslation)) break;
				WinAPI.UnregisterHotKey(Handle, id);
			}
			SpecificSwitchHotkeys.Clear();
			HKBlockAlt.Clear();
			for (int id = 201; id <= 300; id++)
				WinAPI.UnregisterHotKey(Handle, id);
		}

		static bool IsProgramHotkeyExcluded(int id, ExcludedFeatures exclusions) {
			if (id >= (int)Hotkey.HKID.ConvertLastWord && id <= (int)Hotkey.HKID.ConvertLastLine)
				return (exclusions & ExcludedFeatures.Conversion) != 0;
			if (id >= 201 && id <= 299)
				return (exclusions & ExcludedFeatures.LayoutKeys) != 0;
			return (exclusions & ExcludedFeatures.Hotkeys) != 0 &&
				((id >= (int)Hotkey.HKID.ConvertMultipleWords && id <= (int)Hotkey.HKID.ShowCMenuUnderMouse) ||
				 (id >= 100 && id <= 109));
		}
		public void _regHK(IntPtr h, int id, uint mod, int key) {
			int rk = key;
			if (LLHook.redefines.len > 0) {
				for (int i = 0; i != LLHook.redefines.len; i++) {
					if (key == (int)LLHook.redefines[i].k) {
						rk = (int)LLHook.redefines[i].v;
					}
				}
			}
			if (RemapCapslockAsF18) {
				if (key == (int)Keys.Capital) {
					rk = (int)Keys.F18;
				}
//				Debug.WriteLine("WCHI " + key + " rk:" +rk);
			}
			var mm = Hotkey.GetMods((int)(mod&0xfff));
//			if (mm == "Control") {
//				rk = (int)Keys.LControlKey;
//			}
//			if (mm == "Alt") {
//				rk = (int)Keys.LMenu;
//			}
//			if (mm == "Win") {
//				rk = (int)Keys.LWin;
//			}
//			if (mm == "Shift") {
//				rk = (int)Keys.LShiftKey;
//			}
			var ok = WinAPI.RegisterHotKey(h, id,mod, rk);
			Logging.Log(()=>"Registering: " + (Keys)rk + ", mod: " + mm + " ok: " + ok);
		}
		public void RegisterHotkeys(IntPtr hwnd = default(IntPtr)) {
			if (capturingSnippetExpansion) return;
			var exclusions = ENABLED ? KMHook.GetProgramExclusions(hwnd) : ExcludedFeatures.None;
			Action<int, uint, int> register = (id, mods, key) => {
				WinAPI.UnregisterHotKey(Handle, id);
				if (!IsProgramHotkeyExcluded(id, exclusions))
					_regHK(Handle, id, mods, key);
			};
			if (HKToggleMahou_tempEnabled) {
				int id = (int)Hotkey.HKID.ToggleMahou;
				WinAPI.UnregisterHotKey(Handle, id);
				if (!IsProgramHotkeyExcluded(id, exclusions))
					WinAPI.RegisterHotKey(Handle, id,
						WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKToggleMahou_tempMods), HKToggleMahou_tempKey);
			}
			if (ENABLED) {
				if (!String.IsNullOrEmpty(tas)) {
					try {
						var tasq = tas.Split('|');
						var mods = Hotkey.GetMods(tasq[0]);
						var kk = (int)KMHook.strparsekey(tasq[1])[0];
						Debug.WriteLine("TT: Mod" + mods + " " + kk);
						_regHK(Handle, 774, WinAPI.MOD_NO_REPEAT + mods, kk);
					} catch(Exception e) {
						Logging.Log(()=>"Error syntax: modifiers|keycode/key toggle AutoSwitch hotkey:" +e.Message);
					}
				}
				if (HKCLast_tempEnabled)
					register((int)Hotkey.HKID.ConvertLastWord,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKCLast_tempMods), HKCLast_tempKey);
				if (HKCSelection_tempEnabled)
					register((int)Hotkey.HKID.ConvertSelection,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKCSelection_tempMods), HKCSelection_tempKey);
				if (HKCLine_tempEnabled)
					register((int)Hotkey.HKID.ConvertLastLine,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKCLine_tempMods), HKCLine_tempKey);
				if (HKConMorWor_tempEnabled)
					register((int)Hotkey.HKID.ConvertMultipleWords,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKConMorWor_tempMods), HKConMorWor_tempKey);
				if (HKTitleCase_tempEnabled)
					register((int)Hotkey.HKID.ToTitleSelection,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKTitleCase_tempMods), HKTitleCase_tempKey);
				if (HKSwapCase_tempEnabled)
					register((int)Hotkey.HKID.ToSwapSelection,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKSwapCase_tempMods), HKSwapCase_tempKey);
				if (HKToUpper_tempEnabled)
					register((int)Hotkey.HKID.ToUpperSelection,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKToUpper_tempMods), HKToUpper_tempKey);
				if (HKToLower_tempEnabled)
					register((int)Hotkey.HKID.ToLowerSelection,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKToLower_tempMods), HKToLower_tempKey);
				if (HKRandomCase_tempEnabled)
					register((int)Hotkey.HKID.ToRandomSelection,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKRandomCase_tempMods), HKRandomCase_tempKey);
				if (HKTransliteration_tempEnabled)
					register((int)Hotkey.HKID.TransliterateSelection,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKTransliteration_tempMods), HKTransliteration_tempKey);
				if (HKSymIgn_tempEnabled)
					register((int)Hotkey.HKID.ToggleSymbolIgnoreMode,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKSymIgn_tempMods), HKSymIgn_tempKey);
				if (Mainhk_tempEnabled)
					register((int)Hotkey.HKID.ToggleVisibility,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(Mainhk_tempMods), Mainhk_tempKey);
				if (ExitHk_tempEnabled) 
					register((int)Hotkey.HKID.Exit,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(ExitHk_tempMods), ExitHk_tempKey);
				if (HKRestart_tempEnabled)
					register((int)Hotkey.HKID.Restart,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKRestart_tempMods), HKRestart_tempKey);
				if (HKToggleLangPanel_tempEnabled)
					register((int)Hotkey.HKID.ToggleLangPanel,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKToggleLangPanel_tempMods), HKToggleLangPanel_tempKey);
				if (HKShowSelectionTranslate_tempEnabled)
					register((int)Hotkey.HKID.ShowSelectionTranslation,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKShowSelectionTranslate_tempMods), HKShowSelectionTranslate_tempKey);
				if (HKCycleCase_tempEnabled)
					register((int)Hotkey.HKID.CycleCase,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKCycleCase_tempMods), HKCycleCase_tempKey);
				if (HKSelCustConv_tempEnabled)
					register((int)Hotkey.HKID.CustomConversion,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKSelCustConv_tempMods),HKSelCustConv_tempKey);
				if (HKShCMenuUM_tempEnabled)
					register((int)Hotkey.HKID.ShowCMenuUnderMouse,
					                      WinAPI.MOD_NO_REPEAT + Hotkey.GetMods(HKShCMenuUM_tempMods),HKShCMenuUM_tempKey);
				foreach (var hotkey in SpecificSwitchHotkeys)
					WinAPI.UnregisterHotKey(Handle, hotkey.ID);
				SpecificSwitchHotkeys.Clear();
				HKBlockAlt.Clear();
				if (!ChangeLayouByKey || (exclusions & ExcludedFeatures.LayoutKeys) != 0)
					return;
				for (int i = 1; i <= activeSpecificKeys.Count; i++) {
					var assignment = activeSpecificKeys[i - 1];
					if (assignment.Key != 0) {
						var key = assignment.Key;
						var mods = Hotkey.GetMods(assignment.Modifiers);
						if (key == (int)Keys.CapsLock && RemapCapslockAsF18)
							key = (int)Keys.F18;
						if ((key == (int)Keys.LControlKey || key == (int)Keys.RControlKey || key == (int)Keys.ControlKey ||
							key == (int)Keys.LShiftKey || key == (int)Keys.ShiftKey || key == (int)Keys.RShiftKey) &&
							Hotkey.ContainsModifier((int)mods, (int) WinAPI.MOD_ALT)) {
							HKBlockAlt.Add(200+i);
							Debug.WriteLine("hiHI: "+(200+i));
						}
						Debug.WriteLine("Key:" +key);
						var hk = new Hotkey(true, (uint)key, mods, 200+i);
						SpecificSwitchHotkeys.Add(hk);
						WinAPI.RegisterHotKey(Handle, 200+i, mods, key);
					}
				}
			}
		}
		/// <summary>
		/// Converts some special keys to readable string.
		/// </summary>
		/// <param name="k">Key to be converted.</param>
		/// <param name="oninit">On initialize.</param>
		/// <returns>string</returns>
		public string Remake(Keys k, bool oninit = false, bool Double = false) {
			if (Double || oninit) {
				switch (k) {
					case Keys.ShiftKey:
						return "Shift";
					case Keys.Menu:
						return "Alt";
					case Keys.ControlKey:
						return "Control";
				}
			}
			switch (k) {
				case Keys.Cancel:
					return k.ToString().Replace("Cancel", "Pause");
				case Keys.Scroll:
					return k.ToString().Replace("Cancel", "Scroll");
				case Keys.ShiftKey:
				case Keys.Menu:
				case Keys.ControlKey:
				case Keys.LWin:
				case Keys.RWin:
					return "";
				case Keys.D0:
				case Keys.D1:
				case Keys.D2:
				case Keys.D3:
				case Keys.D4:
				case Keys.D5:
				case Keys.D6:
				case Keys.D7:
				case Keys.D8:
				case Keys.D9:
					return k.ToString().Replace("D", "");
				case Keys.Capital:
					return "Caps Lock";
				default:
					return k.ToString();
			}
		}
		/// <summary>
		/// Converts hotkey data to readable representation.
		/// </summary>
		/// <param name="modifiers"></param>
		/// <param name="key"></param>
		/// <param name="oninit"></param>
		/// <param name="Double"></param>
		/// <returns>string</returns>
		public string HotkeyReadable(string modifiers, Keys key, bool oninit = false, bool Double = false, bool log = true) {
			var k = Remake((Keys)key, true, Double);
			var m = modifiers.Replace(",", "");
			if (!string.IsNullOrEmpty(k)) m = m.Replace(k, "");
			var r = OemReadable(m + " " + k);
			var t = Regex.Replace(r, // Win + or + None + or + from start or end 
			    @"Win\s?\+?\s?|\s?\+?\s?None\s?\+?\s?|^[ +]+|\s?\+\s?$", "", RegexOptions.Multiline);
			t = t.Replace("+", "");
			t = Regex.Replace(t, @"\s+", " ", RegexOptions.Multiline);
			t = t.Replace("Caps Lock", "CapsLock");
			t = t.Replace(" ", " + ");
			if (log) Logging.Log(()=>"Readable hotkey: " + t + " raw: " +modifiers + " " + key);
			return t;
		}
		/// <summary>
		/// Converts Oem Keys string to readable string.
		/// </summary>
		/// <param name="inpt">String with oem keys.</param>
		/// <returns>string</returns>
		public string OemReadable(string inpt) {
			return inpt
                  .Replace("Oemtilde", "`")
                  .Replace("OemMinus", "-")
                  .Replace("Oemplus", "+")
                  .Replace("OemBackslash", "\\")
                  .Replace("Oem5", "\\")
                  .Replace("OemOpenBrackets", "{")
                  .Replace("OemCloseBrackets", "}")
                  .Replace("Oem6", "}")
                  .Replace("OemSemicolon", ";")
                  .Replace("Oem1", ";")
                  .Replace("OemQuotes", "\"")
                  .Replace("Oem7", "\"")
                  .Replace("OemPeriod", ".")
                  .Replace("Oemcomma", ",")
                  .Replace("OemQuestion", "/");
		}
		/// <summary>
		/// Calls UpdateLangDisplayControls() which updates lang display controls based on selected [layout appearence]. 
		/// </summary>
		void UpdateLangDisplayControlsSwitch() {
			if (lsb_LangTTAppearenceForList.SelectedIndex < 4) {
				if (lsb_LangTTAppearenceForList.SelectedIndex > 1)
					txt_LangTTText.IsEnabled = lbl_LangTTText.IsEnabled = false;
				else
					txt_LangTTText.IsEnabled = lbl_LangTTText.IsEnabled = true;
				chk_LangTTTransparentColor.IsEnabled = btn_LangTTFont.IsEnabled = btn_LangTTForegroundColor.IsEnabled =
					btn_LangTTBackgroundColor.IsEnabled = lbl_LangTTBackgroundColor.IsEnabled = lbl_LangTTForegroundColor.IsEnabled = true;
				grb_LangTTSize.Header = MMain.Lang[Languages.Element.LDSize];
				lbl_LangTTWidth.Text = MMain.Lang[Languages.Element.LDWidth];
				lbl_LangTTHeight.Text = MMain.Lang[Languages.Element.LDHeight];
			} else {
				chk_LangTTTransparentColor.IsEnabled = btn_LangTTFont.IsEnabled = btn_LangTTForegroundColor.IsEnabled =
					btn_LangTTBackgroundColor.IsEnabled = lbl_LangTTBackgroundColor.IsEnabled = lbl_LangTTForegroundColor.IsEnabled = false;
				grb_LangTTSize.Header =  MMain.Lang[Languages.Element.LDPosition];
				lbl_LangTTWidth.Text =  MMain.Lang[Languages.Element.MCDSTopIndent];
				lbl_LangTTHeight.Text =  MMain.Lang[Languages.Element.MCDSBottomIndent];
			}
			lbl_LangTTWidth.Text += ":";
			lbl_LangTTHeight.Text += ":";
			switch (lsb_LangTTAppearenceForList.SelectedIndex) {
				case 0:
					UpdateLangDisplayControls(Layout1Fore_temp, Layout1Back_temp, Layout1TransparentBack_temp,
					                          Layout1Font_temp, Layout1X_Pos_temp, Layout1Y_Pos_temp, Layout1Width_temp,
					                          Layout1Height_temp, Layout1TText);
					chk_LangTTUpperArrow.Visibility = chk_LangTTUseFlags.Visibility = WpfVisibility.Collapsed;
					lbl_LangTTText.Visibility = txt_LangTTText.Visibility = WpfVisibility.Visible;
					break;
				case 1:
					UpdateLangDisplayControls(Layout2Fore_temp, Layout2Back_temp, Layout2TransparentBack_temp,
					                          Layout2Font_temp, Layout2X_Pos_temp, Layout2Y_Pos_temp, Layout2Width_temp,
					                          Layout2Height_temp, Layout2TText);
					chk_LangTTUpperArrow.Visibility = chk_LangTTUseFlags.Visibility = WpfVisibility.Collapsed;
					lbl_LangTTText.Visibility = txt_LangTTText.Visibility = WpfVisibility.Visible;
					break;
				case 2:
					UpdateLangDisplayControls(LDMouseFore_temp, LDMouseBack_temp, LDMouseTransparentBack_temp,
					                          LDMouseFont_temp, LDMouseX_Pos_temp, LDMouseY_Pos_temp, LDMouseWidth_temp,
					                          LDMouseHeight_temp, "", LDMouseUseFlags_temp, mouseLTUpperArrow);
					chk_LangTTUpperArrow.Visibility = chk_LangTTUseFlags.Visibility = WpfVisibility.Visible;
					lbl_LangTTText.Visibility = txt_LangTTText.Visibility = WpfVisibility.Collapsed;
					break;
				case 3:
					UpdateLangDisplayControls(LDCaretFore_temp, LDCaretBack_temp, LDCaretTransparentBack_temp,
					                          LDCaretFont_temp, LDCaretX_Pos_temp, LDCaretY_Pos_temp, LDCaretWidth_temp,
					                          LDCaretHeight_temp, "", LDCaretUseFlags_temp, caretLTUpperArrow);
					chk_LangTTUpperArrow.Visibility = chk_LangTTUseFlags.Visibility = WpfVisibility.Visible;
					lbl_LangTTText.Visibility = txt_LangTTText.Visibility = WpfVisibility.Collapsed;
					break;
				case 4:
					UpdateLangDisplayControls(LDCaretFore_temp, LDCaretBack_temp, LDCaretTransparentBack_temp,
					                          LDCaretFont_temp, MCDS_Xpos_temp, MCDS_Ypos_temp, MCDS_TopIndent_temp,
					                          MCDS_BottomIndent_temp);
					chk_LangTTUpperArrow.Visibility = chk_LangTTUseFlags.Visibility = WpfVisibility.Collapsed;
					lbl_LangTTText.Visibility = txt_LangTTText.Visibility = WpfVisibility.Collapsed;
					break;
			}
		}
		/// <summary>
		/// Updates lang display controls.
		/// </summary>
		/// <param name="FGcolor">Foreground color.</param>
		/// <param name="BGColor">Background color.</param>
		/// <param name="TransparentBG">Transparent background color.</param>
		/// <param name="font">Font.</param>
		/// <param name="posX">Position x.</param>
		/// <param name="posY">Position y.</param>
		/// <param name="width">Width.</param>
		/// <param name="height">Height.</param>
		void UpdateLangDisplayControls(Color FGcolor, Color BGColor, bool TransparentBG, Font font,
		                               int posX, int posY, int width, int height, string TTText = "", bool UseFlags = false, bool arrow = false) {
			btn_LangTTForegroundColor.SwatchColor = FGcolor;
			btn_LangTTBackgroundColor.SwatchColor = BGColor;
			chk_LangTTTransparentColor.IsOn = TransparentBG;
			btn_LangTTFont.PreviewFont = font;
			nud_LangTTPositionX.Value = posX;
			nud_LangTTPositionY.Value = posY;
			nud_LangTTWidth.Value = width;
			nud_LangTTHeight.Value = height;
			txt_LangTTText.Text = TTText;
			chk_LangTTUseFlags.IsOn = UseFlags;
			chk_LangTTUpperArrow.IsOn = arrow;
		}
		/// <summary>
		/// Updates Lang Display temporary variables based on selected [layout appearence]. 
		/// </summary>
		void UpdateLangDisplayTemps() {
			switch (lsb_LangTTAppearenceForList.SelectedIndex) {
				case 0:
					Layout1Fore_temp = btn_LangTTForegroundColor.SwatchColor;
					Layout1Back_temp = btn_LangTTBackgroundColor.SwatchColor;
					Layout1Font_temp = btn_LangTTFont.PreviewFont;
					Layout1X_Pos_temp = (int)nud_LangTTPositionX.Value;
					Layout1Y_Pos_temp = (int)nud_LangTTPositionY.Value;
					Layout1Width_temp = (int)nud_LangTTWidth.Value;
					Layout1Height_temp = (int)nud_LangTTHeight.Value;
					Layout1TransparentBack_temp = chk_LangTTTransparentColor.IsOn;
					Layout1TText = txt_LangTTText.Text;
					break;
				case 1:
					Layout2Fore_temp = btn_LangTTForegroundColor.SwatchColor;
					Layout2Back_temp = btn_LangTTBackgroundColor.SwatchColor;
					Layout2Font_temp = btn_LangTTFont.PreviewFont;
					Layout2X_Pos_temp = (int)nud_LangTTPositionX.Value;
					Layout2Y_Pos_temp = (int)nud_LangTTPositionY.Value;
					Layout2Width_temp = (int)nud_LangTTWidth.Value;
					Layout2Height_temp = (int)nud_LangTTHeight.Value;
					Layout2TransparentBack_temp = chk_LangTTTransparentColor.IsOn;
					Layout2TText = txt_LangTTText.Text;
					break;
				case 2:
					LDMouseFore_temp = btn_LangTTForegroundColor.SwatchColor;
					LDMouseBack_temp = btn_LangTTBackgroundColor.SwatchColor;
					LDMouseFont_temp = btn_LangTTFont.PreviewFont;
					LDMouseX_Pos_temp = (int)nud_LangTTPositionX.Value;
					LDMouseY_Pos_temp = (int)nud_LangTTPositionY.Value;
					LDMouseWidth_temp = (int)nud_LangTTWidth.Value;
					LDMouseHeight_temp = (int)nud_LangTTHeight.Value;
					LDMouseUseFlags_temp = chk_LangTTUseFlags.IsOn;
					mouseLTUpperArrow = chk_LangTTUpperArrow.IsOn;
					LDMouseTransparentBack_temp = chk_LangTTTransparentColor.IsOn;
					break;
				case 3:
					LDCaretFore_temp = btn_LangTTForegroundColor.SwatchColor;
					LDCaretBack_temp = btn_LangTTBackgroundColor.SwatchColor;
					LDCaretFont_temp = btn_LangTTFont.PreviewFont;
					LDCaretX_Pos_temp = (int)nud_LangTTPositionX.Value;
					LDCaretY_Pos_temp = (int)nud_LangTTPositionY.Value;
					LDCaretWidth_temp = (int)nud_LangTTWidth.Value;
					LDCaretHeight_temp = (int)nud_LangTTHeight.Value;
					LDCaretUseFlags_temp = chk_LangTTUseFlags.IsOn;
					caretLTUpperArrow = chk_LangTTUpperArrow.IsOn;
					LDCaretTransparentBack_temp = chk_LangTTTransparentColor.IsOn;
					break;
				case 4:
					MCDS_Xpos_temp = (int)nud_LangTTPositionX.Value;
					MCDS_Ypos_temp = (int)nud_LangTTPositionY.Value;
					MCDS_TopIndent_temp = (int)nud_LangTTWidth.Value;
					MCDS_BottomIndent_temp = (int)nud_LangTTHeight.Value;
					break;
			}
		}
		/// <summary>
		/// Calls UpdateHotkeyControls() which updates hotkey controls based on selected [layout appearence]. 
		/// </summary>
		void UpdateHotkeyControlsSwitch() {
			chk_DoubleHotkey.IsEnabled = chk_HotKeyEnabled.IsOn && lsb_Hotkeys.SelectedIndex != 13;
			ReadHotkey(lsb_Hotkeys.SelectedIndex, UpdateHotkeyControls);
		}
		void ReadHotkey(int index, Action<bool, bool, string, int> read) {
			switch(index) {
				case 0:
					read(Mainhk_tempEnabled, Mainhk_tempDouble, Mainhk_tempMods, Mainhk_tempKey);
					break;
				case 1:
					read(HKCLast_tempEnabled, HKCLast_tempDouble, HKCLast_tempMods, HKCLast_tempKey);
					break;
				case 2:
					read(HKCSelection_tempEnabled, HKCSelection_tempDouble, HKCSelection_tempMods, HKCSelection_tempKey);
					break;
				case 3:
					read(HKCLine_tempEnabled, HKCLine_tempDouble, HKCLine_tempMods, HKCLine_tempKey);
					break;
				case 4:
					read(HKConMorWor_tempEnabled, HKConMorWor_tempDouble, HKConMorWor_tempMods, HKConMorWor_tempKey);
					break;
				case 5:
					read(HKSymIgn_tempEnabled, HKSymIgn_tempDouble, HKSymIgn_tempMods, HKSymIgn_tempKey);
					break;
				case 6:
					read(HKTitleCase_tempEnabled, HKTitleCase_tempDouble, HKTitleCase_tempMods, HKTitleCase_tempKey);
					break;
				case 7:
					read(HKRandomCase_tempEnabled, HKRandomCase_tempDouble, HKRandomCase_tempMods, HKRandomCase_tempKey);
					break;
				case 8:
					read(HKSwapCase_tempEnabled, HKSwapCase_tempDouble, HKSwapCase_tempMods, HKSwapCase_tempKey);
					break;
				case 9:
					read(HKToUpper_tempEnabled, HKToUpper_tempDouble, HKToUpper_tempMods, HKToUpper_tempKey);
					break;
				case 10:
					read(HKToLower_tempEnabled, HKToLower_tempDouble, HKToLower_tempMods, HKToLower_tempKey);
					break;
				case 11:
					read(HKTransliteration_tempEnabled, HKTransliteration_tempDouble, HKTransliteration_tempMods, HKTransliteration_tempKey);
					break;
				case 12:
					read(ExitHk_tempEnabled, ExitHk_tempDouble, ExitHk_tempMods, ExitHk_tempKey);
					break;
				case 13:
					read(HKRestart_tempEnabled, false, HKRestart_tempMods, HKRestart_tempKey);
					break;
				case 14:
					read(HKToggleLangPanel_tempEnabled, HKToggleLangPanel_tempDouble, HKToggleLangPanel_tempMods, HKToggleLangPanel_tempKey);
					break;
				case 15:
					read(HKShowSelectionTranslate_tempEnabled, HKShowSelectionTranslate_tempDouble, HKShowSelectionTranslate_tempMods, HKShowSelectionTranslate_tempKey);
					break;
				case 16:
					read(HKToggleMahou_tempEnabled, HKToggleMahou_tempDouble, HKToggleMahou_tempMods, HKToggleMahou_tempKey);
					break;
				case 17:
					read(HKCycleCase_tempEnabled, HKCycleCase_tempDouble, HKCycleCase_tempMods, HKCycleCase_tempKey);
					break;
				case 18:
					read(HKSelCustConv_tempEnabled, HKSelCustConv_tempDouble, HKSelCustConv_tempMods, HKSelCustConv_tempKey);
					break;
				case 19:
					read(HKShCMenuUM_tempEnabled, HKShCMenuUM_tempDouble, HKShCMenuUM_tempMods, HKShCMenuUM_tempKey);
					break;
			}
		}
		/// <summary>
		/// Updates hotkey controls.
		/// </summary>
		bool updatingHotkeyControls;
		void UpdateHotkeyControls(bool enabled, bool twice, string modifiers, int key) {
			updatingHotkeyControls = true;
			try {
				modifiers = modifiers ?? "";
				chk_HotKeyEnabled.IsOn = enabled;
				chk_DoubleHotkey.IsOn = twice;
				txt_Hotkey.Text = HotkeyReadable(modifiers, (Keys)key, true, twice);
				chk_WinInHotKey.IsOn = modifiers.Contains("Win");
				txt_Hotkey_tempKey = key;
				txt_Hotkey_tempModifiers = Regex.Replace(modifiers.Replace("Win", ""), @"^[ +]+", "", RegexOptions.Multiline);
			} finally {
				updatingHotkeyControls = false;
			}
		}
		/// <summary>
		/// Updates Hotkey temporary variables based on selected [layout appearence]. 
		/// </summary>
		void UpdateHotkeyTemps() {
			if (updatingHotkeyControls) return;
			switch (lsb_Hotkeys.SelectedIndex) {
				case 0:
					Mainhk_tempEnabled = chk_HotKeyEnabled.IsOn;
					Mainhk_tempDouble = chk_DoubleHotkey.IsOn;
					Mainhk_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					Mainhk_tempKey = txt_Hotkey_tempKey;
					break;
				case 1:
					HKCLast_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKCLast_tempDouble = chk_DoubleHotkey.IsOn;
					HKCLast_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKCLast_tempKey = txt_Hotkey_tempKey;
					break;
				case 2:
					HKCSelection_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKCSelection_tempDouble = chk_DoubleHotkey.IsOn;
					HKCSelection_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKCSelection_tempKey = txt_Hotkey_tempKey;
					break;
				case 3:
					HKCLine_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKCLine_tempDouble = chk_DoubleHotkey.IsOn;
					HKCLine_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKCLine_tempKey = txt_Hotkey_tempKey;
					break;
				case 4:
					HKConMorWor_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKConMorWor_tempDouble = chk_DoubleHotkey.IsOn;
					HKConMorWor_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKConMorWor_tempKey = txt_Hotkey_tempKey;
					break;
				case 5:
					HKSymIgn_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKSymIgn_tempDouble = chk_DoubleHotkey.IsOn;
					HKSymIgn_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKSymIgn_tempKey = txt_Hotkey_tempKey;
					break;
				case 6:
					HKTitleCase_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKTitleCase_tempDouble = chk_DoubleHotkey.IsOn;
					HKTitleCase_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKTitleCase_tempKey = txt_Hotkey_tempKey;
					break;
				case 7:
					HKRandomCase_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKRandomCase_tempDouble = chk_DoubleHotkey.IsOn;
					HKRandomCase_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKRandomCase_tempKey = txt_Hotkey_tempKey;
					break;
				case 8:
					HKSwapCase_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKSwapCase_tempDouble = chk_DoubleHotkey.IsOn;
					HKSwapCase_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKSwapCase_tempKey = txt_Hotkey_tempKey;
					break;
				case 9:
					HKToUpper_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKToUpper_tempDouble = chk_DoubleHotkey.IsOn;
					HKToUpper_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKToUpper_tempKey = txt_Hotkey_tempKey;
					break;
				case 10:
					HKToLower_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKToLower_tempDouble = chk_DoubleHotkey.IsOn;
					HKToLower_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKToLower_tempKey = txt_Hotkey_tempKey;
					break;
				case 11:
					HKTransliteration_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKTransliteration_tempDouble = chk_DoubleHotkey.IsOn;
					HKTransliteration_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKTransliteration_tempKey = txt_Hotkey_tempKey;
					break;
				case 12:
					ExitHk_tempEnabled = chk_HotKeyEnabled.IsOn;
					ExitHk_tempDouble = chk_DoubleHotkey.IsOn;
					ExitHk_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					ExitHk_tempKey = txt_Hotkey_tempKey;
					break;
				case 13:
					HKRestart_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKRestart_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKRestart_tempKey = txt_Hotkey_tempKey;
					break;
				case 14:
					HKToggleLangPanel_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKToggleLangPanel_tempDouble = chk_DoubleHotkey.IsOn;
					HKToggleLangPanel_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKToggleLangPanel_tempKey = txt_Hotkey_tempKey;
					break;
				case 15:
					HKShowSelectionTranslate_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKShowSelectionTranslate_tempDouble = chk_DoubleHotkey.IsOn;
					HKShowSelectionTranslate_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKShowSelectionTranslate_tempKey = txt_Hotkey_tempKey;
					break;
				case 16:
					HKToggleMahou_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKToggleMahou_tempDouble = chk_DoubleHotkey.IsOn;
					HKToggleMahou_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKToggleMahou_tempKey = txt_Hotkey_tempKey;
					break;
				case 17:
					HKCycleCase_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKCycleCase_tempDouble = chk_DoubleHotkey.IsOn;
					HKCycleCase_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKCycleCase_tempKey = txt_Hotkey_tempKey;
					break;
				case 18:
					HKSelCustConv_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKSelCustConv_tempDouble = chk_DoubleHotkey.IsOn;
					HKSelCustConv_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKSelCustConv_tempKey = txt_Hotkey_tempKey;
					break;
				case 19:
					HKShCMenuUM_tempEnabled = chk_HotKeyEnabled.IsOn;
					HKShCMenuUM_tempDouble = chk_DoubleHotkey.IsOn;
					HKShCMenuUM_tempMods = (chk_WinInHotKey.IsOn ? "Win + " : "") + txt_Hotkey_tempModifiers;
					HKShCMenuUM_tempKey = txt_Hotkey_tempKey;
					break;
			}
			RefreshShortcutBadges();
			QueueSettingsRefresh(null, null);
		}
		/// <summary>
		/// Returns selected hotkey's Double bool.
		/// </summary>
		bool GetSelectedHotkeyDoubleTemp() {
			switch (lsb_Hotkeys.SelectedIndex) {				
				case 0:
					return Mainhk_tempDouble;
				case 1:
					return HKCLast_tempDouble;
				case 2:
					return HKCSelection_tempDouble;
				case 3:
					return HKCLine_tempDouble;
				case 4:
					return HKConMorWor_tempDouble;
				case 5:
					return HKSymIgn_tempDouble;
				case 6:
					return HKTitleCase_tempDouble;
				case 7:
					return HKRandomCase_tempDouble;
				case 8:
					return HKSwapCase_tempDouble;
				case 9:
					return HKToUpper_tempDouble;
				case 10:
					return HKToLower_tempDouble;
				case 11:
					return HKTransliteration_tempDouble;
				case 12:
					return ExitHk_tempDouble;
				case 13:
					return false;
			}
			return false;
		}
		void DeleteTrash() {
			var trash = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "trash");
			try {
				if (Directory.Exists(trash)) {
					Directory.Delete(trash, true);
					Logging.Log(()=>"Deleting ["+trash+"] directory succeeded.");
				} else {
					Logging.Log(()=>"No trash found. ("+trash+")");
				}
			} catch (Exception e) { 
				Logging.Log(()=>"Error deleting trash directory, details:\r\n" + e.Message + "\r\n" + e.StackTrace, 2);
			}
		}
		void ShowContextMenuUnderMouse() {
			icon.trIcon.ContextMenuStrip.Show(Cursor.Position);
			icon.trIcon.ContextMenuStrip.Focus();
		}
		void ShowMahouMMMenuUnderMouse() {
			if (!MahouMM) return;
//			List<ToolStripMenuItem> mmdd = new List<ToolStripMenuItem>();
//			var mmddi = MMain.mahou.icon.trIcon.ContextMenuStrip.Items[0] as ToolStripMenuItem;
//			for(var i = 0; i != mmddi.DropDownItems.Count; i++) {
//				var z = mmddi.DropDownItems[i];
//				var events = typeof(System.ComponentModel.Component).
//							GetField("events", BindingFlags.NonPublic | BindingFlags.Instance);
//				var all_events = events.GetValue(z);
//				var y = new ToolStripMenuItem(z.Text);
//				y.Name = z.Name;
//				events.SetValue(y, all_events);
//				mmdd.Add(y);
//			}
//			menu.Items.AddRange(mmdd.ToArray());
            MMmenu.BackColor = SystemColors.Control;
            MMmenu.RenderMode = ToolStripRenderMode.System;
			MMmenu.Show(Cursor.Position);
			MMmenu.Focus();
			if (MMmenu.Items.Count >0) 
				MMmenu.Items[0].Select();
			Timer t = null;
			if (MahouMMTrayHoverLostFocusClose) {
				MMmenu.LostFocus += (_, __) => { MMmenu.Hide(); };
//				MMmenu.VisibleChanged += (_, __) => {
//					if (!menu.Visible) {
//						menu.Close();
//					}
//				};
				t = new Timer();
				t.Interval = 50;
				var con = 0;
				t.Tick += (_,__) => { 
					var magick = MMmenu.PointToClient(Cursor.Position);
					for (int i = 0; i != MMmenu.Items.Count; i++) {
						var x = MMmenu.Items[i] as ToolStripMenuItem;
						if (x.HasDropDownItems) {
							if (magick.X < 0 || magick.Y < 0) {
								magick = x.DropDown.PointToClient(Cursor.Position);
//								while (x.HasDropDownItems) {
//									if (magick.X < 0 || magick.Y < 0) {
//										for (int z = 0; z < x.DropDownItems.Count; z++) {
//											var y = x.DropDownItems[z] as ToolStripMenuItem;
//											if (y.HasDropDownItems) {
//												magick = y.DropDown.PointToClient(Cursor.Position);
//												x = y;
//											}
//										}
//									}
//								}
							}
						}
					}
					Debug.WriteLine(magick);
					if (magick.X < 0 || magick.Y < 0) {
						con+=50;
					} else {
						con = 0;
					}
					if(con >= TrayHoverMahouMM*1.5) {
						Debug.WriteLine("Out of menu for " +con+"ms!, autohide!");
//						if (!menu.IsDisposed || !menu.Disposing)
							MMmenu.Hide();
						t.Stop();
						t.Dispose();
					}
				};
				t.Start();
			}
			MMmenu.PreviewKeyDown += (_,__) => {
				if (__.KeyCode == Keys.Escape) {
					MMmenu.Hide();
				}
				if (t != null) {
					Debug.WriteLine("Autohide disabled by keyboard.");
					t.Stop();
					t.Dispose();
					t = null;
				}
			};
			WinAPI.SetForegroundWindow(MMmenu.Handle);
		}
		#region Updates functions
		const string AutoSwitchDictionaryUrl = "https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt";

		HttpWebResponse OpenAutoSwitchDictionary(string method) {
			var request = (HttpWebRequest)WebRequest.Create(AutoSwitchDictionaryUrl);
			request.Method = method;
			request.Timeout = 15000;
			request.ReadWriteTimeout = 30000;
			if (!String.IsNullOrEmpty(txt_ProxyServerPort.Text))
				request.Proxy = MakeProxy();
			return (HttpWebResponse)request.GetResponse();
		}

		void btn_UpdateAutoSwitchDictionary_Click(object sender, EventArgs e) {
			try {
				if (check_ASD_size) {
					using (var response = OpenAutoSwitchDictionary("HEAD")) {
						string size = response.ContentLength > 0
							? String.Format(" ({0:0.##} MB)", response.ContentLength / (1024d * 1024))
							: "";
						SetSettingsWarning(btn_UpdateAutoSwitchDictionary, false);
						btn_UpdateAutoSwitchDictionary.Text = "AS_dict.txt" + size + " " + MMain.Lang[Languages.Element.Download] + "?";
					}
					check_ASD_size = false;
					return;
				}

				check_ASD_size = true;
				btn_UpdateAutoSwitchDictionary.Text = MMain.Lang[Languages.Element.Checking];
				string dictionary;
				using (var response = OpenAutoSwitchDictionary("GET"))
				using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
					dictionary = reader.ReadToEnd();

				if (!dictionary.Contains("====>") || !dictionary.Contains("<===="))
					throw new InvalidDataException("The response does not contain an auto-switch dictionary.");
				dictionary = Regex.Replace(dictionary, "\r?\n", Environment.NewLine);
				SaveDownloadedAutoSwitchDictionary(dictionary);

				AutoSwitchDictionaryRaw = dictionary;
				AutoSwitchDictionaryTooBig = dictionary.Length > 710000;
				ChangeAutoSwitchDictionaryTextBox();
				UpdateSnippetCountLabel(AutoSwitchDictionaryRaw, lbl_AutoSwitchWordsCount, false);
				ShowAutoSwitchDictionaryStatus("OK", "Accent");
			} catch (Exception ex) {
				check_ASD_size = true;
				Logging.Log(() => "Updating the auto-switch dictionary from " + AutoSwitchDictionaryUrl + " failed: " + ex.Message, 1);
				ShowAutoSwitchDictionaryStatus(MMain.Lang[Languages.Element.Error], "Warning");
			}
		}

		static void SaveDownloadedAutoSwitchDictionary(string dictionary) {
			var temporaryFile = AS_dictfile + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try {
				File.WriteAllText(temporaryFile, dictionary, Encoding.UTF8);
				if (File.Exists(AS_dictfile))
					File.Replace(temporaryFile, AS_dictfile, null);
				else
					File.Move(temporaryFile, AS_dictfile);
			} finally {
				File.Delete(temporaryFile);
			}
		}

		void ShowAutoSwitchDictionaryStatus(string status, string foreground) {
			var button = btn_UpdateAutoSwitchDictionary;
			button.Text = status;
			button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, foreground);
			var statusTimer = new Timer { Interval = 350 };
			statusTimer.Tick += delegate {
				statusTimer.Dispose();
				if (!IsDisposed && button.Text == status) {
					button.Text = MMain.Lang[Languages.Element.AutoSwitchUpdateDictionary];
					button.ClearValue(System.Windows.Controls.Control.ForegroundProperty);
				}
			};
			statusTimer.Start();
		}
		static Regex rx = new Regex(@"\\u([a-fA-F0-9]{4})", RegexOptions.Compiled);
		public static string UnescapeUnicode(string x) {
			if (!x.Contains("\\u")) return x;
		    var rep = rx.Replace(x, a => ((char)int.Parse(a.Groups[1].Value, System.Globalization.NumberStyles.HexNumber)).ToString()
		    );
//			Debug.WriteLine("REP:X: " + rep);
			return rep;
		}
		static string trimlr(string t, int c=1) {
			if (t.Length <= c) return "";
			return t.Substring(c,t.Length-(c+1));
		}
		/// <summary>
		/// Creates proxy from proxy controls(server/name/pass) text.
		/// </summary>
		/// <returns>WebProxy</returns>
		WebProxy MakeProxy() {
			Logging.Log(()=>"Creating proxy...");
			var myProxy = new WebProxy();
			try {
				var newUri = new Uri("http://" + txt_ProxyServerPort.Text);
				Logging.Log(()=>"Proxy is " + newUri + ", port is " + newUri.Port + ".");
				myProxy.Address = newUri;
			} catch {
//				grb_ProxyConfig.Header = MMain.UI[51];
				tmr.Interval = 3000;
				tmr.Tick += (___, ____) => {
					grb_ProxyConfig.Header = "Proxy configuration";
					tmr.Stop();
				};
				tmr.Start();
			}
			if (!String.IsNullOrEmpty(txt_ProxyLogin.Text) || !String.IsNullOrEmpty(txt_ProxyPassword.Password))
				myProxy.Credentials = new NetworkCredential(txt_ProxyLogin.Text, txt_ProxyPassword.Password);
			return myProxy;
		}
		void UpdateSnippetCountLabel(string snippets, WpfTextBlock target, bool isSnip = true) {
			if (!isSnip && string.IsNullOrEmpty(snippets)) { return; }
			var snipc = GetSnippetsCount(snippets);
			target.Text = target.Text.Split(' ')[0] + " "  + snipc.Item1 + ((snipc.Item2 == Color.Red) ? "?" : "") + "(#" + snipc.Item3 +")";
			var t = SettingsControls.GetToolTip(target);
			if (t.StartsWith("ERR: ")) {
				var fl = t.IndexOf('\n')+1;
				var tn = t.Substring(fl,t.Length-fl);
//				Debug.WriteLine("tn" + tn);
				SettingsControls.SetToolTip(target, tn);
			}
			if (snipc.Item4 != "") {
				t = SettingsControls.GetToolTip(target);
				SettingsControls.SetToolTip(target, "ERR: " + snipc.Item4 + Environment.NewLine + t);
			}
			target.SetResourceReference(WpfTextBlock.ForegroundProperty, snipc.Item2 == Color.Red ? "Warning" : "Text");
			if (isSnip) {
				snippetErrorLines = snipc.Item4.Trim();
				ShowSnippetError();
				SnippetsCount = snipc.Item1;
			}
			else
				AutoSwitchCount = snipc.Item1;
		}
		#endregion
		/// <summary>
		/// Refreshes language.
		/// </summary>
		void RefreshLanguage() {
			#region Functions
			lnk_plugin.Text = "ST3 " + MMain.Lang[Languages.Element.Plugin];
			chk_OneLayoutWholeWord.Text = MMain.Lang[Languages.Element.OneLayoutWholeWord];
			chk_AutoStart.Text = MMain.Lang[Languages.Element.AutoStart];
			cbb_AutostartType.Items.Clear();
			SettingsControls.AddItems(cbb_AutostartType, new [] {
			                                 	MMain.Lang[Languages.Element.CreateShortcut],
			                                 	MMain.Lang[Languages.Element.CreateTask]
			                                 });
			chk_TrayIcon.Text = MMain.Lang[Languages.Element.TrayIcon];
			chk_CSLayoutSwitching.Text = MMain.Lang[Languages.Element.ConvertSelectionLS];
			chk_ReSelect.Text = MMain.Lang[Languages.Element.ReSelect];
			chk_RePress.Text = MMain.Lang[Languages.Element.RePress];
			chk_AddOneSpace.Text = MMain.Lang[Languages.Element.Add1Space];
			chk_Add1NL.Text = MMain.Lang[Languages.Element.Add1NL];
			chk_CSLayoutSwitchingPlus.Text = MMain.Lang[Languages.Element.ConvertSelectionLSPlus];
			chk_HighlightScroll.Text = MMain.Lang[Languages.Element.HighlightScroll];
			chk_StartupUpdatesCheck.Text = MMain.Lang[Languages.Element.UpdatesCheck];
			chk_Logging.Text = MMain.Lang[Languages.Element.Logging];
			chk_CapsLockDTimer.Text = MMain.Lang[Languages.Element.CapsTimer];
			lbl_TrayDislpayType.Text = MMain.Lang[Languages.Element.DisplayInTray];
			chk_BlockHKWithCtrl.Text = MMain.Lang[Languages.Element.BlockCtrlHKs];
			chk_MCDS_support.Text = MMain.Lang[Languages.Element.MCDSSupport];
			chk_GuessKeyCodeFix.Text = MMain.Lang[Languages.Element.GuessKeyCodeFix];
			chk_AppDataConfigs.Text = MMain.Lang[Languages.Element.ConfigsInAppData];
			chk_RemapCapsLockAsF18.Text = MMain.Lang[Languages.Element.RemapCapslockAsF18];
			chk_GetLayoutFromJKL.Text = MMain.Lang[Languages.Element.UseJKL];
			chk_ReadOnlyNA.Text = MMain.Lang[Languages.Element.ReadOnlyNA];
			chk_WriteInputHistory.Text = MMain.Lang[Languages.Element.WriteInputHistory];
			lbl_BackSpaceType.Text = MMain.Lang[Languages.Element.BackSpaceType];
			lnk_OpenLogs.Text = lnk_OpenConfig.Text = lnk_OpenHistory.Text = lnk_SnipOpen.Text = MMain.Lang[Languages.Element.Open];
			#endregion
			#region Layouts
			// SwitchBetween itself is a persisted assignment value in existing profiles.
			chk_SwitchBetweenLayouts.Text = SyncText("Переключаться между выбранными раскладками", "Switch between the two selected layouts");
			chk_EmulateLS.Text = MMain.Lang[Languages.Element.EmulateLS];
			lbl_EmuType.Text = MMain.Lang[Languages.Element.EmulateType];
			chk_SpecificLS.Text = MMain.Lang[Languages.Element.ChangeLayoutBy1Key];
			grb_Layouts.Header = MMain.Lang[Languages.Element.Layouts];
			grb_Keys.Header = MMain.Lang[Languages.Element.Keys];
			chk_OneLayout.Text = MMain.Lang[Languages.Element.OneLayout];
			chk_qwertz.Text = MMain.Lang[Languages.Element.QWERTZ];
			lbl_KeysType.Text = MMain.Lang[Languages.Element.KeysType];
			cbb_SpecKeysType.Items.Clear();
			SettingsControls.AddItems(cbb_SpecKeysType, new [] { MMain.Lang[Languages.Element.SelectKeyType], MMain.Lang[Languages.Element.SetHotkeyType]});
			lbl_LCTRLLALTTempLayout.Text = MMain.Lang[Languages.Element.LCTRLLALTTempLayout];
			#endregion
			#region Persistent Layout
			chk_ChangeLayoutOnlyOnce.Text = MMain.Lang[Languages.Element.SwitchOnlyOnce];
			chk_OnlyOnWindowChange.Text = MMain.Lang[Languages.Element.SwitchOnlyOnWindowChange];
			grb_PersistentLayout1.Header = MMain.Lang[Languages.Element.Layout] + " 1";
			grb_PersistentLayout2.Header = MMain.Lang[Languages.Element.Layout] + " 2";
			chk_PersistentLayout1Active.Text = chk_PersistentLayout2Active.Text = MMain.Lang[Languages.Element.ActivatePLFP];
			persistentLayout1Programs.RefreshLabels();
			persistentLayout2Programs.RefreshLabels();
			lbl_PersistentLayout1Interval.Text = lbl_PersistentLayout2Interval.Text = MMain.Lang[Languages.Element.CheckInterval];
			#endregion
			#region Appearence
			chk_LangTooltipMouse.Text = MMain.Lang[Languages.Element.LDMouseDisplay];
			chk_LangTooltipCaret.Text = MMain.Lang[Languages.Element.LDCaretDisplay];
			chk_MouseTTAlways.Text = MMain.Lang[Languages.Element.Always];
			chk_LangTTCaretOnChange.Text = SyncText("У текстового курсора — только при смене раскладки", "At the text cursor only on layout change");
			chk_LangTTMouseOnChange.Text = SyncText("У указателя мыши — только при смене раскладки", "At the pointer only on layout change");
			lbl_Language.Text = MMain.Lang[Languages.Element.Language];
			chk_LangTTDiffLayoutColors.Text = MMain.Lang[Languages.Element.LDDifferentAppearence];
			grb_LangTTAppearence.Header = MMain.Lang[Languages.Element.LDAppearence];
			btn_LangTTFont.Text = MMain.Lang[Languages.Element.LDFont];
			lbl_LangTTForegroundColor.Text = MMain.Lang[Languages.Element.LDFore];
			lbl_LangTTBackgroundColor.Text = MMain.Lang[Languages.Element.LDBack];
			lbl_LangTTText.Text = MMain.Lang[Languages.Element.LDText];
			grb_LangTTSize.Header = MMain.Lang[Languages.Element.LDSize];
			grb_LangTTPositon.Header = MMain.Lang[Languages.Element.LDPosition];
			lbl_LangTTHeight.Text = MMain.Lang[Languages.Element.LDHeight];
			lbl_LangTTWidth.Text = MMain.Lang[Languages.Element.LDWidth];
			chk_LangTTTransparentColor.Text = MMain.Lang[Languages.Element.LDTransparentBG];
			lsb_LangTTAppearenceForList.Items.Clear();
			SettingsControls.AddItems(lsb_LangTTAppearenceForList, new [] {
														MMain.Lang[Languages.Element.Layout] + " 1",
														MMain.Lang[Languages.Element.Layout] + " 2",
														MMain.Lang[Languages.Element.LDAroundMouse],
														MMain.Lang[Languages.Element.LDAroundCaret],
														"MCDS"
														});
			chk_LangTTUseFlags.Text = MMain.Lang[Languages.Element.UseFlags];
			chk_LangTTUpperArrow.Text = MMain.Lang[Languages.Element.LDUpperArrow];
			chk_LDMessages.Text = MMain.Lang[Languages.Element.LDUseWinMessages];
			#endregion
			#region Timings
			chk_CSUsePaste.Text = MMain.Lang[Languages.Element.UsePasteInCS];
			lbl_LangTTMouseRefreshRate.Text = MMain.Lang[Languages.Element.LDForMouseRefreshRate];
			lbl_LangTTCaretRefreshRate.Text = MMain.Lang[Languages.Element.LDForCaretRefreshRate];
			lbl_DoubleHK2ndPressWaitTime.Text = MMain.Lang[Languages.Element.DoubleHKDelay];
			lbl_FlagTrayRefreshRate.Text = MMain.Lang[Languages.Element.TrayFlagsRefreshRate];
			lbl_ScrollLockRefreshRate.Text = MMain.Lang[Languages.Element.ScrollLockRefreshRate];
			lbl_CapsLockRefreshRate.Text = MMain.Lang[Languages.Element.CapsLockRefreshRate];
			chk_SelectedTextGetMoreTries.Text = MMain.Lang[Languages.Element.MoreTriesToGetSelectedText];
			chk_UseDelayAfterBackspaces.Text = MMain.Lang[Languages.Element.UseDelayAfterBackspaces];
			#endregion
			#region Excluded
			RefreshProgramExclusionLabels();
			#endregion
			#region Snippets
			chk_Snippets.Text = MMain.Lang[Languages.Element.SnippetsEnabled];
			chk_SnippetsSpaceAfter.Text = MMain.Lang[Languages.Element.SnippetSpaceAfter];
			chk_SnippetsSwitchToGuessLayout.Text = MMain.Lang[Languages.Element.SnippetSwitchToGuessLayout];
			lbl_SnippetsCount.Text = MMain.Lang[Languages.Element.SnippetsCount];
			lbl_SnippetExpandKey.Text = MMain.Lang[Languages.Element.SnippetsExpandKey];
			var sko = (SnippetsExpKeyOther == "" ? MMain.Lang[Languages.Element.SnippetsExpKeyOther] : "*["+SnippetsExpKeyOther+"]");
			if (cbb_SnippetExpandKeys.Items.Count <3) {
				cbb_SnippetExpandKeys.Items.Add(sko);
			} else {
				cbb_SnippetExpandKeys.Items[2] = sko;
			}
			lbl_NCR.Text = MMain.Lang[Languages.Element.SnippetsNCRules];
			#endregion
			#region AutoSwitch
			chk_AutoSwitch.Text = MMain.Lang[Languages.Element.AutoSwitchEnabled];
			chk_AutoSwitchSpaceAfter.Text = MMain.Lang[Languages.Element.AutoSwitchSpaceAfter];
			chk_AutoSwitchSwitchToGuessLayout.Text = MMain.Lang[Languages.Element.AutoSwitchSwitchToGuessLayout];
			btn_UpdateAutoSwitchDictionary.Text = MMain.Lang[Languages.Element.AutoSwitchUpdateDictionary];
			lbl_AutoSwitchDependsOnSnippets.Text = MMain.Lang[Languages.Element.AutoSwitchDependsOnSnippets];
			if (lbl_AutoSwitchWordsCount.Text.Contains(" ")) {
				var t = lbl_AutoSwitchWordsCount.Text.Split(new[]{' '}, 2);
				lbl_AutoSwitchWordsCount.Text = MMain.Lang[Languages.Element.AutoSwitchDictionaryWordsCount] + t[1];
			} else
				lbl_AutoSwitchWordsCount.Text = MMain.Lang[Languages.Element.AutoSwitchDictionaryWordsCount];
			chk_ASUsePaste.Text = MMain.Lang[Languages.Element.AutoSwitchUsePaste];
			#endregion
			#region Hotkeys
			grb_Hotkey.Header = MMain.Lang[Languages.Element.Hotkey];
			chk_HotKeyEnabled.Text = MMain.Lang[Languages.Element.Enabled];
			chk_DoubleHotkey.Text = MMain.Lang[Languages.Element.DoubleHK];
			SetShortcutNames(new []{
										MMain.Lang[Languages.Element.ToggleMainWnd],
										MMain.Lang[Languages.Element.ConvertLast],
										MMain.Lang[Languages.Element.ConvertSelected],
										MMain.Lang[Languages.Element.ConvertLine],
										MMain.Lang[Languages.Element.ConvertWords],
										MMain.Lang[Languages.Element.ToggleSymbolIgnore],
										MMain.Lang[Languages.Element.SelectedToTitleCase],
										MMain.Lang[Languages.Element.SelectedToRandomCase],
										MMain.Lang[Languages.Element.SelectedToSwapCase],
										MMain.Lang[Languages.Element.SelectedToUpperCase],
										MMain.Lang[Languages.Element.SelectedToLowerCase],
										MMain.Lang[Languages.Element.SelectedTransliteration],
										MMain.Lang[Languages.Element.ExitMahou],
										MMain.Lang[Languages.Element.RestartMahou],
										MMain.Lang[Languages.Element.ToggleLangPanel],
										MMain.Lang[Languages.Element.TranslateSelection],
										MMain.Lang[Languages.Element.ToggleMahou],
										MMain.Lang[Languages.Element.CycleCase],
										MMain.Lang[Languages.Element.CustomConversion],
										MMain.Lang[Languages.Element.ShowCMenuUnderMouse]
										});
			#endregion
			#region LangPanel/TranslatePanel
			chk_DisplayLangPanel.Text = MMain.Lang[Languages.Element.DisplayLangPanel];
			lbl_LPRefreshRate.Text = MMain.Lang[Languages.Element.RefreshRate];
			lbl_TrTransparency.Text = MMain.Lang[Languages.Element.Transparency];
			lbl_LPTrasparency.Text = SyncText("Непрозрачность панели (%)", "Panel opacity (%)");
			lbl_TrBorderC.Text = lbl_LPBorderColor.Text = MMain.Lang[Languages.Element.BorderColor];
			lbl_TrFG.Text = lbl_LPFore.Text = MMain.Lang[Languages.Element.LDFore];
			lbl_TrBG.Text = lbl_LPBack.Text = MMain.Lang[Languages.Element.LDBack];
			chk_TrUseAccent.Text = chk_LPAeroColor.Text = MMain.Lang[Languages.Element.UseAeroColor];
			lbl_LPFont.Text = MMain.Lang[Languages.Element.LDFont] + ":";
			btn_LPFont.Text = MMain.Lang[Languages.Element.LDFont];
			chk_LPUpperArrow.Text = MMain.Lang[Languages.Element.DisplayUpperArrow];
			chk_LPDisplayFlag.Text = MMain.Lang[Languages.Element.DisplayFlag];
			chk_LPDisplayLayoutText.Text = MMain.Lang[Languages.Element.DisplayLayoutText];
			chk_LPTransparentBG.Text = MMain.Lang[Languages.Element.LDTransparentBG];
			chk_LPDisableBorder.Text = MMain.Lang[Languages.Element.Disable];
			lbl_LPBGPadding.Text = MMain.Lang[Languages.Element.BackgroundPadding];
			lbl_TrMethod.Text = MMain.Lang[Languages.Element.Method] + ":";
			chk_TrSrc.Text = MMain.Lang[Languages.Element.SourceText];
			#endregion
			#region TranslatePanel
			chk_TrEnable.Text = MMain.Lang[Languages.Element.EnableTranslatePanel];
			chk_TrOnDoubleClick.Text = MMain.Lang[Languages.Element.ShowTranslationOnDoubleClick];
			lbl_TrLanguages.Text = MMain.Lang[Languages.Element.TranslateLanguages];
			lbl_TrTextFont.Text = MMain.Lang[Languages.Element.TextFont];
			lbl_TrTitleFont.Text = MMain.Lang[Languages.Element.TitleFont];
			btn_TrTitleFont.Text = btn_TrTextFont.Text = MMain.Lang[Languages.Element.LDFont];
			chk_TrTranscription.Text = MMain.Lang[Languages.Element.Transcription];
			#endregion
			#region Updtaes
			btn_CheckForUpdates.Text = MMain.Lang[Languages.Element.CheckForUpdates];
			RefreshReleaseDownloadButton();
			grb_DownloadUpdate.Header = MMain.Lang[Languages.Element.DownloadUpdate];
			grb_ProxyConfig.Header = MMain.Lang[Languages.Element.ProxyConfig];
			lbl_ProxyServerPort.Text = MMain.Lang[Languages.Element.ProxyServer];
			lbl_ProxyLogin.Text = MMain.Lang[Languages.Element.ProxyLogin];
			lbl_ProxyPassword.Text = MMain.Lang[Languages.Element.ProxyPass];
			#endregion
			#region About
			btn_DebugInfo.Text = MMain.Lang[Languages.Element.DbgInf];
			lnk_License.Text = MMain.Lang[Languages.Element.SourceLicense];
			lnk_Issues.Text = MMain.Lang[Languages.Element.ReportIssue];
			lnk_Releases.Text = MMain.Lang[Languages.Element.Releases];
			txt_Help.Text = MMain.Lang[Languages.Element.Mahou] + "\r\n" + MMain.Lang[Languages.Element.About];
			#endregion
			#region Sync
			grb_backup.Header = btn_backup.Text = MMain.Lang[Languages.Element.Backup];
			grb_restore.Header = btn_restore.Text = MMain.Lang[Languages.Element.Restore];
			#endregion
			#region Sounds
			chk_EnableSnd.Text = MMain.Lang[Languages.Element.EnableSounds];
			grb_Sound1.Header = MMain.Lang[Languages.Element.Sound] + " #1, " + MMain.Lang[Languages.Element.PlaySoundWhen];
			grb_Sound2.Header = MMain.Lang[Languages.Element.Sound] + " #2, " + MMain.Lang[Languages.Element.PlaySoundWhen];
			chk_SndAutoSwitch2.Text = chk_SndAutoSwitch.Text = MMain.Lang[Languages.Element.SoundOnAutoSwitch];
			chk_SndSnippets2.Text = chk_SndSnippets.Text = MMain.Lang[Languages.Element.SoundOnSnippets];
			chk_SndLast2.Text = chk_SndLast.Text = MMain.Lang[Languages.Element.SoundOnConvertLast];
			chk_SndLayoutSwitch2.Text = chk_SndLayoutSwitch.Text = MMain.Lang[Languages.Element.SoundOnLayoutSwitching];
			chk_UseCustomSnd2.Text = chk_UseCustomSnd.Text = MMain.Lang[Languages.Element.UseCustomSound];
			btn_SelectSnd2.Text = btn_SelectSnd.Text = MMain.Lang[Languages.Element.Select];
			#endregion
			#region Buttons
			btn_Apply.Text = MMain.Lang[Languages.Element.ButtonApply];
			btn_Cancel.Text = MMain.Lang[Languages.Element.ButtonCancel];
			btn_OK.Text = MMain.Lang[Languages.Element.ButtonOK];
			#endregion
			#region Misc
			icon.RefreshText(Program.DisplayName + (ENABLED ? "" : " [" + MMain.Lang[Languages.Element.Disabled] + "]"), MMain.Lang[Languages.Element.ShowHide],
			                 MMain.Lang[Languages.Element.ExitMahou], MMain.Lang[Languages.Element.Enable],
			                 MMain.Lang[Languages.Element.RestartMahou], MMain.Lang[Languages.Element.Convert],
			                 MMain.Lang[Languages.Element.Transliterate], MMain.Lang[Languages.Element.Clipboard],
			                 MMain.Lang[Languages.Element.Latest], MMain.Lang[Languages.Element.ChangeLayout],
			                 MMain.Lang[Languages.Element.SwitchBetween] + " [" +MMain.Lang[Languages.Element.tab_Layouts] + "]",
			                 MMain.Lang[Languages.Element.LDAroundMouse] + " [" +MMain.Lang[Languages.Element.tab_Appearence] + "]",
			                 MMain.Lang[Languages.Element.LDAroundCaret] + " [" +MMain.Lang[Languages.Element.tab_Appearence] + "]",
			                 MMain.Lang[Languages.Element.EnableSounds] + " [" +MMain.Lang[Languages.Element.tab_Sounds] + "]",
							 MMain.Lang[Languages.Element.QuickToggle]		                 
			                );
			#endregion
			RefreshContentHeadings();
			Logging.Log(()=>"Language changed.");
			SetTooltips();
		}
		#region Textbox + Ctrl+A
		public class TextBoxCA : TextBox {
			protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
			    var keyCode = (Keys) (msg.WParam.ToInt32() & Convert.ToInt32(Keys.KeyCode));
			    if ((msg.Msg == WinAPI.WM_KEYDOWN && keyCode == Keys.A) &&
			        (ModifierKeys == Keys.Control) && this.Focused) {
			        this.SelectAll();
			        return true;
			    }
			    return base.ProcessCmdKey(ref msg, keyData);
			}
			protected override void WndProc(ref Message msg) {
				base.WndProc(ref msg);
				if (msg.Msg == WinAPI.WM_MOUSEWHEEL) {
					var x = msg.WParam.ToInt64();
					int high = 0;
					Int32.TryParse((x >> 16).ToString(), out high);
					this.SelectionStart = 0;
					this.SelectionLength = 0;
					this.Focus();
					if (high == 120) {
			    		SendKeys.Send("{PgUp}");
			    	} else if (Environment.Is64BitProcess ? (high == 65416 || high == 65296) : (high == -120)) {
			    		SendKeys.Send("{PgDn}");
			    	}
			    }
			}
		}
		#endregion
		#region Tooltips
		void SetTooltips() {
			SettingsControls.SetToolTip(chk_CSLayoutSwitching, MMain.Lang[Languages.Element.TT_ConvertSelectionSwitch]);
			SettingsControls.SetToolTip(chk_ReSelect, MMain.Lang[Languages.Element.TT_ReSelect]);
			SettingsControls.SetToolTip(chk_RePress, MMain.Lang[Languages.Element.TT_RePress]);
			SettingsControls.SetToolTip(chk_AddOneSpace, MMain.Lang[Languages.Element.TT_Add1Space]);
			SettingsControls.SetToolTip(chk_Add1NL, MMain.Lang[Languages.Element.TT_Add1NL]);
			SettingsControls.SetToolTip(chk_CSLayoutSwitchingPlus, MMain.Lang[Languages.Element.TT_ConvertSelectionSwitchPlus]);
			SettingsControls.SetToolTip(chk_HighlightScroll, MMain.Lang[Languages.Element.TT_ScrollTip]);
			SettingsControls.SetToolTip(chk_Logging, MMain.Lang[Languages.Element.TT_Logging]);
			SettingsControls.SetToolTip(chk_CapsLockDTimer, MMain.Lang[Languages.Element.TT_CapsDis]);
			SettingsControls.SetToolTip(cbb_TrayDislpayType, MMain.Lang[Languages.Element.TT_TrayDisplayType]);
			SettingsControls.SetToolTip(lbl_TrayDislpayType, MMain.Lang[Languages.Element.TT_TrayDisplayType]);
			SettingsControls.SetToolTip(chk_BlockHKWithCtrl, MMain.Lang[Languages.Element.TT_BlockCtrl]);
			SettingsControls.SetToolTip(chk_MCDS_support, MMain.Lang[Languages.Element.TT_MCDSSupport]);
			SettingsControls.SetToolTip(chk_OneLayoutWholeWord, MMain.Lang[Languages.Element.TT_OneLayoutWholeWordCS]);
			SettingsControls.SetToolTip(chk_SwitchBetweenLayouts, MMain.Lang[Languages.Element.TT_SwitchBetween]);
			SettingsControls.SetToolTip(chk_EmulateLS, MMain.Lang[Languages.Element.TT_EmulateLS]);
			SettingsControls.SetToolTip(chk_LangTooltipCaret, MMain.Lang[Languages.Element.TT_LDForCaret]);
			SettingsControls.SetToolTip(chk_LangTooltipMouse, MMain.Lang[Languages.Element.TT_LDForMouse]);
			SettingsControls.SetToolTip(chk_LangTTCaretOnChange, MMain.Lang[Languages.Element.TT_LDOnlyOnChange]);
			SettingsControls.SetToolTip(chk_LangTTMouseOnChange, MMain.Lang[Languages.Element.TT_LDOnlyOnChange]);
			SettingsControls.SetToolTip(txt_LangTTText, MMain.Lang[Languages.Element.TT_LDText]);
			SettingsControls.SetToolTip(chk_LangTTDiffLayoutColors, MMain.Lang[Languages.Element.TT_LDDifferentAppearence]);
			SettingsControls.SetToolTip(chk_Snippets, MMain.Lang[Languages.Element.TT_Snippets]);
			SettingsControls.SetToolTip(excludedProgramsLabel, MMain.Lang[Languages.Element.TT_ExcludedPrograms]);
			SettingsControls.SetToolTip(chk_OneLayout, MMain.Lang[Languages.Element.TT_OneLayout]);
			SettingsControls.SetToolTip(chk_qwertz, MMain.Lang[Languages.Element.TT_QWERTZ]);
			SettingsControls.SetToolTip(chk_SnippetsSwitchToGuessLayout, MMain.Lang[Languages.Element.TT_SnippetsSwitchToGuessLayout]);
			SettingsControls.SetToolTip(lbl_SnippetsCount, MMain.Lang[Languages.Element.TT_SnippetsCount]);
			SettingsControls.SetToolTip(lbl_AutoSwitchWordsCount, MMain.Lang[Languages.Element.TT_SnippetsCount]);
			SettingsControls.SetToolTip(chk_GuessKeyCodeFix, MMain.Lang[Languages.Element.TT_GuessKeyCodeFix]);
			SettingsControls.SetToolTip(chk_AppDataConfigs, MMain.Lang[Languages.Element.TT_ConfigsInAppData]);
			SettingsControls.SetToolTip(lbl_KeysType, MMain.Lang[Languages.Element.TT_KeysType]);
			SettingsControls.SetToolTip(cbb_SpecKeysType, MMain.Lang[Languages.Element.TT_KeysType]);
			SettingsControls.SetToolTip(lbl_SnippetExpandKey, MMain.Lang[Languages.Element.TT_SnippetExpandKey]);
			SettingsControls.SetToolTip(cbb_SnippetExpandKeys, MMain.Lang[Languages.Element.TT_SnippetExpandKey]);
			SettingsControls.SetToolTip(chk_LDMessages, MMain.Lang[Languages.Element.TT_LDUseWinMessages]);
			SettingsControls.SetToolTip(chk_RemapCapsLockAsF18, MMain.Lang[Languages.Element.TT_RemapCapslockAsF18]);
			SettingsControls.SetToolTip(chk_OnlyOnWindowChange, MMain.Lang[Languages.Element.TT_SwitchOnlyOnWindowChange]);
			SettingsControls.SetToolTip(chk_ChangeLayoutOnlyOnce, MMain.Lang[Languages.Element.TT_SwitchOnlyOnce]);
			SettingsControls.SetToolTip(chk_UseDelayAfterBackspaces, MMain.Lang[Languages.Element.TT_UseDelayAfterBackspaces]);
			SettingsControls.SetToolTip(chk_GetLayoutFromJKL, MMain.Lang[Languages.Element.TT_UseJKL]);
			SettingsControls.SetToolTip(chk_ReadOnlyNA, MMain.Lang[Languages.Element.TT_ReadOnlyNA]);
			SettingsControls.SetToolTip(chk_WriteInputHistory, MMain.Lang[Languages.Element.TT_WriteInputHistory]);
			SettingsControls.SetToolTip(lnk_OpenLogs, MMain.Lang[Languages.Element.TT_LeftRightMB]+"\n"+Logging.log);
			SettingsControls.SetToolTip(lnk_OpenHistory, MMain.Lang[Languages.Element.TT_LeftRightMB]+"\n"+Path.Combine(nPath,"history.txt"));
			SettingsControls.SetToolTip(lnk_OpenConfig, MMain.Lang[Languages.Element.TT_LeftRightMB]+"\n"+Configs.filePath);
			SettingsControls.SetToolTip(chk_TrTranscription, MMain.Lang[Languages.Element.TT_Transcription_1]+
			                            MMain.Lang[Languages.Element.DirectV2]+MMain.Lang[Languages.Element.TT_Transcription_2]);
			SettingsControls.SetToolTip(txt_Snippets, MMain.Lang[Languages.Element.TT_SnippetsEditHotkeys]);
			SettingsControls.SetToolTip(lbl_LCTRLLALTTempLayout, MMain.Lang[Languages.Element.TT_LCTRLLALTTempLayout]);
		}
		#endregion
		#endregion
		#region Links
		static void __lopen(string file, string type, bool dir = false, bool copy = false) {
			if (copy) {
				KMHook.RestoreClipBoard(file);
				ShowTooltip(MMain.Lang[Languages.Element.DbgInf_Copied] + "\r\n" + file, 800);
				return;
			}
			string fORd = dir ? Path.GetDirectoryName(file) : file;
			try {
				Process.Start(fORd);
			} catch (Exception ex) { Logging.Log(()=>"No program to open "+type+", opening skiped. Details:\r\n"+ex.Message + "\r\n" + ex.StackTrace, 2); }
		}
		void Lnk_OpenHistoryClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			var path = Path.Combine(nPath, "history.txt");
			if (WriteInputHistoryByDate)
				path = KMHook.GetHistoryByDatePath();
			__lopen(path, "txt", e.Button == MouseButtons.Right);
		}
		void Lnk_OpenConfigClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen(Configs.filePath, "ini", e.Button == MouseButtons.Right);
		}
		void Lnk_OpenLogsClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen(Logging.log, "txt", e.Button == MouseButtons.Right);
		}
		void Lnk_RepositoryLinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen(ReleaseUpdate.Repository, "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_ReadmeLinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen(ReleaseUpdate.Repository + "#readme", "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_LicenseLinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen(ReleaseUpdate.Repository + "/blob/main/LICENSE.md", "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_ReleasesLinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen(ReleaseUpdate.Repository + "/releases", "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_IssuesLinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen(ReleaseUpdate.Repository + "/issues", "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_pluginLinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen("https://gitea.com/BladeMight/MahouCaretDisplayServer", "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_PixelDrainAPIKeyHowto(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen("https://postimg.cc/gallery/R0Y0K6p", "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_PixelDrain(object sender, LinkLabelLinkClickedEventArgs e) {
			__lopen("https://pixeldrain.com/user/api_keys", "http", false, e.Button == MouseButtons.Right);
		}
		void Lnk_SnipOpenLinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
			try {
				if (!File.Exists(snipfile)) {
					using (var file = new FileStream(snipfile, FileMode.CreateNew, FileAccess.Write))
					using (var writer = new StreamWriter(file, Encoding.UTF8))
						writer.Write(txt_Snippets.Text);
				}
				Process.Start(snipfile);
				reload_snip = true;
			} catch (Exception ex) {
				ShowSnippetFileError(ex);
			}
		}
		void ShowSnippetFileError(Exception error) {
			MessageBox.Show(SettingsOwner, snipfile + "\r\n\r\n" + error.Message,
				MMain.Lang[Languages.Element.Error], MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
		#endregion
		#region Custom Context Menu
//		static string getargtype(string arg) {
//			arg = arg.ToLower();
//			if (arg.StartsWith("http"))
//				return "http";
//			if (arg.StartsWith("mailto"))
//				return "mailto";
//			if (File.Exists(arg)) {
//				var m = Regex.Match(arg, @".*\.(.*)");
//				if (m.Groups.Count >0) {
//					return m.Groups[1].Value;
//				}
//			}
//			return "unknown";
//		}
		static string replaceenv(string arg, string env, Func<string> getvalue) {
			if (arg.Contains(env))
				arg = arg.Replace(env, getvalue());
			return arg;
		}
		static string expandmenuarg(string arg) {
			arg = replaceenv(arg, "%clipboard%", () => KMHook.GetClipboard());
			arg = replaceenv(arg, "%clipboard_url%", () => HttpUtility.UrlEncode(KMHook.GetClipboard()));
			arg = replaceenv(arg, "%ini%", () => Configs.filePath);
			arg = replaceenv(arg, "%mahou_dir%", () => nPath);
			return arg;
		}
		/// <summary><br/>
		/// 0 = layoutchange<br/>
		/// 1 = layoutchangedfrom
		/// </summary>
		public static string[] bindable_events = {"layoutchange", "layoutchangedfrom"};
		static void menuhandle(string act, string arg) {
			act = act.ToLower();
			arg = expandmenuarg(arg);
			if (act == "url") {
//				var type = getargtype(arg);
				string args ="", prog =arg;
				if (arg.Contains(" ")) {
					var m = arg.Split(new[]{' '},2);
					prog = m[0]; args = m[1];
					if (arg[0] == '"') {
						var quot = arg.Substring(1,arg.Length-1).IndexOf('"');
						if (quot != -1) {
							prog = arg.Substring(1, quot);
							args = arg.Substring(quot+2, arg.Length-2-quot);
							Debug.WriteLine("Quoted program: "+prog+" args: " + args);
						}
					}
				}
				try {
					prog = Environment.ExpandEnvironmentVariables(prog);
					args = Environment.ExpandEnvironmentVariables(args);
					var re = new Regex(@"^([A-Za-z]:\\.*)\\");
					var pi = new ProcessStartInfo();
					pi.FileName = prog;
					pi.Arguments = args;
					var m = re.Matches(prog);
					if (m.Count > 0) {
						pi.WorkingDirectory = m[0].Groups[0].Value;
						Debug.WriteLine("SerWorkingDirectory: " + pi.WorkingDirectory);
					}
					Process.Start(pi);
				} catch(Exception e) {
					MessageBox.Show(e.Message+"\n"+arg, ProfileFiles.MenuName + " — " + MMain.Lang[Languages.Element.Error], MessageBoxButtons.OK, MessageBoxIcon.Warning);
				}
			} else if (act == "multi") {
				var s = arg.Split('|');
//				var by2 = (s.Length-1)%2 == 0;
//				if (by2) {
				for (int i = 0; i < s.Length-1; i+=2) {
					if (s[i].ToLower() == "multi") continue;
					if (!multi_continue) { 
					Debug.WriteLine("Multi_continue break.");
						multi_continue = true; 
						hk_result = false;
						break; 
					}
//						MessageBox.Show("multi"+i+" " + s[i] + " => " +s[i+1]);
					menuhandle(s[i], s[i+1]);
				}
//				}
			} else if (act == "kbd") {
//				MessageBox.Show("KBD: " + arg);
				KMHook.SendModsUp(15);
				KMHook.SimKeyboard(arg);
			} else if (act == "hk") {
				if (arg.Length > 1) {
					arg = arg.ToLower();
					int x = -1;
					Int32.TryParse(arg[1].ToString(), out x);
					if (x >= 0) {
						if (arg[0]=='s') {
							MahouUI.hk_result = false;
							KMHook.SendModsUp(15);
							if (x <= 6)
								KMHook.SelectionConversion((KMHook.ConvT)x);
							else {
								if (x==7) KMHook.ConvertSelection();
								if (x==8) MMain.mahou.CycleCase(false);
								if (x==9) ShowSelectionTranslation();	
							}
						}
						if (arg[0]=='c') {
							MahouUI.hk_result = false;
							KMHook.SendModsUp(15);
							if(x==0)KMHook.ConvertLast(MMain.c_word);
							if(x==1)ConvertLastLine();
							if(x==2)MMain.mahou.PrepareConvertMoreWords();
						}
						if (arg[0]=='h') {
							if(x==0)MMain.mahou.ToggleVisibility();
							if(x==1)MMain.mahou.Restart();
							if(x==2)MMain.mahou.ExitProgram();
							if(x==3)ToggleSymIgn();
							if(x==4)MMain.mahou.ToggleLangPanel();
							if(x==5)MMain.mahou.ToggleMahou();
							if(x==6)MMain.mahou.ShowContextMenuUnderMouse();
						}
					}
				}
			} else if (act == "ifhk") {
				if (arg.ToLower().StartsWith("y")) {
					multi_continue = hk_result;
				} else {
					Debug.WriteLine("Not IF!");
					multi_continue = !hk_result;
				}
				Debug.WriteLine("Multi_continue set: "+multi_continue);
			} else if (act == "evt") {
				Debug.WriteLine("Event-bind: " + arg);
				var argx = arg.Split(new []{'_'}, 3);
				argx[0] = argx[0].ToLower();
				foreach (var evt in bindable_events) {
					if (Regex.Replace(argx[0], "\\d+", "") == evt) {
						event_bindings.Add(argx[0], () => menuhandle(argx[1], argx[2]));
					}
				}
			} else if (act == "paste") {
				if (MahouUI.ClipBackOnlyText) {
					KMHook.lastClipText = NativeClipboard.GetText();
				} else {
					KMHook.lastClip = NativeClipboard.clip_get();
				}
				var cl = NativeClipboard.GetText();
				if (string.IsNullOrEmpty(cl)) {
					cl = NativeClipboard.GetText(WinAPI.CF_HTMLFORMAT, false);
					if (!string.IsNullOrEmpty(cl)) {
						var st = "<!--StartFragment-->";
						var s = cl.IndexOf(st)+st.Length;
						var e = cl.IndexOf("<!--EndFragment-->");
						cl = cl.Substring(s,e-s);
					}
				} else {
					KMHook.SendModsUp(15);
					KMHook.PasteText(cl);
					KMHook.RestoreClipBoard();
				}
			} else if (act == "snipex") {
				var expr = "";
				foreach(var snex in KMHook.expressions) {
					if (arg.Contains(snex.ToLower())) {
						expr = snex.ToLower();
						break;
					}
				}
				if (expr != "") {
					if (arg.EndsWith(")", StringComparison.InvariantCulture) &&
					    arg.StartsWith(expr+"(", StringComparison.InvariantCulture)) {
						var argn = arg.Substring(expr.Length + 1, arg.Length - expr.Length - 2);
						KMHook.ExecExpression(expr, argn);
					} else {
						Logging.Log(()=>"Expression: " + arg + " missing ( or )", 2);
					}
				} else {
					Logging.Log(()=>"Unknown expression called: " + arg, 2);
				}
			} else if (act == "input") {
				if (!String.IsNullOrEmpty(arg)) {
					KInputs.MakeInput(KInputs.AddString(arg));
				}
			} else {
				MessageBox.Show("Unknown action: " + act, "No such action",MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}
		// To eliminate some performance costs, this variable type and its contents was rewritten.
		// Now it uses default Dictionary to gain hash-lookup speed at execution, instead of loop and 
		// lazy string parsing at runtime, parsing now is done only once at settings load.
		public static Dictionary<MHotkey,MHotkeyExtras> tray_hotkeys = new Dictionary<MHotkey,MHotkeyExtras>();
		public static DICT<string,Action> event_bindings = new DICT<string, Action>();
		static ContextMenuStrip MMmenu;
		static void makemenu(string mahoumenu) {
			tray_hotkeys.Clear();
			event_bindings.Clear();
			if (MMmenu == null) {
				MMmenu = new ContextMenuStrip();
			} else {
				MMmenu.Dispose(); MMmenu = null;
				MMmenu = new ContextMenuStrip();
			}
			var mm = Regex.Replace(mahoumenu, "\r?\n", "\n");
			var mmls = mm.Split('\n');
			var mms = new ToolStripMenuItem();
			mms.Text = Program.DisplayName + " · " + ProfileFiles.MenuName;
			foreach (var me in mmls) {
				if (me.StartsWith("||||")) { continue; }
				var mct = Regex.Match(me, "^##(.*)##$", RegexOptions.Multiline);
				if (mct.Groups.Count > 1) {
					mms.Text = mct.Groups[1].Value;
					continue;
				}
				var lc = '\0';
				var type = 0;
				StringBuilder buf, text, act, arg, hotk;
				buf = new StringBuilder();
				text = new StringBuilder();
				act = new StringBuilder();
				arg = new StringBuilder();
				hotk = new StringBuilder();
				int last = 2;
				for (int i = 0; i != me.Length; i++) {
					var c = me[i];
					if ((lc != '\\' && c == '|') || i == me.Length-1) {
						if (type == 0) text = new StringBuilder(buf.ToString());
						if (type == 2 && (!string.IsNullOrEmpty(hotk.ToString()) || string.IsNullOrEmpty(act.ToString()))) {
							act = new StringBuilder(buf.ToString());
					    	last++;
					    }
						if (type == 1) {
							if (buf.ToString().StartsWith("^^"))
								hotk = new StringBuilder(buf.ToString());
							else
								act = new StringBuilder(buf.ToString());
						}
						if (type == last) { arg = new StringBuilder(buf.ToString()).Append(c); }
						if (act.ToString().ToLower() == "multi") {
							arg.Clear().Append(me.Substring(i+1, me.Length-i-1));
							break;
						}
						type++;
						buf.Clear();
						lc = c;
						continue;
					}
					buf.Append(c);
					lc = c;
				}
				arg = arg.Replace("\\|", "|");
				if (!string.IsNullOrEmpty(hotk.ToString())) {
					var hk = Hotkey.tray_hk_parse(hotk.ToString());
					if (tray_hotkeys.ContainsKey(hk)) {
						Logging.Log(()=> "[" + ProfileFiles.MenuName + "] Redefining hotkey: " + hotk + " with: " + act+"|"+arg + " was: " + tray_hotkeys[hk].MMExpr, 2);
						tray_hotkeys[hk] = new MHotkeyExtras(() => menuhandle(act.ToString(), arg.ToString()),
					                                       act+"|"+arg, hk.Double, hk.DoubleTimeout);
					} else {
						tray_hotkeys.Add(hk, new MHotkeyExtras(() => menuhandle(act.ToString(), arg.ToString()),
					                                       act+"|"+arg, hk.Double, hk.DoubleTimeout));
					}
					var d = Hotkey.tray_hk_is_double(hotk.ToString());
					Debug.WriteLine("hotk: " + hotk + d.Item1);
					if(d.Item1) {
						if (hotk.ToString().Contains("((")) {
							hotk = hotk.Replace("((", "~")
								.Replace("))", "ms [")
								.Replace("&&", "] => ");
					    } else {
							hotk = hotk.Replace("&&", "] => ~250ms [");
					    }
						if (hotk.ToString().EndsWith("[")) {
							hotk.Append(d.Item3);
						}
					}
					text.Append("    [")
						.Append(Regex.Replace(hotk.Replace("^^", "").ToString(), "((^|\\+|\\[)[lr]?.)", m => m.ToString().ToUpper()))
						.Append("]");
				}
				var acts=act.ToString();
				if (acts == "evt") {
					menuhandle(acts, arg.ToString());
					continue;
				}
				if (acts.ToLower() == "dir") {
					try {
						var argts = arg.ToString();
						string dir = argts, allow_types = ".*";
						int maxd = 10, maxentries = 25;
						if (argts.Contains(">")) {
							var spl = argts.Split(new []{'>'});
							if (spl.Length >=1) {
								dir = spl[0];
							} 
							if (spl.Length >=2) {
								var t = spl[1];
								if (t.Contains("&")) {
									var splspl = t.Split(new [] {'&'});
									t = splspl[0];
									Int32.TryParse(splspl[1], out maxentries);
								}
								Int32.TryParse(t, out maxd);
							}
							if (spl.Length >=3) {
								allow_types = spl[2];
							}
						}
						dir = Environment.ExpandEnvironmentVariables(dir);
						if (Directory.Exists(dir)) {
							var mmd = new ToolStripMenuItem(text.ToString(),null);
							dirparser(ref mmd, dir, maxd, allow_types, maxentries);
							mms.DropDownItems.Add(mmd);
							var mmd2 = new ToolStripMenuItem(text.ToString(),null);
							dirparser(ref mmd2, dir, maxd, allow_types, maxentries);
							MMmenu.Items.Add(mmd2);
						}
					} catch(Exception e) {
						Debug.WriteLine(e.Message + e.StackTrace);
						Logging.Log(()=>ProfileFiles.MenuName + " > DIR error: " + e.Message + e.StackTrace, 1);
					}
					continue;
				}
				mms.DropDownItems.Add(new ToolStripMenuItem(text.ToString(),null,(_,__) =>
				                                            menuhandle(act.ToString(), arg.ToString())));
				MMmenu.Items.Add(new ToolStripMenuItem(text.ToString(),null,(_,__) =>
		                                                    menuhandle(act.ToString(), arg.ToString())));
			}
			var wfm = new Timer();
			wfm.Interval = 1000;
			wfm.Tick += (x,xx) => {
				if (MMain.mahou != null) {
					List<ToolStripMenuItem> lastitems = new List<ToolStripMenuItem>();
					for(var i = 0; i != MMain.mahou.icon.trIcon.ContextMenuStrip.Items.Count; i++) {
						if (mms.Text == MMain.mahou.icon.trIcon.ContextMenuStrip.Items[i].Text) continue;
						lastitems.Add((ToolStripMenuItem)MMain.mahou.icon.trIcon.ContextMenuStrip.Items[i]);
					}
					MMain.mahou.icon.trIcon.ContextMenuStrip.Items.Clear();
					MMain.mahou.icon.trIcon.ContextMenuStrip.Items.Add(mms);
					MMain.mahou.icon.trIcon.ContextMenuStrip.Items.AddRange(lastitems.ToArray());
					wfm.Stop();
					wfm.Dispose();
				}
			};
			wfm.Start();
		}
		static string GetShortcutTarget(string file) {
		    try {
		        if (Path.GetExtension(file).ToLower() != ".lnk") {
		            throw new Exception("Supplied file must be a .LNK file");
		        }
		        FileStream fileStream = File.Open(file, FileMode.Open, FileAccess.Read);
		        using (BinaryReader fileReader = new BinaryReader(fileStream)) {
		            fileStream.Seek(0x14, SeekOrigin.Begin);     // Seek to flags
		            uint flags = fileReader.ReadUInt32();        // Read flags
		            if ((flags & 1) == 1) {                      // Bit 1 set means we have to
		                                                         // skip the shell item ID list
		                fileStream.Seek(0x4c, SeekOrigin.Begin); // Seek to the end of the header
		                uint offset = fileReader.ReadUInt16();   // Read the length of the Shell item ID list
		                fileStream.Seek(offset, SeekOrigin.Current); // Seek past it (to the file locator info)
		            }
		 
		            long fileInfoStartsAt = fileStream.Position; // Store the offset where the file info
		            // structure begins
		            uint totalStructLength = fileReader.ReadUInt32(); // read the length of the whole struct
		            fileStream.Seek(0xc, SeekOrigin.Current); // seek to offset to base pathname
		            uint fileOffset = fileReader.ReadUInt32(); // read offset to base pathname
		            // the offset is from the beginning of the file info struct (fileInfoStartsAt)
		            fileStream.Seek((fileInfoStartsAt + fileOffset), SeekOrigin.Begin); // Seek to beginning of
		            // base pathname (target)
		            long pathLength = (totalStructLength + fileInfoStartsAt) - fileStream.Position - 2; // read
		            // the base pathname. I don't need the 2 terminating nulls.
		            char[] linkTarget = fileReader.ReadChars((int) pathLength); // should be unicode safe
		            var link = new string(linkTarget);
		 
		            int begin = link.IndexOf("\0\0");
		            if (begin > -1) {
		                int end = link.IndexOf("\\\\", begin + 2) + 2;
		                end = link.IndexOf('\0', end) + 1;
		 
		                string firstPart = link.Substring(0, begin);
		                string secondPart = link.Substring(end);
		 
		                return firstPart + secondPart;
		            } else {
		                return link;
		            }
		        }
		    } catch {
		        return "";
		    }
		}
		public static string GetLnkTarget(string lnkpath) {
 			Type t = Type.GetTypeFromCLSID(new Guid("72C24DD5-D70A-438B-8A42-98424B88AFB8")); //Windows Script Host Shell Object
 			dynamic shell = Activator.CreateInstance(t);
 			string outpath = lnkpath;
 			try {
 				var lnk = shell.CreateShortcut(lnkpath);
 				try {
 					outpath = lnk.TargetPath;
 				} finally {
 					Marshal.FinalReleaseComObject(lnk);
 				}
			} finally {
				Marshal.FinalReleaseComObject(shell);
 			}
 			return outpath;
		}
		public static Icon GetPathIcon(string filepath, bool small = true) {
            Icon clone;
            WinAPI.SHGFI_Flag flags;
            WinAPI.SHFILEINFO shinfo = new WinAPI.SHFILEINFO();
            if (small) {
                flags = WinAPI.SHGFI_Flag.SHGFI_ICON | WinAPI.SHGFI_Flag.SHGFI_SMALLICON;
            }
            else {
                flags = WinAPI.SHGFI_Flag.SHGFI_ICON | WinAPI.SHGFI_Flag.SHGFI_LARGEICON;
            }
            if (WinAPI.SHGetFileInfo(filepath, 0, ref shinfo, Marshal.SizeOf(shinfo), flags) == 0) {
                throw (new FileNotFoundException());
            }
            Icon tmp = Icon.FromHandle(shinfo.hIcon);
            clone = (Icon)tmp.Clone();
            tmp.Dispose();
            if (!WinAPI.DestroyIcon(shinfo.hIcon))
            {
                return clone;
            }
            return clone;
        }
		static Dictionary<string, Image> file_icons_cache = new Dictionary<string, Image>();
		static void dirparser(ref ToolStripMenuItem root, string dir, int max_depth, string allow_types, int maxentries, int this_depth=-1) {
			Debug.WriteLine("parsing: " +dir);
			if (this_depth == -1) { this_depth = 0; }
			if (this_depth > max_depth) { return; }
			var dirs = Directory.EnumerateDirectories(dir);
			var fils = Directory.EnumerateFiles(dir);
			var fidis = new List<string>();
			foreach(var d in dirs) {
				fidis.Add("D^"+d);
			}
			foreach(var f in fils) {
				fidis.Add("F^"+f);
			}
			fidis.Sort();
			int e = 0;
			List<ToolStripMenuItem> _files = new List<ToolStripMenuItem>();
			foreach (var fidi in fidis) {
				if (e>=maxentries) { break; }
				FileAttributes attr;
				string t = fidi.Substring(0,2);
				var fd =  fidi.Substring(2);
				bool directory = t=="D^";
				string ext = "", n = "";
				if (t=="F^") {
					var inf = new FileInfo(fd);
					attr = inf.Attributes;
					ext = inf.Extension;
					n = inf.Name;
				} else if (directory) {
					var inf = new DirectoryInfo(fd);
					attr = inf.Attributes;
					directory = true;
					n = inf.Name;
				} else { continue; }
				if ((attr & FileAttributes.Hidden) == FileAttributes.Hidden) { continue; }
				if (!directory) {
					if (!string.IsNullOrEmpty(allow_types)) {
						var allowed = allow_types.ToLower().Split(',');
						var lex = ext.ToLower();
						var allow_that = false;
						foreach (var a in allowed) {
							if (a.EndsWith("*") && lex.StartsWith(a.Substring(0,a.Length-2)) ||
							    a.StartsWith("*") && lex.EndsWith(a.Substring(1)) ||
							   	a == lex) {
								allow_that = true;
								break;
							}
						}
						if (!allow_that)
							continue;
					}
				}
				Image img = null;
				if (!directory) {
					var eex = ext;
					var ffd = fd;
					if (ext.ToLower() == ".lnk") {
						ffd = GetLnkTarget(fd); //GetShortcutTarget(fd);
						if (File.Exists(ffd)) {
							eex = new FileInfo(ffd).Extension;
						} else {
							ffd = fd;
						}
						Debug.WriteLine("LNK-Real: " + ffd);
					}
					if (file_icons_cache.ContainsKey(eex)) {
						img = file_icons_cache[eex];
					} else {
						var b = GetPathIcon(ffd).ToBitmap(); //Icon.ExtractAssociatedIcon(ffd).ToBitmap();
						img = Image.FromHbitmap(b.GetHbitmap());
						b.Dispose();
						if (eex != ".exe")
							file_icons_cache[eex] = img;
					}
				} 
				else {
					if (file_icons_cache.ContainsKey("<DIRECTORY>")) {
						img = file_icons_cache["<DIRECTORY>"];
					} else {
				        IntPtr large;
				        IntPtr small;
				        WinAPI.ExtractIconEx("shell32.dll", 3, out large, out small, 1);
				        try { 
				        	var b = Icon.FromHandle(large != IntPtr.Zero ? large : small).ToBitmap();
				        	img = Image.FromHbitmap(b.GetHbitmap());
				        	b.Dispose();
				        }
				        catch (Exception ee) {
				        	Logging.Log(()=>"Can't extract icon..." +ee.Message + ee.StackTrace, 1);
				        }
						file_icons_cache["<DIRECTORY>"] = img;
					}
				}
				var new_root = new ToolStripMenuItem(n,img);
				new_root.MouseDown += (_, __) => __lopen(fd, directory ? "DIR" : ext, __.Button == MouseButtons.Right);
				if (directory) {
					dirparser(ref new_root, fd, max_depth, allow_types, maxentries, this_depth+1);
					root.DropDownItems.Add(new_root);
				} else {
					_files.Add(new_root);
				}
				e++;
			}
			if (_files.Count>0) {
				root.DropDownItems.AddRange(_files.ToArray());
			}
		}
		#endregion
		#region Mahou UI controls events
		void Txt_PDApiKeyTextChanged(object sender, EventArgs e) {
			grb_backup.IsEnabled = txt_PDApiKey.Password != "";
		}
		void Hchk_DARKCheckedChanged(object sender, EventArgs e) {
			ApplySettingsColors();
		}
		void Txt_LCTRLLALTTempLayoutTextChanged(object sender, EventArgs e) {
			var txt = (sender as WpfTextBox);
			if (Regex.IsMatch(txt.Text, @"[^0-9]")) {
				txt.Text = Regex.Replace(txt.Text, @"[^0-9]", "");
				if (txt.Text.Length >0) {
					txt.SelectionStart = txt.Text.Length;
				}
			}
		}
		void Chk_CheckedChanged(object sender, EventArgs e) {
			ToggleDependentControlsEnabledState();
		}
		void chk_EnableSnd_CheckedChanged(object sender, EventArgs e) {
			SoundEnabled = chk_EnableSnd.IsOn;
			ToggleDependentControlsEnabledState();
		}
		void Chk_HKCheckedChanged(object sender, EventArgs e) {
			UpdateHKTemps(sender, e);
			ToggleDependentControlsEnabledState();
		}
		void Chk_AutoStartCheckedChanged(object sender, EventArgs e) {
		}
		void Btn_DebugInfoClick(object sender, EventArgs e) {
			try {
				var debuginfo = new StringBuilder().Append("<details><summary>Text Switcher debug information</summary>\r\n\r\n")
					.Append("<details><summary>Environment info</summary>\r\n\r\n")
					.Append("\r\n- ").Append(Text)
					.Append("\r\n- OS = [").Append(Environment.OSVersion).Append("]")
					.Append("\r\n- x64 = [").Append(Environment.Is64BitOperatingSystem).Append("]")
					.Append("\r\n- .Net = [").Append(Environment.Version).Append("]")
					.Append("\r\n</details>")
					.Append("\r\n" + "<details><summary>All installed layouts</summary>\r\n\r\n");
				foreach (var l in MMain.lcnmid) {
					debuginfo.Append(l).Append("\r\n");
				}
				debuginfo.Append("\r\n</details>")
				.Append("<details><summary>").Append(ProfileFiles.SettingsName).Append("</summary>\r\n\r\n```ini\r\n")
					.Append(Regex.Replace(MMain.MyConfs.GetRawWithoutGroup("[Proxy]"), "PixelDrainAPIKey=.*", ""))
					.Append("\r\n```")
					.Append("\r\n</details>");
				if (File.Exists(Path.Combine(nPath, "snippets.txt")))
					debuginfo.Append("\r\n" + "<details><summary>Snippets</summary>\r\n\r\n```\r\n")
						.Append(File.ReadAllText(Path.Combine(nPath, "snippets.txt"))).Append("\r\n```");
				debuginfo.Append("\r\n</details>");
				if (Directory.Exists(Path.Combine(nPath, "Flags"))) {
					debuginfo.Append("\r\n").Append("<details><summary>Additional flags in Flags directory</summary>\r\n\r\n");
			    	foreach (var flg in Directory.GetFiles(Path.Combine(nPath, "Flags"))) {
						debuginfo.Append("- ").Append(Path.GetFileName(flg)).Append("\r\n");
			    	}
			    	debuginfo.Append("\r\n")
		    			.Append("\r\n</details>");
	             }
				debuginfo.Append("\r\n</details>");
				Clipboard.SetText(debuginfo.ToString());
				var btDgtTxtWas = btn_DebugInfo.Text;
				btn_DebugInfo.Text = MMain.Lang[Languages.Element.DbgInf_Copied];
				tmr.Tick += (_,__) => { 
					btn_DebugInfo.Text = btDgtTxtWas;
					tmr.Stop();
				};
				tmr.Interval = 2000;
				tmr.Start(); 
				Logging.Log(()=>"Debug info copied.");
			}
			catch(Exception er) {
				MessageBox.Show("Error during dgbcopy" + er.StackTrace);
				Logging.Log(()=>"Error during DEBUG INFO copy, details:\r\n" +er.Message +"\r\n"+er.StackTrace);
			}
		}
		void Btn_OKClick(object sender, EventArgs e) {
			if (SaveConfigs()) SetSettingsVisible(false);
		}
		void Btn_ApplyClick(object sender, EventArgs e) {
			SaveConfigs();
		}
		void Btn_CancelClick(object sender, EventArgs e) {
			ToggleVisibility();
			LoadConfigs();
		}
		void Cbb_KeySelectedIndexChanged(object sender, EventArgs e) {
			cbb_Layout1.IsEnabled = cbb_Key1.SelectedIndex != 0;
			cbb_Layout2.IsEnabled = cbb_Key2.SelectedIndex != 0;
			cbb_Layout3.IsEnabled = cbb_Key3.SelectedIndex != 0;
			cbb_Layout4.IsEnabled = cbb_Key4.SelectedIndex != 0;
		}
		void Lsb_HotkeysSelectedIndexChanged(object sender, EventArgs e) {
			UnregisterHotkeys(1);
			UpdateHotkeyControlsSwitch();
			UpdateHotkeyTemps();
			switch (lsb_Hotkeys.SelectedIndex) {
				case 4:
					lbl_HotkeyHelp.Text = MMain.Lang[Languages.Element.TT_ConvertWords];
					break;
				case 5:
					lbl_HotkeyHelp.Text = MMain.Lang[Languages.Element.TT_SymbolIgnore];
					break;
				case 15:
					lbl_HotkeyHelp.Text = MMain.Lang[Languages.Element.TT_ShowSelectionTranslationHotkey];
					break;
				case 17:
					lbl_HotkeyHelp.Text = MMain.Lang[Languages.Element.TT_CycleCase];
					break;
				case 18:
					lbl_HotkeyHelp.Text = MMain.Lang[Languages.Element.TT_CustomConversion];
					break;
				default:
					lbl_HotkeyHelp.Text = "";
					break;
			}
		}
		void Txt_HotkeyKeyDown(object sender, KeyEventArgs e) {
			switch(lsb_Hotkeys.SelectedIndex) {
				case 0:
					WinAPI.UnregisterHotKey(Handle, (int)Hotkey.HKID.ToggleVisibility);
					break;
				case 5:
					WinAPI.UnregisterHotKey(Handle, (int)Hotkey.HKID.ToggleSymbolIgnoreMode);
					break;
				case 12:
					WinAPI.UnregisterHotKey(Handle, (int)Hotkey.HKID.Exit);
					break;
				case 13:
					WinAPI.UnregisterHotKey(Handle, (int)Hotkey.HKID.Restart);
					break;
			}
			txt_Hotkey.Text = HotkeyReadable(e.Modifiers.ToString(), e.KeyCode);
			txt_Hotkey_tempModifiers = e.Modifiers.ToString().Replace(",", " +");
			switch ((int)e.KeyCode) {
				case 16:
				case 17:
				case 18:
					txt_Hotkey_tempKey = 0;
					break;
				default:
					txt_Hotkey_tempKey = (int)e.KeyCode;
					break;
			}
			UpdateHotkeyTemps();
		}
		void Lsb_LangTTAppearenceForListSelectedIndexChanged(object sender, EventArgs e) {
			UpdateLangDisplayControlsSwitch();
			UpdateLangDisplayTemps();
		}
		void Btn_ColorSelectionClick(object sender, EventArgs e) {
			var btn = sender as SettingsButton;
			if (clrd.ShowDialog(SettingsOwner) == DialogResult.OK)
				btn.SwatchColor = clrd.Color;
			UpdateLangDisplayTemps();
		}
		void UpdateLDTemps(object sender, EventArgs e) {
			UpdateLangDisplayTemps();
		}
		void UpdateHKTemps(object sender, EventArgs e) {
			UpdateHotkeyTemps();
		}
		void Btn_LangTTFontClick(object sender, EventArgs e) {
			Btn_FontSelection(sender, e);
			UpdateLangDisplayTemps();
		}
		void Btn_FontSelection(object sender, EventArgs e) {
			var btn = sender as SettingsButton;
			fntd.Font = btn.PreviewFont;
			if (fntd.ShowDialog(SettingsOwner) == DialogResult.OK)
				btn.PreviewFont = fntd.Font;
		}
		void MahouUIDeactivate(object sender, EventArgs e) {
			RegisterHotkeys();
		}
		void MahouUIActivated(object sender, EventArgs e) {
			if (reload_snip) {
				reload_snip = false;
				try {
					if (File.Exists(snipfile))
						txt_Snippets.Text = File.ReadAllText(snipfile);
				} catch (Exception ex) {
					ShowSnippetFileError(ex);
				}
			}
			if (CurrentSettingsPage == tab_hotkeys) {
				UnregisterHotkeys(1);
				ScrlCheck.Stop();
				capsCheck.Stop();
			} else {
				RegisterHotkeys();
				ToggleTimers();
			}
			if (CurrentSettingsPage == tab_autoswitch) {
				if (!SnippetsEnabled) {
					chk_AutoSwitchSpaceAfter.Visibility = chk_AutoSwitch.Visibility = WpfVisibility.Collapsed;
					chk_AutoSwitchSwitchToGuessLayout.IsEnabled = btn_UpdateAutoSwitchDictionary.IsEnabled = txt_AutoSwitchDictionary.IsEnabled = false;
					lbl_AutoSwitchDependsOnSnippets.Visibility = WpfVisibility.Visible;
				} else {
					chk_AutoSwitchSpaceAfter.Visibility = chk_AutoSwitch.Visibility = WpfVisibility.Visible;
					chk_AutoSwitchSwitchToGuessLayout.IsEnabled = btn_UpdateAutoSwitchDictionary.IsEnabled = txt_AutoSwitchDictionary.IsEnabled = true;
					lbl_AutoSwitchDependsOnSnippets.Visibility = WpfVisibility.Collapsed;
					ToggleDependentControlsEnabledState();
				}
			}
		}
		void Txt_AutoSwitchDictionaryTextChanged(object sender, EventArgs e) {
			if (!AutoSwitchDictionaryTooBig && !txt_AutoSwitchDictionary.IsReadOnly)
				AutoSwitchDictionaryRaw = txt_AutoSwitchDictionary.Text;
			if(!as_checking) {
				as_checking = true;
				tmr.Tick += (_, __) => {
					UpdateSnippetCountLabel(AutoSwitchDictionaryRaw, lbl_AutoSwitchWordsCount, false);
					as_checking = false;
					tmr.Dispose(); tmr = new Timer();
				};
				tmr.Interval = 1500;
				tmr.Start();
			}
		}
		void Txt_SnippetsTextChanged(object sender, EventArgs e) {
			if(!snip_checking) {
				snip_checking = true;
				tmr.Tick += (_, __) => {
					UpdateSnippetCountLabel(txt_Snippets.Text, lbl_SnippetsCount);
					snip_checking = false;
					tmr.Dispose(); tmr = new Timer();
				};
				tmr.Interval = 1000;
				tmr.Start();
			}
		}
		void Cbb_TrMethodSelectedIndexChanged(object sender, EventArgs e) {
			TranslatePanel.useGS = (cbb_TrMethod.SelectedIndex == 1) ? true : false;
			TranslatePanel.useNA = (cbb_TrMethod.SelectedIndex == 2) ? true : false;
		}
		void Btn_SelectSndClick(object sender, EventArgs e) {
			CustomSound = txt_CustomSound.Text = SelectGetWavFile().Replace(nPath, ".\\");
			CustomSoundsCheck();
		}
		void Btn_SelectSnd2Click(object sender, EventArgs e) {
			CustomSound2 = txt_CustomSound2.Text = SelectGetWavFile().Replace(nPath, ".\\");
			CustomSoundsCheck();
		}
		void Chk_UseCustomSndCheckedChanged(object sender, EventArgs e) {
			UseCustomSound = chk_UseCustomSnd.IsOn;
			ToggleDependentControlsEnabledState();
		}
		void Chk_UseCustomSnd2CheckedChanged(object sender, EventArgs e) {
			UseCustomSound2 = chk_UseCustomSnd2.IsOn;
			ToggleDependentControlsEnabledState();
		}
		void Txt_CustomSoundTextChanged(object sender, EventArgs e) {
			CustomSound = txt_CustomSound.Text;
			CustomSoundsCheck();
		}
		void Txt_CustomSound2TextChanged(object sender, EventArgs e) {
			CustomSound2 = txt_CustomSound2.Text;
			CustomSoundsCheck();
		}
		void Btn_SoundTest(object sender, EventArgs e) {
			SoundPlay();
		}
		void Btn_Sound2Test(object sender, EventArgs e) {
			SoundPlay(true);
		}
		void Btn_backupClick(object sender, EventArgs e) {
			SyncBackup();
		}
		void Btn_restoreClick(object sender, EventArgs e) {
			SyncRestore();
		}
		bool pctres, pctbkp;
		void PctBkpCopyClick(object sender, EventArgs e) {
			if (!pctbkp) {
				pctbkp = true;
				var t = new Timer();
				t.Tick += (_, ___) => {
					pctBkpCopy.SetImage(Properties.Resources.clip);
					pctbkp = false;
					t.Stop();
					t.Dispose();
				};
				t.Interval = 1800;
				if (!string.IsNullOrEmpty(txt_backupId.Text)) {
					KMHook.RestoreClipBoard(txt_backupId.Text);
					pctBkpCopy.SetImage(Properties.Resources.clipok);
					t.Start();
				} else {
					pctBkpCopy.SetImage(Properties.Resources.cliperr);
					t.Start();
				}
			}
		}
		void PctResPasteClick(object sender, EventArgs e) {
			if (!pctres) {
				pctres = true;
				var t = new Timer();
				t.Tick += (_, ___) => {
					pctResPaste.SetImage(Properties.Resources.clip);
					pctres = false;
					t.Stop();
					t.Dispose();
				};
				t.Interval = 1800;
				var stri = KMHook.GetClipboard(3);
				if (!string.IsNullOrEmpty(stri)) {
					txt_restoreId.Text = stri;
					pctResPaste.SetImage(Properties.Resources.clipok);
					t.Start();
				} else {
					pctResPaste.SetImage(Properties.Resources.cliperr);
					t.Start();
				}
			}
		}
		void Chk_ZxZCheckedChanged(object sender, EventArgs e) {
			ZxZ = chk_ZxZ.IsOn;
		}
		#endregion
		#region Sync
		string[] ReadToBackup(string id, string name, bool chk, bool proxyg = true) {
			var r = "";
			var stat = "";
			var f = name == ProfileFiles.MenuName ? ProfileFiles.ReadMenuPath(nPath) : Path.Combine(nPath, name);
			if (chk) {
				if (!File.Exists(f)) {
					stat += name + " " + MMain.Lang[Languages.Element.Not].ToLower() + " " + MMain.Lang[Languages.Element.Exist].ToLower();
					return new [] {"", stat};
				}
				var fi = new FileInfo(f);
				if (fi.Length >= 400000) 
					stat += name + MMain.Lang[Languages.Element.TooBig];
				try {
					r += "#------>"+id+Environment.NewLine;
					if (name == ProfileFiles.SettingsName && !proxyg)
						r += MMain.MyConfs.GetRawWithoutGroup("[Proxy]");
					else 
						r += File.ReadAllText(f);
					r += Environment.NewLine+"#------>"+id+Environment.NewLine;
				} catch (Exception e) {
					stat += name  + ": " + MMain.Lang[Languages.Element.CannotBe].ToLower() + " " + MMain.Lang[Languages.Element.Readen].ToLower() + e.Message;
				}
			}
			return new []{r, stat};
		}
		string WriteRestoreFiles(string raw, bool mini, bool stxt, bool htxt, bool ttxt, bool proxyg = true, bool mm = false) {
			var stat = "";
			var t = raw.Replace("\r", "");
			var ll = t.Split('\n');
			var bb = new [] { mini, stxt, htxt, ttxt, mm };
			var tn="dummy";
			var st = false;
			var d = new Dictionary<string, string>();
			for (var i = 0; i != ll.Length-1; i++) {
				var l = ll[i];
				var cont = false;
				var end = false;
				if (st) {
					if (i+1 <= ll.Length-1) {
						var lz = ll[i+1];
						if (lz.StartsWith(SYNC_SEP, StringComparison.InvariantCulture)) {
							if (lz == SYNC_SEP+tn) {
								end = true;
							}
						}
					}
				}
				if (l.StartsWith(SYNC_SEP, StringComparison.InvariantCulture)) {
					foreach (var type in SYNC_TYPES) {
						if (l == SYNC_SEP+type) {
							if (tn == type) 
								tn = "dummy";
							else {
								tn=type;
								st=true;
								cont=true;
							}
						}
					}
				}
				if (cont) continue;
				var ln = l + ((i == ll.Length-2||end) ? "" : Environment.NewLine);
				if (d.ContainsKey(tn)) {
					var va = d[tn];
					d[tn] = va+ln;
				} else 
					d.Add(tn, ln);
			}
			var OK = "";
			var ERR = "";
			for (var i = 0; i != bb.Length; i++) {
				var b = bb[i];
				var ty = SYNC_TYPES[i];
				if (b) {
					if (d.ContainsKey(ty)) {
						try {
							if (ty == "ini") {
								if (!proxyg) 
									MMain.MyConfs._INI.Raw = MMain.MyConfs.GetRawWithoutGroup("[Proxy]", d[ty]);
								else
									MMain.MyConfs._INI.Raw = d[ty];
							}
							var f = Path.Combine(nPath, SYNC_NAMES[i]);
							Debug.WriteLine("Writing: " +f);
							File.WriteAllText(f, d[ty]);
							OK += " " + SYNC_NAMES[i];
						} catch (Exception e) {
							stat += ty + ": " + e.Message + Environment.NewLine;
						}
					} else {
						ERR += " " + SYNC_NAMES[i];
					}
				}
			}
			stat += "OK:" + OK + (ERR != "" ? (Environment.NewLine +  "ERR:" + ERR) : "");
			return stat;
		}
		public static Random rand = new Random();
		public static string GetRandomString(int length) {
		    const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
		    var s = "";
		    for (int i = 0; i < length; i++)
		    	s+= chars[rand.Next(chars.Length)];
		    return s;
		}
		string Safify(string input) {
			var chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-+";
			if (string.IsNullOrEmpty(input)) return input;
			int half = chars.Length / 2; // 32
	        var result = new StringBuilder(input.Length);
	        foreach (char c in input) {
	            int index = chars.IndexOf(c);
	            if (index != -1) {
	                // Shift by 32, wrap around using modulo 64
	                var ni = (index + half) % chars.Length;
	                result.Append(chars[ni]);
	            }
	            else {
	                // Leave characters outside the set (like spaces/punctuation) unchanged
	                result.Append(c);
	            }
	        }
	        return result.ToString();
		}
		string SyncUploadPD(string content) {
	        try {
				var fname = "TextSwitcher-Sync."+GetRandomString(8)+".txt";
				Console.WriteLine("fname:" + fname);
	            string boundary = "----------------------------" + DateTime.Now.Ticks.ToString("x");
	            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(SYNC_HOST3);
				if (!String.IsNullOrEmpty(txt_ProxyServerPort.Text)) {
					req.Proxy = MakeProxy();
				}
	            req.ContentType = "multipart/form-data; boundary=" + boundary;
	            req.Method = "POST";
	            req.KeepAlive = true;
	            req.Headers["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes(":" + txt_PDApiKey.Password));
			            req.UserAgent = "TextSwitcher/" + Program.DisplayVersion;
		        var form = Encoding.UTF8.GetBytes("\n--" + boundary + "\n" +
	                                              "Content-Disposition: form-data; name=\"file\"; filename="+fname+"\n" +
		                                		  "Content-Type: application/octet-stream\n\n" +
		                                		  content + "\n--" + boundary + "--");
	            req.ContentLength = form.Length;
	            using (var rs = req.GetRequestStream()) {
	                rs.Write(form, 0, form.Length);
	            }
	            using (var r = req.GetResponse()) {
	                var rs = r.GetResponseStream();
	                var sr = new StreamReader(rs);
	                var str = sr.ReadToEnd();
	                sr.Dispose();
	                return trimlr(new Auri(str)["id"]);
	            }
	        }
	        catch (WebException ex) {
	            using (WebResponse r = ex.Response) {
	                using (var sr = new StreamReader(r.GetResponseStream()))
	                    return sr.ReadToEnd();
	
	            }
	        }
		}
		string SyncUploadZxZ(string content) {
	        try {
				var fname = "TextSwitcher-Sync."+GetRandomString(8)+".txt";
				Console.WriteLine("fname:" + fname);
	            string boundary = "----------------------------" + DateTime.Now.Ticks.ToString("x");
	            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(SYNC_HOST2);
				if (!String.IsNullOrEmpty(txt_ProxyServerPort.Text)) {
					req.Proxy = MakeProxy();
				}
	            req.ContentType = "multipart/form-data; boundary=" + boundary;
	            req.Method = "POST";
	            req.KeepAlive = true;
			            req.UserAgent = "TextSwitcher/" + Program.DisplayVersion;
		        var form = Encoding.UTF8.GetBytes("\n--" + boundary + "\n" +
	                                              "Content-Disposition: form-data; name=\"file\"; filename="+fname+"\n" +
		                                		  "Content-Type: application/octet-stream\n\n" +
		                                		  content + "\n--" + boundary + "--");
	            req.ContentLength = form.Length;
	            using (var rs = req.GetRequestStream()) {
	                rs.Write(form, 0, form.Length);
	            }
	            using (var r = req.GetResponse()) {
	                var rs = r.GetResponseStream();
	                var sr = new StreamReader(rs);
	                var str = sr.ReadToEnd();
	                sr.Dispose();
	                return str;
	            }
	        }
	        catch (WebException ex) {
	            using (WebResponse r = ex.Response) {
	                using (var sr = new StreamReader(r.GetResponseStream()))
	                    return sr.ReadToEnd();
	
	            }
	        }
		}
		string SyncUploadHB(byte[] data, ref StringBuilder stat) {
			using (var wc = new WebClient()) {
				if (!String.IsNullOrEmpty(txt_ProxyServerPort.Text)) {
					wc.Proxy = MakeProxy();
				}
				wc.Encoding = Encoding.UTF8;
				try {
					var r = wc.UploadData(new Uri(SYNC_HOST+"/documents"), "POST", data);
					return Regex.Match(Encoding.UTF8.GetString(r), "^[{].key.:.(.+).[}]$").Groups[1].Value;
				} catch (Exception e) { 
					stat.Clear().Append(e.Message);
					if (data.Length >= 400000) 
						stat.Append(MMain.Lang[Languages.Element.TooBig]);
				}
			}
			return "";
		}
		void SyncBackup() {
			string id = "";
			var rawtext = new StringBuilder();
			var bb = new [] { chk_Mini.IsOn, chk_Stxt.IsOn, chk_Htxt.IsOn, chk_Ttxt.IsOn, chk_Mmm.IsOn };
			var stat = new StringBuilder("OK");
			for (int i = 0; i!= SYNC_NAMES.Length; i++) {
				var r = ReadToBackup(SYNC_TYPES[i], SYNC_NAMES[i], bb[i], chk_andPROXY.IsOn);
				rawtext.Append(r[0]);
				if (r[1] != "") {
					stat.Append(Environment.NewLine).Append(r[1]);
				}
			}
			Debug.WriteLine("Rawtext: " +rawtext);
//			if (!ZxZ)
//				id = SyncUploadHB(Encoding.UTF8.GetBytes(rawtext.ToString()), ref stat);
//			else
//				id = SyncUploadZxZ(rawtext.ToString());
			id = SyncUploadPD(rawtext.ToString());
			Debug.WriteLine("id:"+id);
			txt_backupId.Text = id; //(ZxZ ? "" : (SYNC_HOST + "/")) + id;
			MMain.MyConfs.Write("Sync", "BLast", txt_backupId.Text);
			txt_backupId.IsEnabled = true;
			txt_backupStatus.Text = stat.ToString();
			txt_backupStatus.Visibility = WpfVisibility.Visible;
		}
		void SyncRestore() {
			var id = txt_restoreId.Text;
			var stat = "";
			if (!string.IsNullOrEmpty(id)) {
//				if (!ZxZ) {
//					var raw = SYNC_HOST+"/raw";
//					if (id.StartsWith("http", StringComparison.InvariantCulture)) {
//						if (!id.StartsWith(raw, StringComparison.InvariantCulture) || id.Contains("hastebin.com")) {
//							var p = id.Split('/');
//							var l = p[p.Length-1];
//							if (string.IsNullOrEmpty(l))
//								l = p[p.Length-2];
//							id = raw + "/" + l;
//						}
//					} else {
//						if (id.Length >= 32) {
//							stat = MMain.Lang[Languages.Element.UnknownID];
//						} else 
//							id = raw + "/" + id;
//					}
//				}
				id = SYNC_HOST3+"/"+id;
				Debug.WriteLine("id:" + id);
				var d = "";
				if (!string.IsNullOrEmpty(id)) {
					using (var wc = new WebClient()) {
						if (!String.IsNullOrEmpty(txt_ProxyServerPort.Text)) {
							wc.Proxy = MakeProxy();
						}
						wc.Encoding = Encoding.UTF8;
						try {
							d = Encoding.UTF8.GetString(wc.DownloadData(new Uri(id)));
						} catch (Exception e) { 
							stat = e.Message;
						}
					}
				}
				Debug.WriteLine(d);
				if (!string.IsNullOrEmpty(d)) {
					stat += WriteRestoreFiles(d, chk_rMini.IsOn, chk_rStxt.IsOn, chk_rHtxt.IsOn, chk_rTtxt.IsOn, chk_andPROXY2.IsOn, chk_rMmm.IsOn);
					MMain.MyConfs.Write("Sync", "BLast", txt_backupId.Text);
					MMain.MyConfs.Write("Sync", "RLast", txt_restoreId.Text);
				}
				LoadConfigs();
			} else { 
				stat =  MMain.Lang[Languages.Element.EnterID];
			}
			txt_restoreStatus.Text = stat;
			txt_restoreStatus.Visibility = WpfVisibility.Visible;
		}
		void SetBools(string bools, char sep, out bool mini, out bool stxt, out bool htxt, out bool ttxt, out bool ptxt, out bool mmm) {
			var s = bools.Split(sep);
			mini = boo(s[0]);
			stxt = boo(s[1]);
			htxt = boo(s[2]);
			ttxt = boo(s[3]);
			try {
				ptxt = boo(s[4]);
			} catch {
				ptxt = false;
			}
			try {
				mmm = boo(s[5]);
			} catch {
				mmm = false;
			}
		}
		bool boo(string s) {
			int i = 0;
			bool b;
			bool.TryParse(s, out b);
			int.TryParse(s, out i);
			if (i > 0) 
				return true;
			return b;
		}
		int bin(bool b) {
			if (b)
				return 1;
			return 0;
		}
		void Txt_SnippetsKeyDown(object sender, System.Windows.Input.KeyEventArgs e) {
			var key = SettingsControls.CaptureKey(e);
			if (!key.Control || (key.KeyCode != Keys.OemQuestion && key.KeyCode != Keys.K)) return;
			var editor = (WpfTextBox)sender;
			int start = editor.SelectionStart, length = editor.SelectionLength;
			string text = ToggleSnippetComments(editor.Text, ref start, ref length);
			editor.BeginChange();
			try {
				editor.SelectAll();
				editor.SelectedText = text;
				editor.Select(start, length);
			} finally {
				editor.EndChange();
			}
			e.Handled = true;
		}

		static string ToggleSnippetComments(string text, ref int start, ref int length) {
			// Captured separators keep the original line endings, including a final empty line.
			var parts = Regex.Split(text, "(\\r\\n|\\r|\\n)");
			int end = start + length;
			int offset = 0, startDelta = 0, endDelta = 0;
			for (int i = 0; i < parts.Length && offset <= end; i += 2) {
				string line = parts[i];
				int next = offset + line.Length + (i + 1 < parts.Length ? parts[i+1].Length : 1);
				if (start < next) {
					bool remove = line.StartsWith("#", StringComparison.Ordinal);
					int delta = remove ? -1 : 1;
					parts[i] = remove ? line.Substring(1) : "#" + line;
					if (start > offset || (length == 0 && !remove)) startDelta += delta;
					endDelta += delta;
				}
				offset = next;
			}
			string result = string.Concat(parts);
			start = Math.Min(result.Length, Math.Max(0, start + startDelta));
			if (length != 0) length = Math.Max(0, Math.Min(result.Length, end + endDelta) - start);
			return result;
		}
		#endregion
	}
}
