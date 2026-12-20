const {app,BrowserWindow,Menu,Tray,globalShortcut,clipboard,ipcMain,safeStorage,dialog,systemPreferences,nativeImage,nativeTheme}=require('electron')
const path=require('node:path'),fs=require('node:fs'),os=require('node:os')
const {execFile,spawn}=require('node:child_process')
const run=require('node:util').promisify(execFile)
const here=(s)=>path.join(__dirname,s)
const voices=['Yunyang','Yunxi','Yunxia','Yunjian']
const test=process.argv.includes('--ui-check')
let w,tray,quitting=false,proc,request,keyPath,busy=false
if(!app.requestSingleInstanceLock()){app.quit();return}
function show(){if(!w)return;if(w.isMinimized())w.restore();w.show();w.focus()}
app.on('second-instance',show)
app.on('activate',show)
app.on('before-quit',()=>{quitting=true;stop();globalShortcut.unregisterAll()})
function stop(){if(proc)proc.kill();if(request)request.abort();request=proc=null}
const send=(...args)=>w.webContents.send('command',...args)
async function selection(){
 if(!systemPreferences.isTrustedAccessibilityClient(true))throw Error('请在系统设置中允许轻读使用辅助功能，再重新尝试')
 const before=clipboard.readText()
 await new Promise(r=>setTimeout(r,180))
 await run('/usr/bin/osascript',['-e','tell application "System Events" to keystroke "c" using command down'])
 await new Promise(r=>setTimeout(r,250))
 const text=clipboard.readText()
 if(!text.trim()||before===text)throw Error('未检测到新选区，若内容相同请按 ⌥W 朗读剪贴板')
 send('read',text)
}
async function capture(){
 if(busy)return ''
 busy=true
 const dir=fs.mkdtempSync(path.join(os.tmpdir(),'QingDu-')),file=path.join(dir,'crop.png')
 try{
   w.hide();await new Promise(r=>setTimeout(r,240))
   try{await run('/usr/sbin/screencapture',['-i','-x','-s',file])}
   catch{if(systemPreferences.getMediaAccessStatus('screen')!=='granted')throw Error('请允许轻读录制屏幕并重新启动');return ''}
   if(!fs.existsSync(file))return ''
   return (await run('/usr/bin/osascript',['-l','JavaScript',here('vision.js'),file],{timeout:60000,maxBuffer:4e6})).stdout.trim()
 }finally{fs.rmSync(file,{force:true});fs.rmdirSync(dir);busy=false;show()}
}
async function translate(text){
 const ans=await dialog.showMessageBox(w,{message:'将识别文字发送至 MyMemory 进行中英互译？',detail:'截图仅在本机处理。请勿上传敏感文字。',buttons:['取消','翻译'],cancelId:0,defaultId:0})
 if(!ans.response)return ''
 const lang=(text.match(/[一-龥]/g)||[]).length*3>(text.match(/[A-Za-z]/g)||[]).length?'zh-CN|en':'en|zh-CN'
 let out=[],part=''
 async function push(){
  if(!part.trim())return
  const url='https://api.mymemory.translated.net/get?'+new URLSearchParams({q:part,langpair:lang})
  const r=await fetch(url,{signal:AbortSignal.timeout(20000),redirect:'error'})
  const data=await r.json()
  if(+data.responseStatus!==200||!data.responseData?.translatedText)throw Error('翻译不可用，原文已保留')
  out.push(data.responseData.translatedText)
 }
 for(const c of text){if(Buffer.byteLength(part+c)>470){await push();part=''}part+=c}
 await push();return out.join('\n')
}
function synth({text,voice,key}){
 if(!text||text.length>1500)throw Error('无效的朗读片段')
 if(voices.includes(voice)){
  return new Promise((resolve,reject)=>{
   const p=spawn(path.join(process.resourcesPath,'python/bin/python3.12'),['-I','-B',here('speak.py'),'zh-CN-'+voice+'Neural'],{stdio:['pipe','pipe','ignore']})
   proc=p;const chunks=[];const timer=setTimeout(()=>p.kill(),65000)
   p.stdout.on('data',c=>chunks.push(c));p.once('error',reject);p.stdin.on('error',()=>{})
   p.once('close',code=>{clearTimeout(timer);if(proc===p)proc=null
    if(code||!chunks.length)reject(Error('微软语音连接失败'));else resolve(Buffer.concat(chunks))})
   p.stdin.end(text)
  })
 }
 if(!['stella','tide'].includes(voice))throw Error('音色不可用')
 const token=key.trim()||loadKey()
 if(!token)throw Error('请先填写 DeepSeek API Key')
 const ac=new AbortController();request=ac
 return fetch('https://api.deepseek.com/v1/tools/tts',{method:'POST',redirect:'error',signal:AbortSignal.any([ac.signal,AbortSignal.timeout(90000)]),headers:{Authorization:'Bearer '+token,'Content-Type':'application/json'},body:JSON.stringify({text,voice_id:voice,format:'wav'})}).then(async r=>{
  if(!r.ok)throw Error('DeepSeek 请求失败 '+r.status)
  return Buffer.from(await r.arrayBuffer())
 }).finally(()=>{if(request===ac)request=null})
}
function loadKey(){return fs.existsSync(keyPath)?safeStorage.decryptString(fs.readFileSync(keyPath)):''}
app.whenReady().then(async()=>{
 keyPath=path.join(app.getPath('userData'),'token.bin')
 const preferences=path.join(app.getPath('userData'),'preferences.json')
 let prefs={hide:true,initialized:false}
 if(fs.existsSync(preferences))try{Object.assign(prefs,JSON.parse(fs.readFileSync(preferences,'utf8')))}catch{}
 const savePrefs=()=>fs.writeFileSync(preferences,JSON.stringify(prefs))
 if(!test&&!prefs.initialized){
  try{app.setLoginItemSettings({openAtLogin:true});prefs.initialized=true;savePrefs()}catch(e){console.error(e.message)}
 }
 const modes=['system','light','dark']
 nativeTheme.themeSource=modes.includes(prefs.theme)?prefs.theme:'system'
 const canvas=()=>nativeTheme.shouldUseDarkColors?'#141518':'#F5F7FA'
 let glass=false
 function syncWindow(){
   try {
    const use=process.platform==='darwin'&&!nativeTheme.prefersReducedTransparency&&!nativeTheme.shouldUseHighContrastColors
    if(use!==glass)w.setVibrancy(use?'under-window':null)
    glass=use
   }catch{glass=false}
   w.setBackgroundColor(glass?'#00000000':canvas())
 }
 const appearance=mode=>{
   if(modes.includes(mode)){
     prefs.theme=mode
     if(!test)savePrefs()
     nativeTheme.themeSource=mode
   }
   return {mode:nativeTheme.themeSource,night:nativeTheme.shouldUseDarkColors,glass}
 }
 const cmds={appearance,hidePref:on=>{if(typeof on==='boolean'){prefs.hide=on;savePrefs()}return prefs.hide},capture,translate,synth,stop,clip:()=>clipboard.readText(),pin:on=>w.setAlwaysOnTop(!!on),
  saved:()=>fs.existsSync(keyPath),save:s=>{if(!s.trim()||!safeStorage.isEncryptionAvailable())throw Error('需要有效密钥和可用的钥匙串');fs.writeFileSync(keyPath,safeStorage.encryptString(s.trim()),{mode:0o600})},forget:()=>fs.rmSync(keyPath,{force:true}),
  login:()=>app.getLoginItemSettings().openAtLogin,auto:on=>app.setLoginItemSettings({openAtLogin:!!on})}
 ipcMain.handle('action',(e,name,arg)=>{if(e.sender!==w.webContents||!Object.hasOwn(cmds,name))throw Error('未知操作');return cmds[name](arg)})
 w=new BrowserWindow({width:796,height:645,minWidth:755,minHeight:555,show:false,titleBarStyle:'hiddenInset',backgroundColor:canvas(),webPreferences:{backgroundThrottling:!test,preload:here('preload.cjs'),sandbox:true,contextIsolation:true,nodeIntegration:false}})
 syncWindow()
 nativeTheme.on('updated',()=>{
   if(w.isDestroyed())return
   syncWindow()
   send('appearance',appearance())
 })
 w.webContents.on('will-navigate',e=>e.preventDefault())
 w.webContents.setWindowOpenHandler(()=>({action:'deny'}))
 w.on('close',e=>{if(!quitting){e.preventDefault();if(prefs.hide)w.hide();else app.quit()}})
 Menu.setApplicationMenu(Menu.buildFromTemplate([{role:'appMenu'},{role:'editMenu'},{role:'windowMenu'}]))
 await w.loadFile(here('index.html'))
 if(test){
  await new Promise(r=>setTimeout(r,700))
  await w.webContents.executeJavaScript("(async()=>{const el=id=>document.getElementById(id),v=el('voice');v.selectedIndex=2;v.onchange();await el('star').onclick();if(v.options[0].value!=='Yunxia')throw Error('pin');await el('star').onclick();v.selectedIndex=0;v.onchange();el('box').value='测试';await el('clear').onclick();if(el('box').value)throw Error('clear')})()")
  w.setSize(755,555)
  await w.webContents.executeJavaScript(`(async()=>{
    await $('gear').onclick()
    voice.value='tide';voice.onchange()
    source='Hello';dest='你好'
    $('src').hidden=$('dst').hidden=$('resume').hidden=false
    put(dest)
  })()`)
  for(const mode of ['light','dark','system']){
   await w.webContents.executeJavaScript("document.querySelector('[data-mode="+mode+"]').onclick()")
   await w.webContents.executeJavaScript(`document.body.offsetHeight; document.getAnimations().forEach(a=>a.finish())`)
   await new Promise(r=>setTimeout(r,120))
   const report=await w.webContents.executeJavaScript(`(()=>{
     const bad=[...document.querySelectorAll('button,.row,body')].filter(e=>e.scrollWidth>e.clientWidth+1||e.scrollHeight>e.clientHeight+1)
     return {theme:document.documentElement.dataset.theme,editor:box.clientHeight,overflow:bad.map(e=>e.id||e.tagName)}
   })()`)
   fs.writeFileSync('compact-'+mode+'.png',(await w.webContents.capturePage()).toPNG())
   if(report.editor<60||report.overflow.length||(mode!=='system'&&report.theme!==mode)){
    fs.writeFileSync('layout-error.log',JSON.stringify(report));app.exit(1);return
   }
  }
  await w.webContents.executeJavaScript("settings(false);$('resume').hidden=true")
  const info=await w.webContents.executeJavaScript("document.body.innerText+' / '+Array.from(document.querySelectorAll('option')).map(o=>o.text).join(',')")
  fs.writeFileSync('ui.log',info);fs.writeFileSync('ui.png',(await w.webContents.capturePage()).toPNG());app.quit();return
 }
 tray=new Tray(nativeImage.createFromPath(here('tray.png')).resize({width:18,height:18}))
 tray.setContextMenu(Menu.buildFromTemplate([{label:'打开轻读',click:show},{label:'停止',click:()=>send('stop')},{role:'quit',label:'退出'}]))
 const keys={'Alt+Q':selection,'Alt+W':()=>send('read',clipboard.readText()),'Alt+J':()=>send('stop'),'Alt+T':()=>send('translate'),'Alt+O':()=>send('ocr'),'F4':()=>send('ocr')}
 for(const [key,fn] of Object.entries(keys))if(!globalShortcut.register(key,()=>Promise.resolve(fn()).catch(e=>{show();send('error',e.message)})))send('error',key+' 已被占用')
 if(!app.getLoginItemSettings().wasOpenedAtLogin)show()
})
