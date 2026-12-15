using System;
using Godot;
using static System.MathF;
using Env=Godot.Environment;
namespace kf.ember.game;

public partial class Valley
{
    internal static readonly string[] Depths=["Het vossenhol","Het wortelgewelf","De ijsgrot","De kristalgrot","De zeegrot"];
    internal bool Underground=>hollow!=null;
    internal bool Foundry{get;private set;}
    internal int DeepChapter=>Foundry?20:15+world;
    internal string CaveTitle=>Foundry?"De verlaten mijn":Depths[world];
    internal Vector2 MineEntry=>new(TunnelX(-20),-20);
    internal bool MineDoor=>Underground&&world==1&&!Foundry;
    private bool toMine;
    private Node3D? hollow;
    private OmniLight3D? lantern;
    private bool threshold,emerging;
    private int chamberGoal=-1;
    private float oldRain,oldSnow,oldWind;
    private readonly Vector2[] exhibits=new Vector2[5];
    internal Vector2 Below(int i)=>exhibits[i];
    internal string BelowName(int i)=>i==0?(Foundry?"Naar het wortelgewelf":"Naar buiten"):Known(DeepChapter,i)?NoteName(DeepChapter,i):Tr("Vindplaats")+" "+i;
    internal string DoorPrompt=>Underground?(location.DistanceSquaredTo(Below(0))<10?BelowName(0):MineDoor&&location.DistanceSquaredTo(MineEntry)<11?"De verlaten mijn":""):
        location.DistanceSquaredTo(Cairn(5))<14?"Daal af":"";
    // Each chamber has its own meandering centre line, width and slope. The
    // floor mesh, camera, paws and map sample the same three functions.
    internal float TunnelX(float z)=>Foundry?.85f*Sin(.16f*z):world switch{
        0=>2.6f*Sin(.23f*z)+1.2f*Sin(.37f*z),
        1=>3.6f*Sin(.20f*z+.48f),
        2=>2.1f*Sin(.15f*z)+z*.14f,
        3=>3.3f*Cos(.18f*z),
        _=>4.8f*Sin(.13f*z-.6f)};
    internal float TunnelRadius(float z)=>Foundry?7.3f+.55f*Cos(.32f*z):world switch{
        0=>4.9f+1.23f*Cos(.36f*z),
        1=>6.3f+.92f*Sin(.43f*z),
        2=>5.3f+1.55f*Cos(.28f*z),
        3=>6.9f+1.8f*Cos(.25f*z),
        _=>6.4f+1.6f*Sin(.29f*z+.7f)};
    private float CavernFloor(float x,float z)=>.93f+.016f*z+.10f*Sin(x*.72f+world)+.16f*Cos(.46f*z)+.045f*Sin(z*1.1f+x*.9f);
    private float Roof(float z)=>Foundry?8.7f:world switch{0=>4.6f,1=>6.9f,2=>8.7f,3=>9.3f,_=>7.8f}+.43f*Cos(z*.32f);
    private Vector2 Confine(Vector2 p,float margin){
        float z=Math.Clamp(p.Y,-23+margin,23-margin);
        float c=TunnelX(z),w=TunnelRadius(z)-margin;
        return new(Math.Clamp(p.X,c-w,c+w),z);
    }
    private void CaveCamera(){
        var headAt=actor.Position+Vector3.Up*Featured.Size*.94f;
        Vector3 safe=headAt;
        for(int i=1;i<=36;i++){
            Vector3 p=headAt.Lerp(cam.Position,i/36f);
            var flat=new Vector2(p.X,p.Z);
            if(Confine(flat,.65f)!=flat||p.Y<CavernFloor(p.X,p.Z)+.22f||p.Y>Roof(p.Z)-.76f)break;
            safe=p;
        }
        if(safe==cam.Position)return;
        var aim=zen?lastAim:cam.Position-cam.GlobalBasis.Z*arm;
        if(safe.DistanceSquaredTo(headAt)<.5f){
            safe=headAt+Vector3.Up*.95f;
            aim=headAt+XZ(Forward(yaw))*.7f;
        }
        cam.Position=safe;
        if(new Vector2(aim.X-safe.X,aim.Z-safe.Z).LengthSquared()>.003f)cam.LookAt(aim);
    }
    private void CaveStep(float dt){
        if(!threshold){crossing=Max(0,crossing-dt*1.5f);emerging=crossing>0;return;}
        crossing=Min(1,crossing+dt*2);
        if(crossing<1)return;
        threshold=false;
        if(Foundry){
            toMine=false;chamberGoal=-1;
            ReturnOutside();Descend();
            SetDoorPose(MineEntry+Vector2.Down*3.55f,PI);
        }else if(MineDoor&&location.DistanceSquaredTo(MineEntry)<14){
            ReturnOutside();Descend(true);
        }else if(Underground)ReturnOutside();
        else Descend();
        crossing=1;emerging=true;
    }
    private void SetDoorPose(Vector2 at,float bearing){
        coil=orbit=calling=arrival=0;
        location=at;vel=Vector2.Zero;angle=yaw=bearing;pitch=.12f;
        lift=vy=stride=sniff=rest=act=speed=idle=messageTimer=0;
        nearPlant=picking=null;closestRoe=null;nearest=action=target=pin=-1;
        ResetMotion();UpdatePose(0);Camera(1);
    }
    private void Descend(bool mine=false){
        ClearGreeting();Foundry=mine;
        oldRain=Rain;oldSnow=Snow;oldWind=Breeze;Rain=Snow=Breeze=0;
        hollow=Group(this);land.Visible=false;
        actor.Reparent(hollow,false);guide.Reparent(hollow,false);
        MoveFoxLights(land,hollow);
        cam.Environment=ChamberEnvironment();
        for(int i=0;i<5;i++){
            float z=i==0?21:21-9.6f*i;
            exhibits[i]=new(TunnelX(z)+(i==0?0:(i%2==0?1:-1)*(TunnelRadius(z)-2.15f)),z);
        }
        CarveChamber(hollow);
        SetupDeepMusic(hollow);
        if(Foundry)SetupFoundry(hollow);
        else{
            SetupCaveWater(hollow);
            SetupCaveDetails(hollow);
            SetupCaveLife(hollow);
            SetupCaveSound(hollow);
            if(MineDoor)MineArch(hollow);
        }
        SetDoorPose(new(TunnelX(17),17),0);
        Say(CaveTitle,"Volg de lichtjes of open de kaart.",3.8f);
        if(Foundry){DiscoverNote("w1p");toMine=false;}
        if(toMine&&MineDoor){MarkFruit(MineEntry,Tr("De verlaten mijn"));sniff=8;return;}
        if(chamberGoal>0)TrackBelow(chamberGoal);
        chamberGoal=-1;
    }
    private void ReturnOutside(){
        if(hollow==null)return;
        if(zen)Sit(false);
        actor.Reparent(land,false);guide.Reparent(land,false);
        MoveFoxLights(hollow,land);
        ClearDeepMusic();
        if(Foundry)ClearFoundry();
        else{ClearCaveWater();ClearCaveLife();ClearCaveDetails();voice.Bus=SfxBus;}
        Foundry=false;
        // QueueFree runs at the end of the frame. Silence the spatial sources
        // before restoring outdoor acoustics, even on a same-frame map jump.
        trickle?.Stop();drips?.Stop();
        trickle=drips=null;
        hollow.QueueFree();hollow=null;lantern=null;
        land.Visible=true;cam.Environment=null;Rain=oldRain;Snow=oldSnow;Breeze=oldWind;
        var p=Cairn(5);
        SetDoorPose(p-p.Normalized()*3.2f,Atan2(p.X,p.Y));
        Say(worldName,"Je bent weer buiten.",2.4f);
    }
    private void MoveFoxLights(Node3D from,Node3D to){
        foreach(var child in from.GetChildren())
            if(child is MultiMeshInstance3D fx&&(fx.Multimesh==embers||fx.Multimesh==breathLights))fx.Reparent(to,false);
    }
    private void ClearCavern(){
        if(Underground)ReturnOutside();
        threshold=emerging=toMine=false;crossing=0;chamberGoal=-1;
    }
    internal void TrackBelow(int id){
        toMine=false;chamberGoal=-1;guideOpen=false;row=id;MarkFruit(Below(id),BelowName(id));
        if(pin==5)sniff=8;
    }
    private void SniffBelow(){
        if(pin==5){sniff=8;Chime(0);return;}
        int next=0;
        for(int i=1;i<5;i++)if(!Known(DeepChapter,i)&&
            (next==0||location.DistanceSquaredTo(Below(i))<location.DistanceSquaredTo(Below(next))))next=i;
        if(next==0&&MineDoor&&!Known(20,0)){MarkFruit(MineEntry,Tr("De verlaten mijn"));sniff=8;return;}
        TrackBelow(next);
    }
    private void BelowStep(float dt=0){
        if(Foundry)FoundryStep(dt);
        else{
            CaveWaterStep(dt);
            CaveDetailsStep(dt);
            CaveLifeStep(dt);
        }
        if(lantern!=null)lantern.Position=actor.Position+new Vector3(.3f,1.95f,.45f);
        if(zen)ObserveRest();
        if(pin==5&&location.DistanceTo(Waypoint)<2.1f){pin=-1;sniff=0;}
        for(int i=1;i<5;i++){
            if(!CanDiscover||Known(DeepChapter,i)||location.DistanceSquaredTo(Below(i))>9)continue;
            DiscoverNote(Notes[DeepChapter*5+i]);
            Chime(i);PulsePad(.17f,.11f,.11f);
        }
    }
    private Env ChamberEnvironment()=>new(){
        BackgroundMode=Env.BGMode.Color,BackgroundColor=new Color("101825"),
        AmbientLightSource=Env.AmbientSource.Color,AmbientLightColor=new Color(world==2?"9bc6fa":"dcc8bb"),
        AmbientLightEnergy=Foundry?.082f:world==2?.102f:.062f,ReflectedLightSource=Env.ReflectionSource.Disabled,
        TonemapMode=Env.ToneMapper.Aces,TonemapExposure=1.12f,TonemapWhite=5,
        FogEnabled=true,FogLightColor=new Color(Foundry?"26416a":world==2?"567694":world==3?"5b416b":"364759"),
        FogLightEnergy=.18f,FogDensity=.014f,FogSkyAffect=0,
        VolumetricFogEnabled=DetailLevel>0,VolumetricFogDensity=.013f,VolumetricFogLength=34,
        VolumetricFogAnisotropy=.34f,VolumetricFogAmbientInject=.05f,VolumetricFogTemporalReprojectionAmount=.72f,VolumetricFogSkyAffect=0,
        GlowEnabled=DetailLevel>0,GlowIntensity=.75f,GlowBloom=.027f,GlowHdrThreshold=1.03f,
        SsaoEnabled=DetailLevel>0,SsaoRadius=1.28f,SsaoIntensity=3.1f,
        SsilEnabled=DetailLevel==2&&!sharedWindowsGpu,SsilIntensity=.85f,SsilRadius=2.4f
    };
}
