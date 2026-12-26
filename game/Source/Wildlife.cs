using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private const int Fliers=11,Blooms=36;
    private MultiMesh flock=null!,butterflies=null!,swifts=null!,insects=null!;
    private readonly Vector2[] meadow=new Vector2[Blooms],lastFlight=new Vector2[Blooms];
    private readonly float[] stir=new float[Blooms],flutters=new float[Blooms],bearing=new float[Blooms];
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
    private MultiMesh SwiftMesh(bool wing){
        var geo=new ImmediateMesh();
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        geo.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
        void Face(Vector3 a,Vector3 b,Vector3 c,string color){
            geo.SurfaceSetColor(new Color(color));geo.SurfaceAddVertex(a);geo.SurfaceAddVertex(b);geo.SurfaceAddVertex(c);
        }
        bool gull=world==4;
        string cap=gull?"c3d0d9":"35313b",breast=gull?"fffaef":"544b50";
        if(wing){
            // Keep each distant bird to three instances. The swift has swept sickle wings,
            // the gull a broad wrist with dark primary tips and pale mirrors.
            Vector3 shoulder=new(0,0,-.126f),elbow=new(.28f,.028f,-.163f);
            Vector3 edge=new(.31f,0,gull?.103f:.05f),wrist=new(.51f,.005f,gull?-.154f:-.074f);
            Vector3 tip=new(gull?.86f:.76f,-.052f,gull?.064f:.274f);
            Face(shoulder,elbow,edge,cap);
            Face(shoulder,edge,new(.01f,0,.127f),breast);
            Face(elbow,edge,wrist,cap);
            if(gull){
                Vector3 seam=new(.56f,0,.089f);
                Face(edge,wrist,seam,cap);
                for(int j=0;j<5;j++){
                    float u=j*.2f;
                    Vector3 a=wrist.Lerp(seam,u),b=wrist.Lerp(seam,u+.217f);
                    var t=tip+new Vector3(-.052f*j,0,j*.029f);
                    Face(a,b,t,"2c2d36");
                    if(j<2)Face(a.Lerp(t,.85f),b.Lerp(t,.86f),t+new Vector3(.02f,0,.003f),"fffafa");
                }
            }else{
                Face(edge,wrist,tip,"272732");
                Face(edge,tip,new(.5f,0,.128f),cap);
            }
        }else{
            Vector3 beak=new(0,0,-.319f),rear=new(0,0,.293f),belly=new(0,-.082f,-.069f),back=new(0,.086f,-.064f);
            for(int s=-1;s<2;s+=2){
                Vector3 side=new(s*.091f,0,-.083f);
                Face(side,back,beak,gull?breast:cap);Face(side,back,rear,cap);
                Face(side,belly,beak,breast);Face(side,belly,rear,breast);
                var edge=new Vector3(s*.105f,0,gull?.34f:.392f);
                Face(new(0,0,.081f),new(s*.047f,0,.117f),edge,cap);
                Face(new(0,0,.081f),gull?new(0,0,.36f):rear,edge,gull?breast:cap);
                if(gull)Face(new(s*.025f,0,-.26f),new(0,.023f,-.271f),new(0,0,-.41f),"edb23a");
                else Face(new(0,-.04f,-.223f),new(s*.033f,-.037f,-.212f),beak,"cec6b6");
            }
        }
        geo.SurfaceEnd();
        return Instances(geo,wing?Fliers*2:Fliers);
    }
    private MultiMesh leaves=null!,drops=null!;
    private Node3D cache=null!;
    private float scatter,wet;
    private Vector3 origin,wetOrigin;
    private void Scatter(Vector3 at){
        origin=at;scatter=1.27f;Foley("leaves");
    }
    private void Droplets(Vector3 at,bool airborne=false){
        wet=.72f;wetOrigin=at;
        if(!airborne){wetOrigin.Y=0;Ripple(at);}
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
            Material=new StandardMaterial3D{AlbedoColor=new Color(world switch{2=>"e0f6ff",1=>"ea7b23",3=>"ffb5ce",_=>"dab64c"})}},26);
        drops=Instances(new SphereMesh{Radius=.024f,Height=.078f,RadialSegments=6,Rings=3,
            Material=new StandardMaterial3D{AlbedoColor=new Color("aee6ee")}},21);
        leaves.VisibleInstanceCount=drops.VisibleInstanceCount=0;
        cache=new MeshInstance3D{Mesh=new SphereMesh{Radius=.103f,Height=.19f,Material=new StandardMaterial3D{AlbedoColor=new Color("af2033")}},Visible=false};
        land.AddChild(cache);
        flock=SwiftMesh(true);swifts=SwiftMesh(false);
        butterflies=Instances(ButterflyWing(false),Blooms*2);
        insects=Instances(new SphereMesh{Radius=1,Height=2,RadialSegments=6,Rings=3,
            Material=new StandardMaterial3D{AlbedoColor=new Color("261c32")}},Blooms);
        butterflies.VisibleInstanceCount=insects.VisibleInstanceCount=0;
        for(int i=0;i<Blooms;i++){
            float radius=5+(i*4.77f)%48;
            Vector2 point=i<sites.Length?sites[i].Center+Vector2.FromAngle(i*2.47f)*1.7f:
                Vector2.FromAngle(i*2.39f)*radius;
            if(i==0&&HasResident(Resident.Butterfly))point=ResidentHome(Resident.Butterfly);
            meadow[i]=lastFlight[i]=point;
            stir[i]=0;flutters[i]=bearing[i]=i*2.39f;
        }
        Array.Fill(ages,9);lastSplash=-10;
    }
    private void Wildlife(float dt){
        Disturbances(dt);
        gullTime=Max(0,gullTime-dt);
        Soar();
        if(world!=2)Pollinate(dt);
        if(actor.Position.Y<.04f&&tick-lastSplash>(speed>.4f?.29f:1.55f)){
            lastSplash=tick;
            Ripple(actor.Position);
        }
        for(int i=0;i<ages.Length;i++){
            ages[i]+=dt;
            circles[i]=new Vector4(ripples[i].X,ripples[i].Z,ages[i],0);
        }
        lake.SetShaderParameter(RipplesParam,circles);
    }
    private void Soar(){
        // Two loose formations at different altitudes. Fly along the tangent, leaning into the turn.
        for(int i=0;i<Fliers;i++){
            if(i==0&&world==4){
                // Reserve one existing gull. Bank from its shoreline circle
                // into a low figure eight and glide back to the same perch.
                float t=6.4f-gullTime,blend=Ramp(t,0,1.8f,4.4f,6.4f);
                var home=ResidentHome(Resident.Gull);
                var cruising=home+Vector2.FromAngle(tick*1.12f)*1.46f;
                var arc=location+new Vector2(gullTurn*2.5f*Sin(t*2),-1.6f+.85f*Sin(4*t)).Rotated(-yaw);
                var next=cruising.Lerp(arc,blend);
                var delta=gullPoint-next;
                float heading=delta.LengthSquared()<.000001f?-tick*1.12f:Atan2(delta.X,delta.Y);
                gullPoint=next;
                float elevation=Smooth(2.42f+.34f*Sin(1.54f*tick),1.32f+.32f*Cos(t*4),blend)+8*Shelter;
                var gull=new Transform3D(Basis.FromEuler(new(.07f*Sin(tick),heading,.24f+.39f*Sin(t*2)*blend)),
                    GroundAt(next,elevation));
                swifts.SetInstanceTransform(0,gull);
                Flutter(flock,0,gull,.2f+.39f*Sin(tick*4.7f)*(1-.73f*blend));
                continue;
            }
            bool near=i<7;
            float sign=near?1:-1;
            float phase=near?tick*.147f+i*.065f:2.41f-tick*.115f+i*.057f;
            float radius=Shelter*(world==4?8:28)+(near?26:44)+1.4f*Abs((near?3:8)-i)+Sin(tick*.74f+i);
            Vector2 point=new Vector2(Sin(phase),-Cos(phase))*radius+WindDir*(Breeze*1.35f);
            float y=(near?10.3f:13.6f)+1.55f*Sin(phase*3+i*.55f)+.23f*i+.82f*Rain+Shelter*(world==4?1.7f:5.6f);
            float bank=sign*(.19f+.24f*Sin(phase*2+i*.33f))+.27f*Breeze*Sin(tick*.93f+i);
            var pose=new Transform3D(Basis.FromEuler(new(.16f*Cos(phase*3+i*.55f),
                sign*(-PI*.5f)-phase,bank)),XZ(point,y));
            float beat=Ease(-.22f,.77f,Sin(tick*1.41f+i*.64f)+Rain*.42f);
            swifts.SetInstanceTransform(i,pose);
            Flutter(flock,i,pose,.115f+.64f*Sin(tick*(world==4?4.7f:10.1f)+i)*beat);
        }
    }
    private void Pollinate(float dt){
        int n=0;
        for(int i=0;i<Blooms;i++){
            var away=meadow[i]-location;
            if(away.LengthSquared()>34*34)continue;
            float distance=away.Length();
            float t=tick*(.89f+.014f*(i%9))+i*3.71f;
            float startle=1-Ease(.5f,calling>0?5.1f:2.45f,distance);
            stir[i]=Smooth(stir[i],startle,Damp(startle>0?4.7f:1.75f,dt));
            float hide=Ease(.25f+.031f*(i%7),.91f,Shelter);
            float rest=Max(hide,Max(Rain*.86f,Ramp(Mathf.PosMod(t,10),4.3f,5.9f,7.23f,8.88f))*(1-stir[i]));
            var sweep=new Vector2(1.17f*Sin(t)+.32f*Sin(t*2.8f),1.27f*Cos(.81f*t));
            var p=meadow[i]+(sweep+WindDir*(Breeze*.67f))*(1-rest)+away.Normalized()*stir[i]*.78f;
            float greeting=ButterflyCircle(i,ref p);
            rest*=1-greeting;
            var motion=lastFlight[i]-p;
            if(motion.LengthSquared()>.000001f)bearing[i]=Mathf.LerpAngle(bearing[i],Atan2(motion.X,motion.Y),Damp(8.7f,dt));
            lastFlight[i]=p;
            float hover=.96f+.24f*Sin(t*2.1f)+.08f*Sin(t*6.66f)+.74f*stir[i];
            hover+=greeting*(.34f+.22f*Cos(t*2.6f));
            float y=Max(0,Height(p.X,p.Y))+Smooth(hover,.36f-.23f*hide,rest);
            float size=(.65f+.14f*Sin(i*3.13f))*(1-Ease(28,34,distance));
            if(i==0&&HasResident(Resident.Butterfly))size*=1.53f;
            var pose=new Transform3D(Basis.FromEuler(new(.17f*Sin(t*3),bearing[i],.26f*Sin(t*2.4f)))*
                Basis.FromScale(Vector3.One*Max(.005f,size)),XZ(p,y));
            flutters[i]+=dt*Smooth(21+2.7f*Sin(t)+3*stir[i],4.7f,rest);
            insects.SetInstanceTransform(n,pose*new Transform3D(Basis.FromScale(new(.014f,.014f,.071f)),Vector3.Zero));
            Flutter(butterflies,n++,pose,.69f+.31f*rest+.43f*hide+(.68f-.36f*rest-.26f*hide)*Sin(flutters[i]));
        }
        butterflies.VisibleInstanceCount=n*2;insects.VisibleInstanceCount=n;
    }
    private static void Flutter(MultiMesh mesh,int i,Transform3D pose,float opening){
        mesh.SetInstanceTransform(i*2,new(pose.Basis*new Basis(Vector3.Back,opening),pose.Origin));
        mesh.SetInstanceTransform(i*2+1,new(pose.Basis*new Basis(Vector3.Back,PI-opening),pose.Origin));
    }
}
