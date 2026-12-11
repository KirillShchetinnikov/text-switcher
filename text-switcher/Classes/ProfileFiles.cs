using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace Mahou {
	internal static class ProfileFiles {
		internal const string SettingsName = "TextSwitcher.ini";
		internal const string MenuName = "TextSwitcher.mm";
		internal const int SyncJsonLimit = 1024 * 1024;
		const string LegacySettingsName = "Mahou.ini";
		const string LegacyMenuName = "Mahou.mm";
		internal static readonly string AppDataDirectory = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TextSwitcher");

		internal static string SettingsPath(string directory) {
			return Path.Combine(directory, SettingsName);
		}

		internal static string Hash(string value) {
			return Hash(Encoding.UTF8.GetBytes(value));
		}

		internal static string Hash(byte[] bytes) {
			using (var sha = SHA256.Create())
				return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
		}

		internal static string ToJson(object value) {
			return new JavaScriptSerializer { MaxJsonLength = SyncJsonLimit }.Serialize(value);
		}

		internal static T ParseJson<T>(string value) {
			return new JavaScriptSerializer { MaxJsonLength = SyncJsonLimit }.Deserialize<T>(value);
		}

		internal static void WriteAtomic(string path, byte[] bytes) {
			WriteAtomic(path, stream => stream.Write(bytes, 0, bytes.Length));
		}

		internal static void WriteAtomic(string path, Action<Stream> write) {
			var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try {
				using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
					write(stream);
					stream.Flush(true);
				}
				if (File.Exists(path)) File.Replace(temporary, path, null);
				else File.Move(temporary, path);
			} finally { File.Delete(temporary); }
		}

		internal static string ReadSettingsPath(string directory) {
			var path = SettingsPath(directory);
			var legacy = Path.Combine(directory, LegacySettingsName);
			return !File.Exists(path) && File.Exists(legacy) ? legacy : path;
		}

		internal static void ImportSettings(string directory) {
			CopyIfMissing(Path.Combine(directory, LegacySettingsName), SettingsPath(directory));
		}

		internal static void ImportMenu(string directory) {
			CopyIfMissing(Path.Combine(directory, LegacyMenuName), Path.Combine(directory, MenuName));
		}

		internal static string ReadMenuPath(string directory) {
			var path = Path.Combine(directory, MenuName);
			var legacy = Path.Combine(directory, LegacyMenuName);
			return !File.Exists(path) && File.Exists(legacy) ? legacy : path;
		}

		internal static void ImportAppData() {
			var legacy = Path.Combine(Path.GetDirectoryName(AppDataDirectory), "Mahou");
			ImportAppData(legacy, AppDataDirectory);
		}

		internal static void ImportAppData(string legacy, string current) {
			var source = new DirectoryInfo(legacy);
			var oldSettings = Path.Combine(legacy, LegacySettingsName);
			if (!File.Exists(oldSettings) || File.Exists(SettingsPath(current)) ||
			    (source.Attributes & FileAttributes.ReparsePoint) != 0)
				return;

			CopyProfileDirectory(source, current, true);
			// Write the settings last so an interrupted copy can be retried on the next launch.
			CopyIfMissing(oldSettings, SettingsPath(current));
		}

		static void CopyProfileDirectory(DirectoryInfo source, string target, bool profileRoot = false) {
			var destination = Directory.CreateDirectory(target);
			if ((destination.Attributes & FileAttributes.ReparsePoint) != 0)
				throw new IOException("Cannot migrate settings into a redirected directory: " + target);
			foreach (var entry in source.EnumerateFileSystemInfos()) {
				if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
					continue;
				var directory = entry as DirectoryInfo;
				if (directory != null) {
					CopyProfileDirectory(directory, Path.Combine(target, directory.Name));
					continue;
				}
				if (profileRoot && (String.Equals(entry.Name, LegacySettingsName, StringComparison.OrdinalIgnoreCase) ||
				    String.Equals(entry.Name, SettingsName, StringComparison.OrdinalIgnoreCase) ||
				    String.Equals(entry.Name, "Mahou.exe", StringComparison.OrdinalIgnoreCase) ||
				    String.Equals(entry.Name, "Mahou.exe.config", StringComparison.OrdinalIgnoreCase)))
					continue;
				var name = profileRoot && String.Equals(entry.Name, LegacyMenuName, StringComparison.OrdinalIgnoreCase)
					? MenuName : entry.Name;
				CopyIfMissing(entry.FullName, Path.Combine(target, name));
			}
		}

		internal static void CopyIfMissing(string source, string target) {
			if (!File.Exists(source) || File.Exists(target)) return;
			var temporary = Path.Combine(Path.GetDirectoryName(target), ".text-switcher-import-" + Guid.NewGuid().ToString("N"));
			try {
				File.Copy(source, temporary);
				try { File.Move(temporary, target); }
				catch (IOException) {
					if (!File.Exists(target)) throw;
				}
			} finally {
				File.Delete(temporary);
			}
		}
	}
}
