using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Mahou
{
	/// <summary>
	/// Extra background threads.
	/// </summary>
	public static class Threads {
		static MethodInfo TaskRun;
		public static Task Run(Action t, TaskCreationOptions o = TaskCreationOptions.None) {
			// Use Task.Run if it's available, .Net 4.5+
			if (TaskRun == null) {
				TaskRun = typeof(Task).GetMethod("Run", BindingFlags.Public | BindingFlags.Static,
					null, new[] { typeof(Action) }, null
		        );
			}
			if (TaskRun != null) {
				Logging.Log(()=>"[Threads] Using Task.Run to start a new thread for: " + t.Method.Name);
				return (Task)TaskRun.Invoke(null, new object[] { t });
			}
			Logging.Log(()=>"[Threads] Using Task.Factory.StartNew to start a new thread for: " + t.Method.Name);
			// Fallback to TaskFactory for .Net 4.0
			if (o == TaskCreationOptions.LongRunning)
				return Task.Factory.StartNew(t, o);
			return Task.Factory.StartNew(t, CancellationToken.None, o, TaskScheduler.Default);
		}
		/// <summary>
		/// Executes action "a" after "delay" ms and repeats it "maxtries" times (0 = 1 time).
		/// This action normally executes in another thread, so it doesn't block main thread,
		/// like Thread.Sleep then action.
		/// </summary>
		/// <param name="a">Action to be executed.</param>
		/// <param name="delay">Wait time delay in ms.</param>
		/// <param name="repeat">Times to repeat delay and execute action.</param>
		/// <returns></returns>
		public static System.Windows.Forms.Timer DelayedAction(Action a, int delay = 100, int repeat = 1) {
			var t = new System.Windows.Forms.Timer();
			var i = repeat;
			t.Tick += (_,__) => { if (i <= 0) { t.Stop(); t.Dispose(); return; } a(); i--; };
			t.Interval = delay;
			t.Start();
			return t;
		}
	}
}
