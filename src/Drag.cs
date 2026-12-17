using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

partial class Pet {
    int carryStyle;
    DateTime liftedAt;
    const double LandingSeconds=.85;
    static readonly double[] Beats={.26,.42,.57,.72};

    void BeginCarry(){
        int next;
        if(!int.TryParse((string)Current.Attribute("nextCarry"),out next)||next<0||next>3)next=0;
        carryStyle=next;
        Current.SetAttributeValue("nextCarry",(next+1)%4);
        drag=true;liftedAt=Now;landUntil=DateTime.MinValue;
        gesture="";effect="";walkEnd=Now;
        timer.Interval=TimeSpan.FromMilliseconds(30);
    }
    void BeginLanding(){
        drag=false;
        landUntil=Now.AddSeconds(LandingSeconds);
        nextWalk=landUntil.AddSeconds(3);
        timer.Interval=TimeSpan.FromMilliseconds(30);
    }
    void FinishPointer(bool click){
        if(!held)return;
        held=false;
        if(IsMouseCaptured)ReleaseMouseCapture();
        if(drag){BeginLanding();Clamp();Save();}
        else if(click)Act(asleep?"叫醒":"摸摸头");
    }
    int CarryFrame(DateTime now){
        int first=49+carryStyle*4;
        if(held&&drag)return first+((int)(Math.Max(0,(now-liftedAt).TotalSeconds)/Beats[carryStyle])%2);
        return now<landUntil?first+((landUntil-now).TotalSeconds>.55?2:3):0;
    }
    void CarryMotion(DateTime now){
        if(CarryFrame(now)==0)return;
        double angle=0,x=0,y=0,sx=1,sy=1;
        if(held&&drag){
            double t=(now-liftedAt).TotalSeconds;
            double swing=Math.Sin(t*Math.PI/Beats[carryStyle]);
            switch(carryStyle){
                case 0:angle=8*swing;sy+=.05*Math.Abs(swing);y=-4*Math.Abs(swing);break;
                case 1:angle=11*swing;x=6*swing;y=-6+5*Math.Cos(6*t);break;
                case 2:angle=-5*swing;sy-=.07*Math.Abs(swing);sx+=.04*Math.Abs(swing);break;
                case 3:angle=-6+3*swing;y=-5+5*swing;sy+=.02*swing;break;
            }
        }else{
            double t=LandingSeconds-(landUntil-now).TotalSeconds;
            double squash=Wave(t,.28);
            sx+=.08*squash;sy-=.13*squash;
            if(carryStyle==1)y=-11*Wave(t-.23,.36);
            if(carryStyle==2)angle=6*Wave(t-.2,.5);
            if(carryStyle==3)sy-=.06*Wave(t,.77);
        }
        tilt.Angle=angle;stretch.ScaleX=sx;stretch.ScaleY=sy;
        shift.X=x;shift.Y=y-3;prop.Text="";
        timer.Interval=TimeSpan.FromMilliseconds(32);
    }
    void TestCarry(){
        var grid=new DrawingVisual();
        using(var dc=grid.RenderOpen()){
            for(int row=0;row<5;row++){
                held=true;BeginCarry();
                if(carryStyle!=row%4)throw new Exception("carry order");
                for(int col=0;col<4;col++){
                    if(col==2){held=false;BeginLanding();}
                    if(col<2)liftedAt=Now.AddSeconds(-(col+.25)*Beats[carryStyle]);
                    else landUntil=Now.AddSeconds(col==2?.74:.35);
                    Tick();
                    if(sprite.Source!=frames[49+4*(row%4)+col])throw new Exception("carry frame");
                    if(row==4)continue;
                    scene.Measure(new Size(Width,Height));scene.Arrange(new Rect(0,0,Width,Height));scene.UpdateLayout();
                    var still=new RenderTargetBitmap(254,250,96,96,PixelFormats.Pbgra32);
                    still.Render(scene);still.Freeze();
                    dc.DrawImage(new CroppedBitmap(still,new Int32Rect(37,75,180,175)),new Rect(col*180,row*175,180,175));
                }
            }
        }
        landUntil=DateTime.MinValue;Tick();
        if(CarryFrame(Now)!=0)throw new Exception("landing");
        var sheet=new RenderTargetBitmap(720,700,96,96,PixelFormats.Pbgra32);
        sheet.Render(grid);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(sheet));
        using(var f=File.Create("bin/drag-preview.png"))png.Save(f);
    }
}
