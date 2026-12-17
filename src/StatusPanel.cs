using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Xml.Linq;
using System.IO;

partial class Pet {
    static TextBlock Caption(string text,int size,string color,bool bold=false){
        var label=Label(text,size);label.Foreground=Ink(color);
        label.HorizontalAlignment=HorizontalAlignment.Left;label.TextAlignment=TextAlignment.Left;
        if(bold)label.FontWeight=FontWeights.Bold;return label;
    }
    static Border Meter(int value,string color,double width){
        return new Border{Background=Ink("#E9EDF6"),Height=8,Width=width,CornerRadius=new CornerRadius(4),
            Child=new Border{Background=Ink(color),CornerRadius=new CornerRadius(4),Width=value*width/100,HorizontalAlignment=HorizontalAlignment.Left}};
    }
    void StatusContent(string mode){
        var top=new DockPanel();
        var original=body.Children[0] as Image;
        FrameworkElement avatar;
        if(original!=null)avatar=new Image{Source=original.Source,Stretch=Stretch.Uniform};
        else avatar=new Border{Background=new VisualBrush(kitten){Stretch=Stretch.Uniform}};
        var portrait=new Border{Background=Ink("#FFFFFF"),CornerRadius=new CornerRadius(15),Width=65,Height=65,Padding=new Thickness(4),Child=avatar,Margin=new Thickness(0,0,12,0)};
        top.Children.Add(portrait);
        var details=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        details.Children.Add(Caption((string)Current.Attribute("name")+"   Lv."+stats.Level,16,"#343861",true));
        details.Children.Add(Caption(mode+"  ·  陪伴 "+stats.Minutes/60+"时"+stats.Minutes%60+"分",12,"#575D80"));
        details.Children.Add(Caption("成长  "+stats[6]%100+" / 100     累计 "+stats[6],12,"#575D80"));
        var xp=Meter(stats[6]%100,"#8270CF",170);xp.Margin=new Thickness(0,4,0,0);xp.HorizontalAlignment=HorizontalAlignment.Left;details.Children.Add(xp);
        top.Children.Add(details);
        stack.Children.Add(new Border{Child=top,Padding=new Thickness(10),Margin=new Thickness(2,7,2,9),Background=Ink("#EEEDFE"),CornerRadius=new CornerRadius(15)});
        string[] hints={"小鱼干 +22，蛋糕 +15。玩耍会消耗饱食。","梳梳毛 +24，吃东西和玩耍会弄脏毛发。","摸头 +5，抱抱 +7，跳舞 +8。","睡眠每分钟 +3，休息每分钟 +2。","喝水 +2。长期饥饿、脏乱或疲劳会影响健康。","摸头 +2，抱抱 +3，完成专注 +3。"};
        for(int i=0;i<6;i++){
            int v=stats[i];bool warning=i!=5&&v<35;
            string tint=i==5?"#DA7090":v<20?"#D84E58":warning?"#D88A22":"#4892D3";
            var row=new DockPanel{Height=30,Margin=new Thickness(6,0,6,0),ToolTip=hints[i],Background=Brushes.Transparent};
            var name=Caption(Vitals.Labels[i],14,"#423C59",true);name.Width=45;row.Children.Add(name);
            var amount=Caption(v+" / 100",12,tint,true);amount.TextAlignment=TextAlignment.Right;amount.Width=70;
            DockPanel.SetDock(amount,Dock.Right);row.Children.Add(amount);row.Children.Add(Meter(v,tint,150));stack.Children.Add(row);
        }
        var notes=new StackPanel();
        notes.Children.Add(Caption(asleep?"正在睡觉，每分钟恢复 3 点体力。":stats.Suggestion,13,"#75452E",true));
        var last=Caption(stats.Last,12,"#77594C");last.Margin=new Thickness(0,5,0,0);notes.Children.Add(last);
        stack.Children.Add(new Border{Background=Ink("#FFF0E3"),CornerRadius=new CornerRadius(11),Padding=new Thickness(10),Margin=new Thickness(2,8,2,3),Child=notes});
        Row(new[]{"小鱼干","梳梳毛","摸摸头","喝点水","抱一抱",asleep?"叫醒":"哄睡"},3,action=>{
            fromStatus=true;try{Act(action);}finally{fromStatus=false;}
        });
        stack.Children.Add(Label("悬停查看加减规则  ·  离线不扣数值",12));
    }
    bool fromStatus;
    void TestStats(){
        var pet=new XElement("pet");var s=new Vitals(pet);
        s.Change("小鱼干");if(s[0]!=90||s[1]!=76)throw new Exception("food");
        s.Change("小鱼干");if(s[0]!=100||!s.Last.Contains("饱食+10"))throw new Exception("cap");
        for(int i=0;i<30;i++)s.Change("跳支舞");
        if(s[3]!=0||s.Level!=1)throw new Exception("floor");
        s.Minute(true,false);s.Change("专注完成");
        if(s.Level!=2||new Vitals(XElement.Parse(pet.ToString()))[6]!=109)throw new Exception("save");
        if(new Vitals(new XElement("pet"))[6]!=0)throw new Exception("isolation");
        int before=stats[0];Menu("查看状态");
        var quick=stack.Children.OfType<UniformGrid>().Last().Children.OfType<Button>().First();
        quick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(stats[0]!=Math.Min(100,before+22)||page!="查看状态"||panel==null)throw new Exception("shortcut");
        var card=(FrameworkElement)panel.Content;
        card.Measure(new Size(320,900));card.Arrange(new Rect(0,0,320,card.DesiredSize.Height));card.UpdateLayout();
        var bmp=new RenderTargetBitmap(320,(int)Math.Ceiling(card.ActualHeight),96,96,PixelFormats.Pbgra32);
        bmp.Render(card);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var output=File.Create("bin/status.png"))png.Save(output);
        Dismiss();
    }
}
