using Godot;
using System;
namespace kf.ember.game;

public partial class Valley
{
    // This route only runs with --capture. It shares the player's input handlers
    // and proximity checks, but cannot read or write the player's journal.
    private bool guideTest;
    private int guideFrame;
    private WeakReference<Node3D>? lastChamber;
    private void Revisit(int frame){
        // Alternate both exit paths. Wait several real frames between visits so
        // queued nodes can leave the scene tree before the next descent.
        int visit=frame/12;
        switch(frame%12){
            case 0:
                VisitDoor();
                lastChamber=new(hollow!);
                calling=0;Command(Key.T);
                break;
            case 4:
                RequireProfile(Underground&&echoRadius>0&&trickle is {Playing:true},"echo and water on return");
                if(visit%2==0){
                    SetDoorPose(Below(0),0);Command(Key.E);
                    for(int i=0;i<14;i++)CaveStep(.1f);
                }else{Command(Key.M);Command(Key.R);}
                break;
            case 6 when visit is 0 or 7:
                // In this accelerated test only, compare live resources after
                // the same managed collection at either end of the run.
                GC.Collect();GC.WaitForPendingFinalizers();
                break;
            case 10:
                RequireProfile(!Underground&&!journal&&land.Visible&&actor.GetParent()==land&&cam.Environment==null,
                    "restore daylight and controls");
                RequireProfile(lastChamber!=null&&(!lastChamber.TryGetTarget(out var old)||!GodotObject.IsInstanceValid(old)),
                    "release previous cave");
                GD.Print($"Ember cave return {visit+1}: {GetTree().GetNodeCount()} nodes, {OS.GetStaticMemoryUsage()/1048576} MiB static.");
                break;
        }
    }
    private void VisitDoor(){
        var mouth=Cairn(5);
        SetDoorPose(mouth-mouth.Normalized()*2.75f,MathF.Atan2(-mouth.X,-mouth.Y));
        ObserveNature(.21f);
        RequireProfile(DoorPrompt=="Daal af"&&SiteKnown(5),"entrance "+world);
        Command(Key.E);
        for(int i=0;i<14;i++)CaveStep(.1f);
        RequireProfile(Underground&&actor.GetParent()==hollow&&crossing==0,"enter "+world);
    }
    private void CheckIceShore(){
        var pad=new Vector3(IceLake.X,Height(IceLake.X,IceLake.Y),IceLake.Y);
        RequireProfile(SurfaceAt(pad).Bed==Footing.Ice,"ice steps");
        int slot=nextPrint%TrailLength;
        LeavePrint(pad,0);
        RequireProfile(fadeAt[slot]>tick&&fadeAt[slot]<=tick+8,"frost print");
        // Walk west across the snow lip into open water and back to the ice.
        SetDoorPose(IceLake,MathF.PI*.5f);
        for(int i=1;i<=88;i++){
            location=IceLake+Vector2.Left*(.25f*i);
            UpdatePose(.05f);
        }
        RequireProfile(!FrozenAt(location)&&swim>.9f,"open water beside ice");
        for(int i=87;i>=40;i--){
            location=IceLake+Vector2.Left*(.25f*i);
            UpdatePose(.05f);
        }
        RequireProfile(FrozenAt(location)&&swim<.01f,"back on ice");
        GD.Print("Ember test: ice footsteps, frost prints and swimming at the west bank OK.");
    }
    private void CheckDepths(){
        CheckDrift();CheckShoal();
        location=FloatSite;ObserveNature(.21f);
        RequireProfile(SiteKnown(10),"floating discovery "+world);
        Command(Key.H);SelectChapter(15+world);SelectNote(4);Command(Key.Enter);
        RequireProfile(!journal&&Tracking&&Waypoint==Cairn(5),"guide to door");
        VisitDoor();
        RequireProfile(Tracking&&Waypoint==Below(4),"continue underground");
        // Test a silent approach before calling. A call invites this animal
        // for 5.8–8.7 seconds and can leave it circling or already in cover.
        var guest=denGuests[0];
        var entrance=location;
        var initial=guest.Point;
        RequireProfile(guest.VisitEnd==0&&guest.Alert<.1f,"uninvited cave guest "+world);
        location=initial;
        for(int i=0;i<14;i++)BelowStep(.05f);
        float retreat=guest.Point.DistanceTo(initial);
        RequireProfile(guest.Alert>.82f&&retreat>.24f,$"guest reacts to fox {world}, alert={guest.Alert:F2}, distance={retreat:F2}");
        location=entrance;
        calling=0;Command(Key.T);
        RequireProfile(echoRadius==0&&voice.Bus==CaveBus,"call in cavern");
        BelowStep(.04f);
        float front=echoRadius;
        Command(Key.P);
        RequireProfile(photo,"enter photo in cave");
        BelowStep(photo?0:.04f);
        RequireProfile(front>0&&echoRadius==front,"echo freezes with cave");
        Command(Key.P);
        calling=0;
        for(int i=0;i<118;i++){
            BelowStep(.04f);MixCave(.04f,0);
        }
        if(world==3)RequireProfile(guest.Response>.8f,"butterfly answers a call in Blossom Vale");
        GD.Print($"Ember test: cave {world} {guest.Kind} retreat {retreat:F2} m, response after call {guest.Response:F2}.");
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
        var waterfall=trickle;
        location=Below(0)-Vector2.Down;
        Command(Key.E);
        for(int i=0;i<14;i++)CaveStep(.1f);
        RequireProfile(waterfall==null||!waterfall.Playing,"waterfall stops on exit");
        RequireProfile(deepMusic==null&&mineReply==null,"release cavern score");
        RequireProfile(denGuests.Length==0&&trickle==null&&drips==null,"cave teardown");
        RequireProfile(echoRadius<0&&voice.Bus==SfxBus,"end cavern echo");
        RequireProfile(!Underground&&land.Visible&&actor.GetParent()==land&&crossing==0,"exit "+world);
    }
    private void GuideFrame(){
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
                CheckBreathing();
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
                // A hare can be spotted on the approach. Count the new stone
                // independently from wildlife that was already recorded.
                int beforeStone=NoteCount;
                RequireProfile(!Known(1,1)&&!HasMeditation(0),"approach before stone");
                location=Cairn(1);ObserveNature(.2f);ObserveNature(.2f);
                RequireProfile(Known(1,1)&&HasMeditation(0)&&NoteCount==beforeStone+1&&!Tracking,"first cairn once");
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
                int beforeDemo=NoteCount;
                demo=true;location=Cairn(0);ObserveNature(.2f);DiscoverNote("deer");demo=false;
                RequireProfile(NoteCount==beforeDemo&&!Known(2,0)&&!learned.Contains("deer"),"demo isolation");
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
                        RequireProfile(learned.Contains(patch.FruitKey),"guide after eating "+patch.FruitKey);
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
                    case 6:
                        Shot("region-"+island);
                        for(int i=0;i<5;i++)Command(Key.Down);
                        RequireProfile(row==5,"map to cave");
                        Command(Key.G);
                        for(int i=0;i<8;i++)CaveStep(.1f);
                        RequireProfile(!journal&&!Underground&&DoorPrompt=="Daal af","travel to cave "+island);
                        Command(Key.E);
                        for(int i=0;i<14;i++)CaveStep(.1f);
                        RequireProfile(Underground&&actor.GetParent()==hollow,"descend from map");
                        messageTimer=noteTime=hintTimer=0;
                        break;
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
                CheckIceShore();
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
                Enter(3);break;
            case >=384 and <480:
                Revisit(guideFrame-384);break;
            case 480:
                GD.Print("Ember test: eight crystal cave returns by door and map OK.");
                Enter(0);GamepadButton(JoyButton.Y);GamepadButton(JoyButton.RightShoulder);
                GamepadButton(JoyButton.LeftStick);
                for(int i=0;i<57;i++){zenAge+=.05f;UpdatePose(.05f);Camera(.05f);}
                break;
            case 486:
                Shot("breath-in");usingGamepad=true;language=1;
                for(int i=0;i<59;i++){zenAge+=.05f;UpdatePose(.05f);Camera(.05f);}
                break;
            case 491:
                Shot("breath-out");language=2;GamepadButton(JoyButton.RightStick);break;
            case 497:
                Shot("breath-info");GamepadButton(JoyButton.B);GamepadButton(JoyButton.A);
                break;
            case 500:
                Shot("breath-pause");
                RequireProfile(BreathPaused&&strings.StreamPaused,"pause exercise and rest music");
                GamepadButton(JoyButton.A);GamepadButton(JoyButton.Y);
                language=0;usingGamepad=false;
                CheckPassages();
                break;
            case 508:
                Shot("choir");
                CheckBells();
                break;
            case 520:
                Shot("open-pass");
                CrossAndCheck();
                forecast=2;WeatherStep(20);
                break;
            case 536:
                Shot("snow-crystals");
                Command(Key.X);StageRest(Moment.Snowflake,.47f);break;
            case 550:
                Shot("crystal-on-nose");
                Command(Key.X);
                PrepareRobin();
                break;
            case 560:
                Shot("robin-offer");
                RequireProfile(CallHint=="Vraag het roodborstje de weg","visible optional invitation");
                usingGamepad=true;GamepadButton(JoyButton.B);
                break;
            case 581:
                Shot("robin-guide");
                CheckTrails();
                Enter(0);Command(Key.X);Command(Key.F);Command(Key.H);
                break;
            case >=582 and <=627:
                // Render each translation of each rhythm. Leave two draws
                // between switching tabs and capturing the viewport.
                int n=(guideFrame-582)/3;
                if(n==15){
                    GD.Print("Ember test: fifteen exercise screens in NL, EN and FR OK.");
                    Command(Key.H);Command(Key.X);break;
                }
                if((guideFrame-582)%3==0){
                    language=n/5;usingGamepad=language==1;
                    var center=hud.Size*.5f;
                    ClickHud(center+new Vector2(190*(n%5-2),-170));
                    RequireProfile(BreathInfo&&CurrentBreath==Patterns[n%5],"pick breath by mouse");
                }else if((guideFrame-582)%3==2)Shot($"exercise-{language}-{pattern}");
                break;
            case >=628:
                CityFrame(guideFrame-628);break;
        }
    }

    // Also runs alone with --city-test. Use actual map, controller and
    // guide commands so a shared region number cannot mask a wrong map.
    private int cityBits;
    private void CityFrame(int step){
        switch(step){
            case 0:
                if(choosing)LeaveDen(true);
                if(zen)Sit(false);
                language=0;usingGamepad=false;forecast=4;cityBits=memories;
                Command(Key.M);Command(Key.Key6);
                RequireProfile(City&&world==1&&worldName=="Stadsrand"&&!journal&&sites.Length==37&&secrets.Length==10,"city destination");
                RequireProfile(cam.Far>=470&&atmosphere.FogDepthBegin>=120&&cityWindows!=null,"city horizon and windows");
                RequireProfile(SiteChapter(0)==CityChapter&&SiteChapter(5)==11&&SiteChapter(10)==16&&TotalNotes==115,"city survey");
                break;
            case 4:
                Shot("city-edge");break;
            case 5:case 6:case 7:
                cam.LookAtFromPosition(new Vector3(0,Height(0,13)+2.6f,13),new Vector3(0,36,-168));
                break;
            case 8:
                Shot("city-vista");Camera(1);Command(Key.M);break;
            case 11:
                Shot("city-map");Command(Key.H);
                RequireProfile(Reading&&Chapter==CityChapter&&PageHere,"city atlas opens the right chapter");
                break;
            case 15:
                Shot("city-guide");Command(Key.Enter);
                RequireProfile(Tracking&&Waypoint==Cairn(0)&&!Underground,"city scent");
                for(int i=0;i<5;i++){
                    if(i==4){
                        Command(Key.M);
                        for(int j=0;j<4;j++)Command(Key.Down);
                        RequireProfile(row==4&&AtlasTarget(4)==Cairn(4),"fifth city landmark on map");
                    }else{
                        Command(Key.H);SelectChapter(CityChapter);SelectNote(i);
                    }
                    Command(Key.G);
                    RequireProfile(City&&!Underground&&!journal&&Known(CityChapter,i),"city discovery "+i);
                }
                RequireProfile(CityScore==5&&HasMeditation(1)&&memories==cityBits,"five city discoveries, unchanged memory bits");
                RequireProfile(sites[0].FruitKey=="blackberry"&&sites[29].FruitKey=="apple","city brambles and orchard");
                var cityApple=(HarvestRegion,29,0);
                var oldPear=RipeAt(1,29,0);
                harvests[cityApple]=worldTime+120;
                RequireProfile(Ripe(sites[29],0)==0,"city apple picked");
                using(var file=JournalConfig()){
                    var place=location;
                    Command(Key.M);Command(Key.Key2);
                    RequireProfile(world==1&&!City&&SiteChapter(0)==2&&cam.Far==230,"city return with 2");
                    RequireProfile(sites[29].FruitKey=="pear"&&Ripe(sites[29],0)==oldPear,"copper pear unaffected");
                    ReadConfig(file);EnterSavedMap();
                    RequireProfile(Ripe(sites[29],0)==0,"city apple stays picked");
                    harvests.Remove(cityApple);
                    RequireProfile(City&&location.DistanceTo(place)<.001f&&Known(CityChapter,4),"restore city profile");
                }
                break;
            case 16:
                // Use exactly the player's landing and camera at the lookout.
                Command(Key.M);row=3;Command(Key.G);
                RequireProfile(!journal&&City&&Height(location.X,location.Y)>13&&location.DistanceTo(Cairn(3))<3,"city hill arrival");
                crossing=0;emerging=false;
                messageTimer=noteTime=hintTimer=0;
                break;
            case 21:
                Shot("city-hill");VerifyCitySound();break;
            case 22:
                VisitDoor();Command(Key.M);Command(Key.R);
                RequireProfile(City&&!Underground&&!journal,"root vault returns to city");
                Command(Key.M);ClickHud(hud.Size*.5f+new Vector2(317,249));
                RequireProfile(!City&&world==1&&!journal,"city return button");
                break;
            case 23:
                Command(Key.M);break;
            case 25:
                Shot("atlas-six");Command(Key.M);break;
            case 26:
                Command(Key.H);SelectChapter(CityChapter);SelectNote(3);Command(Key.Enter);
                RequireProfile(City&&!Underground&&Tracking&&Waypoint==Cairn(3),"guide from Koperwoud to city");
                Command(Key.H);SelectChapter(2);SelectNote(3);Command(Key.G);
                RequireProfile(!City&&world==1&&!Underground&&!journal,"guide from city to Koperwoud");
                break;
            case 31:
                Command(Key.M);ClickHud(hud.Size*.5f+new Vector2(475,304));
                RequireProfile(City&&!journal,"city entry button");
                break;
            case 35:
                usingGamepad=true;Command(Key.M);GamepadButton(JoyButton.RightShoulder);
                RequireProfile(!City&&world==0&&!journal&&memories==cityBits,"city to another island");
                break;
            case 39:
                Command(Key.M);GamepadButton(JoyButton.DpadRight);
                RequireProfile(City&&world==1&&!journal,"controller city shortcut");
                usingGamepad=false;
                // Skip only the weather transition. Keep the actual night
                // preset, camera and the player's normal quick-travel path.
                forecast=3;forecastAge=ForecastBlend;lightAt=-1;WeatherStep(0);
                RequireProfile(Nightfall>.99f&&cityLanterns.Count==6&&cityLanterns[0].LightEnergy>3,
                    "night lights in the park");
                CityArrival(3);break;
            case 45:
                Shot("city-hill-night");CityArrival(0);break;
            case 51:
                Shot("city-viaduct-night");CityArrival(2);break;
            case 57:
                Shot("city-tram-night");
                GD.Print("Ember test: city at night, six lanterns, lookout, viaduct and tram OK.");
                GD.Print("Ember test: Stadsrand, five cards, profile, skyline, cave, map, 6, 2 and controller OK.");
                Finish();break;
        }
    }

    private void CityArrival(int index){
        Command(Key.M);row=index;Command(Key.G);
        RequireProfile(City&&!journal&&location.DistanceTo(Cairn(index))<3,"night stop "+index);
        crossing=0;emerging=false;
        messageTimer=noteTime=hintTimer=0;
    }

    private void CheckNarration(){
        int lang=language,level=guideLevel;
        RequireProfile(level==7&&narrator.Bus==GuideBus,"default guide volume and bus");
        for(language=0;language<3;language++){
            for(int i=0;i<Patterns.Length;i++){
                ChangeMeditation(Meditation.Free,true);SelectBreath(i);
                MixGuide(.01f);
                RequireProfile(narrator.Playing&&GuideMoment().Cue==Patterns[i].InVoice&&
                    narrator.Stream is { } inhale&&inhale.GetLength()<CurrentBreath.In,$"inhale cue fits {language}/{i}");
                Command(Key.Space);MixGuide(.01f);
                RequireProfile(narrator.StreamPaused,"pause voice");
                Command(Key.Space);MixGuide(.01f);
                RequireProfile(!narrator.StreamPaused,"resume voice");
                AdvanceBreath(CurrentBreath.In);MixGuide(.01f);
                RequireProfile(narrator.Playing&&GuideMoment().Cue==Patterns[i].OutVoice&&
                    narrator.Stream is { } exhale&&exhale.GetLength()<CurrentBreath.Out,$"exhale cue fits {language}/{i}");
                AdvanceBreath(CurrentBreath.Out);MixGuide(.01f);
                RequireProfile(GuideMoment().Cue=="in","short reminder");
                AdvanceBreath(CurrentBreath.Period);MixGuide(.01f);
                RequireProfile(GuideMoment().Cue==null,"leave quiet cycles");
            }
            foreach(var lens in new[]{Meditation.Forest,Meditation.Dream,Meditation.Petal,Meditation.Flight}){
                ChangeMeditation(lens);MixGuide(1);
                RequireProfile(!narrator.Playing,"settle quietly");
                MixGuide(1);var first=narrator.Stream;
                RequireProfile(narrator.Playing&&lastCue==0,"opening meditation cue");
                MixGuide(22);
                RequireProfile(narrator.Playing&&lastCue==1&&narrator.Stream!=first,"second meditation cue");
            }
        }
        language=lang;ChangeMeditation(Meditation.Free,true);SelectBreath(0);
        guideLevel=0;MixGuide(.01f);
        RequireProfile(!narrator.Playing,"optional silence");
        guideLevel=level;SetBreathing(true);MixGuide(.01f);
        language=(lang+1)%3;MixGuide(.01f);
        RequireProfile(!narrator.Playing,"no stale language");
        language=lang;SetBreathing(true);
        GD.Print("Ember test: meditation voice, phase fit, silence, pause and three languages OK.");
    }

    private void CheckBreathing(){
        RequireProfile(Unlocked==0,"fresh breathing profile");
        GamepadButton(JoyButton.Y);GamepadButton(JoyButton.RightShoulder);
        RequireProfile(zen&&GuidedBreath&&MeditationIndex==0&&Unlocked==0,"direct breathing before discovery");
        CheckNarration();
        // An orbit towards the apple tree at the starting point used to
        // cross the crown even when it cleared the trunk by two metres.
        bool checkedCrown=false;
        foreach(var site in sites){
            if(!site.Tree||site.Plant==null||location.DistanceTo(site.Center)>7)continue;
            var dir=XZ((site.Center-location).Normalized());
            float reach=BreathCameraRadius(actor.Position,dir,5.25f);
            RequireProfile(reach<location.DistanceTo(site.Center)-1.9f,"camera clears orchard");
            checkedCrown=true;
        }
        RequireProfile(checkedCrown,"fruit tree beside first seat");
        foreach(var b in Patterns){
            RequireProfile(CurrentBreath==b&&Inhaling,"start rhythm");
            AdvanceBreath(b.In);RequireProfile(!Inhaling&&Expansion==1,"end inhale");
            GamepadButton(JoyButton.RightStick);
            AdvanceBreath(1);RequireProfile(BreathInfo&&PhaseTime==0,"pause to read");
            GamepadButton(JoyButton.B);AdvanceBreath(b.Out);
            RequireProfile(Inhaling&&Expansion==0&&!BreathInfo,"no hold");
            GamepadButton(JoyButton.LeftShoulder);
        }
        AdvanceBreath(6.5f);
        float wave=Expansion;
        GamepadButton(JoyButton.LeftStick);
        RequireProfile(SecondsLeft==60&&ExerciseProgress==0&&wave==Expansion&&!Inhaling,"start timer mid-exhale");
        GamepadButton(JoyButton.A);AdvanceBreath(13);
        RequireProfile(zen&&BreathPaused&&SecondsLeft==60&&wave==Expansion,"pause freezes phase");
        GamepadButton(JoyButton.RightStick);GamepadButton(JoyButton.DpadLeft);
        RequireProfile(CurrentBreath==Patterns[^1]&&BreathInfo,"previous rhythm wraps");
        GamepadButton(JoyButton.DpadRight);Command(Key.Right);Command(Key.Left);
        RequireProfile(CurrentBreath==Patterns[0],"controller and keyboard selection");
        GamepadButton(JoyButton.B);AdvanceBreath(10);
        RequireProfile(BreathPaused&&!BreathInfo&&SecondsLeft==60&&PhaseTime==0,"help keeps pause");
        Command(Key.Space);AdvanceBreath(11);Command(Key.E);
        RequireProfile(!BreathPaused&&SecondsLeft==49&&CurrentBreath==Patterns[1],"changing rhythm keeps timer");
        AdvanceBreath(48);
        RequireProfile(GuidedBreath&&ExerciseMinutes==1&&SecondsLeft==1,"one minute");
        AdvanceBreath(1);RequireProfile(!GuidedBreath&&zen&&BreathFinished,"finish seated");
        MixGuide(.01f);
        RequireProfile(narrator.Playing&&GuideMoment().Cue=="done","soft close");
        Command(Key.F);AdvanceBreath(3);Command(Key.C);AdvanceBreath(299);
        RequireProfile(GuidedBreath&&ExerciseMinutes==5&&SecondsLeft==1&&!BreathFinished,"five minutes");
        AdvanceBreath(1);Command(Key.X);
        RequireProfile(!narrator.Playing,"stand stops narration");
        RequireProfile(!zen&&!GuidedBreath&&!BreathInfo&&ExerciseMinutes==0,"reset breathing");
        Command(Key.X);Command(Key.F);Command(Key.C);Command(Key.C);Command(Key.C);
        AdvanceBreath(360);RequireProfile(GuidedBreath&&ExerciseMinutes==0,"untimed after timer");
        Command(Key.Space);Command(Key.H);GamepadButton(JoyButton.Y);
        RequireProfile(!zen&&!PauseGuidance&&!GuidedBreath,"stand from paused help");
        padMove=Vector2.One;usingGamepad=triggerHeld=running=padSprint=true;
        ReleasePad();
        RequireProfile(!running&&!triggerHeld&&!padSprint&&padMove==Vector2.Zero,"release controller");
        usingGamepad=false;
        GD.Print("Ember test: direct breathing, five patterns, timer, pause, release controller OK.");
        GD.Print("Ember test: full timers, pause, resume and exercise selection OK.");
    }
    private void WalkPassage(){
        // Walk towards the point just ahead on the actual gold ribbon.
        // Use the ordinary movement and collision code, including the stones.
        const float dt=.05f;
        Vector2 end=Passage;
        if(pin!=5||Waypoint!=end)TrackBelow(5);
        RequireProfile(Tracking&&Waypoint==end,"passage marked for walk");
        for(int i=0;i<650;i++){
            var delta=end-location;
            if(delta.Length()<2.4f)break;
            if(!Tracking)Command(Key.F);
            RequireProfile(Tracking&&Waypoint==end,"renew passage scent "+world);
            var next=ScentPoint(end,delta.Normalized().Orthogonal(),1.4f/delta.Length());
            tick+=dt;AdvanceTimers(dt);
            yaw=MathF.Atan2(location.X-next.X,location.Y-next.Y);orbit=1;
            MoveInput(dt,key=>key==Key.Up);
            RequireProfile(Height(location.X,location.Y)>.05f,"dry walk to passage "+world);
        }
        for(int i=0;i<4;i++)MoveInput(dt,_=>false);
        RequireProfile(location.DistanceTo(end)<2.7f,$"walk to passage {world} at {location} towards {end}");
        RequireProfile(EchoChamber&&!SongComplete?InChoir:DoorPrompt==PassageName,"destination reached on foot");
    }
    private void CrossAndCheck(){
        int next=otherIsland,bits=memories,notesBefore=NoteCount;
        var sound=deepMusic;
        if(!AtPassage)WalkPassage();
        RequireProfile(AtPassage&&DoorPrompt.Contains(Tr(Regions[next])),"marked passage");
        GamepadButton(JoyButton.X);
        for(int i=0;i<14;i++)CaveStep(.1f);
        RequireProfile(world==next&&!Underground&&land.Visible&&Height(location.X,location.Y)>.05f&&
            !Tracking&&memories==bits&&NoteCount==notesBefore&&passageView==null&&passageSun==null&&
            wonderMaterial==null&&deepMusic==null&&sound is {Playing:false}&&drips==null&&trickle==null&&
            cam.Environment==null&&actor.GetParent()==land&&voice.Bus==SfxBus,"dry crossing "+next);
    }
    private void CheckPassages(){
        foreach(int island in new[]{0,2,4,1,3}){
            Enter(island);VisitDoor();
            CheckVariants();
            Command(Key.M);GamepadButton(JoyButton.DpadUp);
            RequireProfile(row==5,"sixth destination");
            Command(Key.H);RequireProfile(Slot==0,"no sixth card");Command(Key.M);
            Command(Key.Up);GamepadButton(JoyButton.A);
            RequireProfile(Tracking&&Waypoint==Passage,"scent to passage");
            WalkPassage();
            Command(Key.M);Command(Key.Up);GamepadButton(JoyButton.RightStick);
            for(int i=0;i<9;i++)CaveStep(.1f);
            RequireProfile(island==3?InChoir:AtPassage,"quick travel to same passage");
            if(island==3)break;
            if(island==1){
                Command(Key.E);for(int i=0;i<14;i++)CaveStep(.1f);
                RequireProfile(Foundry,"mine via passage");
            }
            CrossAndCheck();
        }
        RequireProfile(InChoir&&!SongComplete,"walk down to bells");
        GD.Print("Ember test: follow scent on foot and quick travel to five passages OK.");
        GD.Print("Ember test: 640 cave plans, six map rows, five routes and dry island arrivals OK.");
    }
    private void CheckVariants(){
        // Sample the exact walkable envelope, without spawning 640 meshes.
        int original=caveSeed;
        var plans=new System.Collections.Generic.HashSet<Vector2>();
        for(int variant=0;variant<128;variant++){
            PlanChamber(variant*13037+world);
            plans.Add(Below(3));
            for(int j=0;j<=144;j++){
                float z=21-j*(CaveDepth+19)/144f;
                float x=TunnelX(z);
                RequireProfile(TunnelRadius(z)>2.6f&&Roof(z)>CavernFloor(x,z)+2.1f&&
                    Confine(new(x,z),1.42f)==new Vector2(x,z),"clear centreline");
            }
            for(int i=1;i<=5;i++){
                var p=Below(i);
                RequireProfile(Confine(p,1.42f)==p&&CavernFloor(p.X,p.Y)>.05f,"dry find");
            }
            if(EchoChamber)foreach(var p in bellSites)
                RequireProfile(Confine(p,1.42f)==p&&MathF.Abs(p.X-TunnelX(p.Y))<TunnelRadius(p.Y)-2,"reachable bell");
        }
        RequireProfile(plans.Count==128,"varied bank positions");
        PlanChamber(original);
    }
    private void CheckBells(){
        void Play(int i){
            location=bellSites[i]+Vector2.Down*1.35f;GamepadButton(JoyButton.X);
        }
        GamepadButton(JoyButton.B);
        RequireProfile(Tracking&&Waypoint==bellSites[motif[0]],"visible bell hint");
        Play(motif[0]);Play((motif[1]+1)%3);
        RequireProfile(played==1&&Waypoint==bellSites[motif[1]],"wrong note preserves progress");
        for(int j=1;j<4;j++)Play(motif[j]);
        RequireProfile(SongComplete&&Tracking&&Waypoint==FarGate,"song opens door");
        for(int i=0;i<70;i++)BelowStep(.05f);
        RequireProfile(echoStep<0&&lastBell==motif[3]&&openingLight==1,"mountain answers");
        Play(0);Play(1);Play(1);Play(2);Play(0);
        RequireProfile(recorded==4&&Tracking&&Waypoint==FarGate&&SongComplete,"improvise without losing exit");
        calling=0;GamepadButton(JoyButton.B);
        float delay=echoDelay;
        Command(Key.P);BelowStep(0);MixCave(.04f,0);
        RequireProfile(photo&&echoStep==0&&echoDelay==delay&&bellVoices[0]!.StreamPaused,"pause answer");
        Command(Key.P);MixCave(.04f,-80);
        RequireProfile(!bellVoices[0]!.StreamPaused&&bellVoices[0]!.VolumeDb<=-80,"mute notes");
        int[] expected=[1,1,2,0];
        for(int j=0;j<4;j++){
            for(int k=0;k<16&&echoStep==j;k++)BelowStep(.05f);
            RequireProfile(HighlightedNote==j&&lastBell==expected[j]&&bellFlash>0&&bellVoices[lastBell]!.Playing,"echo note "+j);
        }
        Play(2);
        RequireProfile(echoStep<0&&BellNote(0)==1&&BellNote(3)==2,"interrupt answer");
        SetDoorPose(new(TunnelX(-33),-26),0);
        Command(Key.T);
        for(int i=0;i<14;i++)BelowStep(.05f);
        RequireProfile(HighlightedNote==0&&lastBell==1,"repeat with keyboard");
        GD.Print("Ember test: puzzle, retry, hint, gate, four-note echo, interruption, pause and mute OK.");
    }
    private void PrepareRobin(){
        Enter(3);VisitDoor();
        RequireProfile(recorded==0&&echoStep<0&&!SongComplete&&lastBell<0,"fresh chamber after crossing");
        Command(Key.M);Command(Key.R);
        foreach(var bell in bellVoices)RequireProfile(bell==null,"release bell voice");
        Enter(0);forecast=4;WeatherStep(20);Shelter=0;
        learned.Clear();memories=0;
        // Keep the opening deer greeting. Invite the robin in a clearing
        // where no other resident or memory can answer the same call.
        Proximity();UpdateDeer(0);
        RequireProfile(CallHint=="Begroet het ree","deer at starting point");
        bool clear=false;
        for(int x=6;x<38&&!clear;x+=2){
            var p=new Vector2(x,14);
            if(!FreeMeadow(p,1.5f)||Height(p.X,p.Y)<.5f||p.DistanceTo(Spot(2))<5||
                Array.Exists(deer,d=>d.Point.DistanceTo(p)<9)||Array.Exists(hares,h=>h.Point.DistanceTo(p)<11)||
                Array.Exists(shoal,f=>f.Point.DistanceTo(p)<9))continue;
            SetDoorPose(p,0);Proximity();
            clear=nearest<0&&nearPlant==null;
        }
        RequireProfile(clear,"quiet clearing");
        int site=NearestFieldSite();
        var goal=Cairn(site);
        angle=yaw=MathF.Atan2(location.X-goal.X,location.Y-goal.Y);
        UpdatePose(0);Camera(1);
        greetingNumber=2;Command(Key.T);
        for(int j=0;j<72;j++){AdvanceTimers(.05f);UpdateSongbird(.05f);}
        RequireProfile(CanAskRobin,"robin visits after a call");
        Mark(0);RequireProfile(!CanAskRobin,"respect a map pin");Mark(0);
        Command(Key.F);RequireProfile(Tracking&&pin<0&&!CanAskRobin,"memories first");
        sniff=0;
    }
    private void CheckTrails(){
        int site=NearestFieldSite();
        var goal=Cairn(site);
        RequireProfile(visit==Visit.Leading&&Tracking&&Waypoint==goal&&!SiteKnown(site),"follow invitation");
        location+=Vector2.Left*5;
        for(int i=0;i<260;i++){AdvanceTimers(.05f);UpdateSongbird(.05f);}
        RequireProfile(!Tracking&&pin==5&&visit==Visit.Leading&&!SiteKnown(site)&&
            new Vector2(bird.Position.X,bird.Position.Z).DistanceTo(location)<7,"robin waits through detour");
        Command(Key.F);RequireProfile(Tracking&&Waypoint==goal,"renew trail");
        Shelter=1;UpdateSongbird(.05f);
        RequireProfile(visit==Visit.Departing&&Waypoint==goal,"shelter preserves trail");
        Shelter=0;location=goal;ObserveNature(.22f);
        RequireProfile(SiteKnown(site)&&pin<0,"actual discovery clears pin");
        memories=AllMemories;
        GamepadButton(JoyButton.RightShoulder);
        RequireProfile(Tracking&&pin==5&&Waypoint!=goal&&Waypoint==Cairn(NearestFieldSite()),"fresh trail after arrival");
        FollowCairn(NearestFieldSite());
        RequireProfile(pin<0,"same marker toggles off");
        SetDoorPose(new(0,13),0);
        LeadToNote(NearestFieldSite());
        var next=Waypoint;
        Command(Key.X);UpdateSongbird(.05f);
        RequireProfile(zen&&visit!=Visit.Leading&&pin==5&&Waypoint==next,"rest keeps the destination");
        Command(Key.X);
        FollowCairn(NearestFieldSite());
        LeadToNote(NearestFieldSite());
        Mark(2);UpdateSongbird(.05f);
        RequireProfile(visit!=Visit.Leading&&pin==2&&Waypoint==Spot(2),"follow new choice");
        Enter(1);
        for(int i=0;i<=10;i++)learned.Add(Notes[SiteChapter(i)*5+i%5]);
        Command(Key.F);
        RequireProfile(Tracking&&Waypoint==Cairn(5)&&chamberGoal==1&&!toMine,"surface to roots");
        VisitDoor();RequireProfile(Tracking&&Waypoint==Below(1),"continue through cave entrance");
        Command(Key.M);Command(Key.R);
        for(int i=1;i<=4;i++)learned.Add(Notes[16*5+i]);
        learned.Add(Notes[20*5]);
        Command(Key.F);VisitDoor();
        RequireProfile(Tracking&&Waypoint==MineEntry&&chamberGoal==1&&toMine,"roots to mine");
        location=MineEntry;Command(Key.E);
        for(int i=0;i<14;i++)CaveStep(.1f);
        RequireProfile(Foundry&&Tracking&&Waypoint==Below(1),"continue through mine door");
        Command(Key.M);Command(Key.R);
        for(int i=1;i<=4;i++)learned.Add(Notes[20*5+i]);
        Command(Key.F);RequireProfile(!Tracking&&pin<0,"no remaining field sites");
        GD.Print("Ember test: invitation, detour, weather, arrival and two-door scent OK.");
    }
}
