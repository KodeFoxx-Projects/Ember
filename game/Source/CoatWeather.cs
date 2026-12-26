using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private static readonly StringName FilmParam=new("surface_water"),PowderParam=new("coat_snow"),
        PuffParam=new("puff");
    private readonly List<Vector3> canopies=[];
    private readonly TrunkGrid canopyGrid=new(6,1.8f);
    private float leafWater,barkWater,coatSnow,shakeDelay,puffAge;
    private bool shookAtRest;
    private MultiMeshInstance3D snowBurst=null!;
    private MultiMesh looseSnow=null!;
    private ShaderMaterial flakeSpray=null!;

    private void SetupCoatWeather(){
        leafWater=barkWater=coatSnow=shakeDelay=0;
        shookAtRest=false;puffAge=-1;
        canopies.Clear();
        foreach(var p in forest)canopies.Add(new(p.X,p.Y,.41f));
        foreach(var site in sites)if(site.Tree)canopies.Add(new(site.Center.X,site.Center.Y,.32f));
        canopyGrid.Build(canopies);
        if(looseSnow==null){
            // Same six-arm crystal as the weather layer. A single time value
            // drives the whole burst, with no transient nodes or CPU particles.
            flakeSpray=new ShaderMaterial{Shader=CachedShader("shower"),RenderPriority=1};
            looseSnow=new MultiMesh{Mesh=new QuadMesh{Material=flakeSpray},
                TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=42,
                CustomAabb=new Aabb(new(-4,-2,-4),new(8,7,8))};
            for(int i=0;i<looseSnow.InstanceCount;i++)looseSnow.SetInstanceTransform(i,Transform3D.Identity);
        }
        snowBurst=new MultiMeshInstance3D{Multimesh=looseSnow,Visible=false,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        land.AddChild(snowBurst);
    }

    // The obstacle list rounds coordinates and includes boulders and shrubs.
    // Sample the original tree instances directly, with a soft canopy edge.
    private float SkyExposure(Vector2 p){
        float exposure=1;
        foreach(var item in canopyGrid.Near(p.X,p.Y)){
            Vector2 trunk=new(item.X,item.Y);
            float radius=item.Z+1.79f;
            exposure=Min(exposure,.14f+.86f*Ease(.76f,radius,p.DistanceTo(trunk)));
        }
        return exposure;
    }
    private static float WaterFilm(float amount,float rain,float uptake,float drying,float dt)=>
        Smooth(amount,rain,Damp(rain>amount?uptake:drying,dt));

    private void WetPlants(float dt){
        float rain=Rain*(1-Snow);
        float drying=.68f+.48f*Breeze+.28f*(1-Nightfall);
        leafWater=WaterFilm(leafWater,rain,1.63f,.143f*drying,dt);
        barkWater=WaterFilm(barkWater,rain,.49f,.048f*drying,dt);
        Vector2 film=new(leafWater,barkWater);
        matTree.SetShaderParameter(FilmParam,film);
        matPlant.SetShaderParameter(FilmParam,film);
        matGrass.SetShaderParameter(FilmParam,film);
        season.SetShaderParameter(FilmParam,film);
    }
    private static float SettlePowder(float powder,float snowfall,float rain,float soaked,float motion,float dt){
        float deposit=snowfall*(.115f-.044f*motion);
        float melt=.027f*(1-snowfall)+.31f*rain+.017f*motion;
        return Math.Clamp(powder+dt*(deposit-melt),0,1)*Exp(-dt*soaked*5);
    }
    private void CoatWeather(float dt){
        float weather=Underground||Rain<=0?0:Rain*SkyExposure(location);
        float snow=weather*Snow,rain=weather-snow;
        float water=Max(swim,fallContact);
        wetFur=WaterFilm(wetFur,Max(.91f*rain+.14f*snow,water),2.8f,shake>0?1.54f:.095f,dt);
        coatSnow=SettlePowder(coatSnow,snow,rain,water,Ease(.38f,6f,speed),dt);
        if(puffAge<0)return;
        puffAge+=dt;
        if(puffAge>=1.32f||Underground){puffAge=-1;snowBurst.Visible=false;return;}
        flakeSpray.SetShaderParameter(PuffParam,puffAge);
    }
    private void ShakePowder(float dt){
        if(dt<=0)return;
        if(!zen)shookAtRest=false;
        shakeDelay=Max(0,shakeDelay-dt);
        if(coatSnow<.67f||shakeDelay>0||shake>0||drenched>0||swim>.08f||Underground||
            lift>0||coil>0||impact>0||act>0||calling>0||rest>0||speed>4.5f||Meeting)return;
        // Never interrupt guided breathing, a landing or a scripted close-up.
        if(zen&&(!LiveRest||arranged||shookAtRest||zenAge<3||GuidedBreath||meditation!=Meditation.Free||
            take.Kind is not (Moment.Listen or Moment.ValleyView or Moment.Twilight or Moment.Above)))return;
        shookAtRest=zen;
        shakeDelay=21+5*Sin(tick*.83f);
        shake=.89f;puffAge=0;
        looseSnow.VisibleInstanceCount=18+DetailLevel*12;
        snowBurst.Transform=actor.Transform;
        flakeSpray.SetShaderParameter(WeatherParam,new Vector4(WindDir.X*Breeze,WindDir.Y*Breeze,coatSnow,Nightfall));
        flakeSpray.SetShaderParameter(PuffParam,0f);
        snowBurst.Visible=true;
        coatSnow*=.13f;
    }
}
