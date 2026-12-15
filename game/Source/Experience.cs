using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private AudioStreamPlayer music=null!, air=null!, water=null!, bells=null!, river=null!, den=null!;
    private AudioStreamPlayer strings=null!,voice=null!,foley=null!;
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
            strings=Player();voice=Player();foley=Player();music=Player();river=Player();den=Player();air=Player("breeze");water=Player("brook");bells=Player();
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
        air.VolumeDb=Smooth(air.VolumeDb,ambient+(world==2?-39:-24-hushed),dt*2);
        bells.VolumeDb=ambient-11;voice.VolumeDb=ambient-9;foley.VolumeDb=ambient-11;
        strings.VolumeDb=Smooth(strings.VolumeDb,song+(zen&&!settings?-8:zen?-16:-69),dt*(zen?1.26f:2.5f));
        if(!zen&&strings.Playing&&strings.VolumeDb< -58)strings.Stop();
    }
    private void Chime(int id){
        bells.Stream=notes[id];bells.Play();
    }
    private MultiMesh lights=null!,scent=null!;
    private MultiMesh Sparks(int count,Color color){
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor=color,EmissionEnabled=true,Emission=color,EmissionEnergyMultiplier=3.4f};
        var shape=new SphereMesh{Radius=1,Height=2,RadialSegments=6,Rings=3,Material=mat};
        var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shape,InstanceCount=count};
        land.AddChild(new MultiMeshInstance3D{Multimesh=batch,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        return batch;
    }
    private void SetupEffects(){
        Animals();CreateVisitors();
        lights=Sparks(world==2?620:190,new Color(world==2?"cbf9ff":world==1?"ff9641":"ffdd66"));
        scent=Sparks(68,new Color("ffe6a2"));
    }
    private void Effects(float dt){
        Wildlife(photo?0:dt);
        Visitors(photo?0:dt);
        lake.SetShaderParameter("clock",tick);
        for(int i=0;i<lights.InstanceCount;i++){
            float r=2+(i*3.23f)%17,a=i*2.39f,rate=world==2?-.97f:.21f;
            float x=location.X+r*Cos(a)+.46f*Sin(tick*.53f+i);
            float z=location.Y+r*Sin(a)+.56f*Cos(tick*.33f+i);
            float y=actor.Position.Y-2+Mathf.PosMod(7.312f*i+tick*rate,10);
            float size=world==2?.019f:.013f+.009f*Sin(tick*2+i);
            lights.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(Vector3.One*size),new Vector3(x,y,z)));
        }
        scent.VisibleInstanceCount=Tracking?68:0;
        if(!Tracking)return;
        var to=places[target];

        for(int i=0;i<68;i++){
            float f=Mathf.PosMod(i/68f+tick*.24f,1);
            var p=actor.Position.Lerp(to,f);
            p.X+=.22f*Sin(f*18-tick*1.6f);
            p.Y=Max(0,Height(p.X,p.Z))+.53f+.13f*Cos(f*16+tick);
            float size=.035f*(.67f+.33f*Sin(tick*7+i))*(.2f+.8f*f);
            scent.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(Vector3.One*size),p));
        }
    }
}
