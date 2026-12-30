using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Text;

public class BazaarReader : Form {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out RECT rect);
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int n,int v);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 struct RECT{public int L,T,R,B;}
 class Card {
  public string Name; public int Size,Min; public Bitmap Art;
  public List<double[]> Patterns=new List<double[]>();
 }
 class Hit{public Card Card; public int Start;public double Score; public int Tier; public Bitmap Crop;}
 static readonly string[] tiers={"?","Bronze","Silver","Gold","Diamond"};
 static readonly string[] heroes={"Vanessa","Pygmalien","Dooley","Mak","Stelle","Jules","Karnok","The Dragons"};
 static List<Card> cards=new List<Card>();
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BazaarNavigator");
 static string cfg=Path.Combine(folder,"overlay.txt");
 static string root;
 static double[] Feature(Bitmap b,double x,double y,double w,double h){
  double[] v=new double[300],mean=new double[3];int k=0;
  for(int j=0;j<10;j++)for(int i=0;i<10;i++){
   Color c=b.GetPixel((int)(x+(i+.5)*w/10),(int)(y+(j+.5)*h/10));
   v[k++]=c.R;v[k++]=c.G;v[k++]=c.B;mean[0]+=c.R;mean[1]+=c.G;mean[2]+=c.B;
  }
  double norm=0;for(k=0;k<300;k++){v[k]-=.008*mean[k%3];norm+=v[k]*v[k];}
  norm=Math.Sqrt(Math.Max(1,norm));for(k=0;k<300;k++)v[k]/=norm;return v;
 }
 static void LoadCards(){
  cards.Clear();
  foreach(string line in File.ReadLines(Path.Combine(root,"cards.tsv"))){
   string[] a=line.Split('\t');Card c=new Card{Name=a[1],Size=int.Parse(a[2]),Min=int.Parse(a[3])};
   using(var ms=new MemoryStream(Convert.FromBase64String(a[4])))using(var im=new Bitmap(ms)) c.Art=new Bitmap(im);
   foreach(double s in new double[]{1,.94,.90,.84,.79})foreach(double r in c.Size==1?new double[]{1,.72,.5,.45,.4,.55}:new double[]{1}){
    double w=c.Art.Width*s*r,h=c.Art.Height*s;
    c.Patterns.Add(Feature(c.Art,(c.Art.Width-w)/2,(c.Art.Height-h)/2,w,h));
   }
   cards.Add(c);
  }
 }
 // Sample the inner rim on four sides. Skip central price/stat badges.
 static int Border(Bitmap b,Rectangle box,int min){
  double[] votes=new double[5];int sides=0;
  for(int side=0;side<4;side++){
   double[] local=new double[5];int depth=Math.Max(2,(int)(box.Height*.068));
   for(int d=0;d<depth;d++){
    double[] row=new double[5];
    for(int j=12;j<88;j+=2){
     if(side<2 && j>33 && j<67)continue;
     int x=side<2?box.X+j*box.Width/100:side==2?box.Left+d:box.Right-1-d;
     int y=side>=2?box.Y+j*box.Height/100:side==0?box.Top+d:box.Bottom-1-d;
     Color c=b.GetPixel(x,y);double hue=c.GetHue(),s=c.GetSaturation(),l=c.GetBrightness();
     if(l<.22||l>.94)continue;
     int t=0;
     if(s>.25 && hue>=12 && hue<36)t=1;
     else if(s>.29 && hue>=36 && hue<=62)t=3;
     else if(s>.26 && hue>=175 && hue<=219 && l>.42)t=4;
     else if(s<.23 && l>.42)t=2;
     if(t>0)row[t]+=1.0/(side<2?22:38);
    }
    for(int t=1;t<=4;t++)local[t]=Math.Max(local[t],row[t]);
   }
   int top=Array.IndexOf(local,local.Max());if(top!=0&&local[top]>.32){votes[top]+=local[top];sides++;}
  }
  int best=Array.IndexOf(votes,votes.Max());double next=votes.Where((v,i)=>i!=best).Max();
  return sides>=2&&best>=min&&votes[best]>.95&&votes[best]>next*1.35?best:0;
 }
 static List<Hit> ReadRow(Bitmap frame,int slots){
  List<Hit> cand=new List<Hit>(); double unit=frame.Width/(double)slots;
  if(unit<15||frame.Height<28||frame.Height>unit*4)return cand;
  for(int j=0;j<slots;j++)for(int w=1;w<=3&&j+w<=slots;w++){
   double top=0,next=0;Card found=null;double x=j*unit,W=w*unit,H=frame.Height;
   var f=new List<double[]>();foreach(double margin in new double[]{.014,.041,.055,.068,.085,.1}){
    double t=H*margin;if(W>2*t+4)f.Add(Feature(frame,x+t,t,W-t*2,H-t*2));
   }
   foreach(Card c in cards){
    if(c.Size!=w)continue;double best=0;
    foreach(var p in c.Patterns)foreach(var v in f){double score=0;for(int k=0;k<300;k++)score+=p[k]*v[k];if(score>best)best=score;}
    if(best>top){next=top;top=best;found=c;}else if(best>next)next=best;
   }
   if(found==null||top<.58||top-next<.085)continue;
   Rectangle box=Rectangle.FromLTRB((int)x,0,Math.Min(frame.Width,(int)Math.Round(x+W)),frame.Height);
   cand.Add(new Hit{Start=j,Card=found,Score=top,Tier=Border(frame,box,found.Min),Crop=frame.Clone(box,frame.PixelFormat)});
  }
  List<Hit> result=new List<Hit>();
  foreach(var v in cand.OrderByDescending(a=>a.Score)){
   if(result.Any(a=>a.Start<v.Start+v.Card.Size&&v.Start<a.Start+a.Card.Size))v.Crop.Dispose();
   else result.Add(v);
  }
  return result.OrderBy(v=>v.Start).ToList();
 }
 class RegionPicker:Form {
  public Rectangle Choice;Point origin;
  public RegionPicker(Rectangle screen){
   FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=screen;TopMost=true;ShowInTaskbar=false;
   BackColor=Color.MidnightBlue;Opacity=.34;Cursor=Cursors.Cross;DoubleBuffered=true;
   MouseDown+=(s,e)=>{origin=e.Location;Capture=true;};
   MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left){Choice=Rectangle.Intersect(ClientRectangle,Rectangle.FromLTRB(Math.Min(origin.X,e.X),Math.Min(origin.Y,e.Y),Math.Max(origin.X,e.X),Math.Max(origin.Y,e.Y)));Invalidate();}};
   MouseUp+=(s,e)=>{DialogResult=Choice.Width>=20&&Choice.Height>=28?DialogResult.OK:DialogResult.Cancel;};
   KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  }
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.FillRectangle(Brushes.White,Choice);e.Graphics.DrawRectangle(Pens.Yellow,Choice);}
 }
 ComboBox hero=new ComboBox(),mode=new ComboBox();NumericUpDown count=new NumericUpDown();
 Label status=new Label();Button pause=new Button();DataGridView grid=new DataGridView();
 Timer clock=new Timer();bool running=false,locked=false,busy=false;string last="";
 Dictionary<string,Rectangle> regions=new Dictionary<string,Rectangle>();
 string KeyName{get{return mode.SelectedIndex+"-"+count.Value;}}
 static Rectangle Game(){
  IntPtr win=GetForegroundWindow();uint pid;GetWindowThreadProcessId(win,out pid);
  try{using(Process p=Process.GetProcessById((int)pid)){
   if(p.ProcessName.IndexOf("Bazaar",StringComparison.OrdinalIgnoreCase)<0 && p.MainWindowTitle.Trim()!="The Bazaar")return Rectangle.Empty;
  }}catch{return Rectangle.Empty;}
  RECT r;Point a=Point.Empty;if(!GetClientRect(win,out r)||!ClientToScreen(win,ref a))return Rectangle.Empty;
  return new Rectangle(a.X,a.Y,r.R,r.B);
 }
 void Save(){
  try{Directory.CreateDirectory(folder);var lines=new List<string>{Left+","+Top+","+hero.SelectedIndex+","+count.Value+","+mode.SelectedIndex};
   foreach(var p in regions)lines.Add(p.Key+","+p.Value.X+","+p.Value.Y+","+p.Value.Width+","+p.Value.Height);
   File.WriteAllLines(cfg,lines.ToArray());}catch{status.Text="Could not save placement.";}
 }
 void ResetItems(){
  foreach(DataGridViewRow row in grid.Rows){var im=row.Cells[0].Value as Bitmap;if(im!=null)im.Dispose();}
  grid.Rows.Clear();last="";
 }
 void SetRunning(bool go){running=go;pause.Text=go?"Pause":"Resume";grid.ReadOnly=go;status.Text=go?"Watching The Bazaar only":"Paused. Correct names and borders below.";}
 void Calibrate(){
  Rectangle g=Game();if(g.IsEmpty){status.Text="Press Ctrl+Alt+R with The Bazaar active.";return;}
  SetRunning(false);busy=true;Hide();
  try{using(var picker=new RegionPicker(g)){
   if(picker.ShowDialog()==DialogResult.OK){regions[KeyName]=picker.Choice;Save();ResetItems();SetRunning(true);}
  }}finally{busy=false;Show();}
 }
 void Scan(){
  if(!running||busy||!Visible)return;Rectangle area,g=Game();
  if(!regions.TryGetValue(KeyName,out area)){status.Text="Focus game, Ctrl+Alt+R, drag around the row.";return;}
  if(g.IsEmpty){status.Text="Waiting for The Bazaar. Last scan retained.";return;}
  if(!new Rectangle(Point.Empty,g.Size).Contains(area)){status.Text="Window resized. Recalibrate with Ctrl+Alt+R.";return;}
  area.Offset(g.Location);if(Bounds.IntersectsWith(area)){status.Text="Move this panel outside the scan area.";return;}
  using(Bitmap b=new Bitmap(area.Width,area.Height)){
   using(Graphics gr=Graphics.FromImage(b))gr.CopyFromScreen(area.Location,Point.Empty,b.Size);
   var hits=ReadRow(b,(int)count.Value);
   if(hits.Count==0){status.Text="No clear matches. Keeping the last reading.";return;}
   string key=String.Join(",",hits.Select(a=>a.Start+"-"+a.Card.Name+"-"+a.Tier).ToArray());
   if(key!=last){
    ResetItems();last=key;
    foreach(var z in hits)grid.Rows.Add(z.Crop,z.Card.Name,tiers[z.Tier],(z.Start+1).ToString());
   }else foreach(var z in hits)z.Crop.Dispose();
   status.Text=DateTime.Now.ToShortTimeString()+"    "+hits.Count+" matches    |    ? = unclear border";
  }
 }
 void Review(){
  SetRunning(false);grid.EndEdit();
  if(!File.Exists(Path.Combine(root,"index.html"))){status.Text="Extract the entire project including index.html.";return;}
  if(mode.SelectedIndex!=0){status.Text="Shop scans are separate from owned items.";return;}
  var entries=new List<string>();
  foreach(DataGridViewRow row in grid.Rows){
   var name=Convert.ToString(row.Cells[1].Value);int id=cards.FindIndex(c=>c.Name==name);if(id<0)continue;
   int tier=Array.IndexOf(tiers,Convert.ToString(row.Cells[2].Value));
   if(tier>0&&tier<cards[id].Min){status.Text=name+" starts at "+tiers[cards[id].Min]+". Check the tier.";return;}
   entries.Add(id+"-"+Math.Max(0,tier));
  }
  if(entries.Count==0){status.Text="Scan your board or add an item first.";return;}
  string url=new Uri(Path.Combine(root,"index.html")).AbsoluteUri+"#review="+hero.SelectedIndex+":"+String.Join(",",entries.ToArray());
  try{
   string browser = new string[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}
    .SelectMany(a=>new string[]{Path.Combine(a,"Google","Chrome","Application","chrome.exe"),Path.Combine(a,"Microsoft","Edge","Application","msedge.exe")}).FirstOrDefault(File.Exists);
   if(browser!=null)Process.Start(new ProcessStartInfo(browser,"\""+url+"\""){UseShellExecute=false});
   else Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
  }catch(Exception ex){status.Text=ex.Message;}
 }
 void ClickMode(){
  locked=!locked;int old=GetWindowLong(Handle,-20);SetWindowLong(Handle,-20,locked?old|0x80020:old&~0x20);
  Text=locked?"Click-through  |  Ctrl+Alt+D to unlock":"Bazaar Navigator  |  Capture";
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312&&!busy){
   switch(m.WParam.ToInt32()){case 1:Calibrate();break;case 2:SetRunning(!running);break;case 3:ClickMode();break;case 4:Visible=!Visible;break;}
  }
  base.WndProc(ref m);
 }
 void Place(Control c,int x,int y,int w,int h){c.SetBounds(x,y,w,h);Controls.Add(c);}
 BazaarReader(){
  Text="Bazaar Navigator  |  Capture";TopMost=true;FormBorderStyle=FormBorderStyle.FixedToolWindow;
  StartPosition=FormStartPosition.Manual;Location=new Point(35,65);ClientSize=new Size(414,520);
  BackColor=Color.FromArgb(27,25,48);ForeColor=Color.Linen;Font=new Font("Segoe UI",9);
  hero.Items.AddRange(heroes);mode.Items.AddRange(new string[]{"Board","Shop"});
  hero.DropDownStyle=mode.DropDownStyle=ComboBoxStyle.DropDownList;hero.SelectedIndex=7;mode.SelectedIndex=0;
  count.Minimum=1;count.Maximum=10;count.Value=10;
  Place(hero,10,10,142,28);Place(mode,158,10,90,28);Place(new Label{Text="Slots"},254,14,45,24);Place(count,300,10,100,26);
  try{if(File.Exists(cfg)){string[] a=File.ReadAllLines(cfg);var v=a[0].Split(',').Select(int.Parse).ToArray();
   Point pos=new Point(v[0],v[1]);if(Screen.AllScreens.Any(t=>t.WorkingArea.Contains(new Point(pos.X+40,pos.Y+5))))Location=pos;
   hero.SelectedIndex=v[2];count.Value=v[3];mode.SelectedIndex=v[4];
   foreach(string l in a.Skip(1)){var p=l.Split(',');regions[p[0]]=new Rectangle(int.Parse(p[1]),int.Parse(p[2]),int.Parse(p[3]),int.Parse(p[4]));}
  }}catch{}
  Place(new Label{Text="Ctrl+Alt+R   Select row in game     |     Ctrl+Alt+P   Pause\r\nCtrl+Alt+D   Click-through                 |     Ctrl+Alt+S   Hide",ForeColor=Color.Wheat},10,45,397,43);
  Place(status,10,89,395,25);status.Text="Set slots, focus game, press Ctrl+Alt+R and drag.";
  grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=true;grid.RowHeadersVisible=false;
  grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.RowTemplate.Height=38;grid.AutoGenerateColumns=false;
  grid.DefaultCellStyle.ForeColor=Color.Black;grid.BackgroundColor=BackColor;grid.EditMode=DataGridViewEditMode.EditOnEnter;
  grid.Columns.Add(new DataGridViewImageColumn{HeaderText="Seen",Width=55,ImageLayout=DataGridViewImageCellLayout.Zoom,ReadOnly=true});
  var names=new DataGridViewComboBoxColumn{HeaderText="Item",Width=171,DataSource=cards.Select(c=>c.Name).OrderBy(x=>x).ToArray()};
  grid.Columns.Add(names);grid.Columns.Add(new DataGridViewComboBoxColumn{HeaderText="Tier ?",DataSource=tiers,Width=94});
  grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="Slot",ReadOnly=true,Width=48});
  foreach(DataGridViewColumn c in grid.Columns)c.SortMode=DataGridViewColumnSortMode.NotSortable;
  Place(grid,10,114,394,277);
  Button add=new Button{Text="+ Item"},remove=new Button{Text="Remove"},review=new Button{Text="Post-run review"};
  Place(pause,10,400,88,34);Place(add,103,400,76,34);Place(remove,184,400,84,34);Place(review,273,400,131,34);
  pause.Click+=(s,e)=>SetRunning(!running);
  add.Click+=(s,e)=>{SetRunning(false);if(grid.Rows.Count<10)grid.Rows.Add(new Bitmap(2,2),null,"?","-");};
  remove.Click+=(s,e)=>{SetRunning(false);if(grid.CurrentRow!=null)grid.Rows.RemoveAt(grid.CurrentRow.Index);};
  review.Click+=(s,e)=>Review();
  Place(new Label{Text="Drag the title bar to move. Pause to edit any match.\r\nUse review after the run ends. Border tiers are estimates.\r\nBoard uses equal-width slots. For one shop item, select its width in slots and drag around its full card.",ForeColor=Color.LightSteelBlue},10,445,393,73);
  count.ValueChanged+=(s,e)=>{SetRunning(false);ResetItems();};mode.SelectedIndexChanged+=(s,e)=>{SetRunning(false);ResetItems();};
  hero.SelectedIndexChanged+=(s,e)=>{SetRunning(false);ResetItems();};
  clock.Interval=1500;clock.Tick+=(s,e)=>{try{Scan();}catch(Exception ex){SetRunning(false);status.Text=ex.Message;}};
  Shown+=(s,e)=>{int i=0;foreach(Keys k in new Keys[]{Keys.R,Keys.P,Keys.D,Keys.S})if(!RegisterHotKey(Handle,++i,0x4003,(uint)k))status.Text="Shortcut busy: Ctrl+Alt+"+k+". Close other overlay.";
   clock.Start();};
  FormClosed+=(s,e)=>{clock.Stop();Save();for(int i=1;i<=4;i++)UnregisterHotKey(Handle,i);};
 }
 public static void Start(string path,bool test){
  root=path;SetProcessDPIAware();LoadCards();Application.EnableVisualStyles();
  if(test){
   if(cards.Count<247)throw new Exception("Missing reference cards");
   foreach(Card c in cards){var hits=ReadRow(c.Art,c.Size);if(!hits.Any(z=>z.Card.Name==c.Name))throw new Exception("Failed recognition: "+c.Name);foreach(var a in hits)a.Crop.Dispose();}
   Color[] rim={Color.Black,Color.FromArgb(180,100,48),Color.Silver,Color.Gold,Color.DeepSkyBlue};
   using(var image=new Bitmap(80,140))using(var g=Graphics.FromImage(image)){
    for(int i=0;i<5;i++){
     g.Clear(Color.Black);using(var pen=new Pen(rim[i],4))g.DrawRectangle(pen,2,2,75,135);
     if(Border(image,new Rectangle(0,0,80,140),1)!=i)throw new Exception("Border "+i);
    }
   }
   Console.WriteLine("Verified all four border colors and blank fallback");
   using(var f=new BazaarReader()){if(f.Controls.Count<8)throw new Exception("Incomplete UI");}
   Console.WriteLine("Verified "+cards.Count+" references");return;
  }
  Application.Run(new BazaarReader());
 }
}
