using System;
using RiftManager.App;

var screens = new (int Width,int Height,string Description)[]
{
 (1904,1000,"1920×1080, 100%, maximized client estimate"),
 (1264,780,"1280×820 default window client estimate"),
 (1008,680,"1024×720 client estimate"),
 (784,560,"800×600 client estimate"),
 (624,440,"640×480 minimum window client estimate"),
 (1520,792,"1920×1080 at 125% client estimate"),
 (1264,652,"1920×1080 at 150% client estimate"),
 (944,472,"1920×1080 at 200% client estimate")
};
foreach (var screen in screens)
{
 foreach(var state in new[]{(false,false),(true,false),(false,true)})
 {
  var m=RiftLayoutMetrics.Measure(screen.Width,screen.Height,state.Item1,state.Item2);
  double requiredHeader=m.HeaderTwoRows?Math.Max(m.NavigationWidth,m.DeviceWidth+40):m.NavigationWidth+m.DeviceWidth+48;
  if(requiredHeader>m.ContentWidth+.01)throw new Exception("Header overflow: "+screen.Description);
  if(m.NavigationWidth>m.ContentWidth || m.InspectorWidth>m.ContentWidth-16+.01)throw new Exception("Panel overflow");
  // Four controls keep fixed, finite slots. Wide slots retain the icon; narrow slots drop it.
  double captionSlot=(m.NavigationWidth-6)/4-16-(m.TabIcons?20:0);
  if(captionSlot<66)throw new Exception("Navigation caption budget is too small: "+screen.Description);
  if(!m.SidebarCollapsed && m.SidebarWidth<208)throw new Exception("Expanded sidebar loses its label budget");
 }
 Console.WriteLine("PASS: "+screen.Description+"; expanded, collapsed, forced expanded");
}
var narrow=RiftLayoutMetrics.Measure(784,560,false,false);
var expanded=RiftLayoutMetrics.Measure(784,560,false,true);
var collapsed=RiftLayoutMetrics.Measure(784,560,true,false);
if(!narrow.SidebarCollapsed || expanded.SidebarCollapsed || !collapsed.SidebarCollapsed)
 throw new Exception("Narrow sidebar cannot be expanded and collapsed again.");
if(!RiftLayoutMetrics.Measure(944,472,false,true).HeaderTwoRows)
 throw new Exception("Small content area must stack header rows, independent of screen resolution.");
Console.WriteLine("8 viewport scenarios × 3 sidebar states passed. Narrow expansion cycle passed.");
