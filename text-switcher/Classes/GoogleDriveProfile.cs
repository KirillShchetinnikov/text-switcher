using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Mahou {
	internal static class GoogleDriveProfile {
		static readonly string[] Hotkeys = {
			"ConvertLastWord", "ConvertSelectedText", "ConvertLastLine", "ConvertLastWords",
			"SelectedTextToTitleCase", "SelectedTextToRandomCase", "SelectedTextToSwapCase",
			"SelectedToUpper", "SelectedToLower", "SelectedTextTransliteration", "SelectedTextToCustomConv",
			"ToggleSymbolIgnoreMode", "CycleCase", "ShowCMenuUnderMouse", "ShowSelectionTranslate",
			"ToggleLangPanel", "ToggleMahou", "ToggleMainWindow", "RestartMahou", "ExitMahou"
		};
		static readonly string[] ConversionFlags = {
			"OneLayoutWholeWord", "ConvertSelectionLayoutSwitching", "ConvertSelectionLayoutSwitchingPlus",
			"AddOneEnterToLastWord", "AddOneSpaceToLastWord", "RePress", "ReSelect", "BlockMahouHotkeysWithCtrl"
		};

		internal static string Capture(INI settings) {
			return ReadSettings((section, key) => settings.GetValue(section, key));
		}

		internal static string Normalize(string snapshot) {
			var settings = GoogleDriveSync.Parse<Dictionary<string, string>>(snapshot);
			if (settings == null) throw new InvalidDataException();
			return ReadSettings((section, key) => {
				string value;
				if (!settings.TryGetValue(section + "/" + key, out value)) throw new InvalidDataException();
				return value;
			});
		}

		internal static string Merge(string original, string normalizedSnapshot) {
			var settings = new INI(original);
			var incoming = GoogleDriveSync.Parse<SortedDictionary<string, string>>(normalizedSnapshot);
			foreach (var pair in incoming) {
				var path = pair.Key.Split('/');
				settings.SetValue(path[0], path[1], pair.Value);
			}
			return settings.Raw;
		}

		static string ReadSettings(Func<string, string, string> read) {
			var portable = new SortedDictionary<string, string>(StringComparer.Ordinal);
			foreach (var hotkey in Hotkeys) {
				var key = hotkey + "_Key";
				int code;
				if (!Int32.TryParse(read("Hotkeys", key), NumberStyles.Integer, CultureInfo.InvariantCulture, out code) ||
					code < 0 || code > UInt16.MaxValue) throw new InvalidDataException();
				portable.Add("Hotkeys/" + key, code.ToString(CultureInfo.InvariantCulture));
				AddFlag(portable, read, "Hotkeys", hotkey + "_Enabled");
				if (hotkey != "RestartMahou") AddFlag(portable, read, "Hotkeys", hotkey + "_Double");
				var modsKey = hotkey + (hotkey == "ShowCMenuUnderMouse" || hotkey == "SelectedTextToCustomConv" ? "_Mods" : "_Modifiers");
				var modifiers = read("Hotkeys", modsKey);
				if (modifiers == null || modifiers.Length > 64 || modifiers.IndexOfAny(new[] {'\r', '\n', '\0'}) >= 0)
					throw new InvalidDataException();
				portable.Add("Hotkeys/" + modsKey, modifiers);
			}
			foreach (var flag in ConversionFlags) AddFlag(portable, read, "Functions", flag);
			AddFlag(portable, read, "Timings", "UsePasteInCS");
			return GoogleDriveSync.ToJson(portable);
		}

		static void AddFlag(IDictionary<string, string> settings, Func<string, string, string> read, string section, string key) {
			bool value;
			if (!Boolean.TryParse(read(section, key), out value)) throw new InvalidDataException();
			settings.Add(section + "/" + key, value.ToString());
		}
	}
}
