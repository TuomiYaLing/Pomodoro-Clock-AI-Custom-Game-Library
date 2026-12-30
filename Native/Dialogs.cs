using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
class Dialogs : Form {
 Color green=Color.FromArgb(31,71,59), orange=Color.FromArgb(218,83,44);
 Label title,sub; TextBox box; CheckBox remember; Button ok;
 public Dialogs(){
  FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.CenterScreen; ShowInTaskbar=false; TopMost=true;
  BackColor=Color.FromArgb(255,250,241);ForeColor=green;Font=new Font("Microsoft YaHei UI",10);ClientSize=new Size(440,260);
  using(var p=new GraphicsPath()){p.AddArc(0,0,36,36,180,90);p.AddArc(404,0,36,36,270,90);p.AddArc(404,224,36,36,0,90);p.AddArc(0,224,36,36,90,90);p.CloseFigure();Region=new Region(p);}
  TextAt("柿 间     /     专 注 伙 伴",30,22,10,orange); title=TextAt("",30,60,15,green);sub=TextAt("",30,105,10,green);
  box=new TextBox{Bounds=new Rectangle(32,142,370,32),MaxLength=14,Font=new Font(Font.FontFamily,13),ForeColor=green,BorderStyle=BorderStyle.FixedSingle};Controls.Add(box);
  remember=new CheckBox{Text="下次也这样处理",Bounds=new Rectangle(30,141,345,35),Visible=false};Controls.Add(remember);
  ok=Btn("下一步",279,DialogResult.OK,true);AcceptButton=ok;CancelButton=Btn("取消",29,DialogResult.Cancel,false);
 }
 Label TextAt(string s,int x,int y,float size,Color c){var t=new Label{Text=s,Bounds=new Rectangle(x,y,388,39),ForeColor=c,Font=new Font(Font.FontFamily,size,FontStyle.Bold),AutoEllipsis=true};Controls.Add(t);return t;}
 Button Btn(string s,int x,DialogResult r,bool main){var b=new Button{Text=s,Bounds=new Rectangle(x,197,128,40),FlatStyle=FlatStyle.Flat,DialogResult=r,ForeColor=main?Color.White:green,BackColor=main?green:Color.FromArgb(244,234,215)};b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;}
 public bool Introduce(Config c){
  title.Text="请告诉我……你的名字吧？";sub.Text="想让我怎么称呼你？";box.Text=c.user;ActiveControl=box;
  box.TextChanged+=delegate{ok.Enabled=box.Text.Trim().Length>0;};ok.Enabled=box.Text.Trim().Length>0;
  if(ShowDialog()!=DialogResult.OK)return false;string name=box.Text.Trim();
  title.Text=name+"啊！你好啊！";sub.Text="我叫「                  」，今后也请多多指教！";box.Text=c.pet;box.SelectAll();ActiveControl=box;ok.Text="认识你真好";
  box.TextChanged+=delegate{sub.Text="我叫「"+box.Text.Trim()+"」，今后也请多多指教！";};
  if(ShowDialog()!=DialogResult.OK)return false;c.user=name;c.pet=box.Text.Trim();return true;
 }
 public int Choice(Config c){
  title.Text="今天就到这里吗？";sub.Text="计时会继续。点击托盘图标或再次打开程序即可恢复。";box.Hide();remember.Show();ok.Text="保留在托盘";Btn("退出",162,DialogResult.No,false).Width=106;
  var r=ShowDialog();int a=r==DialogResult.OK?1:r==DialogResult.No?2:0;if(remember.Checked&&a!=0)c.closeMode=a;return a;
 }
}
