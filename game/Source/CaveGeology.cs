using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One imported mesh and one set of PBR textures shared across all visits.
    // The portable packs run from a source directory without an editor import.
    private Mesh? outcrop;
    private ShaderMaterial? caveStone;
    private ShaderMaterial CaveRock(){
        if(caveStone==null){
            caveStone=new ShaderMaterial{Shader=CachedShader("strata")};
            foreach(string set in new[]{"ground","face"})
                foreach(string map in new[]{"diff","nor_gl","arm"}){
                    using var image=Image.LoadFromFile($"res://Data/Geology/textures/rock_{set}_{map}_1k.jpg");
                    if(image.GenerateMipmaps()!=Error.Ok)throw new InvalidOperationException($"Rock texture {set}/{map}");
                    caveStone.SetShaderParameter(set+"_"+map,ImageTexture.CreateFromImage(image));
                }
        }
        caveStone.SetShaderParameter("region",Foundry?5:world);
        caveStone.SetShaderParameter("fine",DetailLevel>0);
        return caveStone;
    }
    private Mesh LoadOutcrop(){
        if(outcrop!=null)return outcrop;
        using var reader=new GltfDocument();
        using var state=new GltfState();
        const string file="res://Data/Geology/rock_face_01_1k.gltf";
        var status=reader.AppendFromFile(ProjectSettings.GlobalizePath(file),state);
        if(status!=Error.Ok)throw new InvalidOperationException($"Rock Face 01: {status}");
        var scene=reader.GenerateScene(state);
        try{
            var node=scene as MeshInstance3D??scene.FindChild("*",true,false) as MeshInstance3D;
            outcrop=node?.Mesh??throw new InvalidOperationException("Missing rock face mesh");
            return outcrop;
        }finally{scene.Free();}
    }

    private void RockWalls(Node3D root){
        var mesh=LoadOutcrop();
        var material=(BaseMaterial3D)mesh.SurfaceGetMaterial(0).Duplicate();
        material.AlbedoColor=new Color(world switch{0=>"ffcfa9",1=>"c7c594",2=>"8cdfff",3=>"ceb4ff",_=>"97ccc9"});
        material.EmissionEnabled=true;
        material.EmissionTexture=material.AlbedoTexture;
        material.Emission=material.AlbedoColor;
        material.EmissionEnergyMultiplier=world==2?.044f:.014f;
        int pairs=DetailLevel==0?4:DetailLevel==1?7:10;
        var walls=new MultiMesh{Mesh=mesh,TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=pairs*2};
        for(int i=0;i<2*pairs;i++){
            int side=i%2==0?1:-1;
            float z=-21+42*(i/2)/(pairs-1f)+.53f*side;
            float bank=TunnelX(z)+side*TunnelRadius(z);
            float slope=TunnelX(z+.5f)-TunnelX(z-.5f)+side*(TunnelRadius(z+.5f)-TunnelRadius(z-.5f));
            var face=new Vector3(-side,0,side*slope).Normalized();
            float sx=1.09f+.23f*Sin(i*27),sy=(Roof(z)-1.15f)*(.23f+.047f*Cos(i*3.1f));
            var basis=new Basis(Vector3.Up.Cross(face)*sx,Vector3.Up*sy,face*.43f);
            var foot=new Vector3(bank,CavernFloor(bank,z)-.21f,z)+face*.81f;
            walls.SetInstanceTransform(i,new(basis,foot));
        }
        root.AddChild(new MultiMeshInstance3D{Multimesh=walls,MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    // Ribbed flowstone: a broad apron, narrow flutes and an asymmetric nose.
    private static void Flute(Stonework rock,Vector3 baseAt,Vector3 tip,float r,Color color,int seed){
        var direction=tip-baseAt;
        const int steps=8,sides=12;
        Vector3 Point(int i,int j){
            float t=i/(float)steps,a=Tau*j/sides;
            float width=r*(.022f+.97f*Pow(1-t,1.42f)+.13f*Sin(t*PI));
            width*=1+.16f*Sin(a*5+seed+t)+.1f*Cos(a*3+seed)+.044f*Sin(i*9+seed);
            return baseAt+t*direction+new Vector3(Cos(a),0,Sin(a))*width;
        }
        Span<Vector3> ring=stackalloc Vector3[(steps+1)*sides];
        for(int i=0;i<=steps;i++)
            for(int j=0;j<sides;j++)ring[i*sides+j]=Point(i,j);
        for(int j=0;j<sides;j++){
            float a=Tau*(j+.5f)/sides;
            Vector3 n=new(Cos(a),0,Sin(a));
            for(int i=0;i<steps;i++){
                int m=i*sides+j,next=i*sides+(j+1)%sides;
                var a0=ring[m];var b=ring[next];var c=ring[m+sides];var d=ring[next+sides];
                var tone=color.Lightened(.11f+.075f*Sin(i*7+seed)+i*.014f);
                rock.Face(a0,b,c,tone,n);rock.Face(b,d,c,tone,n);
            }
        }
    }

    // A six-sided prism with an angled termination and a second bevel.
    private static void Quartz(Stonework gems,Vector3 foot,Vector3 top,float radius,Color tint,float phase){
        Vector3 axis=(top-foot).Normalized();
        var u=axis.Cross(Abs(axis.Y)>.9f?Vector3.Right:Vector3.Up).Normalized();
        var v=axis.Cross(u);
        Vector3 Ray(int j)=>u*Cos(Tau*j/6+phase)+v*Sin(Tau*j/6+phase);
        Vector3 Corner(int j,float r,float t)=>foot.Lerp(top,t)+Ray(j)*(radius*r);
        for(int j=0;j<6;j++){
            var n=Ray(j)+Ray(j+1);
            var a=Corner(j,.76f,0);var b=Corner(j+1,.76f,0);
            var c=Corner(j,1,.67f+.052f*Sin(j*Tau/6+phase));var d=Corner(j+1,1,.67f+.052f*Sin((j+1)*Tau/6+phase));
            var e=Corner(j,.84f,.78f);var f=Corner(j+1,.84f,.78f);
            var edge=tint.Lightened(.18f+.13f*Sin(7*j+phase));
            gems.Face(a,b,c,tint.Darkened(.16f),n);gems.Face(c,b,d,tint,n);
            gems.Face(c,d,e,edge,n);gems.Face(e,d,f,edge.Lightened(.08f),n);
            gems.Face(e,f,top+u*radius*.24f,edge.Lightened(.18f),axis);
        }
    }

    // Fans of fractured stone lie at the foot of the wall. Only small flakes
    // reach the walkable strip. Each fan follows the actual floor slope.
    private void Scree(Stonework rock,Stonework gems){
        var rng=new Random(8169+world);
        float R(float min,float max)=>min+(max-min)*rng.NextSingle();
        int detail=DetailLevel;
        var stone=StoneTint;
        for(int k=0;k<51;k++){
            float z=-21.5f+.86f*k,side=k%2==0?1:-1;
            float extent=R(.9f,2.4f);
            for(int j=0;j<5+detail*5;j++){
                float t=R(z-.93f,z+.93f),inset=.64f+extent*R(0,1);
                float x=TunnelX(t)+side*(TunnelRadius(t)-inset);
                float r=R(.046f,.16f)+.29f*(1-Ease(.69f,1.42f,inset));
                float height=r*R(.31f,.81f);
                if(inset>1.36f)height=Min(.058f,height);
                var p=new Vector3(x,CavernFloor(x,t)-.015f,t);
                float angle=R(0,Tau);
                var longAxis=new Vector3(Cos(angle),0,Sin(angle))*r;
                var shortAxis=longAxis.Cross(Vector3.Up)*R(.43f,.86f);
                var peak=p+Vector3.Up*height+longAxis*.23f;
                bool mineral=world is 2 or 3&&j%6==0;
                var tint=(mineral?GemTint:stone).Darkened(R(0,.44f));
                var batch=mineral?gems:rock;
                Vector3 Point(int i){
                    float a=Tau*i/5;
                    var q=p+longAxis*Cos(a)+shortAxis*Sin(a);
                    q.Y=CavernFloor(q.X,q.Z)-.028f;
                    return q;
                }
                var first=Point(0);
                for(int i=1;i<=5;i++){
                    var next=Point(i);
                    batch.Face(first,next,peak,tint,Vector3.Up);
                    first=next;
                }
            }
        }
    }

    private void BuildGeology(Node3D root,Stonework rock,Stonework gems){
        RockWalls(root);
        Scree(rock,gems);
        var random=new Random(caveSeed^7103);
        float R(float min,float max)=>min+(max-min)*random.NextSingle();
        for(int k=0;k<34;k++){
            float side=k%2==0?1:-1,z=-21+k*1.28f;
            float x=TunnelX(z)+side*(TunnelRadius(z)-.63f);
            Vector3 foot=new(x,CavernFloor(x,z)-.26f,z),roof=new(x-side*1.22f,Roof(z)+.34f,z);
            var chalk=new Color(world==0?"a06c47":"d99f79");
            switch(world){
                case 0:
                    // Warm layered curtains over the clay floor.
                    for(int i=-2;i<=2;i++){
                        var start=roof+new Vector3(-side*.29f*Cos(i),0,i*.22f);
                        Flute(rock,start,start-Vector3.Up*R(1.15f,2.77f),R(.25f,.54f),chalk,k+i);
                    }
                    break;
                case 1:
                    // Buttressed roots spread along the walls in branching fans.
                    var knot=foot.Lerp(roof,.42f)+Vector3.Left*side*.31f;
                    rock.Pillar(roof,knot,.65f,.34f,new Color("584036"),10);
                    for(int i=-2;i<=2;i++){
                        var toe=foot+new Vector3(-side*R(.12f,.62f),0,i*.56f);
                        var bend=toe.Lerp(knot,.32f)+Vector3.Left*side*.32f;
                        rock.Pillar(knot,bend,.19f,.13f,new Color("825532"));
                        rock.Pillar(bend,toe,.13f,.043f,new Color("68562d"));
                    }
                    break;
                case 2:
                    var ice=new Color("4598c9").Lerp(new Color("ace7fa"),R(0,1));
                    Flute(gems,roof,roof-Vector3.Up*R(2,5.3f),R(.58f,1.25f),ice,k);
                    Quartz(gems,foot,foot+new Vector3(-side*.46f,R(.8f,2.5f),R(-.44f,.44f)),.47f,ice,k);
                    break;
                case 3:
                    if(k%5==1||k%7==0)break;
                    float peak=.66f+.56f*Sin(k*11.4f);
                    for(int j=0;j<11;j++){
                        var baseAt=foot+new Vector3(-side*R(0,.45f),0,R(-.66f,.66f));
                        var color=new Color("5b26c9").Lerp(new Color("f875cf"),R(.05f,.85f));
                        float scale=j==0?1:1/(1+.38f*j);
                        Quartz(gems,baseAt,baseAt+new Vector3(-side*R(.06f,.93f),.42f+peak*scale*R(2.4f,4.2f),R(-.8f,.8f)),.057f+.31f*scale,color,k+j);
                    }
                    break;
                default:
                    for(int j=0;j<3;j++){
                        var p=foot+new Vector3(-side*.24f*(j%2),0,(j-1)*.52f);
                        float h=R(.79f,2.7f)+1.55f*(1+Cos(.54f*z));
                        rock.Pillar(p,p+new Vector3(-side*.21f,h,0),.44f,.36f,new Color("344865").Lightened(R(0,.19f)),6);
                    }
                    break;
            }
        }
        // Only the glacier and the earthen den have rows of ceiling teeth.
        if(world is not (0 or 2))return;
        for(int band=0;band<4;band++){
            float z=13.6f-9.4f*band;
            int n=DetailLevel==0?11:21;
            for(int j=0;j<n;j++){
                float s=j*2f/(n-1)-1;
                float px=TunnelX(z)+s*TunnelRadius(z)*.86f;
                Vector3 p=new(px,Roof(z)+.36f,z+.66f*Sin(s*3+world));
                float h=Max(.3f,p.Y-CavernFloor(px,z)-2.84f);
                var end=p-Vector3.Up*(h*R(.32f,.92f)*(.47f+.58f*Abs(s)));
                if(world==2||world==3)Quartz(gems,p,end,R(.16f,.48f),GemTint.Darkened(.28f),j);
                else Flute(rock,p,end,R(.32f,.65f),StoneTint,j);
            }
        }
    }
}
