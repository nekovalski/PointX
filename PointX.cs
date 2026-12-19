using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Runtime.InteropServices;
using System.IO;
using System.Web.Script.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyVersion("0.8.10.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.8.10.0")]
[assembly: System.Reflection.AssemblyProduct("PointX")]

public class Step {
 public string Hold="0", X="", Y="", Delay="500", Count="1";
 public int Key; public bool Vary, Follow; public string MaxMs="900";
 public Step Clone(){return (Step)MemberwiseClone();}
}
public class Profile {
 public List<Step> Steps=new List<Step>();
 public string Loops="1", Wait="0";
 public int AutoStop;
}
partial class PointX {
 [StructLayout(LayoutKind.Sequential)] struct XY {public int x,y;}
 [DllImport("user32.dll")] static extern bool GetCursorPos(out XY p);
 [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(XY p,int flags);
 [DllImport("user32.dll")] static extern void mouse_event(uint flags,int x,int y,int data,UIntPtr extra);
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
 static Window w,overlay;
 static ListBox list;
 static Profile p=new Profile();
 static Step current;
 static string[] names={"Левая","Правая","Средняя"}, keys={"Left","Right","Middle"};
 static bool loading,ready,closing,rebuilding;
 static bool Empty(Step s){return !s.Follow&&String.IsNullOrWhiteSpace(s.X)&&String.IsNullOrWhiteSpace(s.Y);}
 static bool placeholder {get{return p.Steps.Count==1&&Empty(p.Steps[0]);}}
 static bool Selected(int index){return index>=0&&index<p.Steps.Count&&index<list.Items.Count;}
 static CancellationTokenSource job;
 static T Find<T>(string id) where T:FrameworkElement {return (T)w.FindName(id);}
 static TextBox Box(string id){return Find<TextBox>(id);}
 static Button Btn(string id){return Find<Button>(id);}
 static void Say(string s){Find<TextBlock>("Status").Text=s;if(miniStatus!=null)miniStatus.Text=s;if(labInfo!=null)labInfo.Text=s;}
 static Brush ColorOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 static void Label(int i){
  if(!Selected(i))return;
  if(i==list.SelectedIndex)Btn("Copy").IsEnabled=!Empty(p.Steps[i]);
  var s=p.Steps[i];
  var row=(Grid)list.Items[i];
  ((TextBlock)((Border)row.Children[0]).Child).Text=(i+1).ToString("00");
  ((TextBlock)row.Children[1]).Text=s.Follow?L("↖  За курсором"):s.X==""&&s.Y==""?L("Выберите место"):s.X+" , "+s.Y;
  ((TextBlock)row.Children[2]).Text=names[s.Key]+"  × "+s.Count;
  ((TextBlock)row.Children[3]).Text=s.Delay+(s.Vary?"–"+s.MaxMs:"")+L(" мс");
  row.ToolTip=s.Follow?L("Клик в текущем положении курсора"):String.Format("X {0}   Y {1}    •    {2} × {3}    •    {4}",s.X,s.Y,names[s.Key],s.Count,((TextBlock)row.Children[3]).Text);
 }
 static Grid Row(){
  var row=new Grid();
  row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(46)});
  for(int j=0;j<3;j++)row.ColumnDefinitions.Add(new ColumnDefinition());
  var number=new Border{CornerRadius=new CornerRadius(10),Height=32,Width=34,HorizontalAlignment=HorizontalAlignment.Left,Child=new TextBlock{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White,FontWeight=FontWeights.SemiBold}};
  number.SetResourceReference(Border.BackgroundProperty,"Accent");row.Children.Add(number);
  for(int j=1;j<=3;j++){
   var text=new TextBlock{VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=j==1?Brushes.White:ColorOf("#D2D1E4"),FontWeight=j==1?FontWeights.SemiBold:FontWeights.Normal};
   if(j==3)text.TextAlignment=TextAlignment.Right;
   Grid.SetColumn(text,j);row.Children.Add(text);
  }
  return row;
 }
 static void Select(){
  if(rebuilding)return;
  int i=list.SelectedIndex;
  if(!Selected(i)){
   // Ctrl+Space and UI Automation can deselect a single-selection ListBox.
   if(list.Items.Count==p.Steps.Count&&list.Items.Count>0)list.SelectedIndex=Math.Max(0,p.Steps.IndexOf(current));
   return;
  }
  loading=true;current=p.Steps[i];
  Find<TextBlock>("Heading").Text=L("Точка ")+(i+1).ToString("00");
  Box("PosX").Text=current.X;Box("PosY").Text=current.Y;Box("Delay").Text=current.Delay;Box("Count").Text=current.Count;Box("Hold").Text=current.Hold;Box("MaxMs").Text=current.MaxMs;Check("Vary").IsChecked=current.Vary;Animate(Find<Border>("Detail"));
  for(int j=0;j<3;j++)Btn(keys[j]).SetResourceReference(Button.BackgroundProperty,j==current.Key?"Accent":"Neutral");
  Btn("Copy").IsEnabled=!Empty(current);Btn("Up").IsEnabled=i>0;Btn("Down").IsEnabled=i<p.Steps.Count-1;
  ShowFollow();loading=false;
 }
 static void Refresh(int i){
  rebuilding=true;
  try{
   while(list.Items.Count>p.Steps.Count)list.Items.RemoveAt(list.Items.Count-1);
   FillRows(0);
  }finally{rebuilding=false;}
  FocusRow(i);
 }
 static void FillRows(int start){
  Find<TextBlock>("Total").Text=p.Steps.Count.ToString();
  for(int j=start;j<p.Steps.Count;j++){
   if(j==list.Items.Count)list.Items.Add(Row());
   Label(j);
  }
 }
 static void FocusRow(int i){
  if(list.SelectedIndex==i)Select();else list.SelectedIndex=i;
  list.ScrollIntoView(list.SelectedItem);Draw();
 }
 static void AppendSteps(List<Step> steps){
  int from=placeholder?0:p.Steps.Count;
  if(from==0)p.Steps.Clear();
  p.Steps.AddRange(steps);FillRows(from);FocusRow(p.Steps.Count-1);
  if(steps.Exists(NeedsGuard))WarmGuard();
 }
 static void DeletePoint(){
  int i=list.SelectedIndex;if(!Selected(i))return;
  p.Steps.RemoveAt(i);
  if(p.Steps.Count==0)p.Steps.Add(NewPoint(true));
  if(list.Items.Count>p.Steps.Count)list.Items.RemoveAt(list.Items.Count-1);
  FillRows(i);FocusRow(Math.Min(i,p.Steps.Count-1));
 }
 static void Changed(object sender,TextChangedEventArgs e){
  if(loading||!Selected(list.SelectedIndex))return;
  current.X=Box("PosX").Text;current.Y=Box("PosY").Text;current.Delay=Box("Delay").Text;current.Count=Box("Count").Text;current.Hold=Box("Hold").Text;current.MaxMs=Box("MaxMs").Text;
  if(sender==Box("PosX")||sender==Box("PosY"))Draw();
  if(sender==Box("Hold")&&NeedsGuard(current))WarmGuard();
  Label(list.SelectedIndex);
 }
 static void Add(Step s){
  AppendSteps(new List<Step>{s});
 }
 static void Capture(){
  XY q;if(!GetCursorPos(out q))return;
  var s=placeholder?current.Clone():NewPoint(false);s.X=q.x.ToString();s.Y=q.y.ToString();Add(s);Say(L("Добавлена точка ")+p.Steps.Count);
 }
 static void Pick(bool append=false){
  w.Hide();
  overlay=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Topmost=true,ShowInTaskbar=false,Background=ColorOf("#35100B25"),Cursor=System.Windows.Input.Cursors.Cross,Left=SystemParameters.VirtualScreenLeft,Top=SystemParameters.VirtualScreenTop,Width=SystemParameters.VirtualScreenWidth,Height=SystemParameters.VirtualScreenHeight};
  overlay.Content=new TextBlock{Text=L("  Клик — выбрать точку     Esc — отмена  "),FontSize=18,Background=Brushes.Black,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(20)};
  overlay.MouseLeftButtonDown+=delegate{XY q;if(GetCursorPos(out q)){if(append && !placeholder)Add(NewPoint(false));current.X=q.x.ToString();current.Y=q.y.ToString();Select();Label(list.SelectedIndex);}overlay.Close();};
  overlay.KeyDown+=(a,e)=>{if(e.Key==System.Windows.Input.Key.Escape)overlay.Close();};
  overlay.Closed+=delegate{overlay=null;if(closing)return;Draw();w.Show();w.Activate();};Draw();overlay.Show();overlay.Activate();
 }
 static int Num(string str,int min,int max,string field){
  int value;if(!int.TryParse(str,out value)||value<min||value>max)throw new Exception(field+L(" — целое число от ")+min+L(" до ")+max);
  return value;
 }
 static void ShowFollow(){
  Check("Follow").IsChecked=current.Follow;
  Box("PosX").IsEnabled=Box("PosY").IsEnabled=Btn("Pick").IsEnabled=!current.Follow;
  Find<FrameworkElement>("Coords").Visibility=Btn("Pick").Visibility=current.Follow?Visibility.Collapsed:Visibility.Visible;
  Find<TextBlock>("FollowInfo").Visibility=current.Follow?Visibility.Visible:Visibility.Collapsed;
 }
 static XY Position(Step s){
  if(s.Follow){XY live;if(!GetCursorPos(out live))throw new Exception(L("Не удалось определить положение курсора"));return live;}
  var q=Coordinates(s);
  if(MonitorFromPoint(q,0)==IntPtr.Zero)throw new Exception(L("Точка за пределами экрана"));
  return q;
 }
 static XY Coordinates(Step s){
  int x,y;if(!int.TryParse(s.X,out x)||!int.TryParse(s.Y,out y))throw new Exception(L("Укажите обе координаты"));
  return new XY{x=x,y=y};
 }
 static bool OverMain(XY q){
  return !testing&&w.IsVisible&&w.WindowState!=WindowState.Minimized&&WindowFromPoint(q)==handle;
 }
 static bool OverControls(XY point){return OverMain(point)||OverMini(point);}
 static async void Start(){await Play();}
 static async Task Play(){
  if(job!=null){CancelPlayback();return;}
  if(recording){Stop();return;}if(closing||!ready||overlay!=null)return;
  int loops,wait;
  bool practice=lab!=null,byClock=scheduled&&!practice,single=byClock&&oneClick;
  var sequence=practice||single?new List<Step>{current}:p.Steps;
  DateTime when=DateTime.MinValue;
  int duration=practice?5:single?0:seconds;
  try{
   if(byClock)when=planned??NextTime(clockText,DateTime.Now);
   loops=practice?0:single?1:byClock?clockLoops:Num(Box("Loops").Text,0,1000000,L("Циклы"));wait=practice||byClock?0:Num(Box("Wait").Text,0,3600,L("Задержка"));
   for(int i=0;i<sequence.Count;i++){
    try{var s=sequence[i];Num(s.Hold,0,3600000,L("Удержание"));
     if(!practice&&!s.Follow&&OverMini(Position(s)))throw new Exception(L("Передвиньте панель с точки ")+(i+1));
     if(!practice&&!single)Num(s.Count,1,100000,L("Клики"));
     if(!single)Interval(s);
    }
    catch{if(!single&&!practice)list.SelectedIndex=i;list.ScrollIntoView(list.SelectedItem);Draw();throw;}
   }
  }catch(Exception e){
   Say(e.Message);
   if(!testing){ready=false;try{Notice(L("Проверьте настройки"),e.Message);}finally{ready=true;}}
   return;
  }
  job=new CancellationTokenSource();var token=job.Token;
  if(byClock){scheduled=false;planned=null;runningAt=when;}
  Busy(true);
  if(practice){hits=0;labTime.Restart();labRun.Content=L("■   Остановить   ")+Hot(2);}
  if(settings.MinimizeOnPlay&&!byClock&&!practice&&mini==null&&w.IsVisible&&w.WindowState!=WindowState.Minimized)w.WindowState=WindowState.Minimized;
  long total=0;string failure=null;
  using(var timer=new PrecisionTimer())
  try{
   if(sequence.Exists(NeedsGuard)){await EnsureGuard(token);token.ThrowIfCancellationRequested();}
   if(byClock)await WaitClock(when,token,timer);
   for(int t=wait;t>0;t--){Say(L("Старт через ")+t+L(" с"));await Task.Delay(1000,token);}
   if(!practice&&!byClock&&sequence[0].Follow&&OverControls(Position(sequence[0]))){
    Say(L("Переместите курсор за пределы PointX для начала кликов"));
    while(OverControls(Position(sequence[0])))await Task.Delay(16,token);
   }
   runningAt=null;
   if(duration>0)job.CancelAfter(duration*1000);
   if(!practice){checkpoint=0;activeTime.Restart();}
   for(long n=1;loops==0||n<=loops;n++){
    foreach(var s in sequence){
     int count=single||practice?1:int.Parse(s.Count),hold=int.Parse(s.Hold);
     for(int k=0;k<count;k++){
      token.ThrowIfCancellationRequested();
      var q=practice?LabPoint():Position(s);
      if(!practice&&OverMain(q))throw new Exception(L("Точка над окном PointX. Переместите окно или сверните его."));
      if(trayPopup!=null&&WindowFromPoint(q)==new WindowInteropHelper(trayPopup).Handle)throw new Exception(L("Точка находится над меню PointX"));
      if(OverMini(q))throw new Exception(L("Передвиньте панель с точки"));
      if(testing&&target==null){CheckForStop(token);simulated.Add(s.Key);}
      else{
       CheckTarget(q);XY actual;
       if((practice||!s.Follow)&&(!SetCursorPos(q.x,q.y)||!GetCursorPos(out actual)||actual.x!=q.x||actual.y!=q.y))throw new Exception(L("Не удалось установить курсор"));
       CheckTarget(q);if(practice)LabPoint();
       CheckForStop(token);
       held=2u<<(2*s.Key);
       if(hold>0&&buttonState!=null)buttonState.Write(0,held);
       mouse_event(held,0,0,0,UIntPtr.Zero);
      }
      total++;if(!practice)allClicks++;
      try{
       if(hold>0)await timer.Pause(hold,token);
      }
      finally{ReleaseMouse();}

      if(!practice&&(total==1||total%20==0||single||int.Parse(s.Delay)>=50))Say(L("Цикл ")+n+L("    •    Кликов отправлено ")+total);
      if(!practice&&settings.Limit>0&&total>=settings.Limit){Say(L("Достигнут лимит кликов   •   ")+total);return;}
      if(loops==0||n<loops||k+1<count||s!=sequence[sequence.Count-1])await timer.IntervalPause(Interval(s),hold,token);
     }
    }
   }
   Say((byClock?L("Расписание выполнено в ")+DateTime.Now.ToString("HH:mm:ss"):L("Готово"))+L("    •    Кликов отправлено ")+total);
  }catch(OperationCanceledException){Say((runningAt.HasValue?L("Расписание отменено"):L("Остановлено"))+L("    •    Кликов отправлено ")+total);}
  catch(Exception e){failure=e.Message;Say(failure);}
  finally{
   ReleaseMouse();runningAt=null;
   if(practice){
    labTime.Stop();labRun.Content=L("▶   Проверить   ")+Shortcut(1);
    labInfo.Text=failure??L("Получено ")+hits+L(" из ")+total+"   •   "+(hits/Math.Max(.001,labTime.Elapsed.TotalSeconds)).ToString("F1")+L(" кликов/с   •   ")+labTime.Elapsed.TotalSeconds.ToString("F2")+L(" с");
   }else FinishStats();
   job.Dispose();job=null;
   if(!closing){Busy(false);TimingLabel();if(byClock)UpdateStats();}
   // Leave the window as the user left it, even on cancellation.
  }
 }
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static void LoadProfile(string path){try{
    var a=json.Deserialize<Profile>(File.ReadAllText(path));
    ValidateProfile(a,true);
    if(!CanReplaceProfile())return;
    scheduled=false;planned=null;seconds=a.AutoStop;clockLoops=0;oneClick=true;clockText="20:31:00";TimingLabel();
    p=a;Box("Loops").Text=p.Loops;Box("Wait").Text=p.Wait;Refresh(0);RememberProfile();if(p.Steps.Exists(NeedsGuard))WarmGuard();Say(L("Профиль открыт   •   ")+Path.GetFileName(path));
  }catch(Exception e){if(w.IsLoaded)Notice(L("Не удалось открыть профиль"),e.Message);else w.Loaded+=delegate{w.Dispatcher.BeginInvoke(new Action(()=>Notice(L("Не удалось открыть профиль"),e.Message)));};}}
 static void FileAction(bool save){
  FileDialog d=save?(FileDialog)new SaveFileDialog():new OpenFileDialog();d.Filter="PointX (*.json)|*.json";
  ready=false;
  try{
   if(d.ShowDialog(w)!=true)return;
   if(save){p.Loops=Box("Loops").Text;p.Wait=Box("Wait").Text;p.AutoStop=seconds;ValidateProfile(p);AtomicWrite(d.FileName,json.Serialize(p));RememberProfile();Say(L("Профиль сохранён"));}
   else{
    LoadProfile(d.FileName);
   }
  }catch(Exception e){Say(e.Message);}
  finally{ready=Btn("Run").IsEnabled;}
 }
 [STAThread] static void Main(string[] args){
  try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
  if(args.Length==3&&args[0]=="--release-guard"){int id;if(int.TryParse(args[1],out id))GuardProcess(id,args[2]);return;}
  testing=args.Length>0&&args[0].EndsWith("-test");
  string profile=args.Length==2&&args[0]=="--profile"?args[1]:null;
  if(!testing&&!SingleInstance(profile))return;
  AppDomain.CurrentDomain.ProcessExit+=delegate{ReleaseMouse();};
  AppDomain.CurrentDomain.UnhandledException+=delegate{ReleaseMouse();};
  var app=new Application();
  foreach(var ev in new[]{FrameworkElement.LoadedEvent,CheckBox.CheckedEvent,CheckBox.UncheckedEvent})
   EventManager.RegisterClassHandler(typeof(CheckBox),ev,new RoutedEventHandler(UpdateSwitch));
  w=(Window)XamlReader.Load(typeof(PointX).Assembly.GetManifestResourceStream("Main.xaml"));
  using(var source=typeof(PointX).Assembly.GetManifestResourceStream("PointX.ico")){
   w.Icon=System.Windows.Media.Imaging.BitmapFrame.Create(source,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
  }
  Btn("FrameMin").Click+=delegate{SystemCommands.MinimizeWindow(w);};
  Btn("FrameMax").Click+=delegate{
   if(w.WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(w);
   else SystemCommands.MaximizeWindow(w);
  };
  Btn("FrameClose").Click+=delegate{
   if(settings.Tray)HideToTray();
   else w.Close();
  };
  w.StateChanged+=delegate{
   bool max=w.WindowState==WindowState.Maximized;
   Btn("FrameMax").Content=max?"\uE923":"\uE922";
   Btn("FrameMax").ToolTip=max?L("Восстановить"):L("Развернуть");
   System.Windows.Automation.AutomationProperties.SetName(Btn("FrameMax"),(string)Btn("FrameMax").ToolTip);
  };
  list=Find<ListBox>("Route");list.SelectionChanged+=delegate{Select();}; list.PreviewMouseDown+=(a,e)=>{if(System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control))e.Handled=true;};
  if(args.Length==0||!args[0].EndsWith("test"))ReadSettings();
  else settings.English=args.Length>1&&args[1]=="en";
  ApplyLanguage();
  Box("Loops").Text=settings.Loops.ToString();Box("Wait").Text=settings.Wait.ToString();
  p.Steps.Add(NewPoint(true));Refresh(0);
  foreach(string id in new[]{"PosX","PosY","Delay","Count","MaxMs","Hold"})Box(id).TextChanged+=Changed;
  foreach(string id in keys)Btn(id).Click+=delegate{current.Key=Array.IndexOf(keys,id);Select();Label(list.SelectedIndex);};
  RoutedEventHandler followChanged=delegate{
   if(loading||current==null||current.Follow==(Check("Follow").IsChecked==true))return;
   current.Follow=Check("Follow").IsChecked==true;
   ShowFollow();Label(list.SelectedIndex);Draw();
   Say(current.Follow?L("Клик под курсором   •   Для непрерывной работы укажите 0 циклов"):L("Фиксированная точка"));
  };
  Check("Follow").Checked+=followChanged;Check("Follow").Unchecked+=followChanged;
  Btn("Add").Click+=delegate{Pick(true);};
  Btn("Pick").Click+=delegate{Pick();};
  Btn("Copy").Click+=delegate{if(Selected(list.SelectedIndex)&&!Empty(current))Add(current.Clone());};
  Btn("Delete").Click+=delegate{DeletePoint();};
  foreach(string id in new[]{"Up","Down"})Btn(id).Click+=delegate{int i=list.SelectedIndex,j=i+(id=="Up"?-1:1);if(!Selected(i)||!Selected(j))return;p.Steps[i]=p.Steps[j];p.Steps[j]=current;Label(i);Label(j);FocusRow(j);};
  Btn("Run").Click+=delegate{Start();};
  Btn("Save").Click+=delegate{FileAction(true);};Btn("Open").Click+=delegate{FileAction(false);};
  Extras();Init();InitLayout();RememberProfile();
  if(args.Length>0&&args[0]=="--stop-test"){StopTest(app);return;}if(args.Length>0&&args[0]=="--tray-test"){TrayTest(app);return;}if(args.Length>0&&args[0]=="--notice-test"){NoticeTest(app);return;}if(args.Length>0&&args[0]=="--clock-test"){ClockTest(app);return;}if(args.Length>0&&args[0]=="--reliability-test"){
   app.Startup+=async delegate{try{await CheckReliability();app.Shutdown(0);}catch(Exception ex){File.WriteAllText("timing-report.txt",ex.ToString());app.Shutdown(97);}};app.Run();return;
  }if(args.Length>0&&args[0]=="--extras-test"){ExtraTest(app);return;}if(args.Length>0&&args[0]=="--prefs-test"){PrefsTest(app);return;}if(args.Length>0&&args[0]=="--window-test"){WindowTest(app);return;}if(args.Length>0&&args[0]=="--click-test"){ClickTest(app);return;}if(args.Length>0&&args[0]=="--test"){
   
   Box("PosX").Text="15";Box("PosY").Text="20";Add(new Step{X="30",Y="40"});
   if(json.Deserialize<Profile>(json.Serialize(p)).Steps[0].X!="15"||list.SelectedIndex!=1||Num("10",10,100,"")!=10)Environment.Exit(1);
   try{Num("0",10,100,"");Environment.Exit(2);}catch(Exception){}
   testing=true;Tests();app.Startup+=async delegate{try{await TestPlayback();app.Shutdown(0);}catch(Exception){app.Shutdown(10);}};app.Run();return;
  }
  if(profile!=null)LoadProfile(profile);
  if(!testing){RefreshStartup();ListenForInstance();}
  app.Run(w);
 }
}


































