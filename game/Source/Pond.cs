using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private sealed class Minnow
    {
        public Node3D Root=null!;
        public AnimalPose Rig=null!;
        public Vector2 Home,Point,Direction;
        public float Phase,Arc,Beat,Scale;
    }
    private readonly Minnow[] shoal=new Minnow[5];
    private Node3D pond=null!;
    private MultiMesh pearls=null!;
    private readonly Vector3[] sprayAt=new Vector3[24];
    private readonly float[] sprayAge=new float[24];
    private int nextPearl;
    private float nextBreach,nextWake;

    private void SetupPond(){
        pond=Group(land);
        nextBreach=nextWake=0;nextPearl=0;
        var fish=new AnimalModel();
        string back=world switch{1=>"cf6430",2=>"4278bd",3=>"d65b7e",4=>"178792",_=>"da6d26"};
        string side=world switch{1=>"ffb144",2=>"96ceff",3=>"ffb0ac",4=>"58ddd0",_=>"ffc567"};
        fish.Add(0,side,Vector3.Zero,new(.083f,.102f,.209f));
        fish.Add(0,back,new(0,.034f,.009f),new(.079f,.084f,.19f));
        fish.Add(0,"fff4d2",new(0,-.038f,-.027f),new(.072f,.071f,.159f));
        fish.Add(0,back,new(0,.111f,.052f),new(.014f,.043f,.074f),-.42f);
        for(int i=0;i<2;i++){
            float s=i*2-1;
            fish.Add(0,"ffda8b",new(s*.059f,.018f,-.135f),Vector3.One*.024f);
            fish.Add(0,"211e34",new(s*.062f,.018f,-.138f),Vector3.One*.018f);
            fish.Add(0,"fffcde",new(s*.072f,.028f,-.147f),Vector3.One*.007f);
            fish.Add(0,back,new(s*.073f,.004f,-.059f),new(.008f,.061f,.027f),.18f);
            fish.Add(1,back,new(0,s*.035f,.09f),new(.013f,.034f,.114f),-.54f*s);
            fish.Add(2+i,side,new(s*.039f,0,.03f),new(.061f,.012f,.044f),0,-s*.59f);
        }
        fish.Add(1,side,new(0,0,.01f),new(.043f,.052f,.085f));
        for(int i=0;i<shoal.Length;i++){
            float a=2.1f+i*Tau/shoal.Length;
            Vector2 start=LakeCenter+new Vector2((world>=3?-1:1)*Cos(a)*7.4f,Sin(a)*6.8f);
            var root=Group(pond);
            var f=shoal[i]=new Minnow{Root=root,Rig=fish.Bind(root,pebble),Home=start,
                Point=start,Direction=Vector2.FromAngle(a),Phase=i*2.39f,Scale=i==0?1.18f:.79f+.062f*i};
            root.Scale=Vector3.One*f.Scale;
            root.Position=XZ(start,-.23f);
        }
        var soap=new ShaderMaterial{RenderPriority=2,Shader=new Shader{
            Code=FileAccess.GetFileAsString("res://Shaders/pearl.gdshader")}};
        pearls=new MultiMesh{Mesh=new SphereMesh{Radius=1,Height=2,RadialSegments=9,Rings=5,Material=soap},
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=sprayAge.Length,VisibleInstanceCount=0};
        pond.AddChild(new MultiMeshInstance3D{Multimesh=pearls,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        System.Array.Fill(sprayAge,2f);
    }
    private void Pearls(Vector3 p,int count){
        p.Y=.014f;
        for(int i=0;i<count;i++){
            sprayAt[nextPearl]=p;sprayAge[nextPearl]=-.041f*i;
            nextPearl=(nextPearl+1)%sprayAt.Length;
        }
    }
    private void PondStep(float dt){
        pond.Visible=location.DistanceSquaredTo(LakeCenter)<33*33;
        if(!pond.Visible||dt<=0)return;
        nextBreach-=dt;nextWake-=dt;
        if(actor.Position.Y<.02f&&nextWake<=0){
            Pearls(actor.Position,5);
            nextWake=speed>.45f?.81f:3.31f;
        }
        foreach(var f in shoal){
            float near=f.Point.DistanceTo(location);
            // Far below the surface there is no useful silhouette to animate.
            f.Root.Visible=near<(DetailLevel==0?12:19);
            if(!f.Root.Visible)continue;
            if(f.Arc<=0&&near<5.4f&&nextBreach<=0){
                // Dart sideways and clear the water, but only with space to land.
                Vector2 away=(f.Point-location).Normalized();
                for(int j=0;j<4;j++){
                    var aim=away.Rotated((j%2==0?1:-1)*(j<2?1.14f:.49f));
                    var end=f.Point+aim*2.25f;
                    if(Height(end.X,end.Y)>-.51f||aim==Vector2.Zero)continue;
                    f.Direction=aim;f.Arc=.001f;nextBreach=6.9f;break;
                }
            }
            if(f.Arc<=0){
                f.Phase+=dt*.67f;
                var target=f.Home+Vector2.FromAngle(f.Phase)*1.12f;
                if(near<1.6f)target+=(f.Point-location).Normalized()*2.2f;
                if(Height(target.X,target.Y)>-.48f)target=f.Home;
                var dir=(target-f.Point).Normalized();
                f.Direction=Vector2.FromAngle(Mathf.LerpAngle(f.Direction.Angle(),dir.Angle(),Damp(4,dt)));
            }else{
                f.Arc+=dt/.88f;
                if(f.Arc>=1)f.Arc=0;
            }
            bool airborne=f.Arc>0;
            float pace=airborne?2.16f:near<1.6f?1.53f:.62f;
            f.Point+=f.Direction*(dt*pace);
            f.Beat+=dt*(6.1f+3.1f*pace);
            float y=-.227f+.035f*Sin(f.Phase*3)+3.6f*f.Arc*(1-f.Arc);
            var pos=XZ(f.Point,y);
            if((f.Root.Position.Y<0)!=(y<0)){
                Ripple(pos);Pearls(pos,6);
            }
            f.Root.Position=pos;
            float pitch=airborne?Atan2(4.09f*(1-2*f.Arc),pace):.071f*Cos(f.Beat*.54f);
            f.Root.Rotation=new(pitch,Atan2(-f.Direction.X,-f.Direction.Y),Sin(f.Beat*.71f)*.16f);
            f.Rig.Bone[0]=Transform3D.Identity;
            f.Rig.Bone[1]=Pivot(new(0,0,.154f),0,.53f*Sin(f.Beat));
            for(int i=0;i<2;i++){
                int s=i*2-1;
                f.Rig.Bone[2+i]=Pivot(new(s*.064f,-.019f,-.043f),0,0,s*(.42f*Sin(f.Beat+.8f)-.15f));
            }
            f.Rig.Apply();
        }
        int n=0;
        for(int i=0;i<sprayAge.Length;i++){
            float u=sprayAge[i]+=dt*(1.12f+.11f*(i%4));
            if(u<0||u>=1)continue;
            var p=sprayAt[i]+XZ(Vector2.FromAngle(i*2.4f)*(.23f+.58f*u)+WindDir*Breeze*u*.15f);
            p.Y+=u*(.21f+.074f*(i%5))+.038f*Sin(PI*u);
            float radius=(.024f+.008f*(i%4))*Ramp(u,0,.14f,.8f,1);
            pearls.SetInstanceTransform(n++,new(Basis.FromScale(Vector3.One*Max(.001f,radius)),p));
        }
        pearls.VisibleInstanceCount=n;
    }
}
