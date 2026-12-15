using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private readonly Random fishRandom=new();
    private Minnow[] tideSchool=[];
    private float lastFishCall=-10;

    private bool GreetFish(){
        // Only existing swimmers respond. An empty cave (including the
        // foundry) cannot address the hidden shoal in the world above.
        if(Foundry)return false;
        if(Underground&&location.DistanceSquaredTo(CavePoolCenter)>4)
            foreach(var crab in denGuests)
                if(crab.Point.DistanceSquaredTo(location)<4)return false;
        var fish=Underground?tideSchool:shoal;
        float reach=Underground?5.2f:8;
        bool answered=false;
        bool startled=speed>3.1f||impact>.08f||fishRandom.Next(5)==0;
        foreach(var f in fish){
            float distance=f.Point.DistanceTo(location);
            if(distance>reach)continue;
            f.Shy=startled||fishRandom.Next(6)==0;
            f.Latency=.12f+.047f*distance+.25f*fishRandom.NextSingle();
            f.Response=f.Shy?1.44f:4.7f+1.6f*fishRandom.NextSingle();
            f.Answered=false;
            answered=true;
        }
        if(answered)lastFishCall=tick;
        return answered;
    }

    private void FishAttention(Minnow f,float near,float dt,bool cave){
        if(tick-lastFishCall>7)f.Response=0;
        f.Latency=Max(0,f.Latency-dt);
        if(f.Latency<=0)f.Response=Max(0,f.Response-dt);
        bool called=f.Latency<=0&&f.Response>0;
        bool danger=near<(cave?.52f:1.04f)||near<(cave?1.44f:3.58f)&&(speed>3.63f||impact>.09f);
        float alarm=danger||called&&f.Shy?1:0;
        f.Alarm=Smooth(f.Alarm,alarm,Damp(alarm>0?6.7f:1.83f,dt));
        float interest=called&&!f.Shy?Ease(0,1.3f,f.Response):0;
        if(!called&&near<3.6f&&speed<.35f&&Sin(tick*.39f+f.Phase)>.63f)interest=.39f;
        f.Curious=Smooth(f.Curious,interest*(1-f.Alarm),Damp(2.35f,dt));
    }

    private Vector2 SwimTarget(Minnow f,Vector2 target){
        var delta=f.Point-location;
        var away=delta.LengthSquared()<.0001f?f.Direction:delta.Normalized();
        if(f.Curious>.01f){
            // Approach the nearest wet point on the bearing to the fox.
            // Never strand a fish if the player called from a dry bank.
            var inspect=location+away*(1.71f+.23f*Cos(f.Phase))+
                away.Orthogonal()*(f.Leader==null?.43f*Sin(f.Phase):.51f*f.Flank);
            for(int i=0;i<6;i++){
                var test=inspect.Lerp(f.Point,i*.17f);
                if(Height(test.X,test.Y)>-.51f)continue;
                target=target.Lerp(test,f.Curious);
                break;
            }
        }
        if(f.Alarm>.01f){
            var flee=f.Point+away.Rotated(.41f*Sin(f.Phase))*2.43f;
            target=target.Lerp(flee,f.Alarm);
        }
        return target;
    }
    private static void Fins(Minnow f){
        f.Rig.Bone[0]=Transform3D.Identity;
        f.Rig.Bone[1]=Pivot(new(0,0,.154f),0,(.53f+.19f*f.Alarm)*Sin(f.Beat));
        for(int i=0;i<2;i++){
            float side=i*2-1;
            f.Rig.Bone[2+i]=Pivot(new(side*.064f,-.019f,-.043f),0,0,side*(.42f*Sin(f.Beat+.8f)-.15f));
        }
        f.Rig.Apply();
    }

    private void SetupTideFish(Node3D root){
        var fish=FishModel(true);
        tideSchool=new Minnow[5];
        var center=new Vector2(CaveWaterSource.X,CaveWaterSource.Z);
        for(int i=0;i<tideSchool.Length;i++){
            float a=Tau*i/tideSchool.Length;
            var node=Group(root);
            var f=tideSchool[i]=new Minnow{Root=node,Rig=fish.Bind(node,pebble),
                Home=center,Point=center+Vector2.FromAngle(a)*.64f,Direction=Vector2.FromAngle(a+PI*.5f),
                Phase=a,Scale=.36f+.045f*(i%3),Beat=2.14f*i};
            node.Scale=Vector3.One*f.Scale;
        }
        TideFishStep(0);
    }
    private void TideFishStep(float dt){
        foreach(var f in tideSchool){
            var fromFox=f.Point-location;
            FishAttention(f,fromFox.Length(),dt,true);
            f.Phase+=dt*(.74f+f.Alarm*1.35f);
            var circle=Vector2.FromAngle(f.Phase);
            var target=f.Home+circle*new Vector2(.92f,.65f);
            var toward=(location-f.Home).Normalized();
            target=target.Lerp(f.Home+toward*.71f+circle*.31f,f.Curious*.83f);
            target+=fromFox.Normalized()*(f.Alarm*.94f);
            var delta=target-f.Point;
            var turn=Mathf.LerpAngle(f.Direction.Angle(),delta.Angle(),Damp(5+3*f.Alarm,dt));
            f.Direction=Vector2.FromAngle(turn);
            var step=f.Direction*(dt*(.64f+f.Alarm*.82f)*Min(1,delta.Length()*4));
            f.Point=f.Home+(f.Point+step-f.Home).LimitLength(1.05f);
            f.Beat+=dt*(7+8*f.Alarm);
            var waterline=WetStone(f.Point);
            f.Root.Position=waterline-Vector3.Up*(.078f-.042f*f.Curious+.012f*Sin(f.Beat*.6f));
            f.Root.Rotation=new(.09f*Sin(f.Beat*.61f),Atan2(-f.Direction.X,-f.Direction.Y),Sin(f.Beat*.43f)*.16f);
            Fins(f);
            if(f.Answered||f.Response<=0||f.Latency>0||Max(f.Curious,f.Alarm)<.63f)continue;
            f.Answered=true;
            CaveRing(waterline,.44f);
            if(!capturing&&cam.IsPositionInFrustum(waterline))DiscoverNote("fish");
        }
    }

    private void CheckShoal(){
        var saved=location;
        var lead=shoal[0];
        location=lead.Home+Vector2.Right*1.9f;
        RequireProfile(GreetFish()&&lead.Response>0&&Array.Exists(shoal,f=>f.Leader==lead&&f.Response>0),"shoal call");
        // Force both branches independently of the randomly selected reply.
        lead.Shy=false;lead.Response=5;
        for(int i=0;i<32;i++)FishAttention(lead,1.9f,.05f,false);
        RequireProfile(lead.Curious>.6f,"curious minnow");
        for(int i=0;i<12;i++)FishAttention(lead,.31f,.05f,false);
        RequireProfile(lead.Alarm>.8f,"minnow flees");
        foreach(var f in shoal)f.Response=f.Latency=f.Curious=f.Alarm=0;
        location=saved;
    }
    private void CheckTideFish(){
        var saved=location;
        location=new Vector2(CaveWaterSource.X,CaveWaterSource.Z+1.6f);
        RequireProfile(tideSchool.Length>0&&GreetFish(),"tide pool call");
        var start=Array.ConvertAll(tideSchool,f=>f.Point);
        for(int i=0;i<32;i++)TideFishStep(.05f);
        bool moved=false;
        for(int i=0;i<tideSchool.Length;i++)moved|=tideSchool[i].Point.DistanceTo(start[i])>.05f;
        RequireProfile(moved&&
            Array.TrueForAll(tideSchool,f=>f.Point.DistanceTo(f.Home)<=1.051f),"tide school stays in pool");
        location=saved;
    }
}
