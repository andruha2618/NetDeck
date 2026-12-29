using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace RiftManager.App;

internal static class RiftVisuals
{
	private static readonly Duration TransitionDuration;

	public static void Reveal(FrameworkElement element)
	{
		element.BeginAnimation(UIElement.OpacityProperty, null);
		if (!SystemParameters.ClientAreaAnimation)
		{
			element.Opacity = 1.0;
			return;
		}
		element.Opacity = 0.0;
		DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, TransitionDuration)
		{
			EasingFunction = new QuadraticEase
			{
				EasingMode = EasingMode.EaseOut
			},
			FillBehavior = FillBehavior.Stop
		};
		fade.Completed += (object? _, EventArgs _) =>
		{
			element.Opacity = 1.0;
		};
		element.BeginAnimation(UIElement.OpacityProperty, fade);
	}

	public static void Hide(FrameworkElement element, Action completed)
	{
		element.BeginAnimation(UIElement.OpacityProperty, null);
		if (!SystemParameters.ClientAreaAnimation)
		{
			element.Opacity = 1.0;
			completed();
			return;
		}
		DoubleAnimation fade = new DoubleAnimation(1.0, 0.0, TransitionDuration)
		{
			EasingFunction = new QuadraticEase
			{
				EasingMode = EasingMode.EaseIn
			},
			FillBehavior = FillBehavior.Stop
		};
		fade.Completed += (object? _, EventArgs _) =>
		{
			element.Opacity = 1.0;
			completed();
		};
		element.BeginAnimation(UIElement.OpacityProperty, fade);
	}

	public static void ApplyTheme(bool dark)
	{
		foreach (var (key, hex) in dark ? new Dictionary<string, string>
		{
			["RiftBlue"] = "#F0F0F2",
            ["RiftCanvas"] = "#19191C",
			["RiftAccentText"] = "#F5F5F5",
			["RiftActionText"] = "#181818",
			["RiftSelected"] = "#303030",
			["RiftBackground"] = "#151515",
			["RiftSidebar"] = "#202022",
			["RiftSurface"] = "#212121",
			["RiftSurfaceSecondary"] = "#2C2C2C",
			["RiftSelectedText"] = "#F5F5F5",
			["RiftText"] = "#F5F5F5",
			["RiftMuted"] = "#B6B6B6",
			["RiftBorder"] = "#373737",
			["RiftAccentSoft"] = "#333333",
			["RiftHover"] = "#2A2A2A",
			["RiftToastBackground"] = "#2C2C2C",
			["RiftToastBorder"] = "#575757",
			["RiftSuccess"] = "#A8E16D",
			["RiftWarning"] = "#D4AA68",
			["RiftWarningSoft"] = "#332B20",
			["RiftWarningBorder"] = "#785F3E",
			["RiftWarningText"] = "#D4AA68",
			["RiftError"] = "#ED8589"
		} : new Dictionary<string, string>
		{
			["RiftBlue"] = "#29292D",
            ["RiftCanvas"] = "#EAEAEC",
			["RiftAccentText"] = "#171717",
			["RiftActionText"] = "#FFFFFF",
			["RiftSelected"] = "#222222",
			["RiftBackground"] = "#EAEAEC",
			["RiftSidebar"] = "#202022",
			["RiftSurface"] = "#FFFFFF",
			["RiftSurfaceSecondary"] = "#F3F3F3",
			["RiftSelectedText"] = "#FFFFFF",
			["RiftText"] = "#171717",
			["RiftMuted"] = "#666666",
			["RiftBorder"] = "#E5E5E5",
			["RiftAccentSoft"] = "#F0F0F0",
			["RiftHover"] = "#F0F0F0",
			["RiftToastBackground"] = "#F3F3F3",
			["RiftToastBorder"] = "#CCCCCC",
			["RiftSuccess"] = "#287A40",
			["RiftWarning"] = "#AC761E",
			["RiftWarningSoft"] = "#FFF6E8",
			["RiftWarningBorder"] = "#EBCB91",
			["RiftWarningText"] = "#76562D",
			["RiftError"] = "#CB494D"
		})
		{
			Application.Current.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
		}
	}

	static RiftVisuals()
	{
		TransitionDuration = new Duration(TimeSpan.FromMilliseconds(180.0));
	}
}
