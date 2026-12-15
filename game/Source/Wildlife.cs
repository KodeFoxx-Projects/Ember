using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private MultiMesh flock=null!,butterflies=null!;
    private ShaderMaterial lake=null!;
    private readonly Vector4[] circles=new Vector4[5];
    private void Ripple(Vector3 pos){
        ripples[splash]=pos;ages[splash]=0;splash=(splash+1)%ripples.Length;
    }
    private readonly Vector3[] ripples=new Vector3[5];
    private readonly float[] ages=new float[5];
    private float lastSplash;
    private int splash;
    private MultiMesh Instances(Mesh mesh,int count){
        var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=count};
        land.AddChild(new MultiMeshInstance3D{Multimesh=batch,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        return batch;
    }
    private MultiMesh Wings(bool bird){
        var geo=new ImmediateMesh();
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        geo.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
        void Face(Vector3 a,Vector3 b,Vector3 c,string color){
            geo.SurfaceSetColor(new Color(color));geo.SurfaceAddVertex(a);geo.SurfaceAddVertex(b);geo.SurfaceAddVertex(c);
        }
        if(bird){
            Face(new(0,0,-.139f),new(.39f,.08f,-.076f),new(0,0,.17f),"1e2833");
            Face(new(.34f,.08f,-.076f),new(.75f,-.09f,.17f),new(.23f,.06f,.11f),"27303a");
        }else{
            string c=world==1?"ffe6b1":"67ceff";
            Face(new(0,0,0),new(.129f,0,-.137f),new(.156f,0,-.034f),c);
            Face(new(0,0,0),new(.156f,0,-.034f),new(.107f,0,.053f),c);
            Face(new(0,0,0),new(.108f,0,.061f),new(.068f,0,.098f),"b7f4ff");
        }
        geo.SurfaceEnd();
        return Instances(geo,bird?14:32);
    }
    private MultiMesh leaves=null!,drops=null!;
    private Node3D cache=null!;
    private float scatter,wet;
    private Vector3 origin,wetOrigin;
    private void Scatter(Vector3 at){
        origin=at;scatter=1.27f;Foley("leaves");
    }
    private void Droplets(Vector3 at){
        wet=.72f;wetOrigin=at;wetOrigin.Y=0;Ripple(at);
    }
    private void Disturbances(float dt){
        scatter=Max(0,scatter-dt);wet=Max(0,wet-dt);
        leaves.VisibleInstanceCount=scatter>0?leaves.InstanceCount:0;
        drops.VisibleInstanceCount=wet>0?drops.InstanceCount:0;
        for(int i=0;i<leaves.VisibleInstanceCount;i++){
            float u=Math.Clamp((1.27f-scatter-i%5*.051f)/1.01f,0,1);
            float a=i*2.39f,scale=Sin(PI*u);
            var p=origin+new Vector3(Cos(a),0,Sin(a))*u*(.65f+.19f*(i%6));
            p.Y+=(.39f+.19f*(i%4))*scale-u*.14f;
            var basis=new Basis(Vector3.Up,a+u*5)*new Basis(Vector3.Right,i+u*14);
            leaves.SetInstanceTransform(i,new(basis.Scaled(Vector3.One*Max(.001f,scale)),p));
        }
        for(int i=0;i<drops.VisibleInstanceCount;i++){
            float t=Math.Clamp((.72f-wet-i%4*.048f)/.56f,0,1);
            float a=i*2.39f;
            var at=wetOrigin+new Vector3(Cos(a),0,Sin(a))*(.09f+t*(.57f+.06f*(i%5)));
            at.Y+=4*t*(1-t)*(.129f+.086f*(i%5));
            drops.SetInstanceTransform(i,new(Basis.Identity.Scaled(Vector3.One*Max(.001f,1-t)),at));
        }
        if(action==3&&act>0){
            float t=1.6f-act,u=Ease(.25f,.76f,t);
            var p=places[3]+new Vector3(0,.19f-.27f*Ease(.79f,1.3f,t),.16f);
            cache.Position=Nose.Lerp(p,u)+Vector3.Up*Sin(PI*u)*.12f;
            cache.Visible=true;
        }else cache.Visible=false;
    }
    private void Animals(){
        scatter=wet=0;
        leaves=Instances(new SphereMesh{Radius=.064f,Height=.025f,RadialSegments=6,Rings=3,
            Material=new StandardMaterial3D{AlbedoColor=new Color(world==2?"e0f6ff":world==1?"ea7b23":"dab64c")}},26);
        drops=Instances(new SphereMesh{Radius=.024f,Height=.078f,RadialSegments=6,Rings=3,
            Material=new StandardMaterial3D{AlbedoColor=new Color("aee6ee")}},21);
        leaves.VisibleInstanceCount=drops.VisibleInstanceCount=0;
        cache=new MeshInstance3D{Mesh=new SphereMesh{Radius=.103f,Height=.19f,Material=new StandardMaterial3D{AlbedoColor=new Color("af2033")}},Visible=false};
        land.AddChild(cache);
        flock=Wings(true);butterflies=Wings(false);
        butterflies.VisibleInstanceCount=world==2?0:32;
        Array.Fill(ages,9);lastSplash=-10;
    }
    private void Wildlife(float dt){
        Disturbances(dt);
        for(int i=0;i<7;i++){
            float phase=tick*.117f+i*.049f;
            float x=Sin(phase)*28+i*.73f-11,z=-6-Cos(phase)*26+Abs(i-3)*1.61f;
            float y=10.82f+1.15f*Sin(phase*3+i*.55f)+i*.22f;
            Flutter(flock,i,new(x,y,z),-phase-PI*.5f,.17f+.47f*Sin(tick*6+i)*Max(0,Sin(tick*.97f+i*.4f)));
        }
        if(world!=2)for(int i=0;i<16;i++){
            float a=i*2.39f, r=4+(i*4.7f)%18f;
            float x=Cos(a)*r+1.6f*Sin(tick*.92f+i*.83f),z=5+Sin(a)*r+1.5f*Cos(tick*.72f+i*.77f);
            float y=Max(0,Height(x,z))+.89f+.29f*Sin(tick*2.2f+i);
            Flutter(butterflies,i,new(x,y,z),a-tick*.83f,.68f+.72f*Sin(tick*21+i));
        }
        if(actor.Position.Y<.04f&&tick-lastSplash>(speed>.4f?.29f:1.55f)){
            lastSplash=tick;
            Ripple(actor.Position);
        }
        for(int i=0;i<ages.Length;i++){
            ages[i]+=dt;
            circles[i]=new Vector4(ripples[i].X,ripples[i].Z,ages[i],0);
        }
        lake.SetShaderParameter("ripples",circles);
    }
    private static void Flutter(MultiMesh mesh,int i,Vector3 p,float yaw,float opening){
        var pose=new Basis(Vector3.Up,yaw)*new Basis(Vector3.Back,opening);
        mesh.SetInstanceTransform(i*2,new(pose,p));
        mesh.SetInstanceTransform(i*2+1,new(new Basis(Vector3.Up,yaw)*new Basis(Vector3.Back,PI-opening),p));
    }
}
