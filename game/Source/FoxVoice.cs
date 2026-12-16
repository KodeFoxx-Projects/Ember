using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // Keep this stream of random choices independent of weather, visitors and rest shots.
    private readonly Random voiceRandom=new();
    private int lastPhrase=-1,priorPhrase=-1,syllables;
    private float syllableGap;
    private static readonly (string clip,int notes,float gap,float duration)[] Calls=[
        ("call",0,.41f,0),("yip",2,.245f,.173f),("howl",1,0,.91f),
        ("bark",3,.34f,.198f),("chirp",2,.52f,.313f)];
    private float callDuration,voicePitch,voiceBend,voiceLevel,voiceTime,syllableLength;
    private float quietTime,purrWait,afterSnack;
    private bool inWash;

    private void ResetFoxVoice(){
        voice?.Stop();
        rumble?.Stop();
        calling=quietTime=afterSnack=0;
        inWash=false;
    }

    // Each gesture follows the onset and duration of the selected recording.
    private void Voice(string mood){
        bool call=mood=="call";
        int phrase=0;
        if(call){
            if(!capturing||guideTest||walkTest){
                Span<int> choices=stackalloc int[Calls.Length];
                int n=0;
                for(int i=0;i<Calls.Length;i++)if(i!=lastPhrase&&i!=priorPhrase)choices[n++]=i;
                phrase=choices[voiceRandom.Next(n)];
            }
            priorPhrase=lastPhrase;lastPhrase=phrase;
        }
        var take=Calls[phrase];
        int notes=take.notes!=0?take.notes:Featured.Id switch{"fire" or "fennec"=>3,"gray"=>1,_=>2};
        float jitter=capturing?0:(voiceRandom.NextSingle()-.5f)*.085f;
        voicePitch=1+jitter;
        voiceBend=call?phrase switch{1=>-.065f,2=>-.09f,3=>.047f,_=>.035f}:0;
        voiceLevel=(zen||Underground||Meeting?-11:-8)+(call&&phrase==2?-2:0);
        if(call&&(Hungry||Tired)){voicePitch-=.042f;voiceLevel-=2;}
        syllables=call?notes:mood=="full"?2:1;
        syllableGap=call?take.gap:.41f;
        syllableLength=call?(take.duration>0?take.duration:.62f/Sqrt(notes)):mood=="full"?.38f:.32f;
        voiceTime=0;
        afterSnack=mood=="bite"?1.25f:0;
        if(mood is "call" or "full" or "no"){
            float duration=.018f+(syllables-1)*syllableGap+syllableLength;
            calling=callDuration=Max(.87f,duration/(voicePitch+.5f*voiceBend)+.07f);
        }
        voice.Stream=ClipFor(Featured.Id+"-"+(call?take.clip:mood));
        voice.PitchScale=voicePitch;
        voice.Play();
    }

    private float CallGesture{
        get{
            if(calling<=0)return 0;
            float open=0;
            for(int i=0;i<syllables;i++){
                float phase=(voiceTime-.018f-i*syllableGap)/syllableLength;
                if(phase>0&&phase<1)open=Max(open,Sin(PI*phase));
            }
            return open;
        }
    }

    private void ContentedPurr(float chance){
        if(purrWait>0||Hungry||Tired||Doze>.35f||whine>0||calling>0||rumble.Playing||
           muted||ambientLevel==0||voiceRandom.NextSingle()>=chance)return;
        float pitch=Featured.Id switch{"fire"=>1.06f,"arctic"=>.92f,"gray"=>.86f,"fennec"=>1.14f,_=>1};
        rumble.PitchScale=pitch*(.97f+.06f*voiceRandom.NextSingle());
        // One or two complete breaths. Both start and end at a zero in the envelope.
        rumble.VolumeDb=-80;
        rumble.Play(zen&&voiceRandom.NextSingle()<.5f?0:3.2f);
        purrWait=26+voiceRandom.NextSingle()*30;
    }

    private void MixFoxVoice(float dt,float ambient){
        bool paused=choosing||settings||journal||photo;
        if(voice.StreamPaused!=paused)voice.StreamPaused=paused;
        if(rumble.StreamPaused!=paused)rumble.StreamPaused=paused;
        if(paused)return;
        if(voice.Playing){
            voiceTime+=dt*voice.PitchScale;
            voice.PitchScale=voicePitch+voiceBend*Ease(0,Max(.2f,callDuration),voiceTime);
        }
        voice.VolumeDb=ambient+voiceLevel;
        purrWait=Max(0,purrWait-dt);
        bool washing=Wash>.5f;
        if(washing&&!inWash)ContentedPurr(.62f);
        inWash=washing;
        bool calm=Doze<.35f&&speed<.35f&&swim<.1f&&lift<=0&&act<=0&&whine<=0&&calling<=0&&!Hungry&&!Tired;
        if(afterSnack>0&&(afterSnack-=dt)<=0&&calm)ContentedPurr(.34f);
        quietTime=calm?quietTime+dt:0;
        if(purrWait<=0&&quietTime>(zen?8:18)){
            quietTime=0;
            ContentedPurr(zen?.48f:.28f);
        }
        if(!rumble.Playing)return;
        float target=calm?ambient-21+Wash*4-Doze*48+5*Macro-9*ForestSound:-80;
        rumble.VolumeDb=Smooth(rumble.VolumeDb,target,Damp(8,dt));
    }

    private void CheckFoxVoice(){
        var saved=(fox,food,energy,muted,ambientLevel,speed,swim,whine,purrWait,lastPhrase,priorPhrase);
        ResetFoxVoice();
        food=energy=91;muted=false;ambientLevel=8;speed=swim=whine=0;
        for(fox=0;fox<foxes.Length;fox++){
            foreach(var mood in new[]{"no","bite","full","whine","yip","howl","bark","chirp"}){
                Voice(mood);
                var sample=sounds[Featured.Id+"-"+mood];
                RequireProfile(voice.Stream==sample&&sample.GetLength()>1,"voice bank "+Featured.Id);
            }
            for(int i=0;i<6;i++){
                int previous=lastPhrase,older=priorPhrase;
                var previousStream=voice.Stream;
                calling=0;Command(Godot.Key.T);
                RequireProfile((i==0||voice.Stream!=previousStream)&&lastPhrase!=older&&
                    voice.Stream==ClipFor(Featured.Id+"-"+Calls[lastPhrase].clip),"distinct call audio");
                RequireProfile(previous!=lastPhrase&&callDuration>=.87f&&syllables is >=1 and <=3,"varied greeting");
                voiceTime=.018f+syllableLength*.5f;
                RequireProfile(CallGesture>.99f,"mouth at syllable peak");
                MixFoxVoice(.02f,0);
                float loud=voice.VolumeDb;
                MixFoxVoice(.02f,-13);
                RequireProfile(loud>-20&&Abs(voice.VolumeDb-loud+13)<.1f,"voice mixer gain");
            }
        }
        fox=saved.fox;ResetFoxVoice();purrWait=0;
        ContentedPurr(1);
        RequireProfile(rumble.Playing&&purrWait is >=26 and <=56,"contented breath");
        rumble.Stop();ContentedPurr(1);
        RequireProfile(!rumble.Playing,"purr cooldown");
        ResetFoxVoice();
        (fox,food,energy,muted,ambientLevel,speed,swim,whine,purrWait,lastPhrase,priorPhrase)=saved;
        Godot.GD.Print("Ember test: 45 fox sounds, 30 varied calls, mouth timing, mixer gain and purr cooldown OK.");
    }
}
