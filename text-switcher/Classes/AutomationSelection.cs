using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace Mahou {
	// TextPattern exposes a range, not a way to replace it. Check the same
	// range again just before sending Unicode input to the focused control.
	internal sealed class AutomationSelection {
		readonly AutomationElement element;
		readonly TextPattern pattern;
		readonly TextPatternRange range;
		internal readonly string Text;
		internal readonly bool NeedsVSCodeCopy;

		AutomationSelection(AutomationElement element, TextPattern pattern, TextPatternRange range, uint pid) {
			this.element = element;
			this.pattern = pattern;
			this.range = range;
			bool readOnly = true.Equals(range.GetAttributeValue(TextPattern.IsReadOnlyAttribute));
			if (readOnly && !IsVSCodeCommitInput(element, pid)) throw new OperationCanceledException();
			Text = range.GetText(-1);
			// EditContext can expose a collapsed range even with a visible selection.
			// Keep the focus and range for verification after copying.
			NeedsVSCodeCopy = Text.Length == 0 && (readOnly || IsVSCodeCommitInput(element, pid));
		}

		internal static AutomationSelection Read(IntPtr target) {
			uint pid;
			WinAPI.GetWindowThreadProcessId(target, out pid);
			return Query(() => {
				var focused = AutomationElement.FocusedElement;
				if (focused == null) return null;
				if (focused.Current.IsPassword || focused.Current.ProcessId != pid)
					throw new OperationCanceledException();
				object value;
				if (!focused.TryGetCurrentPattern(TextPattern.Pattern, out value)) return null;
				var pattern = (TextPattern)value;
				var selection = pattern.GetSelection();
				if (selection == null || selection.Length == 0) return null;
				if (selection.Length != 1) throw new OperationCanceledException();
				return new AutomationSelection(focused, pattern, selection[0], pid);
			});
		}

		// Monaco edits this div through EditContext. Chromium reports its text
		// range as read-only even when the SCM message accepts keyboard input.
		static bool IsVSCodeCommitInput(AutomationElement focused, uint pid) {
			if (focused.Current.ClassName != "native-edit-context" ||
				!focused.Current.ControlType.Equals(ControlType.Edit)) return false;
			using (var process = Process.GetProcessById((int)pid)) {
				if (!process.ProcessName.Equals("Code", StringComparison.OrdinalIgnoreCase)) return false;
			}
			bool monaco = false;
			var parent = focused;
			for (int depth = 0; depth < 12; depth++) {
				parent = TreeWalker.RawViewWalker.GetParent(parent);
				if (parent == null || parent.Current.ProcessId != pid) return false;
				var classes = parent.Current.ClassName.Split(' ');
				if (Array.IndexOf(classes, "monaco-editor") >= 0) monaco = true;
				if (Array.IndexOf(classes, "scm-view") >= 0) return monaco;
			}
			return false;
		}

		internal bool Current() {
			return Query(() => {
				var focused = AutomationElement.FocusedElement;
				if (focused == null || focused.Current.IsPassword || !Automation.Compare(element, focused)) return false;
				var selection = pattern.GetSelection();
				return selection != null && selection.Length == 1 && range.Compare(selection[0]) &&
					selection[0].GetText(-1) == Text;
			});
		}

		// Keep UIA calls on MTA workers. A stalled provider cannot accumulate
		// workers or perform a late edit. Only the hotkey thread writes input.
		static int querying;
		static T Query<T>(Func<T> read) {
			if (Interlocked.CompareExchange(ref querying, 1, 0) != 0) throw new OperationCanceledException();
			var task = Task.Run(() => {
				try { return read(); }
				catch (OperationCanceledException) { throw; }
				catch (Exception) { return default(T); }
				finally { Interlocked.Exchange(ref querying, 0); }
			});
			var wait = Stopwatch.StartNew();
			while (!task.IsCompleted) {
				if (wait.ElapsedMilliseconds >= 400) throw new OperationCanceledException();
				WinAPI.WaitForSentMessages(4);
			}
			return task.GetAwaiter().GetResult();
		}
	}
}
