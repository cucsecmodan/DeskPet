using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;

partial class Pet : Window {
    [STAThread] static int Main(string[] args) {
        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(args.Contains("--smoke")){
            try{
                var sample=new Pet(true){Opacity=0};
                sample.skipSave=true;sample.Show();sample.Tray();sample.testing=false;
                sample.Pass(true);
                var h=new WindowInteropHelper(sample).Handle;
                if((GetWindowLong(h,-20)&32)==0)throw new Exception("pass");
                sample.Hide();sample.Restore();
                if(!sample.IsVisible||(GetWindowLong(h,-20)&32)!=0)throw new Exception("restore");
                sample.Menu("");
                if(sample.panel==null||!sample.panel.IsVisible)throw new Exception("menu");
                sample.Menu("查看状态");sample.panel.UpdateLayout();app.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));if(sample.panel==null||sample.panel.ActualHeight<400)throw new Exception("status size "+(sample.panel==null?"closed":sample.panel.ActualHeight.ToString()));sample.Menu("玩耍");sample.Act("猜拳");sample.Act("石头");
                sample.Act("追光标");sample.Tick();
                sample.Menu("");
                sample.skipSave=true;
                app.Dispatcher.BeginInvoke(new Action(()=>sample.quitButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent))));
                app.Run();
                return sample.exiting && sample.tray==null ? 0 : 2;
            }catch(Exception e){File.WriteAllText("test-error.txt",e.ToString());return 1;}
        }
        if(args.Contains("--test")) {
            try {var t=new Pet(true); t.Test();if(args.Length==3)t.TestPhoto(args[2]);if(args.Length==2 && FindEyes(Decode(args[1])).Count!=2)return 3;return 0;}
            catch(Exception e){File.WriteAllText("test-error.txt",e.ToString());return 1;}
        }
        bool fresh;
        using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\CloudPet.Restore.v2",out fresh)){
            if(!fresh){signal.Set();return 0;}
            var p=new Pet(false);
            var listener=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(state,expired)=>app.Dispatcher.BeginInvoke(new Action(p.Restore)),null,-1,false);
            p.Show(); p.Tray(); p.Say("右键找我玩吧！");
            app.Run();listener.Unregister(null);return 0;
        }
    }
    static readonly string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CloudPet");
    string file=Path.Combine(root,"settings.xml");
    XElement cfg=new XElement("cloud",new XElement("pet",new XAttribute("name","小云")));
    XElement Current {get{return cfg.Elements("pet").ElementAt(index);}}
    int index;
    Random rand=new Random();
    Grid scene=new Grid(), body=new Grid();
    TextBlock speech=Label("",14),hat=Label("",38),badge=Label("",22),prop=Label("",27);
    TranslateTransform propOffset=new TranslateTransform();
    bool testing;
    Border bubble;
    FrameworkElement kitten;
    Canvas art;
    F.NotifyIcon tray;
    DispatcherTimer timer=new DispatcherTimer();
    RotateTransform tilt=new RotateTransform();
    TranslateTransform shift=new TranslateTransform();
    bool asleep,drag,held,quiet,roam,editing;
    Point start,origin;
    int direction=1;
    string effect="",activity="";
    DateTime until,started,walkEnd,nextWalk,deadline,water,returnAt;
    static DateTime Now {get{return DateTime.UtcNow;}}
    static Brush Ink(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
    static TextBlock Label(string s,double size){
        return new TextBlock{Text=s,FontSize=size,Foreground=Ink("#48364B"),TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    }
    Pet(bool test) {
        testing=test;
        if(!test && File.Exists(file))try{
            cfg=XElement.Load(file);index=(int?)cfg.Attribute("selected")??0;roam=(bool?)cfg.Attribute("roam")??false;
            if(index<0||index>=cfg.Elements("pet").Count())index=0;
            if(!cfg.Elements("pet").Any())throw new FormatException();
        }catch{cfg=new XElement("cloud",new XElement("pet",new XAttribute("name","小云")));index=0;}
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ShowInTaskbar=false;Topmost=true;ResizeMode=ResizeMode.NoResize;Title="小云桌宠";ShowActivated=false;
        FontFamily=new FontFamily("Microsoft YaHei UI");
        Width=254;Height=250;Content=scene;
        using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("Kitten.xaml"))
            kitten=(FrameworkElement)System.Windows.Markup.XamlReader.Load(stream);
        art=(Canvas)((Viewbox)kitten).Child;
        body.VerticalAlignment=VerticalAlignment.Bottom;body.RenderTransformOrigin=new Point(.5,.86);
        var transforms=new TransformGroup();transforms.Children.Add(stretch);transforms.Children.Add(tilt);transforms.Children.Add(shift);
        body.RenderTransform=transforms;scene.Children.Add(body);
        hat.VerticalAlignment=VerticalAlignment.Top;hat.Margin=new Thickness(0,-23,0,0);
        badge.HorizontalAlignment=HorizontalAlignment.Right;badge.VerticalAlignment=VerticalAlignment.Bottom;
        bubble=new Border{Background=Ink("#FFFDF9"),BorderBrush=Ink("#E2D6DC"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15),Padding=new Thickness(13,7,13,7),Child=speech,VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Center,MaxWidth=250,Visibility=Visibility.Hidden,MaxHeight=62};
        scene.Children.Add(bubble);
        prop.RenderTransform=propOffset;prop.IsHitTestVisible=false;prop.Foreground=Ink("#D75670");scene.Children.Add(prop);
        try{LoadPet(index);}catch{LoadPet(0);}
        Home();
        try{Left=(double?)cfg.Attribute("x")??Left;Top=(double?)cfg.Attribute("y")??Top;}catch{Home();}
        if(!test)Loaded+=delegate{Clamp();};
        MouseRightButtonUp+=delegate{if(!held)Menu("");};
        MouseLeftButtonDown+=delegate{held=true;drag=false;start=Pointer();origin=new Point(Left,Top);CaptureMouse();};
        MouseMove+=delegate{
            if(!held)return;var delta=Pointer()-start;
            if(!drag&&delta.Length>5)BeginCarry();
            if(drag){Left=origin.X+delta.X;Top=origin.Y+delta.Y;walkEnd=Now;}
        };
        MouseLeftButtonUp+=delegate{FinishPointer(true);};
        LostMouseCapture+=delegate{FinishPointer(false);};
        Closing+=delegate{
            exiting=true;timer.Stop();Dismiss();
            if(!skipSave)Save();
            if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
        };
        Closed+=delegate{Application.Current.Shutdown();};
        nextWalk=Now.AddSeconds(12);
        timer.Tick+=delegate{Tick();};timer.Interval=TimeSpan.FromMilliseconds(80);if(!test)timer.Start();
    }
    void LoadPet(int n){
        var item=cfg.Elements("pet").ElementAt(n);
        FrameworkElement visual=kitten;
        if(n!=0)visual=Photo(item);
        if(n!=index){activeSeconds=0;asleep=false;quiet=false;}
        index=n;stats=new Vitals(item);body.Children.Clear();body.Children.Add(visual);body.Children.Add(lids);body.Children.Add(hat);body.Children.Add(badge);
        AttachArt(n);hat.Text=(string)item.Attribute("hat")??"";
        SizePet((int?)item.Attribute("size")??152);
    }
    static BitmapSource Decode(string path){
        using(var stream=File.OpenRead(path)){
            var frame=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None).Frames[0];
            if(frame.PixelWidth<1||frame.PixelHeight<1||(long)frame.PixelWidth*frame.PixelHeight>32000000L||frame.PixelHeight>8L*frame.PixelWidth)throw new InvalidDataException();
            stream.Position=0;
            var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=512;b.StreamSource=stream;b.EndInit();b.Freeze();return b;
        }
    }
    void SizePet(int s){s=Math.Max(96,Math.Min(240,s));Width=Math.Max(254,s+44);Height=s+98;body.Width=body.Height=s;hat.FontSize=s*.23;FitEyes();Current.SetAttributeValue("size",s);}
    void Save(){
        if(skipSave||testing)return;
        try{
            Directory.CreateDirectory(root);
            cfg.SetAttributeValue("selected",index);cfg.SetAttributeValue("roam",roam);
            cfg.SetAttributeValue("x",Left);cfg.SetAttributeValue("y",Top);
            var tmp=file+"."+System.Diagnostics.Process.GetCurrentProcess().Id+".tmp";cfg.Save(tmp);
            if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
        }catch{Say("设置保存失败，请检查目录权限");}
    }
    Point Pointer(){var p=F.Cursor.Position;return FromDevice(new Point(p.X,p.Y));}
    Point FromDevice(Point p){var src=PresentationSource.FromVisual(this);return src==null?p:src.CompositionTarget.TransformFromDevice.Transform(p);}
    Rect Area(){
        var r=F.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
        return new Rect(FromDevice(new Point(r.Left,r.Top)),FromDevice(new Point(r.Right,r.Bottom)));
    }
    void Home(){var a=SystemParameters.WorkArea;Left=a.Right-Width-16;Top=a.Bottom-Height-8;}
    void Clamp(){var a=Area();Left=Math.Max(a.Left,Math.Min(Left,a.Right-Width));Top=Math.Max(a.Top,Math.Min(Top,a.Bottom-Height));}
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int n,int value);
    void Pass(bool enable){
        var h=new WindowInteropHelper(this).Handle;var style=GetWindowLong(h,-20);
        SetWindowLong(h,-20,enable?style|32:style&~32);
    }
    void Restore(){hideAt=DateTime.MinValue;returnAt=DateTime.MinValue;Show();Pass(false);Home();walkEnd=Now;Say("我回来啦！");}
    void Tray(){
        tray=new F.NotifyIcon{Icon=System.Drawing.SystemIcons.Information,Text="小云桌宠 · 双击恢复",Visible=true};
        var m=new F.ContextMenuStrip();
        m.Items.Add("显示并移回主屏",null,delegate{Restore();});
        m.Items.Add("关闭鼠标穿透",null,delegate{Pass(false);Show();});
        m.Items.Add("互动菜单",null,delegate{Restore();Menu("");});
        m.Items.Add("退出小云",null,delegate{Close();});
        tray.ContextMenuStrip=m;tray.DoubleClick+=delegate{Restore();};
    }
    void Say(string msg,string fx="跳"){
        timer.Interval=TimeSpan.FromMilliseconds(32);
        gesture="";speech.Text=msg;effect=fx;started=Now;until=started.AddSeconds(3.4);bubble.Visibility=Visibility.Visible;
    }
    void Tick(){
        var now=Now;AdvanceStats(now);
        if(hideAt!=DateTime.MinValue&&now>=hideAt){hideAt=DateTime.MinValue;Hide();}
        if(returnAt!=DateTime.MinValue&&now>=returnAt){Restore();gesture="找到";}
        if(deadline!=DateTime.MinValue&&now>=deadline){deadline=DateTime.MinValue;string completed=activity;activity="";Notify(completed+"结束啦！");Reward(completed+"完成");}
        if(water!=DateTime.MinValue&&now>=water){water=DateTime.MinValue;Notify("喝口水，放松一下吧！");gesture="提醒喝水";}
        if(!IsVisible&&!testing){timer.Interval=TimeSpan.FromSeconds(1);return;}
        double t=(now-started).TotalSeconds;
        if(now>=until)bubble.Visibility=Visibility.Hidden;
        bool moving=now>=landUntil&&panel==null&&!editing&&!held&&!asleep&&!quiet&&activity=="";
        if(moving&&roam&&now>nextWalk&&now>=walkEnd){
            effect="走";direction=rand.Next(2)*2-1;walkEnd=now.AddSeconds(3);nextWalk=now.AddSeconds(rand.Next(11,22));
        }
        bool walking=moving&&now<walkEnd;
        if(walking){
            var a=Area();
            if(effect=="追"){var d=Pointer()-new Point(Left+Width/2,Top+Height-body.Height/2);if(d.Length>55){d.Normalize();Left+=d.X*4;Top+=d.Y*4;}}
            else {if(Left<=a.Left)direction=1;if(Left+Width>=a.Right)direction=-1;Left+=direction*2;}
            Clamp();
        }
        Pose(t,walking);
        bool closed=asleep||t<.48||((effect=="♥"||effect=="挠"||effect=="抱")&&t<1.7)||now.TimeOfDay.TotalMilliseconds%4700<230;
        lids.Visibility=closed?Visibility.Visible:Visibility.Hidden;
        art.Children.OfType<Canvas>().First().Visibility=closed?Visibility.Hidden:Visibility.Visible;
        art.Children.OfType<System.Windows.Shapes.Path>().First(x=>x.Name=="Closed").Visibility=closed?Visibility.Visible:Visibility.Hidden;
        DrawFrame(t,walking);CarryMotion(now);
        badge.Text=asleep?"Zzz":activity!=""?"◷":quiet?"☾":"";
    }
    void Notify(string message){Say(message);if(tray!=null)tray.ShowBalloonTip(4000,"小云桌宠",message,F.ToolTipIcon.Info);}
}
