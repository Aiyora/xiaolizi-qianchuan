'use strict'
const {setTimeout:wait}=require('node:timers/promises')
const base='v1.0/qianchuan/',task=base+'uni_promotion/ad/control_task/',goal='LIVE_PROM_GOODS'
const fields=['stat_cost_for_roi2_assist','total_pay_order_count_for_roi2_assist','total_pay_order_gmv_include_coupon_for_roi2_assist','total_order_settle_amount_for_roi2_1h_assist','total_prepay_and_pay_settle_roi2_1h_assist']
function date(n=0){return new Date(Date.now()+28800000+n*86400000).toISOString().slice(0,10)}
function check(ok,s){if(!ok)throw Error(s)}
function id(x){check(/^[1-9]\d{5,18}$/.test(x),'请检查账户、作者或计划 ID');return String(x)}
function num(x){return x!=null&&x!==''&&Number.isFinite(+x)?+x:null}
function decode(s){return JSON.parse(s,(k,v,c)=>typeof v==='number'&&Number.isInteger(v)&&!Number.isSafeInteger(v)?c.source:v)}
function decision(t,r){
 if(t.state!=='PROCESSING'||t.kind==='控成本')return '仅观察'
 if(!t.complete||t.cost==null||t.orders==null||t.orders<0||t.cost<0)return '缺累计'
 if(!t.orders)return (t.kind==='一键起量'?t.cost>r.smart:t.cost>=r.zero)?'无单止损':'观察'
 if(t.cost<r.paid)return '观察'
 return t.roi==null?'缺净 ROI':t.roi<r.roi?'低投产止损':'观察'
}
class Client{
 constructor(key){check(typeof key==='string'&&/^[!-~]+$/.test(key),'请填写 API Key');this.key=key;this.last=0}
 async call(route,q={},post=false){
 if(route===task+'list/'){await wait(Math.max(0,2100-Date.now()+this.last));this.last=Date.now()}
 let url='https://api.oceanengine.com/open_api/'+route
 const init={headers:{'Access-Token':this.key,'Content-Type':'application/json'},redirect:'error',signal:AbortSignal.timeout(15000)}
 if(post){init.method='POST';init.body=JSON.stringify(q)}else url+='?'+new URLSearchParams(q)
 const res=await fetch(url,init)
 check(res.ok,'千川 HTTP '+res.status)
 const data=decode(await res.text())
 check(String(data.code)==='0','千川 '+data.code+(String(data.code)==='40100'?' 限流':' 请核对授权和参数'))
 return data.data
 }
 async pages(route,q,key){
 const result=[]
 for(let page=1;;page++){
 const d=await this.call(route,{...q,page,page_size:100})
 check(Array.isArray(d[key])&&d.page_info,'接口缺少列表')
 result.push(...d[key])
 if(page>=+d.page_info.total_page){check(result.length===+(d.page_info.total_num??d.page_info.total_number),'列表不完整');return result}
 check(d[key].length,'分页异常')
 }}
 async plans(account,scene){
 const rows=await this.pages(base+'uni_promotion/list/',{advertiser_id:id(account),marketing_goal:goal,adlab_scene:scene},'ad_list')
 return rows.filter(x=>x.ad_info?.marketing_goal===goal&&x.room_info?.length===1).map(x=>{
 const a=x.room_info[0]
 return {account,scene,plan:id(x.ad_info.id),name:a.anchor_name,anchor:String(a.anchor_id||''),author:String(a.aweme_id||''),state:x.ad_info.status}
 })
 }
 async discover(account){
 const accounts=new Set()
 if(account)accounts.add(id(account))
 else for(const a of (await this.call('oauth2/advertiser/get/')).list){
 if(!a.is_valid)continue
 if(a.account_role==='CUSTOMER_ADMIN'){
 const d=await this.pages('v3.0/customer_center/account/list/',{account_id:id(a.account_id),filter:'{"account_type":"QIANCHUAN"}'},'accounts')
 for(const x of d)accounts.add(id(x.account_id))
 }else if(a.account_type==='QIANCHUAN')accounts.add(id(a.advertiser_id))
 }
 const rooms=[]
 for(const a of accounts)for(const scene of ['UNI_PROJECT','OVERALL_PROJECT'])rooms.push(...await this.plans(a,scene))
 check(rooms.length,'未找到直播计划，请指定广告主 ID 并检查授权')
 return rooms
 }
 async author(r){
 if(r.author)return id(r.author)
 const filtering=JSON.stringify({material_type:'LIVE_ROOM',material_status:'ALL',start_date:date(),end_date:date()})
 const d=await this.pages(base+'uni_promotion/ad/material/get/',{advertiser_id:r.account,ad_id:r.plan,filtering,fields:'["stat_cost_for_roi2"]',order_field:'stat_cost_for_roi2',order_type:'DESC'},'ad_material_infos')
 const ids=new Set(d.map(x=>x.material_info?.room_material?.aweme_id).filter(Boolean).map(id))
 check(ids.size===1,'未取得唯一的直播作者 ID，请核对直播间')
 return r.author=[...ids][0]
 }
 async live(r,day){
 const author=await this.author(r)
 const list=await this.pages(base+'today_live/room/get/',{advertiser_id:r.account,aweme_id:author,date_time:day,fields:'["stat_cost"]',room_status:'LIVING'},'room_list')
 if(!list.length)return ''
 check(list.length===1&&String(list[0].aweme_id)===author&&list[0].room_status==='LIVING','场次未核实')
 return id(list[0].room_id)
 }
 async verify(r){
 const p=(await this.plans(r.account,r.scene)).filter(a=>a.plan===r.plan&&a.anchor&&a.anchor===r.anchor)
 check(p.length===1,'直播间与主计划不符')
 return p[0].state
 }
 async read(r,start=date(-2),end=date()){
 let rows=[]
 for(const scene of ['MATERIAL_ADD_BUDGET','SMART_BOOST']){
 const d=await this.pages(task+'list/',{advertiser_id:r.account,ad_id:r.plan,scene,marketing_goal:goal,fields:JSON.stringify(fields),start_time:start+' 00:00:00',end_time:end+' 23:59:59'},'task_list')
 for(const x of d){
 const kind=scene==='SMART_BOOST'?'一键起量':({SMART_BID_CUSTOM:'控成本',SMART_BID_CONSERVATIVE:'素材放量'})[x.smart_bid_type]
 if(!kind)continue
 const [cost,orders,pay,net,roi]=fields.map(f=>num(x.metrics?.[f]))
 rows.push({id:id(x.id),name:x.name||x.id,kind,state:x.task_status,budget:num(x.budget),cost,orders,pay,net,roi:roi??(cost>0&&net!=null?net/cost:null),created:x.create_time||'',complete:!!x.create_time&&x.create_time.slice(0,10)>=start,material:(x.material_list||[]).map(m=>m.material_id).join(',')})
 }}
 check(new Set(rows.map(x=>x.id)).size===rows.length,'任务重复')
 return rows
 }
 async change(r,t,op){
 check(['PAUSE','ENABLE'].includes(op),'操作无效')
 check(await this.verify(r)==='DELIVERY_OK','主计划不可投放')
 const fresh=(await this.read(r)).find(x=>x.id===t.id)
 check(fresh&&fresh.state===(op==='PAUSE'?'PROCESSING':'DISABLE')&&fresh.name===t.name&&fresh.budget===t.budget&&fresh.material===t.material,'任务已变化，请刷新')
 const d=await this.call(task+'status/update/',{advertiser_id:JSON.rawJSON(id(r.account)),task_ids:[JSON.rawJSON(id(t.id))],opt_type:op},true)
 check(!d.errors?.length&&d.task_ids?.length===1&&String(d.task_ids[0])===t.id,'操作结果未确认，请先核对后台')
 }
}
module.exports={Client,check,decision,date,decode}
