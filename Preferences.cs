using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Collections.Generic;

partial class PointX {
 static string[] commands={"Добавить точку","Запустить","Остановить","Начать или завершить запись"};
 static Step NewPoint(bool first){
  return new Step{Count=settings.Clicks.ToString(),Key=settings.Button,Delay=settings.Delay.ToString(),MaxMs=Math.Max(900,settings.Delay).ToString(),Follow=first&&settings.Follow};
 }
 static void RunCaption(bool busy){
  string key=Shortcut(busy?2:1);
  Btn("Run").Content=(busy?L("■   Стоп"):L("▶   Запустить"))+(key.Length>0&&key.Length<=9?"    "+key:"");
  Btn("Run").ToolTip=key;
 }
 static void ReadSettings(){
  try{
   var s=json.Deserialize<Settings>(File.ReadAllText(config));
   if(Array.TrueForAll(s.Keys,k=>k>=1&&k<=11))for(int i=0;i<s.Keys.Length;i++)s.Keys[i]+=111;
   if(s.Theme>=0&&s.Theme<palette.Length&&s.AccentIndex>=0&&s.AccentIndex<=palette.Length&&s.Keys.Length==4&&new HashSet<int>(s.Keys).Count==4&&Array.TrueForAll(s.Keys,Allowed)
      &&s.Delay>=1&&s.Delay<=3600000&&s.Wait>=0&&s.Wait<=3600&&s.Loops>=0&&s.Loops<=1000000&&s.Opacity>=35&&s.Opacity<=100
      &&s.Size>=24&&s.Size<=60&&s.MarkerOpacity>=25&&s.MarkerOpacity<=100&&s.Corner>=0&&s.Corner<=3
      &&s.Clicks>=1&&s.Clicks<=100000&&s.Button>=0&&s.Button<=2&&s.Speed>=50&&s.Speed<=200
      &&s.RecordDelay>=1&&s.RecordDelay<=3600000&&s.Limit>=0&&s.Limit<=9999999)settings=s;
  }catch(Exception){}
 }
 static bool Allowed(int code){
  int vk=code&255;
  return code>=8&&code<2048&&vk>=8&&vk<255&&vk!=27&&vk!=123&&vk!=91&&vk!=92&&vk!=93&&
   !(vk>=16&&vk<=18)&&!(vk>=160&&vk<=165)&&vk!=229&&vk!=231&&KeyInterop.KeyFromVirtualKey(vk)!=Key.None;
 }
 static string KeyName(int code){
  int vk=code&255,mods=code>>8;
  string name=KeyInterop.KeyFromVirtualKey(vk).ToString();
  if(vk>=48&&vk<=57)name=((char)vk).ToString();
  if(vk==13)name="Enter";if(vk==8)name="Backspace";if(vk==32)name=L("Пробел");
  return ((mods&2)!=0?"Ctrl + ":"")+((mods&1)!=0?"Alt + ":"")+((mods&4)!=0?"Shift + ":"")+name;
 }
 static TextBlock Caption(string text,int size=14){
  return new TextBlock{Text=text,FontSize=size,FontWeight=size>15?FontWeights.SemiBold:FontWeights.Normal,
   TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,Foreground=size<14?ColorOf("#B6B7CC"):Brushes.White,Margin=new Thickness(0,4,0,6)};
 }
 static CheckBox Switch(StackPanel panel,string title,bool value){
  var c=new CheckBox{Content=title,IsChecked=value,Margin=new Thickness(0,8,0,8)};
  panel.Children.Add(c);return c;
 }
 static TextBox NumberField(StackPanel panel,string title,int value){
  var row=new DockPanel{Margin=new Thickness(0,4,0,4)};panel.Children.Add(row);
  var field=new TextBox{Width=94,Text=value.ToString(),MaxLength=7};
  DockPanel.SetDock(field,Dock.Right);row.Children.Add(field);row.Children.Add(Caption(title));return field;
 }
 static void MoveSlider(Slider slider,double value,bool animate){
  double from=slider.Value;
  value=Math.Max(slider.Minimum,Math.Min(slider.Maximum,value));
  slider.BeginAnimation(Slider.ValueProperty,null);
  slider.Value=value;
  if(!animate||Math.Abs(value-from)<.5)return;
  var motion=new System.Windows.Media.Animation.DoubleAnimation(from,value,TimeSpan.FromMilliseconds(210)){
   EasingFunction=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut},
   FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop};
  slider.BeginAnimation(Slider.ValueProperty,motion);
 }
 static int SliderTarget(Slider slider){return (int)Math.Round((double)slider.GetAnimationBaseValue(Slider.ValueProperty));}
 static Slider RangeControl(StackPanel page,string title,int min,int max,int initial,int reset,string unit,Action<int> change){
  var header=new DockPanel{Margin=new Thickness(0,2,0,0)};
  var value=new TextBlock{FontWeight=FontWeights.SemiBold,FontSize=13,HorizontalAlignment=HorizontalAlignment.Center};
  var badge=new Border{Child=value,CornerRadius=new CornerRadius(8),Width=70,Padding=new Thickness(0,3,0,3)};
  badge.SetResourceReference(Border.BackgroundProperty,"Selection");DockPanel.SetDock(badge,Dock.Right);
  header.Children.Add(badge);header.Children.Add(Caption(title,14));page.Children.Add(header);
  var slider=new Slider{Style=(Style)w.Resources["PointXSlider"],Minimum=min,Maximum=max,SmallChange=1,LargeChange=10,Value=initial,IsSnapToTickEnabled=false};
  System.Windows.Automation.AutomationProperties.SetName(slider,title);
  slider.ToolTip=L("Стрелки — шаг 1")+unit+L(". Двойной щелчок — вернуть ")+reset+unit+".";
  Action display=()=>{value.Text=Math.Round(slider.Value)+unit;change(SliderTarget(slider));};
  slider.ValueChanged+=delegate{display();};display();
  double offset=0,anchor=0;bool dragging=false;
  Func<double,double> position=x=>min+(max-min)*(x-13-offset)/Math.Max(1,slider.ActualWidth-26);
  slider.PreviewMouseLeftButtonDown+=(sender,e)=>{
   e.Handled=true;slider.Focus();
   anchor=e.GetPosition(slider).X;
   if(e.ClickCount==2){MoveSlider(slider,reset,true);display();return;}
   double center=13+(slider.ActualWidth-26)*(slider.Value-min)/(max-min);
   offset=Math.Abs(anchor-center)<=10?anchor-center:0;
   dragging=slider.CaptureMouse();
   if(offset==0){MoveSlider(slider,Math.Round(position(anchor)),true);display();}
  };
  slider.PreviewMouseMove+=(sender,e)=>{
   if(!dragging||e.LeftButton!=MouseButtonState.Pressed)return;
   double x=e.GetPosition(slider).X;
   if(Math.Abs(x-anchor)<1)return;
   anchor=x;MoveSlider(slider,position(x),false);e.Handled=true;
  };
  slider.PreviewMouseLeftButtonUp+=(sender,e)=>{
   if(!dragging)return;
   slider.ReleaseMouseCapture();dragging=false;e.Handled=true;
  };
  slider.LostMouseCapture+=delegate{dragging=false;};
  slider.PreviewKeyDown+=delegate{MoveSlider(slider,Math.Round(slider.Value),false);};
  page.Children.Add(slider);return slider;
 }
 static Panel Choices(StackPanel page,string[] options,int selected,Action<int> change){
  var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=options.Length};page.Children.Add(row);
  Action paint=()=>{for(int j=0;j<options.Length;j++)((Button)row.Children[j]).SetResourceReference(Button.BackgroundProperty,j==selected?"Accent":"Neutral");};
  for(int j=0;j<options.Length;j++){int k=j;var b=ActionButton(options[j],()=>{selected=k;change(k);paint();});b.Padding=new Thickness(4,10,4,10);row.Children.Add(b);}paint();return row;
 }
 static void Preferences(){
  ready=false;Unbind();
  var draft=json.Deserialize<Settings>(json.Serialize(settings));
  var d=PanelWindow(L("PointX   /   Настройки"),Math.Min(880,(int)SystemParameters.WorkArea.Width-16));
  d.Owner=w;d.MaxHeight=SystemParameters.WorkArea.Height-20;
  d.SizeToContent=SizeToContent.Manual;d.Height=Math.Min(620,d.MaxHeight);
  d.WindowStyle=WindowStyle.None;d.SetResourceReference(Window.BackgroundProperty,"Back");
  System.Windows.Shell.WindowChrome.SetWindowChrome(d,new System.Windows.Shell.WindowChrome{
   CaptionHeight=46,GlassFrameThickness=new Thickness(0),ResizeBorderThickness=new Thickness(0),
   CornerRadius=new CornerRadius(14),UseAeroCaptionButtons=false});
  var outer=new DockPanel();d.Content=outer;
  Action fit=delegate{
   var area=WorkArea(d);
   d.MaxHeight=Math.Max(260,area.Height-20);
   d.Width=Math.Min(880,Math.Max(320,area.Width-16));d.Height=Math.Min(620,d.MaxHeight);
   double scale=Math.Min(1,Math.Min(d.Width/864,d.Height/520));
   outer.LayoutTransform=new ScaleTransform(scale,scale);
  };
  TrackArea(d,fit);
  var bar=new DockPanel{Height=46,Background=ColorOf("#26000000")};
  DockPanel.SetDock(bar,Dock.Top);outer.Children.Add(bar);
  var close=new Button{Content="\uE8BB",Tag="close",ToolTip=L("Закрыть"),Style=(Style)w.Resources["FrameButton"],Margin=new Thickness(0,0,8,0)};
  close.Click+=delegate{d.Close();};DockPanel.SetDock(close,Dock.Right);bar.Children.Add(close);
  var mark=new System.Windows.Shapes.Ellipse{Width=9,Height=9,Fill=(Brush)w.Resources["Accent"],Margin=new Thickness(24,0,10,0)};
  mark.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"Accent");bar.Children.Add(mark);bar.Children.Add(Caption(L("PointX   /   Настройки"),15));
  var footer=new DockPanel{Margin=new Thickness(22,10,18,14)};DockPanel.SetDock(footer,Dock.Bottom);outer.Children.Add(footer);
  var menu=new StackPanel{Width=206,Margin=new Thickness(15,18,12,0)};
  DockPanel.SetDock(menu,Dock.Left);outer.Children.Add(menu);
  var card=new Border{Margin=new Thickness(0,16,20,0),CornerRadius=new CornerRadius(16),Background=(Brush)w.Resources["Surface"],Padding=new Thickness(22,12,12,12)};
  card.SetResourceReference(Border.BackgroundProperty,"Surface");outer.Children.Add(card);
  var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(0,0,10,0)};
  card.Child=scroll;
  var left=new StackPanel();var right=new StackPanel();var control=new StackPanel();
  var record=new StackPanel();var look=new StackPanel();var panel=new StackPanel();
  var system=new StackPanel();
  var pages=new[]{left,control,right,record,look,panel,system};
  string[] titles={L("Горячие клавиши"),L("Запуск и остановка"),L("Новые маршруты"),L("Запись мыши"),L("Оформление"),L("Панель и маркеры"),L("Система")+" / Language"};
  string[] icons={"\uE765","\uE768","\uE707","\uE7C8","\uE790","\uE8A7","\uE770"};
  var nav=new List<Button>();
  var message=Caption(L("Изменения вступят в силу после применения."),13);
  Action<int> show=i=>{
   scroll.Content=pages[i];scroll.ScrollToTop();
   for(int k=0;k<nav.Count;k++)if(k==i)nav[k].SetResourceReference(Button.BackgroundProperty,"Selection");else nav[k].Background=Brushes.Transparent;
   Animate(pages[i]);
  };
  for(int n=0;n<titles.Length;n++){
   int idx=n;
   var b=ActionButton("",()=>show(idx));b.Padding=new Thickness(6,13,6,13);
   var line=new StackPanel{Orientation=Orientation.Horizontal,Width=176};
   line.Children.Add(new TextBlock{Text=icons[n],Width=28,FontFamily=new FontFamily("Segoe MDL2 Assets"),VerticalAlignment=VerticalAlignment.Center});
   line.Children.Add(new TextBlock{Text=titles[n]});b.Content=line;
   nav.Add(b);menu.Children.Add(b);
  }
  show(0);
  left.Children.Add(Caption(L("Горячие клавиши"),21));
  left.Children.Add(Caption(L("Нажмите кнопку справа, затем клавишу или сочетание с Ctrl, Alt, Shift. Esc отменяет назначение."),13));
  var buttons=new List<Button>();
  int active=-1;
  var note=Caption("",13);note.MinHeight=40;
  Action<int> listen=i=>{
   active=i;
   for(int j=0;j<buttons.Count;j++){
    var btn=buttons[j];
    btn.Content=i==j?L("Нажмите клавишу…"):KeyName(draft.Keys[j]);
    btn.SetResourceReference(Button.BackgroundProperty,i==j?"Accent":"Selection");
    btn.ToolTip=L("Изменить • ")+L(commands[j]);
    if(i==j)Animate(btn);
   }
   note.Foreground=ColorOf("#C9C6DE");
   note.Text=i<0?L("Клавиши работают во всех приложениях. Для букв лучше использовать сочетания."):L("Ожидание ввода   •   Esc для отмены");
  };
  Action<string> warn=msg=>{message.Foreground=Brushes.LightPink;message.Text=msg;scroll.ScrollToTop();};
  foreach(var item in nav)item.Click+=delegate{listen(-1);message.Text=L("Изменения вступят в силу после применения.");message.Foreground=ColorOf("#B6B7CC");};
  Action<int> assign=code=>{
   if(active<0)return;
   if(!Allowed(code)){warn(L("Эта клавиша недоступна. Выберите другую."));return;}
   int other=Array.IndexOf(draft.Keys,code);
   if(other>=0&&other!=active){warn(KeyName(code)+L(" уже назначена на «")+L(commands[other])+L("». Выберите другую."));return;}
   draft.Keys[active]=code;listen(-1);
  };
  for(int j=0;j<4;j++){
   int index=j;
   var row=new DockPanel{Margin=new Thickness(0,3,0,3)};left.Children.Add(row);
   var key=ActionButton("",()=>listen(active==index?-1:index));key.Width=202;key.Padding=new Thickness(4,12,4,12);
   key.FontWeight=FontWeights.SemiBold;key.FontSize=13;
   buttons.Add(key);DockPanel.SetDock(key,Dock.Right);row.Children.Add(key);row.Children.Add(Caption(L(commands[j])));
  }
  left.Children.Add(note);
  var reset=ActionButton(L("Вернуть F7, F8, F9 и F6"),()=>{draft.Keys=new Settings().Keys;listen(-1);});
  reset.HorizontalAlignment=HorizontalAlignment.Left;left.Children.Add(reset);
  listen(-1);
  control.Children.Add(Caption(L("Запуск и остановка"),21));
  control.Children.Add(Caption(L("Ограничение действует на весь запуск, включая все точки и циклы. Ноль отключает лимит."),13));
  var limit=NumberField(control,L("Лимит кликов за запуск"),draft.Limit);
  var toggle=Switch(control,L("Повторное нажатие «Запустить» останавливает клики"),draft.Toggle);
  right.Children.Add(Caption(L("Новые маршруты"),21));
  right.Children.Add(Caption(L("Эти значения не меняют открытый маршрут."),13));
  var delay=NumberField(right,L("Интервал точек, мс"),draft.Delay);
  var wait=NumberField(right,L("Старт через, с"),draft.Wait);
  var loops=NumberField(right,L("Циклы (0 — без конца)"),draft.Loops);
  var follow=Switch(right,L("Сразу следовать за курсором"),draft.Follow);
  var clicks=NumberField(right,L("Кликов в новой точке"),draft.Clicks);
  right.Children.Add(Caption(L("Кнопка мыши по умолчанию"),15));
  Choices(right,names,draft.Button,i=>draft.Button=i);
  record.Children.Add(Caption(L("Запись мыши"),21));
  record.Children.Add(Caption(L("Левая кнопка записывается всегда. Выберите дополнительные кнопки."),13));
  var recRight=Switch(record,L("Правая кнопка"),draft.RecordRight);
  var recMiddle=Switch(record,L("Средняя кнопка"),draft.RecordMiddle);
  record.Children.Add(Caption(L("Паузы между кликами"),18));
  var timing=Switch(record,L("Сохранять реальные паузы"),draft.KeepTiming);
  var recDelay=NumberField(record,L("Базовая пауза, мс"),draft.RecordDelay);
  record.Children.Add(Caption(L("При записи реальных пауз базовая пауза применяется только к последней точке. Иначе она задаётся для всех кликов."),13));
  look.Children.Add(Caption(L("Оформление"),21));
  look.Children.Add(Caption(L("Выберите тему для предпросмотра. «Отмена» вернёт прежнее оформление."),13));
  var themes=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};look.Children.Add(themes);
  var accents=new System.Windows.Controls.Primitives.UniformGrid{Columns=16,Margin=new Thickness(0,0,0,6)};
  var checks=new List<TextBlock>();
  var accentTitle=Caption("",15);
  Action paint=()=>{
   for(int j=0;j<checks.Count;j++)checks[j].Text=draft.Theme==j?"✓":"";
   for(int j=0;j<accents.Children.Count;j++)((Button)accents.Children[j]).Content=j==draft.AccentIndex?"✓":j==0?L("А"):"";
   accentTitle.Text=L("Акцент   ·   ")+(draft.AccentIndex==0?L("По теме"):L(palette[draft.AccentIndex-1][0]));
  };
  Action preview=()=>{ApplyPalette(draft);paint();};
  for(int i=0;i<palette.Length;i++){
   int idx=i;var colors=palette[i];
   var b=ActionButton("",()=>{draft.Theme=idx;preview();});
   b.Background=new LinearGradientBrush(Tone(colors[4]),Tone(colors[2]),0);
   b.Margin=new Thickness(3);b.Padding=new Thickness(6,7,6,7);
   var row=new DockPanel{Width=150};
   var dot=new System.Windows.Shapes.Ellipse{Width=16,Height=16,Fill=ColorOf(colors[1]),Stroke=ColorOf("#70FFFFFF"),Margin=new Thickness(0,0,9,0)};
   row.Children.Add(dot);
   var tick=new TextBlock{Width=16,FontWeight=FontWeights.Bold};DockPanel.SetDock(tick,Dock.Right);row.Children.Add(tick);checks.Add(tick);
   row.Children.Add(new TextBlock{Text=L(colors[0]),FontSize=13});b.Content=row;b.ToolTip=L(colors[0]);
   System.Windows.Automation.AutomationProperties.SetName(b,L(colors[0]));themes.Children.Add(b);
  }
  look.Children.Add(accentTitle);look.Children.Add(accents);
  for(int i=0;i<=palette.Length;i++){
   int idx=i;var b=ActionButton("",()=>{draft.AccentIndex=idx;preview();});
   b.ToolTip=i==0?L("Автоматически по теме"):L(palette[i-1][0]);b.Margin=new Thickness(2);b.Padding=new Thickness(0);b.Height=28;
   b.FontWeight=FontWeights.Bold;
   if(i>0)b.Background=ColorOf(palette[i-1][1]);else b.SetResourceReference(Button.BackgroundProperty,"Neutral");
   System.Windows.Automation.AutomationProperties.SetName(b,L("Акцент • ")+b.ToolTip);
   accents.Children.Add(b);
  }
  paint();
  var gradient=Switch(look,L("Градиентный фон"),draft.Gradient);
  gradient.Margin=new Thickness(0,4,0,4);RoutedEventHandler gradientChanged=delegate{draft.Gradient=gradient.IsChecked==true;preview();};
  gradient.Checked+=gradientChanged;gradient.Unchecked+=gradientChanged;
  var effects=new StackPanel{Orientation=Orientation.Horizontal};
  look.Children.Add(effects);
  var motion=Switch(effects,L("Анимация окон"),draft.Motion);
  var smooth=Switch(effects,L("Плавные тумблеры"),draft.SmoothSwitches);
  smooth.Margin=new Thickness(25,4,0,4);
  motion.Margin=new Thickness(0,4,0,4);
  var speed=RangeControl(look,L("Скорость переходов"),50,200,draft.Speed,100," %",v=>draft.Speed=v);
  panel.Children.Add(Caption(L("Мини-панель"),21));
  var top=Switch(panel,L("Поверх остальных окон"),draft.MiniTop);
  var opacity=RangeControl(panel,L("Непрозрачность мини-панели"),35,100,draft.Opacity,100," %",v=>draft.Opacity=v);
  panel.Children.Add(Caption(L("Начальное положение"),15));
  Choices(panel,new[]{L("↖  Слева"),L("↗  Справа"),L("↙  Слева"),L("↘  Справа")},draft.Corner,i=>draft.Corner=i);
  panel.Children.Add(Caption(L("Маркеры точек"),18));
  var diameter=RangeControl(panel,L("Диаметр"),24,60,draft.Size,32," px",v=>draft.Size=v);
  var markerAlpha=RangeControl(panel,L("Непрозрачность"),25,100,draft.MarkerOpacity,100," %",v=>draft.MarkerOpacity=v);
  d.PreviewKeyDown+=(sender,e)=>{
   if(active<0){if(e.Key==Key.Escape){e.Handled=true;d.Close();}return;}
   e.Handled=true;if(e.IsRepeat)return;
   Key k=e.Key==Key.System?e.SystemKey:e.Key;
   if(k==Key.Escape){listen(-1);return;}
   if(k==Key.LeftCtrl||k==Key.RightCtrl||k==Key.LeftShift||k==Key.RightShift||k==Key.LeftAlt||k==Key.RightAlt)return;
   if((Keyboard.Modifiers&ModifierKeys.Windows)!=0){warn(L("Сочетания с Win зарезервированы системой."));return;}
   assign(KeyInterop.VirtualKeyFromKey(k)|((int)Keyboard.Modifiers<<8));
  };
  d.Deactivated+=delegate{if(active>=0)listen(-1);};
  d.PreviewMouseDown+=(sender,e)=>{
   if(active>=0&&!buttons[active].IsMouseOver){listen(-1);}
  };
  system.Children.Add(Caption(L("Система"),21));
  system.Children.Add(Caption("Язык / Language",15));
  Button applyLanguage=null;
  var languages=Choices(system,new[]{"Русский","English"},draft.English?1:0,i=>{draft.English=i==1;applyLanguage.Content=draft.English?"Apply":"Применить";});
  string original=null;
  bool canRead=true;
  try{original=ReadStartup();}catch(Exception){canRead=false;}
  var startup=Switch(system,L("Запускать PointX при входе в Windows"),original!=null);
  startup.IsEnabled=canRead;
  CheckBox moveStartup=null;
  if(!canRead)system.Children.Add(Caption(L("Не удалось прочитать параметры автозапуска Windows."),13));
  if(original!=null&&!String.Equals(original,StartupCommand(),StringComparison.OrdinalIgnoreCase)){
   system.Children.Add(Caption(L("Для автозапуска выбрана другая копия. Путь к файлу\n")+(StartupPath(original)??original),13));
   moveStartup=Switch(system,L("Перенести автозапуск на эту копию"),false);
   startup.Unchecked+=delegate{moveStartup.IsEnabled=false;};
   startup.Checked+=delegate{moveStartup.IsEnabled=true;};
  }
  system.Children.Add(Caption(L("Программа откроется без запуска кликов. По умолчанию выключено."),13));
  var autoMin=Switch(system,L("Сворачивать при обычном запуске кликов"),draft.MinimizeOnPlay);
  system.Children.Add(Caption(L("При запуске по часам окно всегда остаётся в текущем состоянии."),13));
  var traySwitch=Switch(system,L("Сворачивать в трей по крестику"),draft.Tray);
  system.Children.Add(Caption(L("Кнопка «−» всегда сворачивает окно на панель задач. Если настройка включена, «×» скрывает окно в трее. Для полного выхода выберите «Выйти» в меню значка."),13));
  var save=ActionButton(L("Применить"),delegate{
   if(active>=0){warn(L("Завершите назначение или нажмите Esc."));return;}
   try{
    draft.RecordRight=recRight.IsChecked==true;draft.RecordMiddle=recMiddle.IsChecked==true;
    draft.KeepTiming=timing.IsChecked==true;draft.MiniTop=top.IsChecked==true;
    draft.Limit=Num(limit.Text,0,9999999,L("Лимит"));
    draft.Clicks=Num(clicks.Text,1,100000,L("Кликов в точке"));
    draft.RecordDelay=Num(recDelay.Text,1,3600000,L("Базовая пауза"));
    draft.Delay=Num(delay.Text,1,3600000,L("Интервал"));
    draft.Loops=Num(loops.Text,0,1000000,L("Циклы"));
    draft.Wait=Num(wait.Text,0,3600,L("Старт"));
    draft.Toggle=toggle.IsChecked==true;draft.Follow=follow.IsChecked==true;
    draft.Speed=SliderTarget(speed);draft.Size=SliderTarget(diameter);draft.MarkerOpacity=SliderTarget(markerAlpha);
    draft.SmoothSwitches=smooth.IsChecked==true;draft.Motion=motion.IsChecked==true;draft.Opacity=SliderTarget(opacity);
    for(int i=0;i<4;i++){
     if(!RegisterHotKey(handle,7+i,(uint)(0x4000|(draft.Keys[i]>>8)),(uint)(draft.Keys[i]&255))){
      if(i!=2&&draft.Keys[i]==settings.Keys[i]&&!bound[i])continue;
      show(0);listen(i);warn(KeyName(draft.Keys[i])+L(" занята в Windows. Нажмите другую клавишу или Esc."));return;
     }
    }
    draft.Tray=traySwitch.IsChecked==true;draft.MinimizeOnPlay=autoMin.IsChecked==true;
    Directory.CreateDirectory(folder);
    string temp=config+"."+Guid.NewGuid().ToString("N")+".tmp";
    File.WriteAllText(temp,json.Serialize(draft));
    string next=startup.IsChecked!=true?null:moveStartup!=null&&moveStartup.IsChecked!=true?original:StartupCommand();
    bool change=canRead&&!testing&&!String.Equals(original,next,StringComparison.OrdinalIgnoreCase);
    try{
     if(change)WriteStartup(next);
     try{if(File.Exists(config))File.Replace(temp,config,null);else File.Move(temp,config);}
     catch{if(change)WriteStartup(original);throw;}
    }finally{if(File.Exists(temp))File.Delete(temp);}
    settings=draft;d.Close();
   }catch(Exception ex){warn(ex.Message);}
   finally{Unbind();}
  });
  applyLanguage=save;
  save.SetResourceReference(Button.BackgroundProperty,"Accent");DockPanel.SetDock(save,Dock.Right);footer.Children.Add(save);
  var cancel=ActionButton(L("Отмена"),()=>d.Close());DockPanel.SetDock(cancel,Dock.Right);footer.Children.Add(cancel);
  footer.Children.Add(message);
  d.Loaded+=delegate{
   Animate(outer);
   if(prefsTesting)d.Dispatcher.BeginInvoke(new Action(async delegate{
    try{
     Action<Key> press=k=>{
      var e=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(d),Environment.TickCount,k){RoutedEvent=Keyboard.PreviewKeyDownEvent};
      d.RaiseEvent(e);
     };
     buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     press(Key.F9);if(active!=1||draft.Keys[1]!=119)Environment.Exit(51);
     press(Key.Escape);if(active!=-1)Environment.Exit(52);
     listen(1);press(Key.F5);if(active!=-1||draft.Keys[1]!=116)Environment.Exit(53);
     listen(0);assign(0x24B);if(KeyName(draft.Keys[0])!="Ctrl + K")Environment.Exit(54);
     reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     if(draft.Keys[0]!=118||draft.Keys[1]!=119)Environment.Exit(55);
     for(int pass=0;pass<2;pass++)for(int j=1;j<nav.Count;j++){nav[j].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));outer.UpdateLayout();foreach(var child in pages[j].Children){var cb=child as CheckBox;if(cb!=null)VerifySwitch(cb);}if(scroll.Content!=pages[j]||pages[j].ActualHeight<100)Environment.Exit(64);}
     show(4);outer.UpdateLayout();VerifySwitch(smooth);VerifySwitch(motion);
     ((Button)themes.Children[9]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     ((Button)accents.Children[12]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     if(draft.Theme!=9||draft.AccentIndex!=12||((SolidColorBrush)w.Resources["Accent"]).Color!=Tone(palette[11][1]))Environment.Exit(78);
     ((Button)accents.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     ((Button)themes.Children[3]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     outer.UpdateLayout();
     int width=(int)outer.ActualWidth,height=(int)outer.ActualHeight;
     var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
     var bg=new DrawingVisual();using(var dc=bg.RenderOpen()){dc.DrawRectangle(d.Background,null,new Rect(0,0,width,height));}bmp.Render(bg);bmp.Render(outer);
     var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
     using(var stream=File.Create("Appearance-preview.png"))encoder.Save(stream);
     show(5);outer.UpdateLayout();
     MoveSlider(opacity,76,true);MoveSlider(diameter,46,true);MoveSlider(markerAlpha,59,true);
     await System.Threading.Tasks.Task.Delay(100);
     if(opacity.Value<=76||opacity.Value>=100||diameter.Value<=32||diameter.Value>=46||markerAlpha.Value<=59||markerAlpha.Value>=100)Environment.Exit(86);
     await System.Threading.Tasks.Task.Delay(200);outer.UpdateLayout();
     var panelImage=new System.Windows.Media.Imaging.RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
     panelImage.Render(bg);panelImage.Render(outer);
     var output=new System.Windows.Media.Imaging.PngBitmapEncoder();output.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(panelImage));
     using(var stream=File.Create("Sliders-preview.png"))output.Save(stream);
     show(4);outer.UpdateLayout();
     MoveSlider(speed,137.4,false);if(draft.Speed!=137)Environment.Exit(81);
     MoveSlider(speed,220,false);if(draft.Speed!=200)Environment.Exit(82);
     MoveSlider(speed,30,false);if(draft.Speed!=50)Environment.Exit(83);
     MoveSlider(speed,180,true);
     await System.Threading.Tasks.Task.Delay(90);
     if(speed.Value<=50||speed.Value>=180)Environment.Exit(84);
     await System.Threading.Tasks.Task.Delay(200);
     if(speed.Value!=180)Environment.Exit(85);
     MoveSlider(speed,115,true);
     if(outer.ActualWidth<500||themes.ActualHeight<100||(d.Height>=620&&scroll.ScrollableHeight>0))Environment.Exit(56);
     folder=Path.Combine(Path.GetTempPath(),"PointX-"+Guid.NewGuid().ToString("N"));
     config=Path.Combine(folder,"settings.json");
     draft.Tray=traySwitch.IsChecked==true;draft.MinimizeOnPlay=autoMin.IsChecked==true;
    Directory.CreateDirectory(folder);
     File.WriteAllText(config,"{}");
     draft.Keys=new[]{0x67C,0x67D,0x67E,0x67F};
     ((Button)languages.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     wait.Text="2";toggle.IsChecked=true;limit.Text="72";recDelay.Text="321";
     save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     if(d.IsVisible){File.WriteAllText("prefs-debug.txt",note.Text);File.Delete(config);Directory.Delete(folder);Environment.Exit(58);}
     settings=new Settings();ReadSettings();
     if(!settings.English||settings.Opacity!=76||settings.MarkerOpacity!=59||settings.Speed!=115||settings.Theme!=3||settings.Limit!=72||settings.Size!=46||settings.RecordDelay!=321||!settings.Toggle||settings.Wait!=2||settings.Keys[1]!=0x67D)Environment.Exit(59);
     File.Delete(config);Directory.Delete(folder);
    }catch(Exception){Environment.Exit(57);}
   }));
  };
  try{d.ShowDialog();}finally{ApplyLanguage();Bind();Theme();Draw();TimingLabel();UpdateStats();SyncTray();}
 }
 static bool prefsTesting;
 static void PrefsTest(Application app){
  testing=prefsTesting=true;
  w.ShowInTaskbar=false;w.Opacity=0;w.ShowActivated=false;
  w.Loaded+=delegate{w.Dispatcher.BeginInvoke(new Action(()=>{Preferences();
   if(!(Btn("Prefs").Content as string).Contains("Settings"))Environment.Exit(81);
   settings.English=false;ApplyLanguage();
   if(!(Btn("Prefs").Content as string).Contains("Настройки"))Environment.Exit(82);
   app.Shutdown(0);}));};
  app.Run(w);
 }
}






















