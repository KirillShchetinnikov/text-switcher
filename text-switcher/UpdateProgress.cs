using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Mahou {
	internal enum UpdateStep {
		CheckRelease, CheckDictionary, Connect, Download, Checksum, Extract, Prepare,
		ValidateDictionary, IndexDictionary, SaveDictionary, StartInstaller
	}

	internal struct UpdateProgress {
		internal readonly UpdateStep Step;
		internal readonly long Received, Total;

		internal UpdateProgress(UpdateStep step, long received = 0, long total = 0) {
			Step = step;
			Received = received;
			Total = total;
		}

		internal static void CopyDownload(Stream source, Stream destination, long total, long limit,
				IProgress<UpdateProgress> progress) {
			if (total > limit) throw new InvalidDataException("Download exceeds the size limit.");
			var buffer = new byte[65536];
			var timer = Stopwatch.StartNew();
			long received = 0;
			int read;
			while ((read = source.Read(buffer, 0, buffer.Length)) != 0) {
				received += read;
				if (received > limit || (total > 0 && received > total))
					throw new InvalidDataException("Download exceeds the expected size.");
				destination.Write(buffer, 0, read);
				// Avoid queuing a UI callback for every network packet.
				if (received == read || timer.ElapsedMilliseconds >= 100) {
					progress.Report(new UpdateProgress(UpdateStep.Download, received, total));
					timer.Restart();
				}
			}
			if (received == 0 || (total > 0 && received != total))
				throw new InvalidDataException("Incomplete download.");
			progress.Report(new UpdateProgress(UpdateStep.Download, received, total));
		}
	}

	public partial class MahouUI {
		sealed class UpdateStatus : StackPanel {
			readonly TextBlock label = SecondaryText();
			readonly ProgressBar bar = new ProgressBar { Height = 6, Margin = new Thickness(0, 0, 0, 6) };
			IProgress<UpdateProgress> reporter;
			UpdateProgress current;
			internal SettingsButton DownloadButton;

			internal UpdateStatus() {
				Visibility = Visibility.Collapsed;
				AutomationProperties.SetLiveSetting(label, AutomationLiveSetting.Polite);
				AutomationProperties.SetLabeledBy(bar, label);
				bar.SetResourceReference(ProgressBar.ForegroundProperty, "Accent");
				Children.Add(label);
				Children.Add(bar);
			}

			internal IProgress<UpdateProgress> Start(UpdateStep step) {
				// A posted callback from a finished operation must never overwrite its result or a retry.
				IProgress<UpdateProgress> active = null;
				active = new Progress<UpdateProgress>(value => {
					if (reporter == active) Display(value);
				});
				reporter = active;
				Display(new UpdateProgress(step));
				return active;
			}

			internal void RefreshLanguage() {
				if (reporter != null) Display(current);
				else Finish("");
			}

			void Display(UpdateProgress value) {
				bool announce = current.Step != value.Step || Visibility != Visibility.Visible;
				current = value;
				bool ru = MMain.Lang == Languages.Russian;
				bool known = value.Step == UpdateStep.Download && value.Total > 0;
				bar.IsIndeterminate = !known;
				bar.Value = known ? 100d * value.Received / value.Total : 0;
				bar.Visibility = Visibility.Visible;
				Visibility = Visibility.Visible;
				label.SetResourceReference(TextBlock.ForegroundProperty, "Text");
				if (DownloadButton != null && value.Step != UpdateStep.CheckRelease)
					DownloadButton.Text = value.Step == UpdateStep.Download ?
						(ru ? "Скачивание…" : "Downloading…") + (known ? " " + (int)bar.Value + "%" : "") :
						(ru ? "Обновление…" : "Updating…");
				switch (value.Step) {
					case UpdateStep.CheckRelease: label.Text = ru ? "Проверяем наличие обновлений…" : "Checking for updates…"; break;
					case UpdateStep.CheckDictionary: label.Text = ru ? "Узнаём размер словаря…" : "Checking dictionary size…"; break;
					case UpdateStep.Connect: label.Text = ru ? "Подключаемся к GitHub…" : "Connecting to GitHub…"; break;
					case UpdateStep.Download:
						label.Text = (ru ? "Скачиваем " : "Downloading ") + Size(value.Received, ru);
						if (known) label.Text += (ru ? " из " : " of ") + Size(value.Total, ru) +
							"  ·  " + (int)bar.Value + "%";
						break;
					case UpdateStep.Checksum: label.Text = ru ? "Проверяем контрольную сумму…" : "Verifying checksum…"; break;
					case UpdateStep.Extract: label.Text = ru ? "Проверяем и распаковываем архив…" : "Checking and extracting the archive…"; break;
					case UpdateStep.Prepare: label.Text = ru ? "Готовим установку…" : "Preparing installation…"; break;
					case UpdateStep.StartInstaller: label.Text = ru ? "Запускаем установку…" : "Starting installer…"; break;
					case UpdateStep.ValidateDictionary: label.Text = ru ? "Проверяем словарь и считаем слова…" : "Checking the dictionary and counting words…"; break;
					case UpdateStep.IndexDictionary: label.Text = ru ? "Готовим словарь для автоисправления…" : "Indexing the dictionary for auto-correction…"; break;
					case UpdateStep.SaveDictionary: label.Text = ru ? "Сохраняем словарь…" : "Saving dictionary…"; break;
				}
				if (announce) AnnounceTransferStatus(label);
			}

			internal static string Size(long bytes, bool ru) {
				return bytes < 1024 * 1024 ? (bytes / 1024d).ToString("0.#") + (ru ? " КБ" : " KB") :
					(bytes / 1048576d).ToString("0.##") + (ru ? " МБ" : " MB");
			}

			internal void Finish(string message, bool error = false) {
				reporter = null;
				bar.IsIndeterminate = false;
				bar.Visibility = Visibility.Collapsed;
				label.Text = message;
				label.SetResourceReference(TextBlock.ForegroundProperty, error ? "Warning" : "Text");
				Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
				if (message.Length != 0) AnnounceTransferStatus(label);
			}
		}
	}
}
