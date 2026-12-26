using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal bool Intro{get;private set;}
    internal float IntroTime{get;private set;}
    private bool introTest;
    private int introWorld,openingShot,openingShots,earlyShots,lateShots;
    private bool introCity;
    private Vector2 introCityPosition;
    private float introWeather,introTick;
    private int introForecast;
    private readonly record struct Flight(int Region,Vector3 From,Vector3 Through,Vector3 Toward,Vector3 To,
        Vector3 Focus,Vector3 Horizon,float Fov);
    // Keep low passes inside the lake basins. Only the last shot is relative
    // to the ground at the fox's feet.
    private static readonly Flight[] Flights=[
        new(0,new(-43,47,51),new(-24,43,47),new(-15,30,37),new(-8,24,27),new(6,1,-11),new(15,1,-15),52),
        new(1,new(1,.79f,-4),new(-3,.58f,-8),new(-4,1,-13),new(-1,4.7f,-18),new(-5,.41f,-13),new(6,10,-29),63),
        new(4,new(58,38,-52),new(37,34,-63),new(18,19,-47),new(8,13,-32),new(-9,2,-8),new(-16,3,8),55),
        new(2,new(66,.82f,-46),new(70,.84f,-52),new(76,4,-49),new(79,24,-42),new(72,.64f,-55),new(68,1,-57),62),
        new(3,new(-2.2f,.47f,2.4f),new(-1.6f,.37f,3.8f),new(2,2.5f,6),new(5,13,9),new(0,.84f,0),new(-6,0,-18),47)
    ];

    private void StartIntro(){
        introCity=City;introCityPosition=location;
        introWorld=world;introWeather=weatherClock;introForecast=forecast;introTick=tick;
        Intro=true;IntroTime=0;openingShot=-1;openingShots=earlyShots=lateShots=0;
        forecast=0;
        FlyOver(0,0);
    }
    private bool SkipIntro(InputEvent e){
        if(e is InputEventJoypadButton {Pressed:true,ButtonIndex:JoyButton.A or JoyButton.Start or JoyButton.B} button){
            ActivatePad(button.Device);
        }else if(e is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape or Key.Enter or Key.KpEnter or Key.Space}
            or InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left}){
            usingGamepad=false;
        }else return false;
        EndIntro();
        return true;
    }
    private void EndIntro(){
        Intro=false;weatherClock=introWeather;forecast=introForecast;tick=introTick;
        cam.Far=230;
        Enter(introWorld,introCity);
        if(City)RestoreCityPosition(introCityPosition);
        OpenDen(false);
        frames=0;measured=0;navRepeatX=navRepeatY=0;
        lastNavX=lastNavY=0;RefreshHud();
    }
    private void IntroStep(double delta){
        // A cold Metal pipeline or a slow island load can block display for seconds.
        // Advance on rendered frames so a stall cannot consume an unseen shot.
        if(GetWindow().Mode==Window.ModeEnum.Minimized)return;
        if(introTest&&IntroTime==0)delta=9; // Replay the first-launch stall without sleeping.
        IntroTime+=Min((float)delta,.08f);
        if(IntroTime>=20){EndIntro();return;}
        int shot=Math.Min(4,(int)(IntroTime/4));
        float t=IntroTime*.25f-shot;
        float dt=Min((float)delta,.05f);
        FlyOver(shot,t,dt);
        tick+=dt;
        WeatherStep(dt);
        atmosphere.FogDepthBegin=32;
        atmosphere.FogDepthEnd=192;
        atmosphere.FogDensity=.72f;
        keyLight.DirectionalShadowMaxDistance=DetailLevel==0?50:95;
        lake.SetShaderParameter(ClockParam,tick);
        WorldDetail(dt);
        // Keep one continuous musical arrangement, even across cuts.
        MixAudio(dt);
        RefreshHud();
        if(!introTest)return;
        int bit=1<<shot;
        string? still=null;
        if(t>.81f&&(lateShots&bit)==0){lateShots|=bit;still="out";}
        else if(t>.49f&&(openingShots&bit)==0){openingShots|=bit;still="sky";}
        else if(t>.18f&&(earlyShots&bit)==0){earlyShots|=bit;still="in";}
        if(still==null)return;
        using var image=GetViewport().GetTexture().GetImage();
        RequireProfile(image.SavePng($"{captureDir}/{still}-{shot}.png")==Error.Ok,"intro still");
    }
    private void FlyOver(int shot,float t,float dt=0){
        var flight=Flights[shot];
        if(shot!=openingShot){
            openingShot=shot;
            weatherClock=0;
            if(world!=flight.Region)Enter(flight.Region);
            actor.Visible=shot==4;
            cam.Attributes=null;cam.HOffset=0;cam.Fov=flight.Fov;cam.Far=270;
            if(shot==4&&!muted&&musicLevel>0){restAccent.VolumeDb=-20+20*Log10(musicLevel/8f);restAccent.Play();}
        }
        Vector3 eye=flight.From.BezierInterpolate(flight.Through,flight.Toward,flight.To,t);
        Vector3 focus=flight.Focus.Lerp(flight.Horizon,Mathf.SmoothStep(0,1,t));
        if(shot==4){
            ShowFox(dt);
            eye+=actor.Position;
            eye.Y=Max(eye.Y,Height(eye.X,eye.Z)+.38f);
            focus+=actor.Position+Vector3.Up*((Featured.Size-1)*.84f*(1-t));
            cam.HOffset=0;
        }
        cam.Fov=flight.Fov-4*t;
        cam.Position=eye;
        cam.LookAt(focus);
        if(introTest)RequireProfile(cam.Position.IsFinite()&&eye.Y>Max(.31f,Height(eye.X,eye.Z)),"opening camera clearance");
    }

    private void TestIntroReturn(){
        RequireProfile(choosing&&!settings&&!journal&&!demo&&world==introWorld&&actor.Visible,"fox selection after intro");
        if((openingShots&earlyShots&lateShots)==31){
            using var image=GetViewport().GetTexture().GetImage();
            RequireProfile(image.SavePng($"{captureDir}/selection.png")==Error.Ok,"fox selection image");
            GD.Print($"Ember test: five camera paths in {IntroTime:F2}s, automatic fox selection OK.");
            // Repeat from a non-default world, with an existing fox and journal.
            Enter(2);fox=2;OpenDen(false);
            names[Featured.Id]="Étoile";language=2;memories=0x1007fff;
            StartIntro();
            using var key=new InputEventKey{Keycode=Key.Escape,Pressed=true};
            RequireProfile(SkipIntro(key)&&!Intro&&choosing&&world==2,"escape to selection");
            StartIntro();
            using var pad=new InputEventJoypadButton{ButtonIndex=JoyButton.A,Pressed=true};
            RequireProfile(SkipIntro(pad)&&!Intro&&choosing&&world==introWorld,"controller skip to selection");
            StartIntro();
            using var mouse=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};
            RequireProfile(SkipIntro(mouse)&&!Intro&&choosing&&world==introWorld,"mouse skip to selection");
            RequireProfile(world==2&&fox==2&&preview==fox&&language==2&&names[Featured.Id]=="Étoile"
                &&memories==0x1007fff,"journal after intro");
            GD.Print("Ember test: cold start, saved world, fox, name, language and memories OK.");
            GD.Print("Ember test: keyboard, controller and mouse skip to fox selection OK.");
            Finish();
        }else{GD.PushError("Missing opening shots");Finish(1);}
    }
}

public partial class Hud
{
    private ImageTexture? studioMark;
    private void StudioSeal(float x,float y,float a){
        if(studioMark==null){
            using var image=Image.LoadFromFile("res://Data/kodefoxx.jpg");
            image.GenerateMipmaps();
            studioMark=ImageTexture.CreateFromImage(image);
        }
        DrawCircle(new(x,y),63,Fade(new Color("191919"),a),true,-1,true);
        DrawArc(new(x,y),63,0,Tau,96,Fade(new Color("eeac70"),a*.9f),1.6f,true);
        DrawTextureRectRegion(studioMark,new Rect2(x-39,y-47,78,94),new Rect2(113,64,234,282),Fade(Colors.White,a));
    }
    private void IntroScreen(){
        float t=Game.IntroTime,local=t%4;
        float gate=1-Mathf.SmoothStep(0,.54f,Min(local,4-local));
        var ink=new Color("071719");
        float bar=h*.073f;
        DrawRect(new Rect2(0,0,w,bar),ink);
        DrawRect(new Rect2(0,h-bar,w,bar),ink);
        if(t<4)DrawRect(new Rect2(0,0,w,h),Fade(ink,gate));
        if(t<4||t>=16){
            float k=t<4?1-Mathf.SmoothStep(3.12f,3.91f,local):Mathf.SmoothStep(1.37f,2.32f,local);
            DrawRect(new Rect2(0,bar,w,h-2*bar),Fade(ink,.44f*k));
            for(int j=0;j<39;j++){
                float seed=j*17.53f;
                Vector2 pos=new(cx+.44f*w*Sin(seed+.042f*t),cy+h*(.38f*Cos(seed*3)-.047f*(local-2)));
                float pulse=.55f+.4f*Cos(j+2*t);
                DrawCircle(pos,2.4f+pulse*4,Fade(Gold,.085f*k*pulse),true,-1,true);
                DrawCircle(pos,.6f+pulse*1.6f,Fade(Gold,k*pulse),true,-1,true);
            }
            float y=cy+12*(1-k)+(t<4?25:0);
            if(t<4)StudioSeal(cx,y-161,k*Mathf.SmoothStep(0,1.3f,t));
            Text("ember",cx,y+40,148,Fade(Paper,k),true,true);
            for(int s=-1;s<=1;s+=2)Line(new(cx+18*s,y+85),new(cx+(18+137*k)*s,y+85),Fade(Gold,k*.8f),1.6f);
            Gem(cx,y+85,8,Fade(Gold,k),true);
            if(t<4)Text("made by codex & KodeFoxx",cx,y+137,26,Fade(Paper,k),true);
            else Text("Vijf werelden om tot rust te komen",cx,y+136,24,Fade(Paper,Mathf.SmoothStep(1.91f,2.62f,local)),true);
        }
        if(t>=4)DrawRect(new Rect2(0,0,w,h),Fade(ink,gate));
        ControlBadge("Esc",PadGlyph.A,"Overslaan",w-204,h-bar*.5f+7,51);
    }
}
