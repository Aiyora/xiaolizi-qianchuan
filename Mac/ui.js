'use strict'
const $=id=>document.getElementById(id)
const menu=[['live','▣','直播投放'],['watch','◫','自动盯盘'],['detail','☷','追投明细'],['trend','◷','时段复盘'],['calc','⊞','规则试算'],['book','▤','经营账本'],['log','♧','消息中心'],['account','◎','账号管理'],['source','▥','数据源'],['help','？','操作指南']]
let s={},pending=false,finished=false,screenName='account',signature='',latest=0
const safe=v=>String(v??'—').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;')
const money=v=>v==null?'—':v.toFixed(2)
const ratio=(a,b)=>b>0&&a!=null?money(a/b):'—'
const date=n=>new Date(Date.now()+28800000+n*86400000).toISOString().slice(0,10)
const go=name=>{
 screenName=name
 for(const [key,,title] of menu){$(key).hidden=key!==name;$('to-'+key).classList.toggle('active',key===name);if(key===name)$('title').textContent=title}
 window.scrollTo(0,0)
}
$('nav').innerHTML=menu.map(([k,i,t])=>'<button data-go="'+k+'" id="to-'+k+'"><i>'+i+'</i>'+t+'</button>').join('')
document.querySelectorAll('[data-go]').forEach(b=>b.onclick=()=>go(b.dataset.go))
document.onkeydown=e=>{if(e.key==='F1'){e.preventDefault();go('help')}}
function fields(obj){return Object.entries(obj).map(([k,t])=>'<label>'+t+'<input type="number" min="0" id="'+k+'"></label>').join('')}
const rules={period:'直播间隔（秒）',idle:'待播间隔（秒）',zero:'素材放量无单 ≥ 元',smart:'一键起量无单 > 元',paid:'有单消耗 ≥ 元',roi:'净 ROI 低于'}
$('rules').innerHTML=fields(rules)
$('ledger').innerHTML=fields({income:'净结算',goods:'商品成本',shipping:'运费包装',labor:'人工及其他',spend:'千川整体消耗',brand:'品广消费（选填）'})
function nums(names){return names.map(k=>{if(!$(k).value||+$(k).value<0)throw Error('请填写有效金额或数量，零值请填 0');return +$(k).value})}
$('profit').onclick=()=>{try{const [a,b,c,d,e]=nums(['income','goods','shipping','labor','spend']);let before=a-b-c-d-e;$('total').textContent='扣品广前 ¥'+money(before)+($('brand').value?'　扣品广后 ¥'+money(before-nums(['brand'])[0]):'')}catch(e){$('total').textContent=e.message}}
$('evaluate').onclick=()=>{try{
 const [cost,orders,net]=nums(['cost','orders','net']),kind=$('kind').value
 const tip=kind==='控成本'?'仅观察':!orders?(kind==='一键起量'?cost>+$('smart').value:cost>=+$('zero').value)?'无单止损':'观察':cost>0&&cost>=+$('paid').value&&net/cost<+$('roi').value?'低投产止损':'观察'
 $('decision').textContent='净 ROI '+ratio(net,cost)+'　'+tip
}catch(e){$('decision').textContent=e.message}}
function table(head,body){return body.length?'<table><thead><tr>'+head.map(t=>'<th>'+t+'</th>').join('')+'</tr></thead><tbody>'+body.join('')+'</tbody></table>':'<p>暂无记录</p>'}
const status=k=>({PROCESSING:'调控中',DISABLE:'已暂停',FROZEN:'已终止'})[k]||k
function showTasks(data,manual){
 return table(['任务 / 类型','状态','预算','消耗','支付单','支付成交','支付ROI','净成交','净ROI',manual?'操作':'素材 ID'],data.map(t=>{
 const op=t.state==='PROCESSING'?'PAUSE':t.state==='DISABLE'?'ENABLE':''
 const b=op&&!s.watch&&s.time?'<button data-id="'+t.id+'" data-op="'+op+'">'+(op==='PAUSE'?'暂停':'恢复')+'</button>':'—'
 return '<tr><td>'+safe(t.name)+'<small>'+safe(t.kind)+' · '+safe(t.id)+'</small></td><td>'+safe(status(t.state))+(manual?'<small class="red">'+safe(t.tip)+'</small>':'')+'</td><td>'+money(t.budget)+'</td><td>'+money(t.cost)+'</td><td>'+safe(t.orders)+'</td><td>'+money(t.pay)+'</td><td>'+ratio(t.pay,t.cost)+'</td><td>'+money(t.net)+'</td><td>'+money(t.roi)+'</td><td>'+(manual?b:safe(t.material))+'</td></tr>'}))
}
function list(){
 const f=$('find').value,k=$('type').value
 $('tasks').innerHTML=showTasks((s.rows||[]).filter(t=>[status(t.state),t.kind,'全部'].includes(k)&&(t.name+' '+t.id+' '+t.material).includes(f)),true)
}
function draw(){
 const r=s.rooms[s.sel]
 $('info').textContent=s.mode+(s.time?'　·　上次任务数据 '+s.time:'')+(s.busy?'　·　读取中…':'')
 $('next').textContent=s.watch&&s.next?'下次检查约 '+Math.max(0,Math.ceil((s.next-Date.now())/1000))+' 秒':''
 $('stop').disabled=!s.watch
 $('start').disabled=!r||s.watch||s.busy
 $('refresh').disabled=!r||s.busy
 $('rooms').disabled=s.watch||s.busy
 const sig=JSON.stringify([s.rooms,s.sel,s.time,s.watch,s.log])
 if(sig===signature)return
 signature=sig
 $('rooms').innerHTML=r?s.rooms.map((a,i)=>'<option value="'+i+'">'+safe(a.name)+' · '+a.plan+'</option>').join(''):'<option>尚未连接</option>'
 $('rooms').value=r?s.sel:'尚未连接'
 $('accounts').textContent=r?'已读取 '+s.rooms.length+' 个直播计划 · '+r.name:'尚未连接'
 $('sourceText').textContent=r?r.name+'\n广告主 ID　'+r.account+'\n主计划 ID　'+r.plan:'尚未授权'
 $('events').textContent=s.log.join('\n')||'暂无事件'
 const a=s.hist[0]||{}
 $('metrics').innerHTML=Object.entries({'任务消耗':money(a.cost),'支付成交':money(a.pay),'支付 ROI':ratio(a.pay,a.cost),'净成交':money(a.net),'净 ROI':ratio(a.net,a.cost),'支付订单':a.orders??'—'}).map(([k,v])=>'<div>'+k+'<b>'+v+'</b></div>').join('')
 $('history').innerHTML=table(['采集时间','在投','消耗','支付成交','支付 ROI','净成交','净 ROI'],s.hist.map(t=>'<tr>'+[t.at,t.count,money(t.cost),money(t.pay),ratio(t.pay,t.cost),money(t.net),ratio(t.net,t.cost)].map(v=>'<td>'+v+'</td>').join('')+'</tr>'))
 for(const k of Object.keys(rules)){if(!$(k).value)$(k).value=s.rule[k];$(k).disabled=s.watch}
 list()
}
async function send(op,options={}){
 if(finished||pending&&op==='state')return
 if(pending&&op!=='stop')return
 const n=++latest
 if(op!=='state'){pending=true;$('err').textContent='';$('info').textContent='处理中，请稍候…'}
 try{
 const data=await window.pear.send({op,plan:s.rooms?.[s.sel]?.plan,...options})
 if(n!==latest)return
 if(data.state){s=data.state;draw()}
 if(data.error)throw Error(data.error)
 if(op==='connect'||op==='select'||op==='clear')$('past').textContent=''
 if(op==='connect'){go('live');pending=false;await send('refresh')}
 if(op==='period')$('past').innerHTML=showTasks(data.result,false)
 
 }catch(e){$('err').textContent=e.message+'　请核对连接与授权状态。';window.scrollTo(0,0)}
 finally{if(n===latest)pending=false}
}
$('rooms').onchange=()=>send('select',{sel:+$('rooms').value})
$('connect').onclick=()=>{const key=$('key').value.trim();$('key').value='';send('connect',{key,account:$('accountId').value.trim()})}
$('start').onclick=()=>send('start',{rule:Object.fromEntries(Object.keys(rules).map(k=>[k,+$(k).value]))})
for(const k of ['clear','refresh','stop','exit'])$(k).onclick=()=>send(k)
$('from').value=$('to').value=date(0)
$('lookup').onclick=()=>{$('past').textContent='';send('period',{start:$('from').value,end:$('to').value})}
$('find').oninput=list;$('type').onchange=list
$('tasks').onclick=e=>{
 const b=e.target.dataset,t=s.rows.find(t=>t.id===b.id)
 if(t&&confirm(s.rooms[s.sel].name+' · '+t.name+'\n任务 '+t.id+'　预算 '+money(t.budget)+'\n'+(b.op==='PAUSE'?'确认暂停此任务？':'恢复会继续消耗预算，确认恢复？')))send(b.op,{id:t.id,time:s.time})
}
window.pear.send({op:'guide'}).then(text=>$('guide').textContent=text)
go('account');send('state');setInterval(()=>send('state'),2500)

window.pear.send({op:'preference'}).then(r=>$('closing').value=r.mode)
$('closing').onchange=()=>window.pear.send({op:'preference',mode:$('closing').value})
