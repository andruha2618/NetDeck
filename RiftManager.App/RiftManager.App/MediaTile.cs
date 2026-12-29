using System.ComponentModel;
using System.Windows.Media.Imaging;
using RiftManager.Core;

namespace RiftManager.App;

internal sealed class MediaTile(MediaItem item) : INotifyPropertyChanged
{
	private BitmapSource? _thumbnail;

	public MediaItem Item { get; } = item;

	public string Name => Item.Name;

	public string Kind => Item.Kind;

	public string SizeText => Item.SizeText;

	public BitmapSource? Thumbnail
	{
		get
		{
			return _thumbnail;
		}
		set
		{
			_thumbnail = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Thumbnail"));
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;
}
