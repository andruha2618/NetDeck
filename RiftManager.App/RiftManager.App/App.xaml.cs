using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using RiftManager.Core;

namespace RiftManager.App;

public partial class App : Application
{
    internal static string? UiSmokeDirectory { get; private set; }
    internal static bool IsUiSmoke => UiSmokeDirectory != null;
	private bool _showingUnhandledError;

	private string? _lastUnhandledMessage;

	private DateTimeOffset _lastUnhandledAt;

	protected override void OnStartup(StartupEventArgs e)
	{
		if (e.Args.Length == 2 && e.Args[0] == "--ui-smoke")
        {
            UiSmokeDirectory = System.IO.Path.GetFullPath(e.Args[1]);
            System.IO.Directory.CreateDirectory(UiSmokeDirectory);
            AppContext.SetData("NetDeck.LogDirectory", System.IO.Path.Combine(UiSmokeDirectory, "logs"));
        }
        DispatcherUnhandledException += OnUnhandledException;
		base.OnStartup(e);
	}

	private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
	{
		RiftLog.Error("Необработанная ошибка", args.Exception);
		args.Handled = true;
        if (IsUiSmoke)
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(UiSmokeDirectory!, "failure.txt"), args.Exception.ToString());
            Shutdown(1); return;
        }
		if (_showingUnhandledError || (args.Exception.Message == _lastUnhandledMessage && DateTimeOffset.UtcNow - _lastUnhandledAt < TimeSpan.FromSeconds(30.0)))
		{
			return;
		}
		_lastUnhandledMessage = args.Exception.Message;
		_lastUnhandledAt = DateTimeOffset.UtcNow;
		_showingUnhandledError = true;
		bool startupFailed = MainWindow == null || !MainWindow.IsLoaded;
		try
		{
			string message = args.Exception.Message;
			if (IsMarkupFailure(args.Exception))
			{
				string detail = DescribeMarkupFailure(args.Exception);
				RiftLog.Info("Ошибка загрузки интерфейса: " + detail);
				message = "Не удалось открыть интерфейс NetDeck.\n\n" + detail + "\n\nЖурнал: " + RiftLog.FilePath;
			}
			MessageBox.Show(message, "Ошибка NetDeck", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
		finally
		{
			_showingUnhandledError = false;
			if (startupFailed)
			{
				Shutdown(1);
			}
		}
	}

	private static bool IsMarkupFailure(Exception error)
	{
		for (Exception current = error; current != null; current = current.InnerException)
		{
			if (current is XamlParseException || current.Message.Contains("StaticResourceHolder", StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private static string DescribeMarkupFailure(Exception error)
	{
		StringBuilder result = new StringBuilder();
		HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
		int depth = 0;
		Exception current = error;
		while (current != null && depth++ < 8)
		{
			string text = current.Message;
			if (current is XamlParseException { LineNumber: >0 } xaml)
			{
				text += $" (XAML: строка {xaml.LineNumber}, позиция {xaml.LinePosition})";
			}
			if (seen.Add(text))
			{
				result.AppendLine(text);
			}
			current = current.InnerException;
		}
		string value = result.ToString().Trim();
		if (value.Length <= 2400)
		{
			return value;
		}
		return value.Substring(0, 2400) + "…";
	}
}
