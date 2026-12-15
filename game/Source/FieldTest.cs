using Godot;
using System;
namespace kf.ember.game;

public partial class Valley
{
    private void StartFieldTest(){
        Enter(0);food=24;energy=21;memories=0;reminder=0;angle=0;
        Command(Key.X);
        zenAge=8.93f;
    }
    private void FieldTest(){
        void Check(bool success,string thing){
            if(!success)throw new InvalidOperationException("Field test: "+thing);
        }
        void Shot(string name){
            Check(GetViewport().GetTexture().GetImage().SavePng($"{captureDir}/{name}.png")==Error.Ok,name);
        }
        var tree=sites[2];
        switch(frame){
            case 248:
                Shot("zen");Check(zen&&energy>21&&moth.Visible&&moth.GlobalPosition.DistanceTo(Nose)<.03f,"butterfly");
                zenAge=23;break;
            case 259:Shot("bird");zenAge=32;break;
            case 273:
                Shot("vista");Command(Key.X);Check(!zen&&cam.Attributes==null,"stand");
                location=tree.Center+Vector2.Down*1.27f;
                angle=0;yaw=1.29f;pitch=.12f;distance=zoom=4.28f;focusReady=false;reminder=99;
                Proximity();Command(Key.E);Check(picking==tree,"tree reach");break;
            case 303:Shot("shake");Check(TreeRise>.9f&&!eaten,"shake before bite");break;
            case 330:Shot("fall");Check(!eaten,"fall before bite");break;
            case 336:Shot("bite");break;
            case 363:
                Shot("picked");Check(food>40&&Ripe(tree,tree.Start)==0,"nutrition and harvest");
                worldTime+=80;Check(Ripe(tree,tree.Start)==1,"regrowth");
                location=Spot(2)+Vector2.Down*1.57f;distance=zoom=3.91f;pitch=.04f;
                yaw=1.23f;focusReady=false;Proximity();Command(Key.E);
                break;
            case 382:Shot("pounce");Check(bolt>0&&lift>.55f,"flee");break;
            case 390:Shot("flee");break;
            case 395:
                Shot("mouse");act=0;messageTimer=0;location=new Vector2(6,-2.8f);angle=yaw=0;distance=zoom=4.82f;focusReady=false;
                break;
            case 411:Shot("water");Command(Key.O);Adjust(8,1);Check(language==1,"EN");break;
            case 417:Shot("english");Adjust(8,1);Check(language==2,"FR");break;
            case 424:Shot("french");
                var saved=JournalConfig();language=0;
                ReadConfig(saved);
                Check(Tr("Roepen")=="Appeler"&&language==2,"language persistence");
                Command(Key.Escape);Command(Key.M);break;
            case 433:
                Shot("carte");Command(Key.Down);Command(Key.Enter);Check(pin==1&&!journal,"map");
                Command(Key.Minus);Check(distance>5,"zoom");Command(Key.T);Check(calling>0,"call");break;
            case 448:Shot("route");Adjust(8,1);Check(language==0,"NL");Command(Key.M);break;
            case 458:
                Shot("map");
                MarkFruit(sites[1].Center,Crop(sites[1]));
                Check(pin==5&&Waypoint==sites[1].Center&&!journal,"fruit navigation");
                food=energy=0;float low=Condition;reminder=messageTimer=calling=0;
                LifeStep(.016f);
                Check(whine>0&&low<.7f,"hunger");
                food=energy=100;
                Check(Condition>.99f&&!Pick(sites[1])&&picking==null,"sated");
                fullWait=0;
                GD.Print("Ember test: zen, butterfly, stamina, fruit, regrowth, mouse, languages, navigation, zoom and call OK.");
                break;
        }
    }
}
