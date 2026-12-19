using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

partial class PointX {
 static string savedRoute;
 static string RouteSnapshot(){
  return json.Serialize(new {p.Steps,Loops=Box("Loops").Text,Wait=Box("Wait").Text,AutoStop=seconds});
 }
 static void RememberProfile(){savedRoute=RouteSnapshot();}
 static bool CanReplaceProfile(){
  if(!w.IsLoaded||testing||(!scheduled&&savedRoute==RouteSnapshot()))return true;
  return Notice(L("Открыть другой профиль?"),L("Несохранённые изменения и расписание будут потеряны. Чтобы вернуться к текущему маршруту, нажмите «Отмена»."),false,L("Открыть"));
 }
 static string ProfilePipe(){
  return "PointX.Profile."+System.Diagnostics.Process.GetCurrentProcess().SessionId+"."+WindowsIdentity.GetCurrent().User.Value;
 }
 const int MaxPathBytes=65536;
 static bool ForwardProfile(string file){
  try{
   var data=Encoding.UTF8.GetBytes(Path.GetFullPath(file));
   if(data.Length>MaxPathBytes)return false;
   using(var pipe=new NamedPipeClientStream(".",ProfilePipe(),PipeDirection.Out,PipeOptions.None,TokenImpersonationLevel.Identification)){
    pipe.Connect(2500);
    pipe.Write(data,0,data.Length);
   }
   return true;
  }catch(Exception){return false;}
 }
 static async Task<string> ReadRequest(NamedPipeServerStream pipe){
  var buffer=new byte[MaxPathBytes+1];
  int length=0;
  while(length<=MaxPathBytes){
   var read=pipe.ReadAsync(buffer,length,buffer.Length-length);
   if(await Task.WhenAny(read,Task.Delay(3000))!=read)return null;
   int count=await read;
   if(count==0)break;
   length+=count;
  }
  return length>0&&length<=MaxPathBytes?Encoding.UTF8.GetString(buffer,0,length):null;
 }
 static async Task ReceiveProfiles(){
  var acl=new PipeSecurity();
  acl.SetAccessRuleProtection(true,false);
  acl.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
  while(!closing){
   try{
    string path;
    using(var pipe=new NamedPipeServerStream(ProfilePipe(),PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,MaxPathBytes,0,acl)){
     await pipe.WaitForConnectionAsync();
     path=await ReadRequest(pipe);
    }
    if(!String.IsNullOrEmpty(path)&&Path.IsPathRooted(path)&&!closing)
     await w.Dispatcher.InvokeAsync(()=>OpenIncoming(path));
    continue;
   }catch(IOException){}
   catch(UnauthorizedAccessException){return;}
   await Task.Delay(250);
  }
 }
 static bool profileDialog;
 static void OpenIncoming(string path){
  if(closing)return;
  foreach(Window child in w.OwnedWindows)if(child.IsVisible){child.Activate();return;}
  if(job!=null||recording||overlay!=null||lab!=null||noticeOpen||profileDialog||!w.IsEnabled){
   Say(L("Профиль не открыт. Завершите текущее действие и откройте файл ещё раз."));
   return;
  }
  bool previous=ready;ready=false;profileDialog=true;
  try{
   if(mini!=null)mini.Close();
   RestoreMain();
   LoadProfile(path);
  }finally{profileDialog=false;ready=previous;}
 }
}
