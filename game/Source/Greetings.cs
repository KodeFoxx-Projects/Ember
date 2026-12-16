using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // Invite residents already in the scene. The second visitor hears the first
    // one with a small delay. No model is spawned or moved by the call itself.
    private readonly Random helloRandom=new();
    private readonly int[] flowerGuests=new int[Blooms];
    private float flowerTime,flowerEnd,flowerTurn;
    private int greetingNumber;

    private void ClearGreeting(){
        if(visit==Visit.Leading){visit=Visit.Away;bird.Visible=false;reply=0;robinSite=-1;}
        Array.Clear(flowerGuests);
        flowerTime=flowerEnd=0;
        foreach(var h in hares)if(h!=null)h.Welcome=h.Hesitate=0;
        foreach(var g in denGuests)g.VisitTime=g.VisitEnd=g.Response=0;
    }

    private bool GreetFauna(){
        if(Underground)return InviteBelow();
        if(zen||demo||Shelter>.38f||speed>1.55f||CanGreet()||Meeting||greetingTime>0)return false;
        Hare? leader=null;
        float nearestRange=9.8f;
        foreach(var h in hares){
            float range=h.Point.DistanceTo(location);
            if(h.Cover.Active||h.Running||range>nearestRange||range<1.6f)continue;
            nearestRange=range;leader=h;
        }
        if(leader!=null){
            float side=++greetingNumber%2==0?1:-1;
            InviteHare(leader,side,.37f+.53f*helloRandom.NextSingle());
            Hare? other=null;
            float limit=14.5f;
            foreach(var h in hares){
                if(h==leader||h.Cover.Active||h.Running)continue;
                float d=h.Point.DistanceTo(location);
                if(d<limit&&d>2){other=h;limit=d;}
            }
            if(other!=null&&helloRandom.Next(3)!=0)InviteHare(other,-side,1.42f+.57f*helloRandom.NextSingle());
            return true;
        }
        // Give the robin a turn between butterfly encounters, even in a meadow.
        if(world==2||flowerEnd>0||++greetingNumber%3==0)return false;
        int invited=0;
        int count=1+helloRandom.Next(3);
        for(int j=1;j<=count;j++){
            float distance=j==1?7.2f:10.4f;
            int best=-1;
            for(int i=0;i<Blooms;i++){
                if(flowerGuests[i]!=0)continue;
                float d=meadow[i].DistanceTo(location);
                if(d<distance){distance=d;best=i;}
            }
            if(best<0)break;
            flowerGuests[best]=++invited;
        }
        if(invited==0)return false;
        flowerTime=0;flowerEnd=7.6f+helloRandom.NextSingle()*3.4f;
        flowerTurn=greetingNumber%2==0?1:-1;
        return true;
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
