using System;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
partial class Reader {
 string remainder;
 int progress,total;
 static int Segment(string text,int start,int limit){
 int n=Math.Min(limit,text.Length-start);
 if(start+n<text.Length){
 int end=text.LastIndexOfAny("。！？；\n.!?".ToCharArray(),start+n-1,n);
 if(end>=start+n/2)n=end-start+1;
 if(char.IsHighSurrogate(text[start+n-1]))n--;
 }
 return n;
 }
 static bool Speakable(string text){foreach(char c in text)if(char.IsLetterOrDigit(c))return true;return false;}
 async Task Continuous(string text,int v){
 string token=key.Password.Trim();
 if(!EdgeVoice&&token==""){Info("请先输入 DeepSeek API Key");return;}
 bool spoken=false;
 using(var output=new PcmOutput()){
 player=output;
 for(int i=0;i<text.Length;){
 int n=Segment(text,i,EdgeVoice?600:900);
 string part=text.Substring(i,n);
 if(Speakable(part)){
 progress=i;
 for(int attempt=0;;attempt++){
 if(v!=version)return;
 while(paused||output.Pending()>100){await Task.Delay(80);if(v!=version)return;}
 Exception error=null;try{
 if(EdgeVoice)await MicrosoftVoice(part,v,output);
 else await DeepPart(part,v,output,token);
 if(v!=version)return;
 spoken=true;break;
 }catch(Exception ex){error=ex;}
 if(v!=version)return;
 if(attempt>=2||error is FileNotFoundException||error is System.ComponentModel.Win32Exception){
 while(output.Pending()>0){await Task.Delay(50);if(v!=version)return;}
 throw error;
 }
 status.Text="连接中断，正在重试 "+(attempt+1)+"/2";
 await Task.Delay(1200*(attempt+1));
 }
 }
 i+=n;
 }
 while(output.Pending()>0){await Task.Delay(40);if(v!=version)return;}
 Info(spoken?"朗读完毕":"没有可朗读的文字");
 }
 }
 static EventWaitHandle signal;
 static RegisteredWaitHandle listener;
 static bool First(){
 bool created;
 signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\QingDu.Activate.2",out created);
 if(!created)signal.Set();
 return created;
 }
 void Listen(){
 listener=ThreadPool.RegisterWaitForSingleObject(signal,delegate{
 if(!closing&&!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(Restore));
 },null,-1,false);
 Closed+=delegate{listener.Unregister(null);signal.Dispose();};
 }
}
