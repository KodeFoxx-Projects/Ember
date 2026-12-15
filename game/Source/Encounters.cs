using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

namespace kf.ember.game;

public partial class Valley
{
    // Joint-local lofts carry the hide, with separate blinking eyelids and jaw.
    private const int Trunk=0, Neck=1, Face=2, Brush=3, Ear=4, Jaw=6, Legs=7;
    private readonly record struct Marking(int Joint,Transform3D Local,Color Tint);
    private sealed class Roe
    {
        public Node3D Root=null!,EyeLine=null!;
        public readonly Node3D[] Eyes=new Node3D[2];
        public readonly Node3D?[] Hide=new Node3D?[Legs+4*4];
        public readonly Transform3D[] Pose=new Transform3D[Legs+4*4];
        public MultiMesh Pelt=null!;
        public Vector2 Home,Point,Goal;
        public Refuge Cover;
        public float PoseAge;
        public float Size,Yaw,Offset,Clock,Stride,Pace,Walk,Run,Alert,Lower;
        public float Pause,Escape,Invite,Greet,Companion,Side;
    }

    private Roe[] deer=[];
    private Marking[] markings=[];
    private Roe? closestRoe;
    private const float HearRange=5.8f;
    internal Vector3 NearestDeer=>closestRoe is { } d?GroundAt(d.Point,.96f*d.Size):Vector3.Zero;
    internal bool DeerGreeting=>closestRoe is { Greet:>0 };
    private bool DeerFollowing=>closestRoe is { Companion:>0,Greet:<=0 };
    internal string DeerHint=>CanGreet()&&nearest<0&&nearPlant==null&&
        location.DistanceSquaredTo(Spot(2))>=25&&Height(location.X,location.Y)>=.41f?"Begroet het ree":"";

    private bool CanGreet()=>Shelter<.42f&&!demo&&!choosing&&!zen&&act<=0&&rest<=0&&coil<=0&&lift<=0&&speed<.9f&&
        closestRoe is { Escape:<=0, Invite:<=0, Greet:<=0, Companion:<=0 } d&&
        d.Point.DistanceSquaredTo(location)<HearRange*HearRange;

    private bool CallDeer(){
        if(!CanGreet())return false;
        orbit=0;
        closestRoe!.Invite=8;
        return true;
    }

    private void SetupDeer(){
        // Clearings along the path, beyond the lake and on the way back to the den.
        Vector2 lakeSide=world switch{
            0 or 3=>new(-5,-31),1 or 4=>new(24,-5),_=>new(-13,-20)
        };
        Vector2 denSide=world switch{0 or 3=>new(2,24),1 or 4=>new(1,29),_=>new(1,28)};
        Vector2[] anchors=[new(-2.7f,10),lakeSide,denSide,new(-45,10),new(45,10)];
        var material=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.86f};
        markings=RoePelt(world);
        ShapeRoe();
        deer=new Roe[anchors.Length];
        for(int i=0;i<anchors.Length;i++){
            Vector2 anchor=anchors[i];
            if(world>=3)anchor.X=-anchor.X;
            Vector2 start=anchor;
            for(int j=0;j<52&&!FreeMeadow(start,1.42f);j++)
                start=anchor+Vector2.FromAngle(j*2.39f)*(.6f+.13f*j);
            var d=deer[i]=new Roe{
                Root=Group(land),Home=start,Point=start,Goal=start,Size=i==1?.88f:i==2?1.06f:1,
                Yaw=i==0?(world>=3?1.98f:-1.98f):i*1.71f,Offset=i*2.7f,Pause=6+i,
                Pelt=new MultiMesh{
                    TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,
                    Mesh=pebble,InstanceCount=markings.Length,
                    CustomAabb=new Aabb(new(-.65f,-.35f,-1.7f),new(1.3f,3,3))
                }
            };
            for(int j=0;j<markings.Length;j++)d.Pelt.SetInstanceColor(j,markings[j].Tint);
            d.Root.AddChild(new MultiMeshInstance3D{Multimesh=d.Pelt,MaterialOverride=material});
            foreach(var (joint,mesh) in roeSkin){
                var part=new MeshInstance3D{Mesh=mesh,MaterialOverride=material};
                d.Root.AddChild(part);d.Hide[joint]=part;
            }
            wildlifeCoats.Add(new(d.Root,Pile.Roe,markings,d.Pose));
            d.EyeLine=Group(d.Root);
            for(int j=0;j<2;j++){
                int s=2*j-1;
                var eye=d.Eyes[j]=Group(d.EyeLine,new(s*.144f,.035f,-.135f));
                eye.Rotation=new(0,s*.49f,-s*.081f);
                Shape(eye,"21151d",Vector3.Zero,new(.030f,.043f,.057f));
                Shape(eye,"975035",new(s*.014f,-.004f,-.003f),new(.022f,.035f,.047f));
                Shape(eye,"1d1422",new(s*.022f,.003f,-.007f),new(.018f,.024f,.039f));
                Shape(eye,"fffbee",new(s*.036f,.013f,-.019f),Vector3.One*.0095f);
                Shape(eye,"ffdfaf",new(s*.036f,-.011f,.009f),Vector3.One*.0048f);
            }
        }
        UpdateDeer(0);
    }

    // Small mobile accents. The main skin and its pigmentation live in RoeHide.
    private static Marking[] RoePelt(int season){
        var pieces=new List<Marking>();
        void Patch(int joint,string color,Vector3 position,Vector3 radii,float pitch=0){
            var basis=Basis.FromEuler(new(pitch,0,0))*Basis.FromScale(radii);
            pieces.Add(new Marking(joint,new Transform3D(basis,position),new Color(color)));
        }
        Patch(Brush,"fff0ce",new(0,0,.088f),new(.065f,.052f,.129f));
        Patch(Brush,season==2?"807873":"935127",new(0,.03f,.084f),new(.061f,.037f,.117f));
        Patch(Face,"251a20",new(0,-.074f,-.364f),new(.072f,.051f,.048f));
        Patch(Face,"8c7271",new(0,-.047f,-.401f),new(.031f,.008f,.009f));
        Patch(Jaw,"442723",new(0,-.127f,-.313f),new(.065f,.009f,.064f),-.093f);
        Patch(Jaw,"ffe5c7",new(0,-.14f,-.284f),new(.073f,.032f,.086f));
        for(int i=0;i<4;i++)
            Patch(Legs+4*i+3,"36272a",new(0,.041f,-.019f),new(.049f,.047f,.077f),.18f);
        return pieces.ToArray();
    }

    private void UpdateDeer(float dt){
        float best=float.PositiveInfinity;
        foreach(var d in deer){
            float range=d.Point.DistanceSquaredTo(location);
            bool visible=range<30*30;
            bool arrived=visible&&!d.Root.Visible;
            d.Root.Visible=visible;
            if(visible){
                if(dt>0)MoveRoe(d,Sqrt(range),dt);
                d.PoseAge+=dt;
                if(arrived||range<12*12||d.PoseAge>=.066f||dt==0){
                    PoseRoe(d);d.PoseAge=0;
                }
                range=d.Point.DistanceSquaredTo(location);
            }else d.Invite=d.Greet=d.Escape=d.Companion=0;
            if(d.Invite>0||d.Greet>0)range=-1;
            if(range<best){best=range;closestRoe=d;}
        }
        DressAnimals();
    }

    private bool FreeMeadow(Vector2 p,float clearance=.71f){
        if(p.LengthSquared()>Square(Boundary(Atan2(p.Y,p.X))-1.4f)||Height(p.X,p.Y)<.23f)return false;
        foreach(var t in groundGrid.Near(p.X,p.Y)){
            float dx=p.X-t.X,dz=p.Y-t.Y;
            if(dx*dx+dz*dz<Square(clearance+t.Z))return false;
        }
        foreach(var point in places)
            if(Square(p.X-point.X)+Square(p.Y-point.Z)<Square(1.69f))return false;
        foreach(var site in sites)
            if(p.DistanceSquaredTo(site.Center)<Square(site.Tree?1.18f:1.55f))return false;
        return p.DistanceSquaredTo(Spot(4))>3.74f*3.74f;
    }

    private Vector2 MeadowStep(Vector2 from,Vector2 direction,float distance){
        // Try successively wider turns when a stone, shrub or the shoreline blocks a step.
        for(int i=0;i<7;i++){
            int side=(i%2==0?1:-1)*((i+1)/2);
            var heading=direction.Rotated(.49f*side);
            if(FreeMeadow(from+heading*Max(.34f,distance)))return heading;
        }
        return Vector2.Zero;
    }

    private void MoveRoe(Roe d,float range,float dt){
        d.Clock+=dt;
        d.Pause=Max(0,d.Pause-dt);
        d.Invite=Max(0,d.Invite-dt);
        bool leaving=d.Escape>0||d.Greet>0;
        bool accompanied=d.Companion>0;
        d.Escape=Max(0,d.Escape-dt);
        d.Greet=Max(0,d.Greet-dt);
        // A brief sniff earns trust. It survives the camera easing out and the player walking on.
        if(d.Greet>0&&d.Greet<2.1f&&!accompanied){
            d.Companion=12.4f+1.6f*Sin(d.Clock);
            d.Side=(d.Point-location).Dot(new(Cos(angle),-Sin(angle)))<0?-1:1;
        }
        if(d.Greet<=0)d.Companion=Max(0,d.Companion-dt);
        if(leaving&&d.Escape<=0&&d.Greet<=0){
            d.Goal=d.Point;
            d.Pause=2.2f;
        }

        Vector2 toward=range>.001f?(location-d.Point)/range:Forward(angle);
        if(d.Companion>0&&(range>8.6f||swim>.52f||zen))d.Companion=0;
        if(accompanied&&d.Companion<=0){
            // Peel away and stop to forage before returning to the original clearing.
            Vector2 outwards=(d.Home-d.Point).Normalized()-toward*1.24f;
            d.Goal=d.Point+outwards.Normalized()*3.8f;
            d.Pause=7;
        }
        bool spooked=range<(d.Companion>0?.77f:1.55f)||range<5.12f&&(speed>3.56f||lift>.23f);
        if(spooked){
            d.Invite=d.Greet=d.Companion=0;
            d.Escape=1.18f;
            d.Goal=d.Point-toward*4.4f;
        }
        bool covered=d.Cover.Active;
        FindRefuge(ref d.Cover,d.Point,.35f+.17f*Abs(Sin(d.Offset)),dt,d.Escape>0||d.Greet>0);
        if(covered&&!d.Cover.Active&&d.Escape<=0){d.Goal=d.Home;d.Pause=6;}
        if(d.Cover.Active){d.Goal=d.Cover.Goal;d.Invite=d.Companion=0;d.Pause=1;}
        if(d.Greet>0&&(range>3.53f||speed>1.55f))d.Greet=0;
        bool listening=d.Invite>0||d.Greet>0;
        bool follow=d.Companion>0&&!listening;
        if(listening){
            float stopAt=1.35f*d.Size+1.18f*Featured.Size;
            d.Goal=location-toward*stopAt;
            if(d.Invite>0&&d.Invite<7.12f&&Abs(range-stopAt)<.074f&&speed<.85f){
                d.Greet=3.55f;d.Invite=0;
            }
        }
        if(follow){
            var right=new Vector2(Cos(angle),-Sin(angle));
            float flank=(d.Point-location).Dot(right);
            if(flank*d.Side<-.83f)d.Side=-d.Side;
            d.Goal=location+right*(d.Side*(2.18f+.18f*Cos(d.Clock)))+
                Forward(angle)*(.69f+.48f*speed+.25f*Sin(d.Clock*1.3f));
            if(range<1.83f)d.Goal-=toward*(1.83f-range)*2.1f;
        }
        if(listening||d.Escape>0)d.Pause=0;
        else if(!follow&&d.Pause==0){
            float a=d.Clock*2.39f+d.Offset;
            var near=d.Home+new Vector2(Sin(a),Cos(a))*.93f;
            d.Goal=FreeMeadow(near)?near:d.Home;
            d.Pause=7.6f+1.9f*Sin(a*3);
        }

        var path=d.Goal-d.Point;
        float gap=path.Length();
        bool flee=d.Escape>0,move=gap>(follow&&speed<.14f?.51f:.055f)&&d.Invite<7.47f&&d.Greet<=0;
        float rate=flee?4.71f:follow?Min(4.3f,1.44f+speed):listening?1.13f:d.Cover.Active?1.64f:.59f;
        var heading=move?MeadowStep(d.Point,path/gap,dt*rate):Vector2.Zero;
        var look=listening||follow&&!move?toward:heading;
        if(look!=Vector2.Zero)d.Yaw=Mathf.LerpAngle(d.Yaw,Atan2(-look.X,-look.Y),Damp(flee?13:6,dt));
        float desired=heading==Vector2.Zero?0:Min(rate,gap*4.9f);
        d.Pace=Mathf.MoveToward(d.Pace,desired,dt*(flee?15:3.74f));
        float strideLength=Smooth(.99f,1.96f,d.Run);
        float step=heading==Vector2.Zero?0:Min(gap,d.Pace*dt);
        d.Point+=heading*step;
        d.Stride=Mathf.PosMod(d.Stride+step/(strideLength*d.Size),1);
        d.Walk=Smooth(d.Walk,Min(1,d.Pace/.5f),Damp(10,dt));
        d.Run=Smooth(d.Run,Ease(1.55f,3.8f,d.Pace),Damp(11,dt));
        d.Alert=Smooth(d.Alert,listening||flee?1:follow?.66f:0,Damp(6.7f,dt));
        float graze=d.Cover.Active?.21f:Ease(.02f,.75f,Sin(d.Clock*.78f+d.Offset-.72f));
        d.Lower=Smooth(d.Lower,listening||flee||move||follow?0:graze,Damp(listening||flee?7:3,dt));
    }

    private void PoseRoe(Roe d){
        var pose=d.Pose;

        float ground=Height(d.Point.X,d.Point.Y),t=d.Clock+d.Offset;
        float LocalFloor(float x,float z){
            Vector2 point=d.Point+new Vector2(x,z).Rotated(-d.Yaw)*d.Size;
            return (Height(point.X,point.Y)-ground)/d.Size;
        }
        float slope=Math.Clamp(Atan2(LocalFloor(0,-.45f)-LocalFloor(0,.45f),.9f),-.38f,.38f);
        float phase=d.Stride*Tau,leap=Pow(Max(0,Sin(phase)),2)*d.Run;
        float bow=Ramp(3.55f-d.Greet,0,.81f,2.38f,3.39f);
        float torsoY=.997f+.012f*Sin(2.56f*t)+.024f*d.Walk*Sin(phase*2)-.049f*d.Lower+.22f*leap;
        float pitch=slope-.14f*d.Lower+.145f*d.Run*Cos(phase)-.037f*bow;
        d.Root.Transform=new Transform3D(new Basis(Vector3.Up,d.Yaw).Scaled(Vector3.One*d.Size),XZ(d.Point,ground));
        pose[Trunk]=new Transform3D(new Basis(Vector3.Right,pitch),new Vector3(0,torsoY,0));

        float toward=Atan2(d.Point.X-location.X,d.Point.Y-location.Y);
        float turn=Math.Clamp(Mathf.AngleDifference(d.Yaw,toward),-.9f,.9f);
        float glance=Smooth(.28f*Sin(t*.93f),turn,d.Alert)*(1-d.Lower)*(1-d.Run);
        float tilt=.05f*Cos(t*1.72f)+.21f*d.Alert*Sin(t*2.51f)*(1-d.Run);
        float facePitch=.054f*Sin(2*t)-.085f-.92f*d.Lower-.39f*bow+.12f*d.Alert*(1-bow);
        var pivot=pose[Trunk]*new Vector3(0,.068f,-.396f);
        // Keep the muzzle close to the meadow while grazing. Aim the greeting at each fox's own height.
        float target=LocalFloor(0,-1)+.081f+.014f*Sin(11*t);
        if(bow>0)target=(Nose.Y-ground)/d.Size+.043f+.048f*Cos(t*4.2f);
        float noseOffset=.364f*Sin(facePitch)-.074f*Cos(facePitch);
        float reach=Asin(Math.Clamp((target-pivot.Y-noseOffset)/.66f,-.97f,.97f));
        float neckPitch=Smooth(.978f+.05f*Sin(t*2.33f)-d.Run*.38f+.21f*d.Alert,reach,Max(d.Lower,bow));
        pose[Neck]=new Transform3D(Basis.FromEuler(new(neckPitch,glance*.4f,0)),pivot);
        pose[Face]=new Transform3D(Basis.FromEuler(new(facePitch,glance,tilt)),pose[Neck]*new Vector3(0,0,-.66f));
        if(bow>0){
            // Shift weight over the planted forelegs as the fox nods toward the fawn.
            var muzzle=pose[Face]*new Vector3(0,-.074f,-.364f);
            float dz=Math.Clamp(d.Root.ToLocal(Nose).Z+.105f-muzzle.Z,-.19f,.17f)*bow;
            for(int j=Trunk;j<=Face;j++)pose[j]=pose[j].Translated(Vector3.Back*dz);
        }
        var nibble=d.Lower*(.036f+.042f*Sin(14*t));
        pose[Jaw]=pose[Face]*new Transform3D(new Basis(Vector3.Right,-nibble),Vector3.Zero);
        pose[Brush]=pose[Trunk]*new Transform3D(Basis.FromEuler(new(.83f-d.Run*1.38f,.21f*Sin(t*5),0)),new Vector3(0,.134f,.585f));
        d.EyeLine.Transform=pose[Face];
        float blink=Pow(Max(0,Cos(t*1.57f+.74f)),228);
        float shelterFold=d.Cover.Active?.21f*Shelter:0;
        for(int i=0;i<2;i++){
            int side=2*i-1;
            float twitch=.31f*Pow(Max(0,Sin(t*3.1f+i*2.1f)),24);
            var rotation=Basis.FromEuler(new(.18f+d.Run*.78f+shelterFold,side*.37f,-side*(.83f+twitch-.56f*d.Alert)));
            pose[Ear+i]=pose[Face]*new Transform3D(rotation,new Vector3(side*.096f,.131f,.01f));
            d.Eyes[i].Scale=new Vector3(1,1-.94f*blink,1);
        }
        for(int i=0;i<4;i++){
            bool fore=i<2;
            float side=i%2==0?-1:1;
            float cycle=Mathf.PosMod(d.Stride+(fore?0:.73f)+(i%2)*.5f,1);
            float bound=Mathf.PosMod(d.Stride+(fore?.55f:.06f)+(i%2)*.087f,1);
            float a=Ease(.63f,1,cycle),b=Ease(.41f,1,bound);
            float back=d.Walk*Smooth(cycle<.63f?cycle-.315f:.315f-.63f*a,
                bound<.41f?1.96f*(bound-.205f):.402f-.804f*b,d.Run);
            float liftFoot=d.Walk*Smooth(.145f*Sin(a*PI),.272f*Sin(b*PI),d.Run);
            float sx=side*.144f,z=fore?-.376f:.367f;
            float fz=z+back+(fore?-.071f-.11f*d.Lower:.052f);
            var hip=pose[Trunk]*new Vector3(sx,-.013f,z);
            var shoe=new Vector3(sx,LocalFloor(sx,fz)+liftFoot+.118f*leap,fz);
            RoeLeg(pose,i,hip,shoe,slope,liftFoot);
        }
        for(int j=0;j<d.Hide.Length;j++)if(d.Hide[j] is {} skin)skin.Transform=pose[j];
        for(int i=0;i<markings.Length;i++){
            var part=markings[i];
            d.Pelt.SetInstanceTransform(i,pose[part.Joint]*part.Local);
        }
    }

    private static void RoeLeg(Transform3D[] pose,int leg,Vector3 hip,Vector3 shoe,float grade,float liftFoot){
        int first=Legs+leg*4;
        bool fore=leg<2;
        var ankle=shoe+new Vector3(0,.095f,.012f);
        var axis=ankle-hip;
        float fold=Max(0,1-axis.Length())+.54f*liftFoot;
        var knee=hip+axis*.42f+new Vector3(0,0,fore?.031f+fold*.19f:-.073f-fold*.36f);
        var hock=hip+axis*.7f+new Vector3(0,0,fore?-.026f-fold*.19f:.082f+fold*.53f);
        // Fit each bone between consecutive joints, keeping the sole parallel to the slope.
        static Transform3D Bone(Vector3 a,Vector3 b){
            var y=b-a;
            var z=Vector3.Right.Cross(y).Normalized();
            return new Transform3D(new Basis(Vector3.Right,y,z),a);
        }
        pose[first]=Bone(hip,knee);
        pose[first+1]=Bone(knee,hock);
        pose[first+2]=Bone(hock,ankle);
        pose[first+3]=new Transform3D(new Basis(Vector3.Right,grade-liftFoot*1.7f),shoe);
    }
}
