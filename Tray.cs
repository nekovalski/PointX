using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class PointX {
 const int TrayMessage=0x8000+372;
 static int taskbarReady;
 static bool trayActive;
 static System.Drawing.Icon trayImage;
 static WindowState lastState=WindowState.Normal;
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct TrayInfo {
  public int Size;
  public IntPtr Window;
  public int Id,Flags,Message;
  public IntPtr Icon;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Tip;
  public int State,Mask;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Info;
  public int Version;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string Title;
  public int InfoFlags;
  public Guid Guid;
  public IntPtr Balloon;
 }
 [StructLayout(LayoutKind.Sequential)] struct TrayId {public int Size;public IntPtr Window;public int Id;public Guid Guid;}
 [StructLayout(LayoutKind.Sequential)] struct TrayRect {public int Left,Top,Right,Bottom;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern bool Shell_NotifyIcon(int action,ref TrayInfo data);
 [DllImport("shell32.dll")] static extern int Shell_NotifyIconGetRect(ref TrayId id,out TrayRect rect);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
 static bool OverTrayIcon(XY point){
  if(!trayActive)return false;
  var id=new TrayId{Size=Marshal.SizeOf(typeof(TrayId)),Window=handle,Id=1};
  TrayRect area;
  return Shell_NotifyIconGetRect(ref id,out area)>=0&&point.x>=area.Left&&point.x<area.Right&&point.y>=area.Top&&point.y<area.Bottom;
 }
 static bool TrayExists(){
  var id=new TrayId{Size=Marshal.SizeOf(typeof(TrayId)),Window=handle,Id=1};
  TrayRect rect;return Shell_NotifyIconGetRect(ref id,out rect)>=0;
 }
 static TrayInfo TrayData(){
  return new TrayInfo{Size=Marshal.SizeOf(typeof(TrayInfo)),Window=handle,Id=1};
 }
 static void RestoreMain(){
  if(overlay!=null||closing)return;
  if(mini!=null){mini.Activate();return;}
  foreach(Window child in w.OwnedWindows)if(child.IsVisible){child.Activate();return;}
  if(!w.IsVisible)w.Show();
  if(w.WindowState==WindowState.Minimized)w.WindowState=lastState;
  w.Activate();SetForegroundWindow(handle);
 }
 static void ShutdownPointX(){
  if(closing)return;
  closing=true;ready=false;
  if(tick!=null)tick.Stop();
  if(job!=null)job.Cancel();
  ReleaseMouse();
  if(recording){UnhookWindowsHookEx(hook);recording=false;}
  Unbind();
  if(activation!=null)activation.Unregister(null);
  DisposeTray();
  FinishStats();FlushStats();
  if(markers!=null)markers.Close();
 }
 static void DisposeTray(){
  if(trayPopup!=null)trayPopup.Close();
  if(handle!=IntPtr.Zero&&trayImage!=null){var data=TrayData();Shell_NotifyIcon(2,ref data);}
  trayActive=false;
  if(trayImage!=null){trayImage.Dispose();trayImage=null;}
 }
 static bool SyncTray(){
  string label=settings.Tray?L("Свернуть в трей"):L("Закрыть PointX");
  Btn("FrameClose").ToolTip=label;
  System.Windows.Automation.AutomationProperties.SetName(Btn("FrameClose"),label);
  if(!settings.Tray||closing||(testing&&!extraTest)||handle==IntPtr.Zero){DisposeTray();return false;}
  try{
   if(trayImage==null)trayImage=System.Drawing.Icon.ExtractAssociatedIcon(typeof(PointX).Assembly.Location);
   var data=TrayData();data.Flags=7;data.Message=TrayMessage;
   data.Icon=trayImage.Handle;data.Tip="PointX";
   trayActive=(trayActive&&Shell_NotifyIcon(1,ref data))||Shell_NotifyIcon(0,ref data)||Shell_NotifyIcon(1,ref data);
   if(trayActive){UpdateStats();return true;}
  }catch(Exception){DisposeTray();}
  Say(L("Windows не добавила значок PointX в трей. Окно доступно на панели задач."));
  if(!w.IsVisible&&mini==null&&overlay==null)RestoreMain();
  return false;
 }
 static void SetTrayTip(string tip){
  if(!trayActive)return;
  var data=TrayData();data.Flags=4;data.Tip=tip;
  if(!Shell_NotifyIcon(1,ref data))trayActive=false;
 }
 static void HideToTray(){
  if(mini==null&&SyncTray()&&trayActive)w.Hide();
  else SystemCommands.MinimizeWindow(w);
 }
 static Window trayPopup;
 static Button trayStop,trayOpen;
 static TextBlock trayStatus;
 static Border trayLight;
 static void UpdateTrayMenu(){
  if(trayPopup==null||trayStatus==null)return;
  bool active=job!=null||recording;
  trayStop.IsEnabled=active;
  trayLight.Background=ColorOf(recording?"#FF899F":active?"#79E1B7":"#A7A8BD");
  trayStatus.Text=recording?L("Запись"):runningAt.HasValue?L("До ")+runningAt.Value.ToString("HH:mm:ss"):active?L("В работе"):L("Ожидание");
 }
 static Button TrayItem(string glyph,string label,string hotkey,Action action,bool danger=false){
  var line=new DockPanel{Width=218};
  line.Children.Add(new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=15,Width=29,VerticalAlignment=VerticalAlignment.Center});
  if(hotkey!=null){
   var key=new TextBlock{Text=hotkey,FontSize=12,Foreground=ColorOf("#B6B7C7"),VerticalAlignment=VerticalAlignment.Center,MaxWidth=94,TextTrimming=TextTrimming.CharacterEllipsis};
   DockPanel.SetDock(key,Dock.Right);line.Children.Add(key);
  }
  line.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center});
  var item=new Button{Content=line,Style=(Style)w.Resources["TrayAction"],Foreground=danger?ColorOf("#FFA6B6"):Brushes.White};
  System.Windows.Automation.AutomationProperties.SetName(item,label);
  item.Click+=delegate{if(trayPopup!=null)trayPopup.Close();action();};
  return item;
 }
 static void TrayMenu(){
  XY pt;if(closing||!trayActive||!GetCursorPos(out pt))return;
  if(trayPopup!=null){trayPopup.Close();return;}
  var d=PanelWindow(L("PointX   /   Меню"),264);trayPopup=d;
  d.Topmost=true;d.WindowStyle=WindowStyle.None;d.ShowInTaskbar=false;
  d.WindowStartupLocation=WindowStartupLocation.Manual;d.Background=(Brush)w.Resources["Back"];
  System.Windows.Shell.WindowChrome.SetWindowChrome(d,new System.Windows.Shell.WindowChrome{
   CaptionHeight=0,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(0),
   CornerRadius=new CornerRadius(14),UseAeroCaptionButtons=false});
  var box=new StackPanel();
  var frame=new Border{Child=box,BorderBrush=(Brush)w.Resources["Outline"],BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(7)};
  d.Content=frame;
  var header=new DockPanel{Margin=new Thickness(10,6,10,12)};
  header.Children.Add(new Image{Source=w.Icon,Width=26,Height=26,Margin=new Thickness(0,0,9,0)});
  header.Children.Add(new TextBlock{Text="PointX",FontWeight=FontWeights.SemiBold,FontSize=16,VerticalAlignment=VerticalAlignment.Center});
  var state=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  trayLight=new Border{Width=7,Height=7,CornerRadius=new CornerRadius(4),Margin=new Thickness(0,0,6,0)};
  state.Children.Add(trayLight);
  trayStatus=new TextBlock{Foreground=ColorOf("#C9C9D8"),FontSize=12,VerticalAlignment=VerticalAlignment.Center};
  state.Children.Add(trayStatus);header.Children.Add(state);box.Children.Add(header);
  Func<Border> rule=()=>new Border{Height=1,Background=(Brush)w.Resources["Outline"],Margin=new Thickness(9,2,9,4)};
  box.Children.Add(rule());
  trayOpen=TrayItem("\uE8A7",L("Открыть PointX"),null,RestoreMain);
  box.Children.Add(trayOpen);
  trayStop=TrayItem("\uE71A",L("Остановить"),Hot(2),Stop);
  box.Children.Add(trayStop);
  box.Children.Add(rule());
  var exit=TrayItem("\uE7E8",L("Выйти"),null,delegate{
   ShutdownPointX();
   Application.Current.Shutdown();
  },true);
  box.Children.Add(exit);
  UpdateTrayMenu();
  // Losing focus during Close must not trigger a second Close.
  d.Closing+=delegate{if(trayPopup==d){trayPopup=null;trayStatus=null;trayLight=null;trayStop=null;trayOpen=null;}};
  d.Deactivated+=delegate{
   if(trayPopup==d)d.Dispatcher.BeginInvoke(new Action(delegate{if(trayPopup==d&&!d.IsActive)d.Close();}));
  };
  d.PreviewKeyDown+=(sender,e)=>{
   if(e.Key==Key.Escape){e.Handled=true;d.Close();return;}
   if(e.Key==Key.Down||e.Key==Key.Up){
    var items=trayStop.IsEnabled?new[]{trayOpen,trayStop,exit}:new[]{trayOpen,exit};
    int index=Array.FindIndex(items,i=>i.IsKeyboardFocused);
    items[index<0?(e.Key==Key.Down?0:items.Length-1):(index+(e.Key==Key.Down?1:-1)+items.Length)%items.Length].Focus();
    e.Handled=true;
   }
  };
  var bounds=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(pt.x,pt.y)).WorkingArea;
  var hwnd=new WindowInteropHelper(d).EnsureHandle();
  Action position=()=>{
   var scale=HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice;
   int width=(int)Math.Ceiling(d.Width*scale.M11),height=(int)Math.Ceiling(frame.DesiredSize.Height*scale.M22);
   int x=Math.Max(bounds.Left+6,Math.Min(pt.x-24,bounds.Right-width-6));
   int y=pt.y-height-9;
   if(y<bounds.Top+6)y=pt.y+10;
   y=Math.Max(bounds.Top+6,Math.Min(y,bounds.Bottom-height-6));
   SetWindowPos(hwnd,new IntPtr(-1),x,y,0,0,0x11);
  };
  frame.Measure(new Size(d.Width,double.PositiveInfinity));position();
  d.Loaded+=delegate{position();Animate(box);};
  d.Show();SetForegroundWindow(hwnd);d.Activate();
 }
 static IntPtr TrayHook(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
  if(msg==taskbarReady&&taskbarReady!=0){
   trayActive=false;w.Dispatcher.BeginInvoke(new Action(()=>SyncTray()));
  }
  if(msg==TrayMessage&&wp.ToInt32()==1){
   handled=true;
   if(lp.ToInt32()==0x202)w.Dispatcher.BeginInvoke(new Action(RestoreMain));
   if(lp.ToInt32()==0x205)w.Dispatcher.BeginInvoke(new Action(TrayMenu));
  }
  return IntPtr.Zero;
 }
}
partial class PointX {
 static void TrayTest(Application app){
  extraTest=true;w.Opacity=0;w.ShowInTaskbar=false;
  w.Loaded+=async delegate{
   await System.Threading.Tasks.Task.Delay(250);
   if(!trayActive||!TrayExists())Environment.Exit(101);
    var icon=new TrayId{Size=Marshal.SizeOf(typeof(TrayId)),Window=handle,Id=1};
    TrayRect r;
    if(Shell_NotifyIconGetRect(ref icon,out r)>=0&&r.Right>r.Left&&r.Bottom>r.Top&&
       !OverTrayIcon(new XY{x=(r.Left+r.Right)/2,y=(r.Top+r.Bottom)/2}))Environment.Exit(114);
   for(int i=0;i<2;i++){
    if(i==0)Btn("FrameClose").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    else Btn("FrameMin").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    await System.Threading.Tasks.Task.Delay(450);
    if(!TrayExists()||w.IsVisible!=(i==1)||(i==1&&!IsIconic(handle)))Environment.Exit(102);
    if(i==0){
     settings.Theme=14;ApplyPalette(settings);
     SendMessage(handle,TrayMessage,new IntPtr(1),new IntPtr(0x205));
     await System.Threading.Tasks.Task.Delay(380);
     if(trayPopup==null||!trayPopup.IsVisible||trayStop.IsEnabled)Environment.Exit(106);
     var root=(Border)trayPopup.Content;
     int width=(int)Math.Ceiling(root.ActualWidth),height=(int)Math.Ceiling(root.ActualHeight);
     var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
     var bg=new DrawingVisual();
     using(var dc=bg.RenderOpen()){dc.DrawRoundedRectangle(trayPopup.Background,null,new Rect(0,0,width,height),14,14);}
     bmp.Render(bg);bmp.Render(root);
     var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
     using(var file=System.IO.File.Create("Tray-preview.png"))png.Save(file);
     trayOpen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }else SendMessage(handle,TrayMessage,new IntPtr(1),new IntPtr(0x202));
    await System.Threading.Tasks.Task.Delay(450);
    if(!w.IsVisible||w.WindowState==WindowState.Minimized||!TrayExists())Environment.Exit(103);
   }
   settings.Tray=false;SyncTray();await System.Threading.Tasks.Task.Delay(200);
   if(trayActive||TrayExists())Environment.Exit(104);
   Btn("FrameMin").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   await System.Threading.Tasks.Task.Delay(350);
   if(!w.IsVisible||!IsIconic(handle)||trayActive)Environment.Exit(110);
   RestoreMain();await System.Threading.Tasks.Task.Delay(250);
   settings.Tray=true;SyncTray();await System.Threading.Tasks.Task.Delay(200);
   if(!TrayExists())Environment.Exit(105);
   Btn("FrameClose").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   await System.Threading.Tasks.Task.Delay(400);
   if(w.IsVisible||closing||!TrayExists())Environment.Exit(107);
   Mini();mini.Opacity=0;ready=true;current.Follow=true;
   Box("Loops").Text="0";Box("Delay").Text="10000";Start();
   if(job==null)Environment.Exit(109);
   TrayMenu();
   var items=(StackPanel)((Border)trayPopup.Content).Child;
   ((Button)items.Children[items.Children.Count-1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(!closing||trayActive||held!=0||(job!=null&&!job.IsCancellationRequested))Environment.Exit(108);
  };
  app.Run(w);
 }
}






