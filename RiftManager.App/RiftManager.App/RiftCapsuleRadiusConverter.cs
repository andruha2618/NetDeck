using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace RiftManager.App;

public sealed class RiftCapsuleRadiusConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		return new CornerRadius((value is double h && double.IsFinite(h)) ? Math.Max(0.0, h / 2.0) : 20.0);
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		return Binding.DoNothing;
	}
}
