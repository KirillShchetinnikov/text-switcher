using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Mahou {
	[Flags]
	internal enum ExcludedFeatures {
		None = 0,
		Conversion = 1,
		Hotkeys = 2,
		LayoutKeys = 4,
		Snippets = 8,
		AutoSwitch = 16,
		CaretIndicator = 32,
		Overlay = 64
	}

	internal sealed class ProgramExclusions {
		const string FormatPrefix = "v3:";
		const string PreviousFormatPrefix = "v2:";
		internal const ExcludedFeatures DefaultFeatures = ExcludedFeatures.Conversion | ExcludedFeatures.Hotkeys |
			ExcludedFeatures.Snippets | ExcludedFeatures.AutoSwitch;
		static readonly char[] InvalidNameChars = Path.GetInvalidFileNameChars();
		readonly Dictionary<string, ExcludedFeatures> names = new Dictionary<string, ExcludedFeatures>(StringComparer.OrdinalIgnoreCase);
		readonly Dictionary<string, ExcludedFeatures> legacyAliases = new Dictionary<string, ExcludedFeatures>(StringComparer.OrdinalIgnoreCase);

		internal sealed class Entry {
			internal readonly string ProcessName;
			internal readonly ExcludedFeatures Features;
			internal readonly ExcludedFeatures LegacyFeatures;

			internal Entry(string processName, ExcludedFeatures features, ExcludedFeatures legacyFeatures = ExcludedFeatures.None) {
				ProcessName = processName;
				Features = features;
				LegacyFeatures = features & legacyFeatures;
			}

			public override string ToString() {
				return ProcessName + ".exe";
			}
		}

		internal readonly IReadOnlyList<Entry> Entries;
		internal bool IsEmpty { get { return names.Count == 0; } }
		internal readonly bool HasOverlay;

		ProgramExclusions(IEnumerable<Entry> entries) {
			Entries = Array.AsReadOnly(entries.GroupBy(entry => entry.ProcessName, StringComparer.OrdinalIgnoreCase)
				.Select(group => new Entry(group.Key,
					group.Aggregate(ExcludedFeatures.None, (flags, entry) => flags | entry.Features),
					group.Aggregate(ExcludedFeatures.None, (flags, entry) => flags | entry.LegacyFeatures))).ToArray());
			foreach (var entry in Entries) {
				if (entry.Features != ExcludedFeatures.None)
					names.Add(entry.ProcessName, entry.Features);
				if (entry.LegacyFeatures != ExcludedFeatures.None)
					legacyAliases.Add(entry.ProcessName, entry.LegacyFeatures);
				HasOverlay |= (entry.Features & ExcludedFeatures.Overlay) != 0;
			}
		}

		internal ExcludedFeatures ForProcess(string processName) {
			ExcludedFeatures features, aliases;
			names.TryGetValue(processName, out features);
			if (legacyAliases.Count > 0 && processName.IndexOf(' ') >= 0 &&
				legacyAliases.TryGetValue(processName.Replace(' ', '_'), out aliases))
				features |= aliases;
			return features;
		}

		internal static Entry FromExecutableName(string value) {
			var name = GetProcessName(value);
			return name == null ? null : new Entry(name, DefaultFeatures);
		}

		internal static string GetProcessName(string value) {
			var name = (value ?? "").Trim();
			if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
				name = name.Substring(0, name.Length - 4);
			if (String.IsNullOrWhiteSpace(name) || name == "." || name == ".." ||
			    name.IndexOfAny(InvalidNameChars) >= 0)
				return null;
			return name;
		}

		internal static ProgramExclusions Read(string value, ExcludedFeatures previousFeatures = DefaultFeatures,
			string snippets = "", string autoSwitch = "", string overlays = "") {
			value = value ?? "";
			var entries = new List<Entry>();
			if (value.StartsWith(FormatPrefix, StringComparison.Ordinal)) {
				foreach (var part in value.Substring(FormatPrefix.Length).Split('|')) {
					var fields = part.Split(new[] { ':' }, 3);
					int features, aliases;
					if (fields.Length != 3 || !Int32.TryParse(fields[0], out features) || !Int32.TryParse(fields[1], out aliases))
						continue;
					var entry = FromExecutableName(fields[2]);
					if (entry != null)
						entries.Add(new Entry(entry.ProcessName, (ExcludedFeatures)features, (ExcludedFeatures)aliases));
				}
				return new ProgramExclusions(entries);
			}

			bool formatted = value.StartsWith(PreviousFormatPrefix, StringComparison.Ordinal);
			// Earlier versions separated entries with whitespace and stored newlines as ^cr^lf.
			var parts = formatted ? value.Substring(PreviousFormatPrefix.Length).Split('|') :
				value.Replace("^cr^lf", "\n").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var part in parts) {
				bool legacy = !formatted || part.StartsWith(":", StringComparison.Ordinal);
				var entry = FromExecutableName(formatted && legacy ? part.Substring(1) : part);
				if (entry != null && seen.Add(entry.ProcessName)) {
					// An underscore in a legacy entry also matched a space.
					var aliases = legacy && entry.ProcessName.IndexOf('_') >= 0 ? previousFeatures : ExcludedFeatures.None;
					entries.Add(new Entry(entry.ProcessName, previousFeatures, aliases));
				}
			}
			AddPreviousList(entries, snippets, ExcludedFeatures.Snippets);
			AddPreviousList(entries, autoSwitch, ExcludedFeatures.AutoSwitch);
			AddPreviousList(entries, overlays, ExcludedFeatures.Overlay);
			return new ProgramExclusions(entries);
		}

		static void AddPreviousList(List<Entry> entries, string value, ExcludedFeatures feature) {
			foreach (var part in value.Split('|')) {
				var entry = FromExecutableName(part);
				if (entry != null)
					entries.Add(new Entry(entry.ProcessName, feature));
			}
		}

		internal static string Write(IEnumerable<Entry> entries) {
			// Pipe and colon cannot occur in a Windows executable name.
			return FormatPrefix + String.Join("|", entries.Select(entry =>
				(int)entry.Features + ":" + (int)entry.LegacyFeatures + ":" + entry));
		}
	}
}
