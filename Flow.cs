using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Sockets;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
class Relay:Form{
 static string[] names=new string[0],defaults={"st.dl.eccdnx.com","xz.pphimalayanrt.com","dl.steam.clngaa.com"};
 static string path=Path.Combine(Environment.SystemDirectory,@"drivers\etc\hosts");
 static string ip(int i){return "127.77.62."+(i+1);}
 static string block{get{return String.Concat(names.Select((n,i)=>"\r\n"+ip(i)+" "+n+" # CampusRelay-4F27"));}}
 static string Strip(string s){return Regex.Replace(s,@"\r\n127\.77\.62\.\d{1,3} [a-z0-9.-]+ # CampusRelay-4F27(?=\r?\n|\z)","");}
 static bool Valid(string n){return n.Length<=253&&Regex.IsMatch(n,@"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}\z");}
 static IEnumerable<string> Detect(string cache){
 return Regex.Matches(cache.ToLowerInvariant(),@"(?m)^[ \t]*([a-z0-9.-]+)[ \t]*\r?$").Cast<Match>().Select(m=>m.Groups[1].Value).Where(n=>Valid(n)&&Regex.IsMatch(n,@"(?:\.steamcontent\.com|\.steamcdn-a\.akamaihd\.net|^download\d*\.epicgames\.com|^epicgames-download\d*\.akamaized\.net|^blzddist\d*\.a\.akamaihd\.net|^autopatch[a-z0-9-]*\.(?:mihoyo\.com|hoyoverse\.com)|^dl\.delivery\.mp\.microsoft\.com|^packagespc\.xboxlive\.com|^gamedownloads\.rockstargames\.com|^down\.myapp\.com)$")).Distinct().Take(16);}
 static string Cache(){
 try{var p=new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"ipconfig.exe"),"/displaydns"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
 using(var q=System.Diagnostics.Process.Start(p))return q.StandardOutput.ReadToEnd();}catch{return "";}}
 string extra="";bool quitting,busyStart;
 NotifyIcon tray=new NotifyIcon();
 Queue<string> history=new Queue<string>();
 static string pref=@"Software\CampusFlow4";
 void Settings(){
 using(var f=new Form{Text="补充下载域名",ClientSize=new Size(435,320),StartPosition=FormStartPosition.CenterParent,Font=Font}){
 var input=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Bounds=new Rectangle(16,76,400,184),Text=extra};
 var ok=new Button{Text="保存",Bounds=new Rectangle(310,272,106,34)};
 f.Controls.AddRange(new Control[]{new Label{Text="每行一个完整的下载域名，最多 12 个。仅添加可信下载源。\n不要填写网址、登录域名或通配符。下次启动转发生效。",Bounds=new Rectangle(16,12,405,62)},input,ok});
 ok.Click+=delegate{var a=input.Lines.Select(x=>x.Trim().ToLowerInvariant()).Where(x=>x!="").Distinct().ToArray();if(a.Length>12||!a.All(Valid)){MessageBox.Show("请检查域名格式和数量。");return;}
 extra=String.Join("\r\n",a);using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(pref))k.SetValue("Extra",extra);f.Close();};f.ShowDialog(this);}}
 static IPAddress[] Resolve(string n){
 try{return Dns.GetHostAddresses(n).Where(a=>a.AddressFamily==AddressFamily.InterNetworkV6&&(a.GetAddressBytes()[0]&224)==32).ToArray();}catch{return new IPAddress[0];}}
 async Task StartRelay(){
 if(System.Diagnostics.Process.GetProcessesByName("CampusIPv6").Length>0)throw new Exception("请退出旧版助手。");
 Map(false);note="正在识别下载节点…";
 var found=await Task.Run(()=>{var all=extra.Split('\n').Select(x=>x.Trim()).Where(Valid).Take(12).Concat(Detect(Cache())).Concat(defaults).Distinct();
 return all.AsParallel().WithDegreeOfParallelism(6).Select(n=>new {host=n,addresses=Resolve(n)}).Where(x=>x.addresses.Length>0).ToArray();});
 if(quitting||IsDisposed)return;
 if(found.Length==0)throw new Exception("没有解析到公网 IPv6 下载节点。");
 names=found.Select(x=>x.host).ToArray();
 try{for(int i=0;i<names.Length;i++)foreach(int port in new[]{80,443})Bind(port,port,i,found[i].addresses);
 running=true;Map(true);note="已映射 "+names.Length+" 个域名，请重启下载客户端。";}catch{Stop();throw;}}
 void SetupTray(Button start,Button stop){
 var menu=new ContextMenuStrip();
 Action show=()=>{Show();WindowState=FormWindowState.Normal;Activate();};
 menu.Items.Add("打开主窗口",null,delegate{show();});
 menu.Items.Add("补充下载域名",null,delegate{show();Settings();});
 menu.Items.Add("停止转发",null,delegate{show();stop.PerformClick();});
 menu.Items.Add("退出并恢复映射",null,delegate{quitting=true;Close();});
 tray.Icon=Icon;tray.Text="青流  IPv6 下载助手";tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate{show();};tray.Visible=true;
 Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
 FormClosing+=(o,e)=>{if(!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();tray.ShowBalloonTip(2000,"青流","正在后台运行。右键托盘图标可退出。",ToolTipIcon.Info);return;}
 quitting=true;try{if(running)Stop();}catch(Exception ex){e.Cancel=true;quitting=false;show();MessageBox.Show(ex.Message);}};
 FormClosed+=delegate{tray.Visible=false;tray.Dispose();menu.Dispose();};}
  static Encoding enc=Encoding.GetEncoding(28591);
 static string Edit(string s,bool add){
 s=Strip(s);if(s.Contains("# CampusRelay-4F27"))throw new Exception("请检查 hosts 中的 CampusRelay-4F27 标记。");
 if(s.Contains("# CampusRelay-3E61"))throw new Exception("hosts 标记已变化，请检查标有 CampusRelay-3E61 的三行。");
 if(add){if(s.Contains("\0")||names.Any(n=>Regex.IsMatch(s,@"(?im)^\s*[^#\r\n]*\s"+Regex.Escape(n)+@"(\s|$)")))throw new Exception("hosts 编码或已有映射冲突，未修改。");return s+block;}return s;}
 static void Map(bool add){
 using(var f=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.Read)){
 byte[] b=new BinaryReader(f).ReadBytes((int)f.Length);string old=enc.GetString(b),next=Edit(old,add);
 if(old==next)return;
 if(!File.Exists(path+".CampusRelay-4F27.bak"))File.WriteAllBytes(path+".CampusRelay-4F27.bak",b);
 var bytes=enc.GetBytes(next);f.Position=add?b.Length:0;f.Write(bytes,(int)f.Position,bytes.Length-(int)f.Position);f.SetLength(bytes.Length);f.Flush(true);}
 }
 List<TcpListener> listeners=new List<TcpListener>();long total,connections;volatile string note="";bool running;
 readonly object gate=new object();
 readonly HashSet<TcpClient> clients=new HashSet<TcpClient>();
 readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
 double next;volatile int limit=20;
 Task Pace(int bytes){
 lock(gate){double now=watch.Elapsed.TotalMilliseconds;next=Math.Max(now,next)+bytes/(limit*1000.0);return Task.Delay((int)Math.Ceiling(next-now));}}
  static bool Tcp(string ip){try{var a=IPAddress.Parse(ip);using(var c=new TcpClient(a.AddressFamily)){return c.ConnectAsync(a,443).Wait(1800)&&c.Connected;}}catch{return false;}}
 static string Probe(){
 string gw="无",dns="失败";
 try{var g=System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(n=>n.GetIPProperties().GatewayAddresses).First(x=>x.Address.AddressFamily==AddressFamily.InterNetwork).Address;
 using(var p=new System.Net.NetworkInformation.Ping())gw=p.Send(g,1200).Status==System.Net.NetworkInformation.IPStatus.Success?"通":"无响应";}catch{}
 try{if(Dns.GetHostAddresses("www.baidu.com").Length>0)dns="通";}catch{}
 return "网关 "+gw+"   解析 "+dns+"   IPv4 "+(Tcp("223.5.5.5")?"通":"无响应")+"   IPv6 "+(Tcp("2400:3200::1")?"通":"无响应");}
 void Panel(){
 var cap=new NumericUpDown{Bounds=new Rectangle(195,456,75,31),Minimum=1,Maximum=60,Value=20};
 cap.ValueChanged+=delegate{limit=(int)cap.Value;};
 var title=new Label{Bounds=new Rectangle(18,458,175,30),Text="转发总限速（MB/s）"};
 var open=new Button{Bounds=new Rectangle(369,451,165,35),Text="查看诊断日志"};
 open.Click+=delegate{using(var f=new Form{Text="当前会话 · 最近 240 条",Width=750,Height=410}){f.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,Lines=history.Reverse().ToArray()});f.ShowDialog(this);}};  var info=new Label{Bounds=new Rectangle(18,497,535,75),Text="正在检测网络…"};
 Controls.AddRange(new Control[]{cap,title,open,info});
 bool busy=false;var timer=new System.Windows.Forms.Timer{Interval=60000};
 EventHandler sample=async delegate{if(busy||!running){info.Text="转发时每分钟检测网络。关闭窗口后仍在托盘运行。";return;}busy=true;
 try{string result=await Task.Run(()=>Probe());if(IsDisposed)return;
 info.Text=result+"\n转发时每分钟检测一次。单个测试地址无响应不代表断网。";
 history.Enqueue(DateTime.Now.ToString("MM-dd HH:mm:ss")+"   "+result+"   "+Units(Interlocked.Read(ref total)));if(history.Count>240)history.Dequeue();}  catch{info.Text="检测或日志写入失败";}finally{busy=false;}};
 timer.Tick+=sample;timer.Start();Shown+=sample;FormClosed+=delegate{timer.Dispose();};}
 async Task Pump(Stream a,Stream b,bool down){byte[] buf=new byte[65536];int n;while((n=await a.ReadAsync(buf,0,buf.Length).ConfigureAwait(false))>0){if(down)await Pace(n).ConfigureAwait(false);await b.WriteAsync(buf,0,n).ConfigureAwait(false);if(down)Interlocked.Add(ref total,n);}}
 async Task Pipe(TcpClient c,IPAddress[] ips,int port){
 using(c){foreach(var addr in ips)using(var remote=new TcpClient(AddressFamily.InterNetworkV6)){
 try{var t=remote.ConnectAsync(addr,port);if(await Task.WhenAny(t,Task.Delay(3500))!=t)continue;await t;}catch{continue;}
 try{Interlocked.Increment(ref connections);note="已连接 "+addr;var a=c.GetStream();var b=remote.GetStream();await Task.WhenAny(Pump(a,b,false),Pump(b,a,true));}catch{}return;}
 note="节点 IPv6 连接失败，请暂停下载并重试。";}}
 async void Loop(TcpListener l,IPAddress[] ips,int port){
 try{while(true){var c=await l.AcceptTcpClientAsync().ConfigureAwait(false);_Run(c,ips,port);}}catch(Exception e){if(running)note=e.Message;}}
 async void _Run(TcpClient c,IPAddress[] ips,int port){lock(gate){if(!running||clients.Count>=256){c.Close();return;}clients.Add(c);}try{await Pipe(c,ips,port);}catch{c.Close();}finally{lock(gate)clients.Remove(c);}}
 void Bind(int p,int dest,int i,IPAddress[] ips){var l=new TcpListener(IPAddress.Parse(ip(i)),p);l.ExclusiveAddressUse=true;l.Start(128);listeners.Add(l);Loop(l,ips,dest);}
 void Stop(){running=false;foreach(var l in listeners)l.Stop();listeners.Clear();TcpClient[] active;lock(gate){active=clients.ToArray();next=0;}foreach(var c in active)c.Close();Map(false);note="已移除本工具的映射。";}
  class Meter:IDisposable{
 public long rx,tx;public volatile bool bad;
 List<Socket> sockets=new List<Socket>();
 public static int Direction(byte[] b,int n,byte[] ip){
 if(n<20||(b[0]>>4)!=4||b[12]==127||b[16]==127)return 0;
 bool src=true,dst=true;for(int i=0;i<4;i++){src&=b[12+i]==ip[i];dst&=b[16+i]==ip[i];}
 return src==dst?0:src?1:-1;}
 public Meter(){
 try{foreach(var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()){
 var props=nic.GetIPProperties();
 if(nic.OperationalStatus!=System.Net.NetworkInformation.OperationalStatus.Up||!props.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork&&!g.Address.Equals(IPAddress.Any)))continue;
 var addr=props.UnicastAddresses.Select(u=>u.Address).FirstOrDefault(a=>a.AddressFamily==AddressFamily.InterNetwork&&!IPAddress.IsLoopback(a));
 if(addr==null)continue;
 var ip=addr.GetAddressBytes();var s=new Socket(AddressFamily.InterNetwork,SocketType.Raw,ProtocolType.IP);sockets.Add(s);
 s.ReceiveBufferSize=4194304;s.Bind(new IPEndPoint(addr,0));s.IOControl(IOControlCode.ReceiveAll,BitConverter.GetBytes(3),null);
 new Thread(()=>{var b=new byte[65536];try{while(true){int n=s.Receive(b);int d=Direction(b,n,ip);if(d==1)Interlocked.Add(ref tx,n);if(d==-1)Interlocked.Add(ref rx,n);}}catch{bad=true;}}){IsBackground=true}.Start();
 }}catch{bad=true;}if(sockets.Count==0)bad=true;
 System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged+=Changed;}
 void Changed(object sender,EventArgs e){bad=true;}
 public void Dispose(){System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged-=Changed;foreach(var s in sockets)s.Close();}
 }
 static string Units(double n){return n>=1e9?(n/1e9).ToString("F3")+" GB":n>=1e6?(n/1e6).ToString("F2")+" MB":(n/1000).ToString("F1")+" KB";}
 void MonitorPanel(int y){
 int retry=0;long carryDown=0,carryUp=0;var meter=new Meter();var a=new Label{Bounds=new Rectangle(18,y,400,32),Font=new Font(Font.FontFamily,13),ForeColor=Color.FromArgb(151,74,9),Text="正在启动 IPv4 统计…"};
 var b=new Label{Bounds=new Rectangle(18,y+39,530,52)};
 var reset=new Button{Bounds=new Rectangle(425,y,105,32),Text="清零 IPv4"};
 var hint=new Label{Bounds=new Rectangle(18,y+95,535,48),ForeColor=Color.DimGray,Text="统计带 IPv4 网关的网卡上所有应用的单播收发，排除 127.x 回环。\n从打开或清零起估算，含局域网，实际计费以校园网为准。"};
 Controls.AddRange(new Control[]{a,b,reset,hint});
 var clock=System.Diagnostics.Stopwatch.StartNew();long x=0,z=0,old=0;
 reset.Click+=delegate{x=carryDown+Interlocked.Read(ref meter.rx);z=carryUp+Interlocked.Read(ref meter.tx);old=0;clock.Restart();};
 var t=new System.Windows.Forms.Timer{Interval=1000};t.Tick+=delegate{
 if(meter.bad&&++retry>=15){retry=0;meter.Dispose();carryDown+=Interlocked.Read(ref meter.rx);carryUp+=Interlocked.Read(ref meter.tx);meter=new Meter();clock.Restart();old=carryUp+carryDown-x-z;}if(meter.bad){a.Text="IPv4 统计不可用";b.Text="网络变化或权限不足，每 15 秒重试。中断期间无法计量。";reset.Enabled=false;return;}
 reset.Enabled=true;long down=carryDown+Interlocked.Read(ref meter.rx)-x,up=carryUp+Interlocked.Read(ref meter.tx)-z,sum=down+up;
 a.Text="IPv4 累计    "+Units(sum)+"     "+Units((sum-old)/Math.Max(.001,clock.Elapsed.TotalSeconds))+"/s";
 b.Text="接收   "+Units(down)+"         发送   "+Units(up);old=sum;clock.Restart();};
 t.Start();FormClosed+=delegate{t.Dispose();meter.Dispose();};}
 Relay(bool only){
 using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(pref)){extra=k.GetValue("Extra","") as string??"";}  Text="青流    IPv6 下载助手    4.0";ClientSize=new Size(562,577);Font=new Font("Microsoft YaHei UI",10);BackColor=Color.White;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;
 var status=new Label{Bounds=new Rectangle(20,18,530,40),Font=new Font(Font.FontFamily,15),ForeColor=Color.Teal,Text="未启动"};
 MonitorPanel(307);Panel();Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);var tips=new Label{Bounds=new Rectangle(20,66,525,96),Text="先打开下载客户端并暂停任务。启动后重启客户端，再继续下载。\n临时修改 hosts，仅转发识别到的域名。其他流量仍可能走 IPv4。\n关闭窗口将驻留托盘。右键托盘图标可补充域名或完全退出。"};  var start=new Button{Bounds=new Rectangle(20,172,248,45),Text="启动 IPv6 转发",BackColor=Color.Teal,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
 var stop=new Button{Bounds=new Rectangle(282,172,250,45),Text="停止并清理映射"};
 var detail=new Label{Bounds=new Rectangle(20,236,520,83)};
 Controls.AddRange(new Control[]{status,tips,start,stop,detail});
 SetupTray(start,stop);start.Click+=async delegate{if(busyStart)return;busyStart=true;try{start.Enabled=stop.Enabled=false;await StartRelay();}catch(Exception e){note="启动失败";MessageBox.Show(e.Message);}finally{busyStart=false;if(!IsDisposed){start.Enabled=!running;stop.Enabled=true;}}};  stop.Click+=delegate{try{Stop();start.Enabled=true;}catch(Exception e){MessageBox.Show(e.Message);}};
 Shown+=delegate{try{if(File.ReadAllText(path).Contains("# CampusRelay-4F27"))Map(false);}catch(Exception ex){MessageBox.Show(ex.Message);}};  long prev=0;var sw=System.Diagnostics.Stopwatch.StartNew();var timer=new System.Windows.Forms.Timer{Interval=1000};timer.Tick+=delegate{long n=Interlocked.Read(ref total);status.Text=running?"转发中     "+((n-prev)/1e6/Math.Max(.001,sw.Elapsed.TotalSeconds)).ToString("F2")+" MB/s":"未启动";sw.Restart();prev=n;detail.Text="IPv6 转发接收量   "+(n/1e6).ToString("F2")+" MB      连接数   "+Interlocked.Read(ref connections)+"\n"+note;};timer.Start();}
 [STAThread]static void Main(){bool first;using(var m=new Mutex(true,"Global\\CampusRelay3E61",out first)){Application.EnableVisualStyles();if(!first){MessageBox.Show("助手已运行，请双击托盘图标或先退出旧版。");return;}Application.Run(new Relay(false));}}
}




