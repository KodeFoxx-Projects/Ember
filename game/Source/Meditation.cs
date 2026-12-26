using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // The cairns follow the region order. The chosen lens lasts one sitting.
    private enum Meditation { Free, Breath, Forest, Dream, Petal, Flight }
    private Meditation meditation;
    internal int MeditationIndex=>(int)meditation;
    internal float MeditationLabel{get;private set;}
    internal string MeditationTitle(int index)=>Tr((Meditation)index switch{
        Meditation.Breath=>"Ademlicht",Meditation.Forest=>"Bosklanken",
        Meditation.Dream=>"Winterdroom",Meditation.Petal=>"Bloesemblik",
        Meditation.Flight=>"Duinvlucht",_=>"Vrije rust"
    });
    internal string MeditationHint(int index)=>Tr((Meditation)index switch{
        Meditation.Breath=>"Adem mee met het licht als je wilt.",
        Meditation.Forest=>"Luister naar wat je vos hoort.",
        Meditation.Dream=>"Kijk hoe je vos zich oprolt en indommelt.",
        Meditation.Petal=>"Volg je vos tot aan het puntje van de neus.",
        Meditation.Flight=>"Zweef mee tot boven de boomtoppen.",
        _=>"Laat je vos het ritme kiezen."
    });

    // A crossfade can itself become the starting point of another crossfade.
    // Keep the five influences independent of the shot and visitor clocks.
    private readonly float[] meditationMix=new float[RegionCount+1],meditationFrom=new float[RegionCount+1];
    private float BreathLight=>meditationMix[(int)Meditation.Breath];
    private float ForestSound=>meditationMix[(int)Meditation.Forest];
    private float Dreaming=>meditationMix[(int)Meditation.Dream];
    private float Macro=>meditationMix[(int)Meditation.Petal];
    private float Soaring=>meditationMix[(int)Meditation.Flight];
    private float meditationFade,breathClock,breathWave,dreamFold;
    private MultiMesh? breathLights;
    private const float MeditationBlend=4.2f;
    private int MeditationMask(){
        int mask=0;
        for(int i=0;i<RegionCount;i++)if(HasMeditation(i))mask|=1<<i;
        return mask;
    }
    private static int NextMeditation(int current,int mask){
        for(int mode=current+1;mode<=RegionCount;mode++)
            if((mask&(1<<(mode-1)))!=0)return mode;
        return 0;
    }
    private void ResetMeditation(){
        meditation=Meditation.Free;
        meditationFade=MeditationBlend;
        Array.Clear(meditationMix);
        noticedDream=false;
        breathClock=breathWave=breathFrame=frameWave=dreamFold=0;
        MeditationLabel=LiveRest&&!demo?6:0;
        ResetBreathing();
        if(breathLights!=null)breathLights.VisibleInstanceCount=0;
    }
    internal void CycleMeditation(){
        if(!LiveRest||demo||settings||journal||photo)return;
        MeditationLabel=5;
        var next=(Meditation)NextMeditation(MeditationIndex,MeditationMask());
        ChangeMeditation(next);
    }
    private void ChangeMeditation(Meditation next,bool guided=false){
        SetBreathing(guided||next==Meditation.Breath);
        if(next==meditation)return;
        Array.Copy(meditationMix,meditationFrom,meditationMix.Length);
        meditation=next;
        meditationFade=0;
    }
    private void StepMeditation(float dt){
        MeditationLabel=Max(0,MeditationLabel-dt);
        if(meditationFade<MeditationBlend){
            meditationFade=Min(MeditationBlend,meditationFade+dt);
            float t=Ease(0,MeditationBlend,meditationFade);
            for(int i=1;i<meditationMix.Length;i++)
                meditationMix[i]=Smooth(meditationFrom[i],i==MeditationIndex?1:0,t);
        }
        // Let the fox keep sleeping between shots. Make room for a stretch,
        // a visit or washing before the animation needs the paws or the muzzle.
        bool settle=take.Kind is Moment.Nap or Moment.Listen or Moment.Water or
            Moment.Neighbour or Moment.Above or Moment.Twilight or Moment.ValleyView;
        dreamFold=Mathf.MoveToward(dreamFold,settle?Dreaming:0,dt*(settle?.36f:.78f));
        if(GuidedBreath&&capturing&&!walkTest)AdvanceBreath(dt);
        if(!PauseGuidance){
            breathFrame=Mathf.MoveToward(breathFrame,GuidedBreath?1:0,dt*(GuidedBreath?.78f:1.75f));
            if(GuidedBreath)frameWave=breathWave;
        }
        if(BreathLight>0||GuidedBreath){
            DrawBreath();
        }else if(breathLights!=null&&breathLights.VisibleInstanceCount!=0)breathLights.VisibleInstanceCount=0;
    }

    private void DrawBreath(){
        const int maximum=64;
        breathLights??=Sparks(maximum,new Color(world==2?"a5faff":world==3?"ffbddc":"ffe590"),hollow);
        int count=32+16*DetailLevel;
        breathLights.VisibleInstanceCount=count;
        float size=Featured.Size;
        float amount=GuidanceLight*(1-.66f*Max(Wash,Max(Perch,Approach)));
        float radius=size*(.87f+.94f*breathWave);
        for(int i=0;i<count;i++){
            float phase=Tau*(i/2)/(count/2);
            float azimuth=phase+.115f*zenAge;
            float pulse=.5f+.5f*Sin(3*phase-zenAge*.72f);
            float band=i%2==0?1:.79f+.09f*pulse;
            var p=actor.Position+new Vector3(radius*band*Sin(azimuth),
                size*(.25f+(.48f+.19f*band)*breathWave+.15f*pulse),radius*band*Cos(azimuth));
            float scale=size*amount*(.009f+.012f*pulse+.013f*breathWave)*(i%2==0?1:.64f);
            breathLights.SetInstanceTransform(i,new(Basis.FromScale(Vector3.One*Max(.0001f,scale)),p));
        }
    }
    private void MeditationGestures(float seated){
        float calm=seated*(1-Max(Max(Approach,Perch),Max(Wash,FlakeContact)))*(1-alertTime);
        if(GuidanceLight>0){
            float lift=calm*GuidanceLight*(2*breathWave-1);
            coat.Position+=Vector3.Up*(.027f*lift);
            head.Rotation+=Vector3.Right*(.062f*lift);
        }
        if(ForestSound>0){
            float direction=notice>0?driftSide:WindDir.Dot(Forward(angle).Orthogonal());
            float perk=ForestSound*calm*(.16f+.26f*notice+.14f*Breeze);
            for(int i=0;i<2;i++){
                float side=i*2-1;
                ears[i].Rotation+=new Vector3(perk*(.54f+.46f*side*direction),perk*direction,0);
            }
        }
    }

    // Work in metres after the normal shot has been composed. The camera
    // still uses the shared terrain clearance, pan limits and focused depth.
    private void MeditationLens(float size,Vector3 shoulder,Vector3 face,ref Vector3 aim,ref Vector3 focus,
        ref float span,ref float rise,ref float fov,ref float swing,ref float blur,ref float near,ref float far){
        if(meditation==Meditation.Free&&meditationFade>=MeditationBlend&&breathFrame<=0)return;
        float contact=Max(Max(Wash,Perch),Max(Approach,FlakeContact));
        float calm=1-.93f*contact;
        float quiet=Max(BreathLight,breathFrame)*calm;
        swing*=1-.76f*quiet-.65f*ForestSound-.85f*Dreaming-.61f*Macro;
        if(quiet>0){
            aim=aim.Lerp(shoulder.Lerp(face,.32f),quiet);
            focus=focus.Lerp(face,quiet);
            float drift=Sin((float)breathElapsed*.13f+take.Sweep+pattern*2.09f);
            span=Smooth(span,size*(5.17f+.47f*drift-.32f*frameWave),quiet);
            rise=Smooth(rise,size*(.86f+.35f*drift+.18f*frameWave),quiet);
            fov=Smooth(fov,45-3.7f*frameWave,quiet);blur=Smooth(blur,.14f,quiet);
        }
        if(ForestSound>0){
            float listen=ForestSound*calm;
            aim=aim.Lerp(shoulder.Lerp(face,.65f).Lerp(attention,.32f*notice),listen);
            span=Smooth(span,size*(4.8f+.44f*Sin(.19f*zenAge)),listen);
            rise=Smooth(rise,size*(.31f+.46f*notice),listen);
            fov=Smooth(fov,49,listen);blur=Smooth(blur,.11f,listen);
        }
        if(Dreaming>0){
            float restView=Dreaming*calm;
            aim=aim.Lerp(face.Lerp(shoulder,.18f),restView);
            focus=focus.Lerp(face,restView);
            span=Smooth(span,size*(3.46f+.2f*Sin(.13f*zenAge)),restView);
            rise=Smooth(rise,size*(.34f+.22f*Cos(.14f*zenAge)),restView);
            fov=Smooth(fov,39,restView);blur=Smooth(blur,.27f,restView);
        }
        if(Macro>0){
            float muzzle=.5f+.5f*Sin(zenAge*.31f+.4f*world);
            var detail=face.Lerp(Nose,.46f*muzzle)+Vector3.Up*(size*(.15f-.17f*muzzle));
            aim=aim.Lerp(detail,Macro*calm);
            focus=focus.Lerp(face.Lerp(Nose,.78f*muzzle),Macro*calm);
            span=Smooth(span,size*(2.44f-.29f*muzzle+.36f*contact),Macro);
            rise=Smooth(rise,size*(.26f-.19f*muzzle),Macro*calm);
            fov=Smooth(fov,34+5*contact,Macro);blur=Smooth(blur,.37f,Macro);
            near=Smooth(near,.42f,Macro);far=Smooth(far,.48f,Macro);
        }
        if(Soaring>0){
            float sky=.5f+.5f*Sin(zenAge*.106f+.8f*world);
            float bank=Sin(zenAge*.079f+angle);
            aim=aim.Lerp(shoulder+XZ(horizon*(1-sky)*2.1f,1.37f*(1-sky)),Soaring);
            focus=focus.Lerp(shoulder,Soaring);
            span=Smooth(span,13.4f-12.1f*sky,Soaring);
            rise=Smooth(rise,6.1f+12.6f*sky,Soaring);
            swing=Smooth(swing,.85f*bank,Soaring);
            fov=Smooth(fov,51+4*sky,Soaring);blur*=1-Soaring;
        }
    }

    private void CheckMeditations(){
        static void Check(bool success,string part){
            if(!success)throw new InvalidOperationException("Meditations: "+part);
        }
        for(int mask=0;mask<1<<RegionCount;mask++){
            int current=0;
            for(int i=0;i<RegionCount;i++){
                if((mask&(1<<i))==0)continue;
                current=NextMeditation(current,mask);
                Check(current==i+1,"skipping locked choices");
            }
            Check(NextMeditation(current,mask)==0,"wrap to free rest");
        }
        Check(guideTest&&Unlocked==RegionCount,"five discoveries");
        Enter(0);
        Command(Key.X);
        Check(LiveRest&&!arranged&&MeditationIndex==0,"live free rest");
        // Compare all five lenses on the same seated pose. The profile suite
        // separately exercises chance encounters in ordinary full-length takes.
        NextTake(false,Moment.Listen);
        take=take with{Duration=85};
        const float dt=.05f;
        for(int i=1;i<=RegionCount;i++){
            var before=cam.Position;
            float widest=0,tightest=180;
            float age=cueAge;
            Command(Key.Z);
            Check(MeditationIndex==i&&MeditationLabel>0&&cueAge==age&&cam.Position==before,"switch without a cut");
            for(int frame=0;frame<220;frame++){
                tick+=dt;zenAge+=dt;
                UpdatePose(dt);Camera(dt);MixAudio(dt);
                var p=cam.Position;
                if(i==1&&frame>=100){
                    widest=Max(widest,cam.Fov);tightest=Min(tightest,cam.Fov);
                    Check(Abs(frameWave-Expansion)<.001f&&breathFrame>.999f,"screen light follows breath");
                }
                Check(p.IsFinite()&&cam.GlobalBasis.IsFinite()&&p.Y>=Max(0,Height(p.X,p.Z))+.239f,"camera clearance");
            }
            Check(MeditationLabel==0&&meditationMix[i]>.999f&&take.Kind==Moment.Listen,"settled lens");
            float distance=cam.Position.DistanceTo(lastAim);
            Check(meditation switch{
                Meditation.Breath=>Abs(cam.Fov-(45-3.7f*Expansion))<.01f&&widest-tightest>3.1f&&
                    tightest>=41.29f&&widest<=45.01f&&breathLights?.VisibleInstanceCount>=16,
                Meditation.Forest=>Abs(cam.Fov-49)<.01f&&strings.VolumeDb< -24,
                Meditation.Dream=>Abs(cam.Fov-39)<.01f&&Doze>.97f&&tone.CutoffHz<3200,
                Meditation.Petal=>Abs(cam.Fov-34)<.01f&&distance<3.1f*Featured.Size,
                Meditation.Flight=>cam.Fov is >=51 and <=55&&distance>10&&cinema.DofBlurAmount<.001f,
                _=>false
            },meditation.ToString());
        }
        GamepadButton(JoyButton.DpadUp);
        Check(MeditationIndex==0,"free rest after flight");
        GamepadButton(JoyButton.DpadDown);
        Check(MeditationIndex==1&&Soaring>.99f,"quick cycle preserves current view");
        Command(Key.O);Command(Key.Z);Command(Key.Escape);
        Check(MeditationIndex==1&&!settings,"settings absorb rest keys");
        Command(Key.X);
        Check(!zen&&MeditationIndex==0&&MeditationLabel==0&&breathLights?.VisibleInstanceCount==0,"stand up");
        GD.Print("Ember test: 32 meditation unlock patterns and five live camera and sound transitions OK.");
    }
}
