using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

partial class Pet {
    void Act(string k){
        if(new[]{"猜拳","调整大小","换宠物","编辑动作","设置"}.Contains(k)){Menu(k);return;}
        landUntil=DateTime.MinValue;
        if(!fromStatus)Dismiss();
        string requested=k;bool isCustom=false;bool wasSleeping=asleep;
        if(hideAt!=DateTime.MinValue)hideAt=returnAt=DateTime.MinValue;
        if(k=="盖被子"||k=="哄睡")blanket=k=="盖被子";
        if(k=="靠边坐"||k=="自由散步"||k=="追光标"||k=="扔毛球")sitting=k=="靠边坐";
        walkEnd=Now;nextWalk=Now.AddSeconds(12);
        switch(k){
            case "摸摸头":Say(greetings[taps++%greetings.Length],"♥");break;
            case "抱一抱":Say("抱紧一点，就一小会儿 ♡","抱");break;
            case "挠下巴":Say("呼噜……再往左一点～","挠");break;
            case "击个掌":Say("啪！今天也很有默契！","掌");break;
            case "夸夸它":Say("嘿嘿，被你发现我的厉害啦！","夸");break;
            case "哄睡":case "盖被子":asleep=true;Say(k=="哄睡"?"晚安，做个好梦。":"被窝好暖和呀。");break;
            case "叫醒":asleep=false;Say("醒啦！伸个懒腰～","醒");break;
            case "小鱼干":Say("咔嚓！还想再吃一条～","🐟");break;
            case "喝点水":Say("咕嘟咕嘟，你也喝一口吧。","💧");break;
            case "草莓蛋糕":Say("鼻尖沾到奶油啦！","🍰");break;
            case "梳梳毛":Say("毛茸茸，软乎乎～","梳");break;
            case "石头":case "剪刀":case "布":
                var hands=new[]{"石头","剪刀","布"};int j=rand.Next(3);hand=13+j;
                Say("我出"+hands[j]+"！"+new[]{"平局～","你赢啦！","我赢啦！"}[(j-Array.IndexOf(hands,k)+3)%3],"拳");break;
            case "抛硬币":Say(rand.Next(2)==0?"正面！":"反面！","币");break;
            case "追光标":case "扔毛球":
                if(activity!=""){Say("结束计时后再去玩吧！");break;}
                quiet=asleep=false;direction=Left>Area().Left+Area().Width/2?-1:1;
                Say(k=="追光标"?"别跑太快哦！":"去捡毛球啦！",k=="追光标"?"追":"球");
                walkEnd=Now.AddSeconds(k=="追光标"?10:2);break;
            case "跳支舞":asleep=false;Say("♪ 一二三，转个圈～","舞");break;
            case "捉迷藏":returnAt=Now.AddSeconds(15);if(Illustrated){Say("数到三，再来找我！");hideAt=Now.AddSeconds(1.4);}else Hide();break;
            case "专注25分钟":case "休息5分钟":
                quiet=asleep=false;activity=k.StartsWith("专注")?"专注":"休息";deadline=Now.AddMinutes(activity=="专注"?25:5);
                Say(activity=="专注"?"开始专注，我陪你！":"站起来，伸个懒腰吧！");break;
            case "提醒喝水":water=water==DateTime.MinValue?Now.AddMinutes(30):DateTime.MinValue;Say(water==DateTime.MinValue?"已取消喝水提醒":"30 分钟后提醒你喝水。");break;
            case "给我打气":Say("先做最小的一步，我陪你！","舞");break;
            case "安静陪我":quiet=true;Say("好，我就待在这里。");break;
            case "结束陪伴":quiet=false;deadline=DateTime.MinValue;activity="";Say("今天也辛苦啦！");break;
            case "戴皇冠":case "别朵花":case "蝴蝶结":case "摘下饰品":
                hat.Text=k=="戴皇冠"?"👑":k=="别朵花"?"🌸":k=="蝴蝶结"?"🎀":"";
                Current.SetAttributeValue("hat",hat.Text);Save();Say("这样好看吗？");break;
            case "靠边坐":roam=false;Home();Save();Say("我坐在旁边。");break;
            case "自由散步":roam=true;quiet=asleep=false;nextWalk=Now.AddSeconds(1);Save();Say(activity==""?"出发去探险！":"计时结束后出发！");break;
            case "暂停走动":roam=false;Save();Say("好，我不乱跑。");break;
            case "小号":case "中号":case "大号":
                double bottom=Top+Height;SizePet(k=="小号"?108:k=="中号"?152:220);Top=bottom-Height;Clamp();Save();break;
            case "鼠标穿透":Say("双击托盘图标恢复互动");Pass(true);break;
            case "隐藏":tray.ShowBalloonTip(3000,"小云桌宠","双击托盘图标恢复显示",System.Windows.Forms.ToolTipIcon.Info);Hide();break;
            case "退出":Close();break;
            default:
                var custom=Current.Elements("action").FirstOrDefault(x=>(string)x.Attribute("name")==k);
                if(custom!=null){
                    isCustom=true;
                    var words=custom.Value.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
                    k=(string)custom.Attribute("pose")??k;
                    Say(words[rand.Next(words.Length)],new[]{"跳","舞","眨眼"}[(int)custom.Attribute("fx")]);
                }
                break;
        }
        gesture=k;
        if((requested=="追光标"||requested=="扔毛球")&&activity!="")return;
        if(wasSleeping&&(requested=="哄睡"||requested=="盖被子"))return;
        Reward(requested,isCustom);
        if(fromStatus&&requested=="叫醒")RefreshStats();
    }
    void Test(){
        TestFrames();
        if(groups.Values.Sum(s=>s.Split(' ').Length)!=38)throw new Exception("menu");
        foreach(var k in "摸摸头 哄睡 盖被子 叫醒 石头 剪刀 布 抛硬币 专注25分钟 提醒喝水 结束陪伴 跳支舞".Split(' ')){
            Act(k);Tick();if(string.IsNullOrEmpty(speech.Text))throw new Exception(k);
        }
        if(asleep||deadline!=DateTime.MinValue||water==DateTime.MinValue)throw new Exception("state");
        Current.Add(new XElement("action",new XAttribute("name","测试"),new XAttribute("fx",1),"你好"));
        Act("测试");if(effect!="舞"||speech.Text!="你好")throw new Exception("custom");
        Current.Elements("action").Remove();Say("右键找我玩吧！");started=Now.AddSeconds(-1);Tick();scene.Measure(new Size(Width,Height));scene.Arrange(new Rect(0,0,Width,Height));
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Width,(int)Height,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(scene);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var output=System.IO.File.Create("bin/preview.png"))encoder.Save(output);
        if(Decode("bin/preview.png").PixelWidth!=512)throw new Exception("decode");
        foreach(var group in groups.Keys.Concat(new[]{"猜拳","调整大小","换宠物","编辑动作","设置",""}))Menu(group);
        var card=(FrameworkElement)panel.Content;
        card.Measure(new Size(320,800));card.Arrange(new Rect(0,0,320,card.DesiredSize.Height));card.UpdateLayout();
        var snap=new System.Windows.Media.Imaging.RenderTargetBitmap(320,(int)Math.Ceiling(card.ActualHeight),96,96,System.Windows.Media.PixelFormats.Pbgra32);
        snap.Render(card);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(snap));
        using(var output=System.IO.File.Create("bin/menu.png"))png.Save(output);
    }
}
