using System.ComponentModel;
using System.Windows.Media.Imaging;
using RiftManager.Core;

namespace RiftManager.App;

internal sealed class InstalledAppTile(InstalledApp app) : INotifyPropertyChanged
{
	private InstalledApp _app = app;

	private BitmapSource? _icon;

	public InstalledApp App
	{
		get
		{
			return _app;
		}
		set
		{
			_app = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("App"));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("AdamIdText"));
		}
	}

	public string Name => App.Name;

	public string BundleId => App.BundleId;

	public string Version => App.Version;

	public string AdamIdText
	{
		get
		{
			long? adamId = App.AdamId;
			if (!adamId.HasValue || adamId.GetValueOrDefault() <= 0)
			{
				return "—";
			}
			return App.AdamId.Value.ToString();
		}
	}

	public BitmapSource? Icon
	{
		get
		{
			return _icon;
		}
		set
		{
			_icon = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Icon"));
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;
}
