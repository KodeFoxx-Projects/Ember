using Godot;
using System;
using System.Buffers.Binary;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private static readonly StringName CaveBus=new("Cave");
    private AudioStreamPlayer3D? trickle,drips;
    private AudioStreamWav? dropNote;
    private int heardDrops;
    private static AudioStreamWav DropNote(){
        // A short impact and a rising air-bubble resonance. A second softer
        // resonance decays in the same mono sample, before spatial reverb.
        const int hz=24000;
        var pcm=new byte[hz];
        var random=new Random(412);
        float phase=0,air=0;
        for(int i=0;i<pcm.Length/2;i++){
            float t=(float)i/hz;
            air+=.39f*((random.NextSingle()*2-1)-air);
            phase+=Tau*(625+538*(1-Exp(-61*t)))/hz;
            float hit=air*Exp(-130*t);
            float pitch=(Sin(phase)+.22f*Sin(phase*1.98f))*Exp(-28*t)*(1-Exp(-241*t));
            float echo=Sin(phase*.61f)*.16f*Exp(-13*t);
            float signal=(hit+.64f*pitch+echo)*Min(1,t*1300)*Min(1,(.5f-t)*30);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i,2),(short)(Math.Clamp(signal,-1,1)*20000));
        }
        return new AudioStreamWav{Data=pcm,MixRate=hz,Format=AudioStreamWav.FormatEnum.Format16Bits};
    }
    private void SetupCaveSound(Node3D root){
        if(AudioServer.GetBusIndex(CaveBus)<0)
            Bus(CaveBus,new AudioEffectReverb{RoomSize=.82f,Damping=.39f,Wet=.34f,Dry=.94f});
        AudioStreamPlayer3D Source(AudioStream sound){
            var player=new AudioStreamPlayer3D{Bus=CaveBus,Position=CaveWaterSource,Stream=sound,VolumeDb=-80,
                UnitSize=4.5f,MaxDistance=36,MaxDb=-10,MaxPolyphony=3};
            root.AddChild(player);
            return player;
        }
        heardDrops=CaveDripCount;
        drips=Source(dropNote??=DropNote());
        if(world is 3 or 4){
            trickle=Source(water.Stream);
            trickle.PitchScale=world==4?.78f:1.19f;
            trickle.Play();
        }
    }
    private void MixCave(float dt,float ambient){
        if(drips==null)return;
        bool paused=journal||settings||photo;
        float gain=ambient-(paused?13:zen?4:0);
        if(trickle!=null){
            float target=gain-(world==4?15:23);
            trickle.VolumeDb=ambient<=-80?-80:Smooth(trickle.VolumeDb,target,Damp(3,dt));
        }
        drips.VolumeDb=gain-(world==2?16:19);
        if(CaveDripCount==heardDrops||paused)return;
        heardDrops=CaveDripCount;
        drips.Position=CaveDropPoint;
        drips.PitchScale=(world==2?1.39f:world==3?1.08f:.81f)+.115f*Sin(heardDrops*2.39f);
        if(ambient>-80)drips.Play();
    }
}
