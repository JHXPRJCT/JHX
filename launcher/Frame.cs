using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Shell;
partial class JHX {
 Button zoom;
 void SyncCaption(){
  if(zoom==null)return;
  bool full=WindowState==WindowState.Maximized;
  zoom.Content=full?"\uE923":"\uE922";
  var label=full?T("Önceki boyuta dön","Restore"):T("Ekranı kapla","Maximize");
  AutomationProperties.SetName(zoom,label);zoom.ToolTip=label;
 }
 FrameworkElement Frame(DockPanel inner){
  if(WindowChrome.GetWindowChrome(this)==null)return inner;
  var shell=new DockPanel{Background=C("#191A26")};
  var strip=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  Button Key(string symbol,string label,Action act){
   var control=new Button{Style=(Style)Resources["CaptionKey"],Content=symbol,ToolTip=label};
   WindowChrome.SetIsHitTestVisibleInChrome(control,true);
   AutomationProperties.SetName(control,label);
   control.Click+=(sender,args)=>act();
   strip.Children.Add(control);return control;
  }
  Key("\uE921",T("Simge durumuna küçült","Minimize"),()=>SystemCommands.MinimizeWindow(this));
  zoom=Key("","",()=>{if(WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(this);else SystemCommands.MaximizeWindow(this);});
  SyncCaption();
  Key("\uE8BB",T("Kapat","Close"),Close).Tag="close";
  DockPanel.SetDock(strip,Dock.Top);shell.Children.Add(strip);
  inner.Background=null;
  var layer=new Grid();
  layer.Children.Add(new Border{Background=C(bg),CornerRadius=new CornerRadius(12,0,0,0),Margin=new Thickness(212,0,0,0)});
  layer.Children.Add(inner);shell.Children.Add(layer);
  return shell;
 }
}
