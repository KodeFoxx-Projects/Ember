using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private Vector3 CaveWaterSource,CaveDropPoint;
    private int CaveDripCount;
    private sealed class Seep(Vector3 tip,Vector3 pool,float first,float period){
        public readonly Vector3 Tip=tip,Pool=pool;
        public readonly float Flight=Sqrt(2*(tip.Y-pool.Y)/9.81f),Period=period;
        public float Next=first,Last=-10;
    }
    private readonly List<Seep> seepage=[];
    private readonly Vector4[] caveRings=new Vector4[8];
    private int ringSlot;
    private float caveSeconds,nextPawWave;
    private MultiMesh? caveDrops;
    private ShaderMaterial? caveMirror;
    private Shader? caveWaterShader;
    private static readonly StringName CaveRipples="impacts";

    // Both the spill and its receiving pools share this transparent surface.
    // Pool coordinates carry their distance from the bank. UV.x above two
    // marks a sheet of falling water, with UV.y proportional to flight time.
    private const string CaveWaterCode="""
        shader_type spatial;
        render_mode cull_disabled, depth_draw_never, diffuse_burley;
        uniform float clock;
        uniform vec3 hue : source_color;
        uniform vec4 impacts[8];
        varying vec3 place;
        void vertex(){
            if(UV.x>1.5){
                VERTEX.x+=.035*sin(16.*UV.y-9.*clock+3.*UV.x)*sin(3.14159*UV.y);
            }
            place=VERTEX;
        }
        void fragment(){
            vec3 tint=mix(vec3(.43,.88,1.),hue,.33);
            vec2 p=place.xz;
            if(UV.x>1.5){
                float across=UV.x-2.;
                float fall=UV.y*23.-clock*21.;
                float w=across+.014*sin(fall*.41+across*17.);
                float threads=.5+.5*cos(w*86.+sin(31.*w)*3.3+sin(fall*.73));
                float glint=pow(threads,5.)*(.54+.46*sin(fall*1.52+w*33.));
                float foam=smoothstep(.72,1.,UV.y);
                ALBEDO=mix(tint,vec3(.89,.99,1.),foam);
                EMISSION=tint*(.17+.8*glint+.24*foam);
                ALPHA=smoothstep(0.,.11,min(across,1.-across))*(.36+.33*threads+.2*foam);
                ROUGHNESS=.14;
            }else{
                float wave=0.;
                for(int i=0;i<8;i++){
                    float age=clock-impacts[i].z;
                    if(age<0.||age>1.36)continue;
                    float front=length(p-impacts[i].xy)-age*.87;
                    float crest=exp(-92.*front*front)*(.5+.5*cos(62.*front));
                    wave+=impacts[i].w*crest*(1.-smoothstep(.15,1.36,age));
                }
                float fine=sin(9.*p.x+sin(7.*p.y+clock)+clock*.84)*cos(8.*p.y-clock*.73);
                float vein=pow(.5+.5*fine,11.);
                float rim=pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),3.);
                float edge=smoothstep(.79,.98,UV.x);
                ALBEDO=tint*(.16+.38*rim+.26*wave);
                EMISSION=tint*(.055+.064*edge+.86*wave+.19*vein+.21*rim);
                ROUGHNESS=.1+.12*abs(fine);
                ALPHA=(1.-smoothstep(.89,1.,UV.x))*min(.98,.61+.24*rim+.36*wave);
            }
        }
        """;

    private Vector2 CavePoolCenter=>new(TunnelX(10)+.43f*TunnelRadius(10),10);
    private Vector3 WetStone(Vector2 p){
        float tide=world==4?.165f*(1-Ease(.89f,1.51f,p.DistanceTo(CavePoolCenter))):0;
        return XZ(p,CavernFloor(p.X,p.Y)+.027f+tide);
    }
    private void SetupCaveWater(Node3D root){
        ClearCaveWater();
        Array.Fill(caveRings,new Vector4(0,0,-10,0));
        caveWaterShader??=new Shader{Code=CaveWaterCode};
        caveMirror=new ShaderMaterial{Shader=caveWaterShader};
        caveMirror.SetShaderParameter("hue",GemTint);
        var skin=new ImmediateMesh();
        skin.SurfaceBegin(Mesh.PrimitiveType.Triangles,caveMirror);
        using var stone=new Stonework();
        using var mineral=new Stonework();
        void Vertex(Vector3 pos,float u,float v){
            skin.SurfaceSetNormal(u>1.5f?new Vector3(-.72f,0,.69f):Vector3.Up);
            skin.SurfaceSetUV(new(u,v));skin.SurfaceAddVertex(pos);
        }
        void Pool(Vector2 center,float size){
            // Radial subdivisions follow the sloping floor instead of cutting
            // through a bank. A narrow, irregular wet fringe softens the edge.
            Vector3 At(int segment,int ring){
                float a=segment*Tau/32;
                float r=size*(ring/6f)*(1+.081f*Sin(3*a+center.X)+.044f*Cos(7*a));
                return WetStone(center+Vector2.FromAngle(a)*new Vector2(1,.85f)*r);
            }
            for(int j=0;j<32;j++){
                for(int i=0;i<6;i++){
                    float u=i/6f,v=(i+1)/6f;
                    var a=At(j,i);var b=At(j,i+1);var c=At(j+1,i+1);var d=At(j+1,i);
                    Vertex(a,u,0);Vertex(b,v,0);Vertex(c,v,0);
                    if(i==0)continue;
                    Vertex(a,u,0);Vertex(c,v,0);Vertex(d,u,0);
                }
                if(j%5==1){
                    var p=At(j,6);
                    stone.Pillar(p-Vector3.Up*.077f,p+Vector3.Up*(.027f+.025f*Sin(j)),.115f,.061f,StoneTint.Darkened(.35f));
                }
            }
        }
        void Drip(Vector2 p,float first,float interval,int variant){
            var floor=WetStone(p);
            var tip=floor+Vector3.Up*(2.43f+.41f*variant);
            var top=new Vector3(p.X+.17f,Roof(p.Y)+.36f,p.Y-.07f);
            if(world==2){
                var middle=top.Lerp(tip,.56f);
                var blue=new Color("7dc3e0");
                mineral.Pillar(top,middle,.39f,.154f,blue,8);
                mineral.Pillar(middle,tip,.161f,.012f,blue.Lerp(GemTint,.61f),8);
                mineral.Pillar(top+Vector3.Right*.28f,middle+Vector3.Right*.37f-Vector3.Up*.61f,.195f,.009f,blue.Lightened(.31f));
            }else{
                var mid=top.Lerp(tip,.53f)+new Vector3(.26f,0,.16f);
                var color=world<2?new Color("795335"):StoneTint;
                stone.Pillar(top,mid,.29f,.139f,color);
                stone.Pillar(mid,tip,.146f,.023f,color);
            }
            seepage.Add(new(tip,floor,first,interval));
        }
        var main=CavePoolCenter;
        CaveWaterSource=WetStone(main);
        Pool(main,world switch{4=>1.87f,3=>1.55f,2=>1.33f,_=>.91f});
        if(world is 3 or 4){
            // The broad sea-cave spill peels away from an overhang. Two
            // narrower veins in the crystal chamber run off a low geode.
            bool sea=world==4;
            var lip=CaveWaterSource+new Vector3(sea?1.66f:1.04f,sea?3.27f:1.25f,-.53f);
            var ledge=sea?stone:mineral;
            for(int i=-2;i<=2;i++){
                var crest=lip+new Vector3(.42f,-.12f-.085f*Abs(i),i*(sea?.46f:.29f));
                float edge=TunnelX(crest.Z)+TunnelRadius(crest.Z);
                var foot=new Vector3(sea?edge:crest.X+.17f,CavernFloor(crest.X,crest.Z)-.23f,crest.Z);
                ledge.Pillar(foot,crest,sea?1.12f:.52f,sea?.81f:.52f,StoneTint.Lerp(GemTint,sea?.12f:.34f));
                if(!sea)mineral.Pillar(crest,crest+new Vector3(.1f,.49f+.36f*Cos(i*7),.12f*i),.18f,.008f,GemTint);
            }
            int strands=sea?3:2;
            for(int lane=0;lane<strands;lane++){
                float side=lane-(strands-1)*.5f;
                float width=sea?(lane==1?.72f:.51f):.115f;
                var mouth=lip+new Vector3(.31f,0,1)*(side*(sea?.56f:.29f));
                // A dark, wet stone joins each ribbon to its own outlet.
                // The first vertices sit inside the lip rather than above it.
                ledge.Pillar(mouth+new Vector3(.54f,-.41f,-.16f),mouth+new Vector3(.11f,.014f,-.04f),
                    sea?.53f:.26f,width*.63f,StoneTint.Darkened(.32f),9);
                void Fall(int i,int j){
                    float t=i/16f,u=j/5f;
                    float spread=(u-.5f)*width*(1-.28f*t+.26f*t*t);
                    var p=lip.Lerp(CaveWaterSource,t);
                    p.Y=lip.Y-(lip.Y-CaveWaterSource.Y+.15f)*t*t;
                    p+=new Vector3(.31f,0,1)*(side*(sea?.56f:.29f)+spread);
                    Vertex(p,2+u,t);
                }
                for(int i=0;i<16;i++)for(int j=0;j<5;j++){
                    Fall(i,j);Fall(i+1,j);Fall(i+1,j+1);
                    Fall(i,j);Fall(i+1,j+1);Fall(i,j+1);
                }
            }
            root.AddChild(new OmniLight3D{LightColor=GemTint,OmniRange=4.2f,LightEnergy=1.05f,
                Position=CaveWaterSource+Vector3.Up*1.36f});
        }else{
            Drip(main,1.31f,world==0?5.83f:world==1?3.91f:2.28f,0);
            if(world==2)Drip(main+new Vector2(.48f,-.25f),2.16f,3.55f,2);
        }
        if(world!=0){
            for(int i=0;i<2;i++){
                float z=i==0?-.63f:-12.64f;
                var bank=new Vector2(TunnelX(z)+(i==0?-1:1)*TunnelRadius(z)*.48f,z);
                Pool(bank,world==2?1.22f:.87f);
                Drip(bank,i==0?1.76f:3.37f,3.91f+i*.67f,1+i);
            }
        }
        skin.SurfaceEnd();
        root.AddChild(new MeshInstance3D{Mesh=skin,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        stone.Build(root);mineral.Build(root,true);
        var pearl=new Color("acf2ff").Lerp(GemTint,.29f);
        var material=new StandardMaterial3D{AlbedoColor=pearl,EmissionEnabled=true,Emission=pearl,
            EmissionEnergyMultiplier=1.56f,Roughness=.08f};
        caveDrops=new MultiMesh{Mesh=new SphereMesh{Radius=1,Height=2,RadialSegments=8,Rings=4,Material=material},
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=72,VisibleInstanceCount=0};
        root.AddChild(new MultiMeshInstance3D{Multimesh=caveDrops,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        if(world==4)SetupTideFish(root);
        CaveWaterStep(0);
    }

    private void CaveRing(Vector3 p,float strength){
        caveRings[ringSlot]=new Vector4(p.X,p.Z,caveSeconds,strength);
        ringSlot=(ringSlot+1)%caveRings.Length;
    }
    private void CaveWaterStep(float dt){
        if(caveMirror==null||caveDrops==null||dt==0&&caveSeconds>0)return;
        caveSeconds+=dt;
        int n=0;
        void Bead(Vector3 p,float radius,float stretch){
            if(radius<.001f)return;
            caveDrops.SetInstanceTransform(n++,new(Basis.FromScale(new Vector3(1,stretch,1)*radius),p));
        }
        if(dt>0&&tideSchool.Length>0)TideFishStep(dt);
        foreach(var drip in seepage){
            if(caveSeconds>=drip.Next){
                drip.Last=drip.Next;
                drip.Next+=drip.Period*(1+.14f*Sin(drip.Last*4.31f));
                CaveRing(drip.Pool,1);
                CaveDropPoint=drip.Pool;CaveDripCount++;
            }
            float left=drip.Next-caveSeconds;
            float t=1-Math.Clamp(left/drip.Flight,0,1);
            float growth=1-Ease(drip.Flight,drip.Flight+.76f,left);
            float radius=.051f*growth;
            var p=(drip.Tip-Vector3.Up*(radius*.87f)).Lerp(drip.Pool,t*t);
            Bead(p,radius,1+.63f*growth+.87f*t);
            if(t is >.035f and <.94f)
                Bead(p+Vector3.Up*(.11f+.27f*t*t),.024f*Sin(PI*t),1.25f);
            float age=(caveSeconds-drip.Last)/.36f;
            if(age<1)for(int j=0;j<5;j++){
                var q=drip.Pool+XZ(Vector2.FromAngle(j*2.4f)*(.31f*age),(.49f+.09f*j)*age*(1-age));
                Bead(q,.035f*(1-age),1.31f);
            }
        }
        if(world is 3 or 4){
            bool sea=world==4;
            int count=sea?20+12*DetailLevel:9+4*DetailLevel;
            for(int i=0;i<count;i++){
                float age=Mathf.PosMod(caveSeconds*(1.59f+.15f*(i%6))+i*.618f,1);
                var delta=Vector2.FromAngle(2.4f*i)*(age*(sea?.66f:.33f));
                delta.Y+=(sea?.68f:.2f)*Sin(i*13.8f);
                var p=CaveWaterSource+XZ(delta,(sea?1.46f:.61f)*age*(1-age));
                Bead(p,(sea?.034f:.023f)*Sin(PI*age),1.6f);
            }
            float period=sea?.43f:.82f;
            if(dt>0&&caveSeconds%period<dt)CaveRing(CaveWaterSource,sea?.57f:.37f);
        }
        if(dt>0&&speed>.46f&&lift<=0&&caveSeconds>=nextPawWave){
            bool wet=actor.Position.DistanceSquaredTo(CaveWaterSource)<(world>=3?1.5f:.54f);
            foreach(var drip in seepage)wet|=actor.Position.DistanceSquaredTo(drip.Pool)<.52f;
            if(wet){CaveRing(actor.Position,.68f);nextPawWave=caveSeconds+.36f;}
        }
        caveDrops.VisibleInstanceCount=n;
        caveMirror.SetShaderParameter(ClockParam,caveSeconds);
        caveMirror.SetShaderParameter(CaveRipples,caveRings);
    }
    private void ClearCaveWater(){
        // All meshes belong to the chamber root and are released with it.
        caveMirror=null;caveDrops=null;seepage.Clear();tideSchool=[];
        caveSeconds=nextPawWave=0;ringSlot=CaveDripCount=0;
        CaveDropPoint=CaveWaterSource=Vector3.Zero;
    }
}
