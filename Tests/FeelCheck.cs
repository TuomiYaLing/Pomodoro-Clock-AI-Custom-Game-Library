using System;using System.Drawing;using System.Windows.Forms;using System.Reflection;using System.Web.Script.Serialization;
class FeelCheck {
 const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Ok(bool result,string description){if(!result)throw new Exception(description);}
 static void Near(float x,float y){Ok(Math.Abs(x-y)<.02f,x+" != "+y);}
 static T Field<T>(object instance,string n){return (T)instance.GetType().GetField(n,flags).GetValue(instance);}
 static Control Lookup(Control parent,string label){foreach(Control ch in parent.Controls){if((ch.Text==label&&label!="桌宠字体")||ch.AccessibleName==label)return ch;var nested=Lookup(ch,label);if(nested!=null)return nested;}return null;}
 [STAThread]static int Main(){try{
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);var json=new JavaScriptSerializer();var c=json.Deserialize<Config>("{\"movable\":false,\"volume\":0}");
 Ok(c.stretch==24&&c.squeeze==17,"legacy defaults");var m=new Elastic();var r=new RectangleF(20,66,200,160);
 foreach(int setting in new[]{0,17,24,40}){
 c.stretch=c.squeeze=setting;m.Press(0);Near(m.Bounds(r,c,80).Height,160*(1-setting*.01f));m.Pull(10000,0);Near(m.Bounds(r,c,0).Width,200*(1+setting*.01f));
 foreach(var d in new[]{new Point(0,-800),new Point(0,800),new Point(-800,0),new Point(100,300)}){m.Pull(d.X,d.Y);var box=m.Bounds(r,c,0);Ok(box.Top>=0&&box.Bottom<=365&&box.X>=-64,"outside bounds");m.Release(15);m.Advance(475);Ok(m.Bounds(r,c,475)==r&&!m.Running,"end");}}
 using(var f=new Settings(c,delegate{},delegate{},delegate{})){
 f.Location=new Point(-10000,-10000);f.ShowInTaskbar=false;f.Opacity=0;f.Show();f.PerformLayout();var choose=typeof(Settings).GetMethod("Choose",flags);
 choose.Invoke(f,new object[]{6});Application.DoEvents();var box=(ComboBox)Lookup(f,"桌宠字体");Ok(box.Items.Count>2,"font list");box.SelectedIndex=2;Ok(c.fontName==box.SelectedItem.ToString(),"font changed");Lookup(f,"默认字体").GetType().GetMethod("PerformClick").Invoke(Lookup(f,"默认字体"),null);
 Ok(c.fontName==PetFont.Default,"font reset");foreach(Control ch in Lookup(f,"拉伸上限").Parent.Controls)if(ch is TrackBar)((TrackBar)ch).Value=9;
 Ok(c.stretch==9&&c.squeeze==9,"tuning");((Button)Lookup(f,"恢复推荐")).PerformClick();Ok(c.stretch==24&&c.squeeze==17,"reset");
 var preview=Field<FeelPreview>(f,"feel");Field<Elastic>(preview,"motion").Clear();
 using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,f.ClientRectangle);b.Save("Tests/feel.png");}
 choose.Invoke(f,new object[]{0});choose.Invoke(f,new object[]{6});f.Hide();}
 using(var p=new Pet(c,delegate{},delegate{},delegate{},delegate{}))using(var b=new Bitmap(960,300))using(var g=Graphics.FromImage(b)){
  p.LoadPicture("Release/示例伙伴.png");g.Clear(Color.FromArgb(229,240,229));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  for(int i=0;i<3;i++){m.Clear();if(i==1)m.Pull(360,-35);if(i==2)m.Press(0);var area=p.AvatarBounds(150+i*320,220);using(var pen=new Pen(Color.FromArgb(105,138,124))){pen.DashStyle=System.Drawing.Drawing2D.DashStyle.Dash;g.DrawRectangle(pen,area.X,area.Y,area.Width,area.Height);}p.DrawAvatar(g,area,m,80);using(var font=PetFont.Make(c.fontName,18,true))using(var sf=new StringFormat{Alignment=StringAlignment.Center})g.DrawString(new[]{"原始大小","拉伸 24%","挤压 17%"}[i],font,Brushes.DarkSlateGray,new PointF(150+i*320,246),sf);}
  b.Save("Tests/elastic.png");
  foreach(int size in new[]{50,100,200}){c.scale=size;c.mirror=size==100;p.Apply();var loc=p.Location;var fx=Field<Elastic>(p,"motion");fx.Pull(200,40);using(var surface=new Bitmap(p.Width,p.Height))using(var gg=Graphics.FromImage(surface)){typeof(Pet).GetMethod("Draw",flags).Invoke(p,new object[]{gg});}Ok(loc==p.Location,"locked");int pad=Field<int>(p,"sidePad");var gear=Field<RectangleF>(p,"gearBox");var pt=new Point(pad+(int)((gear.X+12)*size/100),(int)((gear.Y+12)*size/100));Ok((int)typeof(Pet).GetMethod("Hit",flags).Invoke(p,new object[]{pt})==1,"gear");}
 }
 int taps=0;c.stretch=24;c.squeeze=17;c.movable=false;c.scale=100;c.volume=0;
 using(var pet=new Pet(c,delegate{},delegate{taps++;},delegate{},delegate{})){
  pet.TopMost=false;pet.Location=new Point(-10000,-10000);pet.Show();Application.DoEvents();var loc=pet.Location;
  Action<string,int,int> mouse=(name,x,y)=>typeof(Pet).GetMethod("OnMouse"+name,flags).Invoke(pet,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,y,0)});
  int center=Field<int>(pet,"sidePad")+122;mouse("Down",center,165);mouse("Move",center+120,135);
  var fx=Field<Elastic>(pet,"motion");Ok(fx.Holding&&pet.Location==loc,"locked drag not captured");mouse("Up",center+120,135);Ok(!fx.Holding&&fx.Running&&taps==0,"drag must not count as a click");
  mouse("Down",center,165);mouse("Up",center,165);Ok(taps==1,"tap count");pet.Hide();
 }
 using(var font=PetFont.Make("MissingFont123456",16,true)){Ok(font!=null,"fallback");}
 Console.WriteLine("PASS: defaults, custom fonts, reset, directional limits, spring, mirror, scales, preview");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
