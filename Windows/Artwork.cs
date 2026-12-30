using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.ComponentModel;
using System.Web.Script.Serialization;
namespace Pear {
public class Artwork : INotifyPropertyChanged {
 public string Id{get;set;} public string Title,Url; public bool Live{get;set;}
 public string Caption {get{return Live?"直播画面直投 · "+Title:String.IsNullOrWhiteSpace(Title)?"素材 "+Id:Title;}}
 public string Detail {get{return Caption+"\n素材 ID   "+Id;}}
 public string Hint {get{return Picture==null?(Live?"直播":"无封面"):"";}}
 BitmapSource picture;
 internal void TestCover(BitmapSource img){requested=true;picture=img;}
 bool requested;
 public event PropertyChangedEventHandler PropertyChanged;
 void Failed(){
  picture=null;
  if(PropertyChanged!=null){PropertyChanged(this,new PropertyChangedEventArgs("Picture"));PropertyChanged(this,new PropertyChangedEventArgs("Hint"));}
 }
 [ScriptIgnore] public BitmapSource Picture {
  get {
   if(requested)return picture;
   requested=true;
   Uri u;
   if(!Uri.TryCreate(Url,UriKind.Absolute,out u)||u.Scheme!="https"){return null;}
   try{
    var src=new BitmapImage();picture=src;
    src.BeginInit();src.DecodePixelWidth=480;src.UriSource=u;
    src.DownloadFailed+=(s,e)=>Failed();src.DecodeFailed+=(s,e)=>Failed();src.EndInit();
   }catch(System.IO.IOException){Failed();}catch(NotSupportedException){Failed();}catch(System.Net.WebException){Failed();}catch(ArgumentException){Failed();}catch(FormatException){Failed();}
   return picture;
  }
 }
}
partial class Desk {
 List<Artwork> library=new List<Artwork>();
 void LoadGallery(List<Line> rows){
  var unique=new Dictionary<string,Artwork>();
  foreach(var row in rows)for(int i=0;i<row.Art.Length;i++){
   Artwork a=row.Art[i];if(a.Id=="")continue;
   if(!unique.ContainsKey(a.Id))unique.Add(a.Id,a);else row.Art[i]=unique[a.Id];
  }
  library=rows.OrderByDescending(x=>x.State=="PROCESSING").ThenByDescending(x=>x.Id).SelectMany(x=>x.Art).Where(a=>a.Id!="").Distinct().ToList();
  var list=Combo("MaterialList");list.ItemsSource=library;
  MatchMaterial();
 }
 void MatchMaterial(){
  var id=Box("Mat").Text.Trim();
  var choice=library.FirstOrDefault(a=>a.Id==id);
  Combo("MaterialList").SelectedItem=choice;
  Label("PickHint",choice!=null?"":id==""?"选择近期素材，或填写素材 ID":"近期任务中无对应封面，请核对素材 ID");
 }
 void GallerySetup(){
  Box("Mat").TextChanged+=(s,e)=>MatchMaterial();
  Combo("MaterialList").SelectionChanged+=(s,e)=>{
   var a=Combo("MaterialList").SelectedItem as Artwork;
   if(a!=null&&a.Id!=Box("Mat").Text.Trim())Box("Mat").Text=a.Id;
  };
  GridOps.PreviewMouseLeftButtonDown+=(s,e)=>{
   var target=e.OriginalSource as DependencyObject;
   while(target is Visual&&target!=GridOps){
    var elt=target as FrameworkElement;
    if(elt!=null&&elt.Tag as string=="cover"){
     var row=elt.DataContext as Line;if(row==null||row.Art.Length==0)return;
     e.Handled=true;ShowArt(row.Art);return;
    }
    target=VisualTreeHelper.GetParent(target);
   }
  };
 }
 void ShowArt(Artwork[] items){
  var panel=new StackPanel{Margin=new Thickness(18)};
  foreach(var art in items){
   var img=new Image{Height=art.Live?128:384,Stretch=Stretch.Uniform};
   img.SetBinding(Image.SourceProperty,new System.Windows.Data.Binding("Picture"){Source=art});
   var grid=new Grid{Background=Color("#F5EFDF")};
   var note=new TextBlock{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
   note.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Hint"){Source=art,TargetNullValue="正在读取封面"});
   grid.Children.Add(note);grid.Children.Add(img);panel.Children.Add(grid);
   panel.Children.Add(new TextBlock{Text=art.Detail,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,18),FontSize=15});
  }
  Confirm(items.Length==1&&items[0].Live?"直播画面直投":"素材封面 · "+items.Length+" 条","",null,panel);
 }
}
}