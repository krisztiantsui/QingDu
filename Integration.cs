using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Net;
using System.Web.Script.Serialization;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using D=System.Drawing;
using F=System.Windows.Forms;
using G=System.Drawing.Imaging;

partial class Reader {
 sealed class Snip:F.Form {
  readonly D.Bitmap desktop;
  D.Point origin;
  bool dragging;
  D.Rectangle selection;
  public D.Bitmap Result;
  public Snip(){
   var area=F.SystemInformation.VirtualScreen;
   FormBorderStyle=F.FormBorderStyle.None;StartPosition=F.FormStartPosition.Manual;
   AutoScaleMode=F.AutoScaleMode.None;Bounds=area;ShowInTaskbar=false;TopMost=true;
   DoubleBuffered=true;Cursor=F.Cursors.Cross;KeyPreview=true;
   desktop=new D.Bitmap(area.Width,area.Height,G.PixelFormat.Format32bppArgb);
   using(var g=D.Graphics.FromImage(desktop))g.CopyFromScreen(area.Location,D.Point.Empty,area.Size);
   Shown+=delegate{Bounds=area;Activate();};
   KeyDown+=delegate(object o,F.KeyEventArgs e){if(e.KeyCode==F.Keys.Escape)Close();};
   MouseDown+=delegate(object o,F.MouseEventArgs e){
    if(e.Button!=F.MouseButtons.Left){Close();return;}
    dragging=true;origin=e.Location;Capture=true;
   };
   MouseMove+=delegate(object o,F.MouseEventArgs e){if(dragging)UpdateRegion(e.Location);};
   MouseUp+=delegate(object o,F.MouseEventArgs e){
    if(!dragging)return;dragging=false;Capture=false;UpdateRegion(e.Location);
    if(selection.Width>=6&&selection.Height>=6)Result=desktop.Clone(selection,G.PixelFormat.Format32bppArgb);
    Close();
   };
  }
  void UpdateRegion(D.Point p){
   selection=D.Rectangle.Intersect(ClientRectangle,D.Rectangle.FromLTRB(Math.Min(origin.X,p.X),Math.Min(origin.Y,p.Y),Math.Max(origin.X,p.X),Math.Max(origin.Y,p.Y)));Invalidate();
  }
  protected override void OnPaint(F.PaintEventArgs e){
   var g=e.Graphics;g.DrawImageUnscaled(desktop,0,0);
   using(var dim=new D.SolidBrush(D.Color.FromArgb(105,0,0,0)))g.FillRectangle(dim,ClientRectangle);
   if(!selection.IsEmpty){
    g.DrawImage(desktop,selection,selection,D.GraphicsUnit.Pixel);
    using(var pen=new D.Pen(D.Color.DeepSkyBlue,2))g.DrawRectangle(pen,selection);
   }else{
    var screen=F.Screen.FromPoint(F.Cursor.Position).Bounds;
    var loc=PointToClient(new D.Point(screen.Left+28,screen.Top+30));
    using(var font=new D.Font("Microsoft YaHei UI",13))F.TextRenderer.DrawText(g,"  拖动框选文字    ·    Esc 或右键取消  ",font,loc,D.Color.White,D.Color.FromArgb(30,32,37));
   }
  }
  protected override void Dispose(bool disposing){if(disposing&&desktop!=null)desktop.Dispose();base.Dispose(disposing);}
 }
 static bool Han(char c){return c>='\u3400'&&c<='\u9fff';}
 static async Task<string> Recognize(D.Bitmap input){return await Detect(input,input.Height<40?1.7:1.0,true);}
 static async Task<string> Detect(D.Bitmap input,double scale,bool refine){
  var engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("zh-Hans-CN"))??OcrEngine.TryCreateFromUserProfileLanguages();
  if(engine==null)throw new InvalidOperationException("请在 Windows 语言设置中安装中文 OCR 组件");
  double factor=Math.Min(scale,Math.Min(3600,OcrEngine.MaxImageDimension)/(double)Math.Max(input.Width,input.Height));
  int w=Math.Max(1,(int)(input.Width*factor)),h=Math.Max(1,(int)(input.Height*factor));
  byte[] pixels=new byte[w*h*4];
  using(var img=new D.Bitmap(w,h,G.PixelFormat.Format32bppArgb)){
   using(var g=D.Graphics.FromImage(img)){
    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
    g.DrawImage(input,0,0,w,h);
   }
   var data=img.LockBits(new D.Rectangle(0,0,w,h),G.ImageLockMode.ReadOnly,G.PixelFormat.Format32bppArgb);
   try{Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{img.UnlockBits(data);}
  }
  using(var bitmap=SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(),BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)){
   var result=await engine.RecognizeAsync(bitmap);
   if(refine){
   var heights=new System.Collections.Generic.List<double>();
   foreach(var line in result.Lines)foreach(var word in line.Words)
    if(word.BoundingRect.Height>=6)heights.Add(word.BoundingRect.Height);
   heights.Sort();
   double median=heights.Count==0?10:heights[heights.Count/2];
   bool split=System.Text.RegularExpressions.Regex.IsMatch(result.Text,@"[刂讠氵亻扌忄纟阝饣衤冫艹辶]");
   if(split||median<16||median>25){
    double ratio=split&&median>=20?.66:Math.Min(2.5,Math.Max(.42,20/median));
    var adjusted=await Detect(input,scale*ratio,false);
    if(adjusted.Length>0&&(!split||!System.Text.RegularExpressions.Regex.IsMatch(adjusted,@"[刂讠氵亻扌忄纟阝饣衤冫艹辶]"))&&(result.Lines.Count==0||adjusted.Length>=result.Text.Replace(" ","").Length*.8))return adjusted;
   }
  }
   var text=new StringBuilder();
   foreach(var line in result.Lines){
    var row=new StringBuilder();
    foreach(var word in line.Words){
     string s=word.Text;if(s.Length==0)continue;
     if(row.Length>0&&!Han(row[row.Length-1])&&!Han(s[0])&&char.IsLetterOrDigit(s[0])&&char.IsLetterOrDigit(row[row.Length-1]))row.Append(' ');
     row.Append(s);
    }
    if(row.Length>0)text.AppendLine(row.ToString());
   }
   return text.ToString().Trim();
  }
 }
 sealed class TranslationReply{public int responseStatus{get;set;} public TranslationData responseData{get;set;}}
 sealed class TranslationData{public string translatedText{get;set;}}
 static async Task<string> TranslateText(string text){
  int cn=0,en=0;foreach(char c in text){if(Han(c))cn++;else if(char.IsLetter(c))en++;}
  string pair=cn*3>en?"zh-CN%7Cen":"en%7Czh-CN";
  var result=new StringBuilder();
  for(int i=0;i<text.Length;){
   int n=Math.Min(450,text.Length-i);
   while(n>1&&Encoding.UTF8.GetByteCount(text.Substring(i,n))>470)n--;
   if(i+n<text.Length){
    int cut=text.LastIndexOfAny("。！？.!?\n ".ToCharArray(),i+n-1,n);if(cut>=i+n/2)n=cut-i+1;
    if(char.IsHighSurrogate(text[i+n-1]))n--;
   }
   var part=text.Substring(i,n).Trim();i+=n;
   if(part.Length==0)continue;
   var req=WebRequest.CreateHttp("https://api.mymemory.translated.net/get?langpair="+pair+"&q="+Uri.EscapeDataString(part));
   req.AllowAutoRedirect=false;
   using(var timer=new System.Threading.Timer(delegate{req.Abort();},null,20000,-1))
   using(var response=await req.GetResponseAsync())
   using(var reader=new StreamReader(response.GetResponseStream())){
    var reply=new JavaScriptSerializer().Deserialize<TranslationReply>(await reader.ReadToEndAsync());
    if(reply==null||reply.responseStatus!=200||reply.responseData==null||string.IsNullOrWhiteSpace(reply.responseData.translatedText))throw new IOException("翻译额度不足或服务不可用");
    result.AppendLine(WebUtility.HtmlDecode(reply.responseData.translatedText));
   }
  }
  return result.ToString().Trim();
 }
 string original="",translated="";
 bool capturing,closing,translationAccepted;
 void InsertResult(string text){if(string.IsNullOrWhiteSpace(text))return;box.SelectAll();box.SelectedText=text;box.CaretIndex=0;box.ScrollToHome();}
 async void CaptureText(bool translate){
  if(capturing||closing)return;
  capturing=true;
  try{
   Hide();await Task.Delay(230);if(closing)return;
   D.Bitmap region;
   using(var snip=new Snip()){snip.ShowDialog();region=snip.Result;}
   Restore();
   if(region==null){Info("已取消框选");return;}
   Info("正在本机识别…");
   string previous=box.Text;
   string src;
   using(region)src=await Task.Run(()=>Recognize(region));
   if(closing)return;
   if(string.IsNullOrWhiteSpace(src)){Info("没有识别到文字，请框选清晰的文字区域");return;}
   original=src;translated="";VisiblePart("original",true);VisiblePart("translated",false);
   if(previous==box.Text)InsertResult(src);
   if(!translate){Info("本地识别完成 · "+src.Length+" 字符");return;}
   if(!translationAccepted){
    if(MessageBox.Show(this,"翻译会将识别出的文字发送到 MyMemory 在线服务，截图保留在本机。请勿发送敏感内容。本次运行期间允许翻译吗？","在线翻译",MessageBoxButton.YesNo,MessageBoxImage.Information,MessageBoxResult.No)!=MessageBoxResult.Yes){Info("已保留本地识别原文");return;}
    translationAccepted=true;
   }
   Info("已识别，正在通过 MyMemory 翻译…");
   translated=await TranslateText(src);
   if(closing)return;
   VisiblePart("translated",true);
   if(box.Text.Replace("\r","")==src.Replace("\r",""))InsertResult(translated);
   Info("翻译完成，可切换原文和译文");
  }catch(Exception ex){
   if(!closing){if(!IsVisible)Restore();Info((translate&&original!=""?"翻译或识别失败，已保留文本 · ":"识别失败 · ")+ex.Message);}
  }finally{capturing=false;}
 }
 void SetupExtras(){
  ClickOn("ocr",()=>CaptureText(false));ClickOn("translate",()=>CaptureText(true));
  ClickOn("original",()=>InsertResult(original));ClickOn("translated",()=>InsertResult(translated));
  ClickOn("resume",()=>{if(remainder!=null)ReadText(remainder);});
  Closed+=delegate{closing=true;};
 }
}
