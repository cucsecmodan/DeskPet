using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;

// Detect isolated, matching round eyes on light, flat-colour cartoon faces.
partial class Pet {
    Canvas lids=new Canvas{IsHitTestVisible=false};
    class Spot { public double x,y,w,h;public Color color; }
    static List<Spot> FindEyes(BitmapSource source){
        var bmp=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
        int w=bmp.PixelWidth,h=bmp.PixelHeight;
        var bytes=new byte[w*h*4];bmp.CopyPixels(bytes,w*4,0);
        var mark=new bool[w*h];var queue=new int[w*h];
        for(int i=0;i<mark.Length;i++)mark[i]=bytes[4*i+3]>200&&bytes[4*i]+bytes[4*i+1]*2+bytes[4*i+2]<775;
        var candidates=new List<Spot>();
        for(int i=0;i<mark.Length;i++){
            if(!mark[i])continue;
            int l=w,r=0,t=h,b=0,n=1;queue[0]=i;mark[i]=false;
            for(int j=0;j<n;j++){
                int pos=queue[j],x=pos%w,y=pos/w;
                l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                for(int d=0;d<4;d++){
                    int q=pos+(d==0?1:d==1?-1:d==2?w:-w);
                    if(q<0||q>=mark.Length||!mark[q]||Math.Abs(q%w-x)>1)continue;
                    mark[q]=false;queue[n++]=q;
                }
            }
            double width=r-l+1,height=b-t+1;
            if(width<w*.028||width>w*.12||height<width*.72||height>width*1.65||n<width*height*.59||t<h*.13||b>h*.76||l<5||r>=w-5)continue;
            int a=((t+b)/2*w+l-4)*4,c=((t+b)/2*w+r+4)*4;
            if(bytes[a+3]<245||bytes[c+3]<245||bytes[a+2]<205||bytes[c+2]<205)continue;
            if(Math.Abs(bytes[a]-bytes[c])+Math.Abs(bytes[a+1]-bytes[c+1])>47)continue;
            candidates.Add(new Spot{x=(l+r)*.5,y=(t+b)*.5,w=width,h=height,color=Color.FromRgb(bytes[a+2],bytes[a+1],bytes[a])});
        }
        foreach(var a in candidates)foreach(var b in candidates){
            if(b.x-a.x<w*.14||b.x-a.x>w*.45||Math.Abs(a.y-b.y)>a.h*.22||Math.Abs(a.w-b.w)>a.w*.17||Math.Abs(a.h-b.h)>a.h*.18)continue;
            if(Math.Abs((b.x-a.x)/a.w-4)>1.6)continue;
            return new List<Spot>{a,b};
        }
        return new List<Spot>();
    }
    void FitEyes(){
        lids.Children.Clear();
        if(index==0||!body.Children.Contains(lids)||(string)Current.Attribute("blink")=="off")return;
        var src=(BitmapSource)((Image)body.Children[0]).Source;
        int w=src.PixelWidth,h=src.PixelHeight;
        double scale=body.Width/Math.Max(w,h);
        var eyes=FindEyes(src);
        if(Current.Attribute("lx")!=null){
            eyes.Clear();
            foreach(var side in new[]{"l","r"}){
                double x=(double)Current.Attribute(side+"x")*w,y=(double)Current.Attribute(side+"y")*h;
                double width=Math.Abs((double)Current.Attribute("rx")-(double)Current.Attribute("lx"))*w*.26;
                var pixel=new byte[4];var bmp=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
                bmp.CopyPixels(new Int32Rect(Math.Max(0,Math.Min(w-1,(int)(x+width*.73))),Math.Max(0,Math.Min(h-1,(int)y)),1,1),pixel,4,0);
                eyes.Add(new Spot{x=x,y=y,w=width,h=width*1.18,color=Color.FromRgb(pixel[2],pixel[1],pixel[0])});
            }
        }
        foreach(var eye in eyes){
            double x=body.Width*.5+(eye.x-w*.5)*scale,y=body.Width*.5+(eye.y-h*.5)*scale;
            double rx=eye.w*scale*.67,ry=eye.h*scale*.63;
            var patch=new System.Windows.Shapes.Ellipse{Width=rx*2,Height=ry*2,Fill=new SolidColorBrush(eye.color)};
            Canvas.SetLeft(patch,x-rx);Canvas.SetTop(patch,y-ry);lids.Children.Add(patch);
            var arc=new PathFigure{StartPoint=new Point(x-rx*.84,y-1)};
            arc.Segments.Add(new QuadraticBezierSegment(new Point(x,y+ry*.68),new Point(x+rx*.84,y-1),true));
            lids.Children.Add(new System.Windows.Shapes.Path{Data=new PathGeometry(new[]{arc}),Stroke=Ink("#54334D"),StrokeThickness=Math.Max(1.4,rx*.34),StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        }
    }
    void Calibrate(){
        Dismiss();editing=true;
        var item=Current;var src=((Image)body.Children[0]).Source;
        var win=new Window{Title="校准眨眼",Width=408,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true,ResizeMode=ResizeMode.NoResize};
        var box=new StackPanel{Margin=new Thickness(12)};win.Content=box;
        var prompt=Label("依次点两只眼睛的中心，先点画面左侧",14);box.Children.Add(prompt);
        double s=350/Math.Max(src.Width,src.Height);
        var photo=new Image{Source=src,Width=src.Width*s,Height=src.Height*s,Margin=new Thickness(0,10,0,10)};
        box.Children.Add(photo);Point? first=null;
        photo.MouseLeftButtonDown+=(sender,e)=>{
            var v=e.GetPosition(photo);
            if(first==null){first=v;prompt.Text="再点画面右侧的眼睛";return;}
            if(v.X<=first.Value.X+5){first=null;prompt.Text="请重新点画面左侧的眼睛";return;}
            item.SetAttributeValue("lx",first.Value.X/photo.Width);item.SetAttributeValue("ly",first.Value.Y/photo.Height);
            item.SetAttributeValue("rx",v.X/photo.Width);item.SetAttributeValue("ry",v.Y/photo.Height);
            item.SetAttributeValue("blink",null);win.Close();
        };
        box.Children.Add(Choice("自动识别",()=>{item.SetAttributeValue("lx",null);item.SetAttributeValue("blink",null);win.Close();}));
        box.Children.Add(Choice("关闭眨眼",()=>{item.SetAttributeValue("blink","off");win.Close();}));
        try{win.ShowDialog();}finally{editing=false;}
        FitEyes();Save();Say(lids.Children.Count>0?"试试看，摸摸我的头！":"当前未启用眨眼。");
    }
}
