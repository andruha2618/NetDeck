using System.Linq;
using System.Windows;
using System.Windows.Markup;

namespace RiftManager.App;

public partial class AppleCodeDialog : Window, IComponentConnector
{
	public string Code => CodeInput.Text.Trim();

	public AppleCodeDialog()
	{
		InitializeComponent();
		RiftDialog.Attach(this);
		Loaded += (object _, RoutedEventArgs _) =>
		{
			CodeInput.Focus();
		};
	}

	private void Accept(object sender, RoutedEventArgs e)
	{
		if (Code.Length != 6 || !Code.All(char.IsAsciiDigit))
		{
			Validation.Text = "Код должен содержать шесть цифр.";
		}
		else
		{
			DialogResult = true;
		}
	}

	private void Cancel(object sender, RoutedEventArgs e)
	{
		DialogResult = false;
	}
}
