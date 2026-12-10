using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Timer = System.Windows.Forms.Timer;

namespace Mahou {
	internal enum KeepAwakeMode {
		UntilDisabled,
		Minutes30,
		Hour1,
		Hours2,
		WhileProgramRuns
	}

	internal sealed class KeepAwake : IDisposable {
		internal const int WM_POWERBROADCAST = 0x0218;
		internal const int PBT_APMRESUMEAUTOMATIC = 0x0012;
		const uint POWER_REQUEST_CONTEXT_SIMPLE_STRING = 1;

		readonly Timer timer = new Timer { Interval = 2000 };
		readonly int sessionId;
		KeepAwakeMode mode;
		string processName;
		string reason;
		bool keepDisplayOn;
		SafeFileHandle request;
		bool displayRequested;

		internal event Action Changed;
		internal event Action RequestFailed;
		internal bool Enabled { get; private set; }
		internal bool Holding { get { return request != null; } }
		internal bool CanEnable { get { return mode != KeepAwakeMode.WhileProgramRuns || processName != null; } }
		internal DateTimeOffset? EndsAt { get; private set; }
		internal string ExecutableName { get { return processName == null ? "" : processName + ".exe"; } }

		internal KeepAwake() {
			using (var process = Process.GetCurrentProcess()) sessionId = process.SessionId;
			timer.Tick += (_, __) => Refresh();
		}

		internal void Configure(KeepAwakeMode mode, string executable, bool keepDisplayOn, string reason) {
			bool modeChanged = this.mode != mode;
			this.mode = mode;
			processName = ProgramExclusions.GetProcessName(executable);
			this.keepDisplayOn = keepDisplayOn;
			this.reason = reason;
			if (Enabled) {
				if (!CanEnable) {
					Stop();
					return;
				}
				if (modeChanged) SetDeadline();
				Refresh();
				UpdateTimer();
			}
			if (Changed != null) Changed();
		}

		internal void Start() {
			if (Enabled || !CanEnable) return;
			Enabled = true;
			SetDeadline();
			Refresh();
			UpdateTimer();
			if (Changed != null) Changed();
		}

		internal void Stop() {
			timer.Stop();
			Enabled = false;
			EndsAt = null;
			ReleaseRequest();
			if (Changed != null) Changed();
		}

		internal void Resume() {
			if (Enabled) Refresh(renewRequest: true);
		}

		void SetDeadline() {
			int minutes;
			switch (mode) {
				case KeepAwakeMode.Minutes30: minutes = 30; break;
				case KeepAwakeMode.Hour1: minutes = 60; break;
				case KeepAwakeMode.Hours2: minutes = 120; break;
				default: EndsAt = null; return;
			}
			EndsAt = DateTimeOffset.UtcNow.AddMinutes(minutes);
		}

		void UpdateTimer() {
			timer.Enabled = Enabled && (EndsAt.HasValue || mode == KeepAwakeMode.WhileProgramRuns);
		}

		void Refresh(bool renewRequest = false) {
			if (!Enabled) return;
			if (EndsAt.HasValue && EndsAt.Value <= DateTimeOffset.UtcNow) {
				Stop();
				return;
			}
			bool wasHolding = Holding;
			try {
				bool shouldHold = mode != KeepAwakeMode.WhileProgramRuns || IsProgramRunning();
				if (!shouldHold) ReleaseRequest();
				else if (!Holding || displayRequested != keepDisplayOn || renewRequest) AcquireRequest();
			} catch (Win32Exception error) {
				Logging.Log(() => "Could not apply keep-awake mode: " + error.Message, 1);
				Stop();
				if (RequestFailed != null) RequestFailed();
				return;
			}
			if (wasHolding != Holding && Changed != null) Changed();
		}

		bool IsProgramRunning() {
			var processes = Process.GetProcessesByName(processName);
			try {
				foreach (var process in processes) {
					try {
						if (process.SessionId == sessionId) return true;
					} catch (InvalidOperationException) {
						// The process exited while being queried.
					} catch (Win32Exception) {
						// A process in another session may deny access.
					}
				}
				return false;
			} finally {
				foreach (var process in processes) process.Dispose();
			}
		}

		void AcquireRequest() {
			var context = new ReasonContext { Flags = POWER_REQUEST_CONTEXT_SIMPLE_STRING, SimpleReason = reason };
			var next = PowerCreateRequest(ref context);
			if (next.IsInvalid || !PowerSetRequest(next, RequestType.SystemRequired) ||
			    (keepDisplayOn && !PowerSetRequest(next, RequestType.DisplayRequired))) {
				var error = new Win32Exception();
				next.Dispose();
				throw error;
			}
			ReleaseRequest();
			request = next;
			displayRequested = keepDisplayOn;
		}

		void ReleaseRequest() {
			if (request == null) return;
			if (displayRequested) PowerClearRequest(request, RequestType.DisplayRequired);
			PowerClearRequest(request, RequestType.SystemRequired);
			request.Dispose();
			request = null;
		}

		public void Dispose() {
			Enabled = false;
			timer.Dispose();
			ReleaseRequest();
		}

		enum RequestType { DisplayRequired, SystemRequired }

		// REASON_CONTEXT contains a union. Include its remaining fields to match the native layout on x86 and x64.
		[StructLayout(LayoutKind.Sequential)]
		struct ReasonContext {
			internal uint Version, Flags;
			[MarshalAs(UnmanagedType.LPWStr)]
			internal string SimpleReason;
			uint LocalizedReasonId, ReasonStringCount;
			IntPtr ReasonStrings;
		}

		[DllImport("kernel32.dll", SetLastError = true)]
		static extern SafeFileHandle PowerCreateRequest(ref ReasonContext context);

		[DllImport("kernel32.dll", SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		static extern bool PowerSetRequest(SafeFileHandle request, RequestType type);

		[DllImport("kernel32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		static extern bool PowerClearRequest(SafeFileHandle request, RequestType type);
	}
}
