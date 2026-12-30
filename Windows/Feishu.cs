using System;
using System.IO;
using System.Net;
using System.Text;
using System.Linq;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace Pear {
partial class Desk {
 static string AppPair(string id,string secret){
  if(!System.Text.RegularExpressions.Regex.IsMatch(id,@"^cli_[a-zA-Z0-9]+$")||String.IsNullOrWhiteSpace(secret))throw new InvalidDataException("请同时填写飞书 App ID 和 App Secret");
  return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(Engine.Json(new {app_id=id,app_secret=secret})),null,DataProtectionScope.CurrentUser));
 }
 static Map FeishuRequest(string path,byte[] bytes,string mime,string token){
  var req=(HttpWebRequest)WebRequest.Create("https://open.feishu.cn/open-apis/"+path);
  req.AllowAutoRedirect=false;req.Method="POST";req.Timeout=req.ReadWriteTimeout=15000;req.ContentType=mime;
  if(token!=null)req.Headers["Authorization"]="Bearer "+token;
  using(var s=req.GetRequestStream())s.Write(bytes,0,bytes.Length);
  using(var resp=req.GetResponse())using(var reader=new StreamReader(resp.GetResponseStream())){
   var obj=Engine.Parse(reader.ReadToEnd());Receipt(false,obj);return obj;
  }
 }
 static string UploadCard(string vault,byte[] image){
  var pair=ProtectedData.Unprotect(Convert.FromBase64String(vault),null,DataProtectionScope.CurrentUser);
  var token=(string)FeishuRequest("auth/v3/tenant_access_token/internal",pair,"application/json",null)["tenant_access_token"];
  string boundary="Pear"+Guid.NewGuid().ToString("N");
  using(var m=new MemoryStream()){
   var head=Encoding.ASCII.GetBytes("--"+boundary+"\r\nContent-Disposition: form-data; name=\"image_type\"\r\n\r\nmessage\r\n--"+boundary+"\r\nContent-Disposition: form-data; name=\"image\"; filename=\"pear.png\"\r\nContent-Type: image/png\r\n\r\n");
   var tail=Encoding.ASCII.GetBytes("\r\n--"+boundary+"--\r\n");
   m.Write(head,0,head.Length);m.Write(image,0,image.Length);m.Write(tail,0,tail.Length);
   var data=(Map)FeishuRequest("im/v1/images",m.ToArray(),"multipart/form-data; boundary="+boundary,token)["data"];
   string key=(string)data["image_key"];if(String.IsNullOrEmpty(key))throw new InvalidDataException("飞书没有返回图片标识");return key;
  }
 }
 static Map Plain(string s){return new Map{{"tag","plain_text"},{"content",s}};}
 static Map FeishuBody(Dispatch j,string text,string secret,Func<string,byte[],string> upload=null){
  var msg=Body(false,text,secret);msg.Remove("content");msg["msg_type"]="interactive";
  var card=new Map{{"config",new {wide_screen_mode=true,enable_forward=true}}};
  var c=j.Card;var els=new List<object>();
  if(c!=null&&c.Mode=="digest"){
   card["header"]=new {template=c.Tone,title=Plain(c.Title)};
   els.Add(new {tag="div",text=Plain(text)});
  }else if(c!=null&&j.AppVault!=""){
   string key=(upload??UploadCard)(j.AppVault,c.Render());
   els.Add(new {tag="img",img_key=key,alt=Plain(c.Title+" · "+c.Room),mode="fit_horizontal",preview=true});
  }else{
   card["header"]=new {template=c==null?"green":c.Tone,title=Plain(c==null?"小梨子 · 千川助手":c.Title)};
   if(c==null)els.Add(new {tag="div",text=Plain(text)});
   else{
    els.Add(new {tag="div",text=Plain(c.Room+"  ·  "+c.Date)});
    if(c.Reason!="")els.Add(new {tag="div",text=Plain(c.Tag+"  ·  "+c.Reason)});
    for(int i=0;i<c.Rows.Count;i+=2)els.Add(new {tag="div",fields=c.Rows.Skip(i).Take(2).Select(r=>new {is_short=true,text=Plain(r[0]+"\n"+r[1])}).ToArray()});
    els.Add(new {tag="note",elements=new[]{Plain("小梨子 · 千川助手   "+c.Foot)}});
   }
  }
  if(c!=null&&c.Mode!="digest"&&j.Details!="")els.Add(new {tag="action",actions=new[]{new {tag="button",text=Plain(c.Mode=="alert"?"查看任务详情":c.Mode=="day"?"查看日报明细":"查看月报明细"),url=j.Details,type="default"}}});
  card["elements"]=els;msg["card"]=card;return msg;
 }
 static PearCard Example(string mode){
  var c=new PearCard{Demo=true,Mode=mode,Date="12月29日  14:32",Tone="red",Title="已暂停 · 素材放量",Reason="消耗已达 10 元，仍无支付订单。",Tag="回查确认"};
  if(mode=="alert"){
   c.Add("消耗","¥10.53");c.Add("支付单数","0 单");c.Add("支付 ROI","0.00");c.Add("任务","素材放量 · 尾号 7161");c.Add("预算","¥100.00");c.Add("投放时长","24 小时");
  }else if(mode=="day"){
   c.Tone="green";c.Title="投流日报";c.Date="12月29日  06:00 至次日 06:00";c.Reason="";
   c.Add("含品广总消耗","¥800.00");c.Add("含品广净 ROI","12.00");c.Add("支付成交","¥10,400.00");c.Add("支付 ROI","13.00");c.Add("净成交","¥9,600.00");c.Add("支付订单","120 单");
   c.Costs=new decimal[]{600,120,80};c.Labels=new[]{"基础投放","追投及起量","品广消费"};
  }else{
   c.Tone="turquoise";c.Title="经营月报";c.Date="2026 年 12 月";c.Reason="";
   c.Add("扣品广前利润","¥36,000.00");c.Add("扣品广后利润","¥33,600.00");c.Add("净成交","¥288,000");c.Add("含品广净 ROI","12.00");c.Add("千川消耗","¥21,600");c.Add("品广消费","¥2,400");
   c.Trend=new decimal?[]{6500,7500,9100,7600,8600,9600,10300,12000,11900,14500,12700,11800,11000,10100,8900,10200,10400,12700,13600,12300,11100,12200,11500,12700,15100,16100,14500,14200,12000,13300,14900};
  }
  return c;
 }
 void PreviewCard(PearCard c){
  var img=UI<Image>("CardSample");img.Source=null;if(c==null)return;
  var src=new BitmapImage();using(var m=new MemoryStream(c.Render())){src.BeginInit();src.CacheOption=BitmapCacheOption.OnLoad;src.StreamSource=m;src.EndInit();}img.Source=src;
 }
 void TestCards(string folder,List<string> log){
  foreach(var mode in new[]{"alert","day","month"}){
   var j=new Dispatch{Card=Example(mode),AppVault="test"};
   var map=FeishuBody(j,"","sig",(v,b)=>{File.WriteAllBytes(Path.Combine(folder,"飞书-"+mode+".png"),b);return "img_demo";});
   Require(map.ContainsKey("sign")&&Engine.Json(map).Contains("img_demo")&&!map.ContainsKey("content"),"图片卡片签名");
   j.AppVault="";Require(Engine.Json(FeishuBody(j,"","")).Contains("interactive"),"原生卡片");
  }
  string[] labels={"已新建","已暂停","已修改参数","已恢复","新建待核对"};
  string[] colors={"green","red","orange","blue","purple"};
  for(int i=0;i<labels.Length;i++){
   var alert=PearCard.Alert(new Room{Name="隔离测试"},labels[i],new Line{Id="123456",Kind=Engine.Boost,Budget=100,Hours=24},null,"隔离验证",i==4);
   Require(alert.Tone==colors[i]&&alert.Render().Length>10000,"通知颜色 "+labels[i]);
  }
  log.Add("三种飞书卡片渲染、签名和图片引用通过，模拟上传，无外发");
 }
}
}