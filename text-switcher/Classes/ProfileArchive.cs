using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Mahou {
	internal static class ProfileArchive {
		const string ManifestName = "manifest.json";
		const int DataLimit = 64 * 1024 * 1024;
		const int ManifestLimit = 8192;
		static readonly Encoding Utf8 = new UTF8Encoding(false, true);
		static readonly string[] ProfileNames = {
			"snippets.txt", "AS_dict.txt", "TSDict.txt", "CustomConversion.txt", "ASsymDiff.txt",
			"LayoutReplaces.txt", "LayoutKeyCodeReplace.txt", ProfileFiles.MenuName, ProfileFiles.SettingsName
		};

		sealed class Manifest {
			public int Version { get; set; }
			public Dictionary<string, string> Files { get; set; }
		}

		internal static string RecoveryPath(string configPath, bool development) {
			var profile = (development ? "dev|" : "stable|") + Path.GetFullPath(configPath).ToUpperInvariant();
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				"TextSwitcher", "Backups", ProfileFiles.Hash(profile), "previous.zip");
		}

		internal static Dictionary<string, byte[]> Capture(string configPath, string config) {
			var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
			var ini = Utf8.GetBytes(FilterIni(config, false));
			if (ini.Length > DataLimit) throw new InvalidDataException();
			ValidateIni(Utf8.GetString(ini));
			files.Add(ProfileFiles.SettingsName, ini);
			int remaining = DataLimit - ini.Length;
			var directory = Path.GetDirectoryName(configPath);
			foreach (var name in ProfileNames) {
				if (name == ProfileFiles.SettingsName) continue;
				var path = name == ProfileFiles.MenuName ? ProfileFiles.ReadMenuPath(directory) : Path.Combine(directory, name);
				var data = ReadOptionalFile(path, remaining);
				if (data == null) continue;
				files.Add(name, data);
				remaining -= data.Length;
			}
			return files;
		}

		internal static Dictionary<string, string> FileHashes(Dictionary<string, byte[]> files) {
			return files.ToDictionary(file => file.Key, file => ProfileFiles.Hash(file.Value), StringComparer.Ordinal);
		}

		internal static void Write(string path, Dictionary<string, byte[]> files, Dictionary<string, string> hashes = null) {
			var manifest = new Manifest { Version = 1, Files = hashes ?? FileHashes(files) };
			ProfileFiles.WriteAtomic(path, stream => {
				using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true)) {
					WriteEntry(archive, ManifestName, Utf8.GetBytes(ProfileFiles.ToJson(manifest)));
					foreach (var file in files) WriteEntry(archive, file.Key, file.Value);
				}
			});
		}

		static void WriteEntry(ZipArchive archive, string name, byte[] data) {
			using (var entry = archive.CreateEntry(name, CompressionLevel.Optimal).Open())
				entry.Write(data, 0, data.Length);
		}

		internal static Dictionary<string, byte[]> Read(string path) {
			using (var stream = File.OpenRead(path)) {
				if (stream.Length > DataLimit + 1024 * 1024) throw new InvalidDataException();
				using (var archive = new ZipArchive(stream, ZipArchiveMode.Read)) {
					if (archive.Entries.Count > ProfileNames.Length + 1) throw new InvalidDataException();
					var unique = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
					foreach (var entry in archive.Entries) {
						if ((entry.FullName != ManifestName && !ProfileNames.Contains(entry.FullName)) ||
							unique.ContainsKey(entry.FullName)) throw new InvalidDataException();
						unique.Add(entry.FullName, entry);
					}
					ZipArchiveEntry index;
					if (!unique.TryGetValue(ManifestName, out index) || !unique.ContainsKey(ProfileFiles.SettingsName))
						throw new InvalidDataException();
					var manifest = ProfileFiles.ParseJson<Manifest>(Utf8.GetString(ReadEntry(index, ManifestLimit)));
					if (manifest == null || manifest.Version != 1 || manifest.Files == null || manifest.Files.Count != unique.Count - 1)
						throw new InvalidDataException();
					unique.Remove(ManifestName);

					var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
					int remaining = DataLimit;
					foreach (var entry in unique) {
						var data = ReadEntry(entry.Value, remaining);
						string hash;
						if (!manifest.Files.TryGetValue(entry.Key, out hash) || hash != ProfileFiles.Hash(data))
							throw new InvalidDataException();
						files.Add(entry.Key, data);
						remaining -= data.Length;
					}
					var ini = Utf8.GetString(files[ProfileFiles.SettingsName]);
					ValidateIni(ini);
					return files;
				}
			}
		}

		static byte[] ReadEntry(ZipArchiveEntry entry, int remaining) {
			using (var stream = entry.Open()) return ReadExact(stream, entry.Length, remaining);
		}

		static void ValidateIni(string raw) {
			var ini = new INI(raw);
			if (raw.IndexOf('\0') >= 0 || ini.HasSection("Functions") < 0 || ini.HasSection("Hotkeys") < 0)
				throw new InvalidDataException();
		}

		static byte[] ReadOptionalFile(string path, int remaining) {
			try {
				using (var stream = File.OpenRead(path)) return ReadExact(stream, stream.Length, remaining);
			} catch (FileNotFoundException) { return null; }
			catch (DirectoryNotFoundException) { return null; }
		}

		static byte[] ReadExact(Stream stream, long length, int remaining) {
			if (length < 0 || length > remaining) throw new InvalidDataException();
			var data = new byte[(int)length];
			int offset = 0;
			while (offset < data.Length) {
				int count = stream.Read(data, offset, data.Length - offset);
				if (count == 0) throw new InvalidDataException();
				offset += count;
			}
			if (stream.ReadByte() != -1) throw new InvalidDataException();
			return data;
		}

		internal static void Restore(string configPath, string currentConfig, string recoveryPath,
			Dictionary<string, byte[]> files, Action reload) {
			var directory = Path.GetDirectoryName(configPath);
			var before = Capture(configPath, currentConfig);
			Directory.CreateDirectory(Path.GetDirectoryName(recoveryPath));
			Write(recoveryPath, before);

			// Restore the configuration last. It controls which of the other files are loaded.
			var targets = ProfileNames.Where(files.ContainsKey).ToArray();
			var applied = new List<string>();
			var originalIni = File.ReadAllBytes(configPath);
			bool menuExisted = File.Exists(Path.Combine(directory, ProfileFiles.MenuName));
			var restoredIni = Utf8.GetString(files[ProfileFiles.SettingsName]);
			try {
				foreach (var name in targets) {
					if (name == ProfileFiles.SettingsName)
						ProfileFiles.WriteAtomic(configPath, Utf8.GetBytes(MergeIni(currentConfig, restoredIni)));
					else ProfileFiles.WriteAtomic(Path.Combine(directory, name), files[name]);
					applied.Add(name);
				}
				reload();
			} catch (Exception failure) {
				var errors = new List<Exception> { failure };
				for (int index = applied.Count - 1; index >= 0; index--) {
					var name = applied[index];
					try {
						byte[] previous;
						if (name == ProfileFiles.SettingsName) ProfileFiles.WriteAtomic(configPath, originalIni);
						else if ((name != ProfileFiles.MenuName || menuExisted) && before.TryGetValue(name, out previous))
							ProfileFiles.WriteAtomic(Path.Combine(directory, name), previous);
						else File.Delete(Path.Combine(directory, name));
					} catch (Exception error) { errors.Add(error); }
				}
				try { reload(); } catch (Exception error) { errors.Add(error); }
				if (errors.Count > 1) throw new AggregateException(errors);
				throw;
			}
		}

		static string MergeIni(string current, string incoming) {
			var target = new INI(FilterIni(incoming, false) + FilterIni(current, true));
			var original = new INI(current);
			target.SetValue("Functions", "AppDataConfigs", original.GetValue("Functions", "AppDataConfigs"));
			target.SetValue("Functions", "ReadOnlyNA", original.GetValue("Functions", "ReadOnlyNA"));
			target.SetValue("Updates", "LatestCommit", original.GetValue("Updates", "LatestCommit"));
			return target.Raw;
		}

		static string FilterIni(string raw, bool connectionsOnly) {
			var result = new StringBuilder();
			string section = "";
			using (var reader = new StringReader(raw)) {
				string line;
				while ((line = reader.ReadLine()) != null) {
					var trimmed = line.Trim();
					if (trimmed.Length > 2 && trimmed[0] == '[' && trimmed[trimmed.Length - 1] == ']')
						section = trimmed.Substring(1, trimmed.Length - 2).Trim();
					bool connection = section.Equals("Sync", StringComparison.OrdinalIgnoreCase) ||
						section.Equals("Proxy", StringComparison.OrdinalIgnoreCase);
					if (connectionsOnly == connection) result.AppendLine(line);
				}
			}
			return result.ToString();
		}
	}
}
