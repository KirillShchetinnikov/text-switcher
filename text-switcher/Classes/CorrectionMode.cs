using System;
using System.Collections.Generic;
using System.Linq;

namespace Mahou {
	internal enum CorrectionMode { Automatic, Clipboard, Keyboard, Unicode }

	internal static class CorrectionModes {
		internal const int UnicodeLimit = 32;

		internal static CorrectionMode Read(string value, string legacyUsePaste) {
			CorrectionMode mode;
			if (Enum.TryParse(value, true, out mode) && Enum.IsDefined(typeof(CorrectionMode), mode))
				return mode;
			bool paste;
			if (Boolean.TryParse(legacyUsePaste, out paste))
				return paste ? CorrectionMode.Clipboard : CorrectionMode.Keyboard;
			return CorrectionMode.Automatic;
		}

		internal static Dictionary<string, CorrectionMode> ReadPrograms(string value) {
			var rules = new Dictionary<string, CorrectionMode>(StringComparer.OrdinalIgnoreCase);
			foreach (var pair in (value ?? "").Split('|')) {
				int split = pair.IndexOf(':');
				CorrectionMode mode;
				if (split <= 0 || !Enum.TryParse(pair.Substring(0, split), true, out mode) ||
					!Enum.IsDefined(typeof(CorrectionMode), mode)) continue;
				var name = ProgramExclusions.GetProcessName(pair.Substring(split + 1));
				if (name != null) rules[name] = mode;
			}
			return rules;
		}

		internal static string WritePrograms(IEnumerable<KeyValuePair<string, CorrectionMode>> rules) {
			// Neither delimiter is valid in a Windows executable name.
			return String.Join("|", rules.Select(rule => rule.Value + ":" + rule.Key + ".exe"));
		}

		internal static CorrectionMode Resolve(CorrectionMode mode, string correction) {
			if (mode != CorrectionMode.Automatic) return mode;
			return correction.Length <= UnicodeLimit ? CorrectionMode.Unicode : CorrectionMode.Clipboard;
		}
	}
}
