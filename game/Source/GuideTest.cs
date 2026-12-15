using Godot;
using System;
namespace kf.ember.game;

public partial class Valley
{
    // This route only runs with --capture. It shares the player's input handlers
    // and proximity checks, but cannot read or write the player's journal.
    private bool guideTest;
    private int guideFrame;
    private void VisitDoor(){
        var mouth=Cairn(5);
        SetDoorPose(mouth-mouth.Normalized()*2.75f,MathF.Atan2(-mouth.X,-mouth.Y));
        ObserveNature(.21f);
        RequireProfile(DoorPrompt=="Daal af"&&SiteKnown(5),"entrance "+world);
        Command(Key.E);
        for(int i=0;i<14;i++)CaveStep(.1f);
        RequireProfile(Underground&&actor.GetParent()==hollow&&crossing==0,"enter "+world);
    }
    private void CheckDepths(){
        CheckDrift();CheckShoal();
        location=FloatSite;ObserveNature(.21f);
        RequireProfile(SiteKnown(10),"floating discovery "+world);
        Command(Key.H);SelectChapter(15+world);SelectNote(4);Command(Key.Enter);
        RequireProfile(!journal&&Tracking&&Waypoint==Cairn(5),"guide to door");
        VisitDoor();
        RequireProfile(Tracking&&Waypoint==Below(4),"continue underground");
        calling=0;Command(Key.T);
        RequireProfile(echoRadius==0&&voice.Bus==CaveBus,"call in cavern");
        BelowStep(.04f);
        float front=echoRadius;
        BelowStep(0);
        RequireProfile(front>0&&echoRadius==front,"echo freezes with cave");
        calling=0;
        for(int i=0;i<118;i++){
            BelowStep(.04f);MixCave(.04f,0);
        }
        RequireProfile(drips!=null&&heardDrops==CaveDripCount&&CaveWaterSource.IsFinite(),"underground ambience");
        if(world==2)RequireProfile(heardDrops>0,"melting icicles");
        if(world>=3)RequireProfile(trickle!=null&&trickle.Playing,"flowing water");
        if(world>=3){
            float before=wetFur;
            wetFur=0;
            SetDoorPose(CavePoolCenter,0);
            for(int i=0;i<24;i++){BelowStep(.05f);WorldDetail(.05f);}
            RequireProfile(InCavePool(actor.Position)&&fallContact>.65f&&wetFur>.68f,"waterfall soaks coat");
            float soaked=wetFur;
            SetDoorPose(new(TunnelX(16),16),0);
            BelowStep(.05f);WorldDetail(1);
            RequireProfile(fallContact==0&&!InCavePool(actor.Position)&&wetFur<soaked&&wetFur>.35f,"coat dries gradually");
            wetFur=before;GD.Print($"Ember test: waterfall {world}, wet coat and drying OK.");
        }
        if(world==4)CheckTideFish();
        RequireProfile(deepMusic?.Playing==true&&jewels.Count==4&&skylights.Count==3,"cavern score and lights");
        var guest=denGuests[0];
        var initial=guest.Point;
        location=initial;
        for(int i=0;i<14;i++)BelowStep(.05f);
        RequireProfile(guest.Alert>.82f&&guest.Point.DistanceTo(initial)>.24f,"guest reacts to fox "+world);
        float at=caveSeconds;
        initial=guest.Point;BelowStep(0);
        RequireProfile(guest.Point==initial&&caveSeconds==at,"pause cave effects");
        Command(Key.M);Command(Key.Down);Command(Key.H);
        RequireProfile(Reading&&Chapter==15+world&&Slot==1,"underground chapter");
        Command(Key.M);Command(Key.Down);Command(Key.Enter);
        RequireProfile(!journal&&Tracking&&Waypoint==Below(1),"follow cave map");
        for(int i=1;i<5;i++){
            var exhibit=Below(i);
            location=exhibit.MoveToward(new Vector2(TunnelX(exhibit.Y),exhibit.Y),1.4f);
            UpdatePose(.02f);Camera(.04f);CaveCamera();BelowStep();
            RequireProfile(Known(15+world,i)&&cam.Position.IsFinite(),"underground discovery "+i);
        }
        location=Below(0)-Vector2.Down;
        Command(Key.E);
        for(int i=0;i<14;i++)CaveStep(.1f);
        RequireProfile(deepMusic==null&&mineReply==null,"release cavern score");
        RequireProfile(denGuests.Length==0&&trickle==null&&drips==null,"cave teardown");
        RequireProfile(echoRadius<0&&voice.Bus==SfxBus,"end cavern echo");
        RequireProfile(!Underground&&land.Visible&&actor.GetParent()==land&&crossing==0,"exit "+world);
    }
    private void GuideFrame(){
        void Shot(string name){
            using var image=GetViewport().GetTexture().GetImage();
            RequireProfile(image.SavePng($"{captureDir}/{name}.png")==Error.Ok,name);
        }
        switch(++guideFrame){
            case 5:
                RequireProfile(CommandKey(Key.Z,Key.W,true)==Key.Z&&CommandKey(Key.W,Key.Z,true)==Key.W
                    &&CommandKey(Key.Z,Key.W,false)==Key.W,"AZERTY meditation and movement");
                using(var old=new ConfigFile()){
                    old.SetValue("fox","memories",32767);
                    ReadConfig(old);
                    RequireProfile(NoteCount==0&&Unlocked==0&&memories==32767,"legacy journal");
                }
                Select(0);LeaveDen(true);
                RequireProfile(Known(0,0)&&NoteCount==1,"first fox");
                Command(Key.H);RequireProfile(Reading&&Slot==0&&Chapter==0,"open guide");
                break;
            case 10:
                Shot("fox-guide");
                GamepadButton(JoyButton.DpadRight);GamepadButton(JoyButton.DpadDown);
                RequireProfile(Reading&&IslandPage&&!Known(1,1)&&Slot==1,"controller selection");
                GamepadButton(JoyButton.A);
                RequireProfile(!journal&&Tracking&&Waypoint==Cairn(1),"track a cairn");
                location=Cairn(1)+new Vector2(0,4);angle=yaw=0;
                UpdatePose(0);Camera(1);
                break;
            case 26:
                Shot("cairn");
                location=Cairn(1);ObserveNature(.2f);ObserveNature(.2f);
                RequireProfile(HasMeditation(0)&&NoteCount==2&&!Tracking,"first cairn once");
                Command(Key.H);RequireProfile(Reading&&Chapter==1&&Slot==1,"recent note");
                break;
            case 34:
                Shot("field-guide");Command(Key.O);Adjust(8,1);Command(Key.Escape);
                RequireProfile(Reading&&language==1&&NoteBody==SelectedNote[6],"translation EN");
                break;
            case 40:
                Shot("guide-en");Adjust(8,1);
                RequireProfile(Reading&&language==2&&NoteBody==SelectedNote[7],"translation FR");
                break;
            case 46:
                Shot("guide-fr");Adjust(8,1);Command(Key.M);
                RequireProfile(!Reading&&journal,"guide to map");
                break;
            case 55:
                Shot("island-map");GamepadButton(JoyButton.Y);Command(Key.Right);Command(Key.Enter);
                RequireProfile(!journal&&world==1&&Waypoint==Cairn(0)&&Tracking,"cross-island scent");
                demo=true;location=Cairn(0);ObserveNature(.2f);DiscoverNote("deer");demo=false;
                RequireProfile(NoteCount==2,"demo isolation");
                for(int region=0;region<RegionCount;region++){
                    Enter(region);
                    for(int i=0;i<10;i++){
                        if(i==5)continue;
                        location=Cairn(i);ObserveNature(.21f);
                        RequireProfile(SiteKnown(i),"landmark");
                    }
                    CheckDepths();CheckSoil();CheckFootsteps();
                    foreach(var patch in sites){
                        if(patch.Type==0&&Known(6,region))continue;
                        food=44;location=patch.Center+Vector2.Down*1.1f;
                        RequireProfile(Pick(patch),"ripe patch");
                        act=pickDuration-.25f;LifeStep(.016f);
                        if(patch.Type==0)RequireProfile(!Known(6,region),"wait for bite");
                        act=.12f;LifeStep(.016f);
                        AdvanceTimers(.2f);
                    }
                    RequireProfile(Known(6,region),"local berry");
                }
                for(int i=30;i<42;i++)RequireProfile(learned.Contains(Notes[i]),"fruit "+Notes[i]);
                RequireProfile(Unlocked==5&&memories==32767,"all worlds and original memory bits");
                CheckMeditations();CheckFoxVoice();CheckGreeting();
                Enter(3);Command(Key.X);Command(Key.Z);Command(Key.Z);Command(Key.Z);Command(Key.Z);Command(Key.Z);
                for(int i=0;i<270;i++){tick+=.05f;zenAge+=.05f;UpdatePose(.05f);Camera(.05f);}
                break;
            case 114:
                Shot("drift");Command(Key.X);
                Enter(2);
                var door=Cairn(5);
                SetDoorPose(door-door.Normalized()*5.4f,MathF.Atan2(-door.X,-door.Y));
                break;
            case 128:
                Shot("ice-entry");VisitDoor();
                messageTimer=noteTime=hintTimer=0;
                break;
            case 145:
                Shot("ice-cavern");Command(Key.M);break;
            case 151:
                Shot("below-map");Command(Key.R);break;
            case >=152 and <277:
                int island=(guideFrame-152)/25;
                switch((guideFrame-152)%25){
                    case 0:Enter(island);Command(Key.M);break;
                    case 6:Shot("region-"+island);Command(Key.M);VisitDoor();messageTimer=noteTime=hintTimer=0;break;
                    case 12:
                        Shot("below-"+island);
                        for(int i=0;i<60;i++)BelowStep(.04f);
                        float z=14.5f,x=TunnelX(z);
                        float view=MathF.Atan2(x-CaveWaterSource.X,z-CaveWaterSource.Z);
                        SetDoorPose(new(x,z),view);
                        distance=3.1f;pitch=.21f;
                        Camera(1);CaveCamera();
                        break;
                    case 19:
                        Shot("spring-"+island);
                        if(island>=3){
                            SetDoorPose(CavePoolCenter,0);
                            for(int i=0;i<22;i++){BelowStep(.05f);WorldDetail(.05f);}
                            Camera(1);CaveCamera();
                        }
                        break;
                    case 22:
                        if(island>=3)Shot("soaked-"+island);
                        Command(Key.X);break;
                    case 24:
                        RequireProfile(zen&&cam.Position.IsFinite(),"rest below");
                        Command(Key.X);break;
                }
                break;
            case 277:
                ClearCavern();Enter(0);hintTimer=0;
                weatherClock=21;WeatherStep(2);
                for(int s=0;s<14;s++)WeatherStep(1);
                RequireProfile(puddleWet>.52f,"rain left puddles");
                break;
            case 290:
                Shot("wet-trail");weatherClock=50;WeatherStep(.1f);break;
            case 307:
                RequireProfile(Rain==0&&puddleWet>.46f,"puddles after rain");
                Shot("after-rain");Absorb(0,0,1,140);break;
            case 317:
                Shot("dry-trail");Enter(2);
                Command(Key.M);GamepadButton(JoyButton.DpadUp);
                RequireProfile(row==6,"lake row");
                GamepadButton(JoyButton.A);
                RequireProfile(Tracking&&Waypoint==IceLake,"route to frozen lake");
                Command(Key.M);GamepadButton(JoyButton.RightStick);
                RequireProfile(!journal&&FrozenAt(location),"controller travel to ice");
                hintTimer=0;
                break;
            case 334:
                Shot("frozen-lake");
                RequireProfile(swim<.01f&&FrozenAt(location),"ice supports fox");
                Command(Key.M);Command(Key.Down);GamepadButton(JoyButton.RightStick);
                RequireProfile(!journal&&location.DistanceTo(Spot(1))<7,"quick travel via controller");
                Command(Key.H);SelectChapter(16);SelectNote(3);Command(Key.G);
                RequireProfile(Underground&&!Foundry&&world==1&&location.DistanceTo(Below(3))<3,"quick travel below");
                Command(Key.H);SelectChapter(20);SelectNote(2);Command(Key.Enter);
                RequireProfile(Tracking&&Waypoint==MineEntry,"follow the rails");
                SetDoorPose(MineEntry,0);Command(Key.E);
                for(int i=0;i<14;i++)CaveStep(.1f);
                RequireProfile(Foundry&&Known(20,0)&&Tracking&&Waypoint==Below(2),"enter mine");
                Command(Key.T);RequireProfile(mineEcho>.98f,"call illuminates mine");
                messageTimer=noteTime=0;
                break;
            case 371:
                Shot("foundry");
                for(int i=1;i<=4;i++){
                    Command(Key.H);SelectChapter(20);SelectNote(i);Command(Key.G);
                    RequireProfile(Known(20,i)&&Foundry,"mine discovery "+i);
                }
                Command(Key.M);break;
            case 383:
                RequireProfile(journal&&Foundry&&Known(20,4),"map during fade");
                Shot("mine-map");Command(Key.M);
                SetDoorPose(Below(0),0);Command(Key.E);
                for(int i=0;i<14;i++)CaveStep(.1f);
                RequireProfile(Underground&&!Foundry&&MineDoor,"back to roots");
                Command(Key.M);Command(Key.R);
                RequireProfile(!Underground&&!journal,"back to daylight");
                GD.Print("Ember test: mine, 5 mineral and industrial cards and quick travel OK.");
                GD.Print("Ember test: waterfalls, drops, cave visitors, pause and exit OK.");
                GD.Print("Ember test: 5 cave round trips, 20 underground discoveries, 5 floating sites and cave maps OK.");
                GD.Print("Ember test: 50 landmarks, 12 fruits, controller guide, three languages, demo isolation and cross-island scent OK.");
                Finish();break;
        }
    }
}
