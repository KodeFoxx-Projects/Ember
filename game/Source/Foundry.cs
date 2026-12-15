using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private float mineEcho,mineAge;
    private OmniLight3D? mineBeacon;
    private StandardMaterial3D? neonIce,neonAmber;
    private static StandardMaterial3D Luminous(Color tint)=>new(){
        VertexColorUseAsAlbedo=true,AlbedoColor=tint,EmissionEnabled=true,Emission=tint,
        EmissionEnergyMultiplier=2.65f,Roughness=.36f
    };

    // Batch the steel, rust, copper and mineral seams by material.
    private sealed class Fabric : IDisposable
    {
        public readonly Stonework Metal=new(),Blue=new(),Gold=new();
        public static void Slab(Stonework batch,Vector3 position,Vector3 size,Color colour,float angle=0){
            var rot=new Basis(Vector3.Up,angle);
            var extent=size*.5f;
            for(int i=0;i<3;i++){
                int j=(i+1)%3,k=(i+2)%3;
                var u=rot[j]*extent[j];var v=rot[k]*extent[k];
                for(int s=-1;s<=1;s+=2){
                    var normal=rot[i]*s;
                    var centre=position+normal*extent[i];
                    batch.Face(centre-u-v,centre+u-v,centre+u+v,colour,normal);
                    batch.Face(centre-u-v,centre+u+v,centre-u+v,colour,normal);
                }
            }
        }
        public void Commit(Node3D root,StandardMaterial3D blue,StandardMaterial3D amber){
            Metal.Build(root,true);
            void Glow(Stonework batch,Material material){
                int n=root.GetChildCount();
                batch.Build(root);
                if(root.GetChildCount()>n)root.GetChild<MeshInstance3D>(n).MaterialOverride=material;
            }
            Glow(Blue,blue);Glow(Gold,amber);
        }
        public void Dispose(){Metal.Dispose();Blue.Dispose();Gold.Dispose();}
    }

    private void MineArch(Node3D root){
        using var rig=new Fabric();
        var entry=GroundAt(MineEntry,0);
        var steel=new Color("384257");
        Fabric.Slab(rig.Metal,entry+new Vector3(0,1.66f,-1.62f),new(4.5f,4,1),new Color("141625"));
        for(int s=-1;s<=1;s+=2){
            var side=entry+new Vector3(s*1.68f,1.45f,-1.07f);
            Fabric.Slab(rig.Metal,side,new(.63f,3.8f,.75f),steel);
            Fabric.Slab(rig.Blue,side+Vector3.Back*.43f,new(.12f,2.77f,.1f),Colors.White);
            for(int i=0;i<4;i++)Fabric.Slab(rig.Gold,side+new Vector3(.16f*s,-1+i*.36f,.42f),new(.12f,.09f,.07f),Colors.White);
        }
        Fabric.Slab(rig.Metal,entry+new Vector3(0,3.2f,-1),new(4.23f,.69f,.87f),steel);
        Fabric.Slab(rig.Blue,entry+new Vector3(0,3.2f,-.5f),new(2.4f,.12f,.07f),Colors.White);
        rig.Commit(root,Luminous(new("54efff")),Luminous(new("ff9941")));
        root.AddChild(new OmniLight3D{Position=entry+new Vector3(0,2.1f,.32f),LightColor=new("4adfff"),LightEnergy=3,OmniRange=6});
    }

    private void SetupFoundry(Node3D root){
        mineAge=mineEcho=0;
        using var rig=new Fabric();
        var steel=new Color("465168");var rust=new Color("af5b39");var dark=new Color("232637");
        var white=Colors.White;
        void Block(Vector3 p,Vector3 size,Color tint)=>Fabric.Slab(rig.Metal,p,size,tint);
        Vector3 Pos(float x,float y,float z)=>new(TunnelX(z)+x,CavernFloor(TunnelX(z)+x,z)+y,z);
        var rng=new Random(9706);
        for(int j=0;j<90;j++){
            float z=22.36f-j*.5f;
            if(j%2==0)Block(Pos(0,.01f,z),new(2.85f,.075f,.23f),j%6==0?rust:dark);
            for(int s=-1;s<=1;s+=2){
                var p=Pos(s*.92f,.063f,z);
                rig.Metal.Pillar(p,Pos(s*.92f,.063f,z-.51f),.055f,.055f,steel,6);
                if(j%5==1)Fabric.Slab(s<0?rig.Gold:rig.Blue,Pos(1.34f*s,.083f,z),new(.15f,.02f,.35f),white);
                if(j%9==2){
                    var foot=Pos(s*5.87f,-.4f,z);
                    var head=Pos(s*4.85f,5.52f,z);
                    rig.Metal.Pillar(foot,head,.37f,.32f,steel,8);
                    rig.Metal.Pillar(head,Pos(.02f,6.31f,z),.32f,.22f,rust);
                    if(s<0||j%3!=0){
                        var glow=Pos(s*4.2f,5.32f,z);
                        rig.Blue.Pillar(glow,glow-Vector3.Right*s*1.98f,.062f,.062f,white);
                    }
                    for(int i=0;i<6;i++)Block(foot+new Vector3(-s*.166f*i,i*.89f,.05f),new(1,.125f,.87f),i%2==0?rust:dark);
                }
                if(j%2!=0)continue;
                for(int i=0;i<3;i++){
                    float y=2.88f+.5f*i;
                    var from=Pos(s*5.63f,y,z);var to=Pos(s*5.63f,y,z-1.07f);
                    rig.Metal.Pillar(from,to,.2f,.2f,i==0?rust:steel,9);
                    if(j%6==0)rig.Metal.Pillar(from,from+Vector3.Forward*.15f,.28f,.28f,dark,10);
                }
                var loose=Pos(s*(4.7f+rng.NextSingle()),-.14f,z);
                rig.Metal.Pillar(loose,loose+Vector3.Up*(.24f+.3f*rng.NextSingle()),.37f,.12f,steel);
            }
        }
        for(int i=0;i<7;i++){
            float z=17-5.8f*i;
            int side=i%2==0?1:-1;
            var hub=Pos(3.2f*side,4.7f,z);
            var color=i%3==0?new Color("fa773c"):i%3==1?new Color("7a68ff"):new Color("29faff");
            for(int k=0;k<14;k++){
                float a=k/14f,b=(k+1)/14f;
                Vector3 Cable(float t)=>Pos((t*2-1)*4.88f,5.02f-(1.14f+i*.21f)*Sin(PI*t),z+1.54f*t);
                rig.Metal.Pillar(Cable(a),Cable(b),.042f,.042f,dark,5);
            }
            var tube=i%3==0?rig.Gold:rig.Blue;
            tube.Pillar(hub,hub+Vector3.Down*.84f,.12f,.12f,white);
            root.AddChild(new OmniLight3D{Position=hub+Vector3.Down,LightColor=color,LightEnergy=3.94f,OmniRange=9.7f});
        }
        for(int i=1;i<=4;i++){
            var p=GroundAt(Below(i),0);
            if(i==1){
                Block(p+Vector3.Up*.82f,new(1.39f,1.04f,1.68f),rust);
                Block(p+Vector3.Up*1.37f,new(1.57f,.17f,1.9f),steel);
                for(int k=0;k<15;k++){
                    var at=p+new Vector3(.48f*Sin(k*7),1.35f,.71f*Cos(k*5));
                    rig.Metal.Pillar(at,at+Vector3.Up*(.25f+.18f*Cos(k)),.21f,.09f,dark);
                }
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2){
                    var hub=p+new Vector3(a*.55f,.34f,b*.55f);
                    rig.Metal.Pillar(hub,hub+Vector3.Right*(a*.26f),.34f,.34f,steel,12);
                    rig.Gold.Pillar(hub,hub+Vector3.Right*(a*.28f),.072f,.072f,white);
                }
            }else if(i==2){
                for(int j=0;j<15;j++){
                    var foot=p+Vector3.Up*(j*.12f);
                    float r=1-.0019f*j*j;
                    rig.Metal.Pillar(foot,foot+Vector3.Up*.13f,r,r-.027f,new Color(j%3==0?"67eb9b":"147647"),12);
                }
            }else for(int j=0;j<12;j++){
                var ray=new Vector3(Cos(j*2.39f),0,Sin(j*2.39f));
                var baseAt=p+ray*.52f-Vector3.Up*.16f;
                var peak=baseAt+Vector3.Up*(.83f+rng.NextSingle()*1.14f)+ray*.36f;
                var hue=i==3?new Color("dac9ff"):new Color("598aff");
                rig.Metal.Pillar(baseAt,peak,.28f,.21f,hue,i==3?6:4);
                rig.Blue.Pillar(peak,peak+Vector3.Up*.38f,.21f,.008f,white,i==3?6:4);
            }
            var lamp=new OmniLight3D{Position=p+new Vector3(i%2==0?-1:1,2.22f,1),OmniRange=6,
                LightColor=new Color(i switch{1=>"ffb879",2=>"42fec0",3=>"ddbaff",_=>"4477ff"}),LightEnergy=3.75f};
            root.AddChild(lamp);
            if(i==4)mineBeacon=lamp;
        }
        neonIce=Luminous(new("40dcff"));neonAmber=Luminous(new("ff6632"));
        rig.Commit(root,neonIce,neonAmber);
    }

    private void FoundryStep(float dt){
        if(dt<=0||neonIce==null||neonAmber==null||mineBeacon==null)return;
        mineAge+=dt;mineEcho=Max(0,mineEcho-dt*.24f);
        float call=Sin(PI*mineEcho);
        float near=1-Ease(2,8,location.DistanceTo(Below(4)));
        neonIce.EmissionEnergyMultiplier=1.74f+.59f*Cos(mineAge*.8f)+call*4;
        neonAmber.EmissionEnergyMultiplier=2.81f+1.17f*Sin(mineAge*1.21f);
        mineBeacon.LightEnergy=2.1f+(call+near)*3.2f+.47f*Sin(mineAge*1.82f);
    }
    private void ClearFoundry(){
        neonIce=neonAmber=null;mineBeacon=null;mineEcho=mineAge=0;
    }
}
