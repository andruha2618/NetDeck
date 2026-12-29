using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RiftManager.App;

internal sealed class RiftAlertWindow : Window
{
	private RiftAlertWindow(string title, string message, string? detail, string? action)
	{
		Title = "NetDeck";
		Width = 450.0;
		MinHeight = 215.0;
		MaxHeight = 490.0;
		SizeToContent = SizeToContent.Height;
		ResizeMode = ResizeMode.NoResize;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		Background = (Brush)FindResource("RiftBackground");
		Foreground = (Brush)FindResource("RiftText");
		FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Fonts/#Manrope");
		StackPanel root = new StackPanel
		{
			Margin = new Thickness(28.0)
		};
		root.Children.Add(new TextBlock
		{
			Text = title,
			FontSize = 21.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		});
		root.Children.Add(new TextBlock
		{
			Text = message,
			TextWrapping = TextWrapping.Wrap,
			Foreground = (Brush)FindResource("RiftMuted"),
			Margin = new Thickness(0.0, 0.0, 0.0, 20.0)
		});
		if (!string.IsNullOrWhiteSpace(detail))
		{
			Expander details = new Expander
			{
				Header = "Подробности",
				Margin = new Thickness(0.0, 0.0, 0.0, 17.0)
			};
			details.Content = new ScrollViewer
			{
				MaxHeight = 145.0,
				Content = new TextBlock
				{
					Text = detail,
					TextWrapping = TextWrapping.Wrap,
					FontSize = 11.0,
					Foreground = (Brush)FindResource("RiftMuted"),
					Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
				}
			};
			root.Children.Add(details);
		}
		StackPanel buttons = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Button close = new Button
		{
			Content = ((action == null) ? "Понятно" : "Закрыть"),
			IsCancel = true
		};
		close.Click += (object _, RoutedEventArgs _) =>
		{
			DialogResult = false;
		};
		buttons.Children.Add(close);
		if (action != null)
		{
			Button retry = new Button
			{
				Content = action,
				Style = (Style)FindResource("PrimaryButton"),
				IsDefault = true
			};
			retry.Click += (object _, RoutedEventArgs _) =>
			{
				DialogResult = true;
			};
			buttons.Children.Add(retry);
		}
		root.Children.Add(buttons);
		Content = root;
		RiftDialog.Attach(this);
	}

	public static bool ShowError(Window owner, Exception error, bool canRetry)
	{
		string detail = error.ToString();
		var (title, message) = Describe(error);
		return new RiftAlertWindow(title, message, detail, canRetry ? "Повторить" : null)
		{
			Owner = owner
		}.ShowDialog() == true;
	}

	public static (string Title, string Message) Describe(Exception error)
	{
        if (error is System.IO.InvalidDataException) return ("Проверьте IPA", error.Message);
        if (error is System.IO.IOException && (error.HResult & 0xFFFF) == 112) return ("Недостаточно места", "Освободите место в выбранной папке и повторите операцию.");
		string value = error.ToString().ToLowerInvariant();
		if (value.Contains("windows пока не открыла медиатеку") || value.Contains("фото iphone не найдены"))
		{
			return (Title: "Нет доступа к фото iPhone", Message: "Разблокируйте iPhone и разрешите доступ к фото. Затем нажмите «Обновить». Если Windows только что обнаружила телефон, дождитесь появления внутреннего хранилища в Проводнике.");
		}
		if (value.Contains("ixerrordomain code=46") && value.Contains("coordinated app install already exists") && value.Contains("creator app store"))
		{
			return (Title: "Установка занята App Store", Message: "На iPhone уже началась установка или обновление этого приложения. Завершите или отмените её на iPhone и повторите установку IPA.");
		}
		if (value.Contains("account is disabled") || value.Contains("account-disabled"))
		{
			return (Title: "Apple ID заблокирован", Message: "Apple отклонила вход. Проверьте доступ к аккаунту на доверенном устройстве.");
		}
		if (value.Contains("http 403") || value.Contains("status code 403"))
		{
			return (Title: "Apple отклонила загрузку", Message: "Сервер вернул HTTP 403 для этого приложения. Подробности доступны ниже.");
		}
		if (value.Contains("zlib1.dll") || value.Contains("0xc0000135") || value.Contains("-1073741515"))
		{
			return (Title: "Не хватает компонента iPhone", Message: "Windows не может запустить утилиту чтения приложений: отсутствует необходимая библиотека. Установите полный комплект Rift Manager и повторите действие.");
		}
		if (value.Contains("войдите в apple id") || value.Contains("войдите в учётную запись") || value.Contains("авторизуйтесь") || value.Contains("not logged in") || value.Contains("login required") || value.Contains("authentication required"))
		{
			return (Title: "Требуется вход в Apple ID", Message: "Войдите в Apple ID в Rift Manager и повторите действие.");
		}
		string value2 = value;
		if (value2.Contains("bag.xml") || value2.Contains("init.itunes.apple.com") || value2.Contains("connectex"))
		{
			return (Title: "Не удалось подключиться к Apple", Message: "Сервер Apple недоступен с этого компьютера. Проверьте сеть и прокси, затем повторите вход. Пароль ещё не проверялся.");
		}
		if (value.Contains("http 201"))
		{
			return (Title: "Apple ID не подтверждён", Message: "Apple вернула ответ без действующей сессии. Причина пока не установлена; это не запрос кода 2FA. Подробности входа доступны в диагностическом журнале.");
		}
		if (value.Contains("backup protocol version exchange"))
		{
			return (Title: "Резервная копия не создана", Message: "Служба копирования запустилась, но обмен версией протокола завершился ошибкой. Точная причина устанавливается отдельной диагностикой mobilebackup2.");
		}
		string value3 = value;
		if (value3.Contains("timed out") || value3.Contains("timeout"))
		{
			return (Title: "Превышено время ожидания", Message: "Проверьте подключение и повторите операцию.");
		}
		string value4 = value;
		if (value4.Contains("access denied") || value4.Contains("unauthorized"))
		{
			return (Title: "Нет доступа", Message: "Проверьте разрешения и повторите операцию.");
		}
		string value5 = value;
		if (value5.Contains(".ipa.partial-") && (value5.Contains("could not find file") || value5.Contains("filenotfoundexception")))
		{
			return (Title: "Загрузка IPA прервана", Message: "Временный файл загрузки исчез до завершения обработки. Повторите загрузку; сведения об ошибке доступны ниже.");
		}
		return (Title: "Операция не выполнена", Message: "Причина указана в подробностях ниже и в Настройках → Логи.");
	}

	public static bool Confirm(Window owner, string title, string message, string action)
	{
		return new RiftAlertWindow(title, message, null, action)
		{
			Owner = owner
		}.ShowDialog() == true;
	}

	public static void ShowInfo(Window owner, string title, string message, string? detail = null)
	{
		RiftAlertWindow riftAlertWindow = new RiftAlertWindow(title, message, detail, null);
		riftAlertWindow.Owner = owner;
		riftAlertWindow.ShowDialog();
	}
}
