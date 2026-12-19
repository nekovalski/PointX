using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32.SafeHandles;
using System.IO.MemoryMappedFiles;

partial class PointX {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
 static extern IntPtr CreateWaitableTimerExW(IntPtr attrs,string name,uint flags,uint access);
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool SetWaitableTimer(SafeWaitHandle timer,ref long ticks,int period,IntPtr callback,IntPtr arg,bool resume);
 sealed class PrecisionTimer:WaitHandle {
  public PrecisionTimer(){
   var h=CreateWaitableTimerExW(IntPtr.Zero,null,2,0x100002);
   SafeWaitHandle=new SafeWaitHandle(h,true);
  }
  long deadline;
  public Task IntervalPause(int ms,int hold,CancellationToken cancel){
   long now=Stopwatch.GetTimestamp();
   long step=(long)ms*Stopwatch.Frequency/1000;
   if(hold!=0||deadline==0||now-deadline>Math.Min(step,Stopwatch.Frequency/500))deadline=now;
   deadline+=step;
   double remaining=(deadline-now)*1000.0/Stopwatch.Frequency;
   return Pause(Math.Max(ms*.25,remaining),cancel);
  }
  public Task Pause(double ms,CancellationToken cancel){
   cancel.ThrowIfCancellationRequested();
   long ticks=-(long)(10000*ms);
   if(SafeWaitHandle.IsInvalid||!SetWaitableTimer(SafeWaitHandle,ref ticks,0,IntPtr.Zero,IntPtr.Zero,false))
    return Task.Delay((int)Math.Ceiling(ms),cancel);
   return Task.Run(delegate{
    WaitHandle.WaitAny(new WaitHandle[]{this,cancel.WaitHandle});
    cancel.ThrowIfCancellationRequested();
   });
  }
 }
 const uint HotkeyMessage=0x0312;
 [StructLayout(LayoutKind.Sequential)]
 struct KeyMessage {
  public IntPtr Window;
  public uint Message;
  public IntPtr Id,Data;
  public uint Time;
  public XY Point;
  public uint Private;
 }
 [DllImport("user32.dll",EntryPoint="PeekMessageW",ExactSpelling=true)]
 static extern bool PeekHotkey(out KeyMessage message,IntPtr window,uint first,uint last,uint flags);
 [DllImport("user32.dll",EntryPoint="PostMessageW",ExactSpelling=true)]
 static extern bool QueueKeyMessage(IntPtr window,uint message,IntPtr id,IntPtr data);
 static bool IsStopKey(int id){return id==9||(id==8&&settings.Toggle);}
 static void CancelPlayback(){
  var active=job;
  ReleaseMouse();
  if(active!=null&&!active.IsCancellationRequested)active.Cancel();
 }
 static void CheckForStop(CancellationToken token){
  token.ThrowIfCancellationRequested();
  // Only process our own WM_HOTKEY messages. A pending toggle must not restart the next run.
  KeyMessage msg;
  while(handle!=IntPtr.Zero&&PeekHotkey(out msg,handle,HotkeyMessage,HotkeyMessage,1)){
   if(IsStopKey(msg.Id.ToInt32())){CancelPlayback();break;}
  }
  token.ThrowIfCancellationRequested();
 }
 static void StopTest(Application app){
  w.ShowInTaskbar=false;w.Opacity=0;w.ShowActivated=false;
  w.Loaded+=async delegate{
   try{
    await Task.Delay(150);ready=true;settings.Toggle=true;current.Follow=true;
    Box("Loops").Text="0";Box("Delay").Text="1";
    foreach(int id in new[]{8,9}){
     simulated.Clear();
     Require(QueueKeyMessage(handle,HotkeyMessage,new IntPtr(id),IntPtr.Zero),"post stop");
     await Play();
     Require(simulated.Count==0&&job==null,"stop pending before click");
     foreach(string hold in new[]{"0","10000"}){
      Box("Hold").Text=hold;
      var playback=Play();
      await Task.Delay(100);
      int before=simulated.Count;
      var timer=Stopwatch.StartNew();
      Require(QueueKeyMessage(handle,HotkeyMessage,new IntPtr(id),IntPtr.Zero),"post hotkey");
      await playback;
      Require(simulated.Count==before&&held==0&&job==null,"extra click");
      File.AppendAllText("stop-test.txt","F"+id+" hold="+hold+" ms; extra=0; finished in "+timer.Elapsed.TotalMilliseconds.ToString("F2")+" ms"+Environment.NewLine);
     }
    }
    app.Shutdown(0);
   }catch(Exception e){File.AppendAllText("stop-test.txt",e.ToString());app.Shutdown(112);}
  };
  app.Run(w);
 }
 static Mutex instance;
 static EventWaitHandle activate;
 static RegisteredWaitHandle activation;
 static bool SingleInstance(string file){
  bool created;
  instance=new Mutex(false,@"Local\PointX.Main.07",out created);
  activate=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\PointX.Show.07");
  if(!created){
   if(file==null)activate.Set();
   else if(!ForwardProfile(file)){activate.Set();Environment.ExitCode=2;}
   return false;
  }
  return true;
 }
 static void ListenForInstance(){
  if(activate==null)return;
  Task.Run((Func<Task>)ReceiveProfiles);
  activation=ThreadPool.RegisterWaitForSingleObject(activate,delegate(object state,bool timeout){
   w.Dispatcher.BeginInvoke(new Action(delegate{
    if(closing)return;
    if(lab!=null){lab.Activate();return;}
    foreach(Window child in w.OwnedWindows)if(child.IsVisible){child.Activate();return;}
    RestoreMain();
   }));
  },null,Timeout.Infinite,false);
 }
 static bool IsUpgrade(string path,string here){
  if(String.IsNullOrEmpty(path)||!String.Equals(Path.GetDirectoryName(path),Path.GetDirectoryName(here),StringComparison.OrdinalIgnoreCase))return false;
  string previous=Path.GetFileNameWithoutExtension(path),next=Path.GetFileNameWithoutExtension(here);
  Version a,b;
  return previous.StartsWith("PointX-",StringComparison.OrdinalIgnoreCase)&&next.StartsWith("PointX-",StringComparison.OrdinalIgnoreCase)
   &&Version.TryParse(previous.Substring(7),out a)&&Version.TryParse(next.Substring(7),out b)&&b>a;
 }
 static void RefreshStartup(){
  try{
   if(IsUpgrade(StartupPath(ReadStartup()),typeof(PointX).Assembly.Location))WriteStartup(StartupCommand());
  }catch(Exception e){Say(L("Не удалось обновить автозапуск. ")+e.Message);}
 }
 static void ValidateProfile(Profile a,bool loading=false){
  if(a==null||a.Steps==null||a.Steps.Count==0)throw new Exception(L("Профиль не содержит точек"));
  if(a.AutoStop<0||a.AutoStop>86400)throw new Exception(L("Неверное время автоостановки"));
  Num(a.Loops,0,1000000,L("Циклы"));Num(a.Wait,0,3600,L("Старт"));
  for(int i=0;i<a.Steps.Count;i++){
   try{
    var s=a.Steps[i];
    if(s==null||s.Key<0||s.Key>2)throw new Exception(L("Неверная кнопка мыши"));
    if(!s.Follow){if(loading)Coordinates(s);else Position(s);}
    Num(s.Count,1,100000,L("Клики"));Num(s.Hold,0,3600000,L("Удержание"));Interval(s);
   }catch(Exception e){throw new Exception(L("Точка ")+(i+1)+". "+e.Message);}
  }
 }
 static void AtomicWrite(string path,string content){
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(tmp,content);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static DateTime? planned;
 static long checkpoint;
 static bool testGuard;
 static Process guard;
 static MemoryMappedFile shared;
 static MemoryMappedViewAccessor buttonState;
 static void GuardProcess(int id,string nonce){
  try{
   using(var owner=Process.GetProcessById(id)){
    if(owner.MainModule.FileName!=typeof(PointX).Assembly.Location)return;
    using(var map=MemoryMappedFile.OpenExisting(nonce))
    using(var view=map.CreateViewAccessor())
    using(var signal=EventWaitHandle.OpenExisting(nonce+".ready")){
     signal.Set();
     owner.WaitForExit();
     uint down=view.ReadUInt32(0);
     if(down==2||down==8||down==32)mouse_event(down*2,0,0,0,UIntPtr.Zero);
    }
   }
  }catch(Exception){}
 }
 static bool NeedsGuard(Step step){
  int hold;return int.TryParse(step.Hold,out hold)&&hold>0&&hold<=3600000;
 }
 static async void WarmGuard(){
  if(testing||closing||job!=null||guardStartup!=null&&!guardStartup.IsCompleted)return;
  try{await EnsureGuard();}catch(Exception){/* Play retries and reports a failed handshake before any press. */}
 }
 static Task guardStartup;
 static async Task EnsureGuard(CancellationToken token=default(CancellationToken)){
  if(testing&&!testGuard)return;
  token.ThrowIfCancellationRequested();
  if(guardStartup==null||guardStartup.IsCompleted&&(guardStartup.IsFaulted||guard==null||guard.HasExited))
   guardStartup=StartGuard();
  // A cancelled run leaves the handshake available to the next run.
  var startup=guardStartup;
  var stopped=new TaskCompletionSource<bool>();
  using(token.Register(()=>stopped.TrySetResult(true))){
   await Task.WhenAny(startup,stopped.Task);
   token.ThrowIfCancellationRequested();
   await startup;
  }
 }
 static async Task StartGuard(){
  if(buttonState!=null)buttonState.Dispose();
  if(shared!=null)shared.Dispose();
  string name=@"Local\PointX.Hold."+Guid.NewGuid().ToString("N");
  shared=MemoryMappedFile.CreateNew(name,4);
  buttonState=shared.CreateViewAccessor();
  using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,name+".ready")){
   guard=Process.Start(new ProcessStartInfo(typeof(PointX).Assembly.Location,"--release-guard "+Process.GetCurrentProcess().Id+" "+name){
    UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
   if(!await Task.Run(()=>signal.WaitOne(2500))||guard.HasExited)throw new Exception(L("Защита удержания недоступна"));
  }
 }
}

partial class PointX {
 static void Require(bool ok,string detail){
  if(!ok)throw new Exception(detail);
 }
 static async Task CheckReliability(){
  var report=new System.Collections.Generic.List<string>();
  var dir=Path.Combine(Path.GetTempPath(),"PointX-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  var file=Path.Combine(dir,"profile.json");
  try{
   ready=true;
   Require(placeholder&&!Btn("Copy").IsEnabled,"empty point must not be copied");
   Box("Delay").Text="25";Capture();
   Require(p.Steps.Count==1&&current.X!=""&&current.Delay=="25","F7");
   report.Add("F7 after delay: one valid point");
   var first=list.Items[0];
   Capture();Require(list.Items[0]==first,"F7 rebuilt an existing row");
   list.SelectedIndex=-1;
   Require(list.SelectedIndex==1&&current==p.Steps[1],"route selection lost");
   DeletePoint();Require(p.Steps.Count==1&&current==p.Steps[0],"delete after deselect");
   Check("Vary").IsChecked=true;Require(current.Vary,"vary toggle");
   Check("Vary").IsChecked=false;Require(!current.Vary,"vary toggle off");
   Require(IsUpgrade("PointX-0.8.8.exe","PointX-0.8.9.exe")&&!IsUpgrade("PointX-1.0.0.exe","PointX-0.8.9.exe"),"startup upgrade");
   Require(StartupPath(StartupCommand())==typeof(PointX).Assembly.Location,"startup entry");
   report.Add("Selection, row reuse, switch state and startup paths passed");
   var now=new DateTime(2026,12,13,20,31,0);
   Require(NextTime("20:31",now.AddMilliseconds(830))==now,"exact second");
   Require(NextTime("20:31",now.AddSeconds(1))==now.AddDays(1),"next day");
   scheduled=true;planned=now;seconds=60;
   AtomicWrite(file,json.Serialize(p));LoadProfile(file);
   Require(!scheduled&&!planned.HasValue&&seconds==0,"profile timer");
   p.AutoStop=3;AtomicWrite(file,json.Serialize(p));LoadProfile(file);Require(seconds==3,"profile auto-stop");seconds=0;
   foreach(string bad in new[]{"{}","{\"Steps\":[{}]}","{\"Steps\":[{\"Follow\":true,\"Hold\":\"-3\"}]}","{\"Steps\":[{\"Follow\":true,\"Delay\":\"0\"}]}"}){
    bool rejected=false;try{ValidateProfile(json.Deserialize<Profile>(bad));}catch(Exception){rejected=true;}
    Require(rejected,"invalid profile");
   }
   report.Add("Clock boundary, profile reset and invalid profiles passed");
   current.Follow=true;current.Count="41";current.Delay="1";Box("Loops").Text="1";
   for(int i=0;i<3;i++){
    simulated.Clear();var sw=Stopwatch.StartNew();await Play();
    Require(simulated.Count==41,"timing");
    report.Add("40 x 1 ms: "+sw.Elapsed.TotalMilliseconds.ToString("F2")+" ms");
   }
   scheduled=true;oneClick=true;planned=DateTime.Now.AddMilliseconds(30);
   current.Delay="";current.Count="";simulated.Clear();await Play();
   Require(simulated.Count==1,"unused fields block a single click");
   current.Delay="1";current.Count="41";
   scheduled=true;planned=DateTime.Now.AddSeconds(-5);simulated.Clear();
   await Play();Require(simulated.Count==0&&job==null,"expired clock");
   lab=new Window();labRun=new System.Windows.Controls.Button();labInfo=new System.Windows.Controls.TextBlock();
   pad=new System.Windows.Controls.Border();await Play();
   Require(!labInfo.Text.StartsWith(L("Получено"))&&labInfo.Text.Length>0,"lab diagnostic");
   lab=null;pad=null;labInfo=null;labRun=null;
   report.Add("Missed launch rejected, lab diagnostic retained");
   AtomicWrite(file,"first");AtomicWrite(file,"second");
   Require(File.ReadAllText(file)=="second","atomic save");
   testGuard=true;await EnsureGuard();Require(guard!=null&&!guard.HasExited,"guard");report.Add("Hold guard connected");
   File.WriteAllLines("timing-report.txt",report);
  }finally{if(File.Exists(file))File.Delete(file);Directory.Delete(dir);}
 }
}



