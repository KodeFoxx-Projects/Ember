using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private Node3D? tongue;
    private AudioStreamPlayer rumble=null!,snore=null!;
    private AudioStreamPlayer music=null!, air=null!, water=null!, bells=null!, river=null!, den=null!;
    private AudioStreamSynchronized layers=null!;
    private AudioStream restTheme=null!,restEcho=null!;
    private readonly AudioEffectLowPassFilter tone=new(){CutoffHz=19000};
    private readonly AudioEffectReverb hall=new(){RoomSize=.61f,Damping=.67f,Wet=.025f,Dry=1};
    private static readonly StringName MusicBus="Music",AmbienceBus="Ambience",SfxBus="Sfx";
    private int musicWorld=-1;
    private AudioStreamPlayer strings=null!,restAccent=null!,voice=null!,foley=null!,steps=null!,rainfall=null!;
    private readonly System.Collections.Generic.Dictionary<string,AudioStreamWav> sounds=[];
    private AudioStreamWav ClipFor(string clip){
        if(!sounds.TryGetValue(clip,out var wav))sounds[clip]=wav=Sound("Sound/"+clip,false);
        return wav;
    }
    private void PlayClip(AudioStreamPlayer player,string clip){
        player.Stream=ClipFor(clip);player.PitchScale=1+.047f*Sin(tick*11);player.Play();
    }
    private void Foley(string kind)=>PlayClip(foley,kind);
    private readonly AudioStreamWav[] notes=new AudioStreamWav[6];
    private AudioStreamWav Sound(string name,bool loop=true){
        var bytes=FileAccess.GetFileAsBytes("res://Data/"+name+".wav");
        // score.mjs writes canonical PCM16 WAVs. Count sample frames, not individual channels.
        int channels=BitConverter.ToUInt16(bytes,22),rate=BitConverter.ToInt32(bytes,24);
        return new AudioStreamWav{
            Data=bytes.AsSpan(44).ToArray(),MixRate=rate,Stereo=channels==2,
            Format=AudioStreamWav.FormatEnum.Format16Bits,LoopEnd=(bytes.Length-44)/(2*channels),
            LoopMode=loop?AudioStreamWav.LoopModeEnum.Forward:AudioStreamWav.LoopModeEnum.Disabled
        };
    }
    private AudioStreamPlayer Player(string? clip=null){
        var player=new AudioStreamPlayer{VolumeDb=-55};
        AddChild(player);
        if(clip!=null){player.Stream=Sound(clip);player.Play();}
        return player;
    }
    private static void Bus(StringName name,params AudioEffect[] effects){
        int index=AudioServer.GetBusIndex(name);
        if(index<0){
            index=AudioServer.BusCount;
            AudioServer.AddBus();
            AudioServer.SetBusName(index,name);
        }
        foreach(var effect in effects)AudioServer.AddBusEffect(index,effect);
    }
    private AudioStream? Track(string name,bool optional=false){
        string path="res://Data/"+name;
        if(FileAccess.FileExists(path+".ogg")){
            var ogg=AudioStreamOggVorbis.LoadFromFile(path+".ogg");
            if(ogg==null)throw new InvalidOperationException("Invalid Vorbis track "+name);
            ogg.Loop=true;
            return ogg;
        }
        return optional&&!FileAccess.FileExists(path+".wav")?null:Sound(name);
    }
    private void Music(){
        if(music==null){
            Bus(MusicBus,tone,hall);Bus(AmbienceBus);Bus(SfxBus);
            Bus(GuideBus);narrator=Player();narrator.Bus=GuideBus;
            restAccent=Player();
            rumble=Player();rumble.Stream=Sound("Sound/purr",false);
            snore=Player("Sound/snore");rainfall=Player("Sound/rain");steps=Player();strings=Player();voice=Player();foley=Player();music=Player();river=Player();den=Player();air=Player("breeze");water=Player("brook");bells=Player();
            for(int i=0;i<6;i++)notes[i]=Sound("bell"+i,false);
            foreach(var p in new[]{music,strings,restAccent,river,den})p.Bus=MusicBus;
            foreach(var p in new[]{air,water,rainfall})p.Bus=AmbienceBus;
            foreach(var p in new[]{voice,steps,bells,foley,rumble,snore})p.Bus=SfxBus;
        }
        strings.Stop();restAccent.Stop();
        if(musicWorld==world){strings.Stream=restTheme;return;}
        musicWorld=world;
        restTheme=Track("Sound/zen"+world)!;
        restEcho=Track("Sound/echo"+world,true)??restTheme;
        strings.Stream=restTheme;strings.VolumeDb=-75;
        restAccent.Stream=Track("Sound/harp"+world,true);
        // One mixer start for all five looping streams. Change gains without seeking.
        layers=new AudioStreamSynchronized{StreamCount=5};
        string[] names=["music","Sound/dawn","Sound/dusk","Sound/night","Sound/storm"];
        for(int i=0;i<names.Length;i++){
            var stream=Track(names[i]+world,i>0);
            if(stream!=null)layers.SetSyncStream(i,stream);
            layers.SetSyncStreamVolume(i,i==0?0:-54);
        }
        river.Stream=Sound("river"+world);river.VolumeDb=-65;river.Play();
        den.Stream=Sound("den"+world);den.VolumeDb=-65;den.Play();
        music.VolumeDb=-45;music.Stream=layers;music.Play();
    }
    private void StartRestAccent(float offset){
        if(!LiveRest||restAccent.Stream==null)return;
        restAccent.VolumeDb=-56;
        restAccent.Play(offset);
    }
    private void MixRest(float dt,float song){
        // Both tracks and the shot clock wait together while inspecting the journal or settings.
        bool paused=LiveRest&&(settings||journal||photo||PauseGuidance);
        if(strings.StreamPaused!=paused)strings.StreamPaused=paused;
        if(restAccent.StreamPaused!=paused)restAccent.StreamPaused=paused;
        if(song<=-80)strings.VolumeDb=restAccent.VolumeDb=-80;
        if(paused)return;
        float stringsMix=GuidanceLight*(4.4f*breathWave-2.3f)-ForestSound*27-Dreaming*10-Soaring*3;
        strings.VolumeDb=Smooth(strings.VolumeDb,song+(zen?-8+RestDynamics+stringsMix:-69),dt*(zen?1.26f:2.5f));
        if(!zen&&strings.Playing&&strings.VolumeDb< -58)strings.Stop();
        if(!restAccent.Playing)return;
        if(Intro)return;
        if(!LiveRest){
            restAccent.VolumeDb=Smooth(restAccent.VolumeDb,-72,dt*2.5f);
            if(restAccent.VolumeDb< -58||zen)restAccent.Stop();
            return;
        }
        float rise=take.Kind switch{
            Moment.Snowflake=>7+2*FlakeContact, Moment.Water or Moment.Twilight=>8,
            Moment.Above or Moment.ValleyView=>6, Moment.Moth or Moment.Robin=>4,
            Moment.Drizzle=>3, Moment.Stretch=>2, Moment.Scent=>-4,
            Moment.Nap=>-14, Moment.Listen or Moment.Neighbour=>-6, _=>-2
        };
        float swell=Ramp(Progress,0,.27f,.7f,1);
        float weather=Rain*(4*Snow-3)-1.5f*Breeze;
        float target=song-20+rise*swell+weather+.5f*RestDynamics+2*Sin(.12f*zenAge);
        target+=6*Soaring+3*Macro-11*BreathLight-18*Dreaming-27*ForestSound;
        restAccent.VolumeDb=Smooth(restAccent.VolumeDb,target,Damp(.79f,dt));
    }
    private void MixAudio(float dt){
        float stream=Math.Clamp(1-Height(location.X,location.Y)*.51f,0,1);
        float home=Underground?0:Math.Clamp(1-DistanceTo(4)/8,0,1);
        if(Underground)stream=0;
        float hushed=(zen?38:0)+(journal||settings?5:0)+(rest>0?18:home*7);
        float Gain(int level)=>muted||level==0?-80:20*Log10(level/8f);
        MixGuide(dt);
        float song=Gain(musicLevel)-4*guideDuck,ambient=Gain(ambientLevel)-2*guideDuck;
        MixStreets(dt,ambient);
        float altitude=currentFront.Orbit.X;
        float afterglow=1-Ease(.02f,.55f,Abs(altitude));
        // Orbit.X = cos(t), so positive Y is the descending sun.
        float dawnWeight=afterglow*Ease(-.2f,.45f,-currentFront.Orbit.Y);
        float duskWeight=afterglow*Ease(-.2f,.45f,currentFront.Orbit.Y);
        float deepNight=Ease(.58f,.96f,Nightfall);
        float brightDay=(1-Nightfall)*(1-.5f*Rain);
        float lightMix=Math.Clamp(dawnWeight*1.1f+brightDay*.62f,0,1);
        float nightMix=Math.Clamp(Nightfall*.55f+deepNight*.55f,0,1);
        float hushScore=22*ForestSound+11*Dreaming;
        river.VolumeDb=Smooth(river.VolumeDb,song+(-52+stream*38-(zen?5:hushed))-hushScore,dt*1.35f);
        den.VolumeDb=Smooth(den.VolumeDb,song+(rest>0?-11:-52+home*40)-hushScore,dt*1.7f);
        hushed+=Foundry?28:Underground?7:0;
        music.VolumeDb=Smooth(music.VolumeDb,song-10-stream*4-hushed,dt*2);
        void Layer(int i,float db)=>layers.SetSyncStreamVolume(i,Smooth(layers.GetSyncStreamVolume(i),db,Damp(1.4f,dt)));
        Layer(0,-deepNight*6.5f-Rain*3);
        Layer(1,-44+lightMix*38);
        Layer(2,-44+duskWeight*38);
        Layer(3,-44+nightMix*39);
        Layer(4,-44+Rain*37);
        float colour=Smooth(19000-8400*deepNight-4700*Rain,2900,Dreaming);
        tone.CutoffHz=Smooth(tone.CutoffHz,settings||journal?4200:Underground?Min(colour,5100):colour,Damp(2,dt));
        hall.Wet=Smooth(hall.Wet,.025f+(Underground?.24f:0)+(zen?.086f:0)+Snow*Rain*.047f+.13f*Soaring,Damp(1.5f,dt));
        water.VolumeDb=Smooth(water.VolumeDb,ambient+(-52+stream*34-hushed+38*ForestSound),dt*3);
        air.VolumeDb=Smooth(air.VolumeDb,ambient+(Underground?-53:world==2?-36:-29)+13*Breeze-.22f*hushed+12*ForestSound+6*Soaring,dt*2);
        rainfall.VolumeDb=Smooth(rainfall.VolumeDb,ambient-66+Rain*(53-16*Snow),dt*2);
        steps.VolumeDb=ambient-22+5*sprint;
        bells.VolumeDb=ambient-11;foley.VolumeDb=ambient-11;
        if(Underground)MixDeepMusic(dt,ambient,song);
        if(Underground&&!Foundry)MixCave(dt,ambient);
        MixFoxVoice(dt,ambient);
        snore.VolumeDb=Smooth(snore.VolumeDb,ambient-72+Doze*54,Min(1,dt*4));
        MixRest(dt,song);
    }
    private void Chime(int id){
        bells.Stream=notes[id];bells.Play();
    }
    private MultiMesh scent=null!;
    private ShaderMaterial drift=null!;
    private MultiMeshInstance3D lights=null!;
    private MultiMesh Sparks(int count,Color color,Node3D? parent=null){
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor=color,EmissionEnabled=true,Emission=color,EmissionEnergyMultiplier=3.4f};
        var shape=new SphereMesh{Radius=1,Height=2,RadialSegments=6,Rings=3,Material=mat};
        var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shape,InstanceCount=count};
        (parent??land).AddChild(new MultiMeshInstance3D{Multimesh=batch,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        return batch;
    }
    private void SetupEffects(){
        Animals();CreateVisitors();SetupDeer();SetupSeason();SetupPond();SetupTracks();SetupRays();
        tongue=Shape(head,"ed8690",Vector3.Zero,new(.03f,.025f,.08f));tongue.Visible=false;
        drift=new ShaderMaterial{Shader=CachedShader("drift")};
        drift.SetShaderParameter("snow",world==2);
        drift.SetShaderParameter("tint",new Color(world==2?"cbf9ff":world==1?"ff9641":"ffdd66"));
        var body=new SphereMesh{Radius=1,Height=2,RadialSegments=5,Rings=2,Material=drift};
        var dots=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=body,
            InstanceCount=world==2?620:190,CustomAabb=new Aabb(new(-20,-3,-20),new(40,12,40))};
        for(int i=0;i<dots.InstanceCount;i++)dots.SetInstanceTransform(i,Transform3D.Identity);
        lights=new MultiMeshInstance3D{Multimesh=dots,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        land.AddChild(lights);
        petals=glints=breathLights=null;
        ResetMeditation();
        scent=Sparks(68+robinTrail.Length,new Color("ffce63"));
    }
    private void Effects(float dt){
        PondStep(photo?0:dt);
        GreetingStep(photo?0:dt);
        Wildlife(photo?0:dt);
        Visitors(photo?0:dt);
        lake.SetShaderParameter(ClockParam,tick);
        UpdateDeer(photo?0:dt);
        SeasonStep(photo?0:dt);
        FadePrints();
        lights.Position=actor.Position;
        drift.SetShaderParameter(ClockParam,tick);
        int motes=RobinMotes();
        scent.VisibleInstanceCount=motes+(Tracking?68:0);
        if(!Tracking)return;
        var to=XZ(Waypoint);

        for(int i=0;i<68;i++){
            float f=Mathf.PosMod(i/68f+tick*.24f,1);
            var p=actor.Position.Lerp(to,f);
            p+=XZ((Waypoint-location).Normalized().Orthogonal()*(.42f*Sin(f*15+tick*.81f)*Sin(PI*f)+.145f*Sin(i*2.39f)));
            p.Y=Max(0,Height(p.X,p.Z))+.53f+.13f*Cos(f*16+tick);
            float size=.054f*(.67f+.33f*Sin(tick*7+i))*(.54f+.46f*f);
            scent.SetInstanceTransform(motes+i,new Transform3D(Basis.Identity.Scaled(Vector3.One*size),p));
        }
    }
}
