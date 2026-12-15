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
        public bool Displaying;
        public Minnow? Leader;
        public float Flank,Response,Latency,Alarm,Curious;
        public bool Shy,Answered;
    }
    private Minnow[] shoal=[];
    private Node3D pond=null!;
    private MultiMesh pearls=null!;
    private readonly Vector3[] sprayAt=new Vector3[24];
    private readonly float[] sprayAge=new float[24];
    private int nextPearl;
    private float nextBreach,nextWake;

    private Vector2 SwimStart(Vector2 home){
        // Start beside a floating object, out of its submerged keel.
        for(int i=0;i<16;i++){
            var p=home+Vector2.FromAngle(i*2.4f)*1.62f;
            if(Height(p.X,p.Y)<-.61f&&FloatClearance(p)>.47f)return p;
        }
        return home;
    }
    private AnimalModel FishModel(bool tidal=false){
        var fish=new AnimalModel();
        string back=tidal?"1f758c":world switch{1=>"cf6430",2=>"4278bd",3=>"d65b7e",4=>"178792",_=>"da6d26"};
        string side=tidal?"9cfff1":world switch{1=>"ffb144",2=>"96ceff",3=>"ffb0ac",4=>"58ddd0",_=>"ffc567"};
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
        return fish;
    }
    private void SetupPond(){
        SetupDrift();
        pond=Group(land);
        nextBreach=nextWake=0;nextPearl=0;
        var fish=FishModel();
        const int residents=5;
        int leaders=residents+backwaters.Count;
        shoal=new Minnow[leaders+residents*2+backwaters.Count];
        for(int i=0;i<shoal.Length;i++){
            float a=2.1f+i*Tau/residents;
            int j=i-leaders;
            var lead=j<0?null:shoal[j<residents*2?j/2:j-residents];
            float flank=j%2==0?1:-1;
            Vector2 start;
            if(lead==null)start=i<residents?LakeCenter+new Vector2((world>=3?-1:1)*Cos(a)*7.4f,Sin(a)*6.8f):SwimStart(backwaters[i-residents]);
            else{
                start=lead.Home+lead.Direction.Orthogonal()*(flank*.51f);
                if(Height(start.X,start.Y)>-.6f)start=lead.Home-lead.Direction.Orthogonal()*(flank*.36f);
                if(Height(start.X,start.Y)>-.6f)start=lead.Home;
            }
            var root=Group(pond);
            var f=shoal[i]=new Minnow{Root=root,Rig=fish.Bind(root,pebble),Home=start,
                Point=start,Direction=lead?.Direction??Vector2.FromAngle(a),Phase=i*2.39f,Leader=lead,Flank=flank,
                Scale=lead!=null?.6f+.073f*(i%3):i==0?1.18f:.79f+.062f*(i%residents)};
            root.Scale=Vector3.One*f.Scale;
            root.Position=XZ(start,-.23f);
            root.Visible=false;
        }
        var soap=new ShaderMaterial{RenderPriority=2,Shader=CachedShader("pearl")};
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
        if(dt>0)DriftStep(dt);
        bool nearby=location.DistanceSquaredTo(LakeCenter)<33*33||actor.Position.Y<.23f;
        if(!nearby)foreach(var p in backwaters)
            if(location.DistanceSquaredTo(p)<24*24){nearby=true;break;}
        pond.Visible=nearby;
        if(!pond.Visible||dt<=0)return;
        nextBreach-=dt;nextWake-=dt;
        if(actor.Position.Y<.02f&&nextWake<=0){
            Pearls(actor.Position,5);
            nextWake=speed>.45f?.81f:3.31f;
        }
        float sight=DetailLevel==0?12:19;
        foreach(var f in shoal){
            float distance=f.Point.DistanceSquaredTo(location);
            // Far below the surface there is no useful silhouette to animate.
            bool visible=distance<Square(f.Leader==null?sight:sight*.78f);
            if(visible!=f.Displaying)f.Root.Visible=f.Displaying=visible;
            if(!visible)continue;
            float near=Sqrt(distance);
            FishAttention(f,near,dt,false);
            if(f.Arc<=0&&f.Leader==null&&f.Response<=0&&f.Curious<.12f&&near<5.4f&&nextBreach<=0&&FloatClearance(f.Point)>.32f){
                // Dart sideways and clear the water, but only with space to land.
                Vector2 away=(f.Point-location).Normalized();
                for(int j=0;j<4;j++){
                    var aim=away.Rotated((j%2==0?1:-1)*(j<2?1.14f:.49f));
                    var end=f.Point+aim*2.25f;
                    var mid=f.Point+aim*1.1f;
                    if(Height(end.X,end.Y)>-.51f||Height(mid.X,mid.Y)>-.4f||aim==Vector2.Zero)continue;
                    if(FloatClearance(f.Point+aim*1.86f)<.4f)continue;
                    f.Direction=aim;f.Arc=.001f;nextBreach=6.9f;break;
                }
            }
            if(f.Arc<=0){
                f.Phase+=dt*.67f;
                var target=f.Home+Vector2.FromAngle(f.Phase)*1.12f;
                if(f.Leader is Minnow lead){
                    // Offset the two followers on opposite sides of the wake.
                    target=lead.Point-lead.Direction*(.64f+.12f*Sin(f.Phase))+
                        lead.Direction.Orthogonal()*f.Flank*(.42f+.08f*Cos(f.Phase));
                }
                target=SwimTarget(f,target);
                if(Height(target.X,target.Y)>-.48f)target=f.Home;
                var dir=(target-f.Point).Normalized();
                f.Direction=Vector2.FromAngle(Mathf.LerpAngle(f.Direction.Angle(),dir.Angle(),Damp(4+5*f.Alarm,dt)));
            }else{
                f.Arc+=dt/.88f;
                if(f.Arc>=1)f.Arc=0;
            }
            bool airborne=f.Arc>0;
            float pursuit=f.Leader is Minnow parent?Ease(.94f,2.1f,f.Point.DistanceTo(parent.Point))*.83f:0;
            float pace=airborne?2.16f:.62f+pursuit+1.68f*f.Alarm+.61f*f.Curious;
            var step=f.Point+f.Direction*(dt*pace);
            // A fish turning in a narrow stream can overshoot even when its
            // target and home are both wet. Turn away before reaching the bank.
            if(!airborne&&Height(step.X,step.Y)>-.4f)f.Direction=(f.Home-f.Point).Normalized();
            else f.Point=step;
            f.Beat+=dt*(6.1f+3.1f*pace);
            float y=-.227f+.035f*Sin(f.Phase*3)+3.6f*f.Arc*(1-f.Arc);
            if(!airborne){
                y+=.152f*f.Curious-.055f*f.Alarm;
                if(!f.Answered&&f.Response>0&&(f.Curious>.69f||f.Alarm>.62f)){
                    f.Answered=true;
                    Ripple(XZ(f.Point));Pearls(XZ(f.Point),f.Leader==null?4:2);
                }
            }
            if(!airborne&&world==2){
                float dive=1-Ease(.04f,1.31f,FloatClearance(f.Point));
                if(dive>0)y=Max(y-.5f*dive,Height(f.Point.X,f.Point.Y)+.14f);
            }
            var pos=XZ(f.Point,y);
            if((f.Root.Position.Y<0)!=(y<0)){
                Ripple(pos);Pearls(pos,6);
            }
            f.Root.Position=pos;
            float pitch=airborne?Atan2(4.09f*(1-2*f.Arc),pace):.071f*Cos(f.Beat*.54f);
            f.Root.Rotation=new(pitch,Atan2(-f.Direction.X,-f.Direction.Y),Sin(f.Beat*.71f)*.16f);
            Fins(f);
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
