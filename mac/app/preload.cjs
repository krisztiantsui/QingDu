const {contextBridge,ipcRenderer}=require('electron')
contextBridge.exposeInMainWorld('qd',{invoke:(action,arg)=>ipcRenderer.invoke('action',action,arg),listen:fn=>ipcRenderer.on('command',(_,name,arg)=>fn(name,arg))})
