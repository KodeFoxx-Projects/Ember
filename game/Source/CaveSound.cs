using Godot;
using System;
using System.Buffers.Binary;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private static readonly StringName CaveBus=new("Cave");
    private AudioStreamPlayer3D? trickle,drips;
    private readonly AudioStreamPlayer?[] bellVoices=new AudioStreamPlayer?[3];
    private readonly AudioStreamWav?[] dropsBank=new AudioStreamWav?[5],fallsBank=new AudioStreamWav?[2];
    private int dropIndex;
    private int heardDrops;
    private static AudioStreamWav DropNote(int variant){
        // A short impact and a rising air-bubble resonance. A second softer
        // resonance decays in the same mono sample, before spatial reverb.
        const int hz=24000;
        var pcm=new byte[hz];
        var random=new Random(412+variant);
        float phase=0,air=0;
        for(int i=0;i<pcm.Length/2;i++){
            float t=(float)i/hz;
            air+=.39f*((random.NextSingle()*2-1)-air);
            phase+=Tau*(398+variant*126+(690-65*variant)*(1-Exp(-(35+variant*17)*t)))/hz;
            float hit=air*Exp(-130*t);
            float pitch=(Sin(phase)+.22f*Sin(phase*1.98f))*Exp(-(17+variant*5)*t)*(1-Exp(-241*t));
            float echo=Sin(phase*.61f)*.16f*Exp(-13*t);
            float signal=(hit+.64f*pitch+echo)*Min(1,t*1300)*Min(1,(.5f-t)*30);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i,2),(short)(Math.Clamp(signal,-1,1)*20000));
        }
        return new AudioStreamWav{Data=pcm,MixRate=hz,Format=AudioStreamWav.FormatEnum.Format16Bits};
    }
    // Independent low water roar and spray bands with a wrapped overlap.
    private static AudioStreamWav FallLoop(bool sea){
        const int rate=24000,count=rate*7,lap=rate/4;
        var rng=new Random(sea?8421:9614);
        var wave=new float[count];
        float low=0,mid=0,high=0;
        for(int i=0;i<count+lap;i++){
            float noise=rng.NextSingle()*2-1;
            low+=.032f*(noise-low);mid+=.19f*(noise-mid);high+=.66f*(noise-high);
            float t=Tau*i/count;
            float power=.79f+.09f*Sin(3*t)+.06f*Sin(7*t+Cos(5*t))+.04f*Sin(23*t);
            float value=power*(low*(sea?1.38f:.36f)+(mid-low)*.68f+(high-mid)*(.15f+.05f*Cos(13*t)));
            if(i<count)wave[i]=value;
            else{
                float a=(i-count)*PI/(2*lap);
                wave[i-count]=value*Cos(a)+wave[i-count]*Sin(a);
            }
        }
        var pcm=new byte[count*2];
        for(int i=0;i<count;i++)BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i*2,2),(short)(Math.Clamp(wave[i],-1,1)*29000));
        return new AudioStreamWav{Data=pcm,MixRate=rate,Format=AudioStreamWav.FormatEnum.Format16Bits,
            LoopMode=AudioStreamWav.LoopModeEnum.Forward,LoopEnd=count};
    }
    private void SetupCaveSound(Node3D root){
        if(AudioServer.GetBusIndex(CaveBus)<0)
            Bus(CaveBus,new AudioEffectReverb{RoomSize=.82f,Damping=.39f,Wet=.34f,Dry=.94f});
        voice.Bus=CaveBus;
        if(EchoChamber){
            for(int i=0;i<bellVoices.Length;i++){
                var bell=new AudioStreamPlayer{Bus=CaveBus,Stream=notes[1+i*2],MaxPolyphony=2,VolumeDb=-80};
                root.AddChild(bell);bellVoices[i]=bell;
            }
        }
        AudioStreamPlayer3D Source(AudioStream sound){
            var player=new AudioStreamPlayer3D{Bus=CaveBus,Position=CaveWaterSource,Stream=sound,VolumeDb=-80,
                UnitSize=4.5f,MaxDistance=36,MaxDb=-10,MaxPolyphony=3};
            root.AddChild(player);
            return player;
        }
        heardDrops=CaveDripCount;
        for(int i=0;i<dropsBank.Length;i++)dropsBank[i]??=DropNote(i);
        drips=Source(dropsBank[0]!);
        if(world is 3 or 4){
            trickle=Source(fallsBank[world-3]??=FallLoop(world==4));
            trickle.PitchScale=world==4?.91f:1.13f;
            trickle.Play();
        }
    }
    private void MixCave(float dt,float ambient){
        if(drips==null)return;
        bool paused=journal||settings||photo||PauseGuidance;
        float gain=ambient-(paused?13:zen?4:0);
        if(EchoChamber){
            foreach(var bell in bellVoices){
                bell!.VolumeDb=ambient<=-80?-80:gain-11;
                if(bell.StreamPaused!=paused)bell.StreamPaused=paused;
            }
        }
        if(trickle!=null){
            float target=gain-(world==4?14:21)+4*fallContact+1.35f*Sin(.79f*caveSeconds);
            trickle.VolumeDb=ambient<=-80?-80:Smooth(trickle.VolumeDb,target,Damp(3,dt));
        }
        drips.VolumeDb=gain-(world==2?16:19);
        if(CaveDripCount==heardDrops||paused)return;
        heardDrops=CaveDripCount;
        drips.Position=CaveDropPoint;
        dropIndex=(dropIndex+1+(int)(caveSeconds*17)%4)%dropsBank.Length;
        drips.Stream=dropsBank[dropIndex];
        drips.PitchScale=(world==2?1.39f:world==3?1.08f:.81f)+.115f*Sin(heardDrops*2.39f);
        if(ambient>-80)drips.Play();
    }
}
