using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One instance buffer per animal. Reuse its joint array and palette for the entire visit.
    private sealed class AnimalModel
    {
        private readonly List<Marking> pieces=[];
        private readonly StandardMaterial3D coat=new(){VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.86f};
        private int joints;
        public void Add(int joint,string color,Vector3 centre,Vector3 size,float pitch=0,float yaw=0,float roll=0){
            var basis=Basis.FromEuler(new(pitch,yaw,roll))*Basis.FromScale(size);
            pieces.Add(new Marking(joint,new Transform3D(basis,centre),new Color(color)));
            joints=Math.Max(joints,joint+1);
        }
        public AnimalPose Bind(Node3D root,Mesh mesh){
            var parts=new MultiMesh{
                TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=mesh,
                InstanceCount=pieces.Count,CustomAabb=new Aabb(new(-1,-.8f,-1),new(2,2,2))
            };
            for(int i=0;i<pieces.Count;i++)parts.SetInstanceColor(i,pieces[i].Tint);
            root.AddChild(new MultiMeshInstance3D{Multimesh=parts,MaterialOverride=coat});
            return new AnimalPose(parts,pieces,new Transform3D[joints]);
        }
    }
    private sealed class AnimalPose(MultiMesh mesh,List<Marking> pieces,Transform3D[] joints)
    {
        public readonly Transform3D[] Bone=joints;
        public IReadOnlyList<Marking> Pieces=>pieces;
        public void Apply(){
            for(int i=0;i<pieces.Count;i++){
                Marking part=pieces[i];
                mesh.SetInstanceTransform(i,Bone[part.Joint]*part.Local);
            }
        }
    }
    private static Transform3D Pivot(Vector3 position,float pitch=0,float yaw=0,float roll=0)=>
        new(Basis.FromEuler(new(pitch,yaw,roll)),position);

    private sealed class Hare
    {
        public Node3D Root=null!;
        public AnimalPose Pelt=null!;
        public Vector2 Home,Point,From,To;
        public float Bearing,Rest,Time,Duration,Alert,Listen,Clock,Air,Scale;
        public bool Running;
        public float Welcome,Hesitate,Turn;
        public Refuge Cover;
        public float PoseAge;
    }
    private readonly Hare[] hares=new Hare[5];
    private AnimalModel HareCoat(){
        var fur=new AnimalModel();
        string back=world switch{2=>"e6e8ed",1=>"9f5931",4=>"bf8c50",_=>"996141"};
        string side=world switch{2=>"fff7e6",1=>"cc8952",4=>"edbe7c",_=>"c88a5b"};
        const string belly="fff2d6",ink="2b2026";
        fur.Add(0,back,new(0,0,.053f),new(.167f,.19f,.291f),.15f);
        fur.Add(0,side,new(0,.026f,-.076f),new(.148f,.179f,.203f),.22f);
        fur.Add(0,belly,new(0,-.041f,-.162f),new(.127f,.147f,.128f),.14f);
        fur.Add(1,back,Vector3.Zero,new(.137f,.144f,.166f));
        fur.Add(1,side,new(0,-.033f,-.084f),new(.123f,.109f,.131f));
        fur.Add(1,belly,new(0,-.071f,-.119f),new(.087f,.068f,.088f));
        fur.Add(2,ink,new(0,0,.047f),new(.074f,.081f,.094f));
        fur.Add(2,belly,new(0,-.017f,.064f),new(.073f,.077f,.094f));
        fur.Add(3,"79403c",Vector3.Zero,new(.031f,.019f,.021f));
        for(int i=0;i<2;i++){
            int s=2*i-1;
            fur.Add(1,belly,new(s*.046f,-.049f,-.157f),new(.047f,.05f,.058f));
            fur.Add(1,belly,new(s*.1f,.036f,-.084f),new(.038f,.051f,.042f));
            fur.Add(4+i,ink,Vector3.Zero,new(.033f,.034f,.037f));
            fur.Add(4+i,"c28236",new(s*.013f,0,-.007f),new(.024f,.029f,.029f));
            fur.Add(4+i,"241620",new(s*.023f,0,-.013f),new(.016f,.017f,.022f));
            fur.Add(4+i,"fffce7",new(s*.034f,.011f,-.021f),Vector3.One*.007f);
            fur.Add(6+i,ink,new(0,.19f,0),new(.055f,.202f,.038f));
            fur.Add(6+i,back,new(0,.148f,-.006f),new(.064f,.19f,.039f));
            fur.Add(6+i,"e19c87",new(0,.152f,-.021f),new(.035f,.138f,.029f));
            fur.Add(8+i,side,new(0,-.074f,0),new(.048f,.124f,.05f));
            fur.Add(8+i,belly,new(0,-.169f,-.029f),new(.044f,.034f,.075f));
            fur.Add(10+i,back,new(0,-.037f,-.018f),new(.101f,.154f,.171f),-.38f);
            fur.Add(10+i,side,new(s*.027f,-.072f,-.046f),new(.082f,.112f,.118f));
            fur.Add(12+i,side,new(0,0,-.098f),new(.06f,.046f,.144f));
            fur.Add(12+i,belly,new(0,-.006f,-.211f),new(.054f,.037f,.068f));
        }
        return fur;
    }
    private void SetupHares(){
        var coat=HareCoat();
        for(int i=0;i<hares.Length;i++){
            var centre=sites[(1+i*2)%sites.Length].Center;
            var start=centre+new Vector2(1.61f,-.92f);
            for(int n=0;n<18&&!FreeMeadow(start);n++)
                start=centre+Vector2.FromAngle(n*2.39f)*(1.95f+n*.12f);
            var h=hares[i]=new Hare{
                Root=Group(land),Home=start,Point=start,From=start,To=start,
                Bearing=1.37f*i,Clock=2.4f*i,Rest=1.1f+.47f*i,Scale=.94f+.13f*Sin(i*1.7f)
            };
            h.Pelt=coat.Bind(h.Root,pebble);
            wildlifeCoats.Add(new(h.Root,Pile.Hare,h.Pelt.Pieces,h.Pelt.Bone));
        }
    }
    private void Hop(Hare h,Vector2 away,float range){
        bool visiting=h.Welcome>0;
        bool flee=range<(speed>3.6f?6.6f:visiting?1.39f:3.37f);
        h.Running=flee;
        var wander=Vector2.FromAngle(2.4f*h.Clock);
        var to=flee?away*1.81f+wander*.27f:
            h.Cover.Active?h.Cover.Goal-h.Point:h.Listen>0&&range>4.8f?-away*.63f:h.Home-h.Point+wander*1.31f;
        if(visiting&&!flee){
            // Come closer in short bounds, then arc round the fox. Keep the
            // near side of the loop open so a moving fox can walk away.
            float radius=2.35f+.32f*Sin(h.Clock);
            to=away*(radius-range)+away.Orthogonal()*h.Turn*(range>4?.37f:1.04f);
        }
        float len=Min(to.Length(),flee?1.57f+.26f*Sin(h.Clock):visiting?1.12f:.82f);
        if(len>.18f){
            for(int i=0;i<9;i++){
                int turn=(i%2==0?1:-1)*((i+1)/2);
                var jump=to.Normalized().Rotated(.42f*turn)*len;
                var landing=h.Point+jump;
                if(!FreeMeadow(landing)||!FreeMeadow(h.Point+jump*.5f))continue;
                if(landing.DistanceTo(location)<Min(range,visiting?1.92f:3.8f))continue;
                h.From=h.Point;h.To=landing;h.Time=0;
                h.Duration=flee?.414f+.032f*Sin(h.Clock):visiting?.44f:.57f;
                return;
            }
        }
        h.Rest=flee?.24f:.89f;
    }
    private void UpdateHares(float dt){
        foreach(var h in hares){
            Vector2 away=h.Point-location;
            float range=away.Length();
            bool visible=range<30;
            bool arrived=visible&&!h.Root.Visible;
            h.Root.Visible=visible;
            if(!visible)continue;
            h.Clock+=dt;
            h.Welcome=Max(0,h.Welcome-dt);
            h.Hesitate=Max(0,h.Hesitate-dt);
            if(speed>2.8f||range>17||range<1.38f||zen||Shelter>.4f)h.Welcome=0;
            h.Listen=Max(0,h.Listen-dt);
            if(calling>0&&callDuration-calling<.15f&&range<8.6f&&speed<.9f)h.Listen=2.79f;
            bool danger=h.Welcome<=0&&range<(speed>3.6f?6.6f:3.37f);
            FindRefuge(ref h.Cover,h.Point,.22f+.19f*h.Scale,dt,danger);
            if(h.Cover.Active)h.Listen=h.Welcome=0;
            bool curious=!h.Cover.Active&&(h.Welcome>0||h.Listen>0||range<5.5f||danger);
            h.Alert=Smooth(h.Alert,curious?1:0,Damp(8,dt));
            if(h.Duration<=0){
                h.Rest=Max(0,h.Rest-dt);
                if(h.Cover.Arrived(h.Point))h.Rest=.54f;
                else if(h.Welcome>0&&h.Hesitate>0){
                    h.Rest=.08f;
                    h.Bearing=Mathf.LerpAngle(h.Bearing,Atan2(away.X,away.Y),Damp(5,dt));
                }
                else if(h.Cover.Active||danger)h.Rest=Min(h.Rest,.085f);
                else if(h.Listen>2.65f)h.Rest=.67f;
                if(h.Rest<=0)Hop(h,range>.001f?away/range:Forward(angle),range);
            }
            if(h.Duration>0){
                h.Time+=dt;
                float u=Min(1,h.Time/h.Duration);
                float leap=Math.Clamp((u-.17f)/.66f,0,1);
                var delta=h.To-h.From;
                h.Bearing=Mathf.LerpAngle(h.Bearing,Atan2(-delta.X,-delta.Y),Damp(23,dt));
                h.Point=h.From.Lerp(h.To,leap);
                h.Air=4*leap*(1-leap);
                if(u>=1){
                    h.Duration=0;h.Running=false;
                    h.Rest=danger?.025f:1.55f+1.23f*Sin(h.Clock*2.7f);
                    if(h.Welcome>0)h.Rest=.09f+.45f*Pow(Max(0,Sin(h.Clock*3.1f)),4);
                }
            }
            h.PoseAge+=dt;
            if(arrived||range<11||h.PoseAge>=.062f||dt==0){PoseHare(h);h.PoseAge=0;}
        }
    }
    private void PoseHare(Hare h){
        var bones=h.Pelt.Bone;
        float t=h.Clock,leap=h.Air;
        float u=h.Duration>0?h.Time/h.Duration:0;
        float spring=h.Running?1:.48f;
        float squat=Ramp(u,0,.13f,.16f,.31f)+Ramp(u,.71f,.84f,.88f,1);
        float pitch=Sin(u*Tau)*.34f*spring;
        float lift=leap*spring*.384f;
        Vector2 axis=Forward(h.Bearing)*(.2f*h.Scale);
        float incline=Atan2(Height(h.Point.X+axis.X,h.Point.Y+axis.Y)-Height(h.Point.X-axis.X,h.Point.Y-axis.Y),axis.Length()*2);
        h.Root.Transform=new(Basis.FromEuler(new(incline*(1-leap),h.Bearing,0))*Basis.FromScale(Vector3.One*h.Scale),GroundAt(h.Point,lift));
        float alert=h.Alert*(1-leap);
        float graze=(1-alert)*Ease(-.13f,.74f,Sin(t*1.95f))*(h.Duration>0?0:1);
        float yaw=Atan2(h.Point.X-location.X,h.Point.Y-location.Y);
        float turn=Math.Clamp(Mathf.AngleDifference(h.Bearing,yaw),-.91f,.91f);
        float tucked=h.Cover.Arrived(h.Point)?Shelter:0;
        float sink=-.054f*squat-.041f*tucked;
        bones[0]=Pivot(new(0,.214f+sink+.006f*Sin(t*4),0),pitch+.125f*alert-.135f*graze);
        float greetingTilt=h.Welcome>0?alert*Ease(0,.32f,h.Hesitate)*h.Turn:0;
        bones[1]=bones[0]*Pivot(new(0,.127f+.034f*alert-.092f*graze,-.232f),
            -.93f*graze+.053f*Sin(t*3)-pitch*.45f,Smooth(.21f*Sin(t*1.57f),turn,alert),.114f*Sin(t*2)*alert+.29f*greetingTilt);
        bones[2]=bones[0]*Pivot(new(0,.044f,.288f),-.29f-.74f*leap,.25f*Sin(t*4));
        bones[3]=bones[1]*Pivot(new(0,-.029f+.005f*Sin(t*23),-.209f));
        for(int i=0;i<2;i++){
            int s=2*i-1;
            float flick=Pow(Max(0,Sin(t*3.1f+i*2.6f)),20);
            bones[4+i]=bones[1]*Pivot(new(s*.118f,.032f,-.094f))*new Transform3D(
                Basis.FromScale(new(1,1-.94f*Blink(t),1)),Vector3.Zero);
            bones[6+i]=bones[1]*Pivot(new(s*.067f,.09f,.016f),
                .39f-.3f*alert+.76f*leap+.39f*flick+.54f*tucked+.43f*Max(0,s*greetingTilt),s*.41f,-s*(.22f+.34f*flick+.083f*Sin(t*3)));
            bones[8+i]=Pivot(new(s*.077f,.201f+sink*.36f,-.155f),leap*(u*1.94f-.38f)+squat*.48f);
            bones[10+i]=bones[0]*Pivot(new(s*.098f,.002f,.151f),-.51f*leap);
            bones[12+i]=Pivot(new(s*.109f,.047f+leap*.041f,.221f+leap*.103f),-leap*(2.27f-1.71f*u));
        }
        h.Pelt.Apply();
    }
}
