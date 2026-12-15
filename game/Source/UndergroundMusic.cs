using Godot;
using System;
using System.Buffers.Binary;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // The five natural chambers share the eight-bar progression and the
    // transport of their outdoor score (tools/score.mjs). The foundry has
    // its own suspended A minor part, at half the Koperwoud pulse.
    private static readonly float[] deepBeat=[.86f,.755f,1.055f,.928f,1.12f,1.51f];
    private static readonly int[][] deepBass=[
        [38,35,31,33,35,30,31,33],
        [33,29,36,31,33,29,26,28],
        [39,34,32,36,32,39,41,34],
        [41,36,38,34,31,33,34,36],
        [40,35,37,33,30,35,33,35],
        [33,33,29,29,36,36,31,28]
    ];
    private static readonly int[][] deepVoices=[
        [54,57,50,52,54,52,57,52],
        [52,48,55,50,52,57,53,52],
        [58,53,51,55,51,58,56,53],
        [57,55,53,50,53,52,57,55],
        [56,54,52,56,54,51,52,54],
        [52,59,57,52,55,59,57,52]
    ];
    private readonly AudioStreamWav?[] deepScore=new AudioStreamWav?[7];
    private AudioStreamPlayer? deepMusic,mineReply;
    private float heardMineEcho;

    private static AudioStreamWav RenderDeepMusic(int index){
        const int rate=12000;
        bool reply=index==6;
        bool mine=index>=5;
        float beat=reply?.48f:deepBeat[index];
        // The small den absorbs bright partials. Ice and quartz sustain
        // brighter overtones, while the sea cave carries a longer answer.
        float depth=index switch{0=>152,1=>257,2=>489,3=>615,4=>329,_=>752};
        float reflection=index switch{0=>.117f,1=>.198f,2=>.264f,3=>.318f,4=>.471f,_=>.381f};
        int frames=(int)Round(rate*beat*(reply?7:32));
        var left=new float[frames];
        var right=new float[frames];
        // A small sine table keeps first-entry rendering cheap. Each partial
        // has its own phase; a slow detuned pair opens into the stereo field.
        const int period=8192;
        var sine=new float[period];
        for(int i=0;i<period;i++)sine[i]=Sin(Tau*i/period);
        float Osc(double p)=>sine[(int)p&(period-1)];
        void Tone(float at,int key,float beats,float gain,float pan,bool bell=false){
            int start=(int)Round(rate*beat*at);
            int span=(int)Round(rate*beat*beats);
            double step=period*440.0/rate*Math.Pow(2,(key-69)/12.0);
            float l=gain*Sqrt(.5f-.5f*pan),r=gain*Sqrt(.5f+.5f*pan);
            double offset=period*(.15+.03*(key%7));
            for(int i=0;i<span;i++){
                int j=(start+i)%frames;
                float u=(float)i/span;
                double phase=i*step;
                float envelope=bell?Min(1,i/(.041f*rate))*Square(1-u)*(1-u):Square(Osc(u*period*.5));
                float brightness=bell?Square(1-u):envelope;
                float modulation=Osc(phase*2.002+offset)*brightness*depth;
                float body=Osc(phase+modulation)+.15f*brightness*Osc(phase*(bell?3.018:2.001));
                float voice=Osc(phase*1.0021+offset+.42*modulation);
                left[j]+=l*envelope*(body+.31f*voice);
                right[j]+=r*envelope*(body+.31f*Osc(phase*.9987-offset+.67*modulation));
            }
        }
        if(reply){
            // A soft answer from the far wall, leaving room for the fox call.
            Tone(.39f,76,3.8f,.42f,-.41f,true);
            Tone(1.37f,71,4.2f,.34f,.45f,true);
            Tone(2.64f,69,4.25f,.31f,-.09f,true);
        }else{
            for(int bar=0;bar<8;bar++){
                int bass=deepBass[index][bar],air=deepVoices[index][bar];
                float at=bar*4,side=bar%2==0?1:-1;
                Tone(at-1+32,bass,6.1f,.33f,side*.11f);
                Tone(at+.19f,bass+12,4.8f,.14f,-side*.37f);
                Tone(at-.38f+32,air,5.08f,.17f,side*.58f);
                if(mine){
                    Tone(at+.14f,bass+19,2.4f,.103f,-.21f,true);
                    if(bar%3!=1)Tone(at+2.56f,bass+24,1.92f,.072f,.33f,true);
                }else if((bar+index)%3==0){
                    Tone(at+.86f,air+12,3.12f,.113f,side*.63f,true);
                    Tone(at+1.94f,bass+24,2.64f,.068f,-side*.43f,true);
                }
            }
            if(mine){
                // A glassy descending answer to each long silence.
                ReadOnlySpan<(float at,int key)> melody=[
                    (1.32f,69),(2.81f,76),(4.18f,71),(5.62f,69),
                    (9.17f,72),(10.53f,69),(13.1f,64),
                    (17.36f,67),(18.13f,72),(19.81f,76),(22.44f,71),
                    (25.38f,74),(27.11f,69),(29.42f,64)];
                foreach(var (at,key) in melody)
                    Tone(at,key,3.4f,.182f,.46f*Sin(at*1.94f),true);
            }
        }
        // Cross-channel reflections wrap with the release tails. The short
        // call response is a one-shot, so its start stays silent.
        int lag=(int)(rate*reflection);
        float peak=.001f;
        for(int i=0;i<frames;i++)peak=Max(peak,Max(Abs(left[i]),Abs(right[i])));
        float scale=32760*.51f/peak;
        var data=new byte[frames*4];
        for(int i=0;i<frames;i++){
            float a=left[i],b=right[i];
            if(!reply){
                a+=.21f*right[(i+frames-lag)%frames];
                b+=.19f*left[(i+frames-lag*2)%frames];
            }
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i*4),(short)Round(scale*a));
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i*4+2),(short)Round(scale*b));
        }
        return new AudioStreamWav{Data=data,Stereo=true,MixRate=rate,LoopEnd=frames,
            Format=AudioStreamWav.FormatEnum.Format16Bits,
            LoopMode=reply?AudioStreamWav.LoopModeEnum.Disabled:AudioStreamWav.LoopModeEnum.Forward};
    }

    private void SetupDeepMusic(Node3D root){
        ClearDeepMusic();
        AudioStreamPlayer Layer(int index){
            var source=new AudioStreamPlayer{Bus=MusicBus,VolumeDb=-80,MaxPolyphony=index==6?2:1,
                Stream=deepScore[index]??=RenderDeepMusic(index)};
            root.AddChild(source);
            return source;
        }
        deepMusic=Layer(Foundry?5:world);
        if(Foundry)mineReply=Layer(6);
        float offset=Foundry?0:Mathf.PosMod(music.GetPlaybackPosition(),deepBeat[world]*32);
        deepMusic.Play(offset);
    }
    private void ClearDeepMusic(){
        // Players are children of the chamber. Only the PCM bank survives.
        deepMusic?.Stop();mineReply?.Stop();
        deepMusic=mineReply=null;heardMineEcho=0;
    }
    private void MixDeepMusic(float dt,float ambient,float song){
        if(deepMusic==null)return;
        bool overlay=settings||journal||photo;
        float dim=(overlay?13:0)+(zen?12:0)+19*ForestSound+7*Dreaming;
        float target=song-(Foundry?11.2f:16.5f)-dim;
        bool silent=muted||song<=-80;
        float exit=threshold?-80*Ease(.08f,.95f,crossing):0;
        deepMusic.VolumeDb=silent?-80:Min(exit,Smooth(deepMusic.VolumeDb,Max(-80,target),Damp(1.48f,dt)));
        if(mineReply==null)return;
        bool triggered=mineEcho>heardMineEcho+.02f;
        heardMineEcho=mineEcho;
        mineReply.VolumeDb=silent||ambient<=-80?-80:Min(exit,Max(-80,Min(ambient,song)-13-dim));
        if(triggered&&!overlay&&mineReply.VolumeDb>-80)mineReply.Play();
    }
}
