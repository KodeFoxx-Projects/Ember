using Godot;
using System;
using System.Buffers.Binary;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private enum Footing { Grass,Leaves,Petals,Snow,Crust,Powder,Ice,Sand,Trail,Mud,Damp,Puddle,Shallows,Rock }
    private readonly record struct StepLayers(Footing Bed,Footing Cover=default,float Depth=0);
    private const int StepVoices=5;
    private readonly AudioStreamWav[,] footBank=new AudioStreamWav[Enum.GetValues<Footing>().Length,StepVoices];
    private readonly Random stepRandom=new(37217);
    private int previousStep=-1;

    // Sample at the planted paw, not at the centre of the avatar. Two paws
    // straddling a stream bank or a path can meet different surfaces.
    private StepLayers SurfaceAt(Vector3 pad){
        if(Underground){
            if(!Foundry){
                if(pad.DistanceSquaredTo(CaveWaterSource)<(world>=3?1.52f:.54f))return new(Footing.Puddle);
                foreach(var drip in seepage)if(pad.DistanceSquaredTo(drip.Pool)<.52f)return new(Footing.Puddle);
            }
            return new(Footing.Rock);
        }
        var p=new Vector2(pad.X,pad.Z);
        bool path=Abs(pad.X-TrailX(pad.Z))+.19f*Sin(pad.Z*2.86f)<.82f;
        return SurfaceLayers(world,path,pad.Y,FrozenAt(p),InPuddle(p),Max(puddleWet,.58f*Rain*(1-Snow)),powderDepth);
    }
    private static StepLayers SurfaceLayers(int region,bool path,float y,bool frozen,bool puddle,float wet,float powder){
        if(frozen)return new(Footing.Ice,Footing.Powder,.62f*Ease(.08f,.89f,powder));
        if(y<.035f)return new(Footing.Shallows);
        if(puddle)return new(Footing.Puddle);
        if(region==2)return new(path||y<.21f?Footing.Crust:Footing.Snow,Footing.Powder,Ease(.03f,.81f,powder));
        var bed=path?Footing.Trail:region switch{1=>Footing.Leaves,3=>Footing.Petals,4=>Footing.Sand,_=>Footing.Grass};
        if(powder>.03f)return new(bed,Footing.Powder,Ease(.03f,.81f,powder));
        if(y<.22f&&region!=4)return new(Footing.Mud);
        return new(bed,path?Footing.Mud:Footing.Damp,Ease(.018f,.89f,wet)*(path?1:.8f));
    }

    private void PrepareFootsteps(){
        if(footBank[0,0]!=null)return;
        foreach(var ground in Enum.GetValues<Footing>())
            for(int i=0;i<StepVoices;i++)footBank[(int)ground,i]=PadSound(ground,i);
    }
    private void Footfall(Vector3 pad,int paw,bool landing=false){
        if(!landing&&tick-lastFootfall<.078f)return;
        lastFootfall=tick;
        if(muted||ambientLevel==0||steps==null)return;
        // Let each soft scrape die away, even when two paws land close
        // together. The existing ambient volume, sprint and mute still apply.
        steps.Stream??=new AudioStreamPolyphonic{Polyphony=10};
        if(!steps.Playing)steps.Play();
        if(steps.GetStreamPlayback() is not AudioStreamPlaybackPolyphonic mix)return;
        int next=stepRandom.Next(previousStep<0?StepVoices:StepVoices-1);
        if(previousStep>=0&&next>=previousStep)next++;
        previousStep=next;
        float tone=1+.22f*(1-Featured.Size)+.09f*(stepRandom.NextSingle()-.5f)+(paw%2==0?.015f:-.015f);
        float gain=(paw<2?.7f:-1.6f)+1.8f*(stepRandom.NextSingle()-.5f);
        var surface=SurfaceAt(pad);
        if(landing){gain+=3.8f;tone*=.86f;}
        // Crossfade by power. The ground gradually reappears as puddles dry
        // or fresh powder settles, even after the sky has cleared.
        if(surface.Depth<.995f)
            mix.PlayStream(footBank[(int)surface.Bed,next],0,gain+10*Log10(1-surface.Depth),tone);
        if(surface.Depth>.005f)
            mix.PlayStream(footBank[(int)surface.Cover,next],0,gain+10*Log10(surface.Depth),tone*.98f);
    }

    private readonly record struct TextureSound(float Thud,float Cut,float Friction,float Time,int Grains,float Bite);
    private static AudioStreamWav PadSound(Footing ground,int version){
        const int rate=24000;
        var rng=new Random(40231+97*(int)ground+version);
        float Range(float lo,float hi)=>lo+(hi-lo)*rng.NextSingle();
        // Body frequency, noise filter, sweep, decay, particles, particle gain.
        var sound=ground switch{
            Footing.Grass=>new TextureSound(115,.31f,.66f,.058f,11,.34f),
            Footing.Leaves=>new TextureSound(137,.62f,.72f,.074f,21,.68f),
            Footing.Petals=>new TextureSound(109,.20f,.52f,.081f,7,.21f),
            Footing.Snow=>new TextureSound(91,.15f,.93f,.093f,26,.42f),
            Footing.Crust=>new TextureSound(156,.44f,.56f,.049f,19,.68f),
            Footing.Powder=>new TextureSound(76,.11f,.88f,.108f,28,.23f),
            Footing.Ice=>new TextureSound(201,.38f,.34f,.026f,4,.48f),
            Footing.Sand=>new TextureSound(101,.41f,.59f,.085f,44,.24f),
            Footing.Trail=>new TextureSound(148,.19f,.43f,.037f,6,.31f),
            Footing.Mud=>new TextureSound(84,.10f,.94f,.077f,14,.32f),
            Footing.Damp=>new TextureSound(94,.15f,.63f,.064f,10,.23f),
            Footing.Puddle=>new TextureSound(98,.31f,.68f,.071f,10,.41f),
            Footing.Shallows=>new TextureSound(125,.44f,.96f,.074f,16,.47f),
            _=>new TextureSound(181,.28f,.27f,.025f,3,.32f)
        };
        // A padded impact followed by the toes rolling off the surface.
        // Broadband noise is split into body and texture before enveloping it.
        int length=ground==Footing.Rock?rate*31/100:rate*24/100;
        var samples=new float[length];
        float low=0,grain=0,tone=sound.Thud*Range(.91f,1.08f);
        float drag=Range(.022f,.049f),decay=sound.Time*Range(.89f,1.13f);
        for(int i=0;i<length;i++){
            float t=(float)i/rate,n=Range(-1,1);
            low+=.046f*(n-low);
            grain+=sound.Cut*(n-grain);
            float impact=Exp(-55*t)*(.19f*Sin(Tau*tone*t*(1-.82f*t))+1.16f*low);
            float sweep=.83f*Exp(-t/decay)+.47f*Exp(-Abs(t-drag)*67);
            samples[i]=impact+(grain-low)*sound.Friction*sweep;
        }
        // Discrete grains break at different instants. Wet paws pull up
        // droplets, snow compresses and dry litter fractures in short bursts.
        for(int j=0;j<sound.Grains;j++){
            bool wet=ground is Footing.Mud or Footing.Puddle or Footing.Shallows;
            bool brittle=ground is Footing.Crust or Footing.Ice or Footing.Leaves or Footing.Trail;
            int start=(int)(rate*Range(.005f,Min(.15f,.026f+1.35f*decay)));
            float span=wet?Range(.016f,.051f):brittle?Range(.002f,.011f):Range(.007f,.028f);
            int count=(int)(span*rate);
            float amplitude=sound.Bite*Range(.28f,.96f),filter=0;
            float hz=ground switch{Footing.Mud=>Range(165,490),Footing.Puddle=>Range(310,890),_=>Range(530,1820)};
            for(int i=0;i<count&&start+i<length;i++){
                float u=(float)i/count;
                filter+=sound.Cut*(Range(-1,1)-filter);
                float v=wet?.31f*Sin(Tau*hz*i/rate*(1+u*.44f))+filter:filter;
                samples[start+i]+=v*amplitude*Sin(PI*u);
            }
        }
        if(ground==Footing.Ice){
            float pitch=Range(681,843);
            for(int i=0;i<length;i++){
                float t=(float)i/rate;
                samples[i]+=.046f*Sin(Tau*pitch*t)*Exp(-34*t)+.024f*Sin(Tau*pitch*2.39f*t)*Exp(-58*t);
            }
        }else if(ground==Footing.Rock){
            // Two early reflections belong to this footstep, not the global
            // audio bus, so the outside mix stays dry on leaving a cavern.
            for(int i=length-1;i>2700;i--)samples[i]+=.15f*samples[i-2700];
            for(int i=length-1;i>1290;i--)samples[i]+=.27f*samples[i-1290];
        }
        float peak=.001f,power=0;
        for(int i=0;i<length;i++){
            samples[i]*=Min(1,i/58f)*Min(1,(length-i-1)/260f);
            peak=Max(peak,Abs(samples[i]));
            power+=samples[i]*samples[i];
        }
        if(!float.IsFinite(power)||power<.01f)throw new InvalidOperationException("Invalid step "+ground);
        float gain=Min(.75f/peak,.063f*Sqrt(length/power));
        if(ground is Footing.Petals or Footing.Powder)gain*=.74f;
        var pcm=new byte[length*2];
        for(int i=0;i<length;i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2*i),(short)Round(samples[i]*gain*32767));
        return new AudioStreamWav{Data=pcm,MixRate=rate,Format=AudioStreamWav.FormatEnum.Format16Bits,
            LoopMode=AudioStreamWav.LoopModeEnum.Disabled};
    }

    private void CheckFootsteps(){
        StepLayers Trial(float wet,float powder=0,bool frozen=false,bool puddle=false)=>
            SurfaceLayers(world,true,1,frozen,puddle,wet,powder);
        RequireProfile(Trial(1,0,false,true).Bed==Footing.Puddle&&Trial(0,0,true).Bed==Footing.Ice,"wet and frozen steps");
        RequireProfile(Trial(0,1).Cover==Footing.Powder&&Trial(0,1).Depth>.99f,"fresh snow on trail");
        if(world==2){
            RequireProfile(Trial(0).Bed==Footing.Crust&&Trial(0,1).Cover==Footing.Powder&&
                Trial(0,1).Depth>Trial(0,.35f).Depth&&Trial(0,.35f).Depth>Trial(0).Depth,"settling snow");
        }else{
            RequireProfile(Trial(0).Bed==Footing.Trail&&Trial(1).Cover==Footing.Mud&&
                Trial(1).Depth>Trial(.4f).Depth&&Trial(.4f).Depth>Trial(0).Depth,"drying footsteps");
        }
        if(world!=0)return;
        var hashes=new System.Collections.Generic.HashSet<ulong>();
        foreach(var wav in footBank){
            var data=wav.Data;
            ulong hash=14695981039346656037UL;
            int peak=0;
            for(int i=0;i<data.Length;i+=2){
                int sample=BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i));
                peak=Math.Max(peak,Math.Abs(sample));
                hash=unchecked((hash^(ushort)sample)*1099511628211UL);
            }
            RequireProfile(peak is >1100 and <30000&&hashes.Add(hash)&&data[0]==0&&data[^1]==0,"unique, bounded footsteps");
        }
        GD.Print($"Ember test: {hashes.Count} distinct paw sounds, clean attacks and tails OK.");
    }
}
