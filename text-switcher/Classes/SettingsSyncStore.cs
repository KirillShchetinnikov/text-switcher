using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Mahou {
	internal sealed class SettingsRevision {
		public string id { get; set; }
		public string description { get; set; }
		public string modifiedTime { get; set; }

		internal string[] Parents() {
			return (description ?? "").Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries);
		}

		internal static SettingsRevision[] Heads(SettingsRevision[] revisions) {
			var parents = new HashSet<string>(revisions.SelectMany(revision => revision.Parents()), StringComparer.Ordinal);
			var heads = revisions.Where(revision => !parents.Contains(revision.id))
				.OrderByDescending(revision => revision.modifiedTime, StringComparer.Ordinal)
				.ThenBy(revision => revision.id, StringComparer.Ordinal).ToArray();
			if (revisions.Length != 0 && heads.Length == 0) throw new InvalidDataException();
			return heads;
		}

		internal bool DescendsFrom(string ancestor, SettingsRevision[] revisions) {
			var byId = revisions.ToDictionary(item => item.id, StringComparer.Ordinal);
			var seen = new HashSet<string>(StringComparer.Ordinal);
			var remaining = new Stack<string>();
			remaining.Push(id);
			while (remaining.Count != 0) {
				var current = remaining.Pop();
				if (current == ancestor) return true;
				SettingsRevision item;
				if (!seen.Add(current) || !byId.TryGetValue(current, out item)) continue;
				foreach (var parent in item.Parents()) remaining.Push(parent);
			}
			return false;
		}
	}

	internal abstract class SettingsSyncStore {
		internal abstract string BackupDirectory { get; }
		internal abstract string BaselineId { get; }
		internal abstract string BaselineHash { get; }
		internal abstract SettingsRevision[] ListRevisions();
		internal abstract string Download(SettingsRevision revision);
		internal abstract string Publish(string snapshot, IEnumerable<SettingsRevision> parents);
		internal abstract void SetBaseline(string id, string hash);
	}
}
