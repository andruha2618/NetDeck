using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace RiftManager.App;

internal static class RiftDialog
{
	public static void Attach(Window window)
	{
		window.WindowStyle = WindowStyle.None;
		window.AllowsTransparency = true;
		window.Background = Brushes.Transparent;
		window.ResizeMode = ResizeMode.NoResize;
		window.ShowInTaskbar = false;
		window.FontFamily = new FontFamily(new Uri("pack://application:,,,/"), "./Fonts/#Manrope");
		if (!(window.Content is FrameworkElement content))
		{
			return;
		}
		window.Content = null;
		Border surface = new Border
		{
			CornerRadius = new CornerRadius(20.0),
			BorderThickness = new Thickness(1.0),
			Child = content,
			SnapsToDevicePixels = true
		};
		surface.SetResourceReference(Border.BackgroundProperty, "RiftSurface");
		surface.SetResourceReference(Border.BorderBrushProperty, "RiftToastBorder");
		Grid host = new Grid
		{
			Opacity = ((!SystemParameters.ClientAreaAnimation) ? 1 : 0)
		};
		host.Children.Add(surface);
		window.Content = host;
		bool exiting = false;
		bool finished = false;
		surface.PreviewMouseLeftButtonDown += (object _, MouseButtonEventArgs e) =>
		{
			if (e.OriginalSource is TextBlock source && !IsInteractive(source, surface) && Mouse.LeftButton == MouseButtonState.Pressed && e.GetPosition(surface).Y < 70.0)
			{
				window.DragMove();
			}
		};
		window.ContentRendered += (object? _, EventArgs _) =>
		{
			window.Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)(() =>
			{
				Reveal(surface, host);
			}));
		};
		CancelEventHandler closeHandler = (object? _, CancelEventArgs e) =>
		{
			if (!(e.Cancel | exiting | finished) && SystemParameters.ClientAreaAnimation)
			{
				e.Cancel = true;
				exiting = true;
				bool? result = window.DialogResult;
				DoubleAnimation doubleAnimation = new DoubleAnimation(surface.Opacity, 0.0, TimeSpan.FromMilliseconds(160.0))
				{
					EasingFunction = new QuadraticEase
					{
						EasingMode = EasingMode.EaseIn
					}
				};
				doubleAnimation.Completed += (object? obj, EventArgs e2) =>
				{
					finished = true;
					if (result.HasValue)
					{
						window.DialogResult = result;
					}
					else
					{
						window.Close();
					}
				};
				surface.BeginAnimation(UIElement.OpacityProperty, doubleAnimation, HandoffBehavior.SnapshotAndReplace);
			}
		};
		bool closeHandlerAttached = false;
		window.Loaded += (object _, RoutedEventArgs _) =>
		{
			if (!closeHandlerAttached)
			{
				closeHandlerAttached = true;
				window.Closing += closeHandler;
			}
		};
	}

	private static bool IsInteractive(DependencyObject source, DependencyObject boundary)
	{
		DependencyObject node = source;
		while (node != null && node != boundary)
		{
			if ((node is ButtonBase || node is TextBoxBase || node is PasswordBox || node is Selector) ? true : false)
			{
				return true;
			}
			node = VisualTreeHelper.GetParent(node);
		}
		return false;
	}

	private static void Reveal(FrameworkElement content, Grid host)
	{
		if (!SystemParameters.ClientAreaAnimation || content.ActualWidth < 1.0 || content.ActualHeight < 1.0)
		{
			host.Opacity = 1.0;
			return;
		}
		double width = content.ActualWidth;
		double height = content.ActualHeight;
		DpiScale dpi = VisualTreeHelper.GetDpi(content);
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)Math.Ceiling(width * dpi.DpiScaleX), (int)Math.Ceiling(height * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(content);
		renderTargetBitmap.Freeze();
		ImageBrush brush = new ImageBrush(renderTargetBitmap);
		MeshGeometry3D geometry = new MeshGeometry3D
		{
			Positions = new Point3DCollection
			{
				new Point3D((0.0 - width) / 2.0, (0.0 - height) / 2.0, 0.0),
				new Point3D(width / 2.0, (0.0 - height) / 2.0, 0.0),
				new Point3D(width / 2.0, height / 2.0, 0.0),
				new Point3D((0.0 - width) / 2.0, height / 2.0, 0.0)
			},
			TextureCoordinates = new PointCollection
			{
				new Point(0.0, 1.0),
				new Point(1.0, 1.0),
				new Point(1.0, 0.0),
				new Point(0.0, 0.0)
			},
			TriangleIndices = new Int32Collection { 0, 1, 2, 0, 2, 3 }
		};
		AxisAngleRotation3D x = new AxisAngleRotation3D(new Vector3D(1.0, 0.0, 0.0), 5.0);
		AxisAngleRotation3D y = new AxisAngleRotation3D(new Vector3D(0.0, 1.0, 0.0), 25.0);
		TranslateTransform3D z = new TranslateTransform3D(0.0, 0.0, -100.0);
		Transform3DGroup transforms = new Transform3DGroup
		{
			Children = 
			{
				(Transform3D)new RotateTransform3D(x),
				(Transform3D)new RotateTransform3D(y),
				(Transform3D)z
			}
		};
		EmissiveMaterial material = new EmissiveMaterial(brush);
		GeometryModel3D model = new GeometryModel3D(geometry, material)
		{
			BackMaterial = material,
			Transform = transforms
		};
		Viewport3D viewport = new Viewport3D
		{
			Width = width,
			Height = height,
			IsHitTestVisible = false,
			Opacity = 0.0,
			Camera = new PerspectiveCamera(new Point3D(0.0, 0.0, 500.0), new Vector3D(0.0, 0.0, -1.0), new Vector3D(0.0, 1.0, 0.0), 2.0 * Math.Atan(width / 1000.0) * 180.0 / Math.PI)
		};
		viewport.Children.Add(new ModelVisual3D
		{
			Content = model
		});
		content.Opacity = 0.0;
		host.Children.Add(viewport);
		host.Opacity = 1.0;
		TimeSpan duration = TimeSpan.FromMilliseconds(400.0);
		CubicEase ease = new CubicEase
		{
			EasingMode = EasingMode.EaseOut
		};
		x.BeginAnimation(AxisAngleRotation3D.AngleProperty, new DoubleAnimation(5.0, 0.0, duration)
		{
			EasingFunction = ease
		});
		y.BeginAnimation(AxisAngleRotation3D.AngleProperty, new DoubleAnimation(25.0, 0.0, duration)
		{
			EasingFunction = ease
		});
		z.BeginAnimation(TranslateTransform3D.OffsetZProperty, new DoubleAnimation(-100.0, 0.0, duration)
		{
			EasingFunction = ease
		});
		DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, duration)
		{
			EasingFunction = ease
		};
		fade.Completed += (object? _, EventArgs _) =>
		{
			content.Opacity = 1.0;
			host.Children.Remove(viewport);
		};
		viewport.BeginAnimation(UIElement.OpacityProperty, fade);
	}
}
