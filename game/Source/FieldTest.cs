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
            case 459:
                Enter(0);friends=0;Command(Key.T);
                Check(greetingTime>0,"call roe at trailhead");break;
            case 538:
                Shot("greet");Check(DeerGreeting&&Meeting,"roe approach");break;
            case 558:
                Shot("friends");Check(FriendHere,"journal encounter");break;
            case 570:
                var config=JournalConfig();friends=0;ReadConfig(config);
                Check(FriendHere&&friends==1,"encounter persistence");
                Enter(1);Check(!FriendHere,"independent encounters");break;
            case 581:Shot("autumn");Enter(2);angle=yaw=0;break;
            case 593:
                Check(deer[0].Escape>0,"sprint startles deer");break;
            case 608:Shot("snow-run");Check(nextPrint>2,"pawprints");break;
            case 622:
                yaw=angle+3.06f;pitch=.47f;distance=zoom=4.8f;focusReady=false;break;
            case 633:
                Shot("snow-path");Enter(0);location=new(6,-3.3f);break;
            case 640:
                Check(swim>.4f,"swimming");location=new(6,2);break;
            case 645:
                Check(shake>0&&wet>0,"shake water off");Shot("dry");
                GD.Print("Ember test: roe greeting, memory, flight, tracks and drying OK.");break;
            case 646:
                OpenDen(true);Command(Key.N);Check(Naming,"name editor");
                nameBox.Text="Jules";break;
            case 650:
                Shot("naming");CloseName(true);var journalWithName=JournalConfig();
                names.Clear();ReadConfig(journalWithName);Check(PersonalName=="Jules","custom name saved");
                names.Clear();Command(Key.Enter);Enter(3);angle=0;break;
            case 656:
                Shot("blossom");MarkFruit(Gate(passages[1]),"Duinbaai");Command(Key.F);break;
            case 676:
                Shot("trail");Check(guide.Visible,"glowing scent");
                location=new(-6,-1.7f);angle=yaw=0;weatherClock=24;focusReady=false;sniff=0;break;
            case 685:
                Shot("rain");Check(Rain>.5f&&wetFur>.15f&&rainLayer.Visible,"rain and wet fur");
                Check(System.Array.Exists(shoal,f=>f.Root.Position.Y>0)&&pearls.VisibleInstanceCount>0,"jumping fish and bubbles");
                weatherClock=185;break;
            case 690:
                Shot("moon");Check(Nightfall>.9f,"moonlight");
                Command(Key.R);
                WeatherStep(.4f);Check(Rain>0&&Rain<.1f,"gradual onset");
                WeatherStep(5.1f);Check(forecast==1&&Rain>.9f&&Snow==0&&Shelter>.8f,"rain preset");
                var rainy=JournalConfig();forecast=0;ReadConfig(rainy);
                Check(forecast==1,"saved weather");
                float beforeSwitch=Rain;
                Command(Key.R);Check(Rain==beforeSwitch&&Snow==0,"rain to snow continuity");
                WeatherStep(2.5f);Check(Snow>.2f&&Snow<.8f,"mixed precipitation");
                WeatherStep(2.6f);
                Check(forecast==2&&Snow>.9f,"snow preset");
                Command(Key.R);WeatherStep(5.1f);Check(forecast==3&&Nightfall>.9f&&Rain==0,"night preset");
                Check(Shelter>.1f,"wait for clear skies");
                Command(Key.R);WeatherStep(10);Check(Shelter<.1f&&forecast==4&&Nightfall==0&&Rain==0,"sun preset");
                Command(Key.R);WeatherStep(5.1f);Check(forecast==0,"automatic weather");messageTimer=0;
                var cave=Gate(passages[1]);location=cave-cave.Normalized()*7;
                yaw=angle=System.MathF.Atan2(-cave.X,-cave.Y);pitch=.16f;focusReady=false;break;
            case 696:Shot("gate");location=Gate(passages[1]);break;
            case 718:
                Check(world==4&&location.DistanceTo(Gate(passages[0]))>5,"cave crossing and safe arrival");break;
            case 759:
                Shot("dunes-gate");Enter(4);angle=0;break;
            case 765:Shot("dunes");Command(Key.X);zenAge=15.93f;break;
            case 772:Shot("groom");Check(Wash>.9f,"washing");zenAge=23.21f;break;
            case 780:Shot("blink");Check(BirdLanded,"bird perched");zenAge=44;break;
            case 786:Shot("sky");Check(cam.Position.Y-actor.Position.Y>12,"aerial");zenAge=55;break;
            case 792:Shot("wide");zenAge=61.1f;break;
            case 798:Shot("sleep");Check(Doze>.9f,"rest");Command(Key.X);break;
            case 802:
                Enter(3);Command(Key.X);zenAge=9.6f;break;
            case 810:Shot("spring");zenAge=23.62f;break;
            case 822:
                Shot("springbird");Command(Key.X);
                GD.Print("Ember test: caves, name, scent ribbon, rain, moon, grooming, aerial view and sleep OK.");break;
            case 823:
                Check(DetailLevel==2,"full coat preset");
                GetViewport().Scaling3DScale=.83f;WorldDetail(.016f);
                Check(DetailLevel==1&&!guardHairs[3]!.Visible,"lighter coat");
                GetViewport().Scaling3DScale=.67f;WorldDetail(.016f);
                Check(DetailLevel==0&&!guardHairs[0]!.Visible&&!atmosphere.SsaoEnabled,"reduced geometry");
                Resolution();WorldDetail(.016f);
                Check(guardHairs[0]!.Visible&&atmosphere.SsaoEnabled,"restored coat");
                GD.Print("Ember test: adaptive coat and light quality OK.");break;
            case 824:
                CheckConditionAndGrid();CheckNeeds();
                Enter(0);CheckClimate();
                Enter(0);Command(Key.X);StageRest(Moment.Neighbour,.47f);break;
            case 839:
                Shot("rest-roe");StageRest(Moment.Above,.62f);break;
            case 854:
                Shot("rest-above");Check(cam.Position.Y>actor.Position.Y+5,"live aerial");
                StageRest(Moment.Nap,.46f);break;
            case 869:
                Shot("rest-doze");Check(Doze>.9f,"live nap");
                Command(Key.X);Command(Key.R);WeatherStep(5.2f);
                for(int i=0;i<165;i++){UpdateDeer(.04f);UpdateHares(.04f);}
                Check(deer[0].Cover.Active&&!CanGreet(),"deer shelter");
                Check(System.Array.Exists(hares,h=>h.Cover.Active),"hare shelter");
                Command(Key.X);StageRest(Moment.Drizzle,.45f);break;
            case 884:
                Shot("rest-storm");Command(Key.X);forecast=0;Enter(2);
                Check(Snow>.95f&&Rain>0&&Rain<.3f,"light snow");
                WeatherStep(24);Check(Snow>.95f&&Rain>.69f,"heavy snow");break;
            case 901:
                Shot("heavy-snow");Command(Key.X);StageRest(Moment.Snowflake,.47f);break;
            case 916:
                Shot("rest-flake");
                Check(iceStar!=null&&iceStar.Visible&&iceStar.Position.DistanceTo(Nose)<.095f,"snow crystal landing");
                Command(Key.X);Check(!iceStar!.Visible,"snow crystal cleanup");
                Enter(1);Command(Key.X);StageRest(Moment.Stretch,.38f);break;
            case 931:
                Shot("rest-stretch");Check(Stretch>.9f,"stretch");
                StageRest(Moment.Scent,.38f);break;
            case 946:
                Shot("rest-scent");Check(Scenting>.9f,"wind");
                StartInterlude(Interlude.Gust);elapsedVisit=visitLength*.38f;break;
            case 961:
                Shot("rest-gust");Check(petals?.VisibleInstanceCount>0&&notice>.35f,"passing leaves");
                ResetInterludes();StartInterlude(Interlude.Fireflies);elapsedVisit=visitLength*.39f;
                RestWorld(.04f);Check(glints?.VisibleInstanceCount>0&&spotlight>0,"fireflies");
                ResetInterludes();StageRest(Moment.Chin,.408f);break;
            case 980:
                Shot("rest-chin");Check(Chin>.98f&&Stir>.8f,"sleepy ear and eye");
                Command(Key.X);Check(petals?.VisibleInstanceCount==0&&glints?.VisibleInstanceCount==0,"world cleanup");Enter(0);
                Sit(true,true);
                var opener=take.Kind;
                Check(LiveRest&&opener!=Moment.None,"live opening");
                Check(strings.Playing&&restAccent.Playing&&restAccent.Stream!=null,"harp and strings");
                Command(Key.O);MixAudio(.04f);
                Check(settings&&strings.StreamPaused&&restAccent.StreamPaused,"pause both rest layers");
                Command(Key.Escape);MixAudio(.04f);
                Check(!settings&&!strings.StreamPaused&&!restAccent.StreamPaused,"resume both rest layers");
                cueAge=take.Duration;
                DirectRest(.02f);
                Check(take.Kind!=opener,"live next scene");
                Sit(false);Sit(true,true);
                Check(take.Kind!=opener&&LiveRest,"new opening");
                Sit(false);
                GD.Print("Ember test: gradual fronts, wildlife shelter, light and heavy snow, live rest poses OK.");break;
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
                worldTime+=80;Check(Ripe(tree,tree.Start)==0,"slow regrowth");
                worldTime+=180;Check(Ripe(tree,tree.Start)==1,"regrowth");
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
                Command(Key.F);Check(Tracking&&Waypoint==sites[1].Center,"sniff marked destination");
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

    private void CheckConditionAndGrid(){
        float oldEnergy=energy,oldFood=food,oldSpeed=speed;
        food=energy=100;speed=6.75f;
        for(int i=0;i<550;i++)Metabolism(.04f);
        if(!Tired||food>=90||Hungry)throw new InvalidOperationException("Sprint balance");
        energy=4;food=6;Adjust(10,1);
        Metabolism(.5f);
        if(Tired||!Hungry||energy!=4||food>=6)throw new InvalidOperationException("Independent fatigue");
        Adjust(11,1);
        var config=JournalConfig();hungerOn=staminaOn=true;
        ReadConfig(config);
        float startFood=food;
        Metabolism(9);
        if(hungerOn||staminaOn||Tired||Hungry||Condition!=1||energy!=4||food!=startFood)
            throw new InvalidOperationException("No-needs settings and save");
        Adjust(10,1);Metabolism(1);
        if(!Tired||Hungry||food!=startFood||energy>=4)throw new InvalidOperationException("Independent hunger");
        Adjust(11,1);speed=oldSpeed;food=oldFood;energy=oldEnergy;
        int visits=0,all=0;
        for(int x=-74;x<=74;x+=4)for(int z=-74;z<=74;z+=4){
            var local=groundGrid.Near(x,z);
            var view=cameraGrid.Near(x,z);
            visits+=local.Count;all+=obstacles.Count;
            foreach(var o in obstacles){
                float d=Square(x-o.X)+Square(z-o.Y);
                if(d<Square(o.Z+1.5f)&&!local.Contains(o)||d<Square(o.Z+16.5f)&&!view.Contains(o))
                    throw new InvalidOperationException("Missing collision candidate");
            }
        }
        GD.Print($"Ember test: independent needs, grid coverage, {visits} nearby vs {all} full obstacle checks OK.");
    }
}
