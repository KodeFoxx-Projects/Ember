using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private readonly Vector3[] support=new Vector3[4];
    private readonly bool[] planted=new bool[4];
    private float lastFootfall;
    private const int TrailLength=48;
    private MultiMesh trail=null!;
    private readonly float[] fadeAt=new float[TrailLength];
    private readonly Transform3D[] prints=new Transform3D[TrailLength];
    private int nextPrint;
    private static readonly StringName PawPose=new("paw_pose");
    private void SetupTracks(){
        PrepareFootsteps();
        // All five pads share one mesh, material and draw call across the trail.
        var mat=new StandardMaterial3D{
            AlbedoColor=new Color(world==2?"6883ad":world==1?"874031":"865337"),
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=1
        };
        var shape=new ImmediateMesh();
        shape.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
        shape.SurfaceSetNormal(Vector3.Up);
        void Pad(float x,float z,float width,float depth){
            Vector3 Edge(int n)=>new(x+width*Sin(n*Tau/10),0,z+depth*Cos(n*Tau/10));
            for(int j=0;j<10;j++){
                shape.SurfaceAddVertex(new(x,0,z));shape.SurfaceAddVertex(Edge(j));shape.SurfaceAddVertex(Edge(j+1));
            }
        }
        Pad(0,.026f,.049f,.043f);
        foreach(int s in new[]{-1,1}){Pad(.024f*s,-.056f,.019f,.031f);Pad(.06f*s,-.02f,.016f,.025f);}
        shape.SurfaceEnd();
        trail=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shape,InstanceCount=TrailLength,VisibleInstanceCount=0};
        land.AddChild(new MultiMeshInstance3D{Multimesh=trail,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        Array.Clear(fadeAt);nextPrint=0;lastFootfall=tick-1;
    }
    private void LeavePrint(Vector3 pos,int paw){
        Footfall(pos,paw);
        if(pos.Y<.035f||trail==null||Underground)return;
        if(InPuddle(new(pos.X,pos.Z))){
            matGround.SetShaderParameter(SplashParam,new Vector3(pos.X,pos.Z,tick));return;
        }
        // A faint frost mark lasts a few strides on bare ice, longer in powder.
        bool ice=FrozenAt(new(pos.X,pos.Z));
        int slot=nextPrint++%TrailLength;
        var normal=new Vector3(Height(pos.X-.05f,pos.Z)-Height(pos.X+.05f,pos.Z),.1f,
            Height(pos.X,pos.Z-.05f)-Height(pos.X,pos.Z+.05f)).Normalized();
        var axis=XZ(-Forward(angle)).Slide(normal).Normalized();
        var stamp=new Basis(normal.Cross(axis),normal,axis).Scaled(Vector3.One*Featured.Size);
        prints[slot]=new Transform3D(stamp,pos+Vector3.Up*.014f);
        fadeAt[slot]=tick+(ice?2.2f+5.8f*powderDepth:world==2?10:4);
        trail.SetInstanceTransform(slot,prints[slot]);
        if(nextPrint<=TrailLength)trail.VisibleInstanceCount=nextPrint;
    }
    private void FadePrints(){
        for(int i=0;i<TrailLength;i++){
            float left=fadeAt[i]-tick;
            if(fadeAt[i]==0||left>1)continue;
            var mark=prints[i];
            mark.Basis=mark.Basis.Scaled(Vector3.One*Max(.001f,Ease(0,1,left)));
            trail.SetInstanceTransform(i,mark);
            if(left<=0)fadeAt[i]=0;
        }
    }

    private Vector3 groomContact;
    private bool LickedPaw=>tongue is {Visible:true}&&Wash>.95f&&Lick>.9f&&
        tongue.ToGlobal(Vector3.Forward).DistanceTo(groomContact)<.034f*Featured.Size;
    private void GroomPaw(Vector3 pad,float side){
        // Keep the tip on the lifted pad as the muzzle dips. Both targets are
        // evaluated after the head pose, in the same frame and fox scale.
        if(tongue is not {Visible:true})return;
        Vector3 start=new(.012f*side,-.068f-.039f*Lick,head.ToLocal(Nose).Z+.068f);
        groomContact=actor.ToGlobal(pad+new Vector3(.026f*side,.073f,-.044f));
        Vector3 end=start.Lerp(head.ToLocal(groomContact),Lick);
        var shaft=end-start;
        if(shaft.LengthSquared()<.000001f){tongue.Visible=false;return;}
        var basis=Basis.LookingAt(shaft,Vector3.Right)*Basis.FromScale(new(.024f,.035f,.5f*shaft.Length()));
        tongue.Transform=new(basis,start.Lerp(end,.5f));
    }

    private void PlacePaws(float sleep,float sit,float rise,float push,float lower,float air,float bow,float dtPose){
        float size=Featured.Size;
        float contact=Smooth(.45f,.295f,sprint);
        float span=contact*Tau/(3.92f-1.09f*sprint);
        var toBody=coat.Transform.AffineInverse();
        var toActor=actor.GlobalTransform.AffineInverse();
        for(int i=0;i<4;i++){
            bool fore=i<2;
            float side=i%2==0?-1:1;
            // Diagonal trot becomes a four-beat gallop with staggered takeoff.
            float lag=i switch{0=>0,1=>.5f-.38f*sprint,2=>.5f+.08f*sprint,_=>-.30f*sprint};
            float phase=Mathf.PosMod(stride/Tau-lag,1);
            float swing=Ease(contact,1,phase);
            float liftPhase=phase<contact?0:Sin(PI*(phase-contact)/(1-contact));
            float move=gait*(1-air);
            float reach=(phase<contact?phase/contact:1-swing)-.5f;
            float step=span*reach*move;
            float up=move*liftPhase*(.172f+.099f*sprint);
            float tuck=Max(0,1-Abs(vy)/5.8f)*air;
            up+=.127f*tuck+.052f*air;
            step+=air*(fore?-.32f:.34f)+tuck*(fore?.49f:-.47f);
            if(fore){
                step+=sleep*.47f-.25f*bow-Chin*(.94f+.04f*side*earSide);
                if(action==3&&act>0){
                    float dig=act*19+side*1.57f;
                    up+=Max(0,Sin(dig))*.251f*lower;step+=.171f*Cos(dig)*lower;
                }
            }else step-=.31f*sleep+.23f*sit;
            var hip=new Vector3(.148f*side,.674f,fore?-.386f:.332f);
            feet[i].Position=hip;
            float z=(fore?-.426f:.371f)+step;
            if(!fore)z=Smooth(z,.29f,rise);
            var pad=actor.ToGlobal(new(hip.X,0,z));
            pad.Y=Height(pad.X,pad.Z);
            bool anchor=phase<contact&&speed>.9f&&air==0&&swim<.05f&&act<=0&&dtPose>0;
            if(anchor&&!planted[i]){support[i]=pad;LeavePrint(pad,i);}
            if(dtPose>0)planted[i]=anchor;
            if(planted[i]&&pad.DistanceSquaredTo(support[i])<.18f)
                pad=pad.Lerp(support[i],1-Ease(.085f,.32f,pad.DistanceTo(support[i])));
            var local=toActor*pad;
            local.Y=.062f+up+Math.Clamp(local.Y+lift/size,-.31f,.31f)*(1-air)*(1-swim);
            if(fore&&rise>0){
                float h=1.02f+.061f*side+.046f*push;
                local=local.Lerp(new(hip.X,h,-1.12f+.169f/size+h*TreeSway),rise);
            }
            if(i==washPaw&&Wash>0){
                Vector3 muzzle=actor.ToLocal(Nose);
                local=local.Lerp(new(muzzle.X-.025f*side,muzzle.Y-.198f+.022f*Lick,muzzle.Z+.068f),Wash);
                GroomPaw(local,side);
            }
            Vector3 goal=toBody*local-hip;
            float roll=-coat.Rotation.X+.63f*liftPhase*move*(1-2*swing)+tuck*.59f+(fore?rise*1.38f:0);
            SolveLeg(i,goal,roll+(i==washPaw?Wash*.55f:0),up);
        }
    }
    // Solve the thigh and shin as a triangle in the sagittal plane, then
    // connect the hock to a separately oriented paw. Hind knees face forward.
    private void SolveLeg(int i,Vector3 goal,float roll,float up){
        bool fore=i<2;
        Vector2 toe=new(Min(-.09f,goal.Y),goal.Z);
        float fold=Ease(.46f,.18f,-toe.X);
        var hock=toe+new Vector2(.18f-.114f*fold,fore?.038f-.11f*fold:.074f+.091f*fold+.16f*up);
        float a=fore?.309f:.325f,b=fore?.183f:.24f;
        float dist=Max(.001f,hock.Length());
        float reach=Math.Clamp(dist,a-b+.007f,a+b-.002f);
        float along=(a*a-b*b+reach*reach)/(2*reach);
        float bend=Sqrt(Max(0,a*a-along*along))*(fore?1:-1);
        Vector2 axis=dist<.018f?Vector2.Left:hock/dist;
        Vector2 knee=axis*(along*dist/reach)+new Vector2(axis.Y,-axis.X)*bend;
        Bend(feet[i],new(knee.X,knee.Y,hock.X,hock.Y));
        var pawPose=new Vector4(toe.X,toe.Y,roll,Math.Clamp(goal.X,-.11f,.11f));
        pawPoses[i]=pawPose;
        ((MeshInstance3D)feet[i]).SetInstanceShaderParameter(PawPose,pawPose);
    }
}
