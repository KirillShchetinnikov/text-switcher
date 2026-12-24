using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Mahou {
	public static partial class NativeClipboard {
		static bool Open() {
			var owner = MMain.MAHOU_HANDLE;
			if (owner == IntPtr.Zero) return false;
			var wait = Stopwatch.StartNew();
			while (!WinAPI.OpenClipboard(owner)) {
				if (wait.ElapsedMilliseconds >= 150) return false;
				Thread.Sleep(5);
			}
			return true;
		}

		// The caller holds the clipboard open. Only HGLOBAL formats belong here.
		static byte[] ReadBytes(IntPtr handle) {
			if (handle == IntPtr.Zero) return null;
			var size = WinAPI.GlobalSize(handle).ToUInt64();
			if (size == 0 || size > Int32.MaxValue) return null;
			var pointer = WinAPI.GlobalLock(handle);
			if (pointer == IntPtr.Zero) return null;
			try {
				var data = new byte[(int)size];
				Marshal.Copy(pointer, data, 0, data.Length);
				return data;
			} finally {
				WinAPI.GlobalUnlock(handle);
			}
		}

		static string ReadText(uint format, bool wide) {
			if (!WinAPI.IsClipboardFormatAvailable(format)) return null;
			var data = ReadBytes(WinAPI.GetClipboardData(format));
			if (data == null) return null;
			var text = wide ? Encoding.Unicode.GetString(data, 0, data.Length & ~1) : Encoding.Default.GetString(data);
			int end = text.IndexOf('\0');
			return end < 0 ? text : text.Substring(0, end);
		}

		public static string GetText(uint format = WinAPI.CF_UNICODETEXT, bool wide = true) {
			if (!Open()) return null;
			try { return ReadText(format, wide); }
			finally { WinAPI.CloseClipboard(); }
		}

		// One snapshot per operation. A delayed paste must not overwrite a newer copy.
		internal sealed partial class Snapshot : IDisposable {
			readonly List<KeyValuePair<uint, byte[]>> formats = new List<KeyValuePair<uint, byte[]>>();
			uint sequence;
			bool changed;
			const string ChromiumData = "Chromium Web Custom MIME Data Format";

			// Inspect formats under the same lock as the capture. VS Code copies
			// HTML and Chromium metadata alongside the Unicode text.
			internal static Snapshot CaptureForSelection(bool vsCode = false) {
				return Capture(false, true, vsCode);
			}

			static string FormatName(uint format) {
				var name = new StringBuilder(256);
				return WinAPI.GetClipboardFormatName(format, name, name.Capacity) > 0 ? name.ToString() : "";
			}

			static bool OnlySelectionFormats(bool vsCode) {
				uint format = 0;
				while ((format = WinAPI.EnumClipboardFormats(format)) != 0) {
					if (format == WinAPI.CF_UNICODETEXT || format == WinAPI.CF_TEXT ||
						format == WinAPI.CF_OEMTEXT || format == WinAPI.CF_LOCALE) continue;
					if (!vsCode || format < 0xC000) return false;
					var name = FormatName(format);
					if (name != "HTML Format" && name != ChromiumData &&
						name != "Chromium internal source RFH token" && name != "Chromium internal source URL")
						return false;
				}
				return Marshal.GetLastWin32Error() == 0;
			}

			internal static Snapshot Capture(bool textOnly, bool selection = false, bool vsCode = false) {
				// Never back up another correction's temporary text as the user's clipboard.
				if (!FinishPending(false)) return null;
				if (!Open()) return null;
				try {
					// Inspect the whole list before requesting any delayed data.
					if (selection && !OnlySelectionFormats(vsCode)) return null;
					var snapshot = new Snapshot();
					bool unicode = WinAPI.IsClipboardFormatAvailable(WinAPI.CF_UNICODETEXT);
					if (textOnly && unicode) {
						if (!snapshot.Add(WinAPI.CF_UNICODETEXT)) return null;
					} else {
						uint format = 0;
						while ((format = WinAPI.EnumClipboardFormats(format)) != 0) {
							// Selection fallback keeps even explicit ANSI/OEM variants.
							// Other operations let Windows synthesize them from Unicode.
							if (!selection && unicode && (format == WinAPI.CF_TEXT || format == WinAPI.CF_OEMTEXT)) continue;
							if (format == WinAPI.CF_BITMAP && WinAPI.IsClipboardFormatAvailable(WinAPI.CF_DIB)) continue;
							if (format == WinAPI.CF_DIBV5 && WinAPI.IsClipboardFormatAvailable(WinAPI.CF_DIB)) continue;
							// GDI objects and private handles cannot be restored by copying bytes.
							if (format == WinAPI.CF_BITMAP || format == WinAPI.CF_PALETTE ||
								format == WinAPI.CF_METAFILEPICT || format == WinAPI.CF_ENHMETAFILE ||
								format == WinAPI.CF_DSPBITMAP || format == WinAPI.CF_DSPMETAFILEPICT ||
								format == WinAPI.CF_DSPENHMETAFILE || format == WinAPI.CF_OWNERDISPLAY ||
								(format >= 0x200 && format <= 0x3ff)) return null;
							if (!snapshot.Add(format, unicode)) return null;
						}
						if (Marshal.GetLastWin32Error() != 0) return null;
					}
					snapshot.sequence = WinAPI.GetClipboardSequenceNumber();
					return snapshot;
				} finally {
					WinAPI.CloseClipboard();
				}
			}

			bool Add(uint format, bool hasUnicode = false) {
				// Windows 11 Notepad also advertises EnterpriseDataProtectionId for
				// plain text, with no handle and no error. Preserve actual payloads
				// and abort on read errors, including access denied.
				bool registered = hasUnicode && format >= 0xC000;
				if (registered) WinAPI.SetLastError(0);
				var handle = WinAPI.GetClipboardData(format);
				if (registered && handle == IntPtr.Zero && Marshal.GetLastWin32Error() == 0) {
					return FormatName(format) == "EnterpriseDataProtectionId";
				}
				var data = ReadBytes(handle);
				if (data == null) return false;
				formats.Add(new KeyValuePair<uint, byte[]>(format, data));
				return true;
			}

			internal bool Current { get { return sequence == WinAPI.GetClipboardSequenceNumber(); } }

			// A copy that did not change the sequence produced no selection.
			// There is no need to empty the original clipboard to detect this.
			internal string ReadCopy(uint expectedOwnerPid = 0, bool vsCode = false) {
				var wait = Stopwatch.StartNew();
				while (Current && wait.ElapsedMilliseconds < (vsCode ? 250 : 30)) {
					// A previous restore made us the owner. Let the editor finish WM_DESTROYCLIPBOARD.
					if (WinAPI.GetClipboardOwner() == MMain.MAHOU_HANDLE) WinAPI.WaitForSentMessages(2);
					else Thread.Sleep(2);
				}
				if (Current) return null;
				if (!Open()) return null;
				try {
					if (Current) return null;
					if (expectedOwnerPid != 0) {
						uint ownerPid;
						WinAPI.GetWindowThreadProcessId(WinAPI.GetClipboardOwner(), out ownerPid);
						// Do not adopt a concurrent copy as our sequence. This also
						// stops the Ctrl+C retry from overwriting the user's new data.
						if (ownerPid != expectedOwnerPid) {
							changed = false;
							return null;
						}
					}
					changed = true;
					if (vsCode && !HasVSCodeSelection()) return null;
					return ReadText(WinAPI.CF_UNICODETEXT, true);
				} finally {
					if (changed) sequence = WinAPI.GetClipboardSequenceNumber();
					WinAPI.CloseClipboard();
				}
			}

			// Ctrl+C in Monaco can copy the entire line at an empty caret.
			// Only accept a single ordinary selection confirmed by the editor.
			static bool HasVSCodeSelection() {
				uint format = 0;
				while ((format = WinAPI.EnumClipboardFormats(format)) != 0) {
					if (format < 0xC000 || FormatName(format) != ChromiumData) continue;
					var data = ReadBytes(WinAPI.GetClipboardData(format));
					if (data == null) return false;
					var custom = Encoding.Unicode.GetString(data);
					const string key = "vscode-editor-data";
					int start = custom.IndexOf(key, StringComparison.Ordinal);
					if (start < 0) return false;
					// Chromium stores the UTF-16 value length as a 32-bit count
					// immediately after this aligned key.
					int offset = (start + key.Length) * 2;
					if (offset > data.Length - 4) return false;
					int length = BitConverter.ToInt32(data, offset);
					if (length <= 0 || length > (data.Length - offset - 4) / 2) return false;
					var metadata = Encoding.Unicode.GetString(data, offset + 4, length * 2);
					return metadata.Contains("\"isFromEmptySelection\":false") &&
						metadata.Contains("\"isBlock\":false") && metadata.Contains("\"multicursorText\":null");
				}
				return false;
			}

			internal bool SetTemporaryText(string text) {
				return !String.IsNullOrEmpty(text) && Write(TextData(text), this) && changed;
			}

			public void Dispose() {
				if (pending == this) {
					FinishPending(true);
					return;
				}
				if (!changed) return;
				if (!Write(formats, this)) Logging.Log(() => "Clipboard restore skipped or failed.", 2);
				changed = false;
			}

			internal static bool SetText(string text) {
				return !String.IsNullOrEmpty(text) && FinishPending(false) && Write(TextData(text), null);
			}

			static List<KeyValuePair<uint, byte[]>> TextData(string text) {
				return new List<KeyValuePair<uint, byte[]>> {
					new KeyValuePair<uint, byte[]>(WinAPI.CF_UNICODETEXT, Encoding.Unicode.GetBytes(text + "\0"))
				};
			}

			static IntPtr Allocate(byte[] bytes) {
				var handle = WinAPI.GlobalAlloc(WinAPI.GMEM_MOVEABLE, new UIntPtr((uint)bytes.Length));
				if (handle == IntPtr.Zero) return handle;
				var pointer = WinAPI.GlobalLock(handle);
				if (pointer == IntPtr.Zero) {
					WinAPI.GlobalFree(handle);
					return IntPtr.Zero;
				}
				try { Marshal.Copy(bytes, 0, pointer, bytes.Length); }
				finally { WinAPI.GlobalUnlock(handle); }
				return handle;
			}

			static bool Write(List<KeyValuePair<uint, byte[]>> data, Snapshot snapshot, bool nonBlocking = false) {
				// Allocate everything before clearing the clipboard. Once SetClipboardData
				// succeeds the system owns that handle, even if a later format fails.
				var handles = new IntPtr[data.Count];
				try {
					for (int i = 0; i < data.Count; i++) {
						handles[i] = Allocate(data[i].Value);
						if (handles[i] == IntPtr.Zero) return false;
					}
					if (!(nonBlocking ? WinAPI.OpenClipboard(MMain.MAHOU_HANDLE) : Open())) return false;
					bool emptied = false;
					try {
						if (snapshot != null && (snapshot == pending
							? WinAPI.GetClipboardOwner() != MMain.MAHOU_HANDLE : !snapshot.Current)) return false;
						if (!WinAPI.EmptyClipboard()) return false;
						emptied = true;
						if (snapshot != null) snapshot.changed = true;
						bool success = true;
						for (int i = 0; i < data.Count; i++) {
							if (WinAPI.SetClipboardData(data[i].Key, handles[i]) == IntPtr.Zero)
								success = false;
							else
								handles[i] = IntPtr.Zero;
						}
						return success;
					} finally {
						WinAPI.CloseClipboard();
						// Account for formats Windows synthesizes on close. A new
						// owner means another application has already replaced our data.
						if (emptied && snapshot != null) {
							snapshot.sequence = WinAPI.GetClipboardSequenceNumber();
							if (WinAPI.GetClipboardOwner() != MMain.MAHOU_HANDLE) snapshot.changed = false;
						}
					}
				} finally {
					foreach (var handle in handles)
						if (handle != IntPtr.Zero) WinAPI.GlobalFree(handle);
				}
			}
		}
	}
}
