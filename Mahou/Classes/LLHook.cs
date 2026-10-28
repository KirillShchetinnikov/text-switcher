using System;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Collections.Concurrent;

namespace Mahou {
	/// <summary>
	/// Low level hook.
	/// </summary>
	public static class LLHook {
		public static DICT<Keys,Keys> redefines = new DICT<Keys, Keys>(/*
			new []{Keys.CapsLock}, 
			new []{Keys.F18}*/);
		public static List<string> redefines_excl_mods = new List<string>()/*{"all"}*/;
		public static bool _ACTIVE = false;
		public static IntPtr _LLHook_ID = IntPtr.Zero;
		public static WinAPI.LowLevelProc _LLHook_proc = LLHook.Callback;
		static bool alt, alt_r, shift, shift_r, ctrl, ctrl_r, win, win_r;
		static Action dhk_tray_act;
		static string dhk_tray_hk, dhk_tray_hk_real;
		static bool dhk_tray_wait, restarter_running = false;
		static Timer dhk_timer, restarter;
		public static void Set() {
			if (!MahouUI.ENABLED) return;
			if (_LLHook_ID != IntPtr.Zero)
				UnSet();
			using (Process currProcess = Process.GetCurrentProcess())
				using (ProcessModule currModule = currProcess.MainModule)
					_LLHook_ID = WinAPI.SetWindowsHookEx(WinAPI.WH_KEYBOARD_LL, _LLHook_proc, 
					                                     WinAPI.GetModuleHandle(currModule.ModuleName), 0);
			if (_LLHook_ID == IntPtr.Zero)
				Logging.Log(()=>"Registering LLHook failed: " + Marshal.GetLastWin32Error(), 1);
			if (restarter != null) {
				restarter.Stop();
				restarter.Dispose();
			}
			restarter = new Timer();
			restarter.Interval = 5000;
			restarter.Tick += (_, __) => { Logging.Log(()=>"Planed LLHook restart"); restarter_running = true; Set(); };
			if (!restarter_running) {
				restarter.Start();
			}
		}
		public static void UnSet() {
			var r = WinAPI.UnhookWindowsHookEx(_LLHook_ID);
			if (r)
				_LLHook_ID = IntPtr.Zero;
			else 
				Logging.Log(()=>"BAD! LLHook unregister failed: " + System.Runtime.InteropServices.Marshal.GetLastWin32Error(), 1);
			if (restarter_running) {
				restarter.Stop();
				restarter.Dispose();
				restarter_running = false;
			}
		}
		public static bool[] LMod_act = {false,false,false,false};
		public static uint[] LMod_layout_pre = {0,0,0,0};
		public static bool LMod(Keys k, IntPtr wp) {
			var br = false;
			if (MahouUI.Layout1ModifierKey == 0 && MahouUI.Layout2ModifierKey == 0 &&
			    MahouUI.LayoutDModifierKey == 0 && MahouUI.LayoutSModifierKey == 0) return br;
			Keys[] x = null;
			try {
				x = new[]{(Keys)MahouUI.Layout1ModifierKey, (Keys)MahouUI.Layout2ModifierKey, (Keys)MahouUI.LayoutDModifierKey, (Keys)MahouUI.LayoutSModifierKey};
			} catch(Exception e) { Logging.Log(()=>"LMod error:" + e.Message); return br; }
			for (int i = 0; i != 4; i++) {
				if (k == x[i]) {
					if ((wp == (IntPtr)WinAPI.WM_KEYDOWN ||
					     wp == (IntPtr)WinAPI.WM_SYSKEYDOWN) && !LMod_act[i]) {
						LMod_act[i] = true;
						LMod_layout_pre[i] = MahouUI.UseJKL ? MahouUI.currentLayout : Locales.GetCurrentLocale();
						Debug.WriteLine("pre layout saved:" + LMod_layout_pre[i] + " key: " + k);
						KMHook.ChangeToLayout(Locales.ActiveWindow(), i == 0 ? MahouUI.MAIN_LAYOUT1 : 
						                      						  i == 1 ? MahouUI.MAIN_LAYOUT2 : 
						                      						  i == 2 ? 
							(LMod_layout_pre[i] == MahouUI.MAIN_LAYOUT1 ? MahouUI.MAIN_LAYOUT2 : MahouUI.MAIN_LAYOUT1) :
							MahouUI.LayoutSModifierLayout); // i=3
					} else if ((wp == (IntPtr)WinAPI.WM_KEYUP ||
				         	    wp == (IntPtr)WinAPI.WM_SYSKEYUP) && LMod_act[i]){
						LMod_act[i] = false;
						KMHook.ChangeToLayout(Locales.ActiveWindow(), LMod_layout_pre[i]);
						Debug.WriteLine("pre layout restore:" + LMod_layout_pre[i]);
						LMod_layout_pre[i] = 0;
					}
					br = true;
				}
			}
			return br;
		}
		public static IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam) {
			if (MMain.mahou == null || nCode < 0) return WinAPI.CallNextHookEx(_LLHook_ID, nCode, wParam, lParam);
			if (KMHook.ExcludedProgram() && !MahouUI.ChangeLayoutInExcluded) 
				return WinAPI.CallNextHookEx(_LLHook_ID, nCode, wParam, lParam);
			var KK = (WinAPI.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(WinAPI.KBDLLHOOKSTRUCT));
			if (KK.ExtraInfo == KMHook.SimulationKey || KK.ExtraInfo == ReplayKey) {
				Logging.Log(()=>"[LLHook] Ignored key due to extrainfo: " + KK.ExtraInfo.ToUInt32().ToString("X") + " Key: " + (Keys)KK.Vk + " MSG: " + wParam);
				return WinAPI.CallNextHookEx(_LLHook_ID, nCode, wParam, lParam);
			}
			// Race-condition fix: a correction (word backspace+retype/paste) is in flight and
			// really did block real input this time (BlockInput succeeded) -- capture this genuine
			// keystroke instead of letting the OS silently drop it, and play it back right after
			// the block lifts, so fast typing across the correction no longer loses characters.
			if (KInputs.BlockingInput && KK.Vk != (uint)Keys.Space && KK.Vk != (uint)Keys.LControlKey) {
				// Space itself is excluded: it's the key that triggered this very correction, its
				// own tail keyup carries nothing worth replaying and would only be a phantom event.
				CaptureRealKey(KK, wParam);
				return WinAPI.CallNextHookEx(_LLHook_ID, nCode, wParam, lParam);
			}
			var vk = Marshal.ReadInt32(lParam);
			var Key = (Keys)vk;
			if (MahouUI.BlockAltUpNOW) {
				if ((wParam == (IntPtr)WinAPI.WM_SYSKEYUP || wParam == (IntPtr)WinAPI.WM_KEYUP) && 
				    (Key == Keys.LMenu || Key == Keys.RMenu || Key == Keys.Menu)) {
					Debug.WriteLine("ihihihihihihihih-hihih-hi blocked alt :)))))");
					MahouUI.BlockAltUpNOW = false;
					return(IntPtr)1;
				}
			}
			SetModifs(Key, wParam);
			uint MSG = (uint)wParam;
			if (MSG == WinAPI.WM_SYSKEYDOWN || MSG == WinAPI.WM_KEYDOWN) {
				KMHook.KeyboardState[vk] = true;
			} else if (MSG == WinAPI.WM_SYSKEYUP || MSG == WinAPI.WM_KEYUP) {
				KMHook.KeyboardState[vk] = false;
			}
			Debug.WriteLine("--------------------------------->Key" + (Keys)vk + " down: " + KMHook.KeyboardState[vk]);
			if ((alt || alt) && (shift || shift_r) && Key == Keys.Tab) { // mysterious Alt+Shift+Tab, sends Shift Up before Tab down!?
				KMHook.skip_kbd_events++;
			}
			#region Redefines
			if (redefines.len > 0) {
				var modsstr = KMHook.GetModsStr(ctrl,ctrl_r,shift,shift_r,alt,alt_r,win,win_r).Replace("+"," ").Replace("  ", "").ToLower();
				for (int i = 0; i != redefines.len; i++) {
					if (Key == redefines[i].k) {
						Logging.Log(()=>"[REDEF] > Redefined: " + redefines[i].k + " => " + redefines[i].v);
						var rli = redefines_excl_mods[i].ToLower();
						var redy = true;
						if (rli == "all" && !(!shift && !alt && !ctrl && !win && !shift_r && !alt_r && !ctrl_r && !win_r)) {
							redy = false;
						} else {
							var srli = rli.Split(' ');
							for (int y = 0; y != srli.Length; y++) {
								if (!String.IsNullOrEmpty(srli[y]) && modsstr.Contains(srli[y])) {
									Logging.Log(()=>"[REDEF] > Contains the modifier: " + srli[y]);
									redy = false;
									break;
								}
							}
						}
						if (redy) {
							KMHook.KeybdEvent(redefines[i].v, (wParam.ToInt32() == WinAPI.WM_KEYDOWN || wParam.ToInt32() == WinAPI.WM_SYSKEYDOWN) ? 0 : 2);
							return (IntPtr)1;
						} else {
							Logging.Log(()=>"[REDEF] > Redefine cancelled: by mods: "+ redefines_excl_mods[i] + " ("+modsstr+")");
						}
					}
				}
			}
			#endregion
			#region Test hold-layout
			if (LMod(Key, wParam)) {
				return (IntPtr)1;
			}
			#endregion
			#region Mahou.mm Tray Hotkeys
			var x = new Tuple<bool, bool, bool, bool, bool, bool, bool, Tuple<bool, int>>(alt, alt_r, shift, shift_r, ctrl, ctrl_r, win, new Tuple<bool, int>(win_r, vk));
//				Debug.WriteLine("x_hk: " + Hotkey.tray_hk_to_string(x));
//				Debug.WriteLine("dhk_wait: " +dhk_tray_wait);
//				Debug.WriteLine("dhk_hk: " +dhk_tray_hk);
			if (dhk_tray_wait) {
				var hk = Hotkey.tray_hk_parse(dhk_tray_hk);
				var UpOrDown = OnUpOrDown((Keys)hk.Rest.Item2, wParam);
				if (UpOrDown) {
					var eq = Hotkey.cmp_hotkey(hk, x);
	//				Debug.WriteLine("dhk_eq: "+eq);
					if (eq) {
						Logging.Log(()=>"[TR_HK] > Executing action of (double)hotkey: " + dhk_tray_hk_real	+ " on second hotkey: " + dhk_tray_hk);
						KMHook.SendModsUp(15, false, true); // less overkill when whole hotkey is being hold
						KMHook.DoSelf(dhk_tray_act, "tray_hotkeys_double");
						dhk_unset();
						KMHook.RePress();
						return(IntPtr)1;
					}
				}
			} else {
				for (int i = 0; i != MahouUI.tray_hotkeys.len; i++) {
					var hk = Hotkey.tray_hk_parse(MahouUI.tray_hotkeys[i].k);
					var UpOrDown = OnUpOrDown((Keys)hk.Rest.Item2, wParam);
					Debug.WriteLine((UpOrDown ? "UP":"DOWN") + " key: " +Key);
					if (UpOrDown) {
						if (Hotkey.cmp_hotkey(hk, x)) {
							var d = Hotkey.tray_hk_is_double(MahouUI.tray_hotkeys[i].k);
							if (d.Item1) {
								KMHook.StoreCurrentModifiers();
								dhk_tray_wait = true;
								dhk_tray_hk = d.Item3;
								dhk_tray_act = MahouUI.tray_hotkeys[i].v.Item1;
								dhk_tray_hk_real = MahouUI.tray_hotkeys[i].k;
								if (dhk_timer != null){
									dhk_timer.Stop();
									dhk_timer.Dispose();
								}
								dhk_timer = new Timer();
								dhk_timer.Interval = d.Item2;
								dhk_timer.Tick += (_, __) => { Debug.WriteLine("Unset timer dhk! "+dhk_timer.Interval+"ms"); dhk_unset(); dhk_timer.Stop(); dhk_timer.Dispose(); };
								dhk_timer.Start();
							} else {
								KMHook.StoreCurrentModifiers();
								KMHook.ClearModifiers();
								Logging.Log(()=>"[TR_HK] > Executing action of hotkey: " + MahouUI.tray_hotkeys[i].k );
								dhk_unset();
								if (MahouUI.tray_hotkeys[i].v.Item2.Contains("hk|c") || MahouUI.tray_hotkeys[i].v.Item2.Contains("hk|s")) {
									var altl = ((hk.Item1 || hk.Rest.Item2 == (int)Keys.LMenu) && !hk.Item2 && // l alt not r alt
									    !hk.Item3 && !hk.Item4 &&
									    !hk.Item5 && !hk.Item6 &&
										!hk.Item7 && !hk.Rest.Item1);
									var altr = (!hk.Item1 && (hk.Item2 || hk.Rest.Item2 == (int)Keys.RMenu) &&
									    !hk.Item3 && !hk.Item4 &&
									    !hk.Item5 && !hk.Item6 &&
									    !hk.Item7 && !hk.Rest.Item1);
									if (altl || altr) {
										if (Locales.ActiveWindowClassName(40).Contains("Chrome_WidgetWin")) {
											MahouUI.chrome_window_alt_fix();
										}
									} else {
										KMHook.SendModsUp(15, false, true); // less overkill when whole hotkey is being hold
									}
									if (altl) {
										KMHook.KeybdEvent(Keys.LMenu, 0);
										KMHook.KeybdEvent(Keys.LMenu, 2);
									}
									if (altr) {
										KMHook.KeybdEvent(Keys.RMenu, 0);
										KMHook.KeybdEvent(Keys.RMenu, 2);
									}
									// todo fix, win keys can't be send up
									if ((!hk.Item1 && !hk.Item2 &&
									    !hk.Item3 && !hk.Item4 &&
									    !hk.Item5 && !hk.Item6 &&
									    (hk.Item7 || hk.Rest.Item2 == (int)Keys.LWin) && !hk.Rest.Item1)) {
//										KMHook.KeybdEvent(Keys.LWin, 0);
//										KMHook.KeybdEvent(Keys.LWin, 2);
									}
									if ((!hk.Item1 && !hk.Item2 &&
									    !hk.Item3 && !hk.Item4 &&
									    !hk.Item5 && !hk.Item6 &&
									    !hk.Item7 && (hk.Rest.Item1 || hk.Rest.Item2 == (int)Keys.RWin))) {
//										KMHook.KeybdEvent(Keys.RWin, 0);
//										KMHook.KeybdEvent(Keys.RWin, 2);
									}
								}
								KMHook.DoSelf(MahouUI.tray_hotkeys[i].v.Item1, "tray_hotkeys");
								KMHook.RePress();
								return(IntPtr)1;
							}
					    }
					}
				}
			}
			#endregion
			if (MahouUI.SnippetsEnabled) {
				if (KMHook.c_snip.Count > 0) {
					var t = MMain.mahou.SnippetsExpandType == "Tab";
					if (t && Key == Keys.Tab && !shift && !alt && !win && !ctrl && !shift_r && !alt_r && !ctrl_r && !win_r) {
						KMHook.KeybdEvent(Keys.F14, 0);
						return (IntPtr)1; // Disable event
					}
					if (!t && MMain.mahou.SnippetsExpandType != "Space" && wParam == (IntPtr)WinAPI.WM_KEYDOWN || wParam == (IntPtr)WinAPI.WM_SYSKEYDOWN) {
						var ms = KMHook.GetModsStr(ctrl,ctrl_r,shift,shift_r,alt,alt_r,win,win_r);
						ms += Key;
						var othmatch = ms == MMain.mahou.SnippetsExpKeyOther;
						Debug.WriteLine("Checking SnippetsExpOther: [" + ms + "] == [" + MMain.mahou.SnippetsExpKeyOther + "] => " + othmatch);
						if (othmatch) {
							KMHook.ClearModifiers();
							KMHook.KeybdEvent(Keys.F20, 0);
							return (IntPtr)1;
						}
					}
				}
			}
			if (MahouUI.RemapCapslockAsF18) {
				bool _shift = !shift, _alt = !alt, _ctrl = !ctrl, _win = !win, _shift_r = !shift_r, _alt_r = !alt_r, _ctrl_r = !ctrl_r, _win_r = !win_r;
				if (Key == Keys.CapsLock) {
					for (int i = 1; i!=5; i++) {
						var KeyIndex = (int)typeof(MahouUI).GetField("Key"+i).GetValue(MMain.mahou);
						if (KeyIndex == 8) { // Shift+CapsLock
							_shift = shift;
							_shift_r = shift_r;
						}
					}
				}
				uint mods = 0;
				if (alt || alt_r) mods += WinAPI.MOD_ALT;
				if (ctrl || ctrl_r) mods += WinAPI.MOD_CONTROL;
				if (shift || shift_r) mods += WinAPI.MOD_SHIFT;
				if (win || win_r) mods += WinAPI.MOD_WIN;
				bool has = MMain.mahou.HasHotkey(new Hotkey(false, (uint)Keys.F18, mods, 77));
				if (has) {
					if (Hotkey.ContainsModifier((int)mods, (int)WinAPI.MOD_SHIFT))
						_shift = shift;
						_shift_r = shift_r;
					if (Hotkey.ContainsModifier((int)mods, (int)WinAPI.MOD_ALT))
						_alt = alt;
						_alt_r = alt_r;
					if (Hotkey.ContainsModifier((int)mods, (int)WinAPI.MOD_CONTROL))
						_ctrl = ctrl;
						_ctrl_r = ctrl_r;
					if (Hotkey.ContainsModifier((int)mods, (int)WinAPI.MOD_WIN))
						_win = win;
						_win_r = win_r;
				}
				var GJIME = false;
				if (vk >= 240 && vk <= 242) // GJ IME's Shift/Alt/Ctrl + CapsLock
					GJIME = true;
	//			Debug.WriteLine(Key + " " +has + "// " + _shift + " " + _alt + " " + _ctrl + " " + _win + " " + mods + " >> " + (Key == Keys.CapsLock && _shift && _alt && _ctrl && _win));
				if ((Key == Keys.CapsLock || GJIME) && _shift && _alt && _ctrl && _win && _shift_r && _alt_r && _ctrl_r && _win_r) {
					var flags = (int)(KInputs.IsExtended(Key) ? WinAPI.KEYEVENTF_EXTENDEDKEY : 0);
					if (wParam == (IntPtr)WinAPI.WM_KEYUP)
						flags |= (int)WinAPI.KEYEVENTF_KEYUP;
					KMHook.KeybdEvent(Keys.F18, flags);
					return (IntPtr)1; // Disable event
				}
	//			Debug.WriteLine(Marshal.GetLastWin32Error());
			}
			return WinAPI.CallNextHookEx(_LLHook_ID, nCode, wParam, lParam);
		}
		static void SetModifs(Keys Key, IntPtr msg) {
			switch (Key) {
				case Keys.LShiftKey:
					shift = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
				case Keys.RShiftKey:
//				case Keys.ShiftKey:
					shift_r = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
				case Keys.RControlKey:
					ctrl_r = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
				case Keys.LControlKey:
//				case Keys.ControlKey:
					ctrl = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
				case Keys.RMenu:
					alt_r = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
				case Keys.LMenu:
//				case Keys.Menu:
					alt = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
				case Keys.RWin:
					win_r = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
				case Keys.LWin:
					win = ((msg == (IntPtr)WinAPI.WM_SYSKEYDOWN) ? true : false) || ((msg == (IntPtr)WinAPI.WM_KEYDOWN) ? true : false);
					break;
			}
		}
		public static void ClearModifiers() {
			alt = shift = ctrl = win = alt_r = shift_r = ctrl_r = win_r = false;
		}
		public static void SetModifier(uint Mod, bool down, bool left = true) {
			if (Mod == WinAPI.MOD_WIN)
				if (left)
					win = down;
				else
					win_r = down;
			if (Mod == WinAPI.MOD_SHIFT)
				if (left)
					shift = down;
				else
					shift_r = down;
			if (Mod == WinAPI.MOD_ALT)
				if (left)
					alt = down;
				else
					alt_r = down;
			if (Mod == WinAPI.MOD_CONTROL)
				if (left)
					ctrl = down;
				else
					ctrl_r = down;
		}
		static bool OnUpOrDown(Keys k, IntPtr wParam) {
			if (Hotkey.KeyIsModifier(k))
				return (wParam == (IntPtr)WinAPI.WM_KEYUP || wParam == (IntPtr)WinAPI.WM_SYSKEYUP);
			return (wParam == (IntPtr)WinAPI.WM_KEYDOWN || wParam == (IntPtr)WinAPI.WM_SYSKEYDOWN);
		}
		static void dhk_unset() {
			dhk_tray_wait = false;
			dhk_tray_hk = dhk_tray_hk_real = "";
			dhk_tray_act = null;
		}
		// Specific code to distinguish simulated inputs.
		public static readonly UIntPtr ReplayKey = (UIntPtr)0xC0FFEE;
		/// <summary> Storage for real keyboard inputs during BlockInput. </summary>
		volatile static ConcurrentQueue<WinAPI.INPUT> _capturedRealInput = new ConcurrentQueue<WinAPI.INPUT>();
		/// <summary>
		/// Stores "real" keyboard inputs into _capturedRealInput. Called in LLHook.
		/// Uses ReplayKey to distinguish it from other inputs in RIF and LLHook.
		/// </summary>
		public static void CaptureRealKey(WinAPI.KBDLLHOOKSTRUCT kk, IntPtr wParam) {
			bool isUp = wParam == (IntPtr)WinAPI.WM_KEYUP || wParam == (IntPtr)WinAPI.WM_SYSKEYUP;
			// LLKHF_EXTENDED (bit 0 of KBDLLHOOKSTRUCT.Flags) and KEYEVENTF_EXTENDEDKEY share the
			// same bit value by design, so the extended-key state can be carried over directly.
			uint flags = (kk.Flags & 0x1) | (isUp ?WinAPI.KEYEVENTF_KEYUP : 0);
			var input = new WinAPI.INPUT {
				Type = WinAPI.INPUT_KEYBOARD,
				Data = {
					Keyboard = new WinAPI.KEYBDINPUT {
						Vk = (UInt16)kk.Vk,
						Scan = (ushort)kk.ScanCode,
						Flags = flags,
						ExtraInfo = ReplayKey,
						Time = 0
					}
				}
			};
			_capturedRealInput.Enqueue(input);
		}
		/// <summary>
		/// Replays all the stored keyboard input during BlockInput.
		/// </summary>
		public static void ReplayCapturedRealInput() {
			if (_capturedRealInput.IsEmpty) return;
			var list = new List<WinAPI.INPUT>();
			WinAPI.INPUT item;
//			var d = "";
			var q = System.Threading.Interlocked.Exchange(ref _capturedRealInput, new ConcurrentQueue<WinAPI.INPUT>());
			while (q.TryDequeue(out item)) {
				list.Add(item);
//				d += MMain.mahou.OemReadable(((Keys)item.Data.Keyboard.Vk).ToString()) + (item.Data.Keyboard.Flags == WinAPI.KEYEVENTF_KEYUP ? "↑" : "↓")  ;
			}
//			Debug.WriteLine("Replay: " + d);
			if (list.Count == 0) return;
			var arr = list.ToArray();
			var done = WinAPI.SendInput((UInt32)arr.Length, arr, Marshal.SizeOf(typeof(WinAPI.INPUT)));
			if (done != arr.Length)
				Logging.Log(()=>"ERROR replaying captured input, lenght: " +done+ ", Win32ERR: " + Marshal.GetLastWin32Error());
		}
	}
}
