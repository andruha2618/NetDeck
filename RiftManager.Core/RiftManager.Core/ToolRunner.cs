using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

public sealed class ToolRunner
{
	public async Task<ToolResult> RunAsync(string tool, IEnumerable<string> arguments, Action<string>? output = null, CancellationToken cancellationToken = default(CancellationToken), IReadOnlyDictionary<string, string>? environment = null)
	{
		ProcessStartInfo start = new ProcessStartInfo(ToolPaths.Require(tool))
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			WorkingDirectory = ToolPaths.DirectoryPath
		};
		foreach (string argument in arguments)
		{
			start.ArgumentList.Add(argument);
		}
		if (environment != null)
		{
			foreach (var (key, value) in environment)
			{
				start.Environment[key] = value;
			}
		}
		Process process = new Process
		{
			StartInfo = start
		};
		StringBuilder lines;
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (!(await Task.Run((Func<bool>)process.Start).ConfigureAwait(continueOnCapturedContext: false)))
			{
				throw new IOException("Не удалось запустить " + tool + ".");
			}
			using (cancellationToken.Register(() =>
			{
				try
				{
					if (!process.HasExited)
					{
						process.Kill(entireProcessTree: true);
					}
				}
				catch (InvalidOperationException)
				{
				}
			}))
			{
				lines = new StringBuilder();
				await Task.WhenAll(DrainAsync(process.StandardOutput), DrainAsync(process.StandardError), process.WaitForExitAsync(cancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
				if (process.ExitCode != 0)
				{
					RiftLog.Info($"{tool} завершился с кодом {process.ExitCode}");
				}
				string resultOutput = lines.ToString();
				if (process.ExitCode == -1073741515 && string.IsNullOrWhiteSpace(resultOutput))
				{
					resultOutput = tool + " не запустился (0xC0000135): Windows не нашла одну из его DLL. Распакуйте полный архив Rift Manager заново и проверьте компоненты в Настройках.";
				}
				return new ToolResult(process.ExitCode, resultOutput);
			}
		}
		finally
		{
			if (process != null)
			{
				((IDisposable)process).Dispose();
			}
		}
		async Task DrainAsync(StreamReader reader)
		{
			MemoryStream current = new MemoryStream();
			try
			{
				byte[] buffer = new byte[4096];
				int count;
				while ((count = await reader.BaseStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) > 0)
				{
					for (int i = 0; i < count; i++)
					{
						if (buffer[i] == 10)
						{
							FlushLine();
						}
						else
						{
							if (current.Length < 16 * 1024 * 1024) current.WriteByte(buffer[i]);
						}
					}
				}
				if (current.Length > 0)
				{
					FlushLine();
				}
			}
			finally
			{
				if (current != null)
				{
					((IDisposable)current).Dispose();
				}
			}
			void FlushLine()
			{
				string line = NativeOutputDecoder.Decode(current.ToArray()).TrimEnd('\r');
				current.SetLength(0L);
				lock (lines)
				{
					lines.AppendLine(line);
                    if (lines.Length > 16 * 1024 * 1024) lines.Remove(0, lines.Length - 16 * 1024 * 1024);
				}
				output?.Invoke(line);
			}
		}
	}
}
