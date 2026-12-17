using System;
using System.Linq;
using System.Xml.Linq;
using System.Collections.Generic;

sealed class Vitals {
    public static readonly string[] Labels={"饱食","清洁","心情","体力","健康","亲密","成长"};
    static readonly string[] Keys={"food","clean","mood","energy","health","bond","xp"};
    static readonly int[] Defaults={68,78,76,84,90,10,0};
    readonly XElement data;
    public Vitals(XElement pet){
        data=pet.Element("vitals");
        if(data==null){data=new XElement("vitals");pet.Add(data);}
    }
    public int this[int i] {
        get{int v;return int.TryParse((string)data.Attribute(Keys[i]),out v)?Bound(i,v):Defaults[i];}
    }
    static int Bound(int i,int v){return Math.Max(0,Math.Min(i==6?100000000:100,v));}
    public int Level {get{return 1+this[6]/100;}}
    public int Minutes {get{int n;return int.TryParse((string)data.Attribute("minutes"),out n)?Math.Max(0,n):0;}}
    public string Last {get{return (string)data.Attribute("last")??"来摸摸头，开始第一次互动吧。";}}
    public string Suggestion {
        get{
            if(this[0]<30)return "肚子咕咕叫，来条小鱼干吧。";
            if(this[1]<35)return "毛有点乱，帮我梳一梳吧。";
            if(this[3]<25)return "有点困了，想睡一会儿。";
            if(this[2]<40)return "陪我玩一会儿，好吗？";
            if(this[4]<65)return "喝点水，睡一觉，慢慢恢复。";
            if(this[0]>=95)return "吃饱啦，陪我玩一会儿吧。";
            return this[5]>=70?"有你在身边，今天也很安心。":"状态不错，今天想一起做什么？";
        }
    }
    public bool Change(string action,bool custom=false){
        switch(action){
            case "小鱼干":return Apply(action,22,-2,3,2,0,1,2);
            case "喝点水":return Apply(action,2,0,1,3,2,0,1);
            case "草莓蛋糕":return Apply(action,15,-4,9,3,0,1,2);
            case "梳梳毛":return Apply(action,0,24,4,0,1,2,2);
            case "摸摸头":case "挠下巴":return Apply(action,0,0,5,0,0,2,1);
            case "抱一抱":return Apply(action,0,0,7,0,0,3,2);
            case "击个掌":case "夸夸它":case "给我打气":return Apply(action,0,0,4,0,0,2,1);
            case "盖被子":case "哄睡":return Apply(action,0,0,2,0,0,1,0);
            case "石头":case "剪刀":case "布":case "抛硬币":return Apply(action,0,0,5,-2,0,1,2);
            case "追光标":case "扔毛球":case "捉迷藏":return Apply(action,-4,-5,10,-8,0,2,4);
            case "跳支舞":return Apply(action,-3,-2,8,-6,0,1,3);
            case "戴皇冠":case "别朵花":case "蝴蝶结":return Apply(action,0,0,3,0,0,1,0);
            case "专注完成":return Apply(action,-3,0,6,-5,0,3,15);
            case "休息完成":return Apply(action,0,0,3,8,2,1,3);
            default:return custom&&Apply(action,0,0,3,0,0,1,1);
        }
    }
    bool Apply(string action,params int[] delta){
        var changes=new List<string>();int before=Level;
        for(int i=0;i<delta.Length;i++){
            int prev=this[i],next=Bound(i,prev+delta[i]);
            if(next==prev)continue;
            data.SetAttributeValue(Keys[i],next);
            changes.Add(Labels[i]+(next>prev?"+":"")+(next-prev));
        }
        if(Level>before)changes.Add("升至 Lv."+Level);
        data.SetAttributeValue("last",action+"  ·  "+(changes.Count>0?string.Join("  ",changes.Take(3))+(changes.Count>3?"\n"+string.Join("  ",changes.Skip(3)):""):"数值已达上限"));
        return true;
    }
    public void Minute(bool sleeping,bool rest){
        int n=Minutes+1;data.SetAttributeValue("minutes",n);
        if(sleeping||rest)data.SetAttributeValue("energy",Bound(3,this[3]+(sleeping?3:2)));
        if(n%5!=0)return;
        bool low=this[0]<20||this[1]<20||this[3]<15;
        int[] delta={sleeping?0:-1,n%10==0?-1:0,low?-2:0,sleeping||rest?0:-1,low?-1:this[0]>=50&&this[1]>=50?1:0,0,low?0:1};
        for(int i=0;i<delta.Length;i++)data.SetAttributeValue(Keys[i],Bound(i,this[i]+delta[i]));
    }
}

partial class Pet {
    Vitals stats;
    DateTime lastSample=DateTime.UtcNow;
    double activeSeconds;
    void AdvanceStats(DateTime time){
        double seconds=(time-lastSample).TotalSeconds;lastSample=time;
        if(stats==null||seconds<=0||seconds>5||!IsVisible)return;
        activeSeconds+=seconds;
        if(activeSeconds<60)return;
        activeSeconds-=60;
        stats.Minute(asleep,activity=="休息");Save();RefreshStats();
    }
    void Reward(string action,bool custom=false){
        if(stats.Change(action,custom)){Save();RefreshStats();}
    }
    void RefreshStats(){
        if(panel!=null&&page=="查看状态")Menu(page);
    }
}
