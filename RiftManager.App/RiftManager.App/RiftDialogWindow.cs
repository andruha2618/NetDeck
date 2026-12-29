using System.Windows;

namespace RiftManager.App;

internal sealed class RiftDialogWindow : Window
{
	private bool attached;

	protected override void OnContentChanged(object oldContent, object newContent)
	{
		base.OnContentChanged(oldContent, newContent);
		if (!attached && newContent is FrameworkElement)
		{
			attached = true;
			RiftDialog.Attach(this);
		}
	}
}
