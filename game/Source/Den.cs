using Godot;
using System;
using System.Linq;
using System.Text.Json;
using static System.MathF;

namespace kf.ember.game;

public partial class Valley
{
    internal static readonly string Build,BuildNumber;
    static Valley(){
        using var release=JsonDocument.Parse(FileAccess.GetFileAsString("res://Data/release.json"));
        Build=release.RootElement.GetProperty("tag").GetString()!;
        BuildNumber=release.RootElement.GetProperty("build").GetString()!;
    }
    internal record Fox(string Id,string Name,string Latin,string Detail,float Size,Color[] Colors);
    internal Fox[] foxes=[];
    internal bool choosing,settings,demo,showDemo,wasd,toggleRun;
    // Keep saved IDs 0..3 intact. Only an explicit 150% changes the benchmark route.
    private const int AutoQuality=3,SuperQuality=4;
    private static readonly int[] QualityOrder=[0,1,2,SuperQuality,AutoQuality];
    private static readonly string[] QualityLabels=["67%","83%","100%","Automatisch","150% · SSAA"];
    private static readonly float[] QualityScales=[.67f,.83f,1,1,1.5f];
    internal int fox,preview,setting,musicLevel=8,ambientLevel=8,sensitivity=5,quality=AutoQuality;
    internal float menuTime;
    private bool running,fromJournal,canResume;
    private float spin;
    private Vector2[][] route=[];
    private (int World, int Memories, Vector2 Place, float Angle, float Yaw, float Pitch, float Distance, bool City) beforeDemo;
    private int stop,waypoint;
    private float pauseAtStop,demoTime,legTime;
    private readonly CameraAttributesPractical portraitLens=new(){
        DofBlurFarEnabled=true,DofBlurFarDistance=4.4f,DofBlurFarTransition=6,DofBlurAmount=.26f
    };
    internal bool Fullscreen=>GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
    internal Fox Featured=>foxes[choosing?preview:fox];
    internal bool Resuming=>canResume;
    internal float SceneFade=>stop==places.Length&&pauseAtStop>0?Math.Clamp(1-pauseAtStop/.8f,0,1)
        :Math.Clamp(1-demoTime/.84f,0,1);
    private OmniLight3D glow=null!;
    private MultiMesh embers=null!;
    private void ReadFoxes(){
        using var file=FileAccess.Open("res://Data/foxes.bin",FileAccess.ModeFlags.Read);
        using var doc=JsonDocument.Parse(file.GetBuffer(file.Get32()));
        foxes=doc.RootElement.GetProperty("foxes").EnumerateArray().Select(p=>new Fox(
            p.GetProperty("id").GetString()!,p.GetProperty("name").GetString()!,
            p.GetProperty("latin").GetString()!,p.GetProperty("detail").GetString()!,
            p.GetProperty("scale").GetSingle(),p.GetProperty("colors").EnumerateArray().Select(Hex).ToArray())).ToArray();
        foreach(var group in doc.RootElement.GetProperty("groups").EnumerateArray()){
            string key=group.GetProperty("name").GetString()!;
            int[]? grid=null;
            var mesh=ReadMesh(ReadVertices(file,group),"fox",ReadIndices(file,group,ref grid));
            if(key=="fire.tail"){
                fireTailMat=(ShaderMaterial)materials["fox"].Duplicate();
                fireTailMat.SetShaderParameter("flame",true);
                mesh.SurfaceSetMaterial(0,fireTailMat);
            }
            foxParts.Add(key,mesh);
        }
    }
    private void ApplyFox(int index){
        var spec=foxes[index];
        void Set(Node3D part,string key)=>((MeshInstance3D)part).Mesh=foxParts[spec.Id+"."+key];
        Set(coat,"body");Set(head,"head");Set(tail,"tail");Set(ears[0],"earL");Set(ears[1],"earR");
        for(int i=0;i<4;i++)Set(feet[i],i<2?"fore":"hind");
        actor.Scale=new Vector3(spec.Size,spec.Size*(spec.Id=="arctic"?.91f:1),spec.Size);
        glow.Visible=spec.Id=="fire";
        embers.VisibleInstanceCount=glow.Visible?18:0;
    }
    private void SparksAtTail(float t){
        if(!glow.Visible)return;
        AnimateFlames(t,partBend[2]);
    }
    private void Select(int index){
        preview=(index+foxes.Length)%foxes.Length;menuTime=spin=0;
        ApplyFox(preview);
        ShowFox(0);
    }
    private void OpenDen(bool resume){
        ResetFoxVoice();
        if(zen)Sit(false);
        if(demo)EndDemo();
        ClearCavern();
        Bend(coat,Vector4.Zero);Bend(tail,Vector4.Zero);Bend(head,Vector4.Zero);
        foreach(var leg in feet)Bend(leg,Vector4.Zero);
        if(tongue!=null)tongue.Visible=false;
        running=false;
        canResume=resume;fromJournal=journal;journal=photo=false;
        choosing=true;showDemo=false;settings=false;
        cam.Attributes=portraitLens;Select(fox);
        scent.VisibleInstanceCount=0;
    }
    private void ShowFox(float dt){
        menuTime+=dt;
        float breath=Sin(menuTime*2.67f);
        Bend(head,new(0,Blink(menuTime),EyeHeight,Blink(menuTime)));
        tail.Scale=Vector3.One;
        actor.Position=new(0,Height(0,13),13);
        actor.Rotation=new(0,2.18f+.19f*Sin(menuTime*.61f)+spin,0);
        coat.Position=new(0,-.024f+.008f*breath,0);coat.Rotation=Vector3.Zero;
        head.Position=new(0,1.085f,-.656f);
        head.Rotation=new(.035f*breath,.16f+.15f*Sin(menuTime*1.1f),.048f*Cos(menuTime*1.65f));
        ears[0].Rotation=new(0,0,.13f*Pow(Max(0,Sin(menuTime*3.1f)),9));
        ears[1].Rotation=new(0,0,-.07f*Pow(Max(0,Cos(menuTime*2.7f)),8));
        tail.Rotation=new(.043f*breath-.04f,.068f+.19f*Sin(menuTime*1.76f),0);
        for(int i=0;i<4;i++){
            feet[i].Rotation=Vector3.Zero;
            var leg=new Vector3(i%2==0?-.148f:.148f,.674f,i<2?-.386f:.332f);
            var paw=actor.ToGlobal(new Vector3(leg.X,0,i<2?-.438f:.371f));
            leg.Y+=(Height(paw.X,paw.Z)-actor.Position.Y)/actor.Scale.Y;
            feet[i].Position=leg;
        }
        var size=GetViewport().GetVisibleRect().Size;
        float scale=Featured.Size;
        float dist=3.89f*(.36f+scale*.64f);
        cam.Fov=43;cam.HOffset=-dist*.795f*(size.X/size.Y)*.173f;
        Vector3 focus=actor.Position+new Vector3(0,(Featured.Id=="fennec"?.86f:.738f)*scale,0);
        cam.Position=focus+new Vector3(0,.35f,dist);
        cam.LookAt(focus);
        SparksAtTail(menuTime);
    }
    private void LeaveDen(bool confirm){
        if(confirm)fox=preview;
        choosing=false;
        cam.Attributes=null;cam.HOffset=0;cam.Fov=54;ApplyFox(fox);
        journal=!confirm&&fromJournal;
        if(confirm){guideOpen=false;if(!showDemo)DiscoverNote(Featured.Id,false);Save();}
        hintTimer=12;
        if(confirm&&showDemo){
            beforeDemo=(world,memories,location,angle,yaw,pitch,distance,City);
            savedSky=weatherClock;demo=true;BeginTour(world);
        }
        UpdatePose(0);Camera(1);
    }
    private void BeginTour(int id,bool reload=true){
        if(reload)Enter(id);
        else{ResetLife();ResetMotion();stride=0;}
        location=new(0,13);vel=Vector2.Zero;
        lift=vy=speed=act=rest=sniff=messageTimer=0;
        angle=-.95f;yaw=0;pitch=.12f;distance=5.1f;
        journal=photo=false;nearest=action=target=-1;
        tourRested=false;memories=0;stop=waypoint=0;demoTime=legTime=0;pauseAtStop=1.6f;
    }
    private void EndDemo(){
        demo=showDemo=false;weatherClock=savedSky;
        Enter(beforeDemo.World,beforeDemo.City);
        location=beforeDemo.Place;memories=beforeDemo.Memories;angle=beforeDemo.Angle;
        yaw=beforeDemo.Yaw;pitch=beforeDemo.Pitch;distance=beforeDemo.Distance;
        vel=Vector2.Zero;speed=vy=lift=sniff=act=rest=messageTimer=0;
        nearest=action=target=-1;
    }
    private bool tourRested;
    private void Tour(float dt){
        demoTime+=dt;
        if(zen){
            zenAge+=dt;
            // Exit on the end of one shot. Keep the benchmark route and player's save isolated.
            if(zenAge>=take.Duration-.06f||retreatAt>=0&&cueAge>retreatAt+2.7f)Sit(false);
            return;
        }
        if(!benchmark&&!tourRested&&stop==places.Length&&rest<=0&&act<=0){
            tourRested=true;
            Sit(true,true);
            pauseAtStop=1.6f;
            return;
        }
        JumpStep(dt);
        if(pauseAtStop>0){
            pauseAtStop-=dt;
            speed=0;vel=Vector2.Zero;
            yaw+=(stop==0?.08f:-.22f)*dt;
            distance=Smooth(distance,4.19f,dt*.91f);
            pitch=Smooth(pitch,.15f,dt);
            if(pauseAtStop<=0){
                if(stop==places.Length){BeginTour((world+1)%RegionCount);return;}
                legTime=0;target=stop;sniff=3.7f;Chime(0);
            }
            return;
        }
        legTime+=dt;
        var path=route[stop];
        var diff=path[waypoint]-location;
        float len=diff.Length();
        float rate=legTime<1.46f?2.45f:4.85f+.62f*Sin(demoTime*1.2f);
        float stepSize=Min(len,rate*dt);
        vel=diff.Normalized()*rate;
        speed=rate;stride+=stepSize*(3.92f-1.09f*sprint)/Featured.Size;
        location+=stepSize*diff.Normalized();
        angle=Mathf.LerpAngle(angle,Atan2(-diff.X,-diff.Y),Min(1,dt*7));
        yaw=Mathf.LerpAngle(yaw,angle-.68f+.24f*Sin(demoTime*.55f),Min(1,dt*1.86f));
        pitch=Smooth(pitch,.185f+.085f*Cos(.63f*demoTime),dt);
        distance=Smooth(distance,5.5f+.6f*Sin(demoTime*.41f),dt);
        if(stepSize<len)return;
        if(++waypoint<path.Length)return;
        speed=0;vel=Vector2.Zero;nearest=stop;
        Interact();pauseAtStop=stop==4?5.8f:3.64f;stop++;waypoint=0;
    }
    private void FullscreenMode(bool enabled){
        GetWindow().Mode=enabled?Window.ModeEnum.Fullscreen:Window.ModeEnum.Windowed;
    }
    private float measured;
    private int frames;
    private Vector2I measuredSize;
    private AutoScale autoScale;
    private readonly bool discrete=RenderingServer.GetVideoAdapterType()==RenderingDevice.DeviceType.DiscreteGpu;
    private struct AutoScale {
        private int fastWindows,ceiling;
        private Vector2I advisedSize;
        private int advisedScale;
        // Only use an accepted benchmark for this session at the tested size.
        internal void Remember(Vector2I size,int percent){
            advisedSize=size;advisedScale=percent;
        }
        // Keep the two upscaling steps independent. A light frame at 83% does not
        // predict the cost of restoring indirect light and the full coat.
        private int nativeWait,mediumWait;
        internal void NewRegion(){
            fastWindows=nativeWait=mediumWait=0;
        }
        // Above native resolution, keep the 3D target within 9.216 MP. Metal can
        // use intermediate steps on Retina screens irrespective of the chip name.
        internal int Reset(Vector2I size,bool mac,bool discreteGpu){
            NewRegion();
            long pixels=(long)size.X*size.Y;
            ceiling=mac&&pixels>0
                ?Math.Clamp((int)(Math.Sqrt(9_216_000d/pixels)*20)*5,100,150)
                :discreteGpu&&pixels is >0 and <=4_096_000?150:100;
            if(!mac&&!discreteGpu&&size==advisedSize&&advisedScale is 67 or 83)return advisedScale;
            return mac?100:ceiling;
        }
        internal int Next(int percent,float fps){
            if(percent>100&&fps<52){
                fastWindows=0;
                // Remember an expensive step until the window size or mode changes.
                ceiling=fps<43?100:Math.Max(100,percent-10);
                return ceiling;
            }
            if(fps<=57){
                fastWindows=0;
                if(fps>=43||percent<=67)return percent;
                // Drop immediately. After a large miss or a second failed
                // attempt, require a longer stretch of smooth play to retry.
                ref int wait=ref (percent>83?ref nativeWait:ref mediumWait);
                wait=fps<32||wait!=0?32:8;
                return percent>83?83:67;
            }
            int needed=percent<83?mediumWait:percent<100?nativeWait:0;
            if(percent>=ceiling||++fastWindows<Math.Max(3,needed))return percent;
            fastWindows=0;
            if(percent<100)return percent<83?83:100;
            return Math.Min(percent+10,ceiling);
        }
    }
    private readonly Viewport.Scaling3DModeEnum upscaler=SelectUpscaler();
    private static Viewport.Scaling3DModeEnum SelectUpscaler(){
        // In Godot 4.8 the FSR1 pass on Metal expects RGBA16F but receives
        // RGBA8 from the SDR viewport. Use the native spatial filter there.
        if(RenderingServer.GetCurrentRenderingMethod()!="forward_plus")return Viewport.Scaling3DModeEnum.Bilinear;
        if(RenderingServer.GetCurrentRenderingDriverName()!="metal")return Viewport.Scaling3DModeEnum.Fsr;
        return RenderingServer.GetRenderingDevice()?.HasFeature(RenderingDevice.Features.MetalfxSpatial)==true
            ?Viewport.Scaling3DModeEnum.MetalfxSpatial:Viewport.Scaling3DModeEnum.Bilinear;
    }
    private void ApplyRenderScale(float scale){
        var view=GetViewport();
        bool upscaling=scale<.99f;
        if(!upscaling)view.Scaling3DMode=Viewport.Scaling3DModeEnum.Bilinear;
        view.Scaling3DScale=scale;
        if(upscaling){
            view.Scaling3DMode=upscaler;
            if(upscaler==Viewport.Scaling3DModeEnum.Fsr)view.FsrSharpness=.25f;
        }
    }
    private void Resolution(){
        frames=0;measured=0;
        measuredSize=GetWindow().Size;
        int initial=autoScale.Reset(measuredSize,OperatingSystem.IsMacOS(),discrete);
        ApplyRenderScale(quality==AutoQuality&&(!capturing||visualTest||walkTest)?initial/100f:QualityScales[quality]);
    }
    private void Adapt(double delta){
        if(benchmark||quality!=AutoQuality||capturing&&!walkTest)return;
        var window=GetWindow();
        if(journal||settings||photo||!window.HasFocus()||!window.CanDraw()){measured=0;frames=0;return;}
        if(measuredSize!=window.Size){
            measuredSize=window.Size;frames=0;measured=0;
            int initial=autoScale.Reset(measuredSize,OperatingSystem.IsMacOS(),discrete);
            if(GetViewport().Scaling3DScale>initial/100f)ApplyRenderScale(initial/100f);
            return;
        }
        measured+=Min(.35f,(float)delta);frames++;
        if(measured<2.8f)return;
        int percent=(int)Round(GetViewport().Scaling3DScale*100);
        int next=autoScale.Next(percent,frames/measured);
        if(next!=percent)ApplyRenderScale(next/100f);
        measured=0;frames=0;
    }
    private static readonly int[] Rows=[8,0,1,2,10,11,3,4,9,5,6,7,12];
    private void SelectSetting(int delta){
        int i=Array.IndexOf(Rows,setting);
        setting=Rows[(i+Rows.Length+delta)%Rows.Length];
    }
    internal string SettingValue(int row)=>row switch{
        0=>wasd?"WASD":"Pijltjes",1=>toggleRun?"Wisselen":"Ingedrukt houden",2=>sensitivity+" / 10",
        3=>Fullscreen?"Aan":"Uit",4=>quality==AutoQuality&&!benchmark
            ?$"{Tr("Automatisch")} · {Round(GetViewport().Scaling3DScale*100)}%":QualityLabels[quality],
        5=>muted?"Uit":"Aan",6=>musicLevel*10+"%",7=>ambientLevel*10+"%",8=>new[]{"Nederlands","English","Français"}[language],9=>Forecasts[forecast],
        10=>staminaOn?"Aan":"Uit",11=>hungerOn?"Aan":"Uit",12=>guideLevel==0?"Uit":guideLevel*10+"%",_=>""
    };
    internal void Adjust(int row,int by){
        setting=row;
        switch(row){
            case 0:wasd=!wasd;hintTimer=12;break;
            case 1:toggleRun=!toggleRun;running=false;break;
            case 2:sensitivity=Math.Clamp(sensitivity+by,1,10);break;
            case 3:FullscreenMode(!Fullscreen);break;
            case 4:
                int index=Array.IndexOf(QualityOrder,quality);
                quality=QualityOrder[(index+by+QualityOrder.Length)%QualityOrder.Length];
                if(!benchmark)Resolution();
                break;
            case 5:muted=!muted;break;
            case 6:musicLevel=Math.Clamp(musicLevel+by,0,10);break;
            case 9:ChangeForecast(by);break;
            case 10:case 11:ToggleNeed(row==11);break;
            case 8:language=(language+by+3)%3;break;
            case 7:ambientLevel=Math.Clamp(ambientLevel+by,0,10);break;
            case 12:guideLevel=Math.Clamp(guideLevel+by,0,10);break;
        }
        Save();
    }
    private bool OverlayKey(Key key){
        if(key is Key.F1 or Key.O){settings=!settings;stamp=0;return true;}
        if(key==Key.F11||key==Key.G&&(!journal||settings)){Adjust(3,1);return true;}
        if(key==Key.B){Adjust(5,1);return true;}
        if(settings){
            if(key==Key.Escape)settings=false;
            if(key==Key.Up)SelectSetting(-1);
            if(key==Key.Down)SelectSetting(1);
            if(key is Key.Left or Key.Right or Key.Enter or Key.Space)Adjust(setting,key==Key.Left?-1:1);
            if(key==Key.V){settings=false;if(benchmark)StopBenchmark();else if(!choosing)OpenDen(true);}
            return true;
        }
        if(BenchmarkKey(key))return true;
        if(choosing){
            if(key is Key.Up or Key.Left)Select(preview-1);
            if(key is Key.Down or Key.Right)Select(preview+1);
            if(key>=Key.Key1&&key<=Key.Key5)Select((int)key-(int)Key.Key1);
            if(key==Key.D)showDemo=!showDemo;
            if(key is Key.Enter or Key.KpEnter or Key.Space)LeaveDen(true);
            if(key==Key.Escape)LeaveDen(false);
            return true;
        }
        if(key==Key.V||(demo&&key is Key.Escape or Key.M)){OpenDen(true);return true;}
        if(demo)return true;
        if(key==Key.Shift&&toggleRun&&!journal&&!photo)running=!running;
        return false;
    }
}
