using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private Node3D? tongue;
    private AudioStreamPlayer rumble=null!,snore=null!;
    private AudioStreamPlayer music=null!, air=null!, water=null!, bells=null!, river=null!, den=null!;
    private AudioStreamPlayer strings=null!,voice=null!,foley=null!,steps=null!,rainfall=null!;
    private readonly System.Collections.Generic.Dictionary<string,AudioStreamWav> sounds=[];
    private void PlayClip(AudioStreamPlayer player,string clip){
        if(!sounds.TryGetValue(clip,out var wav))sounds[clip]=wav=Sound("Sound/"+clip,false);
        player.Stream=wav;player.PitchScale=1+.047f*Sin(tick*11);player.Play();
    }
    private void Voice(string mood)=>PlayClip(voice,Featured.Id+"-"+mood);
    private void Foley(string kind)=>PlayClip(foley,kind);
    private readonly AudioStreamWav[] notes=new AudioStreamWav[6];
    private AudioStreamWav Sound(string name,bool loop=true){
        var bytes=FileAccess.GetFileAsBytes("res://Data/"+name+".wav");
        return new AudioStreamWav{
            Data=bytes.AsSpan(44).ToArray(),MixRate=24000,Stereo=true,
            Format=AudioStreamWav.FormatEnum.Format16Bits,LoopEnd=(bytes.Length-44)/4,
            LoopMode=loop?AudioStreamWav.LoopModeEnum.Forward:AudioStreamWav.LoopModeEnum.Disabled
        };
    }
    private AudioStreamPlayer Player(string? clip=null){
        var player=new AudioStreamPlayer{VolumeDb=-55};
        AddChild(player);
        if(clip!=null){player.Stream=Sound(clip);player.Play();}
        return player;
    }
    private void Music(){
        if(music==null){
            rumble=Player("Sound/purr");snore=Player("Sound/snore");rainfall=Player("Sound/rain");steps=Player();strings=Player();voice=Player();foley=Player();music=Player();river=Player();den=Player();air=Player("breeze");water=Player("brook");bells=Player();
            for(int i=0;i<6;i++)notes[i]=Sound("bell"+i,false);
        }
        strings.Stream=Sound("Sound/zen"+world);strings.VolumeDb=-75;
        river.Stream=Sound("river"+world);river.VolumeDb=-65;river.Play();
        den.Stream=Sound("den"+world);den.VolumeDb=-65;den.Play();
        music.VolumeDb=-45;music.Stream=Sound("music"+world);music.Play();
    }
    private void MixAudio(float dt){
        float stream=Math.Clamp(1-Height(location.X,location.Y)*.51f,0,1);
        float home=Math.Clamp(1-DistanceTo(4)/8,0,1);
        float hushed=(zen?38:0)+(journal||settings?5:0)+(rest>0?18:home*7);
        float Gain(int level)=>muted||level==0?-80:20*Log10(level/8f);
        float song=Gain(musicLevel),ambient=Gain(ambientLevel);
        river.VolumeDb=Smooth(river.VolumeDb,song+(-52+stream*38-(zen?5:hushed)),dt*1.35f);
        den.VolumeDb=Smooth(den.VolumeDb,song+(rest>0?-11:-52+home*40),dt*1.7f);
        music.VolumeDb=Smooth(music.VolumeDb,song+(-10-stream*4-hushed),dt*2);
        water.VolumeDb=Smooth(water.VolumeDb,ambient+(-52+stream*34-hushed),dt*3);
        air.VolumeDb=Smooth(air.VolumeDb,ambient+(world==2?-36:-29)+13*Breeze-.22f*hushed,dt*2);
        rainfall.VolumeDb=Smooth(rainfall.VolumeDb,ambient-66+Rain*(53-16*Snow),dt*2);
        steps.VolumeDb=ambient-22+5*sprint;
        bells.VolumeDb=ambient-11;voice.VolumeDb=ambient-9;foley.VolumeDb=ambient-11;
        rumble.VolumeDb=Smooth(rumble.VolumeDb,ambient+(zen||Meeting?-22+Wash*6-Doze*48:-72),Min(1,dt*3));
        snore.VolumeDb=Smooth(snore.VolumeDb,ambient-72+Doze*54,Min(1,dt*4));
        strings.VolumeDb=Smooth(strings.VolumeDb,song+(zen&&!settings?-8:zen?-16:-69),dt*(zen?1.26f:2.5f));
        if(!zen&&strings.Playing&&strings.VolumeDb< -58)strings.Stop();
    }
    private void Chime(int id){
        bells.Stream=notes[id];bells.Play();
    }
    private MultiMesh scent=null!;
    private ShaderMaterial drift=null!;
    private MultiMeshInstance3D lights=null!;
    private MultiMesh Sparks(int count,Color color){
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor=color,EmissionEnabled=true,Emission=color,EmissionEnergyMultiplier=3.4f};
        var shape=new SphereMesh{Radius=1,Height=2,RadialSegments=6,Rings=3,Material=mat};
        var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shape,InstanceCount=count};
        land.AddChild(new MultiMeshInstance3D{Multimesh=batch,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        return batch;
    }
    private void SetupEffects(){
        Animals();CreateVisitors();SetupDeer();SetupSeason();SetupPond();SetupTracks();SetupRays();
        tongue=Shape(head,"ed8690",Vector3.Zero,new(.03f,.025f,.08f));tongue.Visible=false;
        drift=new ShaderMaterial{Shader=new Shader{Code=FileAccess.GetFileAsString("res://Shaders/drift.gdshader")}};
        drift.SetShaderParameter("snow",world==2);
        drift.SetShaderParameter("tint",new Color(world==2?"cbf9ff":world==1?"ff9641":"ffdd66"));
        var body=new SphereMesh{Radius=1,Height=2,RadialSegments=5,Rings=2,Material=drift};
        var dots=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=body,
            InstanceCount=world==2?620:190,CustomAabb=new Aabb(new(-20,-3,-20),new(40,12,40))};
        for(int i=0;i<dots.InstanceCount;i++)dots.SetInstanceTransform(i,Transform3D.Identity);
        lights=new MultiMeshInstance3D{Multimesh=dots,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        land.AddChild(lights);
        scent=Sparks(68,new Color("ffce63"));
    }
    private void Effects(float dt){
        PondStep(photo?0:dt);
        Wildlife(photo?0:dt);
        Visitors(photo?0:dt);
        lake.SetShaderParameter("clock",tick);
        UpdateDeer(photo?0:dt);
        SeasonStep(photo?0:dt);
        FadePrints();
        lights.Position=actor.Position;
        drift.SetShaderParameter("clock",tick);
        scent.VisibleInstanceCount=Tracking?68:0;
        if(!Tracking)return;
        var to=XZ(Waypoint);

        for(int i=0;i<68;i++){
            float f=Mathf.PosMod(i/68f+tick*.24f,1);
            var p=actor.Position.Lerp(to,f);
            p+=XZ((Waypoint-location).Normalized().Orthogonal()*(.42f*Sin(f*15+tick*.81f)*Sin(PI*f)+.145f*Sin(i*2.39f)));
            p.Y=Max(0,Height(p.X,p.Z))+.53f+.13f*Cos(f*16+tick);
            float size=.054f*(.67f+.33f*Sin(tick*7+i))*(.54f+.46f*f);
            scent.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(Vector3.One*size),p));
        }
    }
}
