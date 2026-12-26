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
    // Keep the distant windows in one opaque emissive draw per skyline
    // group. Fog still softens them. No per-window point lights or shadows.
    private ShaderMaterial? cityWindows;
    private readonly List<OmniLight3D> cityLanterns=[];
    private ShaderMaterial CityWindows=>cityWindows??=new ShaderMaterial{Shader=new Shader{Code="""
        shader_type spatial;
        render_mode unshaded, cull_disabled;
        uniform float darkness;
        varying vec3 window_color;
        void vertex(){window_color = pow(COLOR.rgb, vec3(2.2));}
        void fragment(){ALBEDO = window_color * mix(1.16, 2.36, darkness);}
        """}};
    private readonly Dictionary<string,Shader> shaderCache = [];
    private readonly ImageTexture?[] mapCache=new ImageTexture?[RegionCount+1];
    private ShaderMaterial matPlant=null!,matGrass=null!,matTree=null!,matGround=null!,matFox=null!;
    private ShaderMaterial? fireTailMat;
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
    // See terrainStrokes() in tools/valley.mjs. A negative level cuts a river
    // or lake bed. Positive strokes raise hills, islands and dry crossings.
    private readonly struct Stroke(JsonElement data){
        public readonly float X=data[0].GetSingle(),Z=data[1].GetSingle();
        public readonly float EndX=data[2].GetSingle(),EndZ=data[3].GetSingle();
        public readonly float Radius=data[4].GetSingle(),Slope=data[5].GetSingle(),Level=data[6].GetSingle();
    }
    private Stroke[] relief=[];
    private Vector2[] waterTiles=[];
    private float Sculpt(float y,float x,float z){
        float ripple=.31f*Sin(x*.53f+z*.27f)+.14f*Sin(z*.49f);
        foreach(ref readonly var s in relief.AsSpan()){
            float pad=s.Radius+1+Max(0,(s.Level<0?y:-y)/s.Slope);
            if(x<Min(s.X,s.EndX)-pad||x>Max(s.X,s.EndX)+pad||
               z<Min(s.Z,s.EndZ)-pad||z>Max(s.Z,s.EndZ)+pad)continue;
            float u=x-s.X,v=z-s.Z,a=s.EndX-s.X,b=s.EndZ-s.Z;
            float t=Math.Clamp((u*a+v*b)/Max(1,a*a+b*b),0,1);
            float d=Sqrt(Square(u-a*t)+Square(v-b*t));
            float bank=(d-s.Radius+ripple)*s.Slope;
            y=s.Level<0?Min(y,Max(bank,s.Level)):Max(y,Min(-bank,s.Level));
        }
        var door=secrets[5];
        float blend=Math.Clamp((11-Sqrt(Square(x-door.X)+Square(z-door.Z)))/5,0,1);
        return y+(3.8f-y)*blend*blend*(3-2*blend);
    }
    internal bool OnIce(float x,float z)=>world==2&&!Underground&&Square(x-70)+Square(z+54)<=144;
    internal float Height(float x,float z){
        if(Underground)return CavernFloor(x,z);
        float u=x,r=Sqrt(x*x+z*z);
        float border=r<70?0:Max(0,r-Boundary(Atan2(z,x))+1);
        int k=world;
        if(k>=3){x=-x;k-=3;}
        float lake=Sqrt(Square((x-9+5*k)/(14-1.6f*k))+Square((z+11)/(12+1.4f*k)));
        float island=3.6f*Exp(-Square((x-9+5*k)/4)-Square((z+13)/3.2f));
        float roll=.66f*Sin(x*.145f+k)*Cos(z*.147f)+.5f*Sin(z*.224f+k)+.29f*Sin(x*.29f+z*.12f)+.12f*Sin(z*.55f-x*.43f);
        float y=1.65f+roll+1.2f*Exp(-Square((z-14)/8)) - 4.1f/(1+Exp((lake-1)*7))+island
            +Math.Clamp(r-28,0,30)*(.078f+.065f*Sin(Atan2(z,x)*8+k))+.66f*Math.Clamp((r-50)/19,0,1);
        if(outerPool is Vector2 pool&&Abs(u-pool.X)<36&&Abs(z-pool.Y)<28){
            float q=Square((u-pool.X+1.6f*Sin((z-pool.Y)*.32f))/13)+Square((z-pool.Y)/9);
            y=Min(y,-1.45f+1.92f*q+.22f*roll);
        }
        y=Sculpt(y,u,z);
        if(world==2&&Abs(u-70)<14&&Abs(z+54)<14){
            float t=Math.Clamp((Sqrt(Square(u-70)+Square(z+54))-12)/2,0,1);
            y=.46f+(y-.46f)*t*t*(3-2*t);
        }
        return y+Min(13,border*border*.265f);
    }
    private Shader CachedShader(string name){
        if(!shaderCache.TryGetValue(name,out var shader)){
            shader=new Shader{Code=FileAccess.GetFileAsString($"res://Shaders/{name}.gdshader")};
            shaderCache[name]=shader;
        }
        return shader;
    }
    private Shader LandShaderVariant(string variant,Func<string,string> transform){
        string key="land:"+variant;
        if(!shaderCache.TryGetValue(key,out var shader)){
            shader=new Shader{Code=transform(CachedShader("land").Code)};
            shaderCache[key]=shader;
        }
        return shader;
    }
    private static string StripCutout(string code){
        const string start="// CUTOUT_START",end="// CUTOUT_END";
        int a=code.IndexOf(start,StringComparison.Ordinal);
        int b=code.IndexOf(end,StringComparison.Ordinal);
        return a>=0&&b>a?code[..a]+code[(b+end.Length)..]:code;
    }
    private ShaderMaterial ShaderFor(string name){
        var mat = new ShaderMaterial{Shader=CachedShader(name)};
        mat.SetShaderParameter(DiskParam,sun);
        mat.SetShaderParameter(NightParam,world==2);
        return mat;
    }
    private void Atmosphere(JsonElement info){
        bool night=world==2;
        firstSun=sun=V(info.GetProperty("sun")).Normalized();
        skyMaterial=ShaderFor("sky");
        skyMaterial.SetShaderParameter("city",City);
        var tones=info.GetProperty("sky");
        firstFog=Hex(info.GetProperty("fog"));
        firstLight=Hex(tones[2]);
        skyMaterial.SetShaderParameter("zenith",Hex(tones[0]));
        skyMaterial.SetShaderParameter("horizon",Hex(tones[1]));
        atmosphere=new Env{
            BackgroundMode=Env.BGMode.Sky,
            Sky=new Sky{SkyMaterial=skyMaterial,RadianceSize=Sky.RadianceSizeEnum.Size32,ProcessMode=Sky.ProcessModeEnum.Incremental},
            // The lake traces its own reflections. No IBL convolution for the moving sky.
            AmbientLightSource=Env.AmbientSource.Color,ReflectedLightSource=Env.ReflectionSource.Disabled,
            AmbientLightColor=new Color(night?"91b5fe":"b2cced"),AmbientLightEnergy=night?.43f:.54f,
            TonemapMode=Env.ToneMapper.Aces,TonemapExposure=1.09f,TonemapWhite=5,
            FogEnabled=true,FogLightColor=firstFog,FogLightEnergy=night?.29f:.95f,
            FogSkyAffect=0,FogMode=Env.FogModeEnum.Depth,FogDepthBegin=City?125:6,FogDepthEnd=City?425:world==1?108:168,FogDepthCurve=.78f,FogDensity=.91f,FogSunScatter=.065f,
            VolumetricFogLength=48,VolumetricFogDensity=.0021f,VolumetricFogSkyAffect=.12f,
            VolumetricFogAlbedo=new Color("ffeddb"),VolumetricFogAnisotropy=.61f,VolumetricFogAmbientInject=.18f,
            VolumetricFogTemporalReprojectionEnabled=true,VolumetricFogTemporalReprojectionAmount=.74f,
            GlowEnabled=true,GlowIntensity=.48f,GlowBloom=.028f,GlowHdrThreshold=1.15f,
            SsaoEnabled=true,SsaoRadius=1.12f,SsaoPower=1.55f,SsaoIntensity=2.3f,
            SsilEnabled=false,SsilRadius=3.2f,SsilIntensity=.42f,SsilSharpness=.9f,
        };
        land.AddChild(new WorldEnvironment{Environment=atmosphere});
        keyLight = new DirectionalLight3D{LightColor=firstLight,LightEnergy=night?.77f:2.03f,
            SkyMode=DirectionalLight3D.SkyModeEnum.LightOnly,
            ShadowEnabled=true,DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel2Splits,DirectionalShadowMaxDistance=34,ShadowNormalBias=1.36f,ShadowBias=.056f,LightAngularDistance=.72f};
        land.AddChild(keyLight);
        keyLight.LookAtFromPosition(new Vector3(sun.X,Max(.46f,sun.Y),sun.Z)*56,Vector3.Zero);
        lake=ShaderFor("lake");
        lake.SetShaderParameter("water",Color.FromHtml("#"+info.GetProperty("water").GetInt32().ToString("x6")));
        lake.SetShaderParameter(LightTintParam,firstLight);
        var waterPlane=new PlaneMesh{Size=new Vector2(32,32)};
        foreach(var p in waterTiles)
            land.AddChild(new MeshInstance3D{Mesh=waterPlane,Position=XZ(p),MaterialOverride=lake,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        // Separate opaque (Early-Z/HSR) from cutout (grass/plant/tree) and instanced fox shaders.
        // Reuse the seven materials across worlds so cached fox meshes and GPU pipelines stay hot.
        if(materials.Count==0){
            var foxShader=LandShaderVariant("fox",StripCutout);
            var opaqueShader=LandShaderVariant("opaque",code=>StripCutout(code).Replace("instance uniform","const"));
            var cutoutShader=LandShaderVariant("cutout",code=>code.Replace("instance uniform","const"));
            int index=0;
            foreach(var type in new[]{"solid","grass","plant","tree","ground","fox","mountain"}){
                var shader=type=="fox"?foxShader:type is "grass" or "plant" or "tree"?cutoutShader:opaqueShader;
                var mat=new ShaderMaterial{Shader=shader};
                mat.SetShaderParameter("kind",index++);
                materials.Add(type,mat);
            }
            matPlant=materials["plant"];matGrass=materials["grass"];matTree=materials["tree"];
            matGround=materials["ground"];matFox=materials["fox"];
        }
        foreach(var mat in materials.Values){
            mat.SetShaderParameter(DiskParam,sun);
            mat.SetShaderParameter(NightParam,night);
            mat.SetShaderParameter(RestFocus,Vector4.Zero);
        }
        if(fireTailMat!=null){
            fireTailMat.SetShaderParameter(DiskParam,sun);
            fireTailMat.SetShaderParameter(NightParam,night);
        }
    }
    // Packed vertex layout shared with Three.js. Convert winding from CCW to clockwise.
    private static byte[] ReadVertices(FileAccess file,JsonElement group){
        int length=group.GetProperty("count").GetInt32()*20;
        var data=group.TryGetProperty("compressedBytes",out var size)
            ?file.GetBuffer(size.GetInt32()).Decompress(length,FileAccess.CompressionMode.Deflate)
            :file.GetBuffer(length);
        if(data.Length!=length)throw new InvalidOperationException("Bad vertex buffer");
        return data;
    }
    private static int[]? ReadIndices(FileAccess file,JsonElement group,ref int[]? grid){
        if(!group.TryGetProperty("indexCount",out var field))return null;
        if(group.TryGetProperty("sharedGrid",out _))return grid??throw new InvalidOperationException("Missing terrain indices");
        int length=field.GetInt32(),count=group.GetProperty("count").GetInt32();
        var bytes=file.GetBuffer(length*2);
        if(bytes.Length!=length*2||length%3!=0)throw new InvalidOperationException("Truncated index buffer");
        var indices=new int[length];
        for(int i=0;i<length;i++){
            int index=BitConverter.ToUInt16(bytes,i*2);
            if(index>=count)throw new InvalidOperationException("Mesh index out of bounds");
            indices[(i/3)*3+2-i%3]=index;
        }
        if(group.GetProperty("kind").GetString()=="ground")grid=indices;
        return indices;
    }
    private readonly record struct Surface(Vector3[] Points,Vector3[] Normals,Color[] Colors);
    private static Surface Unpack(byte[] raw,bool indexed){
        var size=raw.Length/20;var xyz=new Vector3[size];var normal=new Vector3[size];var color=new Color[size];
        for(int i=0;i<size;i++){
            int b=i*20,j=indexed?i:(i/3)*3+2-i%3;
            xyz[j]=new(BitConverter.ToSingle(raw,b),BitConverter.ToSingle(raw,b+4),BitConverter.ToSingle(raw,b+8));
            normal[j]=new Vector3(raw[b+12]-128,raw[b+13]-128,raw[b+14]-128).Normalized();
            color[j]=Color.Color8(raw[b+16],raw[b+17],raw[b+18],raw[b+19]);
        }
        return new(xyz,normal,color);
    }
    private ArrayMesh ReadMesh(byte[] raw,string kind,int[]? indices=null)=>BuildMesh(Unpack(raw,indices!=null),kind,indices);
    private ArrayMesh BuildMesh(Surface surface,string kind,int[]? indices){
        using var arr=new Godot.Collections.Array();arr.Resize((int)Mesh.ArrayType.Max);
        if(indices!=null)arr[(int)Mesh.ArrayType.Index]=indices;
        arr[(int)Mesh.ArrayType.Vertex]=surface.Points;arr[(int)Mesh.ArrayType.Normal]=surface.Normals;arr[(int)Mesh.ArrayType.Color]=surface.Colors;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arr);
        mesh.SurfaceSetMaterial(0,kind=="citylight"?CityWindows:materials[kind=="citysky"?"solid":kind]);
        return mesh;
    }
    // Keep at most the current scenery and two recent destinations. Only
    // immutable geometry is detached. Each visit still owns its fruit,
    // characters, weather, water, camera, lights and collision grid.
    private sealed class Scenery(int index){
        public readonly int Index=index;
        public readonly Node3D Root=new();
        public readonly List<(int group,ArrayMesh mesh)> Crops=[];
        public Vector2[] Trees=[];
    }
    private readonly List<Scenery> landscapes=[];
    private const int LandscapeLimit=3;
    public override void _ExitTree(){
        // The active landscape is owned by land. Detached nodes need an owner
        // to release them even if the player exits through the window manager.
        foreach(var entry in landscapes)
            if(entry.Root.GetParent()==null)entry.Root.Free();
        landscapes.Clear();
    }
    private void PlaceCrop(JsonElement group,ArrayMesh mesh,string name){
        var instances=group.GetProperty("instances");
        if(name.StartsWith("fruit")){
            var site=sites[int.Parse(name[5..])];
            site.Fruit=Instances(mesh,instances.GetArrayLength());
            site.Homes=instances.EnumerateArray().Select(p=>new Transform3D(
                new Basis(Vector3.Up,p[4].GetSingle()).Scaled(Vector3.One*p[3].GetSingle()),V(p))).ToArray();
        }else{
            var site=sites[int.Parse(name[7..])];
            var p=V(instances[0]);
            site.Plant=new MeshInstance3D{Mesh=mesh,Position=p,MaterialOverride=materials["solid"]};
            land.AddChild(site.Plant);
        }
    }
    private void Populate(Node3D root,JsonElement group,ArrayMesh mesh,ArrayMesh? far,byte[] raw){
        string kind=group.GetProperty("kind").GetString()!, name=group.GetProperty("name").GetString()!;
        var instances=group.GetProperty("instances");
        if(raw.Length==0&&instances.GetArrayLength()==0){
            root.AddChild(new MeshInstance3D{Mesh=mesh,Name=name,CastShadow=kind is "ground" or "mountain" or "citysky" or "citylight"?GeometryInstance3D.ShadowCastingSetting.Off:GeometryInstance3D.ShadowCastingSetting.On});return;
        }
        // Split vegetation into cells so distant grass and off-camera trees can be culled.
        bool small=kind is "grass" or "plant";
        int width=small?15:far!=null?18:24;
        var cells=new Dictionary<Vector2I,List<Transform3D>>();
        void Place(Vector3 p,float scale,float angle){
            if(kind=="tree"&&p.X*p.X+p.Z*p.Z<Square(Boundary(Atan2(p.Z,p.X))))forest.Add(new(p.X,p.Z));
            var cell=new Vector2I((int)Floor(p.X/width),(int)Floor(p.Z/width));
            if(!cells.TryGetValue(cell,out var transforms))cells[cell]=transforms=[];
            transforms.Add(new Transform3D(new Basis(Vector3.Up,angle).Scaled(Vector3.One*scale),p));
        }
        if(raw.Length>0){
            for(int i=0;i<raw.Length;i+=20)
                Place(new(BitConverter.ToSingle(raw,i),BitConverter.ToSingle(raw,i+4),BitConverter.ToSingle(raw,i+8)),
                    BitConverter.ToSingle(raw,i+12),BitConverter.ToSingle(raw,i+16));
        }else foreach(var instance in instances.EnumerateArray())Place(V(instance),instance[3].GetSingle(),instance[4].GetSingle());
        foreach(var batch in cells.Values){
            var geo=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=batch.Count};
            // One interop call for a patch of grass instead of hundreds.
            if(batch.Count>=16){
                var buffer=new float[batch.Count*12];
                int k=0;
                foreach(var transform in batch){
                    var b=transform.Basis;var p=transform.Origin;
                    buffer[k++]=b.X.X;buffer[k++]=b.Y.X;buffer[k++]=b.Z.X;buffer[k++]=p.X;
                    buffer[k++]=b.X.Y;buffer[k++]=b.Y.Y;buffer[k++]=b.Z.Y;buffer[k++]=p.Y;
                    buffer[k++]=b.X.Z;buffer[k++]=b.Y.Z;buffer[k++]=b.Z.Z;buffer[k++]=p.Z;
                }
                geo.Buffer=buffer;
            }else for(int i=0;i<batch.Count;i++)geo.SetInstanceTransform(i,batch[i]);
            bool skyline=kind is "citysky" or "citylight";
            var near=new MultiMeshInstance3D{Multimesh=geo,VisibilityRangeEnd=skyline?510:small?30:kind=="tree"?94:68,CastShadow=small||skyline?GeometryInstance3D.ShadowCastingSetting.Off:GeometryInstance3D.ShadowCastingSetting.On};
            root.AddChild(near);
            if(far!=null){
                var distant=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=far,InstanceCount=batch.Count};
                for(int i=0;i<batch.Count;i++)distant.SetInstanceTransform(i,batch[i]);
                // Match both range origins even when the coarse silhouette is smaller.
                var bounds=geo.GetAabb().Merge(distant.GetAabb());
                near.CustomAabb=bounds;near.VisibilityRangeEnd=36;
                root.AddChild(new MultiMeshInstance3D{Multimesh=distant,CustomAabb=bounds,VisibilityRangeBegin=36,
                    VisibilityRangeEnd=94,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            }
        }
    }
    private Node3D Part(string name, Node3D parent, Vector3 pos=default){
        var node=new MeshInstance3D{Mesh=foxParts["red."+name],Position=pos};
        parent.AddChild(node);return node;
    }
    private void LoadLand(int id){
        if(landscapes.Count>0)land.RemoveChild(landscapes[^1].Root);
        if(land!=null){RemoveChild(land);land.QueueFree();}
        world=id;land=new Node3D();AddChild(land);
        forest.Clear();atlas=null;obstacles.Clear();
        using var file=FileAccess.Open(City?"res://Data/land-city.bin":$"res://Data/land{id}.bin",FileAccess.ModeFlags.Read);
        using var document=JsonDocument.Parse(file.GetBuffer(file.Get32()));
        var data=document.RootElement;
        var info=data.GetProperty("land");
        worldName=City?"Stadsrand":info.GetProperty("name").GetString()!;
        hour=info.GetProperty("time").GetString()!;
        track=info.GetProperty("track").GetString()!;
        passages=data.GetProperty("passages").EnumerateArray().Select(V).ToArray();
        secrets=data.GetProperty("secrets").EnumerateArray().Select(V).ToArray();
        PlanResidents(data.GetProperty("residents"));
        relief=data.GetProperty("relief").EnumerateArray().Select(p=>new Stroke(p)).ToArray();
        waterTiles=data.GetProperty("waterTiles").EnumerateArray().Select(p=>new Vector2(p[0].GetSingle(),p[1].GetSingle())).ToArray();
        var pool=data.GetProperty("pool");
        outerPool=pool.ValueKind==JsonValueKind.Array?new Vector2(pool[0].GetSingle(),pool[1].GetSingle()):null;
        places=data.GetProperty("points").EnumerateArray().Select(V).ToArray();
        entries=info.GetProperty("points").EnumerateArray().Select(a=>new[]{a[2].GetString()!,a[3].GetString()!,a[4].GetString()!}).ToArray();
        obstacles.AddRange(data.GetProperty("obstacles").EnumerateArray().Select(V));
        IndexTrunks();
        route=data.GetProperty("route").EnumerateArray().Select(path=>path.EnumerateArray()
            .Select(p=>new Vector2(p[0].GetSingle(),p[1].GetSingle())).ToArray()).ToArray();
        var crops=data.GetProperty("crops");
        var cropLabels=data.GetProperty("cropLabels");
        sites=data.GetProperty("sites").EnumerateArray().Select((p,i)=>new Patch(
            new Vector2(p[0].GetSingle(),p[1].GetSingle()),p[2].GetInt32(),i,crops[i].GetString()!,cropLabels[i].GetString()!)).ToArray();
        Atmosphere(info);
        cityLanterns.Clear();
        if(City){
            // Only the nearby park lamps cast light. Buildings, the wheel
            // and the strings of bulbs stay in the shared emissive pass.
            foreach(var anchor in data.GetProperty("lanterns").EnumerateArray()){
                var lamp=new OmniLight3D{Position=V(anchor),LightColor=new Color("ffac60"),
                    ShadowEnabled=false,OmniRange=6.9f,OmniAttenuation=1.28f,
                    LightVolumetricFogEnergy=.68f,DistanceFadeEnabled=true,
                    DistanceFadeBegin=24,DistanceFadeLength=12};
                cityLanterns.Add(lamp);
                land.AddChild(lamp);
            }
        }
        if(foxParts.Count==0)ReadFoxes();
        AttachScenery(file,data.GetProperty("groups"),City?RegionCount:id);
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
    // Read the file sequentially on the main thread. Only managed byte
    // buffers and value types enter the parallel decompression step.
    private sealed class PackedSurface{
        private readonly int size;
        private readonly bool compressed;
        private readonly byte[] source;
        public readonly int[]? Indices;
        public readonly byte[]? Far;
        public readonly byte[] Instances;
        public Surface Decoded;
        public PackedSurface(FileAccess file,JsonElement group,ref int[]? grid){
            size=group.GetProperty("count").GetInt32()*20;
            compressed=group.TryGetProperty("compressedBytes",out var bytes);
            source=file.GetBuffer(compressed?bytes.GetInt32():size);
            Indices=ReadIndices(file,group,ref grid);
            Far=group.TryGetProperty("farCount",out var far)?file.GetBuffer(far.GetInt32()*20):null;
            Instances=group.TryGetProperty("instanceCount",out var n)?file.GetBuffer(n.GetInt32()*20):[];
        }
        public void Decode(){
            var raw=source;
            if(compressed){
                raw=new byte[size];
                using var input=new System.IO.MemoryStream(source,false);
                using var stream=new System.IO.Compression.ZLibStream(input,System.IO.Compression.CompressionMode.Decompress);
                stream.ReadExactly(raw);
                if(stream.ReadByte()!=-1)throw new InvalidOperationException("Bad vertex buffer");
            }
            if(raw.Length!=size)throw new InvalidOperationException("Truncated vertex buffer");
            Decoded=Unpack(raw,Indices!=null);
        }
    }
    private void AttachScenery(FileAccess file,JsonElement groups,int index){
        var scenery=landscapes.Find(item=>item.Index==index);
        if(scenery!=null){
            landscapes.Remove(scenery);
            forest.AddRange(scenery.Trees);
        }else{
            if(landscapes.Count==LandscapeLimit){
                landscapes[0].Root.Free();
                landscapes.RemoveAt(0);
            }
            scenery=new Scenery(index);
            int[]? grid=null;
            var packed=new PackedSurface[groups.GetArrayLength()];
            for(int i=0;i<packed.Length;i++)packed[i]=new(file,groups[i],ref grid);
            if(file.GetPosition()!=file.GetLength())throw new InvalidOperationException("Unexpected terrain payload");
            System.Threading.Tasks.Parallel.For(0,packed.Length,i=>packed[i].Decode());
            for(int i=0;i<packed.Length;i++){
                var group=groups[i];
                string kind=group.GetProperty("kind").GetString()!;
                string name=group.GetProperty("name").GetString()!;
                var item=packed[i];
                var mesh=BuildMesh(item.Decoded,kind,item.Indices);
                var far=item.Far!=null?ReadMesh(item.Far,kind):null;
                if(name.StartsWith("fruit")||name.StartsWith("orchard"))scenery.Crops.Add((i,mesh));
                else Populate(scenery.Root,group,mesh,far,item.Instances);
            }
            scenery.Trees=forest.ToArray();
        }
        landscapes.Add(scenery);
        land.AddChild(scenery.Root);
        foreach(var (i,mesh) in scenery.Crops){
            var group=groups[i];
            PlaceCrop(group,mesh,group.GetProperty("name").GetString()!);
        }
    }
}
