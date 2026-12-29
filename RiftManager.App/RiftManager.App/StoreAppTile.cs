using System.ComponentModel;
using System.Windows.Media.Imaging;
using RiftManager.Core;

namespace RiftManager.App;

internal sealed class StoreAppTile(StoreApp app) : INotifyPropertyChanged
{
	private BitmapSource? _icon;

	public StoreApp App { get; } = app;

	public string Name => App.Name;

	public string InstalledText { get; init; } = "—";

	public string Developer => App.Developer;

	public long AdamId => App.AdamId;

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
