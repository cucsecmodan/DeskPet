using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Collections.Generic;

partial class Pet {
    Window panel;
    Button quitButton;
    bool exiting,skipSave;
    StackPanel stack;
    string page="";
    static readonly Dictionary<string,string> groups=new Dictionary<string,string>{
        {"亲近","摸摸头 抱一抱 挠下巴 击个掌 夸夸它 哄睡"},
        {"照顾","小鱼干 喝点水 草莓蛋糕 梳梳毛 盖被子 叫醒"},
        {"玩耍","猜拳 抛硬币 追光标 扔毛球 跳支舞 捉迷藏"},
        {"陪伴","专注25分钟 休息5分钟 提醒喝水 给我打气 安静陪我 结束陪伴"},
        {"装扮","戴皇冠 别朵花 蝴蝶结 摘下饰品 换宠物 编辑动作"},
        {"桌面","靠边坐 自由散步 暂停走动 调整大小 鼠标穿透 隐藏 设置 退出"}
    };
    static readonly string[] greetings={"呼噜呼噜，好舒服呀 ♡","再摸一下嘛！","蹭蹭你的手心～","头发都要乱啦！"};
    int taps;
    void Dismiss(){if(panel!=null){var old=panel;panel=null;old.Close();}}
    Button Choice(string name,Action action,bool peach=false){
        var b=new Button{Content=name,Height=36,Margin=new Thickness(3),Padding=new Thickness(4),Background=Ink(peach?"#FFE9D9":"#F1EEF9"),Foreground=Ink("#48364B"),BorderThickness=new Thickness(0),FontSize=14,Cursor=Cursors.Hand};
        b.Click+=delegate{action();};return b;
    }
    void Row(IEnumerable<string> items,int cols,Action<string> action,bool pin=false){
        var grid=new UniformGrid{Columns=cols,Margin=new Thickness(0,6,0,6)};stack.Children.Add(grid);
        foreach(var key in items){
            string k=key;
            var captions=new[]{"♡  亲近互动","♧  日常照顾","☆  一起玩耍","◷  陪伴模式","♕  个性装扮","▣  桌面控制"};
            var b=Choice(items==groups.Keys?captions[Array.IndexOf(groups.Keys.ToArray(),k)]:k,()=>action(k),cols==3);
            if(pin){
                b.ToolTip="右键固定到首位";
                b.PreviewMouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e){
                    e.Handled=true;Current.SetAttributeValue("pins",string.Join(" ",new[]{k}.Concat(Pins()).Distinct().Take(3)));Save();Menu(page);
                };
            }
            grid.Children.Add(b);
        }
    }
    string[] Pins(){return ((string)Current.Attribute("pins")??"摸摸头 小鱼干 猜拳").Split(' ');}
    void Menu(string p){
        page=p;walkEnd=Now;
        if(panel==null){
            panel=new Window{Title="小云互动",Width=320,SizeToContent=SizeToContent.Manual,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,FontFamily=FontFamily};
            panel.Deactivated+=delegate{if(!editing&&!exiting)Dismiss();};
            panel.PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape){if(page=="")Dismiss();else Menu("");}};
            panel.Closed+=delegate(object s,EventArgs e){if(panel==s)panel=null;};
        }
        stack=new StackPanel{Margin=new Thickness(13)};
        var a=Area();
        panel.Content=new Border{CornerRadius=new CornerRadius(19),BorderThickness=new Thickness(1),BorderBrush=Ink("#D9CFDF"),Background=Ink("#FFFCF9"),Child=new ScrollViewer{Content=stack,MaxHeight=a.Height-12,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        var header=new DockPanel();
        var back=Choice(p==""?"收起":"‹ 返回",()=>{if(p=="")Dismiss();else Menu("");});back.Width=54;
        if(p==""){
            quitButton=Choice("关闭程序",()=>Act("退出"),true);quitButton.Width=76;
            DockPanel.SetDock(quitButton,Dock.Right);header.Children.Add(quitButton);
        }
        DockPanel.SetDock(back,Dock.Right);header.Children.Add(back);
        var title=Label(p==""?(string)Current.Attribute("name"):p,19);title.FontWeight=FontWeights.Bold;header.Children.Add(title);stack.Children.Add(header);
        string mode=asleep?"睡梦中":quiet?"安静陪伴":roam?"自由散步":"原地休息";
        if(activity!="")mode=activity+" · 剩余 "+Math.Max(0,Math.Ceiling((deadline-Now).TotalMinutes))+" 分钟";
        if(p!="查看状态")stack.Children.Add(Label(mode+(water!=DateTime.MinValue?"   ·   已设喝水提醒":""),13));
        if(p==""){
            stack.Children.Add(Choice("查看状态     ·     Lv."+stats.Level+"    "+(stats[2]>=70?"开心":stats[2]>=35?"平静":"低落"),()=>Menu("查看状态")));
            Row(asleep?new[]{"盖被子","安静陪我","叫醒"}:Pins(),3,Act,true);
            Row(groups.Keys,2,Menu);
            if(Current.Elements("action").Any())Row(Current.Elements("action").Select(x=>(string)x.Attribute("name")),2,Act,true);
            stack.Children.Add(Label("右键动作可固定到第一排",12));
        }else if(p=="查看状态")StatusContent(mode);
        else if(groups.ContainsKey(p)){
            Row(groups[p].Split(' '),2,Act,p!="桌面");
            if(p=="装扮"&&hasArt)stack.Children.Add(Choice(Illustrated?"切回原图动作":"启用专属姿势",()=>{Current.SetAttributeValue("illustrated",Illustrated?"off":null);LoadPet(index);Save();Dismiss();}));
            if(p=="装扮"&&index!=0)stack.Children.Add(Choice("校准眨眼",Calibrate));
            if(p=="装扮"&&index!=0)stack.Children.Add(Choice((string)Current.Attribute("original")=="yes"?"启用自动抠图":"恢复原图",TogglePhoto,true));
        }
        else if(p=="猜拳")Row(new[]{"石头","剪刀","布"},3,Act);
        else if(p=="调整大小")Row(new[]{"小号","中号","大号"},3,Act);
        else if(p=="换宠物"){
            int j=0;
            foreach(var pet in cfg.Elements("pet")){
                int n=j++;stack.Children.Add(Choice((n==index?"✓  ":"")+(string)pet.Attribute("name"),()=>{
                    try{LoadPet(n);Clamp();Save();Dismiss();Say("今天由我陪你！");}catch{MessageBox.Show("无法载入这张图片，请重新导入。");}
                }));
            }
            stack.Children.Add(Choice("＋ 导入图片",Import,true));
        }else if(p=="设置"){
            stack.Children.Add(Choice(Topmost?"取消置顶":"开启置顶",()=>{Topmost=!Topmost;Menu("设置");}));
            stack.Children.Add(Choice("修改名字",()=>Edit(true)));
            stack.Children.Add(Choice("回到主屏",()=>{Dismiss();Restore();}));
        }else if(p=="编辑动作"){
            stack.Children.Add(Choice("＋ 创建专属互动",()=>Edit(false),true));
            foreach(var x in Current.Elements("action")){
                var item=x;stack.Children.Add(Choice("移除 · "+(string)x.Attribute("name"),()=>{
                    if(Pins().Contains((string)item.Attribute("name")))Current.SetAttributeValue("pins",null);
                    item.Remove();Save();Menu("编辑动作");
                }));
            }
        }
        var content=(FrameworkElement)panel.Content;
        content.Measure(new Size(320,a.Height));
        panel.Height=Math.Min(a.Height,Math.Ceiling(content.DesiredSize.Height));
        panel.Left=Math.Max(a.Left,Math.Min(a.Right-320,Left>=a.Left+320?Left-318:Left+Width));
        panel.Top=Math.Max(a.Top,Math.Min(a.Bottom-panel.Height-6,Top+Height-panel.Height));
        if(!testing&&!panel.IsVisible){panel.Show();panel.Activate();}
    }
    void Import(){
        Dismiss();editing=true;
        try{
            var d=new Microsoft.Win32.OpenFileDialog{Filter="图片|*.png;*.jpg;*.jpeg;*.bmp"};
            if(d.ShowDialog()!=true)return;
            var info=new FileInfo(d.FileName);
            if(info.Length>24*1024*1024)throw new InvalidDataException();
            var src=Decode(d.FileName);
            if(src.PixelHeight>4096)throw new InvalidDataException();
            Directory.CreateDirectory(root);
            var path=Path.Combine(root,Guid.NewGuid().ToString("N")+info.Extension);
            File.Copy(d.FileName,path);
            cfg.Add(new XElement("pet",new XAttribute("name",Path.GetFileNameWithoutExtension(info.Name).Substring(0,Math.Min(12,Path.GetFileNameWithoutExtension(info.Name).Length))),new XAttribute("image",path)));
            LoadPet(cfg.Elements("pet").Count()-1);Clamp();Save();Say("你好，我来啦！");
        }catch{MessageBox.Show("请选择有效的本地图片，文件大小不超过 24 MB。");}finally{editing=false;}
    }
    void Edit(bool rename){
        Dismiss();editing=true;
        var form=new Window{Title=rename?"修改名字":"创建互动",Width=330,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true,ResizeMode=ResizeMode.NoResize};
        var box=new StackPanel{Margin=new Thickness(18)};form.Content=box;
        var name=new TextBox{Text=rename?(string)Current.Attribute("name"):"",MaxLength=6,Padding=new Thickness(6)};
        box.Children.Add(Label(rename?"宠物名字":"动作名称（最多 6 字）",14));box.Children.Add(name);
        var lines=new TextBox{Height=96,AcceptsReturn=true,MaxLength=500,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var fx=new ComboBox{ItemsSource=new[]{"轻跳","跳舞","眨眼"},SelectedIndex=0};
        var poses=new ComboBox{ItemsSource=new[]{"使用基础动效"}.Concat(names.Take(30)).ToArray(),SelectedIndex=0};
        if(!rename){box.Children.Add(Label("随机台词，每行一句，建议 20 字以内",13));box.Children.Add(lines);box.Children.Add(fx);if(Illustrated){box.Children.Add(Label("专属姿势",13));box.Children.Add(poses);}}
        box.Children.Add(Choice("保存",()=>{
            var key=name.Text.Trim();if(key==""||key.Contains(" ")){MessageBox.Show("请输入不含空格的名称。");return;}
            if(rename)Current.SetAttributeValue("name",key);
            else{
                if(string.IsNullOrWhiteSpace(lines.Text)||groups.Values.SelectMany(x=>x.Split(' ')).Concat(new[]{"石头","剪刀","布","小号","中号","大号"}).Contains(key)||Current.Elements("action").Any(x=>(string)x.Attribute("name")==key)){MessageBox.Show("请填写台词并使用未占用的动作名。");return;}
                Current.Add(new XElement("action",new XAttribute("name",key),new XAttribute("fx",fx.SelectedIndex),poses.SelectedIndex>0?new XAttribute("pose",poses.SelectedItem):null,lines.Text.Trim()));
            }
            Save();form.Close();
        },true));
        try{form.ShowDialog();}finally{editing=false;}
        Menu("");
    }
}
