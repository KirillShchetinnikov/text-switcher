using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Mahou {
	internal sealed class ProgramExclusions {
		const string FormatPrefix = "v2:";
		const string LegacyPrefix = ":";
		static readonly char[] InvalidNameChars = Path.GetInvalidFileNameChars();
		readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		readonly HashSet<string> legacyAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		internal sealed class Entry {
			internal readonly string ProcessName;
			internal readonly bool LegacyAlias;

			internal Entry(string processName, bool legacyAlias = false) {
				ProcessName = processName;
				LegacyAlias = legacyAlias;
			}

			internal bool Matches(string processName) {
				return String.Equals(ProcessName, processName, StringComparison.OrdinalIgnoreCase) ||
					(LegacyAlias && String.Equals(ProcessName, processName.Replace(' ', '_'), StringComparison.OrdinalIgnoreCase));
			}

			public override string ToString() {
				return ProcessName + ".exe";
			}
		}

		internal readonly IReadOnlyList<Entry> Entries;
		internal bool IsEmpty { get { return names.Count == 0; } }

		ProgramExclusions(Entry[] entries) {
			Entries = Array.AsReadOnly(entries);
			foreach (var entry in entries) {
				names.Add(entry.ProcessName);
				if (entry.LegacyAlias)
					legacyAliases.Add(entry.ProcessName);
			}
		}

		internal bool Matches(string processName) {
			return names.Contains(processName) ||
				(legacyAliases.Count > 0 && processName.IndexOf(' ') >= 0 &&
				 legacyAliases.Contains(processName.Replace(' ', '_')));
		}

		internal static Entry FromExecutableName(string value) {
			var name = (value ?? "").Trim();
			if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
				name = name.Substring(0, name.Length - 4);
			if (String.IsNullOrWhiteSpace(name) || name == "." || name == ".." ||
			    name.IndexOfAny(InvalidNameChars) >= 0)
				return null;
			return new Entry(name);
		}

		internal static ProgramExclusions Read(string value) {
			value = value ?? "";
			bool formatted = value.StartsWith(FormatPrefix, StringComparison.Ordinal);
			// Earlier versions separated entries with whitespace and stored newlines as ^cr^lf.
			var parts = formatted ? value.Substring(FormatPrefix.Length).Split('|') :
				value.Replace("^cr^lf", "\n").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
			var entries = new List<Entry>();
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var part in parts) {
				bool legacy = !formatted || part.StartsWith(LegacyPrefix, StringComparison.Ordinal);
				var entry = FromExecutableName(formatted && legacy ? part.Substring(LegacyPrefix.Length) : part);
				if (entry == null || !seen.Add(entry.ProcessName))
					continue;
				// An underscore in a legacy entry matched both underscores and spaces.
				entries.Add(new Entry(entry.ProcessName, legacy && entry.ProcessName.IndexOf('_') >= 0));
			}
			return new ProgramExclusions(entries.ToArray());
		}

		internal static string Write(IEnumerable<Entry> entries) {
			// Pipe and colon cannot occur in a Windows executable name.
			return FormatPrefix + String.Join("|", entries.Select(entry =>
				(entry.LegacyAlias ? LegacyPrefix : "") + entry.ToString()));
		}
	}
}
