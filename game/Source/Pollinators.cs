using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One scalloped forewing and hindwing. The radial strips share edges with the veins,
    // so the pattern stays legible when both sides are seen in the close-up.
    private ImmediateMesh ButterflyWing(bool detail){
        var mesh=new ImmediateMesh();
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
        Color ink=new("202138"),gold=new("ffe298"),ivory=new("fff6df");
        Color tint=new(world switch{1=>"ff9f31",2=>"a99aff",3=>"ff7e9f",4=>"47e8cc",_=>"53dffd"});
        Color root=new(world switch{1=>"bf4424",2=>"496cc9",3=>"bb3b67",4=>"0b94ae",_=>"3460bc"});
        void Face(Vector3 a,Vector3 b,Vector3 c,Color color){
            mesh.SurfaceSetColor(color);mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);mesh.SurfaceAddVertex(c);
        }
        void Silk(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc){
            mesh.SurfaceSetColor(ca);mesh.SurfaceAddVertex(a);
            mesh.SurfaceSetColor(cb);mesh.SurfaceAddVertex(b);
            mesh.SurfaceSetColor(cc);mesh.SurfaceAddVertex(c);
        }
        void Disk(Vector3 at,float r,Color color){
            for(int i=0;i<10;i++){
                float a=i*Tau/10,b=(i+1)*Tau/10;
                Face(at,at+new Vector3(Cos(a),0,Sin(a))*r,at+new Vector3(Cos(b),0,Sin(b))*r,color);
            }
        }
        void Lobe(Vector3 basePoint,Vector2[] outline,float height){
            for(int i=1;i<outline.Length;i++){
                var a=XZ(outline[i-1],height);
                var b=XZ(outline[i],height);
                float border=detail?.84f:.88f;
                var c=basePoint.Lerp(a,border);var d=basePoint.Lerp(b,border);
                var lo=c.Lerp(d,.041f);var hi=d.Lerp(c,.041f);
                var scallop=basePoint.Lerp(a.Lerp(b,.5f),detail?1.029f:1.014f);
                Face(a,scallop,c,ink);Face(c,scallop,d,ink);Face(d,scallop,b,ink);
                Face(basePoint,c,lo,ink);Face(basePoint,hi,d,ink);
                var inner=basePoint.Lerp(lo,.41f);var outer=basePoint.Lerp(hi,.41f);
                Color wash=tint.Lerp(ivory,.11f*(i%3));
                Color gleam=wash.Lerp(ivory,.45f);
                Silk(basePoint,inner,outer,root.Darkened(.35f),wash,wash);
                Silk(inner,lo,hi,wash,gleam,tint);
                Silk(inner,hi,outer,wash,tint,wash);
                if(detail&&i>=2&&i<=outline.Length-2){
                    Vector3 middle=basePoint.Lerp(a.Lerp(b,.5f),.914f);
                    for(int s=-1;s<=1;s+=2){
                        Disk(middle+Vector3.Up*(.00038f*s),.0032f+.0013f*(i%2),i%3==0?gold:ivory);
                        Disk(basePoint.Lerp(middle,.86f)+Vector3.Up*(.00035f*s),.0025f,root);
                    }
                }
            }
        }
        Lobe(new(0,.001f,-.024f),[new(.025f,-.055f),new(.074f,-.094f),new(.121f,-.124f),
            new(.159f,-.139f),new(.181f,-.126f),new(.188f,-.091f),new(.169f,-.048f),
            new(.148f,-.012f),new(.122f,.012f),new(.066f,.021f),new(.011f,.018f)],.001f);
        Lobe(new(0,0,.001f),[new(.102f,-.009f),new(.139f,.023f),new(.134f,.055f),
            new(.101f,.088f),new(.076f,.092f),new(.053f,.108f),new(.018f,.081f),new(.004f,.041f)],0);
        Face(new(.091f,0,.082f),new(.111f,0,.075f),new(.119f,0,.138f),ink);
        Face(new(.063f,0,.092f),new(.079f,0,.077f),new(.077f,0,.123f),ink);
        if(detail)for(int side=-1;side<=1;side+=2){
            Vector3 spot=new(.078f,.00041f*side,.051f);
            Disk(spot,.022f,ink);
            Disk(spot+Vector3.Up*(.00032f*side),.016f,gold);
            Disk(spot+Vector3.Up*(.00064f*side),.012f,ink);
            Disk(spot+new Vector3(.001f,.00081f*side,.003f),.008f,new Color("4771b6"));
            Disk(spot+new Vector3(-.003f,.00096f*side,-.004f),.004f,ivory);
            Vector3 crest=new(.132f,.00138f*side+.001f,-.084f);
            Disk(crest,.018f,gold);
            Disk(crest+Vector3.Up*(.00026f*side),.014f,ink);
            Disk(crest+Vector3.Up*(.00051f*side),.008f,new Color("6188d6"));
        }
        mesh.SurfaceEnd();
        return mesh;
    }

    private readonly Node3D[] mothWings=new Node3D[2];
    private float flutterTime,mothEscape,mothYaw,mothBank,mothFade;
    private Vector3 mothStart,mothDrift,mothOffset;
    private Basis mothLaunch;
    private bool visitingMoth;
    private void SetupMoth(){
        moth=Group(land);moth.Visible=false;mothEscape=flutterTime=0;visitingMoth=false;
        var wing=ButterflyWing(true);
        var body=new AnimalModel();
        const string ink="262339";
        body.Add(0,ink,new(0,0,.026f),new(.009f,.009f,.053f));
        body.Add(0,ink,new(0,0,-.013f),new(.014f,.014f,.032f));
        body.Add(0,ink,new(0,.002f,-.044f),new(.015f,.014f,.014f));
        for(int i=0;i<2;i++){
            int side=2*i-1;
            var node=new MeshInstance3D{Mesh=wing,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            moth.AddChild(node);mothWings[i]=node;
            body.Add(0,"1a1424",new(side*.012f,.003f,-.048f),Vector3.One*.006f);
            body.Add(0,"ffffff",new(side*.015f,.006f,-.052f),Vector3.One*.0025f);
            Vector3 stem=new(side*.006f,.009f,-.047f);
            for(int j=1;j<=6;j++){
                float t=j/6f;
                Vector3 end=new(side*(.006f+.039f*t*t),.009f+.066f*t-.027f*t*t,-.047f-.056f*t);
                var axis=end-stem;
                body.Add(0,ink,stem.Lerp(end,.5f),new(.0015f,.0015f,axis.Length()*.65f),
                    -Asin(axis.Y/axis.Length()),Atan2(axis.X,axis.Z));
                stem=end;
            }
            body.Add(0,"f4ba68",stem,Vector3.One*.0043f);
            for(int j=0;j<3;j++)
                body.Add(0,ink,new(side*.013f,-.011f,.007f-.014f*j),new(.0018f,.014f,.002f),.33f,0,side*.63f);
        }
        var rig=body.Bind(moth,pebble);rig.Bone[0]=Transform3D.Identity;rig.Apply();
    }
    private void UpdateMoth(float dt){
        float approach=Approach;
        float fade,settle,phase;
        Vector3 velocity;
        Basis resting;
        float size=Featured.Size;
        if(approach>0&&!VisitorStartled){
            var arc=RouteFor(false);
            phase=arc.Phase;
            float open=1-approach;
            settle=1-Ease(.003f,.126f,open);
            var offset=new Basis(Vector3.Up,angle+.32f)*arc.Offset(open,SceneTime>=13.4f,false)*size;
            velocity=visitingMoth&&dt>0?(offset-mothOffset)/dt:Vector3.Zero;
            if(!visitingMoth){
                mothYaw=angle+.32f+arc.Side*PI*.5f;
                mothBank=0;
            }
            visitingMoth=true;mothEscape=0;mothOffset=offset;
            var face=head.GlobalBasis.Orthonormalized();
            resting=face*new Basis(Vector3.Up,arc.Side*PI*.5f);
            moth.Position=Nose+face.Y*(.019f*size)+offset;
            fade=mothFade=Ease(0,.13f,approach);
        }else{
            if(visitingMoth&&(!zen||VisitorStartled)){
                mothEscape=2.27f;mothStart=moth.Position;
                mothLaunch=moth.Basis.Orthonormalized();
                mothYaw=Atan2(mothLaunch.Z.X,mothLaunch.Z.Z);
                mothDrift=XZ(Forward(mothYaw)*1.85f+WindDir*Breeze*.34f,.96f);
            }
            visitingMoth=false;
            mothEscape=Max(0,mothEscape-dt);
            if(mothEscape<=0){moth.Visible=false;return;}
            float t=2.27f-mothEscape;
            float lift=1-Exp(-6*t);
            resting=mothLaunch;phase=0;settle=1-Ease(0,.27f,t);
            var p=mothStart+mothDrift*(t-.11f*lift)+
                (Vector3.Up*(.33f+.09f*Sin(8*t))+mothDrift.Cross(Vector3.Up)*(.045f*Sin(4*t)))*lift;
            velocity=dt>0?(p-moth.Position)/dt:Vector3.Zero;
            moth.Position=p;
            fade=mothFade*Ease(0,.85f,mothEscape);
        }
        moth.Visible=fade>.002f;
        float last=mothYaw;
        mothYaw=FlightYaw(last,velocity,dt);
        float turn=Math.Clamp(Mathf.AngleDifference(last,mothYaw),-.33f,.33f);
        mothBank=Smooth(mothBank,turn,Damp(8,dt));
        float pitch=.12f*Sin(tick*6+phase)+Math.Clamp(velocity.Y*.29f,-.21f,.31f);
        var flying=Basis.FromEuler(new(pitch,mothYaw,mothBank+.11f*Cos(tick*4+phase)));
        var basis=flying.Slerp(resting,settle);
        moth.Transform=new(basis*Basis.FromScale(Vector3.One*(1.07f*size*Max(.002f,fade))),moth.Position);
        flutterTime+=dt*Smooth(21+3*Sin(tick*2.7f+phase),2.3f+.55f*Sin(phase+tick),settle);
        float extension=Smooth(.58f,1.13f,settle)+Smooth(.72f,.24f,settle)*Sin(flutterTime);
        mothWings[0].Rotation=new(0,0,extension);
        mothWings[1].Rotation=new(0,0,PI-extension);
    }
}
