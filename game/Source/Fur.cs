using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private readonly Dictionary<(string part,int level),ArrayMesh> furCache=[];
    private readonly MeshInstance3D?[] guardHairs=new MeshInstance3D?[7];
    private static readonly string[] FurNames=["body","head","tail","fore","hind"];
    private MeshInstance3D FurParent(int slot)=>(MeshInstance3D)(slot switch{
        0=>coat,1=>head,2=>tail,_=>feet[slot-3]});
    private static readonly StringName FurBend=new("bend"), FurAir=new("air"),
        FurClock=new("clock"), FurLight=new("source_dir"), FurDusk=new("dusk");
    private Node3D? furAnchor;
    private ShaderMaterial? fibers;
    private string? groomedId;
    private int groomedLevel;

    // Sample the original triangles by area. Each strand is a tapered blade
    // rooted just inside the coat, with the original colour and interpolated normal.
    private ArrayMesh Groom(string id,int part,int level){
        string key=id+"."+FurNames[part];
        if(furCache.TryGetValue((key,level),out var cached))return cached;
        using var source=foxParts[key].SurfaceGetArrays(0);
        var points=source[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=source[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var colors=source[(int)Mesh.ArrayType.Color].AsColorArray();
        var rng=new Random(5801+part);
        float density=level==2?(sharedWindowsGpu?3100:7500):1250;
        bool fireBrush=id=="fire"&&part==2;
        float length=(part switch{0=>.046f,1=>.034f,2=>.073f,_=>.024f})
            *(id=="arctic"?1.29f:id=="fennec"?.77f:1);
        float muzzle=id switch{"red"=>.9225f,"gray"=>.94f,"arctic"=>.77f,"fennec"=>.86f,_=>1};
        float skull=id switch{"red"=>.845f,"gray"=>.88f,_=>1};
        if(part==1)density*=1.6f;
        var verts=new List<Vector3>();
        var dirs=new List<Vector3>();
        var shades=new List<Color>();
        var uv=new List<Vector2>();
        var indices=source[(int)Mesh.ArrayType.Index].AsInt32Array();
        bool indexed=indices.Length>0;
        for(int t=0;t<(indexed?indices.Length:points.Length);t+=3){
            int i=indexed?indices[t]:t,j1=indexed?indices[t+1]:t+1,j2=indexed?indices[t+2]:t+2;
            var a=points[i];var b=points[j1];var c=points[j2];
            // The moving eyes have their own rig tag. Keep the muzzle, nose and whiskers bare.
            if(part==1&&(colors[i].A>.5f||Max(a.Z,Max(b.Z,c.Z))<-.34f*muzzle))continue;
            if(part>=3&&colors[i].A>.83f)continue;
            if(part==0&&id=="fire"&&Max(a.Y,Max(b.Y,c.Y))>1.095f)continue;
            var face=(c-a).Cross(b-a);
            int count=(int)(face.Length()*.5f*density+rng.NextSingle());
            if(count==0)continue;
            face=face.Normalized();
            for(int j=0;j<count;j++){
                float u=rng.NextSingle(),v=rng.NextSingle();
                if(u+v>1){u=1-u;v=1-v;}
                var p=a*(1-u-v)+b*u+c*v;
                float fade=1;
                if(part==1){
                    // Feather the cheeks and forehead per strand, not per polygon.
                    var q=new Vector3(Abs(p.X)/(skull*(id=="arctic"?1.11f:1)),p.Y/skull,p.Z/muzzle);
                    float eye=q.DistanceTo(new Vector3(.192f,.065f,-.257f));
                    fade=Ease(-.337f,-.042f,q.Z)*Ease(.085f,.168f,eye);
                }
                if(fireBrush)fade=Ease(.25f,.015f,p.Y)*Ease(1.48f,1.22f,p.Z);
                if(part>=3)fade=Ease(.016f,-.17f,p.Y)*Ease(-.618f,-.55f,p.Y);
                if(fade<.09f||rng.NextSingle()>Sqrt(fade))continue;
                float ruff=part==0?Ease(.61f,.9f,p.Y)*Ease(-.19f,-.45f,p.Z):
                    part==1?Ease(.15f,-.087f,p.Y):0;
                var n=(normals[i]*(1-u-v)+normals[j1]*u+normals[j2]*v).Normalized();
                if(n.LengthSquared()<.1f)n=face;
                var grain=part switch{
                    2=>new Vector3(.08f*n.X,.53f*(p.Z-.72f),1),
                    1=>new Vector3(p.X*1.15f,-.25f-.55f*ruff,1),
                    >=3=>new Vector3(.12f*n.X,-1,.17f),
                    _=>new Vector3(.17f*n.X,p.Z<-.4f?-.86f:-.31f,1)
                };
                var lay=grain.Slide(n).Normalized();
                if(lay.LengthSquared()<.1f)lay=Vector3.Right.Cross(n).Normalized();
                var side=n.Cross(lay);
                float seed=rng.NextSingle();
                float size=length*(.66f+.56f*rng.NextSingle())*(1-.35f*ruff)*fade;
                float loft=size*(.35f+.24f*seed)*(1-.18f*ruff);
                var width=side*((.0033f+.0037f*rng.NextSingle())*(level==1?1.26f:sharedWindowsGpu?1:.72f)
                    *(1-.29f*ruff)*(part>=3?.66f:1)*Sqrt(fade));
                var root=p-face*Min(part==2?.006f:.003f,loft*.29f);
                var tip=p+(lay+side*(seed-.5f)*.39f)*size+n*loft;
                var col=colors[i]*(1-u-v)+colors[j1]*u+colors[j2]*v;
                var shade=col.Darkened(.025f+.16f*rng.NextSingle());
                verts.Add(root-width);verts.Add(root+width);verts.Add(tip);
                dirs.Add(n);dirs.Add(n);dirs.Add((n+lay*.18f).Normalized());
                shades.Add(shade);shades.Add(shade);
                shades.Add(col.Lightened((.018f+.112f*seed)*(part>=3?.45f:1)));
                uv.Add(new(0,seed));uv.Add(new(0,seed));uv.Add(new(loft,seed));
            }
        }
        using var data=new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=verts.ToArray();
        data[(int)Mesh.ArrayType.Normal]=dirs.ToArray();
        data[(int)Mesh.ArrayType.Color]=shades.ToArray();
        data[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        return furCache[(key,level)]=mesh;
    }

    private void CoatDetail(float dt){
        // The nodes belong to the current land. Retain only the immutable geometry.
        if(!ReferenceEquals(furAnchor,coat)){
            furAnchor=coat;Array.Clear(guardHairs);groomedId=null;
        }
        int level=DetailLevel;
        string id=Featured.Id;
        if(groomedId!=id||groomedLevel!=level){
            groomedId=id;groomedLevel=level;
            for(int i=0;i<guardHairs.Length;i++){
                var tuft=guardHairs[i];
                if(level==0||i>=3&&level<2){
                    if(tuft!=null)tuft.Visible=false;
                    continue;
                }
                if(tuft==null){
                    fibers??=new ShaderMaterial{Shader=CachedShader("fur")};
                    tuft=guardHairs[i]=new MeshInstance3D{MaterialOverride=fibers,ExtraCullMargin=i==2?2f:.25f,
                        CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                    FurParent(i).AddChild(tuft);
                }
                int part=i<3?i:i<5?3:4;
                tuft.Mesh=Groom(id,part,level);
                Rig(tuft,part switch{0=>4,1=>3,2=>id=="fire"?6:2,3=>1,_=>5});
                tuft.Visible=true;
            }
        }
        if(level==0||fibers==null)return;
        bool closeEnough=choosing||cam.Position.DistanceSquaredTo(actor.Position)<14*14;
        for(int i=0;i<guardHairs.Length;i++){
            if(guardHairs[i] is not { } tuft)continue;
            bool shouldShow=closeEnough&&(i<3||level>=2);
            if(tuft.Visible!=shouldShow)tuft.Visible=shouldShow;
        }
        if(!closeEnough)return;
        fibers.SetShaderParameter(FurClock,choosing?menuTime:tick);
        fibers.SetShaderParameter(FurAir,new Vector4(WindDir.X*Breeze,WindDir.Y*Breeze,Rain,wetFur));
        fibers.SetShaderParameter(PowderParam,choosing?0f:coatSnow);
        fibers.SetShaderParameter(FurLight,sun);
        fibers.SetShaderParameter(FurDusk,Nightfall);
        for(int i=0;i<guardHairs.Length;i++){
            if(guardHairs[i] is not {Visible:true} tuft)continue;
            tuft.SetInstanceShaderParameter(FurBend,partBend[i]);
            if(i>=3)tuft.SetInstanceShaderParameter(PawPose,pawPoses[i-3]);
        }
    }
}
