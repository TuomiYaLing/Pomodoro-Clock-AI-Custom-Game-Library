using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;

sealed class PluginManager:Form {
 readonly PluginRuntime runtime;readonly Action save;
 readonly Color ink=Color.FromArgb(28,70,59),mint=Color.FromArgb(229,241,233);
 readonly ListBox list=new ListBox();readonly TextBox details=new TextBox();
  readonly Label status=new Label();readonly Button toggle,remove;
 PluginRuntime.Item Selected{get{return list.SelectedIndex<0?null:runtime.Items[list.SelectedIndex];}}
 Button Btn(string text,int x,int width,Action action){var b=new Button{Text=text,Bounds=new Rectangle(x,374,width,40),BackColor=mint,ForeColor=ink,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;b.Click+=delegate{action();};Controls.Add(b);return b;}
 public PluginManager(PluginRuntime host,Action persist,string folder,Action<PluginRuntime.Item,bool> change=null,Action<PluginRuntime.Item> delete=null){
  runtime=host;save=persist;Text="柿间 · 插件管理";FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;
  Font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);ForeColor=ink;BackColor=Color.FromArgb(255,250,242);ClientSize=new Size(618,436);
  Controls.Add(new Label{Text="插件管理",Font=new Font(Font.FontFamily,21,FontStyle.Bold,GraphicsUnit.Pixel),Bounds=new Rectangle(23,18,200,33)});
  Controls.Add(new Label{Text="规则与功能扩展   /   修改 ZIP 后点「重新加载」，内容变更需重新启用。",Bounds=new Rectangle(25,57,570,30)});
  list.Bounds=new Rectangle(25,93,229,224);list.IntegralHeight=false;list.HorizontalScrollbar=true;list.ForeColor=ink;list.BorderStyle=BorderStyle.FixedSingle;Controls.Add(list);
  details.Bounds=new Rectangle(266,93,327,224);details.Multiline=true;details.ReadOnly=true;details.BackColor=Color.White;details.ForeColor=ink;details.BorderStyle=BorderStyle.FixedSingle;details.ScrollBars=ScrollBars.Vertical;Controls.Add(details);
  status.Bounds=new Rectangle(25,328,570,37);Controls.Add(status);
  toggle=Btn("启用",25,103,delegate{var item=Selected;if(item==null)return;if(change!=null)change(item,!item.Enabled);else runtime.SetEnabled(item,!item.Enabled);save();Fill(list.SelectedIndex);});toggle.BackColor=ink;toggle.ForeColor=Color.White;
  Btn("重新加载",140,114,delegate{try{runtime.Reload();Fill(0);}catch(Exception e){MessageBox.Show(this,e.Message);}});
  Btn("打开文件夹",266,107,delegate{try{Process.Start(new ProcessStartInfo(folder){UseShellExecute=true});}catch(Exception e){MessageBox.Show(this,e.Message);}});
  remove=Btn("删除",385,89,delegate{int i=list.SelectedIndex;if(i<0||delete==null)return;delete(Selected);Fill(i);});remove.BackColor=Color.FromArgb(255,235,229);remove.ForeColor=Color.Firebrick;remove.Visible=delete!=null;
  CancelButton=Btn("完成",488,105,Close);
  list.SelectedIndexChanged+=delegate{RefreshInfo();};Fill(0);
  var timer=new Timer{Interval=750};timer.Tick+=delegate{UpdateStatus();};timer.Start();FormClosed+=delegate{timer.Dispose();};
 }
 void Fill(int index){list.Items.Clear();foreach(var item in runtime.Items)list.Items.Add((item.Error!=""?"[异常] ":item.Enabled?"[启用] ":"[停用] ")+item.Title);if(list.Items.Count>0)list.SelectedIndex=Math.Min(index,list.Items.Count-1);RefreshInfo();}
  void RefreshInfo(){var p=Selected;remove.Enabled=p!=null&&!p.Builtin;toggle.Enabled=p!=null&&p.Spec!=null;toggle.Text=p!=null&&p.Enabled?"停用":"启用";details.Text=p==null?"尚未安装插件。":p.Details();UpdateStatus();}
  void UpdateStatus(){var p=Selected;status.Text=p==null?"安装后可在这里启用或停用。":p.Error!=""?"插件异常，已停用。":"本次已处理 "+p.Runs+" 次    ·    "+p.Last;}
}
