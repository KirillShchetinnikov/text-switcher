using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Mahou {
	internal sealed class AutomaticProfileBackup {
		readonly string stateFile;
		readonly string configPath;
		readonly string namePrefix;
		State state = new State();
		bool stateNeedsSave;

		sealed class State {
			public string Folder { get; set; }
			public bool Enabled { get; set; }
			public string Fingerprint { get; set; }
			public string LatestFile { get; set; }
			public long LatestUtcTicks { get; set; }
		}

		internal AutomaticProfileBackup(string configPath, bool development) {
			this.configPath = configPath;
			namePrefix = development ? "TextSwitcher.Dev-auto-" : "TextSwitcher-auto-";
			var directory = Path.GetDirectoryName(ProfileArchive.RecoveryPath(configPath, development));
			stateFile = Path.Combine(directory, "automatic.json");
			if (File.Exists(stateFile)) {
				try {
					state = ProfileFiles.ParseJson<State>(File.ReadAllText(stateFile)) ?? new State();
				} catch (ArgumentException) { }
				catch (InvalidOperationException) { }
			}
		}

		internal string Folder { get { return state.Folder; } }
		internal bool Enabled { get { return state.Enabled && !String.IsNullOrEmpty(Folder); } }
		internal DateTime? LatestTime {
			get {
				var ticks = state.LatestUtcTicks;
				if (ticks < 1 || ticks > DateTime.MaxValue.Ticks) return null;
				return new DateTime(ticks, DateTimeKind.Utc).ToLocalTime();
			}
		}

		internal void ChooseFolder(string folder) {
			folder = Path.GetFullPath(folder);
			if (String.Equals(folder, Folder, StringComparison.OrdinalIgnoreCase)) return;
			Save(new State { Folder = folder, Enabled = Enabled || String.IsNullOrEmpty(Folder) });
		}

		internal void SetEnabled(bool enabled) {
			Save(new State {
				Folder = Folder, Enabled = enabled, Fingerprint = state.Fingerprint,
				LatestFile = state.LatestFile, LatestUtcTicks = state.LatestUtcTicks
			});
		}

		internal void SaveIfChanged(string settings) {
			var folder = Folder;
			var files = ProfileArchive.Capture(configPath, settings);
			var hashes = ProfileArchive.FileHashes(files);
			var fingerprint = ProfileFiles.Hash(String.Join("\n", hashes.OrderBy(file => file.Key, StringComparer.Ordinal)
				.Select(file => file.Key + "=" + file.Value)));
			if (fingerprint == state.Fingerprint && !String.IsNullOrEmpty(state.LatestFile) &&
				Path.GetFileName(state.LatestFile) == state.LatestFile && File.Exists(Path.Combine(folder, state.LatestFile))) {
				if (stateNeedsSave) Save(state);
				return;
			}

			var now = DateTime.UtcNow;
			var fileName = namePrefix + now.ToLocalTime().ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + "-" +
				Guid.NewGuid().ToString("N").Substring(0, 8) + ".zip";
			ProfileArchive.Write(Path.Combine(folder, fileName), files, hashes);
			// Remember a completed ZIP even if writing the local tracking file fails.
			state = new State {
				Folder = folder, Enabled = true, Fingerprint = fingerprint, LatestFile = fileName, LatestUtcTicks = now.Ticks
			};
			stateNeedsSave = true;
			Save(state);
		}

		void Save(State updated) {
			Directory.CreateDirectory(Path.GetDirectoryName(stateFile));
			ProfileFiles.WriteAtomic(stateFile, Encoding.UTF8.GetBytes(ProfileFiles.ToJson(updated)));
			state = updated;
			stateNeedsSave = false;
		}
	}
}
