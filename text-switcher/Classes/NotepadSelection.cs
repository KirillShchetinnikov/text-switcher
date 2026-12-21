using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Mahou {
	// Both classic Notepad and its RichEdit successor expose the standard edit
	// messages. Only use system messages that Windows marshals across processes.
	internal sealed class NotepadSelection {
		const uint EM_GETSEL = 0xB0, EM_SETSEL = 0xB1, EM_REPLACESEL = 0xC2;
		const uint WM_COPY = 0x301, WM_PASTE = 0x302;
		const uint Flags = 0x2 | 0x20; // SMTO_ABORTIFHUNG | SMTO_ERRORONEXIT
		const uint Timeout = 500;

		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
		static extern IntPtr GetRange(IntPtr window, uint message, out int start, out int end,
			uint flags, uint timeout, out IntPtr result);
		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
		static extern IntPtr Send(IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
			uint flags, uint timeout, out IntPtr result);
		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode, ExactSpelling = true)]
		static extern IntPtr ReplaceText(IntPtr window, uint message, IntPtr undo, string text,
			uint flags, uint timeout, out IntPtr result);

		readonly IntPtr editor;
		readonly uint pid;
		int start, end;

		NotepadSelection(IntPtr editor, uint pid) {
			this.editor = editor;
			this.pid = pid;
		}

		internal static NotepadSelection Detect(IntPtr editor) {
			var name = Locales.ActiveWindowClassName(64, editor);
			if (!name.Equals("Edit", StringComparison.OrdinalIgnoreCase) &&
				!name.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase)) return null;
			uint pid;
			WinAPI.GetWindowThreadProcessId(editor, out pid);
			using (var process = Process.GetProcessById((int)pid))
				return process.ProcessName.Equals("notepad", StringComparison.OrdinalIgnoreCase)
					? new NotepadSelection(editor, pid) : null;
		}

		bool Range(out int first, out int last) {
			// The packed return value truncates offsets above 65535.
			IntPtr ignored;
			return GetRange(editor, EM_GETSEL, out first, out last, Flags, Timeout, out ignored) != IntPtr.Zero;
		}

		internal string Copy(NativeClipboard.Snapshot clipboard, IntPtr target) {
			if (editor != target || !Range(out start, out end) || start < 0 || end <= start ||
				!clipboard.Current) return null;
			IntPtr ignored;
			if (Send(editor, WM_COPY, IntPtr.Zero, IntPtr.Zero, Flags, Timeout, out ignored) == IntPtr.Zero)
				return null;
			var text = clipboard.ReadCopy(pid);
			if (String.IsNullOrEmpty(text)) return null;
			// RichEdit counts a paragraph break as one unit but copies it as CRLF.
			return text.Length == end - start || text.Replace("\r\n", "\n").Length == end - start ? text : null;
		}

		internal bool Replace(string text, NativeClipboard.Snapshot clipboard, bool paste, bool reselect) {
			if (String.IsNullOrEmpty(text) || text.IndexOf('\0') >= 0) return false;
			text = text.Replace("\n", "\r\n");
			if (paste && !clipboard.SetTemporaryText(text)) return false;
			int first, last;
			if (!Range(out first, out last) || first != start || last != end ||
				editor != Locales.ActiveWindow() || !clipboard.Current) return false;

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
