const $=id=>document.getElementById(id),invoke=qd.invoke
function statusText(t,state){
 const el=$('status')
 el.textContent=t
 el.dataset.state=state||(paused?'paused':player?'playing':'ready')
}
const report=e=>statusText(e.message||String(e),'error')
function applyTheme({mode,night,glass}){
 document.documentElement.dataset.theme=night?'dark':'light'
 document.documentElement.dataset.glass=String(glass)
 document.querySelectorAll('[data-mode]').forEach(b=>b.setAttribute('aria-pressed',b.dataset.mode===mode))
}
invoke('appearance').then(applyTheme).catch(report)
for(const b of document.querySelectorAll('[data-mode]')){
 b.onclick=()=>invoke('appearance',b.dataset.mode).then(applyTheme).catch(report)
}
function selectText(id){
 for(const name of ['src','dst'])$(name).setAttribute('aria-pressed',name===id)
}
const button=(id,fn)=>$(id).onclick=()=>Promise.resolve().then(fn).catch(report)
const names={Yunyang:'云扬　·　沉稳播报',Yunxi:'云希　·　清朗青年',Yunxia:'云夏　·　活泼少年',Yunjian:'云健　·　浑厚有力',system:'系统中文语音　·　离线',stella:'DeepSeek　·　海星',tide:'DeepSeek　·　暗潮'}
let pins=[],version=0,paused=false,player=null,cancel=null,remaining='',source='',dest=''
try{pins=JSON.parse(localStorage.pins||'[]').filter(v=>Object.hasOwn(names,v))}catch{pins=[]}
const voice=$('voice'),box=$('box')
function layout(v){
 $('currentVoice').textContent=names[v]
 const selected=pins.includes(v),local=v==='system',deep=['stella','tide'].includes(v)
 $('star').textContent=selected?'★ 已置顶':'☆ 置顶';$('star').classList.toggle('on',selected)
 $('keys').hidden=!deep;$('speed').hidden=!local;$('badge').hidden=local
 $('badge').textContent=deep?'● DeepSeek 在线':'● 微软在线'
 $('note').textContent=local?'使用 macOS 系统语音，文字仅在本机处理':deep?'文本将发送至 DeepSeek 并计费。保存密钥使用 macOS 钥匙串加密。':'普通话男声　·　朗读内容将发送给微软，无需密钥'
}
function list(selected){
 voice.replaceChildren()
 for(const v of new Set([...pins,...Object.keys(names)]))voice.add(new Option((pins.includes(v)?'★  ':'')+names[v],v))
 voice.value=selected||pins[0]||'Yunyang';layout(voice.value)
}
list()
button('star',()=>{const v=voice.value;pins=pins.includes(v)?pins.filter(i=>i!==v):[v,...pins];localStorage.pins=JSON.stringify(pins);list(v)})
voice.onchange=()=>{stop();layout(voice.value)}
$('rate').oninput=()=>$('mult').textContent=$('rate').value+'×'
button('pin',async()=>{const active=!$('pin').classList.contains('on');await invoke('pin',active);$('pin').classList.toggle('on',active);$('pin').title=active?'取消置顶':'置顶';$('pin').setAttribute('aria-pressed',active)})
box.oninput=()=>{
 $('count').textContent=box.value.length+' 字符'
 $('clear').disabled=!box.value&&!source&&!dest
 selectText(dest&&box.value===dest?'dst':source&&box.value===source?'src':'')
}
function put(s){box.value=s;box.oninput()}
button('clear',()=>{source=dest='';$('src').hidden=$('dst').hidden=true;put('');box.focus()})
button('save',async()=>{await invoke('save',$('key').value);$('key').value='';$('key').placeholder='已加密保存';statusText('密钥已保存')})
button('forget',async()=>{await invoke('forget');$('key').value='';$('key').placeholder='DeepSeek API Key';statusText('密钥已清除')})
invoke('saved').then(v=>{if(v)$('key').placeholder='已加密保存'}).catch(report)
invoke('login').then(v=>$('auto').checked=v).catch(report)
$('auto').onchange=()=>invoke('auto',$('auto').checked).catch(e=>{$('auto').checked=!$('auto').checked;report(e)})
function stop(){
 version++;paused=false;$('resume').hidden=true
 if(cancel)cancel()
 speechSynthesis.cancel();invoke('stop').catch(report);statusText('已停止')
}
function playPart(data,local,id){
 return new Promise((resolve,reject)=>{
  const url=local?null:URL.createObjectURL(new Blob([data],{type:['stella','tide'].includes(voice.value)?'audio/wav':'audio/mpeg'}))
  const p=local?new SpeechSynthesisUtterance(data):new Audio(url)
  player=p;let done=false
  function finish(err){
   if(done)return;done=true
   if(url){p.pause();URL.revokeObjectURL(url)}
   player=cancel=null
   if(err)reject(new Error('音频播放失败，请检查音色或输出设备'));else resolve()
  }
  cancel=()=>finish(false);p.onerror=()=>finish(true)
  if(local){p.lang='zh-CN';const chinese=speechSynthesis.getVoices().find(x=>x.localService&&/^zh[-_]CN/i.test(x.lang));if(chinese)p.voice=chinese;p.rate=Number($('rate').value);p.onend=()=>finish(false);speechSynthesis.speak(p)}
  else{p.onended=()=>finish(false);p.play().catch(()=>finish(true))}
 })
}
const delay=ms=>new Promise(r=>setTimeout(r,ms))
async function read(text){
 stop()
 if(!text.trim())return statusText('请先选择或粘贴文字')
 const id=version,v=voice.value,local=v==='system',key=$('key').value
 let start=0
 try{
 while(start<text.length&&id===version){
  let n=Math.min(start===0?85:240,text.length-start)
  if(start+n<text.length){
   const part=text.slice(start,start+n),end=Math.max(...Array.from('。！？；.?!\n',c=>part.lastIndexOf(c)))
   if(end>n/3)n=end+1
   if(/[\uD800-\uDBFF]/.test(part[n-1]))n--
  }
  const t=text.slice(start,start+n)
  if(/[\p{L}\p{N}]/u.test(t)){
   statusText('正在合成　'+(start+1)+' / '+text.length,'playing')
   let audio=t
   if(!local)for(let i=0;i<3;i++){
    try{audio=await invoke('synth',{text:t,voice:v,key});break}
    catch(e){if(id!==version)return;if(i===2||v==='stella'||v==='tide')throw e;await delay(900*(i+1));if(id!==version)return}
   }
   while(paused&&id===version)await delay(100)
   if(id!==version)return
   statusText('正在朗读　'+(start+1)+' / '+text.length,'playing')
   await playPart(audio,local,id)
  }
  start+=n
 }
 if(id===version)statusText('朗读完毕')
 }catch(e){if(id===version){remaining=text.slice(start);$('resume').hidden=false;report(e)}}
}
button('resume',()=>read(remaining))
button('pause',()=>{if(!player)return;paused=!paused;statusText(paused?'已暂停':'正在朗读');const p=voice.value==='system'?speechSynthesis:player;return paused?p.pause():p===speechSynthesis?p.resume():p.play()})
button('stop',stop);button('play',()=>read(box.value))
button('sample',()=>read('你好，欢迎使用轻读。午后的阳光穿过树叶，落在翻开的书页上。'))
button('paste',async()=>{const text=await invoke('clip');if(text.trim()){put(text);read(text)}else statusText('剪贴板中没有文字')})
async function capture(translate){
 statusText('框选文字，按 Esc 取消','playing')
 const value=await invoke('capture')
 if(!value)return statusText('已取消或没有识别到文字')
 source=value;dest='';put(value);$('src').hidden=false;$('dst').hidden=true;statusText('识别完成')
 if(translate){statusText('正在翻译…','playing');dest=await invoke('translate',value);if(dest){$('dst').hidden=false;if(box.value===value)put(dest)}statusText(dest?'翻译完成':'已保留原文')}
}
button('ocr',()=>capture(false));button('translate',()=>capture(true));button('src',()=>put(source));button('dst',()=>put(dest))
qd.listen((name,arg)=>{if(name==='read')read(arg);if(name==='stop')stop();if(name==='ocr'||name==='translate')capture(name==='translate').catch(report);if(name==='error')statusText(arg,'error');if(name==='appearance')applyTheme(arg)})

function settings(open){
 $('panel').hidden=!open
 $('gear').classList.toggle('on',open)
 $('gear').setAttribute('aria-expanded',String(open))
}
button('gear',()=>settings($('panel').hidden))
document.addEventListener('keydown',e=>{if(e.key==='Escape')settings(false)})
invoke('hidePref').then(on=>$('hide').checked=on).catch(report)
$('hide').onchange=()=>invoke('hidePref',$('hide').checked).catch(e=>{$('hide').checked=!$('hide').checked;report(e)})


const help=$('shortcuts')
help.onclick=()=>help.setAttribute('aria-expanded',help.getAttribute('aria-expanded')!=='true')
document.addEventListener('pointerdown',e=>{if(!e.target.closest('.help'))help.setAttribute('aria-expanded',false)})
document.addEventListener('keydown',e=>{if(e.key==='Escape'){help.setAttribute('aria-expanded',false);help.blur()}})
