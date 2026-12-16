using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Markup;
using Forms=System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

class DesktopGrid {
 [ComImport,Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"),InterfaceType(ComInterfaceType.InterfaceIsDual)]
 interface ShellWindows {
 void Count();void Item();void Enum();void Register();void Pending();void Revoke();void Navigate();void Activated();
 [return:MarshalAs(UnmanagedType.IDispatch)] object Find(ref object loc,ref object root,int type,out int hwnd,int flags);
 }
 [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Services {void Query(ref Guid service,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out Browser browser);}
 [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Browser {void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();void K();void L();void Active([MarshalAs(UnmanagedType.IUnknown)]out object view);}
 [StructLayout(LayoutKind.Sequential)]public struct Pt {public int x,y;public Pt(int a,int b){x=a;y=b;}}
 [ComImport,Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface View {
 void Mode();void SetMode();void Folder();void Item(int i,out IntPtr id);void Count(uint flags,out int count);void Items();void Mark();void Focused();
 void Position(IntPtr id,out Pt p);void Spacing(out Pt p);void DefaultSpacing(out Pt p);
 [PreserveSig]int Auto();void Select();
 void Place(uint n,[In,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=0)]IntPtr[] ids,[In,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=0)]Pt[] pts,uint flags);
 }
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box b);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [StructLayout(LayoutKind.Sequential)]struct Box{public int l,t,r,b;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern bool SHGetPathFromIDList(IntPtr id,System.Text.StringBuilder path);
 public static string Scan(List<System.Drawing.Rectangle> blocks,bool apply,string[] files=null,Point[] cells=null,Point? drop=null,Point[] result=null){
 var ids=new List<IntPtr>();object windows=null,desk=null,raw=null;Browser browser=null;
 try{
 windows=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
 object loc=0,root=null;int hwnd;desk=((ShellWindows)windows).Find(ref loc,ref root,8,out hwnd,1);
 Guid service=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),iid=typeof(Browser).GUID;
 ((Services)desk).Query(ref service,ref iid,out browser);browser.Active(out raw);
 var view=(View)raw;int count;view.Count(2,out count);Pt size;view.Spacing(out size);
 var pts=new List<Pt>();
 for(int i=0;i<count;i++){IntPtr id;view.Item(i,out id);ids.Add(id);Pt pt;view.Position(id,out pt);pts.Add(pt);}
 if(files!=null){
 var lookup=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 var sb=new System.Text.StringBuilder(32768);
 for(int i=0;i<ids.Count;i++){sb.Clear();if(SHGetPathFromIDList(ids[i],sb))lookup[sb.ToString()]=i;}
 if(files.Length==0)return "mapped "+lookup.Count+" desktop "+lookup.Keys.Count(k=>Files.Same(Path.GetDirectoryName(k),Desk.desktop));
 if(!files.All(f=>lookup.ContainsKey(f))||size.x<=0||size.y<=0)return "wait";
 var indices=files.Select(f=>lookup[f]).ToArray();
 if(result!=null)for(int i=0;i<files.Length;i++)result[i]=new Point(pts[indices[i]].x/(double)size.x,pts[indices[i]].y/(double)size.y);
 if(cells==null)return "read";
 if(view.Auto()!=1)return "auto";
 var free=FitDesktop(pts,indices,size,blocks,Forms.Screen.AllScreens.Select(s=>s.WorkingArea).ToArray(),cells,drop);
 if(free==null)return "full";
 if(indices.Select((index,i)=>pts[index].x==free[i].x&&pts[index].y==free[i].y).All(same=>same))return "ready";
 if(apply)view.Place((uint)indices.Length,indices.Select(index=>ids[index]).ToArray(),free,0x80);
 return "placed";
 }
 string stats="icons="+count+" auto="+view.Auto();
  if(count==0||size.x<16||size.y<16||view.Auto()!=1)return stats;
 var plan=Plan(pts,size,blocks,Forms.Screen.AllScreens.Select(s=>s.WorkingArea).ToArray());
 if(apply&&plan.Count>0&&(Forms.Control.MouseButtons&Forms.MouseButtons.Left)==0)view.Place((uint)plan.Count,plan.Keys.Select(i=>ids[i]).ToArray(),plan.Values.ToArray(),0x80);
 return stats+" moves="+plan.Count+" "+string.Join(" ",plan.Select(k=>k.Key+"=>"+k.Value.x+","+k.Value.y));
 }finally{foreach(var ptr in ids)Marshal.FreeCoTaskMem(ptr);foreach(var o in new object[]{raw,browser,desk,windows})if(o!=null&&Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
 }
 public static Pt[] FitDesktop(List<Pt> pts,int[] indices,Pt size,List<System.Drawing.Rectangle> blocks,System.Drawing.Rectangle[] screens,Point[] cells,Point? drop){
 int w=size.x,h=size.y;
 var skip=new HashSet<int>(indices);var avoid=new List<System.Drawing.Rectangle>(blocks);
 int pad=(int)Math.Round(w*0.21);
 Func<Pt,System.Drawing.Rectangle> rect=p=>new System.Drawing.Rectangle(p.x-pad,p.y-2,w,h);
 for(int i=0;i<pts.Count;i++)if(!skip.Contains(i))avoid.Add(rect(pts[i]));
 var origin=pts[indices[0]];var aim=drop??new Point(origin.x+w/4,origin.y+h/3);
 double best=double.MaxValue;Pt[] found=null;
 foreach(var screen in screens){
 var local=pts.Where(p=>screen.Contains(p.x,p.y)).ToList();
 int ox=local.Count==0?pad:local.GroupBy(p=>((p.x-screen.Left)%w+w)%w).OrderByDescending(g=>g.Count()).First().Key;
 int oy=local.Count==0?2:local.GroupBy(p=>((p.y-screen.Top)%h+h)%h).OrderByDescending(g=>g.Count()).First().Key;
 for(int x=screen.Left+ox;x<screen.Right;x+=w)for(int y=screen.Top+oy;y<screen.Bottom;y+=h){
 double distance=Math.Pow(x+w/4-aim.X,2)+Math.Pow(y+h/3-aim.Y,2);if(distance>=best)continue;
 var group=cells.Select(c=>new Pt(x+(int)(c.X-cells[0].X)*w,y+(int)(c.Y-cells[0].Y)*h)).ToArray();
 if(group.Any(q=>!screen.Contains(rect(q))||avoid.Any(b=>b.IntersectsWith(rect(q)))))continue;
 best=distance;found=group;
 }}
 return found;
 }
 public static Point[] ReadCells(string[] paths){
 var points=new Point[paths.Length];
 try{
 if(Scan(null,false,paths,null,null,points)!="read")return null;
 var cells=points.Select(p=>new Point(Math.Round(p.X-points[0].X),Math.Round(p.Y-points[0].Y))).ToArray();
 return cells.Distinct().Count()==cells.Length?cells:null;
 }catch{return null;}
 }
 static int pending;
 public static void Deliver(string[] paths,Point[] cells,Point? drop){
 if(cells==null||paths.Length<2||paths.Length!=cells.Length)return;
 pending++;int attempts=0;var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(240)};
 timer.Tick+=delegate{
 if(Mouse.LeftButton==MouseButtonState.Pressed||running)return;
 string state="wait";attempts++;
 try{
 var blocks=new List<System.Drawing.Rectangle>();
 foreach(var shelf in Desk.all){Box r;var h=shelf.Handle;if(h!=IntPtr.Zero&&IsWindowVisible(h)&&GetWindowRect(h,out r))blocks.Add(System.Drawing.Rectangle.FromLTRB(r.l,r.t,r.r,r.b));}
 state=Scan(blocks,true,paths,cells,drop);
 }catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
 if(state=="ready"||state=="full"||state=="auto"||attempts>=16){timer.Stop();pending--;
 if(state=="full"||state=="auto")Desk.WarnGroup(state=="auto"?"В Windows включено автоматическое упорядочивание значков.":"На рабочем столе нет места для всей группы с такими промежутками.");}
 };
 timer.Start();
 }
 public static Dictionary<int,Pt> Plan(List<Pt> pts,Pt size,List<System.Drawing.Rectangle> blocks,System.Drawing.Rectangle[] screens){
 var result=new Dictionary<int,Pt>();var cells=new List<System.Drawing.Rectangle>();
 int w=size.x,h=size.y;
 Func<Pt,System.Drawing.Rectangle> cell=p=>new System.Drawing.Rectangle(p.x-(int)Math.Round(w*0.21),p.y-2,w,h);
 Func<System.Drawing.Rectangle,bool> blocked=r=>blocks.Any(b=>b.IntersectsWith(r));
 foreach(var p in pts)cells.Add(cell(p));
 var slots=new List<Pt>();
 foreach(var screen in screens){
 var local=pts.Where(p=>screen.Contains(p.x+w/2,p.y+h/2)).ToList();
 int ox=local.Count==0?0:local.GroupBy(p=>((p.x-screen.Left)%w+w)%w).OrderByDescending(g=>g.Count()).First().Key;
 int oy=local.Count==0?0:local.GroupBy(p=>((p.y-screen.Top)%h+h)%h).OrderByDescending(g=>g.Count()).First().Key;
 for(int x=screen.Left+ox;x+w-(int)Math.Round(w*0.21)<=screen.Right;x+=w)for(int y=screen.Top+oy;y+h-2<=screen.Bottom;y+=h){
 var q=new Pt(x,y);if(!blocked(cell(q)))slots.Add(q);}
 }
 for(int i=0;i<pts.Count;i++){
 if(!blocked(cells[i]))continue;
 var src=pts[i];foreach(var q in slots.OrderBy(p=>Math.Pow(p.x-src.x,2)+Math.Pow(p.y-src.y,2))){
 var r=cell(q);if(cells.Any(a=>a.IntersectsWith(r)))continue;
 result[i]=q;cells[i]=r;break;
 }}
 return result;
 }
 static volatile bool running;
 static DateTime next;
 public static void Check(bool soon=false){
 if(soon)next=DateTime.MinValue;
 if(pending>0||running||DateTime.UtcNow<next||Mouse.LeftButton==MouseButtonState.Pressed)return;
 var blocks=new List<System.Drawing.Rectangle>();
 foreach(var shelf in Desk.all){Box r;var h=shelf.Handle;if(h!=IntPtr.Zero&&IsWindowVisible(h)&&GetWindowRect(h,out r))blocks.Add(System.Drawing.Rectangle.FromLTRB(r.l,r.t,r.r,r.b));}
 if(blocks.Count==0)return;
 next=DateTime.UtcNow.AddSeconds(3);running=true;
 var thread=new System.Threading.Thread(delegate(){
 try{Scan(blocks,true);}catch(Exception err){System.Diagnostics.Debug.WriteLine(err.Message);}finally{running=false;}
 });thread.IsBackground=true;thread.SetApartmentState(System.Threading.ApartmentState.STA);thread.Start();
 }
}
public class IconSurface:Panel {
 public const int W=92,H=94;
 public static int Columns(double width){return Math.Max(1,(int)Math.Floor(width/W));}
 public static int Snap(double d,int step){return (int)Math.Round(d/step,MidpointRounding.AwayFromZero);}
 public static Point Free(Point want,double width,HashSet<Point> used){
 int cols=Columns(width);
 if(want.X>=0){
 int cx=Math.Max(0,Math.Min(cols-1,Snap(want.X,W))),cy=Math.Max(0,Snap(want.Y,H));
 for(int radius=0;;radius++){
 for(int dx=-Math.Min(cx,radius);dx<=Math.Min(cols-1-cx,radius);dx++){
 int dy=radius-Math.Abs(dx);var p=new Point((cx+dx)*W,(cy+dy)*H);
 if(!used.Contains(p))return p;
 if(dy>0&&cy>=dy){p.Y=(cy-dy)*H;if(!used.Contains(p))return p;}
 }}}
 for(int i=0;i<=used.Count;i++){var p=new Point((i%cols)*W,(i/cols)*H);if(!used.Contains(p))return p;}
 throw new InvalidOperationException();
 }
 protected override Size MeasureOverride(Size available){
 var owner=ItemsControl.GetItemsOwner(this);var parent=owner as DependencyObject;
 while(parent!=null&&!(parent is Shelf))parent=VisualTreeHelper.GetParent(parent);
 double width=parent==null?W*4:Math.Max(W,((Shelf)parent).Width-54),height=0;
 double extent=0;
 var used=new HashSet<Point>();int cursor=0;
 foreach(UIElement el in InternalChildren)el.Measure(new Size(W,H));
 foreach(ListBoxItem item in InternalChildren.Cast<ListBoxItem>().OrderBy(c=>((Entry)c.Content).Spot.X<0?1:0)){
 var a=(Entry)item.Content;if(a.Spot.X<0){int cols=Columns(width);do{a.Actual=new Point((cursor%cols)*W,(cursor/cols)*H);cursor++;}while(used.Contains(a.Actual));}else a.Actual=Free(a.Spot,Math.Max(width,(Snap(a.Spot.X,W)+1)*W),used);extent=Math.Max(extent,a.Actual.X+W);used.Add(a.Actual);height=Math.Max(height,a.Actual.Y+H);
 }
 return new Size(extent,height);
 }
 protected override Size ArrangeOverride(Size size){
 foreach(ListBoxItem item in InternalChildren){var a=(Entry)item.Content;item.Arrange(new Rect(a.Actual,new Size(W,H)));}
 return size;
 }
}
public class Entry {
 public Point Spot=new Point(-1,-1),Actual;
 public string Name {get;set;}
 public string PathName {get;set;}
 public ImageSource Icon {get;set;}
 public bool Folder {get;set;}
}
class Files {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Info { public IntPtr icon; public int index; public uint attr;
 [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string name;
 [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string type; }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path,uint attr,out Info info,uint size,uint flags);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
 public static ImageSource Icon(string p){
 Info i; SHGetFileInfo(p,0,out i,(uint)Marshal.SizeOf(typeof(Info)),0x100);
 if(i.icon==IntPtr.Zero)return null;
 try{return Imaging.CreateBitmapSourceFromHIcon(i.icon,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());}finally{DestroyIcon(i.icon);}
 }
 public static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 public static string Target(string dir,string name){
 if(string.IsNullOrWhiteSpace(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name.TrimEnd(' ','.')!=name||System.Text.RegularExpressions.Regex.IsMatch(name,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase)) throw new IOException("Недопустимое имя для Windows.");
 return Path.Combine(dir,name);
 }
 public static void Create(string p,bool folder){
 if(File.Exists(p)||Directory.Exists(p))throw new IOException("Это имя уже занято.");
 if(folder) Directory.CreateDirectory(p); else new FileStream(p,FileMode.CreateNew,FileAccess.Write).Dispose();
 }
 public static string Transfer(string src,string dir,bool copy){
 src=Path.GetFullPath(src);dir=Path.GetFullPath(dir);
 bool folder=Directory.Exists(src);
 if(!folder&&!File.Exists(src))throw new IOException("Объект больше не доступен: "+src);
 if(Path.GetDirectoryName(src)==null||folder&&(Same(dir,src)||dir.StartsWith(src+"\\",StringComparison.OrdinalIgnoreCase)))throw new IOException("Нельзя поместить папку внутрь неё самой.");
 string n=Path.GetFileName(src),dest=Target(dir,n);
 if(Same(src,dest)&&!copy)return dest;
 string ext=folder?"":Path.GetExtension(n);
 for(int j=2;File.Exists(dest)||Directory.Exists(dest);j++)dest=Target(dir,n.Substring(0,n.Length-ext.Length)+" ("+j+")"+ext);
 if(folder){
 if(copy)FileSystem.CopyDirectory(src,dest,UIOption.AllDialogs,UICancelOption.ThrowException);
 else FileSystem.MoveDirectory(src,dest,UIOption.AllDialogs,UICancelOption.ThrowException);
 }else{
 if(copy)FileSystem.CopyFile(src,dest,UIOption.AllDialogs,UICancelOption.ThrowException);
 else FileSystem.MoveFile(src,dest,UIOption.AllDialogs,UICancelOption.ThrowException);
 }
 return dest;
 }
}
class Desk:Application {
 public static string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolderOption.DoNotVerify);
 public static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Полки");
 public static string KeyFor(string p){

 if(Files.Same(Path.GetDirectoryName(p),root))return "@space:"+Path.GetFileName(p);
 return p;
 }
 public static string ResolveKey(string key){
 if(key=="@desktop")return null;
 if(key.StartsWith("@space:"))return Files.Target(root,key.Substring(7));
 return key;
 }
 public static void Restore(){

 var rows=File.Exists(config)?File.ReadAllLines(config):new string[0];
 foreach(string line in rows){
 var row=line.Split('|');if(row.Length<7)continue;

 string path=ResolveKey(row[0]);
 if(path!=null&&Path.IsPathRooted(path)&&!Files.Same(path,desktop))Open(path,row);
 }
 if(all.Count==0){
 foreach(string n in new[]{"Проекты","Входящие"}){string p=Files.Target(root,n);Directory.CreateDirectory(p);Open(p,null);}
 }

 Save();
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 public static extern bool MoveFileEx(string from,string to,int flags);
 static void WriteLayout(){
 Directory.CreateDirectory(Path.GetDirectoryName(config));
 File.WriteAllLines(config+".new",all.Select(s=>s.LayoutLine()));
 if(File.Exists(config))File.Copy(config,config+".bak",true);
 if(!MoveFileEx(config+".new",config,9))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
 }
 public static string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Polki","layout.txt");
 public static List<Shelf> all=new List<Shelf>();
 static Forms.NotifyIcon tray;
 public static void WarnGroup(string reason){if(tray!=null)tray.ShowBalloonTip(4500,"Расположение значков",reason,Forms.ToolTipIcon.Info);}
 static bool closing;
 public static void Guard(Action a){try{a();}catch(OperationCanceledException){}catch(Exception e){MessageBox.Show(e.Message,"Полки",MessageBoxButton.OK,MessageBoxImage.Warning);}}
 public static string Ask(Shelf owner,string label,string initial,string dir=null,bool rename=false){
 var dialog=new NameDialog(owner,label,initial,dir??root,rename);
 return dialog.ShowDialog()==true?dialog.Field.Text:null;
 }
 public static void Add(Shelf owner){Guard(delegate{
 var dialog=new NameDialog(owner,"Новое пространство","Новая полка",root,false);if(dialog.ShowDialog()!=true)return;string n=dialog.Field.Text;
 string p=Files.Target(root,n);Files.Create(p,true);Open(p,null);all.First(s=>Files.Same(s.folder,p)).ApplyLook(dialog.Hex,dialog.IconKey);Save();
 });}
 public static void Open(string p,string[] row){
 var old=all.FirstOrDefault(x=>Files.Same(x.folder,p));if(old!=null){old.Show();return;}
 var s=new Shelf(p,all.Count,row);all.Add(s);s.Show();
 }
 public static void Save(){
 if(closing)return;
 Guard(WriteLayout);
 }
 public static void Quit(){Save();closing=true;tray.Dispose();foreach(var s in all.ToArray())s.DisposePanel();Current.Shutdown();}
 public static void ShowAll(){foreach(var s in all){s.Show();}}
 static void Menu(){
 var m=new Forms.ContextMenuStrip();
 m.Items.Add("Показать все",null,delegate{ShowAll();});
 m.Items.Add("Создать пространство…",null,delegate{Add(all.FirstOrDefault());});
 m.Items.Add("Открыть папку «Полки»",null,delegate{Guard(()=>Process.Start(root));});
 m.Items.Add("Выход",null,delegate{Quit();});
 tray.ContextMenuStrip=m;
 }
 [STAThread] public static void Main(){
 bool create=Environment.GetCommandLineArgs().Skip(1).Contains("--new-space");
 using(var request=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\Polki_NewSpace_145")){
 bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\PolkiDesktop_145",out first)){
 if(!first){if(create){request.Set();return;}File.WriteAllText(Path.ChangeExtension(config,"signal"),"show");return;}
 var app=new Desk{ShutdownMode=ShutdownMode.OnExplicitShutdown};
 try{
 if(string.IsNullOrEmpty(desktop))throw new IOException("Windows не вернула папку рабочего стола.");Directory.CreateDirectory(root);
 tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath),Text="Полки • Двойной щелчок — показать",Visible=true};
 tray.DoubleClick+=delegate{ShowAll();}; Menu();
 Restore();
 var listener=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(140)};bool opening=false;
 listener.Tick+=delegate{if(!opening&&(create||request.WaitOne(0))){create=false;opening=true;try{Add(null);}finally{opening=false;}}};listener.Start();
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(850)};
 timer.Tick+=delegate{var signal=Path.ChangeExtension(config,"signal");if(File.Exists(signal)){try{File.Delete(signal);}catch{}ShowAll();}foreach(var s in all.ToArray())s.Poll();DesktopGrid.Check();};timer.Start();
 app.SessionEnding+=delegate{Save();};app.Run();
 }catch(Exception e){MessageBox.Show(e.ToString(),"Полки");}finally{if(tray!=null)tray.Dispose();}
 }}}
}


class Shelf:UserControl { public Brush Accent {get{return badge.Background;}}
 public double Left,Top;
 HwndSource host;
 bool hidden;
 IntPtr parent;
 [StructLayout(LayoutKind.Sequential)] public struct XY { public int x,y; }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
 [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h,ref XY p);
 [DllImport("user32.dll")] static extern bool GetCursorPos(out XY p);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint what);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
 [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr h);
 public IntPtr Handle {get{return host==null||host.IsDisposed?IntPtr.Zero:host.Handle;}}
 static IntPtr Desktop(){
 foreach(string cls in new[]{"Progman","WorkerW"}){
 IntPtr top=IntPtr.Zero;
 while((top=FindWindowEx(IntPtr.Zero,top,cls,null))!=IntPtr.Zero){
 var view=FindWindowEx(top,IntPtr.Zero,"SHELLDLL_DefView",null);
 if(view!=IntPtr.Zero&&FindWindowEx(view,IntPtr.Zero,"SysListView32",null)!=IntPtr.Zero)return view;
 }}
 return IntPtr.Zero;
 }
 double Scale{get{return host!=null&&!host.IsDisposed&&host.CompositionTarget!=null?host.CompositionTarget.TransformToDevice.M11:1.0;}}
 void Position(bool raise){
 if(Handle==IntPtr.Zero)return;
 double z=Scale;
 var pt=new XY{x=(int)Math.Round(Left*z),y=(int)Math.Round(Top*z)};
 ScreenToClient(parent,ref pt);
 SetWindowPos(Handle,IntPtr.Zero,pt.x,pt.y,(int)Math.Ceiling(Width*z),(int)Math.Ceiling(Height*z),raise?16u:20u);
 }
 void ReleaseHost(){
 var old=host;host=null;
 if(old!=null&&!old.IsDisposed){old.RootVisual=null;old.Dispose();}
 }
 public void Show(){hidden=false;EnsureHost();Position(true);if(Handle!=IntPtr.Zero)ShowWindow(Handle,8);}
 void Hide(){hidden=true;if(Handle!=IntPtr.Zero)ShowWindow(Handle,0);}
 public void DisposePanel(){hidden=true;ReleaseHost();} void Close(){DisposePanel();Desk.all.Remove(this);}
 public void EnsureHost(){
 if(hidden)return;
 if(Handle!=IntPtr.Zero&&IsWindow(parent)&&IsWindow(Handle)){
 var icons=FindWindowEx(parent,IntPtr.Zero,"SysListView32",null);
 if(icons!=IntPtr.Zero&&GetWindow(icons,3)==IntPtr.Zero)Position(true);
 return;
 }
 ReleaseHost();parent=Desktop();if(parent==IntPtr.Zero)return;
 var ps=new HwndSourceParameters("Полки — "+Path.GetFileName(folder)){
 ParentWindow=parent,WindowStyle=0x46000000,ExtendedWindowStyle=0,Width=1,Height=1,PositionX=0,PositionY=0,UsesPerPixelTransparency=true};
 try{
 host=new HwndSource(ps);
 host.CompositionTarget.BackgroundColor=Colors.Transparent;
 host.SizeToContent=SizeToContent.Manual;
 host.RootVisual=this;Position(true);ShowWindow(Handle,8);
 }catch{ReleaseHost();if(IsWindow(parent))throw;}
 }
 void SetupMove(){
 var bar=Find<DockPanel>("bar");XY down=new XY();double l=0,t=0;
 PreviewMouseLeftButtonDown+=delegate{if(Handle!=IntPtr.Zero){SetFocus(Handle);SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,19);}};
 bar.MouseLeftButtonDown+=(o,e)=>{
 if(e.ClickCount==2){Explorer();return;}
 if(GetCursorPos(out down)){l=Left;t=Top;bar.CaptureMouse();e.Handled=true;}
 };
 bar.MouseMove+=(o,e)=>{
 if(!bar.IsMouseCaptured)return;
 if(e.LeftButton!=MouseButtonState.Pressed){bar.ReleaseMouseCapture();return;}
 XY cur;if(!GetCursorPos(out cur))return;
 Left=Math.Max(SystemParameters.VirtualScreenLeft,Math.Min(SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-110,l+(cur.x-down.x)/Scale));
 Top=Math.Max(SystemParameters.VirtualScreenTop,Math.Min(SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-52,t+(cur.y-down.y)/Scale));
 Position(false);
 };
 bar.MouseLeftButtonUp+=delegate{if(bar.IsMouseCaptured)bar.ReleaseMouseCapture();};
 bar.LostMouseCapture+=(o,e)=>{if(e.OriginalSource==bar){Desk.Save();DesktopGrid.Check(true);}};
 }

 Dictionary<string,Point> spots=new Dictionary<string,Point>(StringComparer.OrdinalIgnoreCase);
 string MapFile(){
 using(var sha=System.Security.Cryptography.SHA256.Create()){
 var id=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(Desk.KeyFor(folder).ToUpperInvariant()))).Replace("-","");
 return Path.Combine(Path.GetDirectoryName(Desk.config),"icons-"+id+".txt");}}
 void ReadMap(){
 try{var file=MapFile();if(!File.Exists(file))return;
 foreach(var line in File.ReadAllLines(file)){var f=line.Split('|');int x,y;if(f.Length==3&&int.TryParse(f[1],out x)&&int.TryParse(f[2],out y)&&x>=0&&y>=0&&x<100000&&y<1000000)spots[f[0]]=new Point(x,y);}
 }catch(IOException){}
 }
 void SaveMap(){
 Desk.Guard(delegate{
 var file=MapFile();Directory.CreateDirectory(Path.GetDirectoryName(file));
 File.WriteAllLines(file+".tmp",spots.Select(k=>k.Key+"|"+(int)k.Value.X+"|"+(int)k.Value.Y));
 if(!Desk.MoveFileEx(file+".tmp",file,9))throw new IOException("Не удалось сохранить позиции значков.");
 });
 }
 static T Child<T>(DependencyObject obj)where T:DependencyObject{
 if(obj==null)return null;if(obj is T)return (T)obj;
 for(int i=0;i<VisualTreeHelper.GetChildrenCount(obj);i++){var found=Child<T>(VisualTreeHelper.GetChild(obj,i));if(found!=null)return found;}return null;}
 Point grab=new Point(46,38);Entry anchor;DateTime lastScroll;
 Dictionary<Entry,Point> PlanIcons(string[] paths,Point target){
 var names=new HashSet<string>(paths,StringComparer.OrdinalIgnoreCase);
 var moving=list.Items.Cast<Entry>().Where(a=>names.Contains(a.PathName)).OrderBy(a=>a==anchor?0:1).ToList();
 var plan=new Dictionary<Entry,Point>();if(moving.Count==0)return plan;
 var surface=Child<IconSurface>(list);
 int cols=IconSurface.Columns(surface==null||surface.ActualWidth<1?Width-50:surface.ActualWidth);
 int dx=IconSurface.Snap(target.X-moving[0].Actual.X,IconSurface.W);
 int dy=IconSurface.Snap(target.Y-moving[0].Actual.Y,IconSurface.H);
 int minX=(int)moving.Min(a=>a.Actual.X)/IconSurface.W,maxX=(int)moving.Max(a=>a.Actual.X)/IconSurface.W;
 int minY=(int)moving.Min(a=>a.Actual.Y)/IconSurface.H;
 dx=Math.Max(-minX,Math.Min(cols-1-maxX,dx));dy=Math.Max(-minY,dy);
 var delta=new Vector(dx*IconSurface.W,dy*IconSurface.H);
 foreach(var a in moving)plan[a]=a.Actual+delta;
 var targets=new HashSet<Point>(plan.Values);
 var vacancies=new HashSet<Point>(moving.Select(a=>a.Actual).Where(p=>!targets.Contains(p)));
 foreach(Entry other in list.Items){
 if(plan.ContainsKey(other)||!targets.Contains(other.Actual))continue;
 var free=vacancies.OrderBy(p=>(p-other.Actual).LengthSquared).First();plan[other]=free;vacancies.Remove(free);
 }
 return plan;
 }
 void PlaceIcons(string[] paths,Point target){
 var plan=PlanIcons(paths,target);if(plan.Count==0)return;
 foreach(Entry a in list.Items)spots[a.Name]=a.Spot=plan.ContainsKey(a)?plan[a]:a.Actual;
 SaveMap();var surface=Child<IconSurface>(list);if(surface!=null){surface.InvalidateMeasure();list.UpdateLayout();}
 }
 Canvas overlay;Point? boxStart;HashSet<Entry> initial;bool invert;
 DispatcherTimer boxTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(55)};
 bool ScrollPart(object source){
 for(var d=source as DependencyObject;d!=null&&d!=list;d=VisualTreeHelper.GetParent(d))
 if(d is System.Windows.Controls.Primitives.ScrollBar)return true;
 return false;
 }
 Point Relative(Point point,bool toContent){
 var surface=Child<IconSurface>(list);if(surface==null)return point;
 return toContent?list.TranslatePoint(point,surface):surface.TranslatePoint(point,list);
 }
 void Outline(Rect r,bool box){
 var border=new Border{BorderBrush=badge.Background,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(box?2:7),Width=r.Width,Height=r.Height};
 var fill=badge.Background.Clone();fill.Opacity=box?0.17:0.23;border.Background=fill;
 Canvas.SetLeft(border,r.X);Canvas.SetTop(border,r.Y);overlay.Children.Add(border);
 }
 void Mark(Rect r){
 foreach(Entry a in list.Items){
 bool hit=r.IntersectsWith(new Rect(a.Actual.X+10,a.Actual.Y+7,IconSurface.W-20,IconSurface.H-16));
 bool selected=invert?initial.Contains(a)^hit:initial.Contains(a)||hit;
 if(selected&&!list.SelectedItems.Contains(a))list.SelectedItems.Add(a);
 if(!selected&&list.SelectedItems.Contains(a))list.SelectedItems.Remove(a);
 }}
 void BoxMove(Point end){
 if(!boxStart.HasValue)return;
 var rect=new Rect(boxStart.Value,Relative(end,true));overlay.Children.Clear();
 if(rect.Width<3&&rect.Height<3){foreach(Entry a in list.Items){if(initial.Contains(a)&&!list.SelectedItems.Contains(a))list.SelectedItems.Add(a);else if(!initial.Contains(a)&&list.SelectedItems.Contains(a))list.SelectedItems.Remove(a);}return;}
 Outline(new Rect(Relative(boxStart.Value,false),end),true);Mark(rect);
 }
 void FinishBox(bool cancel){
 if(!boxStart.HasValue)return;
 boxStart=null;boxTimer.Stop();overlay.Children.Clear();
 if(cancel){list.UnselectAll();foreach(var a in beforeBox)list.SelectedItems.Add(a);}
 if(frame.IsMouseCaptured)frame.ReleaseMouseCapture();Normal();
 }
 Entry[] beforeBox;
 void BeginBox(MouseButtonEventArgs e){
 list.Focus();held=null;beforeBox=list.SelectedItems.Cast<Entry>().ToArray();
 invert=(Keyboard.Modifiers&ModifierKeys.Control)!=0;
 if(!invert&&(Keyboard.Modifiers&ModifierKeys.Shift)==0)list.UnselectAll();
 initial=new HashSet<Entry>(list.SelectedItems.Cast<Entry>());
 boxStart=Relative(e.GetPosition(list),true);e.Handled=true;
 if(frame.CaptureMouse())boxTimer.Start();else FinishBox(true);
 }
 void SetupBox(){
 overlay=Find<Canvas>("overlay");list.SelectionChanged+=delegate{Normal();};
 PreviewMouseMove+=(o,e)=>{if(!boxStart.HasValue)return;if(e.LeftButton==MouseButtonState.Released){FinishBox(false);return;}BoxMove(e.GetPosition(list));e.Handled=true;};
 PreviewMouseLeftButtonUp+=(o,e)=>{if(boxStart.HasValue){BoxMove(e.GetPosition(list));FinishBox(false);e.Handled=true;}};
 frame.LostMouseCapture+=(o,e)=>{if(e.OriginalSource==frame)FinishBox(false);};
 boxTimer.Tick+=delegate{
 if(!boxStart.HasValue)return;if(Mouse.LeftButton!=MouseButtonState.Pressed){FinishBox(false);return;}
 var p=Mouse.GetPosition(list);var sv=Child<ScrollViewer>(list);if(sv==null)return;
 if(p.X<0||p.X>list.ActualWidth)sv.ScrollToHorizontalOffset(sv.HorizontalOffset+(p.X<0?-20:20));if(p.Y<0||p.Y>list.ActualHeight)sv.ScrollToVerticalOffset(sv.VerticalOffset+(p.Y<0?-20:20));list.UpdateLayout();BoxMove(p);
 };
 }
 void PreviewCells(DragEventArgs e,Entry under,string[] paths){
 overlay.Children.Clear();if(anchor==null||!IsLoaded)return;
 if(under!=null&&under.Folder&&!list.SelectedItems.Contains(under))return;
 var plan=PlanIcons(paths,TargetPoint(e));
 foreach(var pair in plan)if(list.SelectedItems.Contains(pair.Key)){
 var p=Relative(pair.Value,false);Outline(new Rect(p.X+2,p.Y+2,IconSurface.W-4,IconSurface.H-4),false);
 }
 }
 Point TargetPoint(DragEventArgs e){
 var surface=Child<IconSurface>(list);var pos=e.GetPosition((IInputElement)surface??list);
 var offset=sourceShelf!=null?sourceShelf.grab:(anchor==null?new Point(46,38):grab);
 return new Point(Math.Max(0,pos.X-offset.X),Math.Max(0,pos.Y-offset.Y));
 }
 static Shelf sourceShelf;
 static Point? releasePoint;
 Point[] SourceCells(string[] paths){
 if(paths.Length<2)return null;
 var entries=list.Items.Cast<Entry>().ToDictionary(a=>a.PathName,StringComparer.OrdinalIgnoreCase);
 if(!paths.All(entries.ContainsKey))return null;
 var first=entries[paths[0]].Actual;
 return paths.Select(p=>new Point((entries[p].Actual.X-first.X)/IconSurface.W,(entries[p].Actual.Y-first.Y)/IconSurface.H)).ToArray();
 }
 static Point[] Incoming(string[] paths){
 if(paths.Length<2)return null;
 if(sourceShelf!=null)return sourceShelf.SourceCells(paths);
 if(paths.All(p=>Files.Same(Path.GetDirectoryName(p),Desk.desktop)||Files.Same(Path.GetDirectoryName(p),Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory))))return DesktopGrid.ReadCells(paths);
 var source=Desk.all.FirstOrDefault(s=>Files.Same(s.folder,Path.GetDirectoryName(paths[0])));
 return source==null?null:source.SourceCells(paths);
 }
 [StructLayout(LayoutKind.Sequential)]struct FileIdentity {
 public uint attributes,ct1,ct2,at1,at2,wt1,wt2,volume,size1,size2,links,high,low;
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint mode,uint attrs,IntPtr template);
 [DllImport("kernel32.dll")]static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle file,out FileIdentity identity);
 static string Identity(string path){
 using(var file=CreateFile(path,0,7,IntPtr.Zero,3,0x02200000,IntPtr.Zero)){
 FileIdentity data;if(file.IsInvalid||!GetFileInformationByHandle(file,out data)||(data.low==0&&data.high==0))return null;
 return data.volume+"-"+data.high+"-"+data.low;
 }}
 void BeginFiles(string[] paths){
 paths=paths.OrderBy(p=>Files.Same(p,anchor.PathName)?0:1).ToArray();
 var cells=SourceCells(paths);
 var destinations=paths.Select(p=>Path.Combine(Desk.desktop,Path.GetFileName(p))).ToArray();
 var existing=cells==null?new string[0]:paths.Select(Identity).ToArray();
 var before=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 if(cells!=null)try{before.UnionWith(Directory.GetFileSystemEntries(Desk.desktop));}catch(IOException){}catch(UnauthorizedAccessException){}
 sourceShelf=this;releasePoint=null;handledInside=false;
 try{
 DragDrop.DoDragDrop(list,new DataObject(DataFormats.FileDrop,paths),DragDropEffects.Move);
 if(cells!=null&&!handledInside){
 var cursor=Forms.Cursor.Position;
 var drop=releasePoint??new Point(cursor.X,cursor.Y);
 TrackDesktop(paths,destinations,existing,before,cells,drop);
 }
 }finally{sourceShelf=null;handledInside=false;}
 }
 static bool handledInside;
 void TrackDesktop(string[] paths,string[] destinations,string[] existing,HashSet<string> before,Point[] cells,Point drop){
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(170)};int tries=0;
 timer.Tick+=delegate{
 tries++;
 var arrived=new List<int>();
 try{
 var fresh=Directory.GetFileSystemEntries(Desk.desktop).Where(p=>!before.Contains(p)).ToList();
 for(int i=0;i<paths.Length;i++){
 if(File.Exists(paths[i])||Directory.Exists(paths[i]))continue;
 string dest=destinations[i];var match=fresh.FirstOrDefault(p=>Files.Same(p,dest));
 if(match==null&&existing[i]!=null)match=fresh.FirstOrDefault(p=>Identity(p)==existing[i]);
 if(match!=null){destinations[i]=match;fresh.Remove(match);arrived.Add(i);}
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 var moved=arrived.ToArray();
 if(moved.Length==paths.Length||tries>=24){
 timer.Stop();if(moved.Length>=2)DesktopGrid.Deliver(moved.Select(i=>destinations[i]).ToArray(),moved.Select(i=>cells[i]).ToArray(),drop);
 }
 };timer.Start();
 }
 public static Point[] FitInside(Point[] cells,Point target,int columns,HashSet<Point> occupied){
 int w=IconSurface.W,h=IconSurface.H;
 int left=(int)cells.Min(c=>c.X),right=(int)cells.Max(c=>c.X),top=(int)cells.Min(c=>c.Y);
 int cols=Math.Max(columns,right-left+1);
 int x0=Math.Max(-left,Math.Min(cols-1-right,IconSurface.Snap(target.X,w)));
 int y0=Math.Max(-top,IconSurface.Snap(target.Y,h));
 for(int radius=0;;radius++){
 for(int dx=-Math.Min(radius,x0+left);dx<=Math.Min(radius,cols-1-right-x0);dx++){
 int dy=radius-Math.Abs(dx);
 for(int sign=1;sign>=-1;sign-=2){
 int y=y0+sign*dy;if(y+top<0)continue;
 var proposed=cells.Select(c=>new Point((x0+dx+c.X)*w,(y+c.Y)*h)).ToArray();
 if(!proposed.Any(occupied.Contains))return proposed;
 if(dy==0)break;
 }}}
 }
 void Receive(string[] added,Point[] cells,Point target,Dictionary<string,Point> prior){
 list.UpdateLayout();
 if(cells==null||added.Length<2){PlaceIcons(added,target);return;}
 var view=Child<ScrollViewer>(list);int columns=IconSurface.Columns(view!=null&&view.ViewportWidth>0?view.ViewportWidth:Width-50);
 var used=new HashSet<Point>(prior.Values);
 var placed=FitInside(cells.Take(added.Length).ToArray(),target,columns,used);
 var byName=new Dictionary<string,Point>(StringComparer.OrdinalIgnoreCase);
 for(int i=0;i<added.Length;i++)byName[added[i]]=placed[i];
 list.UnselectAll();
 foreach(Entry a in list.Items){
 Point p;if(byName.TryGetValue(a.PathName,out p))list.SelectedItems.Add(a);
 else if(!prior.TryGetValue(a.PathName,out p))p=a.Actual;
 spots[a.Name]=a.Spot=p;
 }
 SaveMap();var surface=Child<IconSurface>(list);if(surface!=null){surface.InvalidateMeasure();list.UpdateLayout();}
 if(view!=null){var corner=Child<System.Windows.Shapes.Rectangle>(view);if(corner!=null&&corner.TemplatedParent==view)corner.Fill=Brushes.Transparent;
 double x=placed.Min(p=>p.X),y=placed.Min(p=>p.Y);
 if(x<view.HorizontalOffset||x+IconSurface.W>view.HorizontalOffset+view.ViewportWidth)view.ScrollToHorizontalOffset(x);
 if(y<view.VerticalOffset||y+IconSurface.H>view.VerticalOffset+view.ViewportHeight)view.ScrollToVerticalOffset(y);
 }
 }
 void SendDesktop(){
 var paths=Selected();var cells=SourceCells(paths);var added=Transfer(paths,Desk.desktop,false);
 if(cells!=null&&added.Length>=2)DesktopGrid.Deliver(added,cells.Take(added.Length).ToArray(),null);
 }
 void DropIcons(object o,DragEventArgs e){
 Over(o,e);overlay.Children.Clear();Normal();if(e.Effects==DragDropEffects.None)return;
 var paths=(string[])e.Data.GetData(DataFormats.FileDrop);var a=Hit(e.OriginalSource);
 var dir=a!=null&&a.Folder&&!paths.Contains(a.PathName,StringComparer.OrdinalIgnoreCase)?a.PathName:folder;
 var target=IsLoaded?TargetPoint(e):new Point(0,0);
 if(Files.Same(dir,folder)&&paths.All(p=>Files.Same(Path.GetDirectoryName(p),folder))){
 handledInside=true;PlaceIcons(paths,target);e.Effects=DragDropEffects.Move;return;}
 handledInside=true;var shape=Incoming(paths);var prior=list.Items.Cast<Entry>().ToDictionary(item=>item.PathName,item=>item.Actual,StringComparer.OrdinalIgnoreCase);
 var added=Transfer(paths,dir,e.Effects==DragDropEffects.Copy);
 if(added.Length==0){e.Effects=DragDropEffects.None;return;}
 if(Files.Same(dir,folder))Receive(added,shape,target,prior);
 }
 public string Hex,IconKey="0";
 public void ApplyLook(string hex,string icon){Hex=hex;IconKey=icon;StyleShelf();}
 void Customize(){
 Desk.Guard(delegate{var dlg=new NameDialog(this,"Оформление",Path.GetFileName(folder),Desk.root,true,true);if(dlg.ShowDialog()==true){ApplyLook(dlg.Hex,dlg.IconKey);Desk.Save();}});
 }
 public string folder;
 ListBox list; TextBlock title,empty,status; Border frame,badge; int color; bool busy; string[] last; Point? start; Entry held;
 static string[] colors={"#85E3CA","#ACAAFF","#F8BE80","#FF99B5","#8BC9FF"};
 static Brush Paint(string c){return (Brush)new BrushConverter().ConvertFromString(c);}



 const string view=@"<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Name='frame' CornerRadius='17' Background='#19202C' BorderBrush='#414B5C' BorderThickness='1' Padding='12,10,12,8'>
 <Border.Resources>
 <SolidColorBrush x:Key='{x:Static SystemColors.ControlBrushKey}' Color='#121823'/>
 <Style TargetType='Button'><Setter Property='Foreground' Value='#DFE6EF'/><Setter Property='Background' Value='#2A3444'/><Setter Property='Margin' Value='4,0,0,0'/><Setter Property='Padding' Value='10,6'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Name='bg' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='Opacity' Value='0.74'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
 <Style TargetType='ScrollBar'>
 <Setter Property='Width' Value='10'/><Setter Property='Template'><Setter.Value>
 <ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent' Margin='1,3'>
 <Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical' Focusable='False'>
 <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb MinHeight='26' Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'>
 <Border Name='rail' Background='#52637A' CornerRadius='4' Margin='1,0' Width='6'/>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='rail' Property='Background' Value='#98AEC9'/></Trigger><Trigger Property='IsDragging' Value='True'><Setter TargetName='rail' Property='Background' Value='#85E3CA'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
 </Track></Grid><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
 <Style.Triggers><Trigger Property='Orientation' Value='Horizontal'><Setter Property='Width' Value='Auto'/><Setter Property='Height' Value='10'/><Setter Property='Template'><Setter.Value>
 <ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent' Margin='3,1'><Track Name='PART_Track' Orientation='Horizontal' IsDirectionReversed='False'>
 <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageLeftCommand' Opacity='0'/></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb MinWidth='26' Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Name='rail' Background='#52637A' CornerRadius='4' Height='6'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='rail' Property='Background' Value='#98AEC9'/></Trigger><Trigger Property='IsDragging' Value='True'><Setter TargetName='rail' Property='Background' Value='#85E3CA'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageRightCommand' Opacity='0'/></Track.IncreaseRepeatButton>
 </Track></Grid></ControlTemplate></Setter.Value></Setter></Trigger></Style.Triggers></Style>
 </Border.Resources>
 <Grid><Grid.RowDefinitions><RowDefinition Height='42'/><RowDefinition Height='*'/><RowDefinition Height='30'/></Grid.RowDefinitions>
 <DockPanel Name='bar' Background='Transparent' Margin='3,0,2,6'>
 <Border Name='badge' Width='32' Height='32' CornerRadius='10'><TextBlock Text='&#xE8B7;' FontFamily='Segoe MDL2 Assets' Foreground='#172330' FontSize='17' HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
 <Button Name='more' DockPanel.Dock='Right' Content='&#xE712;' FontFamily='Segoe MDL2 Assets' ToolTip='Меню пространства' Height='32'/>
 <TextBlock Name='title' Margin='10,0,6,0' FontSize='17' Foreground='White' FontWeight='SemiBold' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
 </DockPanel>
 <Border Grid.Row='1' Background='#121823' CornerRadius='11' Margin='0,4' Padding='4'>
 <Grid>
 <ListBox Name='list' Background='Transparent' BorderThickness='0' Foreground='White' SelectionMode='Extended' ScrollViewer.HorizontalScrollBarVisibility='Auto' ScrollViewer.CanContentScroll='False' ScrollViewer.VerticalScrollBarVisibility='Visible'>
 <ListBox.ItemContainerStyle><Style TargetType='ListBoxItem'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'>
 <Border Name='tile' CornerRadius='8' Margin='2' Background='Transparent' Width='88' Height='90'><StackPanel Margin='4,9,4,0'><Image Source='{Binding Icon}' Width='32' Height='32'/><TextBlock Margin='0,6,0,0' Foreground='#F3F6FB' FontSize='12' Text='{Binding Name}' TextWrapping='Wrap' MaxHeight='34' TextAlignment='Center' TextTrimming='CharacterEllipsis' /></StackPanel></Border>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='tile' Property='Background' Value='#293549'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='tile' Property='Background' Value='#385372'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter><Setter Property='ToolTip' Value='{Binding Name}'/></Style></ListBox.ItemContainerStyle>
 </ListBox>
 <Canvas Name='overlay' ClipToBounds='True' IsHitTestVisible='False'/>
 <StackPanel Name='hint' IsHitTestVisible='False' VerticalAlignment='Center'><TextBlock Text='&#xE898;' FontFamily='Segoe MDL2 Assets' FontSize='28' Foreground='#8293AD' TextAlignment='Center'/><TextBlock Name='empty' Text='Перетащи сюда файлы или папки' TextAlignment='Center' Margin='0,10,0,0' FontSize='14' Foreground='#B3C0D4'/></StackPanel>
 </Grid></Border>
 <DockPanel Grid.Row='2' Margin='4,2,12,0'><TextBlock Name='status' VerticalAlignment='Center' Foreground='#A6B4C9' TextTrimming='CharacterEllipsis'/></DockPanel>
 <Thumb Name='grip' Grid.Row='2' Width='20' Height='20' HorizontalAlignment='Right' VerticalAlignment='Bottom' Margin='0,0,-8,-4' Cursor='SizeNWSE'><Thumb.Template><ControlTemplate TargetType='Thumb'><Grid Background='Transparent'><Path Stroke='#899AB3' StrokeThickness='1.5' Data='M 5,15 L 15,5 M 10,15 L 15,10'/></Grid></ControlTemplate></Thumb.Template></Thumb>
 </Grid></Border>";
 T Find<T>(string n)where T:class{return frame.FindName(n) as T;}
 public Shelf(string p,int index,string[] row){
 folder=p;MinWidth=332;MinHeight=216;FontFamily=new FontFamily("Segoe UI");FontSize=13;
 frame=(Border)XamlReader.Parse(view);Content=frame;list=Find<ListBox>("list");title=Find<TextBlock>("title");status=Find<TextBlock>("status");empty=Find<TextBlock>("empty");badge=Find<Border>("badge");
 var r=SystemParameters.WorkArea;Width=432;Height=308;Left=r.Right-Width-24-((index/2)*448)%Math.Max(1,(int)r.Width-450);Top=r.Top+24+index%2*324;
 color=index%colors.Length;
 if(row!=null){try{Left=int.Parse(row[1]);Top=int.Parse(row[2]);Width=int.Parse(row[3]);Height=int.Parse(row[4]);color=Math.Abs(int.Parse(row[5])%colors.Length);}catch{}}
 if(Left+120>SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth||Left<SystemParameters.VirtualScreenLeft||Top+100>SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight||Top<SystemParameters.VirtualScreenTop){Left=r.Left+24+index*24;Top=r.Top+24+index*24;}
 Hex=row!=null&&row.Length>=9&&Look.Valid(row[7])?row[7]:colors[color];if(row!=null&&row.Length>=9)IconKey=row[8];
 badge.Cursor=Cursors.Hand;badge.ToolTip="Цвет и значок…";badge.MouseLeftButtonDown+=(o,e)=>{e.Handled=true;};badge.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Customize();};
 StyleShelf();
 Find<System.Windows.Controls.Primitives.Thumb>("grip").DragDelta+=(o,e)=>{Width=Math.Max(MinWidth,Width+e.HorizontalChange);Height=Math.Max(MinHeight,Height+e.VerticalChange);Position(false);};
 list.Loaded+=delegate{var scroll=Child<ScrollViewer>(list);if(scroll!=null){scroll.ApplyTemplate();var corner=Child<System.Windows.Shapes.Rectangle>(scroll);if(corner!=null&&corner.TemplatedParent==scroll)corner.Fill=Brushes.Transparent;}};
 list.ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(IconSurface)));ReadMap();
 SetupMove();SetupBox();
 
 
 Find<Button>("more").Click+=delegate{Popup(false);};
 list.MouseLeave+=delegate{if(Mouse.LeftButton==MouseButtonState.Released)held=null;};
 list.PreviewMouseRightButtonDown+=(o,e)=>{var a=Hit(e.OriginalSource);if(a==null||!list.SelectedItems.Contains(a))list.SelectedItem=a;};
 MouseRightButtonUp+=(o,e)=>Popup(Hit(e.OriginalSource)!=null);
 list.PreviewMouseLeftButtonDown+=(o,e)=>{if(ScrollPart(e.OriginalSource))return;held=Hit(e.OriginalSource);start=e.GetPosition(list);if(held!=null){var item=list.ItemContainerGenerator.ContainerFromItem(held) as ListBoxItem;if(item!=null){var local=e.GetPosition(item);if(local.X<8||local.X>IconSurface.W-8||local.Y<6||local.Y>IconSurface.H-6)held=null;}}if(held==null){BeginBox(e);return;}if(e.ClickCount==2){e.Handled=true;OpenItem(held);held=null;}else if(list.SelectedItems.Contains(held)&&Keyboard.Modifiers==ModifierKeys.None)e.Handled=true;};
 list.PreviewMouseLeftButtonUp+=(o,e)=>{if(held!=null&&Keyboard.Modifiers==ModifierKeys.None)list.SelectedItem=held;held=null;};
 list.PreviewMouseMove+=(o,e)=>{if(held==null||e.LeftButton!=MouseButtonState.Pressed||!start.HasValue||(e.GetPosition(list)-start.Value).Length<6)return;
 if(!list.SelectedItems.Contains(held))list.SelectedItem=held;anchor=held;var elem=list.ItemContainerGenerator.ContainerFromItem(held) as ListBoxItem;grab=elem==null?new Point(46,38):list.TranslatePoint(start.Value,elem);held=null;var paths=Selected();busy=true;
 try{Desk.Guard(()=>BeginFiles(paths));}finally{overlay.Children.Clear();anchor=null;busy=false;Normal();Reload(false);}};
 list.QueryContinueDrag+=(o,e)=>{if((e.KeyStates&DragDropKeyStates.LeftMouseButton)==0){var c=Forms.Cursor.Position;releasePoint=new Point(c.X,c.Y);}};
 AllowDrop=true;PreviewDragOver+=Over;PreviewDragEnter+=Over;PreviewDragLeave+=delegate{overlay.Children.Clear();Normal();};
 PreviewDrop+=DropIcons;
 PreviewKeyDown+=Keys;
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};timer.Tick+=delegate{timer.Stop();Desk.Save();};
 Find<System.Windows.Controls.Primitives.Thumb>("grip").DragCompleted+=delegate{Desk.Save();DesktopGrid.Check(true);};
 SizeChanged+=delegate{timer.Stop();timer.Start();};Unloaded+=delegate{timer.Stop();};
 Reload();
 }
 public string LayoutLine(){return string.Join("|",Desk.KeyFor(folder),(int)Left,(int)Top,(int)Width,(int)Height,color,false,Hex,IconKey);}
 void StyleShelf(){title.Text=Path.GetFileName(folder);title.ToolTip=folder;var b=Look.Paint(Hex??colors[color]);badge.Background=b;badge.Child=Look.Glyph(IconKey,Look.Ink(b));}
 Entry Hit(object obj){var d=obj as DependencyObject;if(d==null)return null;var item=ItemsControl.ContainerFromElement(list,d) as ListBoxItem;return item==null?null:item.Content as Entry;}
 string[] Selected(){return list.SelectedItems.Cast<Entry>().Select(a=>a.PathName).ToArray();}
 void Normal(){frame.BorderBrush=Paint("#414B5C");status.Text=list.SelectedItems.Count>0?"Выбрано: "+list.SelectedItems.Count+" из "+list.Items.Count:"Объектов: "+list.Items.Count;}
 void Over(object o,DragEventArgs e){
 e.Handled=true;e.Effects=DragDropEffects.None;if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
 var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths==null||paths.Length==0)return;
 bool fromDesktop=paths.Any(p=>Files.Same(Path.GetDirectoryName(p),Desk.desktop));
 bool copy=!fromDesktop&&((e.KeyStates&DragDropKeyStates.ControlKey)!=0||((e.KeyStates&DragDropKeyStates.ShiftKey)==0&&!Files.Same(Path.GetPathRoot(paths[0]),Path.GetPathRoot(folder))));
 if(e.RoutedEvent==DragDrop.PreviewDragOverEvent&&(DateTime.UtcNow-lastScroll).TotalMilliseconds>75){var scroll=Child<ScrollViewer>(list);var y=e.GetPosition(list).Y;if(scroll!=null&&(y<16||y>list.ActualHeight-16)){scroll.ScrollToVerticalOffset(scroll.VerticalOffset+(y<16?-18:18));lastScroll=DateTime.UtcNow;}}
 var effect=copy?DragDropEffects.Copy:DragDropEffects.Move;
 if((e.AllowedEffects&effect)==0&&!fromDesktop)effect=(e.AllowedEffects&DragDropEffects.Move)!=0?DragDropEffects.Move:DragDropEffects.Copy;
 e.Effects=effect&e.AllowedEffects;frame.BorderBrush=badge.Background;var a=Hit(e.OriginalSource);PreviewCells(e,a,paths);status.Text=anchor!=null&&(a==null||!a.Folder||list.SelectedItems.Contains(a))?"Переместить: "+paths.Length:(effect==DragDropEffects.Copy?"Копировать":"Переместить")+" → "+(a!=null&&a.Folder?a.Name:title.Text);
 }
 string[] Transfer(string[] paths,string dir,bool copy){var added=new List<string>();busy=true;try{Desk.Guard(delegate{foreach(var p in paths){if(Files.Same(p,Desk.root)||Desk.all.Any(s=>Files.Same(s.folder,p)))throw new IOException("Сначала закройте переносимое пространство.");added.Add(Files.Transfer(p,dir,copy));}});}finally{busy=false;Reload();}return added.ToArray();}
 public void Poll(){EnsureHost();if(Mouse.LeftButton==MouseButtonState.Released)held=null;if(!boxStart.HasValue&&!busy&&!hidden&&IsVisible&&held==null)Reload(false);}
 void Reload(bool force=true){
 try{
 var info=new DirectoryInfo(folder).GetFileSystemInfos().Where(f=>!Files.Same(f.Name,"desktop.ini")).OrderByDescending(f=>f is DirectoryInfo).ThenBy(f=>f.Name,StringComparer.CurrentCultureIgnoreCase).ToArray();
 var files=info.Select(f=>f.FullName).ToArray();var stamp=info.Select(f=>f.FullName+"|"+f.LastWriteTimeUtc.Ticks+"|"+(int)f.Attributes).ToArray();
 if(!force&&last!=null&&last.SequenceEqual(stamp))return;
 var selection=Selected();var entries=files.Select(p=>new Entry{Name=Path.GetFileName(p),PathName=p,Folder=Directory.Exists(p),Icon=Files.Icon(p)}).ToList();
 foreach(var entry in entries){Point v;if(spots.TryGetValue(entry.Name,out v))entry.Spot=v;}
 list.ItemsSource=entries;foreach(var a in entries)if(selection.Contains(a.PathName))list.SelectedItems.Add(a);
 last=stamp;Find<StackPanel>("hint").Visibility=files.Length==0?Visibility.Visible:Visibility.Collapsed;empty.Text="Перетащи сюда файлы или папки";Normal();
 }catch(Exception){last=null;list.ItemsSource=null;Find<StackPanel>("hint").Visibility=Visibility.Visible;empty.Text="Папка недоступна";status.Text="Проверь расположение папки";}
 }
 void Explorer(){Desk.Guard(()=>Process.Start(folder));}
 void OpenItem(Entry a){if(a!=null)Desk.Guard(()=>Process.Start(new ProcessStartInfo(a.PathName){UseShellExecute=true,WorkingDirectory=folder}));}
 void New(bool dir){Desk.Guard(delegate{string n=Desk.Ask(this,dir?"Новая папка":"Новый файл",dir?"Новая папка":"Заметка.txt",folder);if(n==null)return;Files.Create(Files.Target(folder,n),dir);Reload();});}
 void Rename(bool space){Desk.Guard(delegate{
 var a=list.SelectedItem as Entry;if(!space&&a==null)return;
 string p=space?folder:a.PathName;var n=Desk.Ask(this,"Переименовать",Path.GetFileName(p),Path.GetDirectoryName(p),true);if(n==null||n==Path.GetFileName(p))return;
 var dest=Files.Target(Path.GetDirectoryName(p),n);
 if(Directory.Exists(p))Directory.Move(p,dest);else File.Move(p,dest);
 if(space){folder=dest;StyleShelf();Desk.Save();SaveMap();}else{spots.Remove(a.Name);spots[n]=a.Actual;SaveMap();}Reload();});}
 void Delete(){var paths=Selected();if(paths.Length==0||MessageBox.Show("Отправить в корзину выбранные объекты ("+paths.Length+")?","Полки",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
 Desk.Guard(delegate{foreach(var p in paths){if(Directory.Exists(p))FileSystem.DeleteDirectory(p,UIOption.OnlyErrorDialogs,RecycleOption.SendToRecycleBin);else FileSystem.DeleteFile(p,UIOption.OnlyErrorDialogs,RecycleOption.SendToRecycleBin);}});Reload();}
 void Copy(bool cut){Desk.Guard(delegate{var paths=Selected();if(paths.Length==0)return;var d=new DataObject(DataFormats.FileDrop,paths);d.SetData("Preferred DropEffect",new MemoryStream(BitConverter.GetBytes(cut?2:1)));Clipboard.SetDataObject(d,true);});}
 void Paste(){Desk.Guard(delegate{if(!Clipboard.ContainsFileDropList())return;var paths=Clipboard.GetFileDropList().Cast<string>().ToArray();var stream=Clipboard.GetData("Preferred DropEffect") as MemoryStream;bool move=stream!=null&&stream.Length>=4&&BitConverter.ToInt32(stream.ToArray(),0)==2;var shape=Incoming(paths);var prior=list.Items.Cast<Entry>().ToDictionary(item=>item.PathName,item=>item.Actual,StringComparer.OrdinalIgnoreCase);var added=Transfer(paths,folder,!move);if(shape!=null&&added.Length>1)Receive(added,shape,new Point(0,0),prior);});}
 void Keys(object o,KeyEventArgs e){
 if(e.Key==Key.Escape){if(boxStart.HasValue)FinishBox(true);else list.UnselectAll();e.Handled=true;return;}
 if(Keyboard.Modifiers==ModifierKeys.Control){switch(e.Key){
 case Key.C:Copy(false);break;case Key.X:Copy(true);break;case Key.V:Paste();break;case Key.A:list.SelectAll();break;case Key.N:New(false);break;case Key.E:Explorer();break;default:return;}}
 else if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.N)New(true);
 else switch(e.Key){case Key.F2:Rename(false);break;case Key.F5:Reload();break;case Key.Delete:Delete();break;case Key.Enter:OpenItem(list.SelectedItem as Entry);break;default:return;}e.Handled=true;}
 const string menuView=@"<ContextMenu xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' FontFamily='Segoe UI' FontSize='12' Foreground='#EDF2FA' SnapsToDevicePixels='True' HasDropShadow='False'>
 <ContextMenu.Resources>
 <Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'><Border Height='1' Background='#374357' Margin='8,4'/></ControlTemplate></Setter.Value></Setter></Style>
 <Style TargetType='MenuItem'><Setter Property='Foreground' Value='#EDF2FA'/><Setter Property='FontSize' Value='12'/><Setter Property='Template'><Setter.Value>
 <ControlTemplate TargetType='MenuItem'><Grid>
 <Border Name='cell' CornerRadius='5' Padding='9,4' Background='Transparent' MinHeight='25'>
 <DockPanel><TextBlock DockPanel.Dock='Right' Name='arrow' Text='›' Visibility='Collapsed' Margin='12,0,0,0' Foreground='#B3C4DA'/>
 <TextBlock DockPanel.Dock='Right' Text='{TemplateBinding InputGestureText}' Foreground='#99ABC2' Margin='14,0,0,0' FontSize='11' VerticalAlignment='Center'/>
 <ContentPresenter ContentSource='Header' VerticalAlignment='Center'/></DockPanel></Border>
 <Popup Name='PART_Popup' Placement='Right' AllowsTransparency='True' IsOpen='{Binding IsSubmenuOpen,RelativeSource={RelativeSource TemplatedParent}}' Focusable='False'>
 <Border Background='#1B2432' BorderBrush='#425069' BorderThickness='1' CornerRadius='8' Padding='4'><ScrollViewer MaxHeight='430' VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer></Border></Popup>
 </Grid><ControlTemplate.Triggers>
 <Trigger Property='HasItems' Value='True'><Setter TargetName='arrow' Property='Visibility' Value='Visible'/></Trigger>
 <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='cell' Property='Background' Value='#35465D'/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
 </ContextMenu.Resources>
 <ContextMenu.Template><ControlTemplate TargetType='ContextMenu'><Border CornerRadius='9' Padding='4' Background='#1B2432' BorderBrush='#425069' BorderThickness='1'><ItemsPresenter/></Border></ControlTemplate></ContextMenu.Template>
 </ContextMenu>";
 void Popup(bool selected){
 var m=(ContextMenu)XamlReader.Parse(menuView);
 Action<string,Action> add=(name,action)=>{var parts=name.Split(new[]{"    "},StringSplitOptions.None);var i=new MenuItem{Header=parts[0],InputGestureText=parts.Length>1?parts[1]:""};i.Click+=delegate{Desk.Guard(action);};m.Items.Add(i);};
 if(selected){
 add("Открыть",()=>OpenItem(list.SelectedItem as Entry));add("Переместить на рабочий стол",SendDesktop);add("Вырезать",()=>Copy(true));add("Копировать",()=>Copy(false));add("Переименовать…",()=>Rename(false));add("В корзину…",Delete);
 }else{
 add("Папка    Ctrl+Shift+N",()=>New(true));add("Файл…    Ctrl+N",()=>New(false));
 
 m.Items.Add(new Separator());add("Вставить    Ctrl+V",Paste);add("Открыть в Проводнике",Explorer);add("Переименовать…",()=>Rename(true));
 add("Выровнять значки",()=>{spots.Clear();SaveMap();Reload();});add("Цвет и значок…",Customize);
 var sub=new MenuItem{Header="Открыть пространство"};
 foreach(string path in Directory.GetDirectories(Desk.root)){string p=path;var i=new MenuItem{Header=new TextBlock{Text=Path.GetFileName(p)}};i.Click+=delegate{Desk.Guard(()=>{Desk.Open(p,null);Desk.Save();});};sub.Items.Add(i);}m.Items.Add(sub);
 m.Items.Add(new Separator());add("Скрыть в трей",Hide);
 add("Закрыть пространство",()=>{if(Desk.all.Count==1){Desk.Quit();return;}Close();Desk.Save();});
 add("Выйти из приложения",Desk.Quit);
 }
 m.PlacementTarget=this;m.IsOpen=true;
 }
}














class NameDialog:Window {
 public string Hex,IconKey;
 public bool ColorOK=true;
 const string picker=@"<StackPanel xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Margin='0,16,0,0'>
 <DockPanel><TextBlock Text='Цвет' FontSize='13' FontWeight='SemiBold' Foreground='#EDF3FC' VerticalAlignment='Center'/>
 <Button Name='mix' DockPanel.Dock='Right' Content='Палитра…' Width='84' Height='27' FontSize='12' Margin='6,0,0,0'/>
 <Border Name='hexBorder' DockPanel.Dock='Right' Background='#101723' CornerRadius='6' Padding='7,4' BorderThickness='1' BorderBrush='#425069'><TextBox Name='hex' Width='64' FontFamily='Consolas' FontSize='13' VerticalContentAlignment='Center' TextAlignment='Center' BorderThickness='0' Foreground='#F0F5FF' Background='Transparent' CaretBrush='White' MaxLength='7' ToolTip='Код цвета #RRGGBB'/></Border><Grid/></DockPanel>
 <UniformGrid Name='swatches' Rows='1' Columns='10' Margin='-3,9,-3,14'/>
 <DockPanel><TextBlock Text='Значок' FontSize='13' FontWeight='SemiBold' Foreground='#EDF3FC' VerticalAlignment='Center'/>
 <Button DockPanel.Dock='Right' Name='upload' Content='Из файла…' ToolTip='PNG, JPG или ICO' Width='90' Height='27' FontSize='12'/><Grid/></DockPanel>
 <UniformGrid Name='icons' Rows='2' Columns='8' Margin='-3,6,-3,0'/>
 </StackPanel>";
 void Picker(Shelf owner,bool edit,Action validate){
 Hex=edit?owner.Hex:Look.Colors[Desk.all.Count%Look.Colors.Length];IconKey=edit?owner.IconKey:"0";
 var host=(StackPanel)Panel.Child;var ui=(StackPanel)XamlReader.Parse(picker);host.Children.Insert(host.Children.Count-1,ui);
 var sw=(System.Windows.Controls.Primitives.UniformGrid)ui.FindName("swatches");var icons=(System.Windows.Controls.Primitives.UniformGrid)ui.FindName("icons");
 var hex=(TextBox)ui.FindName("hex");var header=Get<Border>("badge");var upload=(Button)ui.FindName("upload");
 Action refresh=delegate{
 var b=Look.Paint(Hex);var ink=Look.Ink(b);header.Background=b;header.Child=Look.Glyph(IconKey,ink);Submit.Background=b;Submit.Foreground=ink;
 Field.CaretBrush=Field.SelectionBrush=Look.Bright(b);
 for(int i=0;i<sw.Children.Count;i++){
 var dot=(Border)((Button)sw.Children[i]).Content;
 dot.Child=Hex==Look.Colors[i]?new System.Windows.Shapes.Path{Data=Geometry.Parse("M1,6 L5,10 13,2"),Stroke=ink,StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}:null;
 }
 for(int i=0;i<icons.Children.Count;i++){var button=(Button)icons.Children[i];bool active=i.ToString()==IconKey;button.Background=active?b:Look.Paint("#283446");button.Content=Look.Glyph(i.ToString(),active?ink:Look.Paint("#C5D2E5"));}
 upload.Foreground=IconKey.StartsWith("png:")?Look.Bright(b):Brushes.White;
 validate();
 };
 foreach(string c in Look.Colors){string value=c;var item=new Button{Background=Brushes.Transparent,Height=31,ToolTip=c,Content=new Border{Width=26,Height=26,CornerRadius=new CornerRadius(14),Background=Look.Paint(c)}};item.Click+=delegate{hex.Text=value;};sw.Children.Add(item);}
 for(int i=0;i<Look.Names.Length;i++){string key=i.ToString();var item=new Button{Height=36,Margin=new Thickness(3),ToolTip=Look.Names[i]};item.Click+=delegate{IconKey=key;refresh();};icons.Children.Add(item);}
 hex.TextChanged+=delegate{string code=hex.Text.ToUpperInvariant();if(!code.StartsWith("#"))code="#"+code;ColorOK=Look.Valid(code);if(ColorOK)Hex=code;
 ((Border)ui.FindName("hexBorder")).BorderBrush=Look.Paint(ColorOK?"#425069":"#FF9C9C");refresh();};
 hex.Text=Hex;
 ((Button)ui.FindName("mix")).Click+=delegate{using(var dialog=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(Hex)}){if(dialog.ShowDialog()==Forms.DialogResult.OK)hex.Text=string.Format("#{0:X2}{1:X2}{2:X2}",dialog.Color.R,dialog.Color.G,dialog.Color.B);}};
 upload.Click+=delegate{Desk.Guard(delegate{var dlg=new Microsoft.Win32.OpenFileDialog{Title="Значок пространства",Filter="Изображения|*.png;*.jpg;*.jpeg;*.ico"};if(dlg.ShowDialog(this)==true){IconKey=Look.LoadImage(dlg.FileName);refresh();}});};
 }

 const string markup=@"<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' CornerRadius='15' BorderThickness='1' BorderBrush='#445269' Background='#19212F' Padding='18,16,18,16' TextOptions.TextFormattingMode='Display'>
 <Border.Resources>
 <Style TargetType='Button'>
 <Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='#E0E7F1'/><Setter Property='FontSize' Value='13'/><Setter Property='Background' Value='#2B3649'/><Setter Property='Height' Value='33'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
 <Border x:Name='face' CornerRadius='8' Background='{TemplateBinding Background}' BorderThickness='1' BorderBrush='Transparent'>
 <Grid><Border x:Name='shine' Background='White' Opacity='0' CornerRadius='7'/><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Grid>
 </Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='shine' Property='Opacity' Value='0.1'/></Trigger>
 <Trigger Property='IsPressed' Value='True'><Setter TargetName='face' Property='Opacity' Value='0.72'/></Trigger>
 <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='face' Property='BorderBrush' Value='White'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='face' Property='Opacity' Value='0.42'/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
 </Border.Resources>
 <StackPanel>
 <DockPanel Name='header' Background='Transparent' Height='34'>
 <Border Name='badge' Width='34' Height='34' CornerRadius='10'><Path Name='symbol' StrokeThickness='1.65' StrokeLineJoin='Round' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Width='21' Height='21' Stretch='None' Data='M2,6 Q2,4 4,4 L8,4 10,6 17,6 Q19,6 19,8 L19,15 Q19,17 17,17 L4,17 Q2,17 2,15 Z M8,11.5 L13,11.5 M10.5,9 L10.5,14'/></Border>
 <Button Name='close' DockPanel.Dock='Right' Background='Transparent' Width='28' Height='28' ToolTip='Закрыть (Esc)' Focusable='False' AutomationProperties.Name='Закрыть'><Path Stroke='#B4C0D3' StrokeThickness='1.5' StrokeStartLineCap='Round' StrokeEndLineCap='Round' Data='M1,1 L11,11 M1,11 L11,1'/></Button>
 <TextBlock Name='heading' Margin='11,0,0,0' Foreground='#F4F7FC' FontSize='17' FontWeight='SemiBold' VerticalAlignment='Center'/>
 </DockPanel>
 <TextBlock Name='caption' Margin='0,15,0,6' FontSize='12' Foreground='#B8C6DA'/>
 <Border Name='outline' Background='#101723' CornerRadius='8' BorderThickness='1.3' Padding='10,0' Height='37'>
 <TextBox Name='field' FontSize='14' Foreground='#F0F5FF' Background='Transparent' FocusVisualStyle='{x:Null}' MaxLength='255' VerticalContentAlignment='Center' SelectionOpacity='0.38' BorderThickness='0'>
 <TextBox.Template><ControlTemplate TargetType='TextBox'><Border Background='Transparent'><ScrollViewer Name='PART_ContentHost' VerticalAlignment='Center' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Disabled'/></Border></ControlTemplate></TextBox.Template>
 </TextBox></Border>
 <TextBlock Name='error' FontSize='12' Foreground='#FF9C9C' Margin='0,5,0,0' TextWrapping='Wrap' Visibility='Collapsed'/>
 <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' Margin='0,17,0,0'>
 <Button Name='cancel' Content='Отмена' Width='84' Margin='0,0,8,0' IsCancel='True'/>
 <Button Name='submit' Content='Создать' Width='102' Foreground='#142132' FontWeight='SemiBold' IsDefault='True'/>
 </StackPanel>
 </StackPanel></Border>";
 public readonly Border Panel;
 public readonly TextBox Field;
 public readonly Button Submit;
 T Get<T>(string name)where T:class{return Panel.FindName(name) as T;}
 public NameDialog(Shelf owner,string title,string initial,string dir,bool rename,bool edit=false){
 bool customize=title=="Новое пространство"||edit;
 WindowStyle=WindowStyle.None;AllowsTransparency=true;ResizeMode=ResizeMode.NoResize;Background=Brushes.Transparent;
 FontFamily=new FontFamily("Segoe UI");Title=title;Width=customize?394:370;SizeToContent=SizeToContent.Height;ShowInTaskbar=false;
 WindowStartupLocation=WindowStartupLocation.CenterScreen;UseLayoutRounding=true;
 Panel=(Border)XamlReader.Parse(markup);Content=Panel;
 var accent=owner==null?(Brush)new BrushConverter().ConvertFromString("#85E3CA"):owner.Accent;
 accent=Look.Bright(accent);var soft=accent.Clone();soft.Opacity=0.15;Get<Border>("badge").Background=soft;
 var symbol=Get<System.Windows.Shapes.Path>("symbol");symbol.Stroke=accent;
 if(rename)symbol.Data=Geometry.Parse("M3,14 L14,3 Q15,2 16,3 L18,5 Q19,6 18,7 L7,18 2,19 Z M12,5 L16,9");
 else if(title=="Новое пространство")symbol.Data=Geometry.Parse("M2,3 H9 V10 H2 Z M13,3 H19 V10 H13 Z M2,14 H9 V19 H2 Z M13,16.5 H19 M16,13.5 V19.5");
 else if(title=="Новый файл")symbol.Data=Geometry.Parse("M4,2 H12 L17,7 V19 H4 Z M12,2 V7 H17 M8,13 H13 M10.5,10.5 V15.5");
 Get<TextBlock>("heading").Text=title;
 var caption=Get<TextBlock>("caption");caption.Text=rename?"Новое имя":title=="Новая папка"?"Имя папки":title=="Новый файл"?"Имя файла с расширением":"Название пространства";
 Field=Get<TextBox>("field");Field.CaretBrush=Field.SelectionBrush=accent;
 System.Windows.Automation.AutomationProperties.SetName(Field,caption.Text);
 Submit=Get<Button>("submit");Submit.Background=accent;if(rename)Submit.Content="Сохранить";
 var outline=Get<Border>("outline");var error=Get<TextBlock>("error");
 Action validate=delegate{
 string msg=null;
 try{var path=Files.Target(dir,Field.Text);if((!rename||!Files.Same(Field.Text,initial))&&(Directory.Exists(path)||File.Exists(path)))msg="Это имя уже занято.";}
 catch(ArgumentException){msg="Недопустимое имя для Windows.";}catch(IOException){msg=string.IsNullOrWhiteSpace(Field.Text)?"Введите имя.":"Недопустимое имя для Windows.";}
 if(edit)msg=null;if(!ColorOK)msg="Введите цвет в формате #RRGGBB.";Submit.IsEnabled=msg==null;error.Text=msg;error.Visibility=msg==null?Visibility.Collapsed:Visibility.Visible;
 outline.BorderBrush=msg!=null?error.Foreground:Field.IsKeyboardFocused?Field.CaretBrush:(Brush)new BrushConverter().ConvertFromString("#475672");
 };
 Field.TextChanged+=delegate{validate();};Field.IsKeyboardFocusedChanged+=delegate{validate();};Field.Text=initial;validate();
 if(edit){Field.Visibility=outline.Visibility=caption.Visibility=Visibility.Collapsed;var heading=Get<TextBlock>("heading");heading.Text=initial;heading.TextTrimming=TextTrimming.CharacterEllipsis;}
 if(customize)Picker(owner,edit,validate);
 Submit.Click+=delegate{validate();if(Submit.IsEnabled)DialogResult=true;};
 Get<Button>("close").Click+=delegate{Close();};
 Get<DockPanel>("header").MouseLeftButtonDown+=(o,e)=>{if(e.LeftButton==MouseButtonState.Pressed)DragMove();};
 Loaded+=delegate{if(!edit){Field.Focus();Field.SelectAll();}};
 if(owner!=null&&owner.Handle!=IntPtr.Zero){
 WindowStartupLocation=WindowStartupLocation.Manual;
 var area=Forms.Screen.FromHandle(owner.Handle).WorkingArea;
 var scale=PresentationSource.FromVisual(owner).CompositionTarget.TransformFromDevice;
 var ul=scale.Transform(new Point(area.Left,area.Top));var br=scale.Transform(new Point(area.Right,area.Bottom));
 Left=Math.Max(ul.X,Math.Min(br.X-Width,owner.Left+(owner.Width-Width)/2));
 Top=Math.Max(ul.Y,Math.Min(br.Y-(customize?466:236),owner.Top+(owner.Height-(edit?348:customize?426:199))/2));
 }
 }
}



class Look {
 public static readonly string[] Colors={"#85E3CA","#ACAAFF","#F8BE80","#FF99B5","#8BC9FF","#A3E883","#FFDC75","#FF887E","#DBA0FF","#CBD5E1"};
 public static readonly string[] Names={"Папка","Портфель","Звезда","Сердце","Дом","Код","Музыка","Фото","Документ","Календарь","Игра","Облако","Почта","Книга","Молния","Монитор"};
 static readonly string[] Shapes={
 "M2,6 Q2,4 4,4 H9 L11,6 H20 Q22,6 22,8 V18 Q22,20 20,20 H4 Q2,20 2,18 Z M2,9 H22",
 "M4,7 H20 Q22,7 22,9 V18 Q22,20 20,20 H4 Q2,20 2,18 V9 Q2,7 4,7 Z M8,7 V5 Q8,3 10,3 H14 Q16,3 16,5 V7 M2,12 Q12,16 22,12 M12,13 V16",
 "M12,2 L15,8.5 22,9.5 17,14.5 18,21.5 12,18 6,21.5 7,14.5 2,9.5 9,8.5 Z",
 "M12,21 C8,17 2,13 2,8.5 C2,3 9,1 12,6 C15,1 22,3 22,8.5 C22,13 16,17 12,21 Z",
 "M2,11 L12,3 22,11 M5,9 V21 H10 V14 H14 V21 H19 V9",
 "M7,6 L1,12 7,18 M17,6 L23,12 17,18 M14,3 L10,21",
 "M9,17 V5 L21,3 V15 M9,9 L21,7 M9,17 A3.5,3 0 1 1 2,17 A3.5,3 0 1 1 9,17 M21,15 A3.5,3 0 1 1 14,15 A3.5,3 0 1 1 21,15",
 "M3,3 H21 V21 H3 Z M3,18 L9,12 13,16 16,13 21,18 M16,8 A2,2 0 1 1 12,8 A2,2 0 1 1 16,8",
 "M5,2 H14 L20,8 V22 H5 Z M14,2 V8 H20 M9,12 H16 M9,16 H14",
 "M3,5 H21 V21 H3 Z M7,3 V7 M17,3 V7 M3,10 H21 M7,14 H9 M12,14 H14 M7,17 H9",
 "M7,6 H17 Q20,6 21,12 L22,17 Q22,22 17,18 L15,16 H9 L7,18 Q2,22 2,17 L3,12 Q4,6 7,6 Z M6,11 H10 M8,9 V13 M16,12 L16.2,12 M18,10 L18.2,10",
 "M6,19 C0,19 0,10 6,10 C7,1 19,2 19,11 C24,11 24,19 18,19 Z",
 "M2,5 H22 V19 H2 Z M2,6 L12,14 22,6",
 "M12,6 Q7,3 2,5 V19 Q7,17 12,20 Q17,17 22,19 V5 Q17,3 12,6 V20",
 "M14,2 L4,14 H11 L10,22 20,10 H13 Z",
 "M2,4 H22 V17 H2 Z M12,17 V21 M8,21 H16"};
 public static bool Valid(string s){return s!=null&&System.Text.RegularExpressions.Regex.IsMatch(s,@"^#[0-9A-Fa-f]{6}$");}
 public static Brush Paint(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 public static Brush Ink(Brush b){
 var c=((SolidColorBrush)b).Color;Func<double,double> lin=x=>x<=0.04045?x/12.92:Math.Pow((x+0.055)/1.055,2.4);
 return .2126*lin(c.R/255d)+.7152*lin(c.G/255d)+.0722*lin(c.B/255d)>.225?Paint("#121C2B"):Brushes.White;}
 public static Brush Bright(Brush b){if(Ink(b)!=Brushes.White)return b;var c=((SolidColorBrush)b).Color;return new SolidColorBrush(Color.FromRgb((byte)(135+c.R*.46),(byte)(135+c.G*.46),(byte)(135+c.B*.46)));}
 public static UIElement Glyph(string key,Brush ink){
 if(key!=null&&key.StartsWith("png:"))try{
 var bmp=new System.Windows.Media.Imaging.BitmapImage();using(var f=new MemoryStream(Convert.FromBase64String(key.Substring(4)))){bmp.BeginInit();bmp.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;bmp.StreamSource=f;bmp.EndInit();bmp.Freeze();}
 return new Image{Source=bmp,Width=24,Height=24,Stretch=Stretch.Uniform};
 }catch{}
 int index;if(!int.TryParse(key,out index)||index<0||index>=Shapes.Length)index=0;
 var canvas=new Canvas{Width=24,Height=24};canvas.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(Shapes[index]),Stroke=ink,StrokeThickness=1.85,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
 return new Viewbox{Width=20,Height=20,Child=canvas};
 }
 public static string LoadImage(string file){
 var src=new System.Windows.Media.Imaging.BitmapImage();using(var st=File.OpenRead(file)){src.BeginInit();src.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;src.StreamSource=st;src.DecodePixelWidth=72;src.EndInit();src.Freeze();}
 var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(src));using(var ms=new MemoryStream()){enc.Save(ms);return "png:"+Convert.ToBase64String(ms.ToArray());}
 }
}



