using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace RiftManager.App;

internal sealed class RiftGridLengthAnimation : AnimationTimeline
{
	private readonly double from;

	private readonly double to;

	public override Type TargetPropertyType => typeof(GridLength);

	private RiftGridLengthAnimation()
	{
	}

	public RiftGridLengthAnimation(double from, double to)
	{
		this.from = from;
		this.to = to;
		Duration = TimeSpan.FromMilliseconds(220.0);
		FillBehavior = FillBehavior.Stop;
	}

	protected override Freezable CreateInstanceCore()
	{
		return new RiftGridLengthAnimation(from, to);
	}

	public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
	{
		double progress = animationClock.CurrentProgress ?? 1.0;
		double eased = 1.0 - Math.Pow(1.0 - progress, 3.0);
		return new GridLength(Math.Max(0.0, from + (to - from) * eased));
	}
}
