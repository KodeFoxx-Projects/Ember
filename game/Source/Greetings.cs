using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // Calling invites an animal already in the scene.
    private readonly Random helloRandom=new();
    private readonly int[] flowerGuests=new int[Blooms];
    private float flowerTime,flowerEnd,flowerTurn;
    private int greetingNumber;

    private void ClearGreeting(){
        if(visit==Visit.Leading){visit=Visit.Away;bird.Visible=false;reply=0;robinSite=-1;}
        Array.Clear(flowerGuests);
        flowerTime=flowerEnd=gullTime=0;
        foreach(var h in hares)if(h!=null)h.Welcome=h.Hesitate=0;
        foreach(var g in denGuests)g.VisitTime=g.VisitEnd=g.Response=0;
    }

    // One resident at the trailhead, the others beside field sites 2 and
    // 4. Flocks, flower patches and grazing animals are scenery, not extra
    // encounters. The resident borrows a real rig from its own species.
    private enum Resident { None, Doe, Hare, Butterfly, Robin, Gull }
    private Resident[] LocalResidents=[];
    private readonly Vector2[] residentHomes=new Vector2[6];
    private bool HasResident(Resident kind)=>Array.IndexOf(LocalResidents,kind)>=0;
    private Vector2 ResidentHome(Resident kind)=>residentHomes[(int)kind];
    private float gullTime,gullTurn;
    private Vector2 gullPoint;

    private void PlanResidents(System.Text.Json.JsonElement plan){
        Array.Clear(residentHomes);
        LocalResidents=new Resident[plan.GetArrayLength()];
        int index=0;
        foreach(var entry in plan.EnumerateArray()){
            var kind=entry[0].GetString() switch {
                "deer"=>Resident.Doe,"hare"=>Resident.Hare,"moth"=>Resident.Butterfly,
                "robin"=>Resident.Robin,"gull"=>Resident.Gull,
                _=>throw new FormatException("Unknown resident in map")
            };
            LocalResidents[index++]=kind;
            residentHomes[(int)kind]=new(entry[1].GetSingle(),entry[2].GetSingle());
        }
        gullTime=0;gullPoint=ResidentHome(Resident.Gull);
    }

    private Resident NearbyResident(){
        if(Underground||zen||demo||benchmark||choosing||photo||calling>0||picking!=null||rest>0||
            act>0||lift>0||coil>0||speed>=.9f||Shelter>=.38f||Meeting||greetingTime>0||
            nearest>=0||nearPlant!=null||DoorPrompt!=""||location.DistanceSquaredTo(Spot(2))<25||
            Height(location.X,location.Y)<.41f)return Resident.None;
        foreach(var kind in LocalResidents){
            switch(kind){
                case Resident.Doe when CanGreet():return kind;
                case Resident.Hare:
                    var h=hares[0];
                    float distance=location.DistanceTo(h.Point);
                    if(h.Root.Visible&&!h.Cover.Active&&!h.Running&&h.Welcome<=0&&distance is >=1.6f and <7.5f)return kind;
                    break;
                case Resident.Butterfly when flowerEnd<=0&&lastFlight[0].DistanceSquaredTo(location)<42:return kind;
                case Resident.Robin when visit==Visit.Watching&&bird.Visible&&
                    ResidentHome(kind).DistanceSquaredTo(location)<42:return kind;
                case Resident.Gull when gullTime<=0&&gullPoint.DistanceSquaredTo(location)<49:return kind;
            }
        }
        return Resident.None;
    }
    private void AnswerResident(Resident kind){
        DiscoverNote(Notes[EncounterChapter*5+(int)kind-1]);
        float turn=++greetingNumber%2==0?1:-1;
        switch(kind){
            case Resident.Doe:CallDeer();return;
            case Resident.Hare:
                InviteHare(hares[0],turn,.37f+.53f*helloRandom.NextSingle());break;
            case Resident.Butterfly:
                flowerGuests[0]=1;flowerTime=0;flowerEnd=7.6f+helloRandom.NextSingle()*3.4f;flowerTurn=turn;
                break;
            case Resident.Robin:
                birdSide=turn;flight=10.4f;reply=.37f;ChangeVisit(Visit.Following);
                break;
            case Resident.Gull:
                gullTime=6.4f;gullTurn=turn;break;
        }
        PulsePad(.08f,.055f,.1f);
    }

    private void GreetingStep(float dt){
        if(dt<=0||flowerEnd<=0)return;
        flowerTime+=dt;
        if(zen||speed>3.1f||Shelter>.34f)flowerEnd=Min(flowerEnd,flowerTime+3);
        if(flowerTime<flowerEnd)return;
        Array.Clear(flowerGuests);
        flowerEnd=0;
    }

    private float ButterflyCircle(int i,ref Vector2 p){
        int order=flowerGuests[i];
        if(order==0)return 0;
        float delay=.64f*(order-1);
        float blend=Ease(delay,delay+2.8f,flowerTime)*(1-Ease(flowerEnd-3,flowerEnd,flowerTime));
        float t=flowerTime*flowerTurn+order*2.15f;
        float radius=1.13f+.21f*order+.39f*Sin(t*1.6f);
        var goal=location+Vector2.FromAngle(t)*radius;
        p=p.Lerp(goal,blend);
        return blend;
    }

    private void InviteHare(Hare h,float side,float delay){
        if(h.Welcome>0){h.Turn=-h.Turn;h.Hesitate=.54f;h.Welcome=Max(h.Welcome,4.2f);return;}
        h.Hesitate=delay;
        h.Welcome=7.8f+helloRandom.NextSingle()*3.2f;
        h.Turn=side;
    }

    private bool InviteBelow(){
        DenGuest? leader=null;
        float range=10;
        foreach(var g in denGuests){
            float d=location.DistanceTo(g.Point);
            if(d<range){range=d;leader=g;}
        }
        if(leader==null||speed>1.8f)return false;
        int order=0;
        foreach(var g in denGuests){
            if(g!=leader&&(g.Point.DistanceTo(leader.Point)>11.5f||g.Point.DistanceTo(location)>13))continue;
            if(g.VisitEnd>0){g.Direction=-g.Direction;continue;}
            g.VisitTime=g==leader?0:-.91f-.44f*order++;
            g.VisitEnd=5.8f+helloRandom.NextSingle()*2.9f;
            g.Direction=g.Side*(helloRandom.Next(2)==0?1:-1);
        }
        return true;
    }

    private void CheckGreeting(){
        Enter(0);
        float weather=Shelter;
        Shelter=0;
        var h=hares[0];
        location=h.Point+new Vector2(4,0);
        var original=h.Point;
        InviteHare(h,1,.65f);
        UpdateHares(.2f);
        RequireProfile(h.Point==original&&h.Alert>.4f&&h.Hesitate>0,"hare listens before hopping");
        speed=6;UpdateHares(.1f);
        RequireProfile(h.Welcome<=0,"sprinting ends the invitation");
        speed=0;Shelter=weather;
        flowerGuests[0]=1;flowerEnd=8;flowerTurn=1;flowerTime=3;
        var p=meadow[0];GreetingStep(0);
        RequireProfile(ButterflyCircle(0,ref p)>.99f&&flowerTime==3&&p.DistanceTo(location)<2,"butterfly visit");
        ClearGreeting();
        RequireProfile(flowerGuests[0]==0&&h.Welcome==0,"residents released");
    }
}
