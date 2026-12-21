using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Mahou {
	public partial class MahouUI {
		enum StartupMethod { Shortcut, Registry, Task }
		const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
		const string RunName = "Text Switcher";
		const string TaskName = "TextSwitcherStartup";
		static readonly string StartupExe = Assembly.GetExecutingAssembly().Location;
		readonly List<StartupMethod> activeStartup = new List<StartupMethod>();
		StartupMethod loadedStartup;
		StartupMethod SelectedStartup {
			get { return (StartupMethod)Math.Max(0, cbb_AutostartType.SelectedIndex); }
		}

		void LoadStartup() {
			var config = MMain.MyConfs;
			if (!Enum.TryParse(config.Read("Functions", "AutoStartMethod"), out loadedStartup)
				|| !Enum.IsDefined(typeof(StartupMethod), loadedStartup))
				loadedStartup = config.ReadBool("Functions", "AutoStartAsAdmin") ? StartupMethod.Task : StartupMethod.Shortcut;

			activeStartup.Clear();
			if (!MMain.IsDevelopment) {
				foreach (StartupMethod method in Enum.GetValues(typeof(StartupMethod))) {
					try {
						if (OwnStartup(ReadStartup(method))) activeStartup.Add(method);
					} catch (Exception error) {
						Logging.Log(() => "Cannot inspect startup " + method + ": " + error.Message);
					}
				}
			}
			if (activeStartup.Count > 0 && !activeStartup.Contains(loadedStartup))
				loadedStartup = activeStartup[0];
			chk_AutoStart.IsOn = activeStartup.Count > 0;
			lbl_TaskExist.Visibility = activeStartup.Contains(StartupMethod.Task) ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
			lbl_LinkExist.Visibility = activeStartup.Contains(StartupMethod.Shortcut) ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
		}

		static string StartupText(string ru, string en) {
			return MMain.Lang == Languages.Russian ? ru : en;
		}

		bool ApplyStartup(Stack<Action> undo) {
			if (MMain.IsDevelopment) return true;
			var target = SelectedStartup;
			try {
				if (chk_AutoStart.IsOn) {
					if (ReadStartup(target) == null) {
						WriteStartup(target, true);
						undo.Push(() => RemoveStartup(target));
					}
					VerifyStartup(target);
				}
				// Create and verify the replacement before removing any previous registration.
				foreach (var method in activeStartup) {
					if (chk_AutoStart.IsOn && method == target) continue;
					if (RemoveStartup(method)) {
						var previous = method;
						undo.Push(() => {
							if (ReadStartup(previous) == null) WriteStartup(previous, true);
							VerifyStartup(previous);
						});
					}
				}
				return true;
			} catch (Exception error) {
				RestoreStartup(undo, error.Message);
				return false;
			}
		}

		static void VerifyStartup(StartupMethod method) {
			var current = ReadStartup(method);
			if (current == null)
				throw new IOException(StartupText("Не удалось проверить новую запись.", "Could not verify the new entry."));
			if (!OwnStartup(current))
				throw new IOException(StartupText("Эта запись автозапуска занята другой программой или копией Text Switcher.",
					"This startup entry belongs to another application or copy of Text Switcher."));
		}

		static bool RemoveStartup(StartupMethod method) {
			if (!OwnStartup(ReadStartup(method))) return false;
			WriteStartup(method, false);
			return true;
		}

		void RestoreStartup(Stack<Action> undo, string message) {
			try {
				// Keep the replacement if restoring a previous method fails.
				while (undo.Count > 0) undo.Pop()();
			} catch (Exception error) {
				message += Environment.NewLine + StartupText("Не удалось восстановить автозапуск. ",
					"Could not restore startup. ") + error.Message;
			}
			LoadStartup();
			cbb_AutostartType.SelectedIndex = (int)loadedStartup;
			if (message.Length > 0)
				MessageBox.Show(SettingsOwner, StartupText("Не удалось изменить автозапуск.", "Could not change Windows startup.")
					+ Environment.NewLine + message, MMain.Lang[Languages.Element.Error], MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		static bool OwnStartup(string path) {
			return path != null && string.Equals(path.Trim('"'), StartupExe, StringComparison.OrdinalIgnoreCase);
		}

		static string ShortcutPath() {
			var folder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
			if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
				throw new IOException(StartupText("Папка «Автозагрузка» недоступна. Выберите запуск через реестр.",
					"The Startup folder is unavailable. Select Registry instead."));
			return Path.Combine(folder, RunName + ".lnk");
		}

		static string StartupShortcut(bool create) {
			var path = ShortcutPath();
			if (!create && !File.Exists(path)) return null;
			dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
			try {
				dynamic link = shell.CreateShortcut(path);
				try {
					if (create) {
						link.TargetPath = StartupExe;
						link.WorkingDirectory = Path.GetDirectoryName(StartupExe);
						link.IconLocation = StartupExe + ", 0";
						link.Description = Program.ProductName;
						link.Save();
					}
					return link.TargetPath;
				} finally { Marshal.FinalReleaseComObject(link); }
			} finally { Marshal.FinalReleaseComObject(shell); }
		}

		static string ConvertStartupValue(object value) {
			return value == null ? null : (value as string ?? "");
		}

		static string ReadStartup(StartupMethod method) {
			if (method == StartupMethod.Shortcut) return StartupShortcut(false);
			if (method == StartupMethod.Registry) {
				using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
					return key == null ? null : ConvertStartupValue(key.GetValue(RunName));
			}
			dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
			try {
				service.Connect();
				dynamic folder = service.GetFolder(@"\");
				try {
					dynamic task;
					try { task = folder.GetTask(TaskName); }
					catch (FileNotFoundException) { return null; }
					catch (COMException e) {
						if (e.ErrorCode == unchecked((int)0x80070002)) return null;
						throw;
					}
					try {
						dynamic actions = task.Definition.Actions;
						return actions.Count == 1 && actions[1].Type == 0 ? (string)actions[1].Path : "";
					} finally { Marshal.FinalReleaseComObject(task); }
				} finally { Marshal.FinalReleaseComObject(folder); }
			} finally { Marshal.FinalReleaseComObject(service); }
		}

		static void WriteStartup(StartupMethod method, bool enable) {
			if (method == StartupMethod.Shortcut) {
				try {
					if (enable) StartupShortcut(true);
					else File.Delete(ShortcutPath());
				} catch (Exception error) {
					throw new IOException(StartupText("Не удалось изменить ярлык в папке «Автозагрузка». ",
						"Could not change the shortcut in the Startup folder. ") + error.Message, error);
				}
			} else if (method == StartupMethod.Registry) {
				using (var key = Registry.CurrentUser.CreateSubKey(RunKey)) {
					if (enable) key.SetValue(RunName, "\"" + StartupExe + "\"");
					else key.DeleteValue(RunName, false);
				}
			} else {
				ChangeStartupTask(enable);
			}
		}

		static void ChangeStartupTask(bool enable) {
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
      <UserId>" + System.Security.SecurityElement.Escape(Environment.UserDomainName + "\\" + Environment.UserName) + @"</UserId>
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
      <Command>" + System.Security.SecurityElement.Escape(StartupExe) + @"</Command>
    </Exec>
  </Actions>
</Task>";
			var file = enable ? Path.GetTempFileName() : null;
			try {
				if (enable) File.WriteAllText(file, xml, Encoding.Unicode);
				var info = new ProcessStartInfo {
					FileName = Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
					WindowStyle = ProcessWindowStyle.Hidden,
					UseShellExecute = true,
					Verb = "runas",
					Arguments = enable ? "/create /xml \"" + file + "\" /TN " + TaskName : "/delete /f /TN " + TaskName
				};
				using (var process = Process.Start(info)) {
					process.WaitForExit();
					if (process.ExitCode != 0)
						throw new IOException(StartupText("Ошибка планировщика заданий Windows. Код ", "Task Scheduler error code ") + process.ExitCode);
				}
			} finally {
				if (file != null) File.Delete(file);
			}
		}
	}
}
