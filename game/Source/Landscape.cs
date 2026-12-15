using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Linq;
using static System.MathF;
using Env = Godot.Environment;
namespace kf.ember.game;

public partial class Valley
{
    private Node3D land = null!, actor = null!, coat = null!, head = null!, tail = null!;
    private readonly Node3D[] feet = new Node3D[4], ears = new Node3D[2];
    private readonly Dictionary<string,ArrayMesh> foxParts = [];
    private readonly List<Vector3> obstacles = [];
    internal Vector3[] places = [];
    internal string[][] entries = [];
    internal string worldName = "", hour = "", track = "";
    private readonly Dictionary<string,ShaderMaterial> materials = [];
    private Vector3 sun;
    private Env atmosphere=null!;
    private ShaderMaterial skyMaterial=null!;
    private DirectionalLight3D keyLight=null!;
    private Vector3 firstSun;
    private Color firstFog,firstLight;
    internal int world;
    private static Vector3 V(JsonElement p) => new(p[0].GetSingle(),p[1].GetSingle(),p[2].GetSingle());
    private static Color Hex(JsonElement p) => new(p.GetString()!);
    private static float Square(float x)=>x*x;
    internal float Height(float x,float z){
        float border=Max(0,Sqrt(x*x+z*z)-Boundary(Atan2(z,x))+1);
        int k=world;
        if(k>=3){x=-x;k-=3;}
        float r=Sqrt(x*x+z*z);
        float lake=Sqrt(Square((x-9+5*k)/(14-1.6f*k))+Square((z+11)/(12+1.4f*k)));
        float island=3.6f*Exp(-Square((x-9+5*k)/4)-Square((z+13)/3.2f));
        float roll=.66f*Sin(x*.145f+k)*Cos(z*.147f)+.5f*Sin(z*.224f+k)+.29f*Sin(x*.29f+z*.12f)+.12f*Sin(z*.55f-x*.43f);
        return 1.65f+roll+1.2f*Exp(-Square((z-14)/8)) - 4.1f/(1+Exp((lake-1)*7))+island
            +Min(13,border*border*.265f)+Max(0,r-28)*(.078f+.065f*Sin(Atan2(z,x)*8+k))+Max(0,r-50)*.035f;
    }
    private ShaderMaterial ShaderFor(string name){
        var mat = new ShaderMaterial{Shader=new Shader{Code=FileAccess.GetFileAsString($"res://Shaders/{name}.gdshader")}};
        mat.SetShaderParameter("sun",sun);
        mat.SetShaderParameter("night",world==2);
        return mat;
    }
    private void Atmosphere(JsonElement info){
        bool night=world==2;
        firstSun=sun=V(info.GetProperty("sun")).Normalized();
        skyMaterial=ShaderFor("sky");
        var tones=info.GetProperty("sky");
        firstFog=Hex(info.GetProperty("fog"));
        firstLight=Hex(tones[2]);
        skyMaterial.SetShaderParameter("zenith",Hex(tones[0]));
        skyMaterial.SetShaderParameter("horizon",Hex(tones[1]));
        atmosphere=new Env{
            BackgroundMode=Env.BGMode.Sky,
            Sky=new Sky{SkyMaterial=skyMaterial,RadianceSize=Sky.RadianceSizeEnum.Size32},
            // The lake traces its own reflections. No IBL convolution for the moving sky.
            AmbientLightSource=Env.AmbientSource.Color,ReflectedLightSource=Env.ReflectionSource.Disabled,
            AmbientLightColor=new Color(night?"91b5fe":"b2cced"),AmbientLightEnergy=night?.43f:.54f,
            TonemapMode=Env.ToneMapper.Aces,TonemapExposure=1.09f,TonemapWhite=5,
            FogEnabled=true,FogLightColor=firstFog,FogLightEnergy=night?.29f:.95f,
            FogSkyAffect=0,FogMode=Env.FogModeEnum.Depth,FogDepthBegin=6,FogDepthEnd=world==1?108:168,FogDepthCurve=.78f,FogDensity=.91f,FogSunScatter=.065f,
            GlowEnabled=true,GlowIntensity=.48f,GlowBloom=.028f,GlowHdrThreshold=1.15f,
            SsaoEnabled=true,SsaoRadius=1.12f,SsaoPower=1.55f,SsaoIntensity=2.3f,
        };
        land.AddChild(new WorldEnvironment{Environment=atmosphere});
        keyLight = new DirectionalLight3D{LightColor=firstLight,LightEnergy=night?.77f:2.03f,
            SkyMode=DirectionalLight3D.SkyModeEnum.LightOnly,
            ShadowEnabled=true,DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel2Splits,DirectionalShadowMaxDistance=34,ShadowNormalBias=1.36f,ShadowBias=.056f,LightAngularDistance=1.3f};
        land.AddChild(keyLight);
        keyLight.LookAtFromPosition(new Vector3(sun.X,Max(.46f,sun.Y),sun.Z)*56,Vector3.Zero);
        lake=ShaderFor("lake");
        lake.SetShaderParameter("water",Color.FromHtml("#"+info.GetProperty("water").GetInt32().ToString("x6")));
        lake.SetShaderParameter("light_tint",firstLight);
        land.AddChild(new MeshInstance3D{Mesh=new PlaneMesh{Size=new Vector2(136,136)},MaterialOverride=lake,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        // Only the fox needs individual joint uniforms. Thousands of plant cells
        // sharing them would exhaust the renderer's instance buffer on fast travel.
        var shader=ShaderFor("land");
        var staticShader=new Shader{Code=shader.Shader.Code.Replace("instance uniform","const")};
        foreach(var type in new[]{"solid","grass","plant","tree","ground","fox","mountain"}){
            var mat=(ShaderMaterial)shader.Duplicate();
            if(type!="fox")mat.Shader=staticShader;
            mat.SetShaderParameter("kind",materials.Count);
            materials.Add(type,mat);
        }
    }
    // Packed vertex layout shared with Three.js. Convert winding from CCW to clockwise.
    private ArrayMesh ReadMesh(byte[] raw,string kind){
        var size=raw.Length/20;var xyz=new Vector3[size];var normal=new Vector3[size];var color=new Color[size];
        for(int i=0;i<size;i++){
            int b=i*20,j=(i/3)*3+2-i%3;
            xyz[j]=new(BitConverter.ToSingle(raw,b),BitConverter.ToSingle(raw,b+4),BitConverter.ToSingle(raw,b+8));
            normal[j]=new Vector3(raw[b+12]-128,raw[b+13]-128,raw[b+14]-128).Normalized();
            color[j]=Color.Color8(raw[b+16],raw[b+17],raw[b+18],raw[b+19]);
        }
        var arr=new Godot.Collections.Array();arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex]=xyz;arr[(int)Mesh.ArrayType.Normal]=normal;arr[(int)Mesh.ArrayType.Color]=color;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arr);
        mesh.SurfaceSetMaterial(0,materials[kind]);
        return mesh;
    }
    private void Populate(JsonElement group,ArrayMesh mesh){
        string kind=group.GetProperty("kind").GetString()!, name=group.GetProperty("name").GetString()!;

        var instances=group.GetProperty("instances");
        if(name.StartsWith("fruit")){
            var site=sites[int.Parse(name[5..])];
            site.Fruit=Instances(mesh,instances.GetArrayLength());
            site.Homes=instances.EnumerateArray().Select(p=>new Transform3D(
                new Basis(Vector3.Up,p[4].GetSingle()).Scaled(Vector3.One*p[3].GetSingle()),V(p))).ToArray();
            return;
        }
        if(name.StartsWith("orchard")){
            var site=sites[int.Parse(name[7..])];
            var p=V(instances[0]);
            site.Plant=new MeshInstance3D{Mesh=mesh,Position=p,MaterialOverride=materials["solid"]};
            land.AddChild(site.Plant);
            return;
        }
        if(kind=="tree")foreach(var item in instances.EnumerateArray()){
            var t=V(item);
            if(t.X*t.X+t.Z*t.Z<Square(Boundary(Atan2(t.Z,t.X))))forest.Add(new(t.X,t.Z));
        }
        if(instances.GetArrayLength()==0){
            land.AddChild(new MeshInstance3D{Mesh=mesh,Name=name,CastShadow=kind is "ground" or "mountain"?GeometryInstance3D.ShadowCastingSetting.Off:GeometryInstance3D.ShadowCastingSetting.On});return;
        }
        // Split vegetation into cells so distant grass and off-camera trees can be culled.
        bool small=kind is "grass" or "plant";
        var cells=new Dictionary<Vector2I,List<Transform3D>>();
        foreach(var instance in instances.EnumerateArray()){
            var p=V(instance);int width=small?11:24;
            var cell=new Vector2I((int)Floor(p.X/width),(int)Floor(p.Z/width));
            if(!cells.TryGetValue(cell,out var transforms))cells[cell]=transforms=[];
            transforms.Add(new Transform3D(new Basis(Vector3.Up,instance[4].GetSingle()).Scaled(Vector3.One*instance[3].GetSingle()),p));
        }
        foreach(var batch in cells.Values){
            var geo=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=batch.Count};
            for(int i=0;i<batch.Count;i++)geo.SetInstanceTransform(i,batch[i]);
            land.AddChild(new MultiMeshInstance3D{Multimesh=geo,VisibilityRangeEnd=small?27:kind=="tree"?94:0,CastShadow=small?GeometryInstance3D.ShadowCastingSetting.Off:GeometryInstance3D.ShadowCastingSetting.On});
        }
    }
    private Node3D Part(string name, Node3D parent, Vector3 pos=default){
        var node=new MeshInstance3D{Mesh=foxParts["red."+name],Position=pos};
        parent.AddChild(node);return node;
    }
    private void LoadLand(int id){
        if(land!=null){RemoveChild(land);land.QueueFree();}
        world=id;land=new Node3D();AddChild(land);
        forest.Clear();atlas=null;foxParts.Clear();obstacles.Clear();materials.Clear();
        using var file=FileAccess.Open($"res://Data/land{id}.bin",FileAccess.ModeFlags.Read);
        using var document=JsonDocument.Parse(file.GetBuffer(file.Get32()));
        var data=document.RootElement;
        var info=data.GetProperty("land");
        worldName=info.GetProperty("name").GetString()!;
        hour=info.GetProperty("time").GetString()!;
        track=info.GetProperty("track").GetString()!;
        passages=data.GetProperty("passages").EnumerateArray().Select(V).ToArray();
        places=data.GetProperty("points").EnumerateArray().Select(V).ToArray();
        entries=info.GetProperty("points").EnumerateArray().Select(a=>new[]{a[2].GetString()!,a[3].GetString()!,a[4].GetString()!}).ToArray();
        obstacles.AddRange(data.GetProperty("obstacles").EnumerateArray().Select(V));
        IndexTrunks();
        route=data.GetProperty("route").EnumerateArray().Select(path=>path.EnumerateArray()
            .Select(p=>new Vector2(p[0].GetSingle(),p[1].GetSingle())).ToArray()).ToArray();
        sites=data.GetProperty("sites").EnumerateArray().Select((p,i)=>new Patch(
            new Vector2(p[0].GetSingle(),p[1].GetSingle()),p[2].GetInt32(),i)).ToArray();
        Atmosphere(info);
        ReadFoxes();
        foreach(var group in data.GetProperty("groups").EnumerateArray()){
            var mesh=ReadMesh(file.GetBuffer(group.GetProperty("count").GetInt32()*20),group.GetProperty("kind").GetString()!);
            Populate(group,mesh);
        }
        actor=new Node3D();land.AddChild(actor);coat=Part("body",actor);
        tail=Part("tail",coat,new(0,.757f,.425f));head=Part("head",coat,new(0,1.085f,-.656f));
        glow=new OmniLight3D{LightColor=new Color("ff5d13"),OmniRange=2.3f,Position=new(0,.32f,1.23f)};
        tail.AddChild(glow);embers=Sparks(18,new Color("ff972f"));
        ears[0]=Part("earL",head);ears[1]=Part("earR",head);
        for(int i=0;i<4;i++)feet[i]=Part(i<2?"fore":"hind",coat,new(i%2==0?-.148f:.148f,.674f,i<2?-.386f:.332f));
        for(int i=0;i<4;i++)Rig(feet[i],i<2?1:5);
        Rig(tail,2);Rig(head,3);Rig(coat,4);
        ApplyFox(fox);
    }
}
