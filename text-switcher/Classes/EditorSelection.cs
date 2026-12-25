using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Mahou {
	// Only use edit messages below WM_USER: Windows marshals these across processes.
	internal sealed class EditorSelection {
		const uint EM_GETSEL = 0xB0, EM_SETSEL = 0xB1, EM_REPLACESEL = 0xC2;
		const uint WM_GETTEXT = 0xD, WM_GETTEXTLENGTH = 0xE, WM_PASTE = 0x302;
		const uint EM_GETPASSWORDCHAR = 0xD2, EM_GETLIMITTEXT = 0xD5;
		const int ES_PASSWORD = 0x20, ES_READONLY = 0x800;
		const uint Flags = 0x2 | 0x20; // SMTO_ABORTIFHUNG | SMTO_ERRORONEXIT
		const uint Timeout = 500;
		const int MaxPrefixLength = 1024 * 1024;

		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
		static extern IntPtr GetRange(IntPtr window, uint message, out int start, out int end,
			uint flags, uint timeout, out IntPtr result);
		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
		static extern IntPtr Send(IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
			uint flags, uint timeout, out IntPtr result);
		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode, ExactSpelling = true)]
		static extern IntPtr ReplaceText(IntPtr window, uint message, IntPtr undo, string text,
			uint flags, uint timeout, out IntPtr result);
		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode, ExactSpelling = true)]
		static extern IntPtr ReadText(IntPtr window, uint message, IntPtr capacity, [Out] StringBuilder text,
			uint flags, uint timeout, out IntPtr result);
		[DllImport("user32.dll", EntryPoint = "GetWindowLongW", ExactSpelling = true)]
		static extern int GetWindowLong(IntPtr window, int index);

		readonly IntPtr editor;
		readonly bool rich;
		int start, end;
		AutomationSelection automation;
		internal string Text { get; private set; }
		internal bool Native { get { return automation == null; } }
		internal bool NeedsVSCodeCopy { get { return automation != null && automation.NeedsVSCodeCopy; } }

		EditorSelection(IntPtr editor, bool rich) {
			this.editor = editor;
			this.rich = rich;
		}

		// null means the editor has no supported direct reader. A known unsafe
		// selection (password, multiple ranges, changed focus) must never be copied.
		internal static EditorSelection Read(IntPtr editor) {
			var name = Locales.ActiveWindowClassName(64, editor);
			if (name.StartsWith("WindowsForms10.", StringComparison.OrdinalIgnoreCase))
				name = name.Substring("WindowsForms10.".Length).Split('.')[0];
			bool rich = name.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase);
			var selection = new EditorSelection(editor, rich);
			if (rich || name.Equals("Edit", StringComparison.OrdinalIgnoreCase)) {
				selection.Text = selection.ReadNative(false);
				if (selection.Text != null) return selection;
			}
			selection.automation = AutomationSelection.Read(editor);
			if (selection.automation == null) return null;
			selection.Text = selection.automation.Text;
			return selection;
		}

		bool Range(out int first, out int last) {
			// The packed return value truncates offsets above 65535.
			IntPtr ignored;
			return GetRange(editor, EM_GETSEL, out first, out last, Flags, Timeout, out ignored) != IntPtr.Zero;
		}

		string ReadNative(bool verify, int preceding = 0) {
			IntPtr value;
			if ((GetWindowLong(editor, WinAPI.GWL_STYLE) & (ES_PASSWORD | ES_READONLY)) != 0 ||
				Send(editor, EM_GETPASSWORDCHAR, IntPtr.Zero, IntPtr.Zero, Flags, Timeout, out value) == IntPtr.Zero ||
				value != IntPtr.Zero) throw new OperationCanceledException();
			int first, last;
			if (!Range(out first, out last) || first < 0 || last < first) return null;
			if (preceding != 0) {
				if (first != last || first < preceding) return null;
				first -= preceding;
			}
			if (verify && (first != start || last != end)) return null;
			if (last == first) return "";
			// WM_GETTEXT can read only a prefix. Bound it and prefer TextPattern
			// for ranges far into a large document. RichEdit counts CRLF as one.
			if (last > MaxPrefixLength) return null;
			int capacity = last * (rich ? 2 : 1) + 1;
			var buffer = new StringBuilder(capacity);
			if (ReadText(editor, WM_GETTEXT, (IntPtr)capacity, buffer, Flags, Timeout, out value) == IntPtr.Zero)
				return null;
			var text = buffer.ToString();
			if (rich) text = text.Replace("\r\n", "\r");
			if (text.Length < last) return null;
			start = first;
			end = last;
			return text.Substring(first, last - first);
		}

		// In Notepad the Space key can reach Raw Input before the editor inserts it.
		// Verify the exact suffix before selecting anything, then use the same
		// synchronous, undoable replacement as for an explicit selection.
		internal static bool? ReplaceNotepadWord(IntPtr editor, string expected, string replacement, bool useClipboard) {
			var selection = new EditorSelection(editor, true);
			int first, last;
			if (!selection.Range(out first, out last) || first != last) return false;
			// Keep the regular input path beyond the native reader's limit.
			if (last > MaxPrefixLength) return null;
			var wait = System.Diagnostics.Stopwatch.StartNew();
			do {
				if (editor != Locales.ActiveWindow()) return false;
				selection.Text = selection.ReadNative(false, expected.Length);
				if (selection.Text == expected) break;
				WinAPI.WaitForSentMessages(4);
			} while (wait.ElapsedMilliseconds < 40);
			if (selection.Text != expected || editor != Locales.ActiveWindow()) return false;

			using (var clipboard = useClipboard ? NativeClipboard.Snapshot.Capture(MahouUI.ClipBackOnlyText) : null) {
				if (editor != Locales.ActiveWindow() || !selection.Range(out first, out last) ||
					first != last || last != selection.end) return false;
				IntPtr ignored;
				if (Send(editor, EM_SETSEL, (IntPtr)selection.start, (IntPtr)last, Flags, Timeout, out ignored) == IntPtr.Zero)
					return false;
				return selection.ReplaceNative(replacement, clipboard, false, allowUnicodeFallback: true);
			}
		}

		internal bool Current() {
			return editor == Locales.ActiveWindow() &&
				(Native ? ReadNative(true) == Text : automation.Current()) && editor == Locales.ActiveWindow();
		}

		internal bool ReplaceNative(string text, NativeClipboard.Snapshot clipboard, bool reselect,
				bool allowUnicodeFallback = false) {
			if (String.IsNullOrEmpty(text) || text.IndexOf('\0') >= 0) return false;
			text = text.Replace("\n", "\r\n");
			// WM_SETTEXT may have populated the field beyond its input limit.
			// EM_REPLACESEL can then delete the old range and insert nothing.
			IntPtr limit, length;
			if (Send(editor, EM_GETLIMITTEXT, IntPtr.Zero, IntPtr.Zero, Flags, Timeout, out limit) == IntPtr.Zero ||
				Send(editor, WM_GETTEXTLENGTH, IntPtr.Zero, IntPtr.Zero, Flags, Timeout, out length) == IntPtr.Zero ||
				(limit.ToInt64() > 0 && length.ToInt64() - (end - start) + text.Length > limit.ToInt64())) return false;
			bool paste = clipboard != null;
			if (paste && !clipboard.SetTemporaryText(text)) {
				if (!allowUnicodeFallback) return false;
				paste = false;
			}
			int first, last;
			if (!Current() || (paste && !clipboard.Current)) return false;

			// No preliminary Backspace. Wait for the editor before restoring the
			// clipboard, and never retry a timed-out write that may still complete.
			IntPtr ignored;
			var sent = paste
				? Send(editor, WM_PASTE, IntPtr.Zero, IntPtr.Zero, Flags, Timeout, out ignored)
				: ReplaceText(editor, EM_REPLACESEL, (IntPtr)1, text, Flags, Timeout, out ignored);
			if (sent == IntPtr.Zero || !Range(out first, out last) || first != last || last <= start) return false;
			if (reselect && editor == Locales.ActiveWindow())
				Send(editor, EM_SETSEL, (IntPtr)last, (IntPtr)start, Flags, Timeout, out ignored);
			return true;
		}
	}
}
