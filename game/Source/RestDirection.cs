using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private enum Moment { Moth,Robin,Wash,Nap,Listen,Water,Neighbour,Drizzle,Above,Twilight,ValleyView,Stretch,Scent,Snowflake,Chin,None }
    private readonly record struct RestPlace(float Night,float Rain,float Snow,float Cover,float Wind,float Hiding,
        bool Water,bool Company,bool Tired,int Region){
        public float Exposure=>Max(Rain,Hiding);
    }
    private readonly record struct Take(Moment Kind,float Duration,float Sweep,float Reach);
    private readonly Random restRandom=new();
    // Only the four original close encounters get an extra turn when overdue.
    // The movie, the tour and the player never advance each other's history.
    private static readonly Moment[] favourites=[Moment.Wash,Moment.Nap,Moment.Moth,Moment.Robin];
    private readonly int[] restWait=new int[favourites.Length],tourWait=new int[favourites.Length];
    private bool encounterSeen,noticedDream;
    private void ObserveRest(){
        if(!LiveRest||arranged||encounterSeen)return;
        // Count the action itself, not just its selection. A passing shower can
        // send a guest home and a player can stand up before the fox falls asleep.
        encounterSeen=take.Kind switch{
            Moment.Wash=>LickedPaw,
            Moment.Nap=>Doze>.97f&&Drowsy>.96f,
            Moment.Moth=>Approach>.999f&&moth.Visible&&moth.Position.DistanceTo(Nose)<.03f,
            Moment.Robin=>BirdLanded&&Perch>.998f&&bird.Visible,
            _=>false
        };
        // Winter dream can also put the fox to sleep between the planned
        // encounters. Grant its page without postponing the next real nap.
        bool winterNap=!noticedDream&&dreamFold>.97f&&Doze>.97f;
        if(!encounterSeen&&!winterNap)return;
        if(encounterSeen)(demo?tourWait:restWait)[Array.IndexOf(favourites,take.Kind)]=-restRandom.Next(1,5);
        var observed=encounterSeen?take.Kind:Moment.Nap;
        if(observed==Moment.Nap)noticedDream=true;
        if(!demo)DiscoverNote(observed switch{
            Moment.Wash=>"wash",Moment.Nap=>"nap",Moment.Moth=>"moth",Moment.Robin=>"robin",
            _=>throw new InvalidOperationException("Unknown rest encounter.")
        });
    }
    private readonly List<Vector3> seatObstacles=[];
    private Take take;
    // Opening history follows the player across starts. A short in-session history
    // also prevents repeats during a long uninterrupted rest.
    private readonly Moment[] openings=[Moment.None,Moment.None,Moment.None];
    private readonly Moment[] tourOpenings=[Moment.None,Moment.None,Moment.None];
    private readonly Moment[] tourRecent=[Moment.None,Moment.None,Moment.None,Moment.None];
    private readonly Moment[] recent=[Moment.None,Moment.None,Moment.None,Moment.None];
    private static void Remember(Moment[] list,Moment kind){
        for(int i=list.Length-1;i>0;i--)list[i]=list[i-1];
        list[0]=kind;
    }
    private void ReadRest(ConfigFile file){
        for(int i=0;i<openings.Length;i++){
            string label=file.GetValue("rest","opening"+i,"").AsString();
            openings[i]=Enum.TryParse<Moment>(label,out var value)&&value>=0&&value<Moment.None?value:Moment.None;
        }
        for(int i=0;i<favourites.Length;i++)
            restWait[i]=Math.Clamp(file.GetValue("rest","wait"+favourites[i],0).AsInt32(),-4,12);
        musicPhrase=Math.Clamp(file.GetValue("rest","phrase",-1).AsInt32(),-1,3);
    }
    private void SaveRest(ConfigFile file){
        for(int i=0;i<openings.Length;i++)file.SetValue("rest","opening"+i,openings[i].ToString());
        file.SetValue("rest","phrase",musicPhrase);
        for(int i=0;i<favourites.Length;i++)file.SetValue("rest","wait"+favourites[i],restWait[i]);
    }
    private float rhythm,gestureTime,exitStretch,exitChin,earSide,stirAt,curiosity,lickPace,lickOffset;
    // The chin rests on extended forepaws. A sound can wake a single ear and eye
    // without forcing the whole body back up or interrupting the shot.
    private float Chin=>LiveRest?take.Kind==Moment.Chin?NaturalSleep:0:exitChin*GettingUp;
    private float Stir=>LiveRest&&take.Kind==Moment.Chin?Chin*Ramp(Progress-stirAt,0,.032f,.093f,.158f)*curiosity:0;
    private int washPaw=1;
    private float Stretch=>LiveRest?take.Kind==Moment.Stretch?Ramp(Progress,.076f,.32f,.64f,.9f):0:exitStretch*GettingUp;
    private float Scenting=>LiveRest&&take.Kind==Moment.Scent?Ramp(Progress,.11f,.36f,.61f,.84f):0;
    private float FlakeContact=>LiveRest&&take.Kind==Moment.Snowflake?Ramp(Progress,.42f,.5f,.64f,.7f)*Snow:0;
    private Vector2 shore,horizon;
    private Node3D? neighbour;
    private float restBar,cueAge,restLook,restPitch,visitorClock,retreatAt,retreatClock;
    private float exitWash,exitSleep,exitLick,exitBlink,exitLook,exitNod,alertTime;
    private bool restChecked,ripplePlayed,stagedRest;
    private float treeCover;
    private int musicPhrase=-1;
    private float GettingUp=>Ease(.67f,1.36f,returnTime)*(1-gait);
    private float Progress{
        get{
            float t=Math.Clamp(cueAge/Max(1,take.Duration),0,1);
            // Time-warp only inside the shot. Preserve both ends and strictly forward motion.
            return t+rhythm*t*(1-t);
        }
    }
    private float Grooming=>take.Kind==Moment.Wash?
        Max(Ramp(Progress,.17f,.31f,.49f,.57f),Ramp(Progress,.61f,.69f,.78f,.9f)):0;
    private float SleepingFox=>Max(NaturalSleep,dreamFold*(1-alertTime));
    private float NaturalSleep=>(take.Kind switch{
        Moment.Nap=>Ramp(Progress,.11f,.29f,.77f,.96f),
        Moment.Chin=>Ramp(Progress,.09f,.32f,.78f,.98f),
        _=>0
    })*(1-alertTime);
    private float RestBlink=>take.Kind switch{
        Moment.Robin=>Ramp(visitorClock,19.9f,21.5f,24.3f,26.8f),
        Moment.Drizzle=>Ramp(Progress,.21f,.33f,.49f,.56f)*.81f,
        Moment.Nap=>Ramp(Progress,.09f,.23f,.84f,.94f)*(1-alertTime),
        Moment.Stretch=>.9f*Ramp(Progress,.23f,.31f,.54f,.68f),
        Moment.Scent=>.76f*Ramp(Progress,.38f,.46f,.64f,.81f),
        Moment.Snowflake=>.95f*Ramp(Progress,.4f,.465f,.56f,.62f),
        Moment.Listen=>Ramp(Progress,.57f,.62f,.72f,.81f)*.8f,
        _=>0
    };
    private float RestDynamics=>LiveRest?Ramp(Progress,0,.24f,.75f,1)*(take.Kind switch{
        Moment.Nap or Moment.Chin=>-4.8f,Moment.Snowflake=>-3.1f,Moment.Above or Moment.ValleyView=>1.3f,
        Moment.Water or Moment.Drizzle=>-2.7f,_=>-1.1f}):0;
    private float ShaftWeight=>LiveRest?(1+spotlight)*(1-.47f*Rain)*(1-.35f*treeCover)*
        (1+BreathLight*(1.18f*breathWave-.29f)-.54f*Dreaming+.23f*Soaring)*
        (1-.45f*Max(Approach,Perch)+.31f*(take.Kind==Moment.Above?Ramp(Progress,.15f,.44f,.67f,1):0)):1;

    // Seven choices work in all weather. Reserve the previous three openings and
    // last two shots first, then exclude two more if the location allows.
    private static Take ChooseTake(RestPlace site,ReadOnlySpan<Moment> history,ReadOnlySpan<Moment> blocked,float choice,
        float movement,float range,float bar,ReadOnlySpan<int> waiting=default){
        float wet=site.Exposure;
        float day=1-site.Night;
        Span<float> weights=stackalloc float[]{
            wet<.23f&&site.Snow<.24f?day*(site.Region==3?5:3.1f)*(1-.61f*site.Wind):0,
            wet<.46f?day*(1.9f+site.Cover):0,
            1.32f+wet*.63f,
            .94f+(site.Tired?3.9f:0)+site.Night*1.41f+site.Cover,
            1+.97f*site.Wind,
            site.Water?3.6f:0,
            site.Company&&wet<.45f?4.7f:0,
            site.Rain>.29f&&site.Snow<.5f?4.8f:0,
            site.Cover<.45f&&site.Rain<.6f?1.12f:0,
            site.Night>.16f&&wet<.48f?1.44f+2.35f*site.Night:0,
            .49f+1.18f*(1-site.Cover)*(1-wet),
            1.15f+(site.Tired?.08f:.52f),
            .59f+site.Wind*2.7f,
            site.Snow>.55f&&site.Rain>.04f?5.7f:0,
            1.24f+(site.Tired?1.82f:0)+day*(1-wet)*.79f
        };
        foreach(var excluded in blocked)if(excluded!=Moment.None)weights[(int)excluded]=0;
        int available=0;
        foreach(float w in weights)if(w>0)available++;
        foreach(var excluded in history){
            if(available<=1)break;
            if(excluded==Moment.None||weights[(int)excluded]==0)continue;
            weights[(int)excluded]=0;
            available--;
        }
        // Keep weather and recency vetoes absolute. In a dry run the three
        // signature moments all fit in six shots, but never in a fixed order.
        if(!waiting.IsEmpty){
            int longest=0;
            for(int i=0;i<favourites.Length;i++){
                int k=(int)favourites[i];
                if(weights[k]<=0)continue;
                int age=waiting[i]-(favourites[i]==Moment.Robin?2:0);
                if(age>0)weights[k]*=1+.64f*age;
                longest=Math.Max(longest,age);
            }
            if(longest>=3){
                for(int k=0;k<weights.Length;k++){
                    int i=Array.IndexOf(favourites,(Moment)k);
                    if(i<0||waiting[i]-(favourites[i]==Moment.Robin?2:0)<longest)weights[k]=0;
                }
            }
        }
        float total=0;
        foreach(float w in weights)total+=w;
        float pick=choice*total;
        var kind=Moment.None;
        for(int i=0;i<weights.Length;i++){
            if(weights[i]<=0)continue;
            kind=(Moment)i;
            if(pick<weights[i])break;
            pick-=weights[i];
        }
        float bars=kind switch{
            Moment.Moth or Moment.Robin=>4,
            Moment.Nap=>site.Tired?7:5,
            Moment.Chin=>site.Tired?6:4.5f,
            Moment.Above or Moment.ValleyView or Moment.Twilight=>4,
            Moment.Snowflake=>3.5f,Moment.Wash or Moment.Stretch=>2.5f,_=>3
        };
        // Long, unhurried shots with differing dwell times. Do not tie their
        // duration to the camera distance or the timing of the smaller visits.
        bars+=1.25f;
        float sweep=(movement<.5f?-1:1)*(.46f+Abs(movement-.5f)*1.5f);
        return new Take(kind,bars*bar,sweep,.86f+.28f*range);
    }

    private void BeginRest(){
        // World tracks contain sixteen bars with four distinct answers to the melody.
        ResetInterludes();
        SurveySeat();
        NextTake(true);
        int start=take.Kind switch{
            Moment.Nap or Moment.Chin or Moment.Drizzle=>1,Moment.Above or Moment.ValleyView=>2,
            Moment.Neighbour or Moment.Robin=>3,_=>0
        };
        if(start==musicPhrase)start=(start+1+restRandom.Next(3))%4;
        if(!demo)musicPhrase=start;
        strings.Stream=start%2==0?restTheme:restEcho;
        strings.VolumeDb=Min(-32,strings.VolumeDb);
        strings.Play(start*restBar*4);
        StartRestAccent(start*restBar*4);
    }

    private void SurveySeat(){
        restBar=Math.Clamp((float)strings.Stream.GetLength()/16,3.8f,5.6f);
        restPitch=restLook=alertTime=0;
        seatObstacles.Clear();
        foreach(var item in obstacles){
            if(location.DistanceSquaredTo(new(item.X,item.Y))<19*19)seatObstacles.Add(item);
        }
        // The walking grid contains only the trunk. At eye level the crown
        // and fruit extend well beyond it, especially on the first orbit.
        if(!Underground)foreach(var site in sites){
            if(!site.Tree||site.Plant==null||location.DistanceSquaredTo(site.Center)>19*19)continue;
            var box=site.Plant.GetAabb();
            float radius=Max(Max(-box.Position.X,box.End.X),Max(-box.Position.Z,box.End.Z));
            seatObstacles.Add(new(site.Center.X,site.Center.Y,radius));
        }
        treeCover=0;
        foreach(var tree in forest)treeCover+=1-Ease(1.5f,6,location.DistanceTo(tree));
        treeCover=Min(1,treeCover*.28f);
        // Search the actual terrain for a nearby waterline and a broad view downhill.
        shore=location;horizon=Forward(angle);
        float nearestWater=10,best=float.NegativeInfinity;
        for(int i=0;i<24;i++){
            Vector2 ray=Vector2.FromAngle(i*Tau/24);
            float score=0;
            for(int step=1;step<=8;step++){
                float r=step*1.26f;
                var point=location+ray*r;
                float floor=Height(point.X,point.Y);
                if(floor<-.04f&&r<nearestWater){nearestWater=r;shore=point;}
                score-=Max(-.15f,floor)*.17f;
            }
            score+=.6f*ray.Dot(Forward(angle))+ray.Dot(new(sun.X,sun.Z))*.28f;
            if(score>best){best=score;horizon=ray;}
        }
    }

    private void NextTake(bool first,Moment forced=Moment.None){
        neighbour=null;
        float best=7.6f;
        void Consider(Node3D root){
            if(!root.Visible)return;
            float distance=root.Position.DistanceTo(actor.Position);
            if(distance<best&&distance>1.3f){best=distance;neighbour=root;}
        }
        foreach(var roe in deer)Consider(roe.Root);
        foreach(var hare in hares)Consider(hare.Root);
        if(Underground)neighbour=null;
        var place=Underground?new RestPlace(1,0,0,1,0,0,false,false,Tired,world):
            new RestPlace(Nightfall,Rain,Snow,treeCover,Breeze,Shelter,shore!=location,neighbour!=null,Tired,world);
        var starts=demo?tourOpenings:openings;
        var history=demo?tourRecent:recent;
        var waiting=demo?tourWait:restWait;
        encounterSeen=false;
        take=forced==Moment.None?ChooseTake(place,history,first?starts:[],restRandom.NextSingle(),
            restRandom.NextSingle(),restRandom.NextSingle(),restBar,waiting):new Take(forced,4*restBar,.75f,1);
        arranged=forced!=Moment.None;
        if(!arranged){
            if(take.Kind==Moment.Moth)PickFlight(ref mothArc);
            if(take.Kind==Moment.Robin)PickFlight(ref robinArc);
            for(int i=0;i<waiting.Length;i++)waiting[i]=Math.Min(12,waiting[i]+1);
            take=take with{Duration=take.Duration+restBar*.5f*restRandom.Next(5)};
        }
        ChoosePath();
        if(first)Remember(starts,take.Kind);
        if(forced==Moment.None)Remember(history,take.Kind);
        rhythm=forced==Moment.None?(restRandom.NextSingle()-.5f)*.54f:0;
        gestureTime=forced==Moment.None?.12f+restRandom.NextSingle()*.55f:.18f;
        earSide=take.Sweep<0?-1:1;
        stirAt=arranged?.41f:Between(.35f,.59f);
        curiosity=arranged?1:restRandom.Next(5)==0?0:Between(.55f,1);
        lickPace=arranged?9.1f:Between(7.7f,10.3f);
        lickOffset=arranged?0:Between(0,Tau);
        washPaw=take.Kind==Moment.Wash&&take.Sweep<0?0:1;
        cueAge=0;visitorClock=68;retreatAt=-1;ripplePlayed=false;
        PrepareLens(first);
    }

    private static float VisitorTime(Moment kind,float t){
        float pass=Math.Clamp((t-.085f)/.837f,0,1);
        return kind switch{Moment.Moth=>4+13.6f*pass,Moment.Robin=>19+13*pass,_=>68};
    }

    private void DirectRest(float dt){
        cueAge+=dt;
        if(retreatAt>=0?cueAge>retreatAt+2.86f:cueAge>=take.Duration)NextTake(false);
        var type=take.Kind;
        float progress=Progress;
        visitorClock=VisitorTime(type,progress);
        // Fade the fox's attention while the guest flies on from its current
        // position. Rewinding the arrival would make it fly tail first.
        bool butterfly=type==Moment.Moth;
        if(butterfly||type==Moment.Robin){
            if(retreatAt<0&&Max(Rain,Shelter)>(butterfly?.28f:.48f)){
                retreatAt=cueAge;retreatClock=visitorClock;
            }
            if(retreatAt>=0)visitorClock=retreatClock;
        }
        if(type==Moment.Water&&progress>.43f&&!ripplePlayed){
            ripplePlayed=true;Ripple(XZ(shore));
        }
        if(type==Moment.Drizzle&&progress>.62f&&!ripplePlayed&&wetFur>.29f&&Snow<.42f){
            ripplePlayed=true;shake=.89f;
            Droplets(head.GlobalPosition,true);
            if(!foley.Playing)Foley("splash");
        }
        StepMeditation(dt);
        RestWorld(dt);
        alertTime=Smooth(alertTime,calling>0?1:0,Damp(calling>0?6:1.28f,dt));
        float drift=take.Sweep;
        float look=.29f*Sin(cueAge*.75f+drift)*drift;
        float nod=.064f*Sin(cueAge*.67f)-.104f*Rain*(1-treeCover);
        float interested=Ramp(progress,.08f,.23f,.75f,.91f);
        switch(type){
            case Moment.Moth:
                look=Smooth(look,.32f,Approach);nod+=.212f*Approach;
                break;
            case Moment.Robin:
                look=Smooth(look,-.47f,Perch);nod+=.413f*Perch;
                break;
            case Moment.Scent:
                float air=Scenting;
                float puff=Sin(19*cueAge)*Ramp(progress,.32f,.36f,.51f,.57f);
                look=Smooth(look,.91f*WindDir.Dot(Forward(angle).Orthogonal()),air);
                nod+=(.58f+.051f*puff)*air;
                break;
            case Moment.Stretch:
                look*=1-Stretch;
                nod-=.23f*Stretch;
                break;
            case Moment.Snowflake:
                look=Smooth(look,drift*.29f*Sin(progress*8),interested);
                nod+=.61f*Ramp(progress,.13f,.29f,.42f,.56f)+.23f*FlakeContact
                    -.26f*Ramp(progress,.624f,.66f,.682f,.755f);
                break;
            case Moment.Drizzle:
                nod+=Sin(progress*Tau)*.29f;
                look+=.31f*WindDir.Dot(Forward(angle).Orthogonal());
                break;
            case Moment.Twilight:
            case Moment.Above:
                nod+=.44f*interested;
                break;
            case Moment.Neighbour:
            case Moment.Water:
            case Moment.ValleyView:
                var target=type==Moment.Neighbour&&neighbour!=null?neighbour.Position:
                    type==Moment.Water?XZ(shore):XZ(location+horizon*7);
                float bearing=Atan2(location.X-target.X,location.Y-target.Z);
                look=Smooth(look,Math.Clamp(Mathf.AngleDifference(angle,bearing),-.93f,.93f),interested);
                nod+=(type==Moment.ValleyView?.15f:-.179f)*interested;
                break;
            case Moment.Listen:
                look+=drift*.51f*Ramp(progress,.19f,.27f,.43f,.55f);
                nod+=.21f*Ramp(progress,.15f,.25f,.54f,.69f);
                break;
        }
        if(notice>0){
            var bearing=attention-head.GlobalPosition;
            float yawTo=Mathf.AngleDifference(angle,Atan2(-bearing.X,-bearing.Z));
            float pitchTo=Atan2(bearing.Y,new Vector2(bearing.X,bearing.Z).Length());
            look=Smooth(look,Math.Clamp(yawTo,-.91f,.91f),.82f*notice);
            nod=Smooth(nod,Math.Clamp(pitchTo,-.39f,.55f),.7f*notice);
        }
        restPitch=Smooth(restPitch,nod,Damp(5.3f,dt));
        restLook=Smooth(restLook,look,Damp(4.8f,dt));
    }

    // One foreground crystal, built only when the first snow visit occurs.
    private MeshInstance3D? iceStar;
    private void FloatSnowflake(){
        float f=Progress;
        float amount=take.Kind==Moment.Snowflake?Ramp(f,.14f,.22f,.632f,.708f)*Snow:0;
        if(amount<.005f){
            if(iceStar!=null&&iceStar.Visible)iceStar.Visible=false;
            return;
        }
        if(iceStar==null){
            var grain=new ImmediateMesh();
            var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor=new Color("e4faff"),EmissionEnabled=true,Emission=new Color("8ecdea"),
                CullMode=BaseMaterial3D.CullModeEnum.Disabled};
            grain.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
            void Ray(Vector3 point,Vector3 tip,float width){
                var edge=(tip-point).Normalized().Cross(Vector3.Back)*width;
                var middle=point.Lerp(tip,.42f);
                foreach(int side in new[]{-1,1}){
                    grain.SurfaceSetColor(side==1?new Color("d7fcff"):new Color("76bcdc"));
                    grain.SurfaceAddVertex(point);grain.SurfaceAddVertex(middle+side*edge);grain.SurfaceAddVertex(tip);
                }
            }
            mat.VertexColorUseAsAlbedo=true;
            for(int i=0;i<6;i++){
                var axis=new Vector3(Cos(i*Tau/6),Sin(i*Tau/6),0);
                var perp=axis.Cross(Vector3.Back);
                Ray(Vector3.Zero,axis,.062f);
                Ray(axis*.22f,(axis*.5f+perp*.8660254f)*.22f,.032f);
                Ray(axis*.77f,axis*1.04f,.068f);
                for(int sign=-1;sign<=1;sign+=2){
                    var branch=axis*.57f+perp*(.82f*sign);
                    Ray(axis*.32f,axis*.32f+branch*.34f,.049f);
                    Ray(axis*.55f,axis*.55f+branch*.29f,.055f);
                    Ray(axis*.74f,axis*.74f+branch*.15f,.037f);
                    Ray(axis*.32f+branch*.15f,axis*.48f+branch*.15f,.029f);
                }
            }
            grain.SurfaceEnd();
            iceStar=new MeshInstance3D{Mesh=grain,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            AddChild(iceStar);
        }
        iceStar.Visible=true;
        float hover=1-Ease(.15f,.485f,f);
        float size=Featured.Size;
        var drift=new Vector3(.26f*Sin(cueAge*2.7f)+.22f*take.Sweep,1.43f,-.19f);
        iceStar.Position=Nose+(new Vector3(0,.036f,-.005f)+drift*hover)*size;
        iceStar.Rotation=new(.29f+.61f*hover,angle-.48f*take.Sweep,cueAge*1.6f*hover+.41f);
        iceStar.Scale=Vector3.One*(.056f*size*amount);
    }

    private void RestGestures(float seated){
        MeditationGestures(seated);
        float listen=take.Kind==Moment.Listen?Ramp(Progress,.14f,.22f,.47f,.61f):0;
        float shift=seated*restLook;
        float twitch=seated*Sin(cueAge*18)*Ramp(Progress-gestureTime,0,.025f,.051f,.086f);
        float wind=Scenting;
        float flick=FlakeContact*Ramp(Progress,.58f,.61f,.64f,.67f);
        for(int i=0;i<2;i++){
            float side=2*i-1;
            float listenUp=side==earSide?Stir:.13f*Stir;
            ears[i].Rotation+=new Vector3(-.32f*Chin+.53f*listenUp,.22f*listenUp*side,side*(.29f*Chin-.23f*listenUp));
            float follow=notice*(.11f+side*.08f)*driftSide;
            ears[i].Rotation+=new Vector3(listenAt*(side==driftSide?.19f:.04f),follow,0);
            ears[i].Rotation+=new Vector3(.19f*listen-.24f*Drowsy-.37f*Stretch+.17f*wind,shift*(.39f+.16f*side)+.17f*flick,side*(.21f*Drowsy+twitch*.14f));
        }
        tail.Rotation+=new Vector3(.09f*listenAt,.12f*notice*Sin(cueAge*2.7f),0);
        tail.Rotation+=new Vector3(.044f*seated*Sin(cueAge*2.7f)-.24f*Stretch,.084f*shift+.107f*listen+.28f*Stretch*Sin(cueAge*3.1f),0);
        head.Position+=new Vector3(0,.066f*wind,-.06f*wind);
        head.Rotation+=new Vector3(.084f*flick,0,.178f*flick*Sin(cueAge*23));
        head.Rotation+=new Vector3(0,0,.18f*shift+.13f*listen);
        if(take.Kind==Moment.Nap&&calling==0){
            float lead=arranged?0:(stirAt-.35f)*4.7f;
            float yawn=curiosity*Ramp(cueAge-lead,2.2f,3.01f,3.5f,4.36f)*(1-alertTime);
            if(yawn>0){
                head.Rotation+=new Vector3(.23f*yawn,0,.11f*yawn);
                float eyes=Max(Max(Doze,Drowsy),Max(Blink(tick),yawn*.96f));
                Bend(head,new(.116f*yawn,eyes,EyeHeight,eyes));
            }
        }
    }

    // FieldTest may explicitly opt into a live shot without changing the scripted reel.
    private void StageRest(Moment kind,float fraction){
        if(!capturing||!zen)throw new InvalidOperationException("StageRest requires the seated field test.");
        stagedRest=true;SurveySeat();NextTake(false,kind);
        cueAge=take.Duration*Math.Clamp(fraction,0,.94f);
        zenAge=Max(zenAge,cueAge);
    }

    private float fromYaw,fromRadius,fromElevation,deltaYaw,blendTime,entryBlur;
    private float focusDistance,restLift;
    private Vector3 companionStart,companionAim;
    private float companionWeight;

    private float LensClearance(float azimuth,float reach){
        float score=0;
        var ray=new Vector2(Sin(azimuth),Cos(azimuth));
        foreach(var item in seatObstacles){
            var delta=new Vector2(item.X,item.Y)-location;
            float depth=delta.Dot(ray);
            if(depth<.56f||depth>reach+.59f)continue;
            float edge=Abs(delta.Cross(ray))-item.Z;
            score+=Ease(-.31f,.96f,edge)-1;
        }
        return score;
    }

    private void PrepareLens(bool first){
        if(!first){entryCam=cam.Position;entryAim=lastAim;entryFov=cam.Fov;}
        var from=entryCam-entryAim;
        fromYaw=Atan2(from.X,from.Z);
        fromRadius=Max(1.2f,from.Length());
        fromElevation=Asin(Math.Clamp(from.Y/fromRadius,-1,1));
        entryBlur=first?0:cinema.DofBlurAmount;
        if(first||stagedRest)focusDistance=fromRadius;
        // The last camera position already contains the previous terrain correction.
        restLift=0;
        companionAim=companionStart=neighbour?.Position??actor.Position;
        companionWeight=1;

        float side=take.Sweep>0?1:-1;
        float desired=angle+side*2.15f;
        var water=shore-location;
        var other=companionStart-actor.Position;
        float reach=4.5f;
        switch(take.Kind){
            case Moment.Moth:desired=angle+2.52f;break;
            case Moment.Robin:desired=angle-2.36f;break;
            case Moment.Wash:desired=angle+(washPaw==1?1:-1)*2.06f;break;
            case Moment.Stretch:desired=angle+side*1.41f;break;
            case Moment.Snowflake:desired=angle+side*2.68f;break;
            case Moment.Scent:desired=angle+side*1.98f;break;
            case Moment.Nap:desired=angle-2.09f;break;
            case Moment.Chin:desired=angle+side*2.98f;break;
            case Moment.Water:desired=Atan2(-water.X,-water.Y)+.69f*side;reach=7;break;
            case Moment.Neighbour:desired=Atan2(-other.X,-other.Z)+PI*.5f*side;reach=7;break;
            case Moment.Twilight:desired=Atan2(-sun.X,-sun.Z)+.14f*side;reach=6;break;
            case Moment.ValleyView:desired=Atan2(-horizon.X,-horizon.Y);reach=12;break;
            case Moment.Above:desired=fromYaw+.7f*side;break;
        }
        if(!arranged&&take.Kind is not (Moment.Moth or Moment.Robin or Moment.Wash or Moment.Snowflake)){
            if(meditation==Meditation.Petal){desired=angle+side*2.52f;reach=3;}
            if(meditation==Meditation.Dream){desired=angle-2.09f;reach=4;}
        }
        float clearance=LensClearance(desired,reach);
        float best=desired;
        for(int i=1;i<=6&&clearance<-.04f;i++){
            float candidate=desired+(i%2==0?1:-1)*((i+1)/2)*.21f;
            float trial=LensClearance(candidate,reach)-Abs(candidate-desired)*.27f;
            if(trial>clearance){best=candidate;clearance=trial;}
        }
        // Compute the arc once. Recomputing the shortest path during the sweep
        // would cause a jump whenever the moving camera crosses the opposite side.
        deltaYaw=Mathf.AngleDifference(fromYaw,best);
        blendTime=arranged?Min(take.Duration*.39f,2.52f+.8f*Abs(deltaYaw)):
            Min(take.Duration*.54f,3.8f+1.91f*Abs(deltaYaw));
    }

    private void FrameRest(float dt){
        float f=Progress;
        float size=Featured.Size;
        float mix=Ease(delay,delay+blendTime,cueAge);
        float middle=arranged?Ramp(f,.14f,.46f,.64f,1):Ramp(f,.09f,holdAt,Min(.86f,holdAt+.16f),1);
        float swing=take.Sweep*(Ease(.03f,1,f)-.5f);
        var shoulder=actor.Position+Vector3.Up*(size*.88f);
        var face=head.GlobalPosition;
        var aim=shoulder.Lerp(face,.49f);
        var focus=face;
        float span=4.5f,rise=.55f,fov=43,blur=.16f;
        float near=.72f,far=.81f;
        switch(take.Kind){
            case Moment.Moth:
                // Rack focus from the face to the visitor when it touches the muzzle.
                aim=face.Lerp(Nose,.33f)+Vector3.Up*(size*.084f);
                focus=face.Lerp(Nose,.65f*Approach);
                span=Smooth(3.43f,2.08f,Approach);rise=.22f-.13f*Approach;
                fov=40-4*Approach;blur=.2f+.21f*Approach;near=.38f;far=.43f;swing*=.53f;
                break;
            case Moment.Robin:
                aim=face+Vector3.Up*(size*(.15f+.08f*Perch));
                focus=face+Vector3.Up*(.27f*Perch*size);
                span=3.71f-1.08f*Perch;rise=.51f-.34f*Perch;
                fov=44-5*Perch;blur=.19f+.16f*Perch;swing*=.67f;
                break;
            case Moment.Wash:
                aim=shoulder.Lerp(face,.52f)+XZ(Forward(angle)*(.15f*size));
                focus=face.Lerp(Nose,.62f*Wash);
                span=3.48f-.89f*middle;rise=.41f+.43f*middle;blur=.24f;fov=39;
                break;
            case Moment.Chin:
                aim=face.Lerp(Nose,.28f)+Vector3.Up*size*(.073f-.12f*Chin);
                span=4.52f-1.82f*middle;rise=.59f-.5f*Chin;
                focus=face.Lerp(Nose,.32f+.19f*middle);
                near=.41f;far=.53f;blur=.16f+.15f*middle;fov=39;swing*=.53f;
                break;
            case Moment.Nap:
                aim=shoulder.Lerp(face,.71f)-Vector3.Up*(.074f*Doze);
                float high=take.Sweep<0?middle:0;
                span=3.81f-1.16f*Doze+1.84f*high;rise=.53f-.35f*Doze+3.99f*high;
                fov=41-4*middle;blur=.19f+.16f*Doze-.25f*high;swing*=1.24f;
                break;
            case Moment.Stretch:
                aim=shoulder.Lerp(face,.32f)-Vector3.Up*(.24f*Stretch*size);
                span=5.1f-.57f*middle;rise=.87f-.72f*middle;
                fov=41;blur=.16f;swing*=.83f;
                break;
            case Moment.Scent:
                aim=face+XZ(Forward(angle+restLook)*(.32f*size),(.09f+.23f*middle)*size);
                span=4.51f-1.6f*middle;rise=.42f-1.1f*middle;
                blur=.18f+.13f*middle;fov=41;swing*=1.24f;
                break;
            case Moment.Snowflake:
                aim=face.Lerp(Nose,.46f)+Vector3.Up*(size*(.32f-.23f*middle));
                focus=face.Lerp(Nose,.74f*middle);
                span=3.64f-1.61f*middle;rise=.32f-.29f*middle;
                fov=38;blur=.22f+.16f*middle;near=.34f;far=.43f;swing*=.47f;
                break;
            case Moment.Listen:
                aim=face+XZ(Forward(angle+restLook)*(.24f*size),.075f*size);
                span=3.46f-.75f*middle;rise=.71f-.87f*middle;fov=41;blur=.28f;
                break;
            case Moment.Water:
                var reflected=XZ(shore,.1f);
                var bank=reflected-shoulder;
                aim=shoulder+bank*(.23f+.16f*middle);
                focus=face.Lerp(reflected,Ramp(f,.32f,.46f,.61f,.77f));
                rise=(1.34f+.15f*bank.Length()+.84f*middle)/size;
                span=(3.47f+.58f*bank.Length())/size;blur=.093f+.064f*middle;
                fov=48;swing*=.67f;break;
            case Moment.Neighbour:
                var friend=neighbour?.Position??companionStart;
                // Let an animal leave the composition. Do not keep pulling focus
                // towards empty grass or jerk the lens around a fleeing hare.
                float visible=neighbour?.Visible==true?1-Ease(1.68f,4.6f,friend.DistanceTo(companionStart)):0;
                companionWeight=Smooth(companionWeight,visible,Damp(.92f,dt));
                companionAim=companionAim.MoveToward(friend,dt*1.1f);
                var target=shoulder.Lerp(companionAim+Vector3.Up*.69f,companionWeight);
                float gap=target.DistanceTo(shoulder);
                aim=shoulder.Lerp(target,.41f+.093f*middle);
                focus=face.Lerp(target,middle);
                span=(2.51f+gap*.85f-.65f*middle)/size;
                rise=(.84f+.74f*(1-middle))/size;fov=45;blur=.12f;near=1.35f;far=1.52f;
                break;
            case Moment.Drizzle:
                aim=shoulder.Lerp(face,.68f)+Vector3.Up*(.23f*middle);
                span=3.35f+.72f*middle;rise=.64f-.91f*middle;blur=.18f;fov=42;
                break;
            case Moment.Above:
                aim=shoulder+Vector3.Up*(.19f*middle);
                span=(4.27f-3.49f*middle)/size;rise=(1.51f+14.43f*middle)/size;
                fov=46+9*middle;blur=.15f*(1-middle);swing*=1.93f;
                break;
            case Moment.Twilight:
                aim=shoulder+Vector3.Up*(.54f+.77f*middle);
                span=(4.62f+1.3f*middle)/size;rise=(-.47f-.94f*middle)/size;
                blur=.06f*(1-middle);fov=51+4*middle;swing*=.59f;
                break;
            case Moment.ValleyView:
                aim=shoulder+XZ(horizon*(middle*1.35f),1.53f*middle);
                span=(5.28f+10.27f*middle)/size;rise=(1.65f+6.46f*middle)/size;
                fov=48+6*middle;blur=.11f*(1-middle);swing*=.76f;
                break;
        }
        Glide(f,size,ref aim,ref focus,ref span,ref rise,ref fov,ref swing,ref blur);
        span*=size*take.Reach;rise*=size;
        // Give the opening room to breathe, then move in for contact.
        if(!arranged&&!Underground&&take.Kind is not (Moment.Above or Moment.ValleyView)){
            float detail=Max(Max(Wash,Perch),Max(Approach,FlakeContact));
            float widen=(1-detail)*(.13f+.15f*(1-middle)+.055f*Sin(take.Sweep+zenAge*.16f));
            span*=1+widen;
            rise+=size*widen*.64f;
        }
        MeditationLens(size,shoulder,face,ref aim,ref focus,ref span,ref rise,ref fov,ref swing,ref blur,ref near,ref far);
        float pan=(deltaYaw+swing)*mix;
        float panSpeed=.47f-.36f*Soaring-.18f*Dreaming-.12f*Macro;
        entryPan=arranged?pan:Mathf.MoveToward(entryPan,pan,dt*panSpeed);
        float azimuth=fromYaw+entryPan;
        float elevation=Smooth(fromElevation,Atan2(rise,span),mix);
        float radius=Smooth(fromRadius,Sqrt(span*span+rise*rise),mix);
        var desired=entryAim.Lerp(aim,mix);
        lastAim=lastAim.Lerp(desired,Damp(take.Kind==Moment.Neighbour?3.2f:8.7f,dt));
        var offset=new Vector3(Sin(azimuth)*Cos(elevation),Sin(elevation),Cos(azimuth)*Cos(elevation))*radius;
        // A clear final angle can still pass through a rock during the orbit.
        if(!arranged&&!Underground&&radius>1.55f&&elevation<.85f)
            offset*=BreathCameraRadius(lastAim,offset/radius,radius)/radius;
        var pos=lastAim+offset;
        // Preserve the line of sight across uneven banks, including at the ends of an orbit.
        float liftNeeded=0;
        for(int i=2;i<=7;i++){
            float u=i/7f;
            var p=lastAim+offset*u;
            float floor=Max(0,Height(p.X,p.Z))+.24f;
            liftNeeded=Max(liftNeeded,(floor-p.Y)/u);
        }
        restLift=Smooth(restLift,liftNeeded,Damp(liftNeeded>restLift?12:3.3f,dt));
        pos.Y=Max(pos.Y+restLift,Max(0,Height(pos.X,pos.Z))+.24f);
        cam.Position=pos;cam.LookAt(lastAim);
        cam.Fov=Smooth(entryFov,fov,mix);
        focusDistance=Smooth(focusDistance,pos.DistanceTo(focus),Damp(8,dt));
        cinema.DofBlurFarDistance=focusDistance+far;
        cinema.DofBlurFarTransition=2.2f+4*middle*(1-blur*2);
        cinema.DofBlurNearDistance=Max(.05f,focusDistance-near);
        cinema.DofBlurAmount=Smooth(entryBlur,blur*(DetailLevel==0?.36f:1),mix);
    }

    private float BreathCameraRadius(Vector3 aim,Vector3 direction,float radius){
        var axis=new Vector2(direction.X,direction.Z);
        float limit=radius;
        foreach(var item in seatObstacles){
            var v=new Vector2(item.X-aim.X,item.Y-aim.Z);
            float depth=axis.Dot(v)/Max(.001f,axis.LengthSquared());
            if(depth<1.28f||depth>radius+item.Z+.5f)continue;
            float open=Ease(item.Z+.22f,item.Z+1.04f,(v-axis*depth).Length());
            limit=Min(limit,Smooth(Max(1.47f,depth-item.Z-.38f),radius,open));
        }
        return limit;
    }

    private void CheckRestDirection(){
        restChecked=true;
        var rng=new Random(781);
        int seen=0;
        for(int i=0;i<5;i++){
            var env=new RestPlace(i==1?1:0,i==2?.93f:i==4?.66f:0,i==2?.97f:0,i==3?.76f:0,.74f,0,i==0,i==3,i==4,i);
            Moment[] log=[Moment.None,Moment.None,Moment.None,Moment.None];
            Moment[] intros=[Moment.None,Moment.None,Moment.None];
            for(int j=0;j<90;j++){
                bool first=j<30||j%4==0;
                var shot=ChooseTake(env,log,first?intros:[],rng.NextSingle(),rng.NextSingle(),rng.NextSingle(),4.3f);
                var kind=shot.Kind;
                if(kind==Moment.None||kind==log[0]||kind==log[1]||first&&Array.IndexOf(intros,kind)>=0||!first&&Array.IndexOf(log,kind)>=0||shot.Duration<9||
                    (kind is Moment.Moth or Moment.Robin)&&(env.Exposure>.5f||env.Night>.99f)||
                    kind==Moment.Water&&!env.Water||kind==Moment.Neighbour&&!env.Company||
                    kind==Moment.Snowflake&&env.Snow<.55f||kind==Moment.Drizzle&&env.Snow>.5f)
                    throw new InvalidOperationException("Rest planner repeated or selected an unavailable shot.");
                if(first)Remember(intros,kind);
                Remember(log,kind);seen|=1<<(int)kind;
            }
        }
        // Under clear skies all four familiar encounters must have a chance
        // to play. Sample different choices and cooldowns, never the film path.
        var sunlit=new RestPlace(0,0,0,.24f,.32f,0,true,true,false,0);
        var variations=new HashSet<int>();
        for(int run=0;run<512;run++){
            var queue=new int[favourites.Length];
            Moment[] log=[Moment.None,Moment.None,Moment.None,Moment.None];
            int seenHere=0,order=0;
            for(int j=0;j<72;j++){
                var kind=ChooseTake(sunlit,log,[],rng.NextSingle(),rng.NextSingle(),rng.NextSingle(),4.3f,queue).Kind;
                if(kind==Moment.None||Array.IndexOf(log,kind)>=0)throw new InvalidOperationException("Repeated sunny scene");
                Remember(log,kind);
                for(int k=0;k<queue.Length;k++){
                    if(kind==favourites[k]){
                        if((seenHere&(1<<k))==0){order=order*10+k+1;seenHere|=1<<k;}
                        queue[k]=-rng.Next(1,5);
                    }else if(++queue[k]>9)throw new InvalidOperationException("Starved encounter");
                }
                if(j==5&&(seenHere&7)!=7||j==8&&seenHere!=15)throw new InvalidOperationException("Late sunny visit");
            }
            variations.Add(order);
        }
        if(variations.Count<12)throw new InvalidOperationException("Predictable visits");
        GD.Print($"Ember test: 512 sunny walks, {variations.Count} encounter orders OK.");
        // Old saves have no rest section. Read a full history back through the
        // same ConfigFile code used by the game and ignore malformed entries.
        var saved=JournalConfig();
        var probe=new ConfigFile();
        probe.SetValue("rest","opening0","Stretch");
        probe.SetValue("rest","opening1","Scent");
        probe.SetValue("rest","opening2","unknown");
        ReadRest(probe);
        var roundTrip=JournalConfig();
        ReadRest(new ConfigFile());
        ReadRest(roundTrip);
        if(openings[0]!=Moment.Stretch||openings[1]!=Moment.Scent||openings[2]!=Moment.None)
            throw new InvalidOperationException("Rest opening history not retained.");
        ReadRest(saved);
        if(seen!=(1<<(int)Moment.None)-1||
            Ramp(VisitorTime(Moment.Moth,.5f),4,9.3f,13.4f,17.6f)<.99f||
            Ramp(VisitorTime(Moment.Robin,.5f),19,23.1f,28,32)<.99f)
            throw new InvalidOperationException("Missing rest scene or visitor landing.");
        GD.Print("Ember test: 450 rest decisions, all fifteen scenes, guest timing, climate and repeat protection OK.");
    }
}
