using Godot;
using static System.MathF;

namespace kf.ember.game;

public partial class Valley
{
    // Embed the roots in the brush, including its upturned tip. The plumes
    // themselves stay upright in world space even when the fox curls up.
    private static readonly (Vector3 Root,float Radius,float Height)[] Plumes=[
        (new( .02f,-.044f,.49f),.085f,.28f),
        (new(-.11f,-.031f,.67f),.105f,.42f), (new(.12f,-.042f,.73f),.098f,.33f),
        (new( .02f, .039f,.86f),.145f,.49f),
        (new(-.17f, .033f,1.02f),.140f,.51f), (new(.16f,.053f,1.05f),.144f,.59f),
        (new(-.01f, .146f,1.14f),.165f,.67f),
        (new(-.17f, .196f,1.29f),.142f,.61f), (new(.18f,.175f,1.27f),.135f,.46f),
        (new( .06f, .341f,1.43f),.144f,.76f), (new(-.12f,.395f,1.47f),.115f,.54f),
        (new( .01f, .566f,1.52f),.124f,.72f)
    ];
    private static readonly StringName FlameBend="bend",FlameClock="clock",FlameDraft="draft";
    private MultiMeshInstance3D flames=null!;
    private ShaderMaterial flameShader=null!;
    private OmniLight3D? fireRoot;
    private readonly (float Age,Vector3 Origin,Vector3 Drift)[] cinders=new (float,Vector3,Vector3)[18];
    private float lastFlameTime;
    private bool inPortrait;
    private Vector3 lastFlamePosition;

    private void AttachFlames(){
        fireRoot=glow;
        flameShader=new ShaderMaterial{Shader=new Shader{Code=FileAccess.GetFileAsString("res://Shaders/flame.gdshader")}};
        var mesh=new CylinderMesh{TopRadius=1,BottomRadius=1,Height=1,RadialSegments=13,Rings=14,
            CapTop=false,CapBottom=false,Material=flameShader};
        var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,
            InstanceCount=Plumes.Length,CustomAabb=new Aabb(new(-4,-3,-4),new(8,8,8))};
        flames=new MultiMeshInstance3D{Multimesh=batch,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        glow.AddChild(flames); // Inherit visibility on fox selection and lifetime on scene changes.
    }

    // Same bend as rig 2 in land.gdshader, so the roots follow lateral ripples.
    private static Vector3 BrushPoint(Vector3 p,Vector4 bend){
        float z=p.Z,a=z*bend.X;
        if(Abs(bend.X)>.001f){
            p.Z=Sin(a)/bend.X-p.X*Sin(a);
            p.X=(1-Cos(a))/bend.X+p.X*Cos(a);
        }
        p.X+=bend.Y*z*z*Sin(bend.Z-3.1f*z);
        p.Y+=bend.W*z*z;
        return p;
    }

    private void AnimateFlames(float t,Vector4 bend){
        bool attach=!ReferenceEquals(fireRoot,glow);
        if(attach)AttachFlames();
        var brush=tail.GlobalTransform;
        float size=brush.Basis.Y.Length();
        Vector2 motion=choosing?Vector2.Zero:vel;
        Vector2 breeze=WindDir*(Breeze*(.18f+.06f*Sin(t*2.7f)));
        glow.Position=BrushPoint(new(0,.35f,1.35f),bend);
        glow.LightEnergy=.59f+.12f*Sin(t*6.4f)+.065f*Sin(t*14.1f);
        flames.GlobalTransform=new Transform3D(Basis.Identity,brush.Origin);
        flameShader.SetShaderParameter(FlameClock,t);
        flameShader.SetShaderParameter(FlameDraft,breeze-motion*.091f);
        var batch=flames.Multimesh;
        for(int i=0;i<Plumes.Length;i++){
            var (root,r,h)=Plumes[i];
            float flicker=1.22f+.125f*Sin(t*4.17f+i*2.39f);
            root.Y+=.071f;
            var scale=Basis.Identity.Scaled(new Vector3(r*.83f,h*flicker,r*.83f)*size);
            batch.SetInstanceTransform(i,new Transform3D(scale,brush.Basis*BrushPoint(root,bend)));
        }

        // Detached cinders keep their own trajectory through turns and jumps.
        bool reset=attach||inPortrait!=choosing||t<lastFlameTime||t-lastFlameTime>.2f
            ||lastFlamePosition.DistanceSquaredTo(brush.Origin)>4;
        inPortrait=choosing;lastFlameTime=t;lastFlamePosition=brush.Origin;
        for(int i=0;i<cinders.Length;i++){
            ref var c=ref cinders[i];
            float age=Mathf.PosMod(t*(1.12f+.11f*(i%4))+i*.618f,1);
            if(reset||age<c.Age){
                var (root,_,h)=Plumes[3+i%9];
                c.Origin=brush*BrushPoint(root,bend)+Vector3.Up*(h*size*.57f);
                var drift=breeze+motion*.35f+new Vector2(Sin(t+i*7),Cos(t+i*7))*.26f;
                c.Drift=new(drift.X,.62f+.14f*(i%5),drift.Y);
            }
            c.Age=age;
            var p=c.Origin+c.Drift*age+new Vector3(Sin(7*t+i),0,Cos(6*t+i))*(.084f*age);
            float radius=.024f*size*Min(1,age*9)*(1-age*age)+.0001f;
            embers.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(new Vector3(1,1.63f,1)*radius),p));
        }
    }
}
