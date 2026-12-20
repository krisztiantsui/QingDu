using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
partial class Reader{
 void Shot(string label,double scale,double width=754,double height=596){
 FitLayout(width,height);
 var size=new Size(width,height);root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
 var pic=new RenderTargetBitmap((int)Math.Ceiling(size.Width*scale),(int)Math.Ceiling(size.Height*scale),96*scale,96*scale,PixelFormats.Pbgra32);
 pic.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(pic));
 using(var file=File.Create(label+".png"))encoder.Save(file);
 }
 void Tap(string id){Get<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 void CheckAppearance(){
     Tap("settings");
     var oldVoice=voice.SelectedItem;
     voice.SelectedItem=catalog[local+4];
     VisiblePart("resume",true);
     foreach(string mode in Themes){
         Tap("theme"+mode);
         if(appearance!=mode)throw new Exception("theme switch");
         foreach(double scale in new[]{1.25,1.5,2.0}){
             Shot("compact"+mode+(int)(100*scale),scale,680,512);
             if(box.ActualHeight<48)throw new Exception("editor height");
             foreach(var row in new[]{
                 "shortcuts settings pin min close","voice voicePin preview badge",
                 "themeSystem themeLight themeDark","ocr translate original translated count clear",
                 "key save forget note","play paste pause stop","status resume"}){
                 double last=0;
                 foreach(string id in row.Split(' ')){
                     var c=Get<FrameworkElement>(id);
                     var left=c.TranslatePoint(new Point(),root).X;
                     if(left<last-.5||left+c.ActualWidth>680.5||c.ActualHeight<1)
                         throw new Exception("layout: "+id);
                     last=left+c.ActualWidth;
                 }
             }
         }
     }
     VisiblePart("resume",false);
     voice.SelectedItem=oldVoice;
     Tap("themeLight");Shot("light",1);
     Tap("themeDark");Shot("dark",1);
     Tap("themeSystem");
     Tap("settings");
 }
 void PreviewTest(){
 string[] expectedVoices={"云扬","云希","云夏","云健"};
 for(int i=0;i<4;i++)if(!catalog[ordered[i]].StartsWith(expectedVoices[i]))throw new Exception("voice order");
 Tap("settings");Shot("offline",1);
 voice.SelectedItem=catalog[local];int before=version;Tap("voicePin");
 if(VoiceIndex!=local||voice.SelectedIndex!=0||!EdgeVoice||version!=before)throw new Exception("edge pin");
 Shot("pinned",1);Tap("settings");
 VisiblePart("original",true);VisiblePart("translated",true);Tap("pin");
 box.Text="Windows 11 · 轻读";Shot("toolbar",1);Shot("toolbar150",1.5);
 CheckAppearance();
 Tap("pin");box.Clear();VisiblePart("original",false);VisiblePart("translated",false);
 voice.SelectedItem=catalog[local+5];Tap("voicePin");
 LoadPins();SortVoices(0);voice.SelectedIndex=StartupIndex(0);
 if(VoiceIndex!=local+5||voice.SelectedIndex!=0||EdgeVoice||!Cloud||pinned.Count!=2)throw new Exception("deep pin");
 voice.SelectedIndex=1;if(VoiceIndex!=local||!EdgeVoice)throw new Exception("order");
 Tap("voicePin");voice.SelectedIndex=0;Tap("voicePin");
 if(local>0){voice.SelectedItem=catalog[0];Tap("voicePin");if(Cloud||CurrentVoice!=catalog[0])throw new Exception("local");Tap("voicePin");}
 if(pinned.Count!=0)throw new Exception("unpin");
 File.Delete(PinFile);
 voice.SelectedItem=catalog[local];foreach(int p in new[]{100,125,150,200})Shot("fluent"+p,p/100.0);
 Tap("pin");if(!Topmost)throw new Exception("pin");Tap("pin");
 for(int i=0;i<50;i++)box.AppendText("这是一段用于检查滚动条、中文排版与文本间距的测试内容。\r\n");
 Shot("scroll",1);box.ScrollToEnd();root.UpdateLayout();if(box.VerticalOffset<=0)throw new Exception("scroll");Tap("clear");if(box.Text.Length!=0)throw new Exception("clear");
 voice.SelectedIndex=local+4;Tap("settings");Shot("online",1);
 key.Password=Guid.NewGuid().ToString();var expected=key.Password;Tap("save");key.Clear();LoadKey();if(key.Password!=expected)throw new Exception("key");Tap("forget");if(File.Exists(keyFile))throw new Exception("forget");
 Opacity=0;ShowActivated=false;ShowInTaskbar=false;Show();UpdateLayout();if(handle==IntPtr.Zero)throw new Exception("window"); Tap("min");if(WindowState!=WindowState.Minimized||!IsVisible)throw new Exception("minimize");
 Restore();Tap("close");if(IsVisible||!tray.Visible)throw new Exception("tray");
 Restore();Get<CheckBox>("closeTray").IsChecked=false;
 File.WriteAllText("verified.log",status.Text+" PASS settings minimize tray voice-pins window scroll clear pin key");Close();
 }
}
