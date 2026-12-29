using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using RiftManager.Core;

namespace RiftManager.App;

public partial class AppleSignInDialog : Window, IComponentConnector
{
	private CancellationTokenSource? _cancellation;

	private TaskCompletionSource<string?>? _codeRequest;

	private bool _allowClose;

	public Func<string, string, Action<string>, CancellationToken, Task>? AuthenticateAsync { get; set; }

	public AppleSignInDialog()
	{
		InitializeComponent();
		Closed += (object? _, EventArgs _) =>
		{
			PasswordInput.Clear();
			CodeInput.Clear();
		};
		RiftDialog.Attach(this);
		Loaded += (object _, RoutedEventArgs _) =>
		{
			EmailInput.Focus();
		};
		Closing += (object? _, CancelEventArgs args) =>
		{
			if (_cancellation != null && !_allowClose)
			{
				args.Cancel = true;
				LoginProgressText.Text = "Отмена входа…";
				_cancellation.Cancel();
			}
		};
	}

	private async void Accept(object sender, RoutedEventArgs e)
	{
		TaskCompletionSource<string> request = _codeRequest;
		if (request != null)
		{
			string code = CodeInput.Text.Trim().Replace(" ", "");
			if (code.Length != 6 || !code.All(char.IsDigit))
			{
				Validation.Text = "Введите шестизначный код.";
				return;
			}
			Validation.Text = "";
			CodePanel.Visibility = Visibility.Collapsed;
			AcceptButton.Content = "Войти";
			AcceptButton.IsEnabled = false;
			LoginProgressPanel.Visibility = Visibility.Visible;
			LoginProgressText.Text = "Проверяем код…";
			_codeRequest = null;
			request.TrySetResult(code);
		}
		else
		{
			if (_cancellation != null)
			{
				return;
			}
			string email = EmailInput.Text.Trim();
			string password = PasswordInput.Password;
			if (email.Length == 0 || password.Length == 0)
			{
				Validation.Text = "Введите Apple ID и пароль.";
				return;
			}
			if (AuthenticateAsync != null)
			{
				_cancellation = new CancellationTokenSource();
				Validation.Text = "";
				ErrorDetails.Visibility = Visibility.Collapsed;
				LoginProgressPanel.Visibility = Visibility.Visible;
				LoginProgressText.Text = "Подключение к Apple…";
				TextBox emailInput = EmailInput;
				PasswordBox passwordInput = PasswordInput;
				bool flag = (AcceptButton.IsEnabled = false);
				bool flag3 = flag;
				flag = (passwordInput.IsEnabled = flag3);
				bool isEnabled = flag;
				emailInput.IsEnabled = isEnabled;
				try
				{
					await AuthenticateAsync(email, password, SetProgress, _cancellation.Token);
					_allowClose = true;
					DialogResult = true;
					return;
				}
				catch (OperationCanceledException)
				{
					_allowClose = true;
					DialogResult = false;
					return;
				}
				catch (Exception ex2)
				{
					RiftLog.Error("Вход Apple ID", ex2);
					Validation.Text = ex2.Message;
					ErrorDetailText.Text = ex2.ToString();
					ErrorDetails.Visibility = Visibility.Visible;
					PasswordInput.Clear();
					return;
				}
				finally
				{
					_codeRequest?.TrySetResult(null);
					_codeRequest = null;
					_cancellation.Dispose();
					_cancellation = null;
					if (IsVisible)
					{
						LoginProgressPanel.Visibility = Visibility.Collapsed;
						CodePanel.Visibility = Visibility.Collapsed;
						AcceptButton.Content = "Войти";
						TextBox emailInput2 = EmailInput;
						PasswordBox passwordInput2 = PasswordInput;
						flag = (AcceptButton.IsEnabled = true);
						flag3 = flag;
						flag = (passwordInput2.IsEnabled = flag3);
						isEnabled = flag;
						emailInput2.IsEnabled = isEnabled;
					}
				}
			}
			Validation.Text = "Авторизация недоступна.";
		}
	}

	public async Task<string?> RequestCodeAsync()
	{
		TaskCompletionSource<string?> request = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
		await Dispatcher.InvokeAsync(() =>
		{
			_codeRequest = request;
			CodeInput.Clear();
			CodePanel.Visibility = Visibility.Visible;
			LoginProgressPanel.Visibility = Visibility.Collapsed;
			Validation.Text = "";
			AcceptButton.Content = "Проверить код";
			AcceptButton.IsEnabled = true;
			CodeInput.Focus();
		});
		return await request.Task;
	}

	private void SetProgress(string text)
	{
		Dispatcher.InvokeAsync(() => LoginProgressText.Text = text);
	}

	private void Cancel(object sender, RoutedEventArgs e)
	{
		if (_cancellation == null)
		{
			DialogResult = false;
			return;
		}
		LoginProgressText.Text = "Отмена входа…";
		_codeRequest?.TrySetResult(null);
		_cancellation.Cancel();
	}
}
