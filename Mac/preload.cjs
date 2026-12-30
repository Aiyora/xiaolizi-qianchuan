const {contextBridge,ipcRenderer}=require('electron')
contextBridge.exposeInMainWorld('pear',{send:x=>ipcRenderer.invoke('command',x)})