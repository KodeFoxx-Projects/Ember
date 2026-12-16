using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal readonly record struct BreathPattern(string Title,int In,int Out,string InCue,string OutCue,
        string Effect,string Source,string Url){
        internal int Period=>In+Out;
    }
    private static readonly BreathPattern[] Patterns=[
        new("Langer uit",4,6,"Adem rustig door je neus.","Laat je adem zachtjes uitstromen.",
            "Een langere uitademing kan helpen je tempo te vertragen. Volg het licht alleen zolang het prettig voelt.",
            "Calderdale and Huddersfield NHS","https://www.cht.nhs.uk/services/clinical-services/oncology/information-and-support/prehabilitation/breathlessness-and-relaxation"),
        new("Gelijk ritme",5,5,"Laat je buik zachtjes opkomen.","Adem ontspannen uit door je mond.",
            "Even lang in en uit tellen geeft je aandacht een rustpunt. Korter ademen mag ook.",
            "NHS · Breathing exercises for stress","https://www.nhs.uk/mental-health/self-help/guides-tools-and-activities/breathing-exercises-for-stress/"),
        new("Getuite lippen",2,4,"Adem lichtjes in door je neus.","Tuit je lippen en blaas zachtjes uit.",
            "Met licht getuite lippen ontsnapt de lucht langzamer. Ontspan je schouders en pers de lucht niet naar buiten.",
            "Cleveland Clinic · Pursed-lip breathing","https://my.clevelandclinic.org/health/treatments/9443-pursed-lip-breathing")
    ];
    private int pattern,breathMinutes;
    private double breathElapsed;
    internal bool GuidedBreath{get;private set;}
    internal bool BreathInfo{get;private set;}
    internal BreathPattern CurrentBreath=>Patterns[pattern];
    internal bool Inhaling=>breathClock<CurrentBreath.In;
    internal float PhaseTime=>Inhaling?breathClock:breathClock-CurrentBreath.In;
    internal float Expansion=>breathWave;
    internal int ExerciseMinutes=>breathMinutes;
    internal float ExerciseProgress=>breathMinutes==0?0:(float)(breathElapsed/(60*breathMinutes));
    private float GuidanceLight=>GuidedBreath?Max(.83f,BreathLight):BreathLight;

    private void ResetBreathing(){
        pattern=breathMinutes=0;
        SetBreathing(false);
    }
    private void SetBreathing(bool active){
        GuidedBreath=active;BreathInfo=false;
        breathElapsed=0;
        if(active)breathWave=breathClock=0;
    }
    private void NextBreath(){
        pattern=(pattern+1)%Patterns.Length;
        breathElapsed=0;breathClock=breathWave=0;
    }
    private bool BreathCommand(Key key){
        if(!LiveRest||demo)return false;
        if(key==Key.F){
            bool start=!GuidedBreath;
            // Everyone can follow a breathing cue. The first cairn in the
            // valley unlocks the special close camera via the meditation list.
            ChangeMeditation(start&&HasMeditation(0)?Meditation.Breath:Meditation.Free);
            SetBreathing(start);
            MeditationLabel=6;return true;
        }
        if(!GuidedBreath)return false;
        if(key==Key.E)NextBreath();
        else if(key==Key.H)BreathInfo=true;
        else if(key==Key.C){
            breathMinutes=breathMinutes switch{0=>1,1=>5,_=>0};
            breathElapsed=breathClock;
        }else return false;
        return true;
    }
    private void AdvanceBreath(float dt){
        if(BreathInfo||dt<=0)return;
        var b=CurrentBreath;
        breathElapsed+=dt;
        if(breathMinutes>0&&breathElapsed>=60*breathMinutes){
            breathWave=0;
            ChangeMeditation(Meditation.Free);
            MeditationLabel=6;
            return;
        }
        breathClock=(float)(breathElapsed%b.Period);
        breathWave=Inhaling?Ease(0,b.In,breathClock):1-Ease(b.In,b.Period,breathClock);
    }
}

public partial class Hud
{
    private void BreathingHud(){
        var b=Game.CurrentBreath;
        float y=h-27;
        // The text stays still as a flower expands and folds around it.
        // The beads illuminate one at a time, independently of colour or audio.
        float a=Game.Expansion;
        var p=new Vector2(w-247,cy-17);
        Color tint=new Color("ffcd82").Lerp(new Color("a3f6e5"),a);
        DrawCircle(p,153,Fade(Ink,.52f),true,-1,true);
        float radius=74+64*a;
        for(int i=0;i<12;i++){
            float phi=i*Tau/12;
            var u=Vector2.FromAngle(phi);
            float r=13+17*a;
            var petal=p+u*(radius-r);
            DrawCircle(petal,r,Fade(tint,.09f),true,-1,true);
            DrawArc(petal,r,0,Tau,36,Fade(tint,.32f),1.25f,true);
            DrawCircle(p+u*radius,2.4f+1.3f*a,tint,true,-1,true);
        }
        DrawCircle(p,68,Fade(Ink,.88f),true,-1,true);
        DrawArc(p,radius,0,Tau,96,Fade(tint,.91f),2.3f,true);
        if(Game.ExerciseMinutes>0)DrawArc(p,150,-PI/2,-PI/2+Tau*Game.ExerciseProgress,128,Gold,3,true);
        Text(Game.Inhaling?"Adem in":"Adem uit",p.X,p.Y,22,Paper,true);
        int beats=Game.Inhaling?b.In:b.Out;
        for(int i=0;i<beats;i++){
            float v=ClampBeat(Game.PhaseTime-i);
            DrawCircle(p+new Vector2(13*(i-(beats-1)*.5f),22),3+v,Fade(tint,.29f+.71f*v),true,-1,true);
        }
        Panel(p.X-218,p.Y+171,436,51,Fade(Ink,.85f),22);
        Text(Game.Inhaling?b.InCue:b.OutCue,p.X,p.Y+202,19,Paper,true);
        Text(Game.Tr(b.Title)+"    ·    "+b.In+"   /   "+b.Out,cx,41,26,Gold,true,true);
        ControlBadge("F",PadGlyph.RB,"Vrije rust",cx-644,y);
        ControlBadge("E",PadGlyph.LB,"Oefening",cx-408,y);
        ControlBadge("C",PadGlyph.L3,Game.ExerciseMinutes==0?"Zonder timer":Game.ExerciseMinutes+" min",cx-188,y);
        ControlBadge("H",PadGlyph.R3,"Uitleg",cx+47,y);
        if(Game.Unlocked>0)ControlBadge("Z",PadGlyph.DPadUD,"Meditatie",cx+245,y);
        ControlBadge("X",PadGlyph.Y,"Verder",cx+493,y);
        if(!Game.BreathInfo)return;
        DrawRect(new Rect2(0,0,w,h),Fade(Ink,.75f));
        Panel(cx-470,cy-280,940,560,Ink,32);
        Text(b.Title,cx,cy-212,42,Gold,true,true);
        Text(Game.Tr("Adem in")+"    "+b.In+" s     ·     "+Game.Tr(b.InCue),cx,cy-145,23,Paper,true);
        Text(Game.Tr("Adem uit")+"    "+b.Out+" s     ·     "+Game.Tr(b.OutCue),cx,cy-101,23,Paper,true);
        DrawMultilineString(sans,new(cx-399,cy-33),Game.Tr(b.Effect),HorizontalAlignment.Center,798,22,-1,Paper);
        DrawMultilineString(sans,new(cx-399,cy+63),Game.Tr("Volg je eigen tempo. Stop bij ongemak of duizeligheid en adem weer zoals vanzelf."),HorizontalAlignment.Center,798,20,-1,Dim);
        Text(Game.Tr("Bron")+"    ·    "+b.Source,cx,cy+154,19,Gold,true);
        ControlBadge("E",PadGlyph.LB,"Oefening",cx-360,cy+227);
        ControlBadge("U",PadGlyph.A,"Bron",cx-64,cy+227);
        ControlBadge("H",PadGlyph.B,"Terug",cx+221,cy+227);
    }
    private static float ClampBeat(float t)=>Math.Clamp(t,0,1);
    private bool BreathClick(Vector2 p){
        float x=p.X-cx;
        if(Game.BreathInfo){
            if(p.Y>=cy+179&&p.Y<cy+264&&Abs(x)<432)Game.Command(x< -140?Key.E:x<142?Key.U:Key.H);
            else if(Abs(x)>470||Abs(p.Y-cy)>280)Game.Command(Key.H);
            return true;
        }
        if(p.Y>h-77&&x>=-664&&x<=664)
            Game.Command(x< -428?Key.F:x< -208?Key.E:x<27?Key.C:x<225?Key.H:x<473?Key.Z:Key.X);
        else if(p.DistanceTo(new(w-247,cy-17))<155)Game.Command(Key.H);
        return true;
    }
}
