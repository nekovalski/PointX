using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

partial class PointX {
 // Convert the selected monitor's working area to WPF units, excluding the taskbar.
 static Rect WorkArea(Window window){
  var h=new WindowInteropHelper(window).Handle;
  HwndSource source=h==IntPtr.Zero?null:HwndSource.FromHwnd(h);
  if(source==null||source.CompositionTarget==null)return SystemParameters.WorkArea;
  var bounds=System.Windows.Forms.Screen.FromHandle(h).WorkingArea;
  var scale=source.CompositionTarget.TransformFromDevice;
  return new Rect(0,0,bounds.Width*scale.M11,bounds.Height*scale.M22);
 }
 static void FitMain(){
  if(closing||w.WindowState!=WindowState.Normal)return;
  var area=WorkArea(w);
  double width=Math.Max(320,area.Width-16),height=Math.Max(260,area.Height-16);
  w.MinWidth=Math.Min(680,width);w.MinHeight=Math.Min(390,height);
  if(w.Width>width)w.Width=width;
  if(w.Height>height)w.Height=height;
 }
 static void LayoutMain(){
  if(w.ActualWidth<=0||w.ActualHeight<=0||w.WindowState==WindowState.Minimized)return;
  bool compact=w.ActualHeight<660||w.ActualWidth<936;
  var body=Find<Grid>("Workspace");
  body.Margin=compact?new Thickness(12,6,12,8):new Thickness(26,16,26,20);
  Find<DockPanel>("TopBar").Margin=new Thickness(0,0,0,compact?8:20);
  Find<DockPanel>("BottomBar").Margin=new Thickness(2,compact?5:14,2,0);
  var bar=Find<Border>("StartBar");
  bar.Margin=new Thickness(0,compact?8:16,0,0);
  bar.Padding=compact?new Thickness(12,7,12,7):new Thickness(18,14,18,14);
  Find<DockPanel>("RouteHead").Margin=new Thickness(0,0,0,compact?4:14);
  Find<Border>("RouteCard").Margin=new Thickness(0,0,compact?8:16,0);
  Find<Border>("RouteCard").Padding=Find<Border>("Detail").Padding=new Thickness(compact?11:19);
  double scale=Math.Min(1,Math.Min((w.ActualWidth-(compact?24:52))/900,(w.ActualHeight-53)/428));
  body.LayoutTransform=scale>=1?Transform.Identity:new ScaleTransform(Math.Max(.4,scale),Math.Max(.4,scale));
 }
 static void InitLayout(){
  FitMain();
  w.SizeChanged+=delegate{LayoutMain();};
  w.Loaded+=delegate{FitMain();LayoutMain();};
  w.SourceInitialized+=delegate{
   var src=HwndSource.FromHwnd(new WindowInteropHelper(w).Handle);
   src.AddHook((IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled)=>{
    if(msg==0x02E0||msg==0x007E||msg==0x001A)
     w.Dispatcher.BeginInvoke(new Action(delegate{FitMain();LayoutMain();}));
    return IntPtr.Zero;
   });
  };
 }
 static void TrackArea(Window dialog,Action fit){
  fit();
  dialog.Loaded+=delegate{fit();};
  dialog.DpiChanged+=delegate{dialog.Dispatcher.BeginInvoke(fit);};
 }
 static void FitPopup(Window dialog,ScrollViewer scroll){
  double width=dialog.Width;
  Action fit=delegate{
   Rect area=WorkArea(dialog);
   dialog.Width=Math.Min(width,Math.Max(280,area.Width-16));
   scroll.MaxHeight=Math.Max(140,area.Height-80);
  };
  TrackArea(dialog,fit);
 }
}
