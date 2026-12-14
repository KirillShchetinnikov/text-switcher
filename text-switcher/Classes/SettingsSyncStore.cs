using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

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
		internal sealed class History {
			internal SettingsRevision[] Heads;
			internal bool DescendsFromBaseline;
		}

		readonly Stopwatch sinceScan = new Stopwatch();
		SettingsRevision singleHead;

		// A cheap probe may only postpone an idle poll. Never merge, publish or
		// resolve a conflict using cached ancestry, even on a manual refresh.
		internal History ReadHistory(string baseline, bool idle, CancellationToken cancellation) {
			cancellation.ThrowIfCancellationRequested();
			if (idle && singleHead != null && singleHead.id == baseline &&
				sinceScan.Elapsed < TimeSpan.FromMinutes(15) && LooksUnchanged(singleHead, cancellation))
				return null;

			singleHead = null;
			var revisions = ListRevisions(cancellation);
			cancellation.ThrowIfCancellationRequested();
			var heads = SettingsRevision.Heads(revisions);
			var descendant = heads.Length == 1 && heads[0].id != baseline &&
				!String.IsNullOrEmpty(baseline) && heads[0].DescendsFrom(baseline, revisions);
			if (heads.Length == 1) singleHead = heads[0];
			sinceScan.Restart();
			return new History { Heads = heads, DescendsFromBaseline = descendant };
		}

		internal abstract string BackupDirectory { get; }
		internal abstract string BaselineId { get; }
		internal abstract string BaselineHash { get; }
		protected abstract bool LooksUnchanged(SettingsRevision head, CancellationToken cancellation);
		protected abstract SettingsRevision[] ListRevisions(CancellationToken cancellation);
		internal abstract string Download(SettingsRevision revision, CancellationToken cancellation);
		internal abstract string Publish(string snapshot, IEnumerable<SettingsRevision> parents);
		internal abstract void SetBaseline(string id, string hash);
	}
}
