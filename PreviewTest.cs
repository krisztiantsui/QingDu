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
 Shot("offline",1);
 voice.SelectedIndex=local;foreach(int p in new[]{100,125,150,200})Shot("fluent"+p,p/100.0);
 Tap("pin");if(!Topmost)throw new Exception("pin");Tap("pin");
 for(int i=0;i<50;i++)box.AppendText("这是一段用于检查滚动条、中文排版与文本间距的测试内容。\r\n");
 Shot("scroll",1);box.ScrollToEnd();root.UpdateLayout();if(box.VerticalOffset<=0)throw new Exception("scroll");Tap("clear");if(box.Text.Length!=0)throw new Exception("clear");
 voice.SelectedIndex=local+4;Shot("online",1);
 key.Password=Guid.NewGuid().ToString();var expected=key.Password;Tap("save");key.Clear();LoadKey();if(key.Password!=expected)throw new Exception("key");Tap("forget");if(File.Exists(keyFile))throw new Exception("forget");
 Opacity=0;ShowActivated=false;ShowInTaskbar=false;Show();UpdateLayout();if(handle==IntPtr.Zero)throw new Exception("window"); File.WriteAllText("verified.log","PASS window scroll clear pin key");Close();
 }
}

