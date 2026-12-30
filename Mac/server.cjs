'use strict'
const {Client,check,decision,date}=require('./api.cjs')

const state={rooms:[],sel:-1,rows:[],hist:[],mode:'未连接',time:'',busy:false,watch:false,log:[],rule:{period:15,idle:120,zero:10,smart:10,paid:15,roi:6}}
let api,timer,since='',back=1,fails=0,seq=0
const room=()=>state.rooms[state.sel],now=()=>new Date(Date.now()+28800000).toISOString().slice(0,19).replace('T',' ')
function log(s){state.log.unshift(now()+'　'+s);state.log.length=Math.min(state.log.length,100)}
function stop(){clearTimeout(timer);seq++;state.watch=false;state.next=0;since='';fails=0;state.mode=room()?'手动查看':'未连接'}
function select(i){check(state.rooms[i],'请选择直播间');stop();state.sel=i;state.rows=[];state.hist=[];state.time='';state.log=[];state.mode='手动查看'}
async function refresh(){
 const rows=await api.read(room())
 state.rows=rows.map(t=>({...t,tip:decision(t,state.rule)}));state.time=now()
 const active=rows.filter(t=>t.state==='PROCESSING')
 const sum=k=>active.length&&active.every(t=>t[k]!=null)?active.reduce((s,t)=>s+t[k],0):null
 state.hist.unshift({at:state.time,count:active.length,cost:sum('cost'),pay:sum('pay'),net:sum('net'),orders:sum('orders')})
 state.hist.length=Math.min(300,state.hist.length)
}
function schedule(seconds){state.next=Date.now()+seconds*1000;timer=setTimeout(poll,seconds*1000)}
async function poll(){
 if(!state.watch)return
 if(state.busy){schedule(1);return}
 const version=seq,r=room()
 state.busy=true
 try{
 const enabled=await api.verify(r)==='DELIVERY_OK'
 let day=since||date(),session=enabled?await api.live(r,day):''
 if(!session&&enabled){day=date(-back);back=back%6+1;session=await api.live(r,day)}
 if(seq!==version)return
 if(session){
 since=day;await refresh()
 if(seq!==version)return
 state.mode='直播中 · 自动盯盘'
 const signals=state.rows.filter(t=>t.tip.endsWith('止损')).map(t=>t.id+' '+t.tip).join('，')
 if(signals&&signals!==state.signal)log('仅提醒，未操作广告 · '+signals)
 state.signal=signals
 }else{since='';state.mode=enabled?'待播 · 等待开播':'待播 · 主计划不可投放';state.signal=''}
 fails=0;schedule(session?state.rule.period:state.rule.idle)
 }catch(e){if(seq===version){fails++;state.mode='数据未更新 · '+e.message;log(state.mode);schedule(fails>=3?60:state.rule.period)}}finally{state.busy=false}
}
async function act(x){
 if(x.op==='state')return
 if(x.op==='stop'){stop();return}
 check(!state.busy,'正在核对数据，请稍候')
 check(!state.watch||x.op==='refresh','请先停止盯盘')
 if(x.op==='start'){check(room(),'先连接直播间')
 for(const k of Object.keys(state.rule)){const v=x.rule[k];check(Number.isFinite(v)&&v>0,'规则应为正数');if(['period','idle'].includes(k))check(Number.isInteger(v)&&v>=(k==='period'?10:30)&&v<=86400,'巡检至少 10 秒，待播至少 30 秒')}
 state.rule=x.rule;state.watch=true;state.mode='正在核对直播状态';return poll()}
 state.busy=true
 try{
 if(x.op==='connect'){const next=new Client(x.key);const list=await next.discover(x.account);api=next;state.rooms=list;select(0);return}
 if(x.op==='clear'){stop();api=null;Object.assign(state,{rooms:[],rows:[],hist:[],sel:-1,mode:'未连接',log:[],time:'',signal:''});return}
 if(x.op==='select')return select(x.sel)
 check(room()&&room().plan===x.plan,'请连接或重新选择直播间')
 if(x.op==='refresh')return await refresh()
 if(x.op==='period'){check(/^\d{4}-\d{2}-\d{2}$/.test(x.start)&&/^\d{4}-\d{2}-\d{2}$/.test(x.end)&&x.end>=x.start&&x.end<=date()&&Date.parse(x.end)-Date.parse(x.start)<=30*86400000,'请选择 31 天以内的日期');return await api.read(room(),x.start,x.end)}
 if(x.op==='PAUSE'||x.op==='ENABLE'){
 const t=state.rows.find(t=>t.id===x.id)
 check(t&&x.time===state.time,'请刷新后核对任务')
 const action=x.op==='PAUSE'?'暂停':'恢复'
 try{await api.change(room(),t,x.op);await refresh()
 check(state.rows.find(a=>a.id===t.id)?.state===(x.op==='PAUSE'?'DISABLE':'PROCESSING'),'回查未确认')
 log(action+'已核实 · '+t.id)}catch(e){log(action+'未确认 · '+t.id+' · '+e.message);state.time='';throw Error(e.message+'，请在后台核实后再操作')}
 return}
 throw Error('未知操作')
 }finally{state.busy=false}
}

const {app,ipcMain,BrowserWindow,shell,Menu,dialog}=require('electron')
const path=require('node:path'),fs=require('node:fs')
app.setName('小梨子千川助手')
const qa=process.argv.includes('--verify-pear')
if(qa)app.setPath('userData',fs.mkdtempSync(path.join(app.getPath('temp'),'pearqa-')))
let win,leaving=false
if(!app.requestSingleInstanceLock())app.quit()
else{
 app.on('second-instance',()=>{if(win){win.restore();win.show();win.focus()}})
 app.on('activate',()=>{if(win){win.restore();win.show()}})
 app.whenReady().then(async()=>{
 const pref=path.join(app.getPath('userData'),'close-mode.txt')
 let closeMode=fs.existsSync(pref)?fs.readFileSync(pref,'utf8'):'ask'
 function saveClose(mode){fs.writeFileSync(pref,mode);closeMode=mode}
 win=new BrowserWindow({width:1320,height:844,minWidth:960,minHeight:640,show:false,backgroundColor:'#fff8ea',icon:path.join(__dirname,'icon.png'),webPreferences:{preload:path.join(__dirname,'preload.cjs'),sandbox:true,contextIsolation:true,nodeIntegration:false,backgroundThrottling:false}})
 if(process.platform==='darwin')app.dock.setIcon(path.join(__dirname,'icon.png'))
 Menu.setApplicationMenu(Menu.buildFromTemplate([{label:'千川助手',submenu:[{role:'about'},{role:'hide'},{role:'quit'}]},{role:'editMenu'},{role:'windowMenu'}]))
 win.webContents.setWindowOpenHandler(({url})=>{if(url==='https://open.oceanengine.com/api-key')shell.openExternal(url);return {action:'deny'}})
 win.webContents.on('will-navigate',e=>e.preventDefault())
 win.webContents.session.setPermissionRequestHandler((wc,permission,callback)=>callback(false))
 ipcMain.handle('command',async(event,x)=>{
 if(event.sender!==win.webContents||event.senderFrame!==win.webContents.mainFrame)throw Error('窗口无效')
 if(x.op==='guide')return fs.readFileSync(path.join(__dirname,'guide.txt'),'utf8')
  if(x.op==='exit'){if(state.busy&&!state.watch)return {error:'请等待本次请求完成'};leaving=true;stop();app.quit();return {}}
 if(x.op==='preference'){if(['min','quit','ask'].includes(x.mode))saveClose(x.mode);return {mode:closeMode}}
 try{const result=await act(x);return {result,state}}catch(e){return {state,error:e.message}}
 })
 win.on('close',e=>{
 if(leaving||qa)return
 e.preventDefault()
 if(state.busy&&!state.watch){dialog.showMessageBoxSync(win,{message:'正在核对请求，请稍后再退出。'});return}
 const choice=closeMode==='min'?0:closeMode==='quit'?1:dialog.showMessageBoxSync(win,{message:'关闭千川助手？',detail:'最小化后继续盯盘。彻底退出会结束本次监控，不会暂停广告。',buttons:['最小化','彻底退出','取消'],cancelId:2})
 if(choice===0)win.minimize()
 if(choice===1){leaving=true;stop();app.quit()}
 })
 await win.loadFile(path.join(__dirname,'index.html'))
 if(qa){
 const page=win.webContents
 await new Promise(resolve=>setTimeout(resolve,650))
 const result=await page.executeJavaScript("(()=>{const b=[...document.querySelectorAll('nav button')];const order=b.map(x=>x.textContent);for(let x of b){x.click();if(document.getElementById(x.dataset.go).hidden)throw Error('panel')};const guide=document.getElementById('guide').textContent.includes('未找到直播计划');document.querySelector('#to-account').click();return {order,guide,visible:!!document.getElementById('connect').offsetWidth,api:document.querySelector('a').href}})()")
 fs.writeFileSync('qa-result.json',JSON.stringify(result))
 fs.writeFileSync('qa.png',(await page.capturePage()).toPNG())
 app.exit(0)
 }else win.show()
 }).catch(e=>{if(qa)fs.writeFileSync('qa-error.txt',String(e));else dialog.showErrorBox('启动失败',e.message);app.exit(1)})
}


