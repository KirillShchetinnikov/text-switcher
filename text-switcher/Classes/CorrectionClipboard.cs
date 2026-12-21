using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Mahou {
	public static partial class NativeClipboard {
		internal sealed partial class Snapshot {
			// The owner window, raw input and this timer all run on the UI thread.
			const int WM_RENDERFORMAT = 0x305, WM_RENDERALLFORMATS = 0x306;
			const int RestoreTimeout = 800, ReadGrace = 80;
			static Snapshot pending;
			IntPtr correction;
			uint targetPid;
			Timer restore;
			Stopwatch elapsed;
			long restoreAfter, renderedAt = -1;

			internal static bool HasPendingCorrection { get { return pending != null; } }

			// Rendering can advance the sequence while the same correction is still ours.
			internal bool OwnsCorrection {
				get { return pending == this && WinAPI.GetClipboardOwner() == MMain.MAHOU_HANDLE; }
			}

			internal bool PrepareCorrection(string text, IntPtr target) {
				if (pending != null || String.IsNullOrEmpty(text)) return false;
				WinAPI.GetWindowThreadProcessId(target, out targetPid);
				if (targetPid == 0) return false;
				correction = Allocate(TextData(text)[0].Value);
				if (correction == IntPtr.Zero) return false;
				try {
					if (!Open()) return false;
					try {
						if (!Current || !WinAPI.EmptyClipboard()) return false;
						changed = true;
						pending = this;
						restoreAfter = RestoreTimeout;
						elapsed = Stopwatch.StartNew();
						// A NULL handle advertises delayed rendering. Its return value is also NULL.
						WinAPI.SetClipboardData(WinAPI.CF_UNICODETEXT, IntPtr.Zero);
						return WinAPI.IsClipboardFormatAvailable(WinAPI.CF_UNICODETEXT);
					} finally {
						WinAPI.CloseClipboard();
						sequence = WinAPI.GetClipboardSequenceNumber();
					}
				} finally {
					if (pending != this) FreeCorrection();
				}
			}

			internal void ScheduleRestore() {
				restore = new Timer { Interval = 40 };
				restore.Tick += (_, __) => {
					if (pending == this && elapsed.ElapsedMilliseconds >= restoreAfter)
						FinishPending(false);
				};
				restore.Start();
			}

			internal static bool HandleRenderMessage(int message, IntPtr format) {
				var snapshot = pending;
				if (snapshot == null || (message != WM_RENDERFORMAT && message != WM_RENDERALLFORMATS) ||
					WinAPI.GetClipboardOwner() != MMain.MAHOU_HANDLE) return false;
				if (message == WM_RENDERALLFORMATS) return FinishPending(true);
				if (message != WM_RENDERFORMAT || format != (IntPtr)WinAPI.CF_UNICODETEXT ||
					snapshot.correction == IntPtr.Zero) return false;
				// The reader already holds the clipboard open. Never open it here.
				uint reader;
				WinAPI.GetWindowThreadProcessId(WinAPI.GetOpenClipboardWindow(), out reader);
				if (WinAPI.SetClipboardData(WinAPI.CF_UNICODETEXT, snapshot.correction) != IntPtr.Zero) {
					snapshot.correction = IntPtr.Zero; // ownership transferred to Windows
					snapshot.sequence = WinAPI.GetClipboardSequenceNumber();
					// A manager or an anonymous reader is not evidence that the editor pasted.
					snapshot.renderedAt = snapshot.elapsed.ElapsedMilliseconds;
					if (reader != 0 && reader == snapshot.targetPid)
						snapshot.restoreAfter = snapshot.renderedAt + ReadGrace;
				}
				return true;
			}

			internal static bool FinishPending(bool force) {
				var snapshot = pending;
				if (snapshot == null) return true;
				if (WinAPI.GetClipboardOwner() == MMain.MAHOU_HANDLE) {
					// On a subsequent clipboard operation, allow an anonymous read to finish
					// without suppressing fast consecutive corrections for the entire timeout.
					if (!force && snapshot.elapsed.ElapsedMilliseconds < snapshot.restoreAfter &&
						(snapshot.renderedAt < 0 || snapshot.elapsed.ElapsedMilliseconds < snapshot.renderedAt + ReadGrace))
						return false;
					// Recheck ownership under the clipboard lock. A delayed render itself
					// can change the sequence number when the reader closes the clipboard.
					if (!Write(snapshot.formats, snapshot, !force)) {
						if (!force && snapshot.elapsed.ElapsedMilliseconds < RestoreTimeout + 1000) return false;
						Logging.Log(() => "Could not restore the clipboard after auto-correction.", 1);
					}
					if (!force && snapshot.renderedAt < 0)
						Logging.Log(() => "Auto-correction timed out without a clipboard text request.", 2);
				}
				snapshot.FreeCorrection();
				snapshot.changed = false;
				pending = null;
				return true;
			}

			void FreeCorrection() {
				if (restore != null) restore.Dispose();
				if (correction != IntPtr.Zero) WinAPI.GlobalFree(correction);
				correction = IntPtr.Zero;
			}
		}
	}
}
