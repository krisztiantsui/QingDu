using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
partial class Reader{
 void Shot(string label,double scale){
 var size=new Size(754,596);root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
 var pic=new RenderTargetBitmap((int)Math.Ceiling(size.Width*scale),(int)Math.Ceiling(size.Height*scale),96*scale,96*scale,PixelFormats.Pbgra32);
 pic.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(pic));
 using(var file=File.Create(label+".png"))encoder.Save(file);
 }
 void Tap(string id){Get<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 void PreviewTest(){
 string[] expectedVoices={"云扬","云希","云夏","云健"};
 for(int i=0;i<4;i++)if(!catalog[ordered[i]].StartsWith(expectedVoices[i]))throw new Exception("voice order");
 Tap("settings");Shot("offline",1);
 voice.SelectedItem=catalog[local];int before=version;Tap("voicePin");
 if(VoiceIndex!=local||voice.SelectedIndex!=0||!EdgeVoice||version!=before)throw new Exception("edge pin");
 Shot("pinned",1);Tap("settings");
 VisiblePart("original",true);VisiblePart("translated",true);Tap("pin");
 box.Text="Windows 11 · 轻读";Shot("toolbar",1);Shot("toolbar150",1.5);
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
