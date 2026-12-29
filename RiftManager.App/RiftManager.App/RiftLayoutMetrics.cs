using System;

namespace RiftManager.App;

internal sealed record RiftLayoutMetrics(double SidebarWidth, bool SidebarCollapsed, double Padding, double ContentWidth, bool HeaderTwoRows, double NavigationWidth, double DeviceWidth, bool TabIcons, bool InspectorInline, double InspectorWidth, bool StackPanels, bool HidePhone, int MetricColumns, int QuickColumns, bool ShortWindow)
{
	public static RiftLayoutMetrics Measure(double clientWidth, double clientHeight, bool userCollapsed, bool expandOnNarrow = false)
	{
		clientWidth = Math.Max(320.0, clientWidth);
		bool autoCollapsed = clientWidth < 960.0 && !expandOnNarrow;
		bool collapsed = userCollapsed | autoCollapsed;
		double sidebar = (collapsed ? 60 : ((clientWidth < 1100.0) ? 208 : 224));
		double padding = ((clientWidth < 1100.0) ? 12 : 20);
		double content = Math.Max(1.0, clientWidth - sidebar - padding * 2.0);
		double device = Math.Clamp(content * 0.22, 166.0, 210.0);
		bool twoRows = content < 720.0;
		double navigation = Math.Min(560.0, twoRows ? content : (content - device - 48.0));
		bool stack = content < 980.0;
		double sidebarWidth = sidebar;
		bool sidebarCollapsed = collapsed;
		double padding2 = padding;
		double contentWidth = content;
		bool headerTwoRows = twoRows;
		double navigationWidth = Math.Max(1.0, navigation);
		double deviceWidth = device;
		bool tabIcons = navigation >= 440.0;
		bool inspectorInline = content >= 1080.0;
		double inspectorWidth = Math.Min(272.0, Math.Max(1.0, content - 16.0));
		bool stackPanels = stack;
		bool hidePhone = content < 480.0;
		int metricColumns = ((content < 520.0) ? 1 : 2);
		int quickColumns;
		if (content < 560.0)
		{
			quickColumns = 2;
		}
		else
		{
			quickColumns = ((content < 960.0) ? 3 : 5);
		}
		return new RiftLayoutMetrics(sidebarWidth, sidebarCollapsed, padding2, contentWidth, headerTwoRows, navigationWidth, deviceWidth, tabIcons, inspectorInline, inspectorWidth, stackPanels, hidePhone, metricColumns, quickColumns, clientHeight < 680.0);
	}
}
