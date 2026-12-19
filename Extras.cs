using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
using Microsoft.Win32;

partial class PointX {
 const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string ReadStartup(){
  if(testing)return null;
  using(var key=Registry.CurrentUser.OpenSubKey(runKey))return key==null?null:key.GetValue("PointX") as string;
 }
 static string StartupPath(string entry){
  const string suffix="\" --startup";
  return entry!=null&&entry.StartsWith("\"")&&entry.Length>suffix.Length+1&&entry.EndsWith(suffix,StringComparison.OrdinalIgnoreCase)
   ?entry.Substring(1,entry.Length-1-suffix.Length):null;
 }
 static string StartupCommand(){return "\""+typeof(PointX).Assembly.Location+"\" --startup";}
 static void WriteStartup(string entry){
  using(var key=Registry.CurrentUser.CreateSubKey(runKey)){
   if(entry==null)key.DeleteValue("PointX",false);
   else key.SetValue("PointX",entry);
  }
 }
 static string statsPath=Path.Combine(folder,"statistics.txt");
 static long allClicks,allMs;
 static Stopwatch activeTime=new Stopwatch();
 static DispatcherTimer tick;
 static string Duration(long ms){
  return String.Format("{0:00}:{1:00}:{2:00}",ms/3600000,ms/60000%60,ms/1000%60);
 }
 static void UpdateStats(){
  UpdateTrayMenu();
  var text=Duration(allMs+activeTime.ElapsedMilliseconds)+L("     •     Кликов  ")+allClicks.ToString("N0");
  Find<TextBlock>("Stats").Text=text;
  SetTrayTip(runningAt.HasValue?L("PointX  •  Старт ")+runningAt.Value.ToString("dd.MM HH:mm:ss"):"PointX  •  "+text.Substring(0,Math.Min(48,text.Length)));
 }
 // Only the UI thread reads the counters. A single writer coalesces queued snapshots.
 static readonly object statsLock=new object();
 static Task statsWriter;
 static string pendingStats;
 static void SaveStats(){
  if(testing)return;
  lock(statsLock){
   pendingStats=allClicks.ToString()+Environment.NewLine+(allMs+activeTime.ElapsedMilliseconds).ToString();
   if(statsWriter==null)statsWriter=Task.Run((Action)WriteStats);
  }
 }
 static void WriteStats(){
  while(true){
   string snapshot;
   lock(statsLock){
    snapshot=pendingStats;pendingStats=null;
    if(snapshot==null){statsWriter=null;return;}
   }
   try{Directory.CreateDirectory(folder);AtomicWrite(statsPath,snapshot);}
   catch(Exception e){
    string message=L("Статистика не сохранена. ")+e.Message;
    if(!closing)w.Dispatcher.BeginInvoke(new Action(()=>Say(message)));
   }
  }
 }
 static void FlushStats(){
  Task writer;
  lock(statsLock)writer=statsWriter;
  if(writer!=null)writer.Wait(500);
 }
 static void FinishStats(){
  if(!activeTime.IsRunning)return;
  activeTime.Stop();allMs+=activeTime.ElapsedMilliseconds;activeTime.Reset();UpdateStats();SaveStats();
 }
 static void Extras(){
  Btn("Timing").Click+=delegate{TimingDialog();};
  Btn("Lab").Click+=delegate{OpenLab();};
  Btn("ResetStats").Click+=delegate{
   ready=false;
   if(Notice(L("Сбросить статистику?"),L("Время работы и количество кликов обнулятся. Отменить сброс не получится."),true)){
    allMs=allClicks=0;SaveStats();UpdateStats();
   }
   ready=Btn("Run").IsEnabled;
  };
  if(!testing)try{var lines=File.ReadAllLines(statsPath);long.TryParse(lines[0],out allClicks);long.TryParse(lines[1],out allMs);}catch(IOException){}catch(UnauthorizedAccessException){}catch(IndexOutOfRangeException){}
  UpdateStats();
  tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
  tick.Tick+=delegate{if(activeTime.IsRunning||runningAt.HasValue)UpdateStats();
   if(activeTime.IsRunning&&activeTime.ElapsedMilliseconds-checkpoint>=2000){checkpoint=activeTime.ElapsedMilliseconds;SaveStats();}};tick.Start();
  w.StateChanged+=delegate{
   if(w.WindowState==WindowState.Minimized)return;
   lastState=w.WindowState;
  };
 }
 static uint held;
 static void ReleaseMouse(){
  if(held==0)return;
  mouse_event(held*2,0,0,0,UIntPtr.Zero);held=0;if(buttonState!=null)buttonState.Write(0,0u);
 }
 static DateTime? runningAt;
 static bool scheduled,oneClick=true;
 static int clockLoops;
 static int dialogTest=-1;
 static string ClockMode(){
  return oneClick?L("Один клик"):clockLoops==0?L("Повтор без лимита циклов"):L("Маршрут • циклов ")+clockLoops;
 }
 static string clockText="20:31:00";
 static int seconds;
 static DateTime NextTime(string value,DateTime now){
  DateTime parsed;
  if(!DateTime.TryParseExact(value.Trim(),new[]{"H:mm","H:mm:ss"},CultureInfo.InvariantCulture,DateTimeStyles.None,out parsed))
   throw new Exception(L("Введите время в формате ЧЧ:ММ или ЧЧ:ММ:СС"));
  var when=now.Date+parsed.TimeOfDay;
  return now<when.AddSeconds(1)?when:when.AddDays(1);
 }
 static async Task WaitClock(DateTime when,CancellationToken token,PrecisionTimer timer){
  while(true){
   var delta=when-DateTime.Now;
   if(delta.TotalSeconds < -2)throw new Exception(L("Время запуска пропущено. Клики отменены."));
   if(delta.Ticks<=0)return;
   var left=Duration((long)Math.Ceiling(delta.TotalSeconds)*1000);
   Say(L("До старта ")+left+"   •   "+when.ToString("dd.MM HH:mm:ss")+"   •   "+Hot(2)+L(" отменить"));
   Btn("Timing").Content="◷  "+left;
   await timer.Pause((int)Math.Max(1,Math.Min(500,delta.TotalMilliseconds)),token);
  }
 }
 static void TimingLabel(){
  Btn("Timing").ToolTip=scheduled?ClockMode()+L(" в ")+clockText+"   •   "+(Shortcut(1)==""?L("«Запустить»"):Hot(1))+L(" для ожидания"):L("Автоостановка и запуск по часам");
  Btn("Timing").Content=scheduled?"◷  "+clockText:seconds>0?"◷  "+Duration(seconds*1000L):L("◷   Таймер");
  Box("Wait").IsEnabled=!scheduled;Box("Loops").IsEnabled=!scheduled;
  Box("Loops").ToolTip=scheduled?L("Циклы запуска по часам задаются в таймере"):null;
  if(job==null&&ready)RunCaption(false);
 }
 static Window Popup(string title,int width,out StackPanel body,Window owner=null){
  var d=PanelWindow("PointX   /   "+title,width);d.Owner=owner??w;d.WindowStyle=WindowStyle.None;
  System.Windows.Shell.WindowChrome.SetWindowChrome(d,new System.Windows.Shell.WindowChrome{CaptionHeight=48,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(14),UseAeroCaptionButtons=false});
  var wrap=new StackPanel();d.Content=wrap;
  var bar=new DockPanel{Height=48,Background=ColorOf("#26000000")};wrap.Children.Add(bar);
  var x=new Button{Content="\uE8BB",Tag="close",Style=(Style)w.Resources["FrameButton"],Margin=new Thickness(6)};
  x.Click+=delegate{d.Close();};DockPanel.SetDock(x,Dock.Right);bar.Children.Add(x);
  var name=Caption(title,17);name.Margin=new Thickness(22,0,0,0);bar.Children.Add(name);
  body=new StackPanel{Margin=new Thickness(22,12,22,18)};var scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  wrap.Children.Add(scroll);FitPopup(d,scroll);return d;
 }
 static void TimingDialog(){
  ready=false;StackPanel body;var d=Popup(L("Таймер и расписание"),485,out body);
  var duration=NumberField(body,L("Автоостановка через, с"),seconds);
  body.Children.Add(Caption(L("0 — без таймера. Отсчёт начинается с первого нажатия и действует на весь маршрут."),13));
  var use=Switch(body,L("Запустить по местному времени"),scheduled);
  var group=new StackPanel();body.Children.Add(group);
  var clock=new TextBox{Text=clockText,MaxLength=8,FontSize=21,HorizontalContentAlignment=HorizontalAlignment.Center};group.Children.Add(clock);
  var single=Switch(group,L("Только один клик в выбранной точке"),oneClick);
  int mainLoops;
  if(!int.TryParse(Box("Loops").Text,out mainLoops)||mainLoops<0||mainLoops>1000000)mainLoops=1;
  var repeat=NumberField(group,L("Циклы по часам (0 — без конца)"),scheduled?clockLoops:mainLoops);
  var summary=Caption("",13);group.Children.Add(summary);
  var info=Caption("",13);body.Children.Add(info);
  DateTime? preview=planned;
  Action update=()=>{
   group.IsEnabled=use.IsChecked==true;group.Opacity=group.IsEnabled?1:.45;
   duration.IsEnabled=!group.IsEnabled||single.IsChecked!=true;
   repeat.IsEnabled=single.IsChecked!=true;
   summary.Text=single.IsChecked==true?L("Один клик в выбранной точке, затем остановка."):repeat.Text.Trim()=="0"?L("Маршрут повторяется до остановки, таймера или лимита кликов."):L("Маршрут пройдёт указанное число циклов. Интервал и число кликов берутся из точек.");
   try{preview=group.IsEnabled?(DateTime?)NextTime(clock.Text,DateTime.Now):null;info.Text=group.IsEnabled?L("Ближайший запуск   ")+preview.Value.ToString("dd.MM.yyyy   HH:mm:ss"):L("Используется обычная задержка старта.");}
   catch(Exception e){info.Text=e.Message;}
  };
  use.Checked+=delegate{update();};use.Unchecked+=delegate{update();};
  single.Checked+=delegate{update();};single.Unchecked+=delegate{update();};
  repeat.TextChanged+=delegate{update();};clock.TextChanged+=delegate{update();};update();
  body.Children.Add(Caption(L("После применения нажмите «Запустить»")+(Shortcut(1)==""?"":L(" или ")+Hot(1))+L(". Время задаёт начало работы. Кликайте вне окна PointX. Отмена — ")+Hot(2)+".",13));
  var apply=ActionButton(L("Применить"),delegate{
   try{
    bool timed=use.IsChecked==true;
    if(timed)preview=NextTime(clock.Text,DateTime.Now);
    int cycles=clockLoops;
    if(timed){
     if(single.IsChecked!=true)cycles=Num(repeat.Text,0,1000000,L("Циклы по часам"));
     else{
      int existing;
      if(int.TryParse(repeat.Text,out existing)&&existing>=0&&existing<=1000000)cycles=existing;
      else if(!scheduled)cycles=mainLoops;
     }
    }
    if(!timed||single.IsChecked!=true)seconds=Num(duration.Text,0,86400,L("Автоостановка"));
    clockLoops=cycles;
    planned=timed?preview:null;scheduled=timed;oneClick=single.IsChecked==true;if(timed)clockText=clock.Text.Trim();
    d.Close();
   }catch(Exception e){info.Foreground=Brushes.LightPink;info.Text=e.Message;}
  });apply.Background=(Brush)w.Resources["Accent"];body.Children.Add(apply);
  if(extraTest)d.Loaded+=delegate{d.Dispatcher.BeginInvoke(new Action(()=>{VerifySwitch(use);VerifySwitch(single);use.IsChecked=true;clock.Text="20:31";if(dialogTest>=0){single.IsChecked=dialogTest==0;if(dialogTest==2)repeat.Text="3";}apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}));};
  d.ShowDialog();ready=Btn("Run").IsEnabled;TimingLabel();
  if(scheduled)Say(ClockMode()+L(" в ")+clockText+L("   •   Нажмите ")+(Shortcut(1)==""?L("«Запустить»"):Hot(1))+L(" для ожидания"));
 }
 static Window lab;
 static Border pad;
 static TextBlock labInfo,labHits;
 static Button labRun;
 static int hits;
 static Stopwatch labTime=new Stopwatch();
 static void OpenLab(){
  if(!ready){Say(L("Для теста настройте доступную клавишу остановки."));return;}
  StackPanel body;lab=Popup(L("Тестовая площадка"),570,out body);
  body.Children.Add(Caption(L("Точка ")+(list.SelectedIndex+1)+"   •   "+names[current.Key]+L(" кнопка   •   ")+current.Delay+L(" мс   •   удержание ")+current.Hold+L(" мс"),15));
  body.Children.Add(Caption(L("Старт проверяет выбранную точку на этой мишени в течение 5 секунд. Положение курсора изменится. Можно также нажимать вручную. Тест не меняет общую статистику."),13));
  hits=0;labTime.Reset();labHits=Caption(L("Нажмите здесь"),24);labHits.HorizontalAlignment=HorizontalAlignment.Center;labHits.TextAlignment=TextAlignment.Center;
  pad=new Border{Child=labHits,Height=176,Background=(Brush)w.Resources["Selection"],CornerRadius=new CornerRadius(14),Margin=new Thickness(0,10,0,10)};
  pad.MouseDown+=(o,e)=>{
   if(!labTime.IsRunning)labTime.Start();
   hits++;labHits.Text=hits+"  •  "+e.ChangedButton.ToString().Replace("Left",L("Левая")).Replace("Middle",L("Средняя")).Replace("Right",L("Правая"));
   if(job!=null)labInfo.Text=L("Получено ")+hits+"   •   "+labTime.Elapsed.TotalSeconds.ToString("F1")+L(" из 5 с");
   pad.Background=(Brush)w.Resources["Accent"];e.Handled=true;
  };
  pad.MouseUp+=(o,e)=>{pad.Background=(Brush)w.Resources["Selection"];e.Handled=true;};
  body.Children.Add(pad);
  labInfo=Caption(L("Ожидание запуска"),13);body.Children.Add(labInfo);
  labRun=ActionButton(L("▶   Проверить   ")+Shortcut(1),Start);labRun.Background=(Brush)w.Resources["Accent"];body.Children.Add(labRun);
  lab.Closing+=(o,e)=>{if(!closing&&job!=null){e.Cancel=true;Stop();}};
  lab.Deactivated+=delegate{if(job!=null)Stop();};
  if(extraTest)lab.Loaded+=async delegate{
   await Task.Delay(350);
   target=lab;
   current.Hold="55";current.Delay="85";long beforeClicks=allClicks;
   var run=Play();
   await Task.Delay(385);Stop();await run;await Task.Delay(160);
   if(hits<2||held!=0||allClicks!=beforeClicks)Environment.Exit(96);
   target=null;lab.Close();
  };
  lab.ShowDialog();lab=null;pad=null;labInfo=null;labRun=null;labTime.Stop();
 }
 static XY LabPoint(){
  var pt=pad.PointToScreen(new Point(pad.ActualWidth/2,pad.ActualHeight/2));
  var q=new XY{x=(int)pt.X,y=(int)pt.Y};
  if(!lab.IsActive||WindowFromPoint(q)!=new WindowInteropHelper(lab).Handle)throw new Exception(L("Тест остановлен. Мишень перекрыта."));
  return q;
 }
}

partial class PointX {
 static bool extraTest;
 static void ExtraTest(Application app){
  extraTest=true;w.Opacity=0;w.ShowInTaskbar=false;
  w.Loaded+=async delegate{
   await Task.Delay(300);ready=true;
   Btn("FrameClose").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   await Task.Delay(300);
   if(!trayActive||!TrayExists()||w.IsVisible)Environment.Exit(90);
   RestoreMain();await Task.Delay(300);
   if(!w.IsVisible||!trayActive||!TrayExists())Environment.Exit(91);
   TimingDialog();ready=true;
   var day=new DateTime(2026,1,1,20,30,0);
   if(!scheduled||NextTime(clockText,day)!=day.AddMinutes(1)||NextTime(clockText,day.AddHours(1))!=day.AddDays(1).AddMinutes(1))Environment.Exit(92);
   current.Follow=true;current.Count="4";Box("Loops").Text="0";
   clockText=DateTime.Now.AddSeconds(2).ToString("HH:mm:ss");planned=NextTime(clockText,DateTime.Now);
   var test=Play();
   if(runningAt==null||simulated.Count!=0)Environment.Exit(93);
   await test;
   if(simulated.Count!=1||scheduled||runningAt!=null)Environment.Exit(94);
   current.Hold="4000";seconds=1;var timer=Stopwatch.StartNew();
   await Play();
   if(simulated.Count!=2||timer.ElapsedMilliseconds<900||timer.ElapsedMilliseconds>2500)Environment.Exit(95);
   RestoreMain();await Task.Delay(300);
   OpenLab();app.Shutdown(0);
  };
  app.Run(w);
 }
}




partial class PointX {
 static void ClockTest(Application app){
  extraTest=true;w.Opacity=0;w.ShowInTaskbar=false;
  w.Loaded+=async delegate{
   try{
    await Task.Delay(300);ready=true;
    current.Follow=true;current.Count="1";current.Delay="10";Box("Loops").Text="1";
    settings.Tray=true;
    for(int i=0;i<4;i++){
     settings.MinimizeOnPlay=i!=0;
     scheduled=true;oneClick=i!=1;clockLoops=1;
     planned=DateTime.Now.AddMilliseconds(850);
     if(i==3){Btn("FrameClose").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(140);}
     int before=simulated.Count;
     SendMessage(handle,0x312,new IntPtr(8),IntPtr.Zero);
     await Task.Delay(180);
     Require(job!=null&&runningAt.HasValue&&simulated.Count==before,"wait");
     Require(w.IsVisible==(i!=3)&&trayActive&&TrayExists(),"visibility while waiting");
     if(i==2)SendMessage(handle,0x312,new IntPtr(9),IntPtr.Zero);
     await Task.Delay(900);
     Require(job==null&&simulated.Count==before+(i==2?0:1),"result");
     Require(w.IsVisible==(i!=3)&&trayActive&&TrayExists(),"visibility after");
     if(i==3)RestoreMain();
    }
    settings.MinimizeOnPlay=false;
    dialogTest=2;TimingDialog();Require(clockLoops==3,"initial repeat count");
    dialogTest=0;TimingDialog();Require(oneClick&&clockLoops==3,"single reset repeat count");
    dialogTest=1;TimingDialog();Require(!oneClick&&clockLoops==3,"repeat after single");
    for(int mode=0;mode<4;mode++){
     dialogTest=mode;scheduled=false;current.Count="2";Box("Loops").Text=mode==1?"1":"0";
     TimingDialog();ready=true;planned=DateTime.Now.AddMilliseconds(120);
     int start=simulated.Count;var playback=Play();
     await Task.Delay(390);
     int count=simulated.Count-start;
     if(mode==3){Require(job!=null&&count>2,"repeat route");Stop();}
     else Require(job==null&&count==(mode==0?1:mode==1?2:6),"finite route");
     await playback;
    }
    app.Shutdown(0);
   }catch(Exception e){File.WriteAllText("clock-error.txt",e.ToString());app.Shutdown(98);}
  };
  app.Run(w);
 }
}








