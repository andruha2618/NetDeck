using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace RiftManager.App;

internal sealed class IpaQueueItem(string sourcePath) : INotifyPropertyChanged
{
	private string _name = Path.GetFileNameWithoutExtension(sourcePath);

	private string _version = "—";

	private string _bundleId = "";

	private string _status = "В очереди";

	private string _error = "";

	private BitmapImage? _icon;

	public string SourcePath { get; } = sourcePath;

	public string? PreparedPath { get; set; }

	public string Name
	{
		get
		{
			return _name;
		}
		set
		{
			_name = value;
			Changed("Name");
		}
	}

	public string Version
	{
		get
		{
			return _version;
		}
		set
		{
			_version = value;
			Changed("Version");
			Changed("Description");
		}
	}

	public string BundleId
	{
		get
		{
			return _bundleId;
		}
		set
		{
			_bundleId = value;
			Changed("BundleId");
			Changed("Description");
		}
	}

	public string Status
	{
		get
		{
			return _status;
		}
		set
		{
			_status = value;
			Changed("Status");
		}
	}

	public string Error
	{
		get
		{
			return _error;
		}
		set
		{
			_error = value;
			Changed("Error");
			Changed("Description");
		}
	}

	public BitmapImage? Icon
	{
		get
		{
			return _icon;
		}
		set
		{
			_icon = value;
			Changed("Icon");
		}
	}

	public string Description
	{
		get
		{
			if (Error.Length <= 0)
			{
				return "Версия " + Version + ((BundleId.Length > 0) ? (" · " + BundleId) : "");
			}
			return Error;
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	private void Changed([CallerMemberName] string? property = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
	}
}
