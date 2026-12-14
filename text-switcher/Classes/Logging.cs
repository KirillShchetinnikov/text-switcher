// Created by BladeMight in 05.12.2016-18:55
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Mahou
{
	public static class Logging {
		public static string log { get { return LogPath(MahouUI.nPath, DateTime.Today); } }

		const int BatchDelay = 300;
		const int MaxPending = 1024;
		static readonly object gate = new object();
		static readonly Timer timer = new Timer(Flush, null, Timeout.Infinite, Timeout.Infinite);
		static List<Entry> pending = new List<Entry>();
		static bool scheduled, stopping;

		struct Entry {
			public string Profile, Text;
			public DateTime Time;
		}

		static string LogPath(string directory, DateTime day) {
			return Path.Combine(directory, "Logs", day.ToString("yyyy.MM.dd") + ".txt");
		}

		// Record only diagnostics. Never include typed text, key codes, clipboard or snippet data.
		public static void Log(Func<string> logmsgf, int msgtype = 0) {
			if (!MahouUI.LoggingEnabled) return;
			var now = DateTime.Now;
			var severity = msgtype == 1 ? "E" : msgtype == 2 ? "W" : "I";
			var text = now.ToString("HH:mm:ss.fff") + " [" + severity + "]: " + logmsgf();
			lock (gate) {
				if (stopping || pending.Count >= MaxPending) return;
				if (pending.Count == MaxPending - 1)
					text = "[W]: Log queue full. Further messages in this batch were skipped.";
				pending.Add(new Entry { Profile = MahouUI.nPath, Time = now, Text = text });
				if (scheduled) return;
				scheduled = true;
				timer.Change(BatchDelay, Timeout.Infinite);
			}
		}

		// Only one writer at a time. Never hold the producer lock during disk I/O.
		static void Flush(object state) {
			List<Entry> batch;
			lock (gate) {
				batch = pending;
				pending = new List<Entry>();
			}
			try {
				var output = new StringBuilder();
				for (int i = 0; i < batch.Count; i++) {
					var entry = batch[i];
					output.AppendLine(entry.Text);
					if (i + 1 < batch.Count && entry.Profile == batch[i + 1].Profile &&
					    entry.Time.Date == batch[i + 1].Time.Date) continue;
					#if VSCDEBUG
					Console.Write(output.ToString());
					#elif DEBUG
					Debug.Write(output.ToString());
					#else
					Directory.CreateDirectory(Path.Combine(entry.Profile, "Logs"));
					File.AppendAllText(LogPath(entry.Profile, entry.Time), output.ToString());
					#endif
					output.Clear();
				}
			} catch (Exception error) {
				// Don't feed failures back into the same queue.
				Debug.WriteLine("Log write failed: " + error.GetType().Name);
			} finally {
				lock (gate) {
					scheduled = pending.Count != 0;
					if (scheduled) timer.Change(stopping ? 0 : BatchDelay, Timeout.Infinite);
					else Monitor.PulseAll(gate);
				}
			}
		}

		internal static void Shutdown() {
			lock (gate) {
				stopping = true;
				// A slow or unreachable profile directory must not prevent exit.
				if (scheduled) Monitor.Wait(gate, 750);
				if (!scheduled) timer.Dispose();
			}
		}
	}
}
