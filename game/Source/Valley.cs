using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley : Node3D
{
    internal Camera3D cam = null!;
    private float yaw, pitch=.09f, distance=5.24f, angle=-.95f, stride, lift, vy, sniff, act, rest, speed, idle, orbit;
    private Vector2 location=new(0,13),vel;
    internal float tick, messageTimer, hintTimer=12;
    internal int memories, nearest=-1, target=-1, action=-1;
    internal bool journal, photo, muted, capturing;
    internal string message="", line="";
    private int frame=-180;
    private string? captureDir;
    private static float Smooth(float a,float b,float f)=>a+(b-a)*Mathf.Clamp(f,0,1);
    private static bool Down(Key key)=>Input.IsPhysicalKeyPressed(key)||key==Key.Shift&&Input.IsKeyPressed(key);
    internal int Score(int id)=>System.Numerics.BitOperations.PopCount((uint)(memories>>(id*5))&31);
    internal bool Done(int i)=>(memories&(1<<(5*world+i)))!=0;
    internal Vector2 Pos=>location;
    internal float Facing=>yaw;
    internal bool Tracking=>sniff>0 && (target!=-1||pin==5);
    internal bool Sleeping=>rest>0;
    internal float DistanceTo(int i)=>location.DistanceTo(new Vector2(places[i].X,places[i].Z));
    public override void _Ready(){
        GetTree().AutoAcceptQuit=false;
        if(OS.HasFeature("macos")&&FileAccess.FileExists("res://Ember.icns"))
            DisplayServer.SetNativeIcon(ProjectSettings.GlobalizePath("res://Ember.icns"));
        else{
            using var icon=Image.LoadFromFile("res://Data/Ember.png");
            DisplayServer.SetIcon(icon);
        }
        var args=OS.GetCmdlineUserArgs();
        capturing=args.Length>=2&&args[0]=="--capture";
        if(capturing){
            captureDir=args[1];
            guideTest=args.Length>2&&args[2] is "--guide-test" or "--city-test";
            if(guideTest&&args[2]=="--city-test")guideFrame=627;
            visualTest=args.Length>2&&args[2]=="--visual";
            encounterTest=args.Length>2&&args[2]=="--encounter-test";
            landscapeTest=args.Length>2&&args[2]=="--landscape-test";
            walkTest=args.Length>2&&args[2]=="--walk-test";
            travelTest=args.Length>2&&args[2]=="--travel-test";
            if(walkTest){
                measureFirst=Array.IndexOf(args,"--measure")>=0;
                copperOnly=Array.IndexOf(args,"--copper")>=0;
                musicLevel=ambientLevel=2;
            }
            if(args.Length>2&&args[2]=="--benchmark-only"){
                frame=TestEnd-1;
                if(Array.IndexOf(args,"--supersample")>=0)quality=SuperQuality;
            }
            if(args.Length>2&&args[2] is "--write-profile" or "--read-profile"){
                profileTest=args[2];
                if(profileTest=="--read-profile"){
                    using var saved=new ConfigFile();
                    if(saved.Load(TestProfile)!=Error.Ok){GD.PushError("Missing test journal.");GetTree().Quit(1);return;}
                    ReadConfig(saved);
                }
            }
            visitsReel=args.Length>2&&args[2]=="--visits-reel";
            restReel=visitsReel||args.Length>2&&args[2]=="--rest-reel";
            reel=restReel||args.Length>2&&args[2]=="--reel";
        }
        if(!capturing)ReadSave();
        SetupGamepad();
        Resolution();
        cam=new Camera3D{Fov=54,Near=.045f,Far=230,Current=true};
        AddChild(cam);
        EnterSavedMap();
        fox=Math.Max(0,Array.FindIndex(foxes,p=>p.Id==chosenId));
        SetupUi();
        OpenDen(false);
        introTest=capturing&&Array.IndexOf(args,"--intro-test")>=0;
        if(!capturing||introTest)StartIntro();
        if(reel)StartReel();
    }
    // Stadsrand is a separate map in region 1. Its memory bits, weather,
    // wildlife and music stay in the original five-region namespace.
    internal bool City{get;private set;}
    private Vector2 savedCityPosition;
    private void EnterSavedMap(){
        Enter(world,City);
        if(City)RestoreCityPosition(savedCityPosition);
    }
    private void RestoreCityPosition(Vector2 point){
        if(!point.IsFinite()||point.Length()>Boundary(Atan2(point.Y,point.X))||Height(point.X,point.Y)<-.44f)return;
        foreach(var p in groundGrid.Near(point.X,point.Y))
            if(point.DistanceSquaredTo(new(p.X,p.Y))<Square(p.Z))return;
        SetDoorPose(point,0);
    }
    private void Enter(int id,bool city=false){
        ClearGreeting();ClearCavern();
        arrival=crossing=0;doorway=-1;
        if(id!=world||City!=city){
            autoScale.NewRegion();
            frames=0;measured=0;
        }
        City=id==1&&city;
        cam.Far=City?510:230;
        LoadLand(id);
        location=new(0,13);vel=Vector2.Zero;
        angle=-.95f;pitch=City?-.095f:.09f;yaw=0;distance=5.24f;
        orbit=lift=vy=stride=sniff=rest=act=speed=idle=messageTimer=0;
        nearest=target=action=-1;
        journal=photo=guideOpen=false;noteTime=0;hintTimer=12;cam.Attributes=null;
        ResetMotion();ResetLife();
        UpdatePose(0);Camera(1);
        SetupEffects();BuildEntrance();UpdateHarvest();
        if(!Intro)Music();
    }
    private string? chosenId;
    private void ReadSave(){
        var file=new ConfigFile();
        if(file.Load("user://journal.cfg")!=Error.Ok)return;
        ReadConfig(file);
    }
    private void ReadConfig(ConfigFile file){
        if(file.HasSection("names"))foreach(string id in file.GetSectionKeys("names"))names[id]=file.GetValue("names",id,"").AsString();
        friends=file.GetValue("fox","friends",0).AsInt32()&31;
        memories=file.GetValue("fox","memories",0).AsInt32()&AllMemories;
        world=Math.Clamp(file.GetValue("fox","world",0).AsInt32(),0,RegionCount-1);
        City=world==1&&file.GetValue("fox","city",false).AsBool();
        savedCityPosition=file.GetValue("fox","city_position",new Vector2(0,13)).AsVector2();
        muted=file.GetValue("fox","muted",false).AsBool();
        int Level(string key,int fallback,int low,int high)=>Math.Clamp(file.GetValue("settings",key,fallback).AsInt32(),low,high);
        ReadRest(file);ReadGuide(file);
        forecast=Level("weather",0,0,Forecasts.Length-1);
        language=Level("language",0,0,2);
        ReadNeeds(file);
        chosenId=file.GetValue("fox","id","red").AsString();
        wasd=file.GetValue("settings","wasd",false).AsBool();
        toggleRun=file.GetValue("settings","toggleRun",false).AsBool();
        musicLevel=Level("music",8,0,10);ambientLevel=Level("ambient",8,0,10);
        guideLevel=Level("meditationVoice",7,0,10);
        sensitivity=Level("sensitivity",5,1,10);quality=Level("quality",AutoQuality,0,SuperQuality);
        if(file.GetValue("settings","fullscreen",false).AsBool())FullscreenMode(true);
    }
    private void Save(){
        if(Intro||capturing&&profileTest!="--write-profile")return;
        using var file=JournalConfig();
        var result=file.Save(capturing?TestProfile:"user://journal.cfg");
        if(capturing)RequireProfile(result==Error.Ok,"write isolated journal");
    }
    private ConfigFile JournalConfig(){
        var file=new ConfigFile();file.SetValue("fox","memories",demo?beforeDemo.Memories:memories);
        file.SetValue("fox","world",demo?beforeDemo.World:world);file.SetValue("fox","muted",muted);
        bool city=demo?beforeDemo.City:City;
        file.SetValue("fox","city",city);
        if(city)file.SetValue("fox","city_position",demo?beforeDemo.Place:Underground?Cairn(5):location);
        file.SetValue("fox","id",foxes[fox].Id);
        file.SetValue("fox","friends",friends);
        SaveRest(file);SaveGuide(file);
        foreach(var entry in names)file.SetValue("names",entry.Key,entry.Value);
        file.SetValue("settings","language",language);
        file.SetValue("settings","weather",forecast);
        WriteNeeds(file);
        file.SetValue("settings","wasd",wasd);file.SetValue("settings","toggleRun",toggleRun);
        file.SetValue("settings","music",musicLevel);file.SetValue("settings","ambient",ambientLevel);
        file.SetValue("settings","meditationVoice",guideLevel);
        file.SetValue("settings","quality",quality);file.SetValue("settings","sensitivity",sensitivity);
        file.SetValue("settings","fullscreen",Fullscreen);
        return file;
    }
    private void Say(string title,string subtitle,float secs=4){
        message=title;line=subtitle;messageTimer=secs;
    }
    private void Sniff(){
        if(rest>0||act>0)return;
        if(Underground){SniffBelow();return;}
        if(pin>=0){sniff=8;messageTimer=0;Chime(0);return;}
        target=-1;
        for(int i=0;i<5;i++)
            if(!Done(i)&&(target<0||DistanceTo(i)<DistanceTo(target)))target=i;
        sniff=8;
        if(target<0){
            if(!FollowMissingNote())Say("Alle sporen gevonden","Open je dagboek met M om verder te reizen.");
        }
        else {messageTimer=0;Chime(0);}
    }
    private void Interact(){
        if(act>0||lift>0||vy!=0||coil>0||rest>0)return;
        if(Underground&&PlayBell())return;
        if(!demo&&DoorPrompt!=""){threshold=true;vel=Vector2.Zero;Chime(2);return;}
        if(Underground){SniffBelow();return;}
        if(!demo&&nearPlant!=null&&nearest<0){Pick(nearPlant);return;}
        if(nearest<0){Talk(false);return;}
        action=nearest;sniff=0;act=1.6f;
        if(action==0&&!Pick(sites[0]))return;
        if(action==pin)pin=-1;
        angle=Atan2(location.X-places[action].X,location.Y-places[action].Z);
        if(action==2){pounceStart=location;BeginLeap(true);Flee();if(world==0)DiscoverNote("mouse",false);}
        if(action==1){Foley("splash");Droplets(places[1]);}
        if(action==3)Scatter(places[3]);
        if(action==4){rest=5;act=4;}
        bool fresh=!Done(action);memories|=1<<(world*5+action);
        if(!demo)Save();
        Chime(action+1);
        PulsePad(.22f,.16f,.18f);
        if(demo)Say(entries[action][0],entries[action][2],action==4?5:3.38f);
        else if(fresh&&memories==AllMemories)Say("Thuis in vijf werelden","Je hebt alle vijfentwintig herinneringen verzameld.",7);
        else if(fresh&&Score(world)==5)Say(Regions[world]+" verkend","Ruik opnieuw om verder te zoeken.",6);
        else Say(entries[action][0],entries[action][2],4.6f);
    }
    internal void Command(Key key){
        if(choosing&&!settings&&!report&&key==Key.N){EditName();GetViewport().SetInputAsHandled();return;}
        if(doorway>=0||threshold)return;
        if(BreathInfo&&!settings){
            if(key is Key.H or Key.Escape or Key.Enter)BreathInfo=false;
            else if(key==Key.U&&!capturing)OS.ShellOpen(CurrentBreath.Url);
            else if(key is Key.E or Key.Right)SelectBreath(pattern+1);
            else if(key==Key.Left)SelectBreath(pattern-1);
            else if(key is Key.Space or Key.X)Sit(false);
            return;
        }
        if(AboutKey(key)||OverlayKey(key))return;
        if(!zen&&!photo&&(Reading||key==Key.H)){GuideKey(key);return;}
        if(!journal&&key==Key.R&&!Underground){ChangeForecast(1);Save();return;}
        if(zen){
            if(BreathCommand(key))return;
            if(key is Key.X or Key.Escape or Key.Space){Sit(false);return;}
            if(key==Key.Z){CycleMeditation();return;}
            if(key==Key.T){Talk();return;}
            if(key is Key.M or Key.Tab)Sit(false);else return;
        }
        if(key is Key.Equal or Key.Plus or Key.KpAdd or Key.Minus or Key.KpSubtract && !journal){
            ZoomBy(key is Key.Minus or Key.KpSubtract?.65f:-.65f);return;
        }
        if(key is Key.M or Key.Escape or Key.Tab){
            if(photo)photo=false;
            else {journal=!journal;if(journal)OpenAtlas();}
            return;
        }
        if(journal){
            if(key is Key.Key1 or Key.Key2 or Key.Key3 or Key.Key4 or Key.Key5){Enter((int)key-(int)Key.Key1);Save();}
            if(key==Key.Key6){Enter(1,true);Save();}
            if(key==Key.R){if(Underground){journal=false;ReturnOutside();}else Enter(world,City);Save();}
            if(key==Key.Up)row=(row+AtlasRows-1)%AtlasRows;
            if(key==Key.Down)row=(row+1)%AtlasRows;
            if(key==Key.G){QuickTravel();return;}
            if(key==Key.Enter){if(Underground)TrackBelow(row);else Mark(row);}
            return;
        }
        if(key==Key.P){photo=!photo;return;}
        if(photo){if(key==Key.Enter)TakePhoto();return;}
        if(key==Key.F)Sniff();
        if(key==Key.E)Interact();
        if(key==Key.T)Talk();
        if(key==Key.X&&act<=0&&lift==0&&vy==0&&coil==0&&rest<=0)Sit(true);
        if(key==Key.Space)BeginLeap();
    }
    // On AZERTY the physical W reports a logical Z. It changes meditation while seated.
    private static Key CommandKey(Key logical,Key physical,bool seated)=>
        logical is Key.M or Key.Plus or Key.Minus or Key.U or Key.H || seated&&logical is Key.W or Key.Z ? logical : physical;
    public override void _Input(InputEvent e){
        if(capturing)return;
        if(Intro){
            if(SkipIntro(e))GetViewport().SetInputAsHandled();
            return;
        }
        if(HandleGamepadInput(e)){GetViewport().SetInputAsHandled();return;}
        NoteKeyboardOrMouse(e);
        if(Naming){
            if(e is InputEventKey {Pressed:true,Keycode:Key.Escape}){CloseName(false);GetViewport().SetInputAsHandled();}
            if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click){
                var p=click.Position-GetViewport().GetVisibleRect().Size*.5f;
                if(p.Y>=47&&p.Y<=102&&Abs(p.X)<=224&&Abs(p.X)>15)CloseName(p.X>0);
            }
            return;
        }
        if(e is InputEventKey {Pressed:true,Echo:false} k){
            Key key=CommandKey(k.Keycode,k.PhysicalKeycode,zen);
            Command(key);
        }
        bool free=!settings&&!choosing&&!demo&&!journal&&!zen;
        if(free&&e is InputEventMagnifyGesture pinch)ZoomBy((1-pinch.Factor)*distance);
        if(free&&e is InputEventPanGesture pan)ZoomBy(pan.Delta.Y*.19f);
        if(e is InputEventMouseButton {Pressed:true} b){
            if(b.ButtonIndex==MouseButton.Left&&ClickHud(b.Position))return;
            if(free&&b.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
                ZoomBy((b.ButtonIndex==MouseButton.WheelUp?-.4f:.4f)*Math.Clamp(b.Factor,.15f,3));
        }
        if(!settings&&!demo&&!journal&&!zen&&e is InputEventMouseMotion m&&(m.ButtonMask&(MouseButtonMask.Left|MouseButtonMask.Right))!=0){
            if(choosing){spin+=m.Relative.X*.008f;return;}
            yaw-=m.Relative.X*.001f*sensitivity;pitch=Math.Clamp(pitch+m.Relative.Y*.0008f*sensitivity,-.21f,1.15f);orbit=1.65f;
        }
    }
    private static readonly StringName FoxParam=new("fox_pos"),MouseParam=new("mouse_pos"),RestFocus=new("rest_focus");
    private bool partFlowers;
    public override void _Process(double delta){
        if((capturing||benchmark)&&!ReadyToFrame())return;
        if(Intro){
            IntroStep(delta);
            return;
        }
        if(introTest){TestIntroReturn();return;}
        Adapt(delta);
        float dt=Min((float)delta,.05f);
        if(visualTest||landscapeTest)dt=1f/60;
        if(encounterTest)dt=.04f;
        if(capturing&&demo&&!benchmark)dt=.05f;
        if(capturing&&frame>=225&&!benchmark)dt=.04f;
        if(reel)dt=1f/25;
        PollGamepad(dt);
        if(!settings&&choosing)ShowFox(dt);
        else if(!settings&&!journal&&!PauseGuidance){
            if(!photo){
                tick+=dt;
                AdvanceTimers(dt);
            }
            if(benchmark)BenchmarkFrame(dt);
            else if(demo)Tour(dt);
            else if(zen){
                // Keep seconds true even when the movement step is capped at 50 ms.
                if(GuidedBreath&&(!capturing||walkTest))AdvanceBreath(Min((float)delta,.5f));
                zenAge+=dt;
                if(Down(Key.Up)||Down(Key.Down)||Input.IsKeyPressed(Key.W)||Down(Key.S)||Down(Key.A)||Down(Key.D)||Down(Key.Left)||Down(Key.Right))Sit(false);
            }else if(walkTest)MoveInput(dt,WalkInput);
            else if(reel)MoveInput(dt,ReelInput);
            else if(capturing&&frame>=586&&frame<614)MoveInput(dt,k=>k is Key.Up or Key.Shift);
            else Move(dt);
            if(choosing){ShowFox(0);RefreshHud();return;}
            if(Underground||threshold||emerging)CaveStep(dt);
            else Travel(dt);
            if(!photo)LifeStep(dt);
            UpdatePose(photo?0:dt);Camera(dt);
            if(Underground){CaveCamera();BelowStep(photo?0:dt);}
            else Effects(dt);
            if(!photo){UpdateHarvest();ObserveNature(dt);}
            SparksAtTail(tick);
        }
        WorldDetail(dt);
        Vector3 foxAt=actor.Position,mouseAt=mouse.Position;
        bool portrait=zen&&cam.Position.DistanceSquaredTo(foxAt)<81;
        Vector4 focal=Vector4.Zero;
        if(portrait){
            var face=head.GlobalPosition;
            focal=new Vector4(face.X,face.Y,face.Z,Ease(0,1.3f,zenAge)*(1-Ease(5,9,cam.Position.DistanceTo(foxAt))));
        }
        if(portrait||partFlowers){
            matPlant.SetShaderParameter(RestFocus,focal);
            matGrass.SetShaderParameter(RestFocus,focal);
            season.SetShaderParameter(RestFocus,focal);
        }
        matPlant.SetShaderParameter(FoxParam,foxAt);
        matPlant.SetShaderParameter(MouseParam,mouseAt);
        matGrass.SetShaderParameter(FoxParam,foxAt);
        matGrass.SetShaderParameter(MouseParam,mouseAt);
        partFlowers=portrait;
        matTree.SetShaderParameter(FoxParam,foxAt);
        matGround.SetShaderParameter(FoxParam,foxAt);
        MixAudio(dt);RefreshHud();
        if(capturing){
            try{
                if(travelTest)TravelFrame();
                else if(encounterTest)EncounterFrame();
                else if(walkTest)WalkFrame();
                else if(landscapeTest)LandscapeFrame();
                else if(guideTest)GuideFrame();
                else if(visualTest)VisualFrame();
                else if(profileTest!=null)ProfileFrame();
                else if(reel)ReelFrame();
                else Capture();
            }
            catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        }
    }
    public override void _Notification(int what){
        if(what==NotificationWMWindowFocusOut){ReleasePad();InactiveFrame();}
        if(what==NotificationWMCloseRequest){Save();Finish();}
    }
    private bool closing;
    private async void Finish(int exitCode=0){
        if(closing)return;
        closing=true;
        SetProcess(false);SetProcessInput(false);
        var tree=GetTree();
        Input.Singleton.JoyConnectionChanged-=OnJoyConnectionChanged;
        foreach(var player in new[]{music,air,water,bells,river,den,strings,restAccent,voice,foley,steps,rainfall,rumble,snore,narrator}){
            player.Stop();player.Stream=null;player.QueueFree();
        }
        // Wait until the stopped players have left the tree before draining the audio mix.
        await ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree.CreateTimer(.36),SceneTreeTimer.SignalName.Timeout);
        tree.Quit(exitCode);
    }
    private void AdvanceTimers(float dt){
        if(!demo&&!zen)worldTime+=dt;
        calling=Max(0,calling-dt);whine=Max(0,whine-dt);
        if(picking!=null&&act<=dt){picking=null;}
        sniff=Max(0,sniff-dt);act=Max(0,act-dt);rest=Max(0,rest-dt);
        messageTimer=Max(0,messageTimer-dt);hintTimer=Max(0,hintTimer-dt);orbit-=dt;
    }
    private void TakePhoto(){
        string path=ProjectSettings.GlobalizePath("user://Ember-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png");
        var result=GetViewport().GetTexture().GetImage().SavePng(path);
        photo=false;Say(result==Error.Ok?"Foto bewaard":"Opslaan mislukt",path,5);
    }
    private void Verify(){
        // Use the real action handlers, with saving disabled in capture mode.
        void Require(bool ok,string part){
            if(!ok){GD.PushError("Ember test failed: "+part);GetTree().Quit(1);}
        }
        Require(Done(0),"first encounter");
        memories=0;
        for(int id=0;id<RegionCount;id++){
            Command(Key.M);
            Command((Key)((int)Key.Key1+id));
            Require(world==id&&!journal,"travel");
            Require(music.Playing&&layers.StreamCount==5&&music.Bus==MusicBus&&rainfall.Bus==AmbienceBus&&voice.Bus==SfxBus,"audio routing");
            for(int i=0;i<5;i++){
                var layer=layers.GetSyncStream(i);
                Require(layer!=null&&layer.GetLength()>5,"world music");
            }
            Require(restTheme!=restEcho&&Math.Abs(restTheme.GetLength()-restEcho.GetLength())<.005,"rest arrangement length");
            Command(Key.Space);for(int j=0;j<5;j++)Move(.04f);
            Require(lift>0,"jump");
            for(int t=0;t<45;t++)Move(.04f);
            Require(lift==0,"landing");
            for(int i=0;i<5;i++){
                Command(Key.F);
                Require(Tracking&&!Done(target),"scent");
                int goal=target;
                var point=places[goal];
                Require(Abs(Height(point.X,point.Z)-point.Y)<.008f,"ground");
                location=new(point.X,point.Z+.8f);
                Move(.016f);
                Require(nearest==goal,"proximity");
                Command(Key.E);
                Require(Done(goal)&&Score(id)==i+1,"memory");
                for(int t=0;t<127;t++){AdvanceTimers(.04f);Move(.04f);}
            }
            int site=NearestFieldSite();
            Command(Key.F);Require(site>=0&&Tracking&&pin==5&&Waypoint==Cairn(site),"scent after five memories");
        }
        Require(memories==AllMemories,"all worlds");
        GD.Print("Ember test: 5 worlds, 25 memories, scent, jump, landing and terrain OK.");
        GD.Print("Ember test: five synchronized music layers, alternate rest arrangements and audio routing OK.");
    }
    private void VerifyControls(){
        if(!choosing||wasd||toggleRun)throw new InvalidOperationException("Incorrect defaults");
        Command(Key.Key1);Command(Key.Enter);
        GamepadButton(JoyButton.Back);
        if(!journal)throw new InvalidOperationException("Controller atlas");
        GamepadButton(JoyButton.B);
        GamepadButton(JoyButton.Y);
        if(!zen||journal)throw new InvalidOperationException("Controller rest");
        GamepadButton(JoyButton.B);
        GamepadButton(JoyButton.RightStick);
        if(!photo||zen)throw new InvalidOperationException("Controller photo");
        GamepadButton(JoyButton.B);
        if(photo)throw new InvalidOperationException("Controller exit");
        var original=location;
        for(int i=0;i<32;i++)MoveInput(.016f,k=>k==Key.Right);
        float walk=speed;
        if(location.X<=original.X||yaw>-.85f||walk<3)throw new InvalidOperationException("Right arrow did not move fox");
        for(int i=0;i<32;i++)MoveInput(.016f,k=>k is Key.Right or Key.Shift);
        if(speed<walk*1.9f)throw new InvalidOperationException("Hold Shift failed");
        Command(Key.O);Adjust(0,1);Adjust(1,1);Adjust(4,1);
        if(!settings||!wasd||!toggleRun||quality!=0)throw new InvalidOperationException("Options failed");
        var pausedAt=location;
        Command(Key.Escape);Command(Key.Shift);
        MoveInput(.016f,k=>k is Key.Left or Key.D);
        if(!running||location==pausedAt)throw new InvalidOperationException("Alternate keys failed");
        Command(Key.O);Adjust(0,-1);Adjust(1,-1);Adjust(4,-1);Command(Key.Escape);
        location=original;vel=Vector2.Zero;speed=0;yaw=0;angle=-.95f;stride=0;ResetMotion();
        GD.Print("Ember test: arrows, Shift, WASD, toggle run and resolution settings OK.");
    }
    private void VerifyDemo(){
        int savedWorld=beforeDemo.World;
        if(!demo||!showDemo)throw new InvalidOperationException("Demo did not start");
        int visits=0,stops=0;
        var savedOpening=openings[0];
        for(int i=0;i<12000&&visits<RegionCount;i++){
            int old=world;bool resting=zen;
            AdvanceTimers(.05f);Tour(.05f);
            if(old!=world)visits++;
            if(!resting&&zen&&LiveRest)stops++;
            if(stop>0&&Score(world)!=stop)throw new InvalidOperationException("Demo missed a stop");
        }
        Command(Key.Escape);
        if(stops<1||openings[0]!=savedOpening)throw new InvalidOperationException("Demo rest and player history");
        if(!choosing||demo||world!=savedWorld||memories!=beforeDemo.Memories||location!=beforeDemo.Place||visits!=RegionCount)
            throw new InvalidOperationException("Demo did not return to journal");
        GD.Print("Ember test: autoplay returned after 5 worlds and restored personal progress.");
    }
    private const int TestEnd=984;
    private float fullWait;
    private void Capture(){
        frame++;
        if(frame<0){
            if(frame==-176)CheckGamepad();
            if(frame==-168){
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng($"{captureDir}/pad-name.png")!=Error.Ok)throw new InvalidOperationException("Controller image");
                GamepadButton(JoyButton.B);usingGamepad=false;
                if(Naming||preview!=0)throw new InvalidOperationException("Controller return");
                GD.Print("Ember test: controller stick range, selection, menu and name editing OK.");
            }
            if(frame==-93)Command(Key.I);
            if(frame==-85){
                if(!settings||!about||!Build.EndsWith(BuildNumber))throw new InvalidOperationException("About from settings");
                if(GetViewport().GetTexture().GetImage().SavePng($"{captureDir}/about.png")!=Error.Ok)
                    throw new InvalidOperationException("About capture");
                Command(Key.Escape);
                if(about||!settings)throw new InvalidOperationException("About return");
            }
            if(frame==-63){
                Command(Key.O);
                if(!settings||!demo)throw new InvalidOperationException("Demo settings unavailable");
                Command(Key.Escape);
            }
            if(frame==-45){
                for(int i=0;i<19;i++){AdvanceTimers(.05f);Tour(.05f);}
            }
            if(frame is -160 or -144 or -128 or -112 or -96 or -80 or -42 or -12){
                var name=frame<=-96?Featured.Id:frame==-80?"settings":frame==-42?"demo":"demo-action";
                var result=GetViewport().GetTexture().GetImage().SavePng($"{captureDir}/{name}.png");
                GD.Print($"Ember test: {name} {result}");
                if(frame<-96)Command(Key.Down);
                else if(frame==-96)Command(Key.O);
                else if(frame==-80){
                    Command(Key.Escape);Command(Key.I);
                    if(!about||!settings)throw new InvalidOperationException("About from menu");
                    Command(Key.I);
                    if(about||settings||!choosing)throw new InvalidOperationException("About close");
                    GD.Print("Ember test: About, version and return to menu/settings OK.");
                    Command(Key.Key2);Command(Key.D);Command(Key.Enter);
                }
                else if(frame==-12){
                    VerifyDemo();
                    VerifyControls();
                }
            }
            return;
        }

        if(frame is 35 or 61 or 87 or 113 or 139 or 170 or 192 or 225){
            string file=$"{captureDir}/view{frame}.png";
            var result=GetViewport().GetTexture().GetImage().SavePng(file);
            GD.Print($"{file}: {result}, FPS {Engine.GetFramesPerSecond()}");
            if(frame==35){photo=true;yaw=angle+2.56f;distance=2.49f;pitch=.12f;}
            if(frame==61)Enter(1);
            if(frame==87)Enter(2);
            if(frame==113)Command(Key.M);
            if(frame==139){journal=false;Sniff();}
            if(frame==170){
                location=new(places[0].X,places[0].Z+1.46f);Move(.016f);
                Interact();
            }
            if(frame==192){Verify();Enter(0);photo=true;distance=4.23f;yaw=-.28f;pitch=.03f;}
            if(frame==225)StartFieldTest();
        }
        if(frame>225&&frame<TestEnd)FieldTest();
        if(frame==TestEnd&&System.Array.IndexOf(OS.GetCmdlineUserArgs(),"--short")>=0){Finish();return;}
        if(frame==TestEnd){OpenDen(true);Command(Key.K);return;}
        if(frame>TestEnd&&benchmark)return;
        if(frame>TestEnd&&report){
            if(fps[0]<=0||fps[1]<=0||fps[2]<=0||!choosing||demo)throw new InvalidOperationException("Benchmark samples");
            if(fullWait++<12)return;
            GetViewport().GetTexture().GetImage().SavePng($"{captureDir}/benchmark.png");
            Command(Key.Enter);
            if(quality!=trialQuality[recommended]||report)throw new InvalidOperationException("Recommendation");
            if(Recommend([70,62,43],[46,42,21])!=1||Recommend([61,60,59],[52,51,50])!=2)throw new InvalidOperationException("Benchmark selection");
            Command(Key.K);Command(Key.Escape);
            if(benchmark||!choosing)throw new InvalidOperationException("Cancel benchmark");
            GD.Print("Ember test: benchmark, recommendation and cancellation OK.");
            Command(Key.G);fullWait=0;return;
        }
        if(frame>TestEnd){
            fullWait+=(float)GetProcessDeltaTime();
            if(frame<TestEnd+24||fullWait<1.1f)return;
            if(!Fullscreen)throw new InvalidOperationException("Fullscreen did not activate");
            GD.Print("Ember test: fullscreen "+GetWindow().Size);
            Command(Key.G);
            capturing=false;
            Finish();
        }
    }
}
