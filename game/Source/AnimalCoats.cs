using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private enum Pile { Roe,Hare,Mouse,Bird }
    private sealed class CoatBinding(Node3D owner,Pile kind,IReadOnlyList<Marking> pieces,Transform3D[] bones)
    {
        public readonly Node3D Owner=owner;
        public readonly Pile Kind=kind;
        public readonly IReadOnlyList<Marking> Pieces=pieces;
        public readonly Transform3D[] Bones=bones;
        public readonly Dictionary<int,MeshInstance3D> Layers=[];
        public int Level;
    }
    private readonly List<CoatBinding> wildlifeCoats=[];
    private readonly Dictionary<(int,Pile,int),Dictionary<int,ArrayMesh>> coatLibrary=[];
    private ShaderMaterial? softCoat;
    private static readonly StringName CoatWind=new("breeze"),CoatAge=new("phase"),CoatSun=new("light_dir");

    // Each tuft is rooted on the triangles of the actual underlying ellipsoid, then
    // baked in bone space. Instances of the same species share all the geometry.
    private Dictionary<int,ArrayMesh> MakeAnimalCoat(CoatBinding coat,int level){
        var key=(world,coat.Kind,level);
        if(coatLibrary.TryGetValue(key,out var meshes))return meshes;
        meshes=coatLibrary[key]=[];
        if(coat.Kind==Pile.Roe){AddRoeHair(meshes,level);return meshes;}
        using var source=(coat.Kind==Pile.Bird?robinShape:pebble).GetMeshArrays();
        var vertices=source[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var indexData=source[(int)Mesh.ArrayType.Index];
        int[] indices=indexData.VariantType==Variant.Type.Nil?[]:indexData.AsInt32Array();
        int elements=indices.Length==0?vertices.Length:indices.Length;
        var random=new Random(281+(int)coat.Kind);
        bool plume=coat.Kind==Pile.Bird;
        var positions=new List<Vector3>();var normals=new List<Vector3>();
        var colors=new List<Color>();var uv=new List<Vector2>();
        for(int joint=0;joint<coat.Bones.Length;joint++){
            bool active=coat.Kind switch{
                Pile.Roe=>joint<=Brush||joint==Ear||joint==Ear+1,
                Pile.Hare=>joint<=2||joint is 6 or 7 or 10 or 11,
                Pile.Bird=>joint is 0 or 5 or 6,
                _=>true
            };
            if(!active)continue;
            positions.Clear();normals.Clear();colors.Clear();uv.Clear();
            foreach(var part in coat.Pieces){
                if(part.Joint!=joint)continue;
                var scale=part.Local.Basis.Scale;
                if(scale.LengthSquared()<.012f||Min(scale.X,Min(scale.Y,scale.Z))<.026f)continue;
                if(coat.Kind==Pile.Roe&&joint==Face&&part.Local.Origin.Z<-.26f)continue;
                float density=coat.Kind switch{Pile.Roe=>joint==Trunk?2400:4600,Pile.Hare=>5200,Pile.Mouse=>6600,_=>2200};
                float length=coat.Kind switch{Pile.Roe=>joint<=Neck?.035f:.019f,Pile.Hare=>.023f,Pile.Mouse=>.016f,_=>.038f};
                if(plume)length=joint==0?.009f:.014f;
                if(world==2&&!plume)length*=1.24f;
                var inverse=part.Local.AffineInverse();
                var normalMatrix=inverse.Basis.Transposed();
                Vector3 Point(int i)=>part.Local*vertices[indices.Length==0?i:indices[i]];
                for(int i=0;i<elements;i+=3){
                    Vector3 a=Point(i),b=Point(i+1),c=Point(i+2);
                    var face=(c-a).Cross(b-a);
                    int count=(int)(face.Length()*density*(level==2?.5f:.2f)+random.NextSingle());
                    if(count==0)continue;
                    for(int n=0;n<count;n++){
                        float u=random.NextSingle(),v=random.NextSingle();
                        if(u+v>1){u=1-u;v=1-v;}
                        var p=a+(b-a)*u+(c-a)*v;
                        var normal=(normalMatrix*(inverse*p)).Normalized();
                        var grain=plume&&joint>=5?new Vector3(joint==5?-1:1,0,.54f):
                            new Vector3(.14f*normal.X,-.42f,1);
                        var lay=grain.Slide(normal).Normalized();
                        var side=normal.Cross(lay);
                        float seed=random.NextSingle();
                        float size=length*(.7f+.57f*seed),height=size*(plume?.09f:.41f);
                        float radius=(plume?.0037f:.0034f)*(level==1?1.32f:1)*(.73f+.44f*random.NextSingle());
                        var root=p-normal*.0018f;
                        var tip=p+(lay+side*(seed-.5f)*.39f)*size+normal*height;
                        var baseTint=part.Tint.Darkened(.09f*seed);
                        var tipTint=part.Tint.Lightened(.036f+.064f*seed);
                        void Add(Vector3 position,Color tint,float rise){
                            positions.Add(position);normals.Add(normal);colors.Add(tint);uv.Add(new(rise,seed));
                        }
                        if(plume){
                            // Short, close-lying down. Keep the rounded crown and cheeks entirely smooth.
                            baseTint=part.Tint;
                            tipTint=part.Tint.Lightened(.017f);
                            var shoulder=root.Lerp(tip,.64f);
                            var spine=shoulder+normal*.0005f;
                            for(int s=-1;s<2;s+=2){
                                Vector3 edge=shoulder+side*(radius*s);
                                Add(root,baseTint,0);Add(edge,baseTint,height*.56f);Add(spine,tipTint,height*.65f);
                                Add(spine,tipTint,height*.65f);Add(edge,baseTint,height*.56f);Add(tip,tipTint,height);
                            }
                        }else{
                            Add(root-side*radius,baseTint,0);Add(root+side*radius,baseTint,0);Add(tip,tipTint,height);
                        }
                    }
                }
            }
            if(positions.Count==0)continue;
            using var arrays=new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=positions.ToArray();
            arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            meshes.Add(joint,mesh);
        }
        return meshes;
    }
    private void DressAnimals(){
        int detail=DetailLevel;
        float range=detail==2?10:6.8f;
        foreach(var coat in wildlifeCoats){
            bool near=detail>0&&coat.Owner.Visible&&coat.Owner.Position.DistanceSquaredTo(cam.Position)<range*range;
            if(near&&coat.Level!=detail){
                softCoat??=new ShaderMaterial{Shader=new Shader{Code=FileAccess.GetFileAsString("res://Shaders/animal_coat.gdshader")}};
                var meshes=MakeAnimalCoat(coat,detail);
                foreach(var (joint,mesh) in meshes){
                    if(!coat.Layers.TryGetValue(joint,out var layer)){
                        layer=new MeshInstance3D{MaterialOverride=softCoat,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                        coat.Owner.AddChild(layer);coat.Layers.Add(joint,layer);
                    }
                    layer.Mesh=mesh;
                }
                coat.Level=detail;
            }
            foreach(var (joint,layer) in coat.Layers){
                layer.Visible=near;
                if(near)layer.Transform=coat.Bones[joint];
            }
        }
        if(detail==0||softCoat==null)return;
        softCoat.SetShaderParameter(CoatWind,new Vector3(WindDir.X*Breeze,Rain,WindDir.Y*Breeze));
        softCoat.SetShaderParameter(CoatAge,tick);
        softCoat.SetShaderParameter(CoatSun,sun);
    }
}
