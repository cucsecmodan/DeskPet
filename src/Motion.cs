using System;
using System.Windows.Media;
partial class Pet {
    ScaleTransform stretch=new ScaleTransform();
    static double Wave(double t,double duration){
        return Math.Sin(Math.PI*Math.Min(1,Math.Max(0,t/duration)));
    }
    void Pose(double t,bool walking){
        double phase=Now.TimeOfDay.TotalSeconds;
        double angle=0,x=0,y=0,sx=1,sy=1;
        double u=Wave(t,2),pulse=Math.Sin(t*12),hop=Math.Abs(pulse);
        double lift=body.Width/152;
        string icon="";
        double px=body.Width*.36,py=18-30*t,opacity=1;
        if(held&&drag){angle=9*Math.Sin(phase*8);sy=1.045;sx=.97;}
        else if(asleep){
            angle=-10;sy=.85+Math.Sin(phase*2)*.025;sx=1.05;
            icon="z";py=16-(phase%2)*23;opacity=1-phase%2*.5;
        }else if(walking){
            angle=Math.Sin(phase*12)*5; y=-7*Math.Abs(Math.Sin(phase*12));sy=1+y*.004;
            if(effect=="球"){icon="◉";px=direction*(92-43*t);py=Height/2-24-Math.Abs(Math.Sin(t*6))*24;}
        }else if(t<3){
            switch(effect){
                case "♥":angle=-10*u+4*pulse*u;x=-6*u;sy=1-.085*u;icon="♥";break;
                case "抱":sx=1+.12*u;sy=1+.07*u;angle=6*Math.Sin(t*5)*u;y=-7*u;icon="♡";px=-px;break;
                case "挠":angle=12*u+3*Math.Sin(t*28)*u;y=-9*u;x=4*u*pulse;icon="♪";break;
                case "掌":double strike=Wave(t,.65);x=16*strike;angle=12*strike;y=-25*strike;icon="✋";py=5;break;
                case "夸":angle=-12*u;sy=1-.09*u;x=4*Math.Sin(t*18)*u;icon="✦";break;
                case "梳":angle=9*Math.Sin(t*7)*u;icon="✧";px=body.Width*.34*Math.Sin(t*7);py=44-body.Width*.42;break;
                case "🐟":case "🍰":case "💧":
                    double bite=effect=="💧"?Math.Sin(5*t):Math.Sin(t*(effect=="🐟"?15:10));
                    sy=1-u*(.065+.06*bite);sx=1+.04*bite*u;
                    angle=effect=="💧"?-14*u:6*bite*u;
                    icon=effect;px=20*Math.Max(0,1-t*2);py=54+body.Width*.11+6*bite;
                    opacity=Math.Min(1,Math.Max(0,2-t));break;
                case "舞":angle=16*Math.Sin(10*t);x=13*Math.Sin(6*t);y=-14*hop;icon="♫";px=body.Width*.42*Math.Sign(pulse);py=2;break;
                case "醒":sy=1+.13*Wave(t,1);sx=1-.07*Wave(t,1);angle=5*u*pulse;icon="☀";break;
                case "拳":y=-13*hop*u;angle=8*u*pulse;icon="✊";break;
                case "币":icon="●";px=26;py=40-82*Wave(t,1.2);angle=-6*Wave(t,1.2);break;
                case "眨眼":sy=1-.06*Wave(t,.4);break;
                default:y=-15*Wave(t,.56);sy=1+.05*Wave(t,.4)-.07*Wave(t-.4,.28);break;
            }
            if(effect!="舞")opacity*=Math.Min(1,Math.Max(0,2-t)*2);
        }
        if(!asleep&&!walking&&!held){
            sy+=.016*Math.Sin(phase*2.6);
            if(t>=3&&!quiet){angle=2*Math.Sin(phase*1.6);x=1.7*Math.Sin(phase*1.6);}
        }
        stretch.ScaleX=sx;stretch.ScaleY=sy;tilt.Angle=angle;shift.X=x*lift;shift.Y=y*lift-3;
        prop.Text=icon;propOffset.X=px;propOffset.Y=py;prop.Opacity=opacity;
        timer.Interval=TimeSpan.FromMilliseconds(walking||held||t<3?32:asleep||quiet?125:70);
    }
}
