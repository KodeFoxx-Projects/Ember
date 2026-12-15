using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private int forecast;
    private static readonly string[] Forecasts=["Automatisch","Regenbui","Sneeuwval","Sterrennacht","Zonlicht"];
    // Benchmarks use the same downpour in every trial, independent of user preferences.
    private int ActiveForecast=>benchmark?1:forecast;
    private float Snow=>ActiveForecast==2?1:ActiveForecast==0&&world==2?Nightfall:0;
    private float savedSky;
    private void ChangeForecast(int step){
        forecast=(forecast+step+Forecasts.Length)%Forecasts.Length;
        lightAt=-1;WeatherStep(0);
        if(!settings&&!choosing&&!zen)Say("Weer",Forecasts[forecast],1.7f);
    }
    private float Breeze, Rain, Nightfall;
    private Vector2 WindDir=Vector2.Right, windTravel;
    private Vector3 sunDisk,moonDisk;
    private float weatherClock, lightAt, fallDistance;
    private ShaderMaterial shower=null!;
    private MultiMeshInstance3D rainLayer=null!;
    private static readonly StringName WeatherParam=new("weather"), FlowParam=new("flow"),
        DiskParam=new("sun"), MoonParam=new("moon"), DarknessParam=new("darkness"),
        LightTintParam=new("light_tint"), DetailParam=new("detail"), RainTravelParam=new("travel");

    private void SetupWeather(){
        if(benchmark||capturing&&!demo)weatherClock=0;
        fallDistance=0;lightAt=-1;
        windTravel=Vector2.Zero;
        SetupShoreline();
        shower=new ShaderMaterial{Shader=new Shader{Code=FileAccess.GetFileAsString("res://Shaders/shower.gdshader")},
            RenderPriority=1};

        var drops=new MultiMesh{Mesh=new QuadMesh{Material=shower},
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=2700,
            CustomAabb=new Aabb(new(-14,-9,-14),new(28,18,28))};
        for(int i=0;i<drops.InstanceCount;i++)drops.SetInstanceTransform(i,Transform3D.Identity);
        rainLayer=new MultiMeshInstance3D{Multimesh=drops,Visible=false,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        land.AddChild(rainLayer);
        WeatherStep(0);
    }

    // Tiny, circular height profile for reflections of trees outside the screen.
    // Visible terrain is still sampled from the actual colour/depth buffers.
    private void SetupShoreline(){
        const int width=512;
        var profile=new byte[width*4];
        var center=LakeCenter;
        foreach(var p in forest){
            var delta=p-center;
            float d=delta.Length();
            if(d<9||d>42)continue;
            float h=Height(p.X,p.Y);
            float seed=.5f+.5f*Sin(p.X*17+p.Y*29);
            int bearing=(int)Round(delta.Angle()*width/Tau);
            int spread=(int)Ceiling((1.1f+seed)*width/(Tau*d));
            for(int j=-spread;j<=spread;j++){
                int slot=((width+bearing+j)%width)*4;
                float crown=1-Abs(j)/(spread+1f);
                float top=(h+2.6f+(4.5f+2*seed)*crown)/d;
                byte height=(byte)(Mathf.Clamp(top,0,1)*255);
                if(height<=profile[slot])continue;
                profile[slot]=height;
                profile[slot+1]=(byte)(seed*255);
                profile[slot+2]=(byte)(crown*255);
                profile[slot+3]=255;
            }
        }
        using var img=Image.CreateFromData(width,1,false,Image.Format.Rgba8,profile);
        lake.SetShaderParameter("tree_line",ImageTexture.CreateFromImage(img));
        lake.SetShaderParameter("lake_center",center);
        lake.SetShaderParameter("canopy",new Color(world switch{
            1=>"cb6430",2=>"8bbed4",3=>"e1879f",4=>"be9a4f",_=>"839642"}));
    }

    private void WeatherStep(float dt){
        weatherClock+=dt;
        float t=weatherClock;
        float storm=t%122;
        float squall=ActiveForecast switch{1 or 2=>1,0=>Ramp(storm,7,18,34,48),_=>0};
        Rain=ActiveForecast switch{1 or 2=>.94f,0=>Ramp(storm,12,19,32,42)*(.91f+.08f*Sin(.33f*t+world)),_=>0};
        float gust=Sin(.72f*t+world)*Sin(.18f*t+world);
        Breeze=Mathf.Clamp(.3f+.12f*Sin(.21f*t)+.18f*gust+.41f*squall,0,1);
        WindDir=Vector2.FromAngle(.36f+world*.85f+.31f*Sin(.057f*t)+.13f*Sin(.21f*t));
        // Integrate speed rather than multiplying a changing wind by elapsed time.
        windTravel+=WindDir*((.17f+Breeze)*dt);
        float phase=ActiveForecast switch{3=>PI,4=>0,_=>Tau*t/326+(world==2?PI:0)};
        float altitude=Cos(phase);
        Nightfall=1-Ease(-.47f,.37f,altitude);
        var weather=new Vector4(WindDir.X*Breeze,WindDir.Y*Breeze,Rain,Nightfall);
        season.SetShaderParameter(WeatherParam,weather);
        lake.SetShaderParameter(WeatherParam,weather);
        lake.SetShaderParameter("snowfall",Snow);
        lake.SetShaderParameter(FlowParam,windTravel);
        rainLayer.Visible=Rain>.005f;
        if(rainLayer.Visible){
            float snow=Snow;
            fallDistance+=dt*(8.1f-6.86f*snow);
            rainLayer.Position=cam.GlobalPosition;
            rainLayer.Multimesh.VisibleInstanceCount=(int)((1290+705*DetailLevel)*(.56f+.44f*Rain));
            shower.SetShaderParameter("snowfall",snow);
            shower.SetShaderParameter(WeatherParam,weather);
            shower.SetShaderParameter(RainTravelParam,new Vector3(windTravel.X,fallDistance,windTravel.Y));
        }
        // Quantize only the slow sky and lighting changes. No time passes during photo mode.
        if(Abs(t-lightAt)<.088f)return;
        lightAt=t;
        float heading=Atan2(firstSun.X,-firstSun.Z);
        float sweep=.68f*Sin(phase);
        float rise=firstSun.Y/Sqrt(1-firstSun.Y*firstSun.Y);
        Vector3 Orb(float azimuth,float y)=>new Vector3(Sin(azimuth),y,-Cos(azimuth)).Normalized();
        sunDisk=Orb(heading+sweep,(world==2?.235f:rise)*altitude);
        moonDisk=Orb(heading-sweep,-(world==2?rise:.32f)*altitude);
        sun=sunDisk.Lerp(moonDisk,Nightfall).Normalized();
        float afterglow=1-Ease(.02f,.55f,Abs(altitude));
        var daylight=world==2?new Color("ffe6ce"):firstLight;
        var moonlight=world==2?firstLight:new Color("a6caff");
        var tint=daylight.Lerp(new Color("ff9965"),afterglow).Lerp(moonlight,Nightfall);
        tint=tint.Lerp(new Color("c6d9eb"),squall*.66f);
        keyLight.LookAtFromPosition(new Vector3(sun.X,.34f+.12f*Abs(altitude),sun.Z)*56,Vector3.Zero);
        keyLight.LightColor=tint;
        keyLight.LightEnergy=(2.03f-1.26f*Nightfall)*(1-.42f*afterglow)*(1-.54f*squall);
        var dayFog=world==2?new Color("c2d8e6"):firstFog;
        var nightFog=world==2?firstFog:new Color("4a608e");
        var fog=dayFog.Lerp(new Color("ec9b88"),afterglow*.83f).Lerp(nightFog,Nightfall);
        atmosphere.FogLightColor=fog.Lerp(new Color("94abc4"),squall*.44f);
        atmosphere.FogLightEnergy=.95f-.66f*Nightfall;
        atmosphere.FogDepthEnd=(world==1?108:168)*(1-.34f*squall);
        atmosphere.AmbientLightColor=new Color("b2cced").Lerp(new Color("91b5fe"),Nightfall);
        atmosphere.AmbientLightEnergy=.54f-.11f*Nightfall+.08f*squall;
        skyMaterial.SetShaderParameter(WeatherParam,new Vector4(windTravel.X,windTravel.Y,squall,Nightfall));
        skyMaterial.SetShaderParameter(DiskParam,sunDisk);
        skyMaterial.SetShaderParameter(MoonParam,moonDisk);
        skyMaterial.SetShaderParameter(LightTintParam,tint);
        lake.SetShaderParameter(DiskParam,sunDisk);
        lake.SetShaderParameter(MoonParam,moonDisk);
        lake.SetShaderParameter(LightTintParam,tint);
        lake.SetShaderParameter(DetailParam,(float)DetailLevel);
        season.SetShaderParameter(DiskParam,sun);
        foreach(var mat in materials.Values){
            mat.SetShaderParameter(DiskParam,sun);
            mat.SetShaderParameter(DarknessParam,Nightfall);
        }
    }
}
