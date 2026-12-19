using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Windows.Threading;

partial class PointX {
 public class Settings {
  public int[] Keys={118,119,120,117};
  public int Opacity=100,Delay=500,Wait=0,Loops=1;
  public bool Toggle,Follow,English;
  public int Size=32,MarkerOpacity=100,Corner=1,Clicks=1,Button=0,RecordDelay=500,Limit=0,Speed=100;
  public bool KeepTiming=true,MiniTop=true,RecordRight=true,RecordMiddle=true;
  public int Theme,AccentIndex;
  public bool Gradient=true,Tray=true,MinimizeOnPlay;
  public bool Motion=true,SmoothSwitches=true;
 }
 static Settings settings=new Settings();
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PointX");
 static string config=Path.Combine(folder,"settings.json");
 static string[][] palette={
  new[]{"Ирис","#7956EB","#211C39","#1C1D2A","#423664"},
  new[]{"Лагуна","#087E83","#10353C","#16252C","#18494F"},
  new[]{"Закат","#BB496C","#411E32","#291D29","#5B3047"},
  new[]{"Кобальт","#3567DA","#172F60","#192238","#294778"},
  new[]{"Север","#137699","#13384B","#152735","#21536C"},
  new[]{"Изумруд","#10805E","#0E392F","#132923","#1E5041"},
  new[]{"Мох","#647933","#303E1C","#22291C","#43552D"},
  new[]{"Янтарь","#AD620D","#472D10","#302418","#66441F"},
  new[]{"Терракота","#C14E30","#51271E","#2F201F","#66372E"},
  new[]{"Рубин","#C23650","#4C1225","#2C191F","#652439"},
  new[]{"Орхидея","#AD3B98","#44163D","#2F1B2E","#64295B"},
  new[]{"Аметист","#8744D1","#361955","#251B34","#553479"},
  new[]{"Лунный свет","#586EA4","#283450","#222A3C","#3C5075"},
  new[]{"Графит","#5D6679","#30343C","#202226","#414650"},
  new[]{"Обсидиан","#595959","#161616","#101010","#303030"}
 };
 static IntPtr handle;
 static CheckBox Check(string id){return Find<CheckBox>(id);}
 static string Hot(int i){return KeyName(settings.Keys[i]);}
 static void UpdateSwitch(object sender,RoutedEventArgs e){
  var box=(CheckBox)sender;
  if(box.Template==null||!box.IsLoaded&&e.RoutedEvent!=FrameworkElement.LoadedEvent)return;
  var track=box.Template.FindName("Track",box) as Border;
  var dot=box.Template.FindName("Dot",box) as FrameworkElement;
  if(track==null||dot==null)return;
  double on=box.IsChecked==true?1:0;
  var shift=dot.RenderTransform as TranslateTransform;
  if(shift==null||shift.IsFrozen){shift=new TranslateTransform();dot.RenderTransform=shift;}
  bool animate=settings.SmoothSwitches&&!loading&&box.IsVisible&&e.RoutedEvent!=FrameworkElement.LoadedEvent;
  double from=track.Opacity;
  if(from==on)from=1-on;
  shift.BeginAnimation(TranslateTransform.XProperty,null);
  track.BeginAnimation(UIElement.OpacityProperty,null);
  if(!animate)return;
  // The template sets the true resting position. Animate only the remaining distance.
  double distance=Math.Abs(on-from);
  var duration=TimeSpan.FromMilliseconds(Math.Max(110,32000.0/settings.Speed*Math.Sqrt(distance)));
  var ease=new QuadraticEase{EasingMode=EasingMode.EaseInOut};
  shift.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(
   16*(from-on),0,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
  track.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(from,on,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
 }
 static double SwitchPosition(FrameworkElement dot){
  return dot.Margin.Left-3+dot.RenderTransform.Value.OffsetX;
 }
 static void VerifySwitch(CheckBox box){
  box.ApplyTemplate();
  var track=(Border)box.Template.FindName("Track",box);
  var dot=(FrameworkElement)box.Template.FindName("Dot",box);
  bool on=box.IsChecked==true;
  if(track.Opacity!=(on?1:0)||SwitchPosition(dot)!=(on?16:0))throw new Exception("Switch mismatch: "+box.Content);
 }
 static void Animate(FrameworkElement el){
  if(!settings.Motion||testing)return;
  var t=new TranslateTransform();el.RenderTransform=t;
  t.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(8,0,TimeSpan.FromMilliseconds(23000.0/settings.Speed)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  el.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(19000.0/settings.Speed)));
 }
 static Color Tone(string hex){return ((SolidColorBrush)ColorOf(hex)).Color;}
 static SolidColorBrush Blend(string a,string b,double t){
  var x=Tone(a);var y=Tone(b);
  return new SolidColorBrush(Color.FromRgb((byte)(x.R+(y.R-x.R)*t),(byte)(x.G+(y.G-x.G)*t),(byte)(x.B+(y.B-x.B)*t)));
 }
 static void ApplyPalette(Settings choice){
  var colors=palette[choice.Theme];
  string accent=choice.AccentIndex==0?colors[1]:palette[choice.AccentIndex-1][1];
  w.Resources["Accent"]=ColorOf(accent);
  w.Resources["Surface"]=ColorOf(colors[3]);
  w.Resources["Selection"]=choice.AccentIndex==0?ColorOf(colors[4]):Blend(colors[3],accent,.42);
  w.Resources["Neutral"]=Blend(colors[3],"#FFFFFF",.08);
  w.Resources["Outline"]=Blend(colors[3],"#FFFFFF",.14);
  var dark=Blend(colors[3],"#000000",choice.Theme==14?1:.49);
  w.Resources["Inset"]=dark;
  w.Resources["Back"]=choice.Gradient?(Brush)new LinearGradientBrush(Tone(colors[2]),dark.Color,new Point(0,0),new Point(1,.75)):dark;
 }
 static void Theme(){
  ApplyPalette(settings);
  Btn("Run").SetResourceReference(Button.BackgroundProperty,"Accent");Select();Animate((FrameworkElement)w.Content);
 }
 static void Unbind(){for(int i=0;i<4;i++)UnregisterHotKey(handle,7+i);}
 static readonly bool[] bound=new bool[4];
 static string Shortcut(int index){return testing||bound[index]?Hot(index):"";}
 static bool Bind(){
  Unbind();ready=false;
  var unavailable=new List<string>();
  for(int i=0;i<4;i++){
   bound[i]=!testing&&RegisterHotKey(handle,7+i,(uint)(0x4000|(settings.Keys[i]>>8)),(uint)(settings.Keys[i]&255));
   if(!bound[i])unavailable.Add(Hot(i));
  }
  ready=bound[2];
  foreach(string id in new[]{"Run","Record","Mini","Lab"})Btn(id).IsEnabled=ready;
  Find<TextBlock>("Hint").Text=Shortcut(0)==""?L("Используйте «Добавить точку» или смените ")+Hot(0)+L(" в настройках."):L("Наведите курсор и нажмите ")+Hot(0)+L(", чтобы добавить точку");
  Find<TextBlock>("StopHint").Text=Shortcut(2)==""?L("Стоп недоступен"):Hot(2)+L("   Стоп");
  RunCaption(false);
  var key=Shortcut(3);
  Btn("Record").Content=L("●   Запись")+(key.Length>0&&key.Length<7?"   "+key:"");
  Btn("Record").ToolTip=key==""?L("Запись кнопкой. Остановка — ")+Hot(2):L("Запись кликов   ")+key;
  if(!testing){
   if(!ready)Say(L("Назначьте свободную клавишу остановки вместо ")+Hot(2)+L(" в настройках."));
   else if(unavailable.Count>0)Say(L("Недоступны клавиши ")+String.Join(", ",unavailable)+L(". Можно использовать кнопки."));
   else Say(L("Готов к настройке"));
  }
  return ready;
 }
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 static Window PanelWindow(string title,int width){
  var d=new Window{Icon=w.Icon,Title=title,Width=width,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,Background=(Brush)w.Resources["Surface"],Foreground=Brushes.White,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterScreen};
  d.SourceInitialized+=delegate{int rounded=2;DwmSetWindowAttribute(new WindowInteropHelper(d).Handle,33,ref rounded,4);};
  d.Resources.MergedDictionaries.Add(w.Resources);
  return d;
 }
 static Button ActionButton(string label,Action action){
  var b=new Button{Content=label,Margin=new Thickness(4)};b.Click+=delegate{action();};return b;
 }
 static Random rng=new Random();
 static int Interval(Step s){
  int min=Num(s.Delay,1,3600000,L("Интервал"));
  return s.Vary?rng.Next(min,Num(s.MaxMs,min,3600000,L("Верхняя граница"))+1):min;
 }
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
 static Window markers,mini;
 static Button miniStart,miniRecord,expand;
 static TextBlock miniStatus;
 static void Draw(){
  if(markers!=null){markers.Close();markers=null;}
  if(closing||Check("Marks").IsChecked!=true||recording||overlay!=null||job!=null)return;
  int x=GetSystemMetrics(76),y=GetSystemMetrics(77),width=GetSystemMetrics(78),height=GetSystemMetrics(79);
  var canvas=new Canvas();
  markers=new Window{Topmost=true,ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,IsHitTestVisible=false,Content=canvas,ResizeMode=ResizeMode.NoResize,Width=width,Height=height,Left=x,Top=y};
  var h=new WindowInteropHelper(markers).EnsureHandle();
  SetWindowLong(h,-20,GetWindowLong(h,-20)|0x8000020|0x80);
  SetWindowPos(h,new IntPtr(-1),x,y,width,height,16);
  var matrix=HwndSource.FromHwnd(h).CompositionTarget.TransformFromDevice;
  for(int i=0;i<p.Steps.Count;i++){
   if(p.Steps[i].Follow)continue;
   int a,b;if(!int.TryParse(p.Steps[i].X,out a)||!int.TryParse(p.Steps[i].Y,out b))continue;
   Point pt=matrix.Transform(new Point(a-x,b-y));
   var badge=new Border{Background=(Brush)w.Resources["Accent"],Opacity=settings.MarkerOpacity/100.0,CornerRadius=new CornerRadius(settings.Size/2.0),BorderThickness=new Thickness(2),BorderBrush=Brushes.White,MinWidth=settings.Size,Height=settings.Size,Child=new TextBlock{Text=(i+1).ToString(),Foreground=Brushes.White,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center}};
   Canvas.SetLeft(badge,pt.X-settings.Size/2.0);Canvas.SetTop(badge,pt.Y-settings.Size/2.0);canvas.Children.Add(badge);
  }
  markers.Show();
 }
 static void Mini(){
  mini=PanelWindow("PointX",352);mini.Opacity=settings.Opacity/100.0;mini.Topmost=settings.MiniTop;mini.WindowStyle=WindowStyle.None;
  mini.WindowStartupLocation=WindowStartupLocation.Manual;mini.Left=settings.Corner%2==1?SystemParameters.WorkArea.Right-372:SystemParameters.WorkArea.Left+20;
  mini.Top=settings.Corner<2?SystemParameters.WorkArea.Top+20:SystemParameters.WorkArea.Bottom-130;
  var area=new StackPanel{Margin=new Thickness(10)};mini.Content=area;
  miniStatus=new TextBlock{Text="⠿   PointX    •    "+Hot(2)+L("   Стоп"),Margin=new Thickness(8,3,8,7),TextTrimming=TextTrimming.CharacterEllipsis,Cursor=System.Windows.Input.Cursors.SizeAll};
  miniStatus.MouseLeftButtonDown+=delegate{mini.DragMove();};area.Children.Add(miniStatus);
  var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};area.Children.Add(row);
  miniStart=ActionButton(L("▶ Старт"),Start);miniStart.Background=(Brush)w.Resources["Accent"];
  miniRecord=ActionButton(L("● Запись"),Record);expand=ActionButton(L("Развернуть"),()=>mini.Close());
  foreach(var b in new[]{miniStart,miniRecord,expand}){b.Padding=new Thickness(3,9,3,9);row.Children.Add(b);}
  mini.Closing+=(a,e)=>{if(!closing&&(recording||job!=null)){e.Cancel=true;Stop();}};
  mini.Closed+=delegate{mini=null;miniStatus=null;if(!closing&&!returnToTray){w.Show();if(w.WindowState!=WindowState.Minimized)w.Activate();}};
  w.Hide();mini.Show();Animate(area);
 }
 static bool OverMini(XY point){
  if(mini==null||!mini.IsVisible)return false;
  return WindowFromPoint(point)==new WindowInteropHelper(mini).Handle;
 }
 static void Busy(bool busy){
  UpdateTrayMenu();
  foreach(string id in new[]{"Editor","Files","Options","ResetStats"})Find<FrameworkElement>(id).IsEnabled=!busy;
  RunCaption(busy);
  Btn("Run").Background=busy?ColorOf("#BC405A"):(Brush)w.Resources["Accent"];
  if(mini!=null){
   miniStart.Content=busy?L("■ Стоп"):L("▶ Старт");miniRecord.IsEnabled=expand.IsEnabled=!busy;
  }
  Draw();
 }
 delegate IntPtr MouseProc(int code,IntPtr msg,IntPtr data);
 [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int type,MouseProc callback,IntPtr module,uint thread);
 [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h,int code,IntPtr msg,IntPtr data);
 [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
 static MouseProc callback=OnMouse;
 static IntPtr hook;
 static bool recording;
 static List<Step> tape=new List<Step>();
 static uint last;
 static bool returnToTray,wasHidden;
 static void CloseRecorder(){
  returnToTray=wasHidden;
  try{mini.Close();w.WindowState=before;}finally{returnToTray=false;}
 }
 static Step[] downSteps=new Step[3];
 static uint[] downTimes=new uint[3];
 static void EndPress(int key,uint time){
  var step=downSteps[key];
  if(step==null)return;
  downSteps[key]=null;
  uint duration=Math.Min(3600000u,unchecked(time-downTimes[key]));
  step.Hold=duration.ToString();
  // Playback waits for the interval after releasing the button.
  if(settings.KeepTiming&&step!=tape[tape.Count-1])
   step.Delay=Math.Max(1,int.Parse(step.Delay)-(int)duration).ToString();
 }
 static WindowState before;
 static IntPtr OnMouse(int code,IntPtr msg,IntPtr data){
  int m=msg.ToInt32();
  if(code==0&&recording&&(m==514||m==517||m==520)&&(Marshal.ReadInt32(data,12)&1)==0){
   EndPress(m==514?0:m==517?1:2,unchecked((uint)Marshal.ReadInt32(data,16)));
  }
  if(code==0&&recording&&(m==513||m==516||m==519)&&(Marshal.ReadInt32(data,12)&1)==0){
   var pt=new XY{x=Marshal.ReadInt32(data),y=Marshal.ReadInt32(data,4)};
   if((trayPopup==null||WindowFromPoint(pt)!=new WindowInteropHelper(trayPopup).Handle)&&!OverMini(pt)&&!OverTrayIcon(pt)&&(m!=516||settings.RecordRight)&&(m!=519||settings.RecordMiddle)){
    uint time=unchecked((uint)Marshal.ReadInt32(data,16));
    Append(pt,m==513?0:m==516?1:2,time);
    Say(L("●  Запись   •   ")+tape.Count+"   •   "+Hot(2)+L(" Стоп"));
   }
  }
  return CallNextHookEx(hook,code,msg,data);
 }
 static void Append(XY pt,int key,uint time){
  if(tape.Count>0&&settings.KeepTiming){
   var previous=tape[tape.Count-1];
   long pause=(long)unchecked(time-last)-int.Parse(previous.Hold);
   previous.Delay=Math.Max(1L,Math.Min(3600000L,pause)).ToString();
  }
  last=time;tape.Add(new Step{X=pt.x.ToString(),Y=pt.y.ToString(),Key=key,Delay=settings.RecordDelay.ToString()});
  downSteps[key]=tape[tape.Count-1];downTimes[key]=time;
 }
 static bool restore;
 static void Record(){
  if(recording){Stop();return;}
  if(!ready||job!=null||overlay!=null)return;
  tape.Clear();Array.Clear(downSteps,0,3);wasHidden=!w.IsVisible;before=w.WindowState;restore=mini==null;
  if(restore)Mini();
  hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
  if(hook==IntPtr.Zero){if(restore)CloseRecorder();Say(L("Windows не разрешила запись мыши"));return;}
  recording=true;Busy(true);Say(L("●  Запись кликов   •   ")+Hot(2)+L(" Стоп"));
 }
 static void Stop(){
  if(job!=null){CancelPlayback();return;}
  if(overlay!=null){overlay.Close();return;}
  if(!recording)return;
  recording=false;UnhookWindowsHookEx(hook);
  for(int key=0;key<3;key++)EndPress(key,unchecked((uint)Environment.TickCount));
  if(tape.Count>0){
   AppendSteps(tape);
  }
  Busy(false);Say(L("Записано кликов   •   ")+tape.Count);tape.Clear();
  if(restore&&!closing)w.Dispatcher.BeginInvoke(new Action(()=>{if(!closing&&mini!=null&&!recording&&job==null){CloseRecorder();}}));
 }
 static void Init(){
  Theme();
  Btn("Record").Click+=delegate{Record();};Btn("Mini").Click+=delegate{Mini();};Btn("Prefs").Click+=delegate{Preferences();};
  Btn("Record").ToolTip=L("Добавляет клики и паузы в конец маршрута. Для завершения нажмите клавишу остановки.");
  RoutedEventHandler marksChanged=delegate{Draw();};
  Check("Marks").Checked+=marksChanged;Check("Marks").Unchecked+=marksChanged;
  RoutedEventHandler varyChanged=delegate{
   if(loading||!Selected(list.SelectedIndex))return;
   current.Vary=Check("Vary").IsChecked==true;Label(list.SelectedIndex);
  };
  Check("Vary").Checked+=varyChanged;Check("Vary").Unchecked+=varyChanged;
  w.SourceInitialized+=delegate{
   handle=new WindowInteropHelper(w).Handle;
   taskbarReady=RegisterWindowMessage("TaskbarCreated");
   HwndSource.FromHwnd(handle).AddHook(TrayHook);
   SyncTray();
   HwndSource.FromHwnd(handle).AddHook((IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled)=>{
    if(msg==0x312){
     int id=wp.ToInt32();handled=true;
     if(noticeOpen)return IntPtr.Zero;
     if(lab!=null){if(id==9)Stop();else if(id==8&&(job==null||settings.Toggle))Start();return IntPtr.Zero;}
     if(id==9||(job!=null&&IsStopKey(id)))Stop();
     else if(ready&&overlay==null&&job==null){
      if(id==10)Record();
      else if(!recording){if(id==7)Capture();else if(id==8)Start();}
     }
    }return IntPtr.Zero;
   });
   Bind();
  };
  w.Closing+=delegate{ShutdownPointX();};
 }
}
partial class PointX {
 static bool testing;
 static List<int> simulated=new List<int>();
 static async System.Threading.Tasks.Task TestPlayback(){
  ready=true;
  Box("Wait").Text="0";Box("Loops").Text="2";
  p.Steps[0].Count="2";p.Steps[1].Key=2;
  foreach(var s in p.Steps){s.Delay="1";s.X="1";s.Y="1";}
  await Play();
  if(string.Join(",",simulated)!="0,0,2,0,0,2")Environment.Exit(8);
  Box("Loops").Text="0";Box("Wait").Text="1";var task=Play();Stop();await task;
  if(job!=null||simulated.Count!=6)Environment.Exit(9);
  Box("Wait").Text="0";settings.Limit=3;var immediate=Play();
  if(simulated.Count!=7)Environment.Exit(81);
  await immediate;if(simulated.Count!=9||job!=null)Environment.Exit(67);
  settings.KeepTiming=false;settings.RecordDelay=245;tape.Clear();
  Append(new XY(),0,20);Append(new XY(),0,800);
  if(tape[0].Delay!="245"||tape[1].Delay!="245")Environment.Exit(68);
 }
 static void Tests(){
  if(Box("Wait").Text!="0"||new Profile().Wait!="0")Environment.Exit(16);
  new WindowInteropHelper(w).EnsureHandle();
  if(handle==IntPtr.Zero||Find<TextBlock>("StopHint").Text!=Hot(2)+L("   Стоп"))Environment.Exit(11);
  Append(new XY{x=20,y=30},0,80);EndPress(0,180);Append(new XY{x=-45,y=300},1,412);
  if(tape[0].Hold!="100"||tape[0].Delay!="232"||tape[1].Key!=1)Environment.Exit(3);
  if(Interval(new Step{Delay="1"})!=1)Environment.Exit(12);
  try{Interval(new Step{Delay="0"});Environment.Exit(13);}catch(Exception){}
  var step=new Step{Vary=true,MaxMs="580"};
  for(int n=0;n<500;n++){int d=Interval(step);if(d<500||d>580)Environment.Exit(4);}
  step.MaxMs="200";try{Interval(step);Environment.Exit(5);}catch(Exception){}
  if(json.Deserialize<Step>("{}").Vary)Environment.Exit(6);
  for(int j=0;j<palette.Length;j++){settings.Theme=j;Theme();}
  var d1=PanelWindow("test",350);d1.Content=ActionButton("test",()=>{});d1.Measure(new Size(350,120));
  Busy(true);Busy(false);
  current.Follow=true;ShowFollow();Label(list.SelectedIndex);
  if(!json.Deserialize<Step>(json.Serialize(current)).Follow||Btn("Pick").IsEnabled)Environment.Exit(14);
  current.Follow=false;ShowFollow();if(!Btn("Pick").IsEnabled||current.X!="30")Environment.Exit(15);
  current.Follow=true;Label(list.SelectedIndex);
  settings.Theme=2;settings.Motion=false;Theme();Say(L("Готов к настройке"));
  var root=(Grid)w.Content;
  root.Measure(new Size(1010,680));root.Arrange(new Rect(0,0,1010,680));root.UpdateLayout();
  var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(1010,680,96,96,PixelFormats.Pbgra32);
  var visual=new DrawingVisual();
  using(var dc=visual.RenderOpen()){dc.DrawRectangle(w.Background,null,new Rect(0,0,1010,680));}
  bmp.Render(visual);bmp.Render(root);
  var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
  using(var stream=File.Create("PointX-preview.png"))encoder.Save(stream);
  if(Find<Border>("Detail").ActualHeight<350)Environment.Exit(7);
 }
}






partial class PointX {
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(XY pt);
 static Window target;
 static void CheckTarget(XY pt){
  if(target!=null&&WindowFromPoint(pt)!=new WindowInteropHelper(target).Handle)throw new Exception(L("Тестовое окно перекрыто"));
 }
 static void ClickTest(Application app){
  testing=true;
  target=new Window{Title=L("PointX — тест кликов"),Width=360,Height=200,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=new TextBlock{Text=L("Проверка трёх кликов"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center},Background=Brushes.White};
  int hits=0;var locations=new List<double>();
  target.MouseLeftButtonUp+=(sender,e)=>{
   hits++;locations.Add(e.GetPosition(target).X);
   if(hits==4){var next=target.PointToScreen(new Point(230,90));SetCursorPos((int)next.X,(int)next.Y);}
  };
  target.ContentRendered+=async delegate{
   XY original;GetCursorPos(out original);
   try{
    Point pt=target.PointToScreen(new Point(150,90));
    CheckTarget(new XY{x=(int)pt.X,y=(int)pt.Y});
    ready=true;Box("Wait").Text="0";Box("Loops").Text="1";
    Box("PosX").Text=((int)pt.X).ToString();Box("PosY").Text=((int)pt.Y).ToString();Box("Count").Text="3";Box("Delay").Text="1";
    await Play();await System.Threading.Tasks.Task.Delay(250);
    if(hits!=3){app.Shutdown(20+hits);return;}
    current.Follow=true;current.X=current.Y="";current.Delay="140";current.Count="2";
    await Play();await System.Threading.Tasks.Task.Delay(160);
    app.Shutdown(hits==5&&Math.Abs(locations[3]-150)<3&&Math.Abs(locations[4]-230)<3?0:40);
   }catch(Exception){app.Shutdown(30);}
   finally{SetCursorPos(original.x,original.y);}
  };
  app.Run(target);
 }
}

partial class PointX {
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int message,IntPtr wp,IntPtr lp);
 static void WindowTest(Application app){
  testing=true;
  w.ShowInTaskbar=false;w.ShowActivated=false;w.Opacity=0;
  w.Loaded+=async delegate{
   await System.Threading.Tasks.Task.Delay(300);
   var sw=Check("Vary");var dot=(FrameworkElement)sw.Template.FindName("Dot",sw);
   var track=(Border)sw.Template.FindName("Track",sw);
   Check("Follow").IsChecked=true;VerifySwitch(Check("Vary"));settings.Speed=100;settings.Motion=false;sw.IsChecked=true;
   double prev=0;int samples=0;
   for(int frame=0;frame<7;frame++){
    await System.Threading.Tasks.Task.Delay(20);
    double position=SwitchPosition(dot);
    if(position>prev&&position<16)samples++;
    if(position<prev||Math.Abs(position-16*track.Opacity)>.5){app.Shutdown(88);return;}
    prev=position;
   }
   if(samples<3){app.Shutdown(89);return;}
   double x=SwitchPosition(dot);
   if(x<=0||x>=16||track.Opacity<=0||track.Opacity>=1){app.Shutdown(85);return;}
   sw.IsChecked=false;
   await System.Threading.Tasks.Task.Delay(520);
   if(SwitchPosition(dot)!=0||track.Opacity!=0){app.Shutdown(86);return;}
   sw.IsChecked=true;await System.Threading.Tasks.Task.Delay(60);
   sw.IsChecked=false;await System.Threading.Tasks.Task.Delay(50);
   sw.IsChecked=true;await System.Threading.Tasks.Task.Delay(550);
   VerifySwitch(sw);
   sw.IsChecked=false;
   settings.SmoothSwitches=false;sw.IsChecked=true;
   if(SwitchPosition(dot)!=16||track.Opacity!=1){app.Shutdown(87);return;}
   sw.IsChecked=false;VerifySwitch(sw);VerifySwitch(Check("Follow"));settings.SmoothSwitches=true;settings.Motion=true;settings.Speed=100;
   for(int k=0;k<2;k++){
    Btn("FrameMax").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    await System.Threading.Tasks.Task.Delay(300);
    if(w.WindowState!=(k==0?WindowState.Maximized:WindowState.Normal)){app.Shutdown(61+k);return;}
   }
   foreach(var size in new[]{new Size(680,390),new Size(900,450),new Size(1030,720)}){
    w.Width=size.Width;w.Height=size.Height;w.UpdateLayout();
    await System.Threading.Tasks.Task.Delay(70);
    if(list.ActualHeight<50||Btn("Run").TranslatePoint(new Point(0,Btn("Run").ActualHeight),w).Y>w.ActualHeight){app.Shutdown(113);return;}
   }
   ready=true;Box("Wait").Text="0";Box("Loops").Text="0";Box("Delay").Text="20";
   current.Follow=true;
   for(int i=0;i<3;i++){
    if(i==1)settings.MinimizeOnPlay=true;
    if(i==2){settings.MinimizeOnPlay=false;w.WindowState=WindowState.Minimized;}
    int prior=simulated.Count;
    SendMessage(handle,0x312,new IntPtr(8),IntPtr.Zero);
    if(simulated.Count!=prior+1){app.Shutdown(82);return;}
    await System.Threading.Tasks.Task.Delay(300);
    if(job==null||IsIconic(handle)!=(i!=0)){app.Shutdown(job==null?71:72);return;}
    SendMessage(handle,0x312,new IntPtr(9),IntPtr.Zero);
    await System.Threading.Tasks.Task.Delay(180);
    if(job!=null||IsIconic(handle)!=(i!=0)){app.Shutdown(32);return;}
   }
   Box("Loops").Text="1";await Play();
   app.Shutdown(IsIconic(handle)&&simulated.Count>0?0:33);
  };
  app.Run(w);
 }
}























