using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // Cross sections store distance, centre height and the two radii.
    private Dictionary<int,ArrayMesh> roeSkin=[];
    private readonly Dictionary<int,Dictionary<int,ArrayMesh>> roeSkinCache=[];
    private ArrayMesh RoeLoft(Vector4[] sections,int rings,int sides,Func<Vector3,Color> dye,bool upright=false){
        var points=new Vector3[(rings+1)*sides];var normals=new Vector3[points.Length];
        var colors=new Color[points.Length];var indices=new int[rings*sides*6];
        Vector4 At(int i)=>sections[Math.Clamp(i,0,sections.Length-1)];
        for(int i=0;i<=rings;i++){
            float s=i*(sections.Length-1f)/rings;
            int k=(int)s;
            float t=s-k;
            Vector4 a=At(k-1),b=At(k),c=At(k+1),d=At(k+2);
            // Catmull-Rom through b and c. The longitudinal axis must never fold back.
            var p=b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
            if(capturing&&i>0&&p.X<=(upright?points[(i-1)*sides].Y:points[(i-1)*sides].Z))
                throw new InvalidOperationException("Folded roe mesh");
            for(int j=0;j<sides;j++){
                float angle=j*Tau/sides;
                int n=i*sides+j;
                Vector3 v=new(Cos(angle)*Max(.0001f,p.Z),p.Y+Sin(angle)*Max(.0001f,p.W),p.X);
                points[n]=upright?new(v.X,v.Z,-v.Y):v;
                colors[n]=dye(v);
                if(i==rings)continue;
                int next=i*sides+(j+1)%sides;
                indices[6*n]=n;indices[6*n+1]=n+sides;indices[6*n+2]=next;
                indices[6*n+3]=next;indices[6*n+4]=n+sides;indices[6*n+5]=next+sides;
            }
        }
        for(int i=0;i<=rings;i++)for(int j=0;j<sides;j++){
            int n=i*sides+j;
            var across=points[i*sides+(j+1)%sides]-points[i*sides+(j+sides-1)%sides];
            var along=points[Math.Min(i+1,rings)*sides+j]-points[Math.Max(0,i-1)*sides+j];
            normals[n]=across.Cross(along).Normalized();
        }
        using var data=new Godot.Collections.Array();data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=points;data[(int)Mesh.ArrayType.Normal]=normals;
        data[(int)Mesh.ArrayType.Color]=colors;data[(int)Mesh.ArrayType.Index]=indices;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        return mesh;
    }
    private void ShapeRoe(){
        if(roeSkinCache.TryGetValue(world,out var cached)){roeSkin=cached;return;}
        roeSkin=roeSkinCache[world]=[];
        Color coat=new(world switch{0=>"b66c36",1=>"a55430",2=>"8f817c",3=>"bc764e",_=>"c88a50"});
        Color white=new("fce4c1"),warm=coat.Lightened(.19f),dark=coat.Darkened(.32f);
        Color Flank(Vector3 p){
            float z=p.Z,y=p.Y;
            var baseColor=warm.Lerp(coat,Ease(-.16f,.18f,y));
            baseColor=baseColor.Lerp(dark,.52f*Ease(.214f,.28f,y));
            baseColor=baseColor.Lerp(white,Max(Ease(-.154f,-.245f,y),Ease(.51f,.636f,z)));
            // Paint irregular fawn spots into the hide. No raised geometry or decals.
            if(y>.016f&&y<.242f&&z>-.43f&&z<.51f){
                for(int row=0;row<2;row++)for(int n=0;n<6;n++){
                    float x0=-.361f+.143f*n+.062f*row;
                    float h=.081f+.081f*row+.028f*Sin(n*1.27f+row);
                    float radius=.026f+.005f*Sin(n*2.7f+row);
                    float r=Square((z-x0)/(radius*1.44f))+Square((y-h)/radius);
                    if(r<1.6f)return baseColor.Lerp(white,Ease(1.6f,.37f,r)*(world==2?.39f:.82f));
                }
            }
            return baseColor;
        }
        roeSkin[Trunk]=RoeLoft([
            new(-.659f,.036f,0,0),new(-.603f,.026f,.135f,.182f),new(-.472f,.009f,.221f,.287f),
            new(-.316f,-.012f,.233f,.304f),new(-.094f,-.031f,.243f,.296f),new(.114f,-.017f,.224f,.266f),
            new(.237f,.011f,.2f,.246f),new(.416f,.018f,.231f,.263f),new(.555f,.023f,.189f,.21f),
            new(.642f,.032f,.104f,.132f),new(.685f,.044f,0,0)],72,40,Flank);
        roeSkin[Neck]=RoeLoft([
            new(-.758f,0,0,0),new(-.656f,0,.129f,.141f),new(-.52f,.008f,.137f,.141f),
            new(-.324f,.018f,.14f,.155f),new(-.12f,-.007f,.186f,.208f),
            new(.02f,-.021f,.207f,.219f),new(.169f,0,0,0)],28,22,
            p=>coat.Lerp(warm,.45f).Lerp(white,Ease(-.093f,-.15f,p.Y)*.88f));
        roeSkin[Face]=RoeLoft([
            new(-.386f,-.081f,0,0),new(-.34f,-.089f,.077f,.064f),new(-.265f,-.065f,.092f,.094f),
            new(-.196f,-.023f,.12f,.135f),new(-.116f,.004f,.161f,.174f),
            new(-.033f,.009f,.179f,.19f),new(.061f,.016f,.155f,.165f),
            new(.126f,.029f,.101f,.116f),new(.162f,.035f,0,0)],40,30,p=>{
                float y=p.Y,z=p.Z;
                var tint=warm.Lerp(coat,Ease(-.06f,.15f,y));
                tint=tint.Lerp(white,.84f*Ease(-.066f,-.13f,y));
                var cheek=Square((z+.22f)/.079f)+Square((y+.03f)/.033f);
                tint=tint.Lerp(dark,.46f*Ease(1.38f,.04f,cheek));
                float brow=Square((z+.111f)/.077f)+Square((y-.094f)/.024f);
                return tint.Lerp(white,.61f*Ease(1.55f,.39f,brow));
            });
        roeSkin[Ear]=roeSkin[Ear+1]=RoeLoft([
            new(-.045f,0,0,0),new(.024f,0,.039f,.028f),new(.121f,0,.082f,.039f),
            new(.209f,0,.065f,.031f),new(.298f,0,.026f,.014f),new(.336f,0,0,0)],24,18,
            p=>dark.Lerp(white,Ease(.004f,.014f,p.Y)).Lerp(new Color("c57966"),Ease(.015f,.03f,p.Y)),true);
        for(int i=0;i<4;i++){
            int j=Legs+i*4;
            float thigh=i<2?.114f:.169f;
            roeSkin[j]=RoeLoft([new(-.37f,0,0,0),new(-.12f,0,.088f,thigh),new(.22f,0,.098f,thigh),
                new(.54f,0,.076f,thigh*.76f),new(.9f,0,.053f,.066f),new(1.06f,0,.049f,.052f),
                new(1.139f,0,0,0)],24,14,p=>coat.Lerp(warm,Ease(0,1,p.Z)),true);
            roeSkin[j+1]=RoeLoft([new(-.18f,0,0,0),new(0,0,.049f,.056f),new(.57f,0,.041f,.047f),
                new(1,0,.039f,.048f),new(1.14f,0,0,0)],20,14,p=>warm.Lerp(coat,Ease(.21f,.97f,p.Z)),true);
            roeSkin[j+2]=RoeLoft([new(-.19f,0,0,0),new(0,0,.039f,.043f),new(.5f,0,.029f,.033f),
                new(.92f,0,.034f,.038f),new(1.13f,0,.041f,.046f),new(1.25f,0,0,0)],18,14,
                p=>coat.Lerp(dark,Ease(.04f,1,p.Z)),true);
        }
    }

    private void AddRoeHair(Dictionary<int,ArrayMesh> meshes,int level){
        var rng=new Random(815);
        foreach(var (joint,mesh) in roeSkin){
            if(joint>=Legs)continue;
            using var source=mesh.SurfaceGetArrays(0);
            var p=source[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var n=source[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var col=source[(int)Mesh.ArrayType.Color].AsColorArray();
            var index=source[(int)Mesh.ArrayType.Index].AsInt32Array();
            var pts=new List<Vector3>();var dirs=new List<Vector3>();var tints=new List<Color>();var coords=new List<Vector2>();
            for(int i=0;i<index.Length;i+=3){
                int a=index[i],b=index[i+1],c=index[i+2];
                float area=(p[b]-p[a]).Cross(p[c]-p[a]).Length()*.5f;
                int count=(int)(area*(level==2?2850:1100)+rng.NextSingle());
                for(int j=0;j<count;j++){
                    float u=rng.NextSingle(),v=rng.NextSingle();
                    if(u+v>1){u=1-u;v=1-v;}
                    float w=1-u-v;
                    var point=p[a]*w+p[b]*u+p[c]*v;
                    if(joint==Face&&point.Z<-.19f)continue;
                    var normal=(n[a]*w+n[b]*u+n[c]*v).Normalized();
                    var color=col[a]*w+col[b]*u+col[c]*v;
                    var grain=(joint>=Ear?Vector3.Up:new Vector3(0,-.37f,1)).Slide(normal).Normalized();
                    var side=normal.Cross(grain)*.0033f;
                    float seed=rng.NextSingle(),length=(joint<=Neck?.029f:.014f)*(.66f+.54f*seed)*(world==2?1.26f:1);
                    var root=point-normal*.0018f;
                    pts.Add(root-side);pts.Add(root+side);pts.Add(point+grain*length+normal*(length*.38f));
                    for(int k=0;k<3;k++){
                        dirs.Add(normal);tints.Add(k==2?color.Lightened(.066f):color.Darkened(.04f));
                        coords.Add(new(k==2?length*.38f:0,seed));
                    }
                }
            }
            if(pts.Count==0)continue;
            using var data=new Godot.Collections.Array();data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=pts.ToArray();data[(int)Mesh.ArrayType.Normal]=dirs.ToArray();
            data[(int)Mesh.ArrayType.Color]=tints.ToArray();data[(int)Mesh.ArrayType.TexUV]=coords.ToArray();
            var hairs=new ArrayMesh();hairs.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            meshes.Add(joint,hairs);
        }
    }
}
