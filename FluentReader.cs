using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using System;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using NotifyIcon=System.Windows.Forms.NotifyIcon;
using ToolTipIcon=System.Windows.Forms.ToolTipIcon;
using ContextMenu=System.Windows.Forms.ContextMenu;
using MenuItem=System.Windows.Forms.MenuItem;
using SendKeys=System.Windows.Forms.SendKeys;
using System.Speech.Synthesis;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Net;
using System.Text;
using System.IO;
using System.Media;
using System.Web.Script.Serialization;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
partial class Reader:Window {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,int mods,int key);
 [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
 SpeechSynthesizer speech=new SpeechSynthesizer();




 NotifyIcon tray=new NotifyIcon();
 HttpWebRequest client;
 PcmOutput player;
 bool paused;
 int version,local;
 bool copying;
 readonly System.Collections.Generic.List<int> ordered=new System.Collections.Generic.List<int>();
 bool sortingVoices;
 readonly System.Collections.Generic.List<string> catalog=new System.Collections.Generic.List<string>();
 readonly System.Collections.Generic.List<string> pinned=new System.Collections.Generic.List<string>();
 string PinFile {get{return Path.ChangeExtension(keyFile,"voices.json");}}
 string CurrentVoice {get{return voice.SelectedIndex<0?"":catalog[ordered[voice.SelectedIndex]];}}
 int StartupIndex(int fallback){
 return ordered.Count>0&&pinned.Contains(VoiceId(ordered[0]))?0:ordered.IndexOf(fallback);
 }
 const int F4Key=0x73;
 bool BindKey(char c){return RegisterHotKey(handle,c,c==F4Key?0x4000:0x4001,c);}
 static string KeyNames(string keys){
 return string.Join(" / ",Array.ConvertAll(keys.ToCharArray(),c=>c==F4Key?"F4":"Alt+"+c));
 }
 int VoiceIndex {get{return voice.SelectedIndex<0?-1:ordered[voice.SelectedIndex];}}
 string VoiceId(int index){
 if(index<local)return "local:"+catalog[index];
 if(index<local+voices.Length)return "edge:"+voices[index-local];
 return index==local+voices.Length?"deepseek:stella":"deepseek:tide";
 }
 void LoadPins(){
 pinned.Clear();
 try{
 if(File.Exists(PinFile))foreach(string id in new JavaScriptSerializer().Deserialize<string[]>(File.ReadAllText(PinFile)))
 if(!string.IsNullOrEmpty(id)&&!pinned.Contains(id))pinned.Add(id);
 }catch{loadError="无法读取音色置顶设置";}
 }
 void RefreshPin(){
 if(VoiceIndex<0)return;
 bool active=pinned.Contains(VoiceId(VoiceIndex));
 var button=Get<Button>("voicePin");
 button.Content=active?"★ 已置顶":"☆ 置顶";
 button.ToolTip=active?"取消当前音色置顶":"将当前音色移到列表顶部";
 Highlight(button,active);
 }
 void SortVoices(int selected){
 sortingVoices=true;
 try{
 voice.Items.Clear();ordered.Clear();
 foreach(string id in pinned)
 for(int i=0;i<catalog.Count;i++)if(VoiceId(i)==id){ordered.Add(i);voice.Items.Add("★  "+catalog[i]);}
 for(int pos=0;pos<catalog.Count;pos++){
 int i=pos<voices.Length?local+pos:pos<local+voices.Length?pos-voices.Length:pos;
 if(!pinned.Contains(VoiceId(i))){ordered.Add(i);voice.Items.Add(catalog[i]);}
 }
 voice.SelectedIndex=ordered.IndexOf(selected);
 }finally{sortingVoices=false;}
 RefreshPin();
 }
 void ToggleVoicePin(){
 int index=VoiceIndex;if(index<0)return;
 string id=VoiceId(index);
 var next=new System.Collections.Generic.List<string>(pinned);
 if(!next.Remove(id))next.Insert(0,id);
 try{
 Directory.CreateDirectory(Path.GetDirectoryName(PinFile));
 string temp=PinFile+"."+Guid.NewGuid()+".tmp";
 File.WriteAllText(temp,new JavaScriptSerializer().Serialize(next));
 if(File.Exists(PinFile))File.Replace(temp,PinFile,null);else File.Move(temp,PinFile);
 }catch{Info("音色置顶保存失败，请检查本地目录权限");return;}
 pinned.Clear();pinned.AddRange(next);SortVoices(index);
 if(player==null)Info(pinned.Contains(id)?"音色已置顶":"已取消音色置顶");
 }
 bool Cloud {get{return VoiceIndex>=local;}}
 static string keyFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QingDu","deepseek.bin");
 string loadError="";
 void LoadKey(){
 try{if(File.Exists(keyFile))key.Password=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(keyFile),null,DataProtectionScope.CurrentUser));}
 catch{loadError="已保存的密钥无法解密，请重新输入并保存";}
 }
 void SaveKey(){
 string value=key.Password.Trim();
 if(value.Length==0){Info("请先填入 DeepSeek API Key");return;}
 try{
 var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser);
 Directory.CreateDirectory(Path.GetDirectoryName(keyFile));
 string temp=keyFile+".tmp";
 File.WriteAllBytes(temp,bytes);
 if(File.Exists(keyFile))File.Replace(temp,keyFile,null);else File.Move(temp,keyFile);
 Info("密钥已加密保存，下次打开会自动填入");
 }catch{Info("密钥保存失败，请检查本地目录写入权限");}
 }
 void ClearKey(){
 try{File.Delete(keyFile);File.Delete(keyFile+".tmp");key.Clear();Info("已清除本机保存的密钥");}
 catch{Info("清除失败，请检查文件权限");}
 }
 string[] voices={"zh-CN-YunyangNeural","zh-CN-YunxiNeural","zh-CN-YunxiaNeural","zh-CN-YunjianNeural"};
 bool EdgeVoice{get{return Cloud&&VoiceIndex<local+voices.Length;}}
 System.Diagnostics.Process worker;
 async Task MicrosoftVoice(string text,int v,PcmOutput output){
 if(progress==0)Info("正在连接微软语音…");
 if(!File.Exists(Path.Combine(Path.GetDirectoryName(typeof(Reader).Assembly.Location),"edge_reader.py")))throw new IOException("请完整解压安装包，缺少 edge_reader.py");
 var start=new System.Diagnostics.ProcessStartInfo(Environment.GetEnvironmentVariable("QINGDU_PYTHON")??"python.exe","-B \""+Path.Combine(Path.GetDirectoryName(typeof(Reader).Assembly.Location),"edge_reader.py")+"\" "+voices[VoiceIndex-local]){
 UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
 using(var proc=System.Diagnostics.Process.Start(start)){
 worker=proc;player=output;
 try{
 var errors=proc.StandardError.ReadToEndAsync();
 var bytes=Encoding.UTF8.GetBytes(text);
 await proc.StandardInput.BaseStream.WriteAsync(bytes,0,bytes.Length);proc.StandardInput.Close();
 await Pump(proc.StandardOutput.BaseStream,output,v);
 await errors;await Task.Run(()=>proc.WaitForExit());
 if(v!=version)return;
 if(proc.ExitCode!=0)throw new IOException("微软语音连接中断");
 }finally{if(worker==proc)worker=null;if(!proc.HasExited)proc.Kill();}
 }
 }
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int n);
 Grid root;
 TextBox box;PasswordBox key;ComboBox voice;Slider speed;TextBlock status;
 T Get<T>(string id) where T:class{return (T)root.FindName(id);}
 void ClickOn(string id,Action a){Get<Button>(id).Click+=delegate{a();};}
 void VisiblePart(string id,bool on){Get<UIElement>(id).Visibility=on?Visibility.Visible:Visibility.Collapsed;}

 const string Personalize=@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
 const int ImmersiveDark=20, BackdropType=38, MainWindowMaterial=2, NoMaterial=1;
 [DllImport("dwmapi.dll")] static extern int DwmIsCompositionEnabled(out bool enabled);
 [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OsVersion data);
 [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
 struct OsVersion {
     public int Size,Major,Minor,Build,Platform;
     [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string ServicePack;
 }
 string appearance="System";
 bool night, glass;
 static readonly string[] Themes={"System","Light","Dark"};

 static bool PersonalFlag(string name, bool fallback){
     try {
         using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Personalize))
             return k==null?fallback:Convert.ToInt32(k.GetValue(name,fallback?1:0))!=0;
     } catch {return fallback;}
 }
 bool TryMica(){
     if(handle==IntPtr.Zero)return false;
     try {
         int mode=night?1:0;
         var os=new OsVersion{Size=Marshal.SizeOf(typeof(OsVersion))};
         bool composition;
         if(DwmSetWindowAttribute(handle,ImmersiveDark,ref mode,4)!=0 ||
            RtlGetVersion(ref os)!=0 || os.Build<22621 ||
            !PersonalFlag("EnableTransparency",false) || SystemParameters.HighContrast ||
            DwmIsCompositionEnabled(out composition)!=0 || !composition)return false;
         int material=MainWindowMaterial;
         return DwmSetWindowAttribute(handle,BackdropType,ref material,4)==0;
     } catch {return false;}
 }
 void SetMaterial(){
     bool use=TryMica();
     var target=handle==IntPtr.Zero?null:HwndSource.FromHwnd(handle).CompositionTarget;
     if(use&&target!=null){
         try {
             System.Windows.Shell.WindowChrome.SetWindowChrome(this,new System.Windows.Shell.WindowChrome{
                 CaptionHeight=0,ResizeBorderThickness=new Thickness(0),
                 GlassFrameThickness=new Thickness(-1),UseAeroCaptionButtons=false
             });
             target.BackgroundColor=System.Windows.Media.Colors.Transparent;
             Background=System.Windows.Media.Brushes.Transparent;
             root.Background=System.Windows.Media.Brushes.Transparent;
             glass=true;
         } catch {use=false;}
     }
     if(!use||target==null){
         if(handle!=IntPtr.Zero){
             try{
                 int material=NoMaterial;
                 DwmSetWindowAttribute(handle,BackdropType,ref material,4);
                 System.Windows.Shell.WindowChrome.SetWindowChrome(this,null);
             }catch{}
         }
         glass=false;
         Background=(System.Windows.Media.Brush)root.FindResource("CanvasBrush");
         root.SetResourceReference(Panel.BackgroundProperty,"CanvasBrush");
     }
     root.Resources["CardBrush"]=root.FindResource(glass?"GlassBrush":"SurfaceBrush");
 }
 void ApplyTheme(bool animate){
     night=appearance=="Dark"||(appearance=="System"&&!PersonalFlag("AppsUseLightTheme",true));
     var dictionaries=root.Resources.MergedDictionaries;
     var palette=(ResourceDictionary)root.Resources[night?"DarkPalette":"LightPalette"];
     if(!dictionaries.Contains(palette)){
         dictionaries.Clear();
         dictionaries.Add(palette);
         if(animate)FadeIn(root,.8);
     }
     SetMaterial();
     foreach(var name in Themes)Highlight(Get<Button>("theme"+name),appearance==name,true);
 }
 void FadeIn(UIElement panel,double start){
     if(!testing&&IsVisible&&SystemParameters.ClientAreaAnimation){
         panel.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(
             start,1,TimeSpan.FromMilliseconds(165)){FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop});
     }
 }
 void Highlight(Button button,bool active,bool segment=false){
     button.SetResourceReference(Control.ForegroundProperty,active?"LinkBrush":"InkBrush");
     if(active)button.SetResourceReference(Control.BackgroundProperty,segment?"SelectedBrush":"ActiveBrush");
     else button.ClearValue(Control.BackgroundProperty);
     if(!active&&!segment&&button!=Get<Button>("voicePin"))button.Background=System.Windows.Media.Brushes.Transparent;
     System.Windows.Automation.AutomationProperties.SetItemStatus(button,active?"已选中":"未选中");
 }
 void SystemChanged(object sender,Microsoft.Win32.UserPreferenceChangedEventArgs args){
     if(!closing&&!Dispatcher.HasShutdownStarted)
         Dispatcher.BeginInvoke(new Action(()=>{if(!closing)ApplyTheme(true);}));
 }
 readonly System.Collections.Generic.Dictionary<string,Thickness> regularSpacing =
     new System.Collections.Generic.Dictionary<string,Thickness>();
 bool compact;
 void FitLayout(double width,double height){
     var layout=Get<Grid>("layout");
     double zoom=Math.Min(1,Math.Min(width/680,height/500));
     if(zoom<=0)return;
     layout.LayoutTransform=zoom<1?new System.Windows.Media.ScaleTransform(zoom,zoom):
         System.Windows.Media.Transform.Identity;
     if(compact==(height<570))return;
     compact=height<570;
     layout.RowDefinitions[0].Height=new GridLength(compact?53:68);
     layout.RowDefinitions[4].Height=new GridLength(compact?38:46);
     foreach(var id in regularSpacing.Keys)
         root.Resources[id]=compact?root.Resources[id+"Compact"]:regularSpacing[id];
 }
 void SetupAppearance(){
     foreach(string id in new[]{"SpaceCard","SpaceText","SpaceRowBelow","SpaceEditor","SpaceToolbar","SpaceNote","SpacePassword"})
         regularSpacing[id]=(Thickness)root.Resources[id];
     FitLayout(Width,Height);
     SizeChanged+=delegate{FitLayout(ActualWidth,ActualHeight);};
     if(!testing){
         try{using(var prefs=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Preferences)){
             var saved=prefs==null?null:prefs.GetValue("Appearance") as string;
             if(Array.IndexOf(Themes,saved)>=0)appearance=saved;
         }}catch{appearance="System";}
     }
     foreach(var name in Themes){
         ClickOn("theme"+name,()=>{
             appearance=name;
             ApplyTheme(true);
             if(!testing)try{
                 using(var prefs=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Preferences))
                     prefs.SetValue("Appearance",appearance);
             }catch{Info("无法保存外观主题");}
         });
     }
     ApplyTheme(false);
     Microsoft.Win32.SystemEvents.UserPreferenceChanged+=SystemChanged;
     Closed+=delegate{Microsoft.Win32.SystemEvents.UserPreferenceChanged-=SystemChanged;};
     var helpTimer=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromSeconds(6) };
     helpTimer.Tick+=delegate{
         helpTimer.Stop();
         ((ToolTip)Get<Button>("shortcuts").ToolTip).IsOpen=false;
     };
     ClickOn("shortcuts",()=>{
         var tip=(ToolTip)Get<Button>("shortcuts").ToolTip;
         tip.PlacementTarget=Get<Button>("shortcuts");
         helpTimer.Stop();
         tip.IsOpen=true;
         helpTimer.Start();
     });
     box.TextChanged+=delegate{RefreshSegment();};
     ClickOn("original",RefreshSegment);
     ClickOn("translated",RefreshSegment);
     var changes=System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock));
     changes.AddValueChanged(status,StatusColor);
     Closed+=delegate{changes.RemoveValueChanged(status,StatusColor);};
     StatusColor(null,EventArgs.Empty);
 }
 void RefreshSegment(){
     bool translatedActive=translated.Length>0&&box.Text.Replace("\r","")==translated.Replace("\r","");
     Highlight(Get<Button>("original"),!translatedActive,true);
     Highlight(Get<Button>("translated"),translatedActive,true);
 }
 void StatusColor(object sender,EventArgs args){
     string s=status.Text;
     bool error=System.Text.RegularExpressions.Regex.IsMatch(s,"失败|无法|中断|未生成|未收到|被占用|未复制|没有识别|没有可朗读");
     string token=error?"ErrorBrush":paused?"CautionBrush":
        (player!=null&&s!="朗读完毕")||s.StartsWith("正在")||s.Contains("正在")?"AccentBrush":"GoodBrush";
     Get<System.Windows.Shapes.Ellipse>("dot").SetResourceReference(System.Windows.Shapes.Shape.FillProperty,token);
 }

 IntPtr handle;
 Reader(){
 Title="轻读";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanMinimize;
 Width=Math.Min(754,SystemParameters.WorkArea.Width-12);Height=Math.Min(596,SystemParameters.WorkArea.Height-12);WindowStartupLocation=WindowStartupLocation.CenterScreen;

 using(var stream=typeof(Reader).Assembly.GetManifestResourceStream("Fluent.xaml"))root=(Grid)System.Windows.Markup.XamlReader.Load(stream);
 Content=root;
 tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(Reader).Assembly.Location);
 Icon=Imaging.CreateBitmapSourceFromHIcon(tray.Icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
 box=Get<TextBox>("box");key=Get<PasswordBox>("key");speed=Get<Slider>("speed");voice=Get<ComboBox>("voice");status=Get<TextBlock>("status");
 LoadKey();SetupExtras();SetupStartup();SetupAppearance();
 Get<Grid>("title").MouseLeftButtonDown+=delegate{DragMove();};
 ClickOn("settings",()=>Settings(Get<Border>("settingsPanel").Visibility!=Visibility.Visible));
 PreviewKeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
 if(e.Key==System.Windows.Input.Key.Escape&&Get<Border>("settingsPanel").IsVisible&&!voice.IsDropDownOpen){Settings(false);e.Handled=true;}
 };
 ClickOn("min",()=>WindowState=WindowState.Minimized);ClickOn("close",Close);
 ClickOn("pin",()=>{Topmost=!Topmost;Get<Button>("pin").ToolTip=Topmost?"取消置顶":"窗口置顶";Highlight(Get<Button>("pin"),Topmost);});
 foreach(var v in speech.GetInstalledVoices())if(v.Enabled)catalog.Add(v.VoiceInfo.Name);
 local=catalog.Count;
 foreach(string name in new[]{"云扬   ·   沉稳播报","云希   ·   清朗青年","云夏   ·   活泼少年","云健   ·   浑厚有力","DeepSeek · 海星（在线女声）","DeepSeek · 暗潮（在线男声）"})catalog.Add(name);
 LoadPins();
 int initial=Math.Max(0,catalog.IndexOf("Microsoft Huihui Desktop"));
 SortVoices(initial);
 voice.SelectedIndex=-1;
 ClickOn("voicePin",ToggleVoicePin);
 voice.SelectionChanged+=delegate{
 if(sortingVoices||VoiceIndex<0)return;
 RefreshPin();
 Get<TextBlock>("currentVoice").Text=CurrentVoice;
 Stop();status.Text="就绪";bool deep=Cloud&&!EdgeVoice;
 VisiblePart("credentials",deep);VisiblePart("badge",Cloud);VisiblePart("rate",!Cloud);
 Get<TextBlock>("provider").Text=deep?"DeepSeek 在线":"微软在线";
 Get<TextBlock>("note").Text=deep?"文本将上传至 DeepSeek 并计费":EdgeVoice?"普通话男声   ·   朗读内容将发送给微软，无需密钥":"离线模式   ·   文字仅在本机处理";
 };
 voice.SelectedIndex=StartupIndex(initial);
 ClickOn("preview",()=>ReadText("你好，欢迎使用轻读。午后的阳光穿过树叶，落在翻开的书页上。"));
 ClickOn("save",SaveKey);ClickOn("forget",ClearKey);
 ClickOn("play",()=>ReadText(box.Text));ClickOn("paste",()=>Paste(true));ClickOn("stop",Stop);
 ClickOn("pause",()=>{if(player!=null){paused=!paused;player.Pause(paused);Info(paused?"已暂停":"正在朗读…");}});
 ClickOn("clear",()=>{box.SelectAll();box.SelectedText="";box.Focus();});
 Get<Button>("clear").IsEnabled=false;
 box.TextChanged+=delegate{int n=box.Text.Length;Get<TextBlock>("count").Text=n+" 字符";VisiblePart("hint",n==0);Get<Button>("clear").IsEnabled=n>0;};
 tray.Text="轻读 · 双击打开";tray.DoubleClick+=delegate{Restore();};
 tray.ContextMenu=new ContextMenu(new[]{new MenuItem("打开",delegate{Restore();}),new MenuItem("停止",delegate{Stop();}),new MenuItem("退出",delegate{quit=true;Close();})});
 Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
 if(!quit&&Get<CheckBox>("closeTray").IsChecked==true){
 e.Cancel=true;Settings(false);tray.Visible=true;Hide();
 }
 };
 Application.Current.SessionEnding+=delegate{quit=true;};
 Closed+=delegate{Stop();tray.Dispose();speech.Dispose();};
 SourceInitialized+=delegate{
 handle=new WindowInteropHelper(this).Handle;int corner=2;
 try{DwmSetWindowAttribute(handle,33,ref corner,4);}catch{}
 SetMaterial();
 if(testing)return;
 HwndSource.FromHwnd(handle).AddHook(Hotkey);
 string bad="";foreach(char c in "QWJOT"+(char)F4Key)if(!BindKey(c))bad+=c;
 if(bad.Length>0){
 var retry=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
 retry.Tick+=delegate{
 if(closing){retry.Stop();return;}
 foreach(char c in bad)if(BindKey(c))bad=bad.Replace(c.ToString(),"");
 if(bad.Length==0){retry.Stop();if(player==null)status.Text="快捷键已启用";}
 };
 retry.Start();Closed+=delegate{retry.Stop();};
 }
 Info(loadError!=""?loadError:bad==""?"就绪":"快捷键被占用，将自动重试 · "+KeyNames(bad));};
 }
 IntPtr Hotkey(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
 if(msg==0x312){int c=wp.ToInt32();if(c=='Q')Selection();if(c=='W')Paste(false);if(c=='J')Stop();if(c=='O'||c==F4Key||c=='T')Dispatcher.BeginInvoke(new Action(()=>{Settings(false);CaptureText(c=='T');}));handled=true;}return IntPtr.Zero;
 }
 const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
 bool quit;
 static bool testing;
 void Settings(bool open){
 VisiblePart("settingsPanel",open);
 Highlight(Get<Button>("settings"),open);
 if(open)FadeIn(Get<Border>("settingsPanel"),0);
 if(!open&&IsVisible)box.Focus();
 }
 const string Preferences=@"Software\QingDu";
 void SetLogin(bool enabled){
 using(var run=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunPath)){
 if(enabled)run.SetValue("QingDu","\""+typeof(Reader).Assembly.Location+"\" --tray");
 else run.DeleteValue("QingDu",false);
 }
 }
 void SetupStartup(){
 var start=Get<CheckBox>("startup");var hide=Get<CheckBox>("closeTray");
 start.IsChecked=hide.IsChecked=true;
 hide.Checked+=delegate{Get<Button>("close").ToolTip="关闭到系统托盘";};
 hide.Unchecked+=delegate{Get<Button>("close").ToolTip="退出轻读";};
 Get<Button>("close").ToolTip="关闭到系统托盘";
 if(testing)return;
 try{
 using(var prefs=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Preferences)){
 hide.IsChecked=Convert.ToInt32(prefs.GetValue("CloseToTray",1))!=0;
 using(var run=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunPath)){
 start.IsChecked=run!=null&&run.GetValue("QingDu")!=null;
 }
 if(prefs.GetValue("StartupInitialized")==null){
 if(start.IsChecked!=true){SetLogin(true);start.IsChecked=true;}
 prefs.SetValue("StartupInitialized",1);
 }
 }
 }catch{loadError="无法读取启动设置，请检查当前用户权限";}
 start.Click+=delegate{
 bool on=start.IsChecked==true;
 try{SetLogin(on);Info(on?"登录后自动启动并收至托盘":"已关闭开机启动");}
 catch{start.IsChecked=!on;Info("无法修改开机启动设置");}
 };
 hide.Click+=delegate{
 bool on=hide.IsChecked==true;
 try{using(var prefs=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Preferences))prefs.SetValue("CloseToTray",on?1:0);
 Info(on?"关闭后收至系统托盘，右键托盘图标可退出":"关闭窗口时退出轻读");}
 catch{hide.IsChecked=!on;Info("无法保存关闭偏好");}
 };
 }
 void Restore(){Show();WindowState=WindowState.Normal;tray.Visible=false;Activate();box.Focus();} void Info(string s){status.Text=s;if(!IsVisible&&tray.Visible)tray.ShowBalloonTip(2000,"轻读",s,ToolTipIcon.Info);}
 void Stop(){version++;remainder=null;VisiblePart("resume",false);paused=false;if(worker!=null){try{if(!worker.HasExited)worker.Kill();}catch{}worker=null;}if(client!=null){client.Abort();client=null;}if(player!=null){player.Dispose();player=null;}status.Text="已停止";}
 void Paste(bool replace){try{string t=Clipboard.GetText();if(replace&&t.Length>0)box.Text=t;ReadText(t);}catch{Info("无法读取剪贴板");}}
 async void Selection(){
 if(copying)return;copying=true;
 try{
 IntPtr win=GetForegroundWindow();int v=version;
 for(int i=0;i<100&&(GetAsyncKeyState(18)<0||GetAsyncKeyState(81)<0);i++)await Task.Delay(20);
 if(win!=GetForegroundWindow()||v!=version||GetAsyncKeyState(18)<0||GetAsyncKeyState(81)<0)return;
 uint seq=GetClipboardSequenceNumber();SendKeys.SendWait("^c");
 for(int i=0;i<30;i++){await Task.Delay(40);if(version!=v)return;if(seq!=GetClipboardSequenceNumber()&&Clipboard.ContainsText()){Paste(false);return;}}
 Info("未复制到选区，请手动复制后按 Alt+W");
 }catch{Info("请复制后按 Alt+W");}finally{copying=false;}
 }
 async void ReadText(string t){
 Stop();int v=version;progress=0;total=t.Length;
 try{
 if(string.IsNullOrWhiteSpace(t)){Info("请先选中或粘贴文字");return;}
 if(!Cloud){await Offline(t,v,CurrentVoice,(int)speed.Value);return;}
 await Continuous(t,v);
 }catch(Exception ex){
 if(v==version){
 remainder=t.Substring(progress);VisiblePart("resume",true);
 Info("朗读中断 · "+ex.Message);
 }}
 finally{if(v==version){client=null;player=null;}}
 }
 async Task DeepPart(string part,int v,PcmOutput output,string token){
 string voiceId=VoiceIndex==local+voices.Length?"stella":"tide";
 if(progress==0)Info("正在连接 DeepSeek…"); var json=new JavaScriptSerializer().Serialize(new{text=part,voice_id=voiceId,format="pcm"});
 var req=WebRequest.CreateHttp("https://api.deepseek.com/v1/tools/tts");
 client=req;req.Method="POST";req.ContentType="application/json";req.AllowAutoRedirect=false;
 req.Headers["Authorization"]="Bearer "+token;
 byte[] body=Encoding.UTF8.GetBytes(json);req.ContentLength=body.Length;
 using(var upload=await req.GetRequestStreamAsync())await upload.WriteAsync(body,0,body.Length);
 if(v!=version)return;
 using(var timer=new System.Threading.Timer(delegate{try{req.Abort();}catch{}},null,90000,-1))using(var response=(HttpWebResponse)await req.GetResponseAsync()){timer.Change(-1,-1);
 if(v!=version)return;
 if(response.StatusCode!=HttpStatusCode.OK||response.ContentType.Contains("json")||response.ContentType.StartsWith("text/"))throw new IOException("未收到音频");
 using(var stream=response.GetResponseStream()){
 await Pump(stream,output,v);
 if(v!=version)return;
 }}
 client=null;
 }
 async Task Offline(string text,int v,string name,int rate){
 Info("正在生成语音…");
 using(var output=new PcmOutput()){
 player=output;
 bool audible=false;
 for(int i=0;i<text.Length;){
 progress=i;int n=Math.Min(100,text.Length-i);
 if(i+n<text.Length){
 int j=text.LastIndexOfAny("。！？；\n.!?，,".ToCharArray(),i+n-1,n);
 if(j>i+15)n=j-i+1;
 if(char.IsHighSurrogate(text[i+n-1]))n--;
 }
 string part=text.Substring(i,n);i+=n;
 if(string.IsNullOrWhiteSpace(part))continue;
 byte[] data=await Task.Run(()=>{
 using(var synth=new SpeechSynthesizer())
 using(var ms=new MemoryStream()){
 synth.SelectVoice(name);synth.Rate=rate;synth.Volume=100;
 synth.SetOutputToAudioStream(ms,new System.Speech.AudioFormat.SpeechAudioFormatInfo(24000,System.Speech.AudioFormat.AudioBitsPerSample.Sixteen,System.Speech.AudioFormat.AudioChannel.Mono));
 synth.Speak(part);return ms.ToArray();
 }
 });
 if(v!=version)return;
 for(int k=0;k+1<data.Length;k+=2)if(Math.Abs((int)BitConverter.ToInt16(data,k))>64){audible=true;break;}
 if(data.Length==0){if(Speakable(part))throw new IOException("当前音色无法生成语音");continue;}
 using(var stream=new MemoryStream(data))await Pump(stream,output,v);
 if(v!=version)return;
 }
 while(output.Pending()>0){await Task.Delay(30);if(v!=version)return;}
 Info(audible?"朗读完毕":"未生成有效声音，请检查文字和语音语言是否匹配");
 }
 }
 async Task Pump(Stream stream,PcmOutput output,int v){
 byte[] buffer=new byte[4800];int used=0;bool started=false;
 while(v==version){
  var pending=stream.ReadAsync(buffer,used,buffer.Length-used);
 if(!pending.IsCompleted){
 using(var deadline=new System.Threading.CancellationTokenSource()){
 if(await Task.WhenAny(pending,Task.Delay(90000,deadline.Token))!=pending){
 if(v!=version)return;
 if(client!=null)client.Abort();throw new TimeoutException("等待语音超时");
 }
 deadline.Cancel();
 }}
 int n=await pending;
 if(v!=version)return;
 used+=n;
 if(used==buffer.Length||n==0){
 if((used&1)!=0||(!started&&used==0))throw new IOException("音频为空或不完整");
 if(used>0){
 while(output.Pending()>=150){await Task.Delay(30);if(v!=version)return;}
 output.Write(buffer,used);used=0;
 if(!started){started=true;status.Text=paused?"已暂停":"正在朗读…  ·  "+CurrentVoice+" · "+(progress+1)+" / "+total;}
 }
 if(n==0)return;
 }
 }
 }
 [STAThread] static void Main(string[] args){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 try{bool preview=args.Length==1&&args[0]=="--preview";testing=preview;if(!preview&&!First())return;var app=new Application();if(args.Length==1&&args[0]=="--preview")keyFile=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".bin");var f=new Reader();
 if(args.Length==1&&args[0]=="--preview"){f.PreviewTest();return;}
 f.Listen();app.DispatcherUnhandledException+=delegate(object sender,System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e){if(e.Exception is OutOfMemoryException)return;e.Handled=true;try{f.Stop();f.Info("操作失败 · "+e.Exception.Message);}catch{}}; if(args.Length==1&&args[0]=="--tray"){app.MainWindow=f;new WindowInteropHelper(f).EnsureHandle();f.tray.Visible=true;app.Run();}else app.Run(f);}catch(Exception ex){if(args.Length>0)File.WriteAllText("failure.log",ex.ToString());else MessageBox.Show(ex.ToString());}
 }}sealed class PcmOutput : IDisposable {
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Format {public ushort tag,channels;public uint hz,bytes;public ushort align,bits,extra;}
 [StructLayout(LayoutKind.Sequential)]
 struct Header {public IntPtr data;public uint length,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
 [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h,uint device,ref Format f,IntPtr callback,IntPtr user,uint flags);
 [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h,IntPtr p,int size);
 [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h,IntPtr p,int size);
 [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h,IntPtr p,int size);
 [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
 [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
 IntPtr handle;
 readonly System.Collections.Generic.Queue<IntPtr> queue=new System.Collections.Generic.Queue<IntPtr>();
 static readonly int size=Marshal.SizeOf(typeof(Header)),offset=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
 static void Check(int code){if(code!=0)throw new IOException("音频设备错误 "+code);}
 public PcmOutput(){
 var f=new Format{tag=1,channels=1,hz=24000,bytes=48000,align=2,bits=16};
 Check(waveOutOpen(out handle,uint.MaxValue,ref f,IntPtr.Zero,IntPtr.Zero,0));
 }
 [DllImport("winmm.dll")] static extern int waveOutPause(IntPtr h);
 [DllImport("winmm.dll")] static extern int waveOutRestart(IntPtr h);
 public void Pause(bool pause){Check(pause?waveOutPause(handle):waveOutRestart(handle));}
 public int Pending(){
 while(queue.Count>0&&(Marshal.ReadInt32(queue.Peek(),offset)&1)!=0){
 Check(waveOutUnprepareHeader(handle,queue.Peek(),size));Marshal.FreeHGlobal(queue.Dequeue());
 }
 return queue.Count;
 }
 public void Write(byte[] b,int count){
 if(handle==IntPtr.Zero)throw new OperationCanceledException();
 IntPtr p=Marshal.AllocHGlobal(size+count);
 var hdr=new Header{data=p+size,length=(uint)count};
 Marshal.StructureToPtr(hdr,p,false);Marshal.Copy(b,0,hdr.data,count);
 int result=waveOutPrepareHeader(handle,p,size);
 if(result==0){
 result=waveOutWrite(handle,p,size);
 if(result==0){queue.Enqueue(p);return;}
 waveOutUnprepareHeader(handle,p,size);
 }
 Marshal.FreeHGlobal(p);Check(result);
 }
 public void Dispose(){
 if(handle==IntPtr.Zero)return;
 waveOutReset(handle);
 while(queue.Count>0){var p=queue.Dequeue();if(waveOutUnprepareHeader(handle,p,size)==0)Marshal.FreeHGlobal(p);}
 waveOutClose(handle);handle=IntPtr.Zero;
 }
}
