using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // The survey (world 1) is shared with Koperwoud, so the music-world
    // cache cannot be used to decide whether these players should run.
    private AudioStreamPlayer3D[]? streets;
    private readonly float[] streetWait=[0,0];
    private bool streetActive;
    private float streetFade;
    private void PrepareStreets(){
        AudioStreamPlayer3D Source(string id,Vector3 position,float pan,bool loop){
            // Godot handles the camera-relative stereo image. Distances below
            // refer to the fox, so zooming does not trigger or silence a tram.
            var source=new AudioStreamPlayer3D{
                Position=position,Stream=Sound("city-"+id,loop),Bus=AmbienceBus,
                PanningStrength=pan,AttenuationModel=AudioStreamPlayer3D.AttenuationModelEnum.Disabled,
                AttenuationFilterDb=0,VolumeDb=-80
            };
            AddChild(source);
            return source;
        }
        streets??=[
            Source("road",new Vector3(0,12,-198),.32f,true),
            Source("dusk",secrets[4]+Vector3.Up,.43f,true),
            Source("tram",secrets[2]+new Vector3(.25f,1.3f,3.8f),.88f,false),
            Source("bridge",secrets[0]+new Vector3(3.6f,6,0),.88f,false)
        ];
    }

    private static float StreetQuiet(bool below,bool sitting,bool menu)=>
        below?.025f:sitting?.19f:menu?.45f:1;
    private float StreetGain(int layer,Vector2 at,float night,float rain)=>layer switch{
        // The skyline grows louder when leaving the woods for the hill.
        0=>(.035f+.084f*Ease(91,-85,at.Y)+.046f*(1-Ease(5,42,at.DistanceTo(Cairn(3)))))*
            (1-.36f*night)*(1+.22f*rain),
        1=>(.012f+.102f*night)*(1-.9f*rain)*(.58f+.54f*(1-Ease(4,68,at.DistanceTo(Cairn(4))))),
        2=>.31f*(1-Ease(5,57,at.DistanceTo(Cairn(2)))),
        _=>.34f*(1-Ease(6,63,at.DistanceTo(Cairn(0))))
    };
    private void MixStreets(float dt,float ambient){
        bool active=City&&!choosing&&!Intro&&!demo;
        bool audible=active&&ambient>-80;
        if(!audible&&!streetActive)return;
        if(audible&&!streetActive){
            PrepareStreets();
            streetActive=true;
            streetWait[0]=streetWait[1]=0;
        }
        var players=streets!;
        streetFade=ambient<=-80?0:Smooth(streetFade,audible?1:0,Damp(audible?2.8f:9,dt));
        if(!audible&&streetFade<.002f){
            foreach(var p in players)p.Stop();
            streetActive=false;
            return;
        }
        bool pause=journal||settings||photo;
        float quiet=StreetQuiet(Underground,zen||rest>0,pause);
        for(int i=0;i<players.Length;i++){
            var p=players[i];
            // Never index another region's secrets while fading out.
            if(!audible){p.VolumeDb=Max(-80,p.VolumeDb-78*dt);continue;}
            float gain=StreetGain(i,location,Nightfall,Rain);
            if(i>=2){
                ref float wait=ref streetWait[i-2];
                wait-=dt;
                if(gain>.12f&&quiet==1&&wait<=0&&!p.Playing){
                    p.PitchScale=.94f+.12f*GD.Randf();
                    p.VolumeDb=-80;
                    p.Play();
                    wait=(i==2?23:14)+GD.Randf()*17+8*Nightfall;
                }
                if(!p.Playing)continue;
            }else if(!p.Playing)p.Play();
            float target=Max(-80,ambient+20*Log10(Max(.00001f,gain*quiet*streetFade)));
            p.VolumeDb=Smooth(p.VolumeDb,target,Damp(i<2?5:12,dt));
        }
    }

    private void VerifyCitySound(){
        PrepareStreets();
        var sources=streets!;
        for(int i=0;i<4;i++){
            var wav=(AudioStreamWav)sources[i].Stream;
            RequireProfile(wav.MixRate==12000&&!wav.Stereo&&wav.GetLength()>4&&
                (wav.LoopMode==AudioStreamWav.LoopModeEnum.Forward)==(i<2),"city sound "+i);
        }
        RequireProfile(StreetGain(2,Cairn(2),0,0)>.3f&&StreetGain(2,Cairn(0),0,0)==0&&
            StreetGain(3,Cairn(0),0,0)>.3f&&StreetGain(3,Cairn(2),0,0)==0,"city sound distance");
        RequireProfile(StreetGain(1,Cairn(4),1,0)>StreetGain(1,Cairn(4),0,0)*5&&
            StreetGain(0,Cairn(3),1,0)<StreetGain(0,Cairn(3),0,0),"city dusk balance");
        RequireProfile(StreetQuiet(true,false,false)<StreetQuiet(false,true,false)&&
            StreetQuiet(false,true,false)<1,"city hush");
        MixStreets(.1f,0);MixStreets(.1f,-80);
        RequireProfile(!streetActive&&!sources[0].Playing&&!sources[1].Playing,"city mute");
        GD.Print("Ember test: city traffic, dusk, tram, viaduct, rest, cave and mute OK.");
    }
}
