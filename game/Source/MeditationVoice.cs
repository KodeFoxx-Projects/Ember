using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private static readonly StringName GuideBus="Meditation";
    private static readonly string[] GuideLanguages=["nl","en","fr"];
    private static readonly string[] InCues=["nose","rise","soft"],OutCues=["long","fall","lips"];
    private AudioStreamPlayer narrator=null!;
    private int guideLevel=7,spokenLanguage=-1,lastCue=-1;
    private double listeningTime;
    private float guideDuck;

    private void ResetGuide(){
        narrator?.Stop();
        lastCue=-1;listeningTime=0;
    }
    private static AudioStreamOggVorbis GuideClip(int lang,string cue){
        string path=$"res://Data/Guide/{GuideLanguages[lang]}-{cue}.ogg";
        var stream=AudioStreamOggVorbis.LoadFromFile(path)
            ??throw new InvalidOperationException("Missing meditation cue "+path);
        stream.Loop=false;
        return stream;
    }
    private (int Id,string? Cue) GuideMoment(){
        if(BreathFinished)return (0,"done");
        if(GuidedBreath){
            int cycle=(int)(breathElapsed/CurrentBreath.Period);
            int id=cycle*2+(Inhaling?0:1);
            // Follow actual phase crossings, even when a timer starts mid-breath.
            // Leave progressively longer stretches for the music and the fox.
            if(PhaseTime>.45f||breathMinutes>0&&SecondsLeft<=4)return (id,null);
            if(cycle==0)return (id,Inhaling?InCues[pattern]:OutCues[pattern]);
            if(cycle==1||cycle%5==4)return (id,Inhaling?"in":"out");
            return (id,null);
        }
        // Wait for the camera to settle. Changing lenses briefly stays silent.
        if(listeningTime<2)return (-1,null);
        bool second=listeningTime>=24;
        string? cue=meditation switch{
            Meditation.Forest=>second?"far":"forest",
            Meditation.Dream=>second?"warm":"dream",
            Meditation.Petal=>second?"near":"petal",
            Meditation.Flight=>second?"wide":"flight",
            _=>null
        };
        return (second?1:0,cue);
    }
    private void MixGuide(float dt){
        bool active=LiveRest&&!demo&&(GuidedBreath||BreathFinished||meditation!=Meditation.Free);
        bool paused=PauseGuidance||settings||journal||photo;
        bool audible=!muted&&guideLevel>0;
        if(!active&&lastCue<0&&guideDuck<.001f){guideDuck=0;return;}
        if((!active||!audible||spokenLanguage!=language)&&narrator.Playing)narrator.Stop();
        if(!active)lastCue=-1;
        spokenLanguage=language;
        if(narrator.StreamPaused!=paused)narrator.StreamPaused=paused;
        if(audible)narrator.VolumeDb=-12+20*Log10(guideLevel/8f);
        if(active&&!paused){
            listeningTime+=dt;
            var (id,cue)=GuideMoment();
            if(lastCue!=id){
                lastCue=id;
                if(audible&&cue!=null){
                    narrator.Stream=GuideClip(language,cue);
                    narrator.Play();
                }
            }
        }
        bool speaking=narrator.Playing&&!paused&&audible;
        guideDuck=Smooth(guideDuck,speaking?1:0,Damp(speaking?9:1.55f,dt));
    }
}
