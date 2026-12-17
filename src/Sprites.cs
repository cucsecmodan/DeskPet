using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Security.Cryptography;

partial class Pet {
    readonly Image sprite=new Image{Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.5)};
    readonly ScaleTransform facing=new ScaleTransform();
    BitmapSource[] frames;
    bool hasArt,blanket,sitting;
    string gesture="";
    DateTime hideAt,landUntil;
    int hand;
    static readonly string[] names="摸摸头 抱一抱 挠下巴 击个掌 夸夸它 哄睡 小鱼干 喝点水 草莓蛋糕 梳梳毛 盖被子 叫醒 石头 剪刀 布 抛硬币 追光标 扔毛球 跳支舞 捉迷藏 专注25分钟 休息5分钟 提醒喝水 给我打气 安静陪我 结束陪伴 戴皇冠 别朵花 蝴蝶结 摘下饰品 自由散步 靠边坐".Split(' ');
    static bool Match(string path){
        using(var sha=SHA256.Create())using(var f=File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")=="D3557440EE56CE25FD2D93532BF85A1F200AD0DD8ACA7B8E456502D729542A20";
    }
    void ReadSheets(){
        if(frames!=null)return;
        var result=new BitmapSource[65];
        for(int pageNumber=0;pageNumber<4;pageNumber++){
            using(var stream=typeof(Pet).Assembly.GetManifestResourceStream("poses"+(pageNumber+1)+".png")){
                var sheet=new PngBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames[0];
                for(int i=0;i<16;i++){
                    int x=i%4,y=i/4,w=sheet.PixelWidth,h=sheet.PixelHeight;
                    var rect=new Int32Rect(x*w/4,y*h/4,(x+1)*w/4-x*w/4,(y+1)*h/4-y*h/4);
                    var frame=new CroppedBitmap(sheet,rect);frame.Freeze();
                    result[pageNumber*16+i+1]=frame;
                }
            }
        }
        frames=result;
    }
    void AttachArt(int n){
        hasArt=n!=0&&Match((string)Current.Attribute("image"));
        gesture="";sitting=false;landUntil=DateTime.MinValue;
        sprite.Visibility=Visibility.Hidden;hat.Visibility=Visibility.Visible;
        if(!hasArt)return;
        ReadSheets();sprite.RenderTransform=facing;
        RenderOptions.SetBitmapScalingMode(sprite,BitmapScalingMode.HighQuality);
        body.Children.Insert(1,sprite);
    }
    bool Illustrated {get{return hasArt&&(string)Current.Attribute("illustrated")!="off";}}
    int SelectFrame(double t,bool walking){
        int carry=CarryFrame(Now);if(carry!=0)return carry;

        if(walking){
            if(effect=="追")return 17;
            if(effect=="球")return 18;
            int step=(int)(Now.TimeOfDay.TotalSeconds*7)%4;
            return step==0?31:step==2?41:42;
        }
        int id=Array.IndexOf(names,gesture)+1;
        if(t<3 && id!=0){
            switch(id){
                case 1:return t<.8||t>1.65?1:34;
                case 2:return t<.55?2:33;
                case 6:return t<.65?35:6;
                case 7:return (int)(t*2.4)%2==0?7:37;
                case 8:return t<.48||t>2.15?38:8;
                case 9:return (int)(t*1.7)%2==0?9:39;
                case 10:return (int)(t*2)%2==0?10:40;
                case 12:return t<.55?35:t<1.5?12:36;
                case 13:case 14:case 15:return effect=="拳"?hand:id;
                case 19:return (int)(t*4)%2==0?44:(int)(t*4)%4==1?19:43;
                case 31:break;
                default:return id;
            }
        }
        if(gesture=="找到"&&t<2)return 47;
        if(asleep)return blanket?11:6;
        if(activity!="")return activity=="专注"?21:22;
        if(quiet)return 25;
        if(sitting)return 32;
        if(hat.Text!="")return hat.Text=="👑"?27:hat.Text=="🌸"?28:29;
        return 0;
    }
    void DrawFrame(double t,bool walking){
        if(!Illustrated)return;
        int id=SelectFrame(t,walking);
        sprite.Visibility=id==0?Visibility.Hidden:Visibility.Visible;
        body.Children[0].Visibility=id==0?Visibility.Visible:Visibility.Hidden;
        hat.Visibility=Visibility.Hidden;
        if(id==0)return;
        sprite.Source=frames[id];lids.Visibility=Visibility.Hidden;
        facing.ScaleX=id==17?(Pointer().X<Left+Width/2?-1:1):id==18?direction:
            (id==31||id==41||id==42)?-direction:1;
        prop.Text="";
        if(!walking&&!held){
            tilt.Angle=0;shift.X=0;shift.Y=-3;
            stretch.ScaleX=1;stretch.ScaleY=1+.012*Math.Sin(Now.TimeOfDay.TotalSeconds*3);
            if(t<3){
                double beat=Math.Sin(t*8)*Wave(t,3);
                if(id==1||id==34||id==3||id==5)tilt.Angle=beat*4;
                if(id==7||id==37||id==9||id==39)shift.Y+=beat*3;
                if(id==4||id==23||id==24||id==47)shift.Y-=10*Wave(t,.55);
                if(id==19||id==43||id==44)shift.Y-=12*Math.Abs(Math.Sin(t*Math.PI*2));
            }
        }
    }
    void TestPhoto(string filePath){
        skipSave=true;cfg.Add(new System.Xml.Linq.XElement("pet",new System.Xml.Linq.XAttribute("name","宠物小鱼"),new System.Xml.Linq.XAttribute("image",filePath)));
        LoadPet(1);water=DateTime.MinValue;
        if(!Illustrated)throw new Exception("Image mismatch");
        int n=0;var sheet=new RenderTargetBitmap(4*180,3*175,96,96,PixelFormats.Pbgra32);
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen()){
            foreach(var action in "摸摸头 抱一抱 击个掌 哄睡 盖被子 叫醒 小鱼干 喝点水 草莓蛋糕 跳支舞 专注25分钟 给我打气".Split((char)32)){
                Act(action);started=Now.AddSeconds(-.93);Tick();
                if(sprite.Visibility!=Visibility.Visible||lids.Visibility!=Visibility.Hidden||body.Children[0].Visibility!=Visibility.Hidden)throw new Exception(action);
                scene.Measure(new Size(Width,Height));scene.Arrange(new Rect(0,0,Width,Height));scene.UpdateLayout();
                var still=new RenderTargetBitmap(254,250,96,96,PixelFormats.Pbgra32);still.Render(scene);still.Freeze();dc.DrawImage(new CroppedBitmap(still,new Int32Rect(37,75,180,175)),new Rect(n%4*180,n/4*175,180,175));n++;
            }
        }
        sheet.Render(drawing);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(sheet));
        using(var f=File.Create("bin/poses-preview.png"))png.Save(f);
        started=Now.AddSeconds(-4);Tick();if(sprite.Source!=frames[21])throw new Exception("Focus");
        Act("结束陪伴");started=Now.AddSeconds(-4);Tick();if(sprite.Visibility==Visibility.Visible)throw new Exception("Idle");
        TestCarry();TestStats();LoadPet(0);if(hasArt)throw new Exception("Wrong pet");
    }
    void TestFrames(){
        ReadSheets();
        for(int i=1;i<=64;i++){
            var f=new FormatConvertedBitmap(frames[i],PixelFormats.Bgra32,null,0);
            int w=f.PixelWidth,h=f.PixelHeight;var pix=new byte[w*h*4];f.CopyPixels(pix,w*4,0);
            int opaque=0;
            for(int j=3;j<pix.Length;j+=4)if(pix[j]>128)opaque++;
            if(opaque<w*h/6||opaque>w*h*.9)throw new Exception("Invalid sprite "+i);
        }
        for(int i=0;i<names.Length;i++){
            gesture=names[i];hand=i+1;
            if(i!=30&&SelectFrame(.1,false)==0)throw new Exception(gesture);
        }
        gesture="";
    }
}
