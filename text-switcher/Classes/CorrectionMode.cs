using System;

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

		internal static CorrectionMode Resolve(CorrectionMode mode, string correction) {
			if (mode != CorrectionMode.Automatic) return mode;
			return correction.Length <= UnicodeLimit ? CorrectionMode.Unicode : CorrectionMode.Clipboard;
		}
	}
}
