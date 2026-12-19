using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class PointX {
 static bool noticeOpen;
 static int noticeTest;
 static bool Notice(string heading,string message,bool reset=false,string action=null){
  if(noticeOpen)return false;
  var owner=lab??mini??w;
  StackPanel body;
  var d=Popup("PointX",428,out body,owner);
  d.Title="PointX   /   "+heading;
  if(owner.IsVisible&&owner.WindowState!=WindowState.Minimized)d.WindowStartupLocation=WindowStartupLocation.CenterOwner;
  d.Background=(Brush)w.Resources["Back"];
  var shell=(StackPanel)d.Content;
  var bar=(DockPanel)shell.Children[0];
  var brand=(TextBlock)bar.Children[1];
  brand.FontSize=14;brand.Margin=new Thickness(9,0,0,0);
  bar.Children.Insert(1,new Image{Source=w.Icon,Width=20,Height=20,Margin=new Thickness(22,0,0,0)});
  var row=new DockPanel{Margin=new Thickness(0,9,0,14)};
  string hue=reset?"#FFA5B5":"#FFD28B";
  row.Children.Add(new Border{
   Background=ColorOf(reset?"#24FF6688":"#23FFB64E"),CornerRadius=new CornerRadius(14),
   Width=44,Height=44,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,0,14,0),
   Child=new TextBlock{Text=reset?"\uE777":"\uE7BA",FontFamily=new FontFamily("Segoe MDL2 Assets"),
    Foreground=ColorOf(hue),FontSize=21,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
  var copy=new StackPanel();row.Children.Add(copy);
  var title=Caption(heading,19);title.Margin=new Thickness(0,0,0,6);copy.Children.Add(title);
  var text=Caption(message,14);text.Foreground=ColorOf("#CBCBD9");text.LineHeight=21;
  text.Margin=new Thickness(0);copy.Children.Add(new ScrollViewer{Content=text,MaxHeight=195,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  body.Children.Add(row);
  if(reset){
   var stats=Caption(Find<TextBlock>("Stats").Text,14);
   stats.HorizontalAlignment=HorizontalAlignment.Center;stats.Margin=new Thickness(0);
   body.Children.Add(new Border{Background=(Brush)w.Resources["Surface"],CornerRadius=new CornerRadius(10),
    BorderBrush=(Brush)w.Resources["Outline"],BorderThickness=new Thickness(1),Padding=new Thickness(12,10,12,10),Child=stats});
  }
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,6,0,0)};
  body.Children.Add(buttons);
  bool accepted=false,ask=reset||action!=null;
  var safe=ActionButton(ask?L("Отмена"):L("Понятно"),()=>d.Close());
  safe.IsDefault=true;safe.Width=110;safe.Margin=new Thickness(0,8,0,0);
  if(!ask)safe.Background=(Brush)w.Resources["Accent"];
  buttons.Children.Add(safe);
  var confirm=ActionButton(action??L("Сбросить"),()=>{accepted=true;d.Close();});
  if(ask){
   confirm.Background=reset?ColorOf("#B93855"):(Brush)w.Resources["Accent"];confirm.Width=112;confirm.Margin=new Thickness(8,8,0,0);buttons.Children.Add(confirm);
  }
  d.PreviewKeyDown+=(a,e)=>{if(e.Key==Key.Escape){e.Handled=true;d.Close();}};
  d.Loaded+=delegate{
   safe.Focus();Animate(body);
   if(noticeTest!=0)d.Dispatcher.BeginInvoke(new Action(delegate{
    shell.UpdateLayout();
    if(noticeTest<3){
     int width=(int)Math.Ceiling(shell.ActualWidth),height=(int)Math.Ceiling(shell.ActualHeight);
     var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
     var bg=new DrawingVisual();
     using(var dc=bg.RenderOpen()){dc.DrawRectangle(d.Background,null,new Rect(0,0,width,height));}
     image.Render(bg);image.Render(shell);
     var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
     using(var file=File.Create(reset?"Reset-preview.png":"Warning-preview.png"))png.Save(file);
    }
    if(noticeTest==4)d.Close();
    else (noticeTest==3?confirm:safe).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   }));
  };
  noticeOpen=true;
  try{d.ShowDialog();return accepted;}
  finally{noticeOpen=false;}
 }
 static void NoticeTest(Application app){
  w.ShowInTaskbar=false;w.Opacity=0;w.ShowActivated=false;
  w.Loaded+=delegate{w.Dispatcher.BeginInvoke(new Action(delegate{
   settings.Theme=14;Theme();
   noticeTest=1;Notice(L("Проверьте настройки"),L("Укажите обе координаты"));
   allClicks=1672;allMs=112000;UpdateStats();
   for(noticeTest=2;noticeTest<=4;noticeTest++){
    if(Notice(L("Сбросить статистику?"),L("Время работы и количество кликов обнулятся. Отменить сброс не получится."),true)!=(noticeTest==3))Environment.Exit(78);
   }
   app.Shutdown(0);
  }));};
  app.Run(w);
 }
}
