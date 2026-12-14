using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Mahou {
	internal sealed class SambaSettingsStore : SettingsSyncStore {
		readonly string directoryPath;
		readonly string stateFile;
		readonly string shareSubfolder;
		readonly Dictionary<string, SettingsRevision> revisionCache = new Dictionary<string, SettingsRevision>(StringComparer.Ordinal);
		Session current;
		DateTime scannedWriteTime;

		sealed class Session {
			public string Folder { get; set; }
			public string BaselineId { get; set; }
			public string BaselineHash { get; set; }
			public long LastSyncUtcTicks { get; set; }
			public bool Automatic { get; set; }
		}

		internal SambaSettingsStore(string configPath, bool development) {
			shareSubfolder = development ? "TextSwitcher.Dev.Sync.v1" : "TextSwitcher.Sync.v1";
			directoryPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				"TextSwitcher", "Samba", ProfileFiles.Hash(shareSubfolder + "|" + Path.GetFullPath(configPath).ToUpperInvariant()));
			stateFile = Path.Combine(directoryPath, "connection.json");
			if (File.Exists(stateFile)) {
				current = ProfileFiles.ParseJson<Session>(File.ReadAllText(stateFile));
				if (current == null || String.IsNullOrEmpty(current.Folder)) throw new InvalidDataException();
			}
		}

		internal string Folder { get { return current == null ? null : current.Folder; } }
		internal long LastSyncUtcTicks { get { return current == null ? 0 : current.LastSyncUtcTicks; } }
		internal bool Automatic { get { return current != null && current.Automatic; } }
		internal override string BackupDirectory { get { return directoryPath; } }
		internal override string BaselineId { get { return current.BaselineId; } }
		internal override string BaselineHash { get { return current.BaselineHash; } }

		internal void Connect(string folder) {
			folder = folder.Trim();
			bool unc = folder.StartsWith(@"\\", StringComparison.Ordinal) &&
				!folder.StartsWith(@"\\?\", StringComparison.Ordinal) && !folder.StartsWith(@"\\.\", StringComparison.Ordinal);
			bool drive = folder.Length >= 3 && Char.IsLetter(folder[0]) && folder[1] == ':' &&
				(folder[2] == '\\' || folder[2] == '/');
			if (!unc && !drive) throw new ArgumentException();
			folder = Path.GetFullPath(folder);
			// Enumerate the folder because Windows file attributes are unavailable for a share root.
			using (var entries = Directory.EnumerateFileSystemEntries(folder).GetEnumerator()) entries.MoveNext();

			var shared = Directory.CreateDirectory(Path.Combine(folder, shareSubfolder)).FullName;
			var probe = Path.Combine(shared, Guid.NewGuid().ToString("N") + ".tmp");
			using (var stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096,
				FileOptions.DeleteOnClose)) stream.WriteByte(0);
			Save(new Session { Folder = folder, Automatic = true });
			revisionCache.Clear();
		}

		internal void Disconnect() {
			File.Delete(stateFile);
			current = null;
			revisionCache.Clear();
		}

		internal void SetAutomatic(bool enabled) {
			Save(new Session { Folder = current.Folder, Automatic = enabled, BaselineId = BaselineId, BaselineHash = BaselineHash,
				LastSyncUtcTicks = current.LastSyncUtcTicks });
		}

		internal override void SetBaseline(string id, string hash) {
			if (id == BaselineId && hash == BaselineHash) return;
			Save(new Session { Folder = current.Folder, Automatic = Automatic, BaselineId = id, BaselineHash = hash,
				LastSyncUtcTicks = DateTime.UtcNow.Ticks });
		}

		void Save(Session session) {
			Directory.CreateDirectory(directoryPath);
			ProfileFiles.WriteAtomic(stateFile, Encoding.UTF8.GetBytes(ProfileFiles.ToJson(session)));
			current = session;
		}

		protected override bool LooksUnchanged(SettingsRevision head, CancellationToken cancellation) {
			cancellation.ThrowIfCancellationRequested();
			var directory = new DirectoryInfo(Path.Combine(Folder, shareSubfolder));
			return directory.Exists && directory.LastWriteTimeUtc == scannedWriteTime;
		}

		protected override SettingsRevision[] ListRevisions(CancellationToken cancellation) {
			var directory = new DirectoryInfo(Path.Combine(Folder, shareSubfolder));
			// Sample before enumeration so a concurrent rename invalidates the probe.
			scannedWriteTime = directory.LastWriteTimeUtc;
			var found = new Dictionary<string, SettingsRevision>(StringComparer.Ordinal);
			foreach (var file in directory.EnumerateFiles("*.rev")) {
				cancellation.ThrowIfCancellationRequested();
				var id = Path.GetFileNameWithoutExtension(file.Name);
				if (!IsRevisionId(id) || file.Extension != ".rev") continue;
				SettingsRevision revision;
				var modified = file.LastWriteTimeUtc.ToString("o", CultureInfo.InvariantCulture);
				if (!revisionCache.TryGetValue(id, out revision) || revision.modifiedTime != modified) {
					using (var input = OpenRevision(file.FullName)) {
						var header = input.ReadLine();
						if (header == null) throw new InvalidDataException();
						revision = new SettingsRevision {
							id = id, description = header,
							modifiedTime = modified
						};
						if (revision.Parents().Any(parent => parent == id || !IsRevisionId(parent)))
							throw new InvalidDataException();
					}
				}
				found.Add(id, revision);
			}
			revisionCache.Clear();
			foreach (var revision in found) revisionCache.Add(revision.Key, revision.Value);
			return found.Values.ToArray();
		}

		internal override string Download(SettingsRevision revision, CancellationToken cancellation) {
			cancellation.ThrowIfCancellationRequested();
			using (var input = OpenRevision(RevisionPath(revision.id))) {
				if (input.ReadLine() != revision.description) throw new InvalidDataException();
				return input.ReadToEnd();
			}
		}

		internal override string Publish(string snapshot, IEnumerable<SettingsRevision> parents) {
			var id = Guid.NewGuid().ToString("N");
			var finalPath = RevisionPath(id);
			var temporary = Path.ChangeExtension(finalPath, ".tmp");
			var bytes = Encoding.UTF8.GetBytes(String.Join(" ", parents.Select(parent => parent.id)) + "\n" + snapshot);
			if (bytes.Length > ProfileFiles.SyncJsonLimit) throw new InvalidDataException();
			try {
				using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
					output.Write(bytes, 0, bytes.Length);
					output.Flush(true);
				}
				File.Move(temporary, finalPath);
			} finally { File.Delete(temporary); }
			return id;
		}

		string RevisionPath(string id) {
			if (!IsRevisionId(id)) throw new InvalidDataException();
			return Path.Combine(Folder, shareSubfolder, id + ".rev");
		}

		static bool IsRevisionId(string id) {
			Guid parsed;
			return Guid.TryParseExact(id, "N", out parsed) && parsed.ToString("N") == id;
		}

		static StreamReader OpenRevision(string path) {
			var stream = File.OpenRead(path);
			if (stream.Length <= ProfileFiles.SyncJsonLimit)
				return new StreamReader(stream, new UTF8Encoding(false, true), false);
			stream.Dispose();
			throw new InvalidDataException();
		}
	}
}
