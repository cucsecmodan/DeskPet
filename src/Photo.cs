using System;
using System.IO;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Pet {
    readonly HashSet<string> jobs=new HashSet<string>();
    Image Photo(XElement item){
        string source=(string)item.Attribute("image"),target=source+".pet-v2.png";
        bool cut=(string)item.Attribute("original")!="yes";
        var image=new Image{Stretch=Stretch.Uniform};
        if(cut&&File.Exists(target)){
            try{image.Source=Decode(target);return image;}catch{}
        }
        image.Source=Decode(source);
        if(cut&&jobs.Add(target))Dispatcher.BeginInvoke(new Action(()=>Extract(item,source,target)));
        return image;
    }
    async void Extract(XElement item,string source,string target){
        try{
            if(exiting)return;
            if(Current==item)Say("正在本地抠图…");
            var worker=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"cutout","cutout.exe");
            await Task.Run(()=>{
                using(var p=Process.Start(new ProcessStartInfo(worker,"\""+source+"\" \""+target+"\""){
                    UseShellExecute=false,CreateNoWindow=true
                })){
                    if(!p.WaitForExit(45000)){p.Kill();throw new TimeoutException();}
                    if(p.ExitCode!=0)throw new InvalidDataException();
                }
            });
            var result=Decode(target);
            if(!exiting&&Current==item&&(string)item.Attribute("original")!="yes"){
                ((Image)body.Children[0]).Source=result;FitEyes();Say("抠好啦！装扮里可以恢复原图。","✦");
            }
        }catch{
            if(!exiting&&Current==item&&(string)item.Attribute("original")!="yes"){
                item.SetAttributeValue("original","yes");Save();Say("抠图失败，已保留原图。");
            }
        }finally{jobs.Remove(target);}
    }
    void TogglePhoto(){
        Dismiss();
        Current.SetAttributeValue("lx",null);
        Current.SetAttributeValue("original",(string)Current.Attribute("original")=="yes"?null:"yes");
        try{LoadPet(index);Save();Say((string)Current.Attribute("original")=="yes"?"已恢复原图":"已启用自动抠图");}
        catch{Say("原图片无法读取。");}
    }
}
