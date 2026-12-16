using System;
using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One vertex-coloured mesh per material, including the small rock strata.
    // The light-catching faces share neither normals nor colours across seams.
    private sealed class Stonework : IDisposable
    {
        private readonly SurfaceTool tool=new();
        private int faces;
        public Stonework()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        public void Face(Vector3 a,Vector3 b,Vector3 c,Color tint,Vector3 inside){
            var n=(b-a).Cross(c-a);
            if(n.LengthSquared()<1e-10f)return;
            if(n.Dot(inside)<0){(b,c)=(c,b);n=-n;}
            n=n.Normalized();
            tool.SetNormal(n);
            tool.SetColor(tint);tool.AddVertex(a);tool.AddVertex(c);tool.AddVertex(b);
            faces++;
        }
        public void Pillar(Vector3 a,Vector3 b,float r,float end,Color tint,int sides=7){
            var delta=b-a;
            if(delta.LengthSquared()<.0001f)return;
            var axis=delta.Normalized();
            var u=axis.Cross(Abs(axis.Y)<.8f?Vector3.Up:Vector3.Right).Normalized();
            var v=axis.Cross(u);
            Vector3 Ring(int k)=>u*Cos(Tau*k/sides)+v*Sin(Tau*k/sides);
            for(int i=0;i<sides;i++){
                var e=Ring(i);var f=Ring(i+1);
                var color=tint.Lightened(.11f*(.5f+.5f*Sin(i*76+delta.X)));
                Face(a+e*r,b+e*end,b+f*end,color,e);
                Face(a+e*r,b+f*end,a+f*r,color,f);
                Face(b,b+e*end,b+f*end,tint,axis);
                Face(a,a+e*r,a+f*r,tint,-axis);
            }
        }
        public void Build(Node3D root,bool crystal=false,Material? finish=null){
            if(faces==0)return;
            var mat=finish??new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                Roughness=crystal?.21f:.86f,Metallic=crystal?.24f:.02f};
            var mesh=tool.Commit();
            root.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=mat});
        }
        public void Dispose()=>tool.Dispose();
    }
    private Color StoneTint=>new(world switch{0=>"9e6843",1=>"62503c",2=>"72b7d5",3=>"88729b",_=>"576876"});
    private Color GemTint=>new(world switch{0=>"ffb36b",1=>"a2e8a0",2=>"98faff",3=>"ffb0dd",_=>"75ede1"});
    private static void Gleam(Node3D root,Vector3 pos,Color tint,float size,float energy=3){
        var m=new SphereMesh{Radius=size,Height=2*size,RadialSegments=9,Rings=4};
        var light=new StandardMaterial3D{AlbedoColor=tint,EmissionEnabled=true,Emission=tint,EmissionEnergyMultiplier=energy};
        root.AddChild(new MeshInstance3D{Mesh=m,Position=pos,MaterialOverride=light,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    private void BuildEntrance(){
        var at=Cairn(5);
        var portal=Group(land,GroundAt(at,0));
        portal.Rotation=new(0,Atan2(-at.X,-at.Y),0);
        using var trim=new Stonework();
        Shape(portal,"100f1b",new(0,.64f,-.41f),new(1.7f,1.98f,.7f));
        Shape(portal,world==2?"39617b":"453931",new(0,-.14f,.29f),new(2.4f,.23f,2.38f));
        for(int i=0;i<=12;i++){
            float a=PI*i/12;
            var p=new Vector3(Cos(a)*2.02f,.11f+Sin(a)*2.59f,-.53f+.29f*Sin(i*21));
            float r=.88f+.22f*Cos(i*7.9f);
            var b=Shape(portal,StoneTint.Lightened(.09f*(i%3)).ToHtml(false),p,new(r,1.24f,1.48f));
            b.Rotation=new(.34f*Sin(i*9),i*.25f,a-.9f);
            if(world==2&&i>1&&i<11){
                var tip=new Vector3(1.63f*Cos(a),2.61f*Sin(a),.77f);
                trim.Pillar(tip,tip-Vector3.Up*(.65f+.22f*Sin(7*i)),.15f,.01f,GemTint);
            }
            if(world==1||world==0){
                var t=new Vector3(2.21f*Cos(a),3.25f*Sin(a),.68f);
                trim.Pillar(t,t+new Vector3(.26f*Sin(i),-.82f,.42f),.16f,.03f,new Color("6c4b35"));
            }
            if(world==3||world==4){
                var t=new Vector3(2.4f*(i%2*2-1),0,.87f+.075f*i);
                trim.Pillar(t,t+new Vector3(.43f*Sin(i*17),.7f+.31f*Sin(i*5),.2f),.13f,.01f,GemTint);
            }
        }
        trim.Build(portal,world>=2);
        for(int side=-1;side<=1;side+=2)Gleam(portal,new(1.24f*side,.76f,.81f),GemTint,.074f);
        portal.AddChild(new OmniLight3D{LightColor=GemTint,LightEnergy=1.36f,OmniRange=4,Position=new(0,1.4f,1.48f)});
    }

    private void CarveChamber(Node3D root){
        using var shell=new Stonework();
        using var ice=new Stonework();
        var rng=new Random(caveSeed);
        float R(float a,float b)=>Smooth(a,b,rng.NextSingle());
        var baseColor=Foundry?new Color("464953"):StoneTint;
        int slices=2*(CaveDepth+24);
        const int columns=20;
        var last=new Vector3[columns*2];
        var rim=new Vector3[columns*2];
        for(int row=0;row<=slices;row++){
            float z=-CaveDepth-.5f+row*.5f;
            float radius=TunnelRadius(z),x=TunnelX(z);
            Vector3 inside=new(x,2.7f,z);
            for(int j=0;j<=columns;j++){
                float u=2f*j/columns-1;
                float px=x+radius*u;
                rim[j]=new(px,CavernFloor(px,z)-.009f,z);
            }
            for(int j=1;j<columns;j++){
                float a=PI*j/columns;
                float px=x+(radius+R(-.25f,.31f))*Cos(a);
                float vault=Foundry?.52f:world switch{0=>.79f,1=>.46f,2=>.31f,3=>.62f,_=>.24f};
                float y=Smooth(CavernFloor(px,z),Roof(z)+R(-.32f,.27f),Pow(Sin(a),vault));
                rim[columns+j]=new(px,y,z);
            }
            for(int i=0;i<rim.Length;i++){
                int k=(i+1)%rim.Length;
                if(row==0||row==slices){
                    Vector3 direction=row==0?Vector3.Back:Vector3.Forward;
                    shell.Face(inside,rim[i],rim[k],baseColor.Darkened(R(.14f,.27f)),direction);
                }
                if(row==0)continue;
                float stratum=.025f*Sin(.64f*row+.84f*i)+R(0,.018f);
                var c=i<columns?baseColor.Lightened(.065f+stratum):baseColor.Darkened(.14f+stratum);
                var n=i<columns?Vector3.Up:inside-rim[i];
                shell.Face(last[i],rim[k],last[k],c,n);
                shell.Face(last[i],rim[i],rim[k],c.Lightened(R(0,.008f)),n);
            }
            (last,rim)=(rim,last);
            if(Foundry)continue; // The industrial chamber supplies its own trim.
            for(int side=-1;side<=1;side+=2){
                float reach=radius-R(.32f,.98f);
                var foot=new Vector3(x+reach*side,0,z);
                foot.Y=CavernFloor(foot.X,z)-.15f;
                shell.Pillar(foot,foot+new Vector3(R(-.18f,.18f),R(.19f,.81f),R(-.22f,.22f)),R(.3f,.78f),R(.09f,.47f),baseColor.Darkened(R(0,.33f)));
                if(world==2){
                    var p=new Vector3(x+reach*.78f*side,Roof(z)-.31f,z);
                    float length=R(.9f,3.8f);
                    ice.Pillar(p,p+new Vector3(R(-.17f,.17f),-length,R(-.12f,.12f)),R(.09f,.47f),.009f,
                        GemTint.Lerp(baseColor,R(.21f,.85f)));
                    if(row%3==0){
                        var top=new Vector3(x+R(-2.9f,2.9f),Roof(z)+.18f,z);
                        ice.Pillar(top,top-Vector3.Up*R(.7f,3.6f),R(.08f,.34f),.014f,new Color("bde6f8"));
                    }
                }else if(world==0&&row%4==0){
                    var tip=new Vector3(x+side*reach*.52f,Roof(z),z);
                    for(int i=0;i<5;i++){
                        var end=tip+new Vector3(R(-.38f,.38f)+.29f*side,-R(.34f,.78f),R(-.4f,.4f));
                        shell.Pillar(tip,end,.07f*(5-i),.07f*(4-i)+.016f,new Color(world==0?"755538":"51372a"));
                        tip=end;
                    }
                }
            }
        }
        for(int i=0;i<(Foundry?1:5);i++){
            var mark=GroundAt(Below(i),0);
            var hue=Foundry?new Color("ffae54"):GemTint.Lerp(new Color("fff3bc"),i%2==0?.45f:.12f);
            if(i==0){
                Shape(root,"171e24",mark+new Vector3(0,1.05f,2.38f),new(2.45f,2.29f,.22f));
                for(int j=0;j<13;j++){
                    var rimPoint=mark+new Vector3(Cos(j*PI/12)*1.95f,Sin(j*PI/12)*2.64f,1.7f);
                    shell.Pillar(rimPoint,rimPoint+Vector3.Back*.55f,.49f,.43f,baseColor.Lightened(.26f));
                }
                for(int j=0;j<3;j++)Gleam(root,mark+new Vector3(.0f,1.14f+.2f*j,1.52f),hue,.074f);
                root.AddChild(new OmniLight3D{Position=mark+new Vector3(0,2.1f,.22f),LightColor=hue,
                    LightEnergy=1.36f,OmniRange=4.8f,OmniAttenuation=1.14f,LightVolumetricFogEnergy=.21f});
            }else{
                var pedestal=world==2&&i==1?GroundAt(IceFan,0):mark;
                ChamberFind(root,shell,ice,pedestal,i);
                CaveGem(root,pedestal,hue,i);
            }
        }
        for(int i=0;!Foundry&&i<14;i++){
            float z=-21+i*3;
            var at=GroundAt(new(TunnelX(z)+1.55f*Sin(i*2),z),.12f);
            Gleam(root,at,GemTint,.038f,1.08f);
        }
        if(!Foundry)BuildGeology(root,shell,ice);
        shell.Build(root,false,CaveRock());
        if(!Foundry){
            caveQuartz=new ShaderMaterial{Shader=CachedShader("quartz")};
            ice.Build(root,true,caveQuartz);
        }
        lantern=new OmniLight3D{LightColor=new Color("ffd2a2"),LightEnergy=1.12f,OmniRange=4.5f,
            LightSpecular=.74f,OmniAttenuation=1.07f,LightVolumetricFogEnergy=.14f,
            ShadowEnabled=DetailLevel==2&&!sharedWindowsGpu,ShadowBias=.05f,ShadowNormalBias=.32f};
        root.AddChild(lantern);
    }

    private void ChamberFind(Node3D root,Stonework rock,Stonework facets,Vector3 p,int i){
        var amber=new Color("e6ad65");var pale=new Color("dbebf8");
        var wood=new Color("704331");
        Vector3 V(float x,float y,float z)=>p+new Vector3(x,y,z);
        int side=Sign(p.X-TunnelX(p.Z));
        switch((world,i)){
            case (0,1):
                for(int j=-2;j<=2;j++)rock.Pillar(V(j*.16f,.08f,.4f),V(.23f*j,.15f,-.61f),.072f,.02f,wood);break;
            case (0,2):
                Shape(root,"261d24",V(0,.29f,0),new(.72f,.55f,.45f));
                for(int j=0;j<9;j++)Shape(root,"ac714c",V(.72f*Cos(j*PI/8),.84f*Sin(j*PI/8),-.2f),new(.32f,.32f,.42f));break;
            case (0,3):case (1,1):
                for(int j=-2;j<=2;j++){
                    var at=V(1.3f*side,2.42f+.08f*j,.25f*j);
                    for(int k=0;k<6;k++){
                        var next=at+new Vector3(-side*.21f+.14f*Sin(k+j),-.41f,.15f*Cos(j+k*3));
                        rock.Pillar(at,next,.039f*(6-k),.039f*(5-k)+.01f,wood);
                        at=next;
                    }
                }
                break;
            case (0,4):case (2,3):
                facets.Pillar(V(0,-.15f,0),V(0,.14f,0),1.22f,1.25f,new Color(world==0?"3987a8":"b0efff"),17);
                for(int j=0;j<5;j++)facets.Pillar(V(.18f*j,.15f,.48f),V(-.12f*j,.15f,-.67f),.021f,.005f,pale);break;
            case (1,2):
                for(int j=0;j<14;j++){
                    var dir=new Vector3(Sin(j*2.7f),0,Cos(j*2.7f));
                    var at=V(0,.18f,0)+dir*.52f;
                    rock.Pillar(V(0,.14f,0),at,.025f,.019f,pale);
                    for(int k=0;k<2;k++)rock.Pillar(at,at+dir.Rotated(Vector3.Up,k-.5f)*.49f,.018f,.007f,pale);
                }
                break;
            case (1,3):
                for(int j=0;j<18;j++)Shape(root,j%2==0?"ca7a37":"c3a04e",V(Sin(j*7)*.6f,.13f+.09f*Sin(j),Cos(j*19)*.77f),new(.25f,.046f,.16f)).Rotation=new Vector3(0,j,.18f);
                break;
            case (1,4):
                rock.Pillar(V(-.86f,.29f,-.54f),V(.93f,.46f,.65f),.44f,.38f,wood,12);
                for(int j=0;j<5;j++)Shape(root,"efdbb2",V(-.6f+.24f*j,.62f+j*.07f,.13f),new(.2f,.057f,.17f));break;
            case (2,1):
                for(int j=0;j<13;j++){
                    var d=new Vector3(Sin(j*2.4f),0,Cos(j*2.4f));
                    var foot=V(0,-.18f,0)+d*.47f;
                    var peak=foot+d*.28f+Vector3.Up*(1.46f+.61f*Cos(j*5));
                    var tint=new Color("2464b1").Lerp(GemTint,j/14f);
                    facets.Pillar(foot,peak,.38f,.202f,tint,6);
                    facets.Pillar(peak,peak+Vector3.Up*.45f+d*.12f,.202f,.001f,tint.Lightened(.31f),6);
                }
                break;
            case (2,2):
                for(int j=0;j<42;j++){
                    var tip=V(Cos(j)*.68f,.24f+.73f*Abs(Sin(j*7)),Sin(j)*.55f);
                    facets.Pillar(p,tip,.06f,.004f,pale,5);
                }
                break;
            case (3,1):case (3,2):case (3,3):
                for(int j=0;j<12;j++){
                    float a=Tau*j/12,r=j==0?0:.47f+.12f*Sin(7*j);
                    var origin=V(r*Cos(a),-.19f,r*Sin(a));
                    var crown=origin+Vector3.Up*Roof(p.Z);
                    var ivory=new Color("a48877").Lerp(amber,.24f);
                    if(i!=2)Flute(rock,crown,origin+Vector3.Up*(j==0?1.12f:2.51f+1.24f*Cos(j*5)),j==0?.79f:.32f,ivory,j);
                    if(i!=1)Flute(rock,origin,origin+Vector3.Up*((i==3?3.9f:1.66f)+.72f*Cos(j*4)),j==0?.66f:.25f,ivory,j);
                }
                break;
            case (3,4):
                for(int j=0;j<11;j++)facets.Pillar(V(0,-.1f,0),V(.77f*Cos(j),.83f+Abs(Sin(j*11)),.72f*Sin(j)),.28f,.14f,GemTint.Lerp(pale,.09f*j),5);break;
            case (4,1):
                for(int j=0;j<3;j++)rock.Pillar(V(-.6f+.61f*j,0,0),V(-.7f+j*.7f,1.66f+.42f*Sin(j*6),.02f),.37f,.28f,StoneTint);break;
            case (4,3):case (4,4):
                Shape(root,"363949",V(0,.24f,0),new(.92f,.38f,.94f));
                for(int j=0;j<33;j++){
                    var q=V(.74f*Sin(j*2.7f),.49f+.13f*Sin(j),.71f*Cos(j));
                    facets.Pillar(q,q+Vector3.Up*(i==3?.2f:.36f),.108f,i==3?.065f:.021f,i==3?pale:new Color("5067ad"));
                }
                break;
            default:
                for(int j=0;j<13;j++){
                    float r=.14f+.09f*Sin(j*7);
                    Shape(root,j%2==0?"756974":"a09baa",V(Sin(j*17)*.72f,.16f,Cos(j)*.65f),new(r,r*.8f,r*1.21f));
                }
                break;
        }
    }
}
