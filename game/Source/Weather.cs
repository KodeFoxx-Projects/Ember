using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private int forecast;
    private static readonly string[] Forecasts=["Automatisch","Regenbui","Sneeuwval","Sterrennacht","Zonlicht"];
    // Benchmarks use the same downpour in every trial, independent of user preferences.
    private int ActiveForecast=>benchmark?1:forecast;
    private const float ForecastBlend=5f;
    private float savedSky,forecastAge,hideUntil;
    private float Shelter, Snow, Gust, leafTime;
    private WeatherFront currentFront,previousFront;
    private const float SolarDay=326;
    // Sample the weather by game time. Returning from a demo or a preset never
    // consumes random numbers or advances the player's sequence of fronts.
    private readonly uint climateSeed=(uint)System.Random.Shared.Next();
    private bool ScriptedSky=>Intro||demo||capturing&&profileTest==null&&!walkTest||benchmark;

    // Keep the solar altitude and azimuth separate. Interpolating a wrapped hour
    // would send the sun all the way around the sky on a quick change of preset.
    private readonly record struct WeatherFront(float Amount,float Ice,float Cloud,Vector2 Orbit){
        public WeatherFront Blend(WeatherFront next,float weight)=>new(
            Mathf.Lerp(Amount,next.Amount,weight),Mathf.Lerp(Ice,next.Ice,weight),
            Mathf.Lerp(Cloud,next.Cloud,weight),Orbit.Lerp(next.Orbit,weight));
    }

    private void ChangeForecast(int step){
        // An interrupted transition starts from the actual displayed sky.
        previousFront=currentFront;
        forecast=(forecast+step+Forecasts.Length)%Forecasts.Length;
        forecastAge=0;
        if(!settings&&!choosing&&!zen)Say("Weer",Forecasts[forecast],1.7f);
    }

    // Integer mixing keeps values stable at a given moment even after long sessions.
    private static float WeatherNoise(uint key){
        unchecked{
            key=(key^(key>>16))*0x7feb352du;
            key=(key^(key>>15))*0x846ca68bu;
            return (key^(key>>16))*(1f/4294967296f);
        }
    }

    private static WeatherFront LocalWeather(float t,int zone,uint seed,Vector2 orbit){
        bool polar=zone==2;
        // The autumn woods catch several shorter fronts. The dunes have long
        // sunny spells. Vary their spacing between days and leave room for cloud
        // to build and dissolve entirely on either side of every boundary.
        int day=(int)Floor(t/SolarDay);
        uint region=unchecked(seed+0x9e3779b9u*(uint)(zone+1));
        uint date=unchecked(region+0x85ebca6bu*(uint)day);
        int count=(zone switch{1=>4,2=>4,4=>2,_=>3})+(WeatherNoise(date)>.6f?1:0);
        float span=SolarDay/count;
        int slot=(int)Floor((t-day*SolarDay)/span);
        float local=t-day*SolarDay-slot*span;
        uint key=unchecked(date+0x27d4eb2du*(uint)(slot+1));
        float phase=WeatherNoise(region^0xda71u)*Tau;
        // Light powder carries through the seams, including a change of day.
        float powder=polar?.145f+.058f*Sin(.18f*t+phase)+.028f*Sin(.61f*t+phase):0;
        float afternoon=Sin(Tau*(slot+.5f)/count);
        float dry=zone switch{1=>.08f,2=>.07f,3=>.24f,4=>.39f,_=>.2f};
        if((slot>0||day>0&&!polar)&&WeatherNoise(key)<dry)
            return new(powder,polar?1:0,powder,orbit);

        float start=9+(.43f*span-8)*WeatherNoise(key^0x21u);
        float length=(zone switch{1=>25,2=>29,4=>16,_=>20})+21*WeatherNoise(key^0x22u);
        float end=Min(span-8,start+length);
        float fade=Min(9,(end-start)*.34f);
        float envelope=Ramp(local,start,start+fade,end-fade,end);
        float cloud=Ramp(local,start-8,start+3,end-3,end+7);
        float power=WeatherNoise(key^0x23u);
        float peak=zone switch{
            1=>.49f+.52f*power+.07f*afternoon,
            2=>.52f+.50f*power-.10f*orbit.X,
            3=>.31f+.54f*power+.08f*afternoon,
            4=>.29f+.51f*power-.1f*afternoon,
            _=>.36f+.57f*power+.095f*afternoon
        };
        // One proper snow squall per polar night, even in a run of mild days.
        if(polar&&slot==0)peak=Max(peak,.9f+.1f*power);
        peak=Min(1,peak);
        float drift=phase+WeatherNoise(key^0x24u)*Tau;
        float pulse=.93f+.048f*Sin(t*.4f+drift)+.022f*Sin(t*.86f+phase);
        float lull=.36f*WeatherNoise(key^0x25u)*Ramp(local-start,8,13,16,22);
        float amount=Mathf.Lerp(powder,peak*pulse*(1-lull),envelope);
        float veil=Mathf.Lerp(powder,.34f+.66f*peak,cloud);
        return new(amount,polar?1:0,veil,orbit);
    }

    private WeatherFront ForecastAt(float t){
        int mode=ActiveForecast;
        var orbit=Vector2.FromAngle(Tau*t/SolarDay+(world==2?PI:City?1.31f:0));
        if(benchmark)return new(.94f,0,1,orbit);
        if(mode==3)return new(0,0,0,Vector2.Left);
        if(mode==4)return new(0,0,0,Vector2.Right);
        if(mode is 1 or 2){
            // Even the selected shower breathes, with quiet spells between bands.
            float lull=.5f+.31f*Sin(forecastAge*.16f)+.19f*Sin(forecastAge*.37f+world);
            float amount=.94f-(mode==1?.59f:.74f)*Ease(12,23,forecastAge)*lull;
            return new(amount,mode==2?1:0,.51f+.49f*amount,orbit);
        }

        if(!ScriptedSky)return LocalWeather(t,world,climateSeed,orbit);
        // Reproducible skies on the guided tour, in stills and in the trailer.
        float band=Floor(t/112);
        float time=t-band*112;
        float seed=band*2.39f+world*1.72f;
        float region=world switch{1=>1,2=>.94f,4=>.62f,_=>.8f};
        float start=band==0?11:15+7*Sin(seed*1.72f);
        float end=start+31+6*Sin(seed+.82f);
        float heavy=band==0?.93f:region*(.74f+.24f*Sin(seed+.49f));
        float pulse=.91f+.058f*Sin(.41f*t+world)+.032f*Sin(.92f*t+seed);
        float core=Ramp(time,start,start+9,end-10,end);
        float cloud=Ramp(time,start-7,start+6,end-5,end+7);
        float late=band%2==0?1:0;
        float passing=late*Ramp(time,65,75,82,97);
        float precipitation=core*heavy*pulse+passing*region*(.32f+.12f*Sin(.32f*t));
        float veil=cloud*(.32f+.68f*heavy)+passing*.54f;
        if(world==2){
            // Polar daylight still carries dry powder. Only the rain preset thaws it.
            float flurry=.15f+.064f*Sin(.22f*t)+.027f*Sin(.71f*t);
            precipitation+=flurry*(1-core);
            veil+=flurry*(1-cloud);
        }
        return new(precipitation,world==2?1:0,veil,orbit);
    }
    private float Breeze, Rain, Nightfall;
    private Vector2 WindDir=Vector2.Right, windTravel;
    private Vector3 sunDisk,moonDisk;
    private float weatherClock, lightAt, fallDistance;
    private ShaderMaterial shower=null!;
    private MultiMesh stormDrops=null!;
    private MultiMeshInstance3D rainLayer=null!;
    private static readonly StringName WeatherParam=new("weather"), FlowParam=new("flow"),
        DiskParam=new("sun"), MoonParam=new("moon"), DarknessParam=new("darkness"),
        LightTintParam=new("light_tint"), DetailParam=new("detail"), RainTravelParam=new("travel"),
        SnowParam=new("snowfall"), ActiveDropsParam=new("active_drops"),LeafFlowParam=new("leaf_flow"),
        HumidityParam=new("humidity"), NightParam=new("night"), ClockParam=new("clock"),
        RipplesParam=new("ripples"), TintParam=new("tint"), SourceParam=new("source"),
        IntensityParam=new("intensity"), AmountParam=new("amount"), ChoosingParam=new("choosing");

    private void SetupWeather(){
        if(benchmark||capturing&&!demo)weatherClock=0;
        fallDistance=leafTime=0;lightAt=-1;
        forecastAge=ForecastBlend;
        Shelter=hideUntil=0;
        windTravel=Vector2.Zero;
        ReadSoil();
        SetupCoatWeather();
        SetupShoreline();
        if(stormDrops==null){
            // The same world-space particle lattice works in every region. Upload
            // the identity transforms in one pass. The shader handles all motion.
            shower=new ShaderMaterial{Shader=CachedShader("shower"),
                RenderPriority=1};
            stormDrops=new MultiMesh{Mesh=new QuadMesh{Material=shower},
                TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=2700,
                CustomAabb=new Aabb(new(-14,-9,-14),new(28,18,28))};
            var transforms=new float[stormDrops.InstanceCount*12];
            for(int i=0;i<transforms.Length;i+=12)transforms[i]=transforms[i+5]=transforms[i+10]=1;
            RenderingServer.MultimeshSetBuffer(stormDrops.GetRid(),transforms);
        }
        rainLayer=new MultiMeshInstance3D{Multimesh=stormDrops,Visible=false,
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
            1=>City?"416765":"cb6430",2=>"8bbed4",3=>"e1879f",4=>"be9a4f",_=>"839642"}));
    }

    private void WeatherStep(float dt){
        if(benchmark&&lightAt<0)leafTime=0;
        weatherClock+=dt;
        float t=weatherClock;
        int detail=DetailLevel;
        forecastAge+=dt;
        currentFront=ForecastAt(t);
        if(!benchmark&&forecastAge<ForecastBlend)
            currentFront=previousFront.Blend(currentFront,Ease(0,ForecastBlend,forecastAge));
        Rain=currentFront.Amount;
        Snow=currentFront.Ice;
        float squall=currentFront.Cloud;
        float altitude=currentFront.Orbit.X;
        Nightfall=1-Ease(-.47f,.37f,altitude);
        // Animals wait for a break to last before venturing out again.
        float retreat=Ease(.30f,.68f,Rain);
        if(benchmark||lightAt<0)Shelter=retreat;
        if(Rain>.48f)hideUntil=t+2.35f;
        if(t<hideUntil)retreat=Max(retreat,Shelter);
        Shelter=Smooth(Shelter,retreat,Damp(retreat>Shelter?1.52f:.33f,dt));
        if(Shelter<.001f&&retreat==0)Shelter=0;

        float windTime=ScriptedSky?t:t+142*WeatherNoise(climateSeed);
        float sweepTime=.63f*windTime+1.67f*Sin(.109f*windTime+world)+world;
        Gust=Ease(.28f,.99f,Sin(sweepTime))*(.64f+.36f*Cos(.29f*windTime+world));
        if(world==1&&!ScriptedSky){
            // A second, slower gust lifts another wave of leaves after the first.
            float trailing=Ease(.24f,1,Sin(.43f*windTime-2.7f));
            Gust+=(1-Gust)*trailing*(.32f+.4f*squall);
        }
        float baseWind=world switch{1=>.25f,2=>.22f,4=>.34f,_=>.18f};
        Breeze=Mathf.Clamp(baseWind+.09f*Sin(.21f*windTime)+(.33f+.13f*squall)*Gust+.38f*squall,0,1);
        WindDir=Vector2.FromAngle(.36f+world*.85f+.53f*Sin(.041f*windTime)+.21f*Sin(.17f*windTime)+.12f*Gust);
        // Integrate speed rather than multiplying a changing wind by elapsed time.
        SoilStep(dt);
        WetPlants(dt);
        windTravel+=WindDir*((.17f+Breeze)*dt);
        leafTime+=dt*(.68f+.61f*Breeze+.28f*Gust);
        float litter=world switch{1=>.46f,3=>.36f,_=>.09f};
        float release=litter+Gust*.46f+Breeze*.24f;
        season.SetShaderParameter(LeafFlowParam,new Vector4(leafTime,release,Gust,detail));
        var weather=new Vector4(WindDir.X*Breeze,WindDir.Y*Breeze,Rain,Nightfall);
        season.SetShaderParameter(WeatherParam,weather);
        lake.SetShaderParameter(WeatherParam,weather);
        lake.SetShaderParameter(SnowParam,Snow);
        lake.SetShaderParameter(FlowParam,windTravel);
        rainLayer.Visible=Rain>.005f;
        if(rainLayer.Visible){
            fallDistance+=dt*(7.1f+Rain*1.12f);
            rainLayer.Position=cam.GlobalPosition;
            float count=(1080+810*detail)*(.15f+.85f*Sqrt(Rain));
            stormDrops.VisibleInstanceCount=(int)Ceiling(count);
            shower.SetShaderParameter(ActiveDropsParam,count);
            shower.SetShaderParameter(SnowParam,Snow);
            shower.SetShaderParameter(WeatherParam,weather);
            shower.SetShaderParameter(RainTravelParam,new Vector3(windTravel.X,fallDistance,windTravel.Y));
        }
        // Quantize only the slow sky and lighting changes. No time passes during photo mode.
        float interval=forecastAge<ForecastBlend&&!benchmark?(detail==0?.04f:.016f):.088f;
        if(Abs(t-lightAt)<interval)return;
        lightAt=t;
        float heading=Atan2(firstSun.X,-firstSun.Z);
        float sweep=(City?.19f:.68f)*currentFront.Orbit.Y;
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
        var nightFog=world==2?firstFog:new Color(City?"584672":"4a608e");
        var fog=dayFog.Lerp(new Color("ec9b88"),afterglow*.83f).Lerp(nightFog,Nightfall);
        atmosphere.FogLightColor=fog.Lerp(new Color("94abc4"),squall*.44f);
        atmosphere.FogLightEnergy=.95f-.66f*Nightfall;
        atmosphere.VolumetricFogDensity=(.0021f+.0017f*afterglow+.0035f*squall)*(1-.32f*Nightfall);
        atmosphere.VolumetricFogAlbedo=new Color("ffeddb").Lerp(new Color("b0cdf7"),Nightfall);
        atmosphere.FogDepthEnd=(City?425:world==1?108:168)*(1-.34f*squall);
        if(City){
            cityWindows?.SetShaderParameter(DarknessParam,Nightfall);
            float lampEnergy=.24f+.7f*afterglow+3.45f*Nightfall;
            foreach(var lamp in cityLanterns)lamp.LightEnergy=lampEnergy;
        }
        atmosphere.AmbientLightColor=new Color("b2cced").Lerp(new Color("91b5fe"),Nightfall);
        atmosphere.AmbientLightEnergy=.54f-.11f*Nightfall+.08f*squall;
        skyMaterial.SetShaderParameter(WeatherParam,new Vector4(windTravel.X,windTravel.Y,squall,Nightfall));
        skyMaterial.SetShaderParameter(HumidityParam,Shelter*(1-Snow)*(1-Ease(.05f,.4f,Rain)));
        skyMaterial.SetShaderParameter(DiskParam,sunDisk);
        skyMaterial.SetShaderParameter(MoonParam,moonDisk);
        skyMaterial.SetShaderParameter(LightTintParam,tint);
        lake.SetShaderParameter(DiskParam,sunDisk);
        lake.SetShaderParameter(MoonParam,moonDisk);
        lake.SetShaderParameter(LightTintParam,tint);
        lake.SetShaderParameter(DetailParam,(float)detail);
        season.SetShaderParameter(DiskParam,sun);
        foreach(var mat in materials.Values){
            mat.SetShaderParameter(DiskParam,sun);
            mat.SetShaderParameter(DarknessParam,Nightfall);
        }
        if(fireTailMat!=null){
            fireTailMat.SetShaderParameter(DiskParam,sun);
            fireTailMat.SetShaderParameter(DarknessParam,Nightfall);
        }
    }
}
