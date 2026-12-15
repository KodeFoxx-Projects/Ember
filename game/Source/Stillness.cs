using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal bool zen;
    internal float zenAge;
    private Vector3 entryCam,entryAim;
    private float entryFov;
    private float SceneTime=>zenAge%42;
    private float Approach=>zen?Ramp(SceneTime,4,9.3f,13.4f,17.6f):0;
    private float Perch=>zen?Ramp(SceneTime,19,23.1f,28,32):0;
    private float ZenNod=>.086f*Sin(zenAge*.65f)+.21f*Approach+.41f*Perch;
    private float ZenLook=>.38f*Sin(zenAge*.59f)*(1-Approach)+.32f*Approach-.47f*Perch;
    private readonly CameraAttributesPractical cinema=new(){
        DofBlurFarEnabled=true,DofBlurNearEnabled=true,DofBlurNearTransition=.84f,DofBlurNearDistance=.4f
    };
    private void Sit(bool active){
        if(active&&Height(location.X,location.Y)<-.19f){
            Talk(false);Say("Natte pootjes","Ga op de oever zitten.",2.5f);return;
        }
        zen=active;zenAge=0;messageTimer=sniff=0;running=false;vel=Vector2.Zero;speed=0;
        if(active){
            entryCam=cam.Position;entryAim=entryCam-cam.GlobalBasis.Z*arm;entryFov=cam.Fov;
            restRate=4.65f+.81f*Sin(location.X+location.Y)+.32f*Cos(tick);
            cam.Attributes=cinema;strings.Play();
        }else{
            cam.Attributes=null;focusReady=false;hintTimer=4;Save();
        }
    }
    private void ZenCamera(float dt){
        float t=SceneTime;
        // A continuous orbit. Pause on the face, pan with the visitor, then reveal the valley.
        float close=Ramp(t,2,8.6f,13.8f,19),wide=Ramp(t,25,34,36,42);
        float a=angle+1.12f+1.32f*Ease(0,8,t)+.27f*Ease(8,15,t)+1.16f*Ease(15,24,t)
            +1.71f*Ease(24,35,t)+1.8231853f*Ease(35,42,t);
        float size=Featured.Size;
        float len=(4.45f-2.27f*close+3.6f*wide-.85f*Perch)*size;
        var aim=actor.Position+Vector3.Up*size*(.83f+.35f*wide);
        aim=aim.Lerp(head.GlobalPosition+Vector3.Up*.085f,close*.96f+Perch*.65f);
        var pos=aim+new Vector3(Sin(a)*len,(.74f-.65f*close+2.52f*wide+.14f*Sin(t*.42f))*size,Cos(a)*len);
        float intro=Ease(0,2.4f,zenAge);
        pos=entryCam.Lerp(pos,intro);aim=entryAim.Lerp(aim,intro);
        pos.Y=Max(pos.Y,Max(0,Height(pos.X,pos.Z))+.27f);
        cam.Position=pos;cam.LookAt(aim);
        cam.Fov=Smooth(entryFov,42-6*close+12*wide,intro);
        float focal=pos.DistanceTo(head.GlobalPosition);
        cinema.DofBlurFarDistance=focal+.37f+.81f*(1-close);
        cinema.DofBlurFarTransition=2.1f+5*(1-close);
        cinema.DofBlurNearDistance=Max(.05f,focal-.72f-2.8f*(1-close));
        cinema.DofBlurAmount=intro*(.19f+.23f*close-.15f*wide);
    }
    private Node3D mouse=null!,bird=null!,moth=null!,burrow=null!;
    private readonly Node3D[] wings=new Node3D[4],hares=new Node3D[5];
    private readonly Vector2[] hiding=new Vector2[5],pace=new Vector2[5];
    private float flight,bolt;
    private Vector2 escape;
    private readonly System.Collections.Generic.Dictionary<string,StandardMaterial3D> fur=[];
    private SphereMesh pebble=null!;
    private Node3D Group(Node3D parent,Vector3 pos=default){
        var node=new Node3D{Position=pos};parent.AddChild(node);return node;
    }
    private Node3D Shape(Node3D parent,string hex,Vector3 pos,Vector3 scale){
        if(!fur.TryGetValue(hex,out var mat))fur.Add(hex,mat=new StandardMaterial3D{AlbedoColor=new Color(hex),Roughness=.9f});
        var part=new MeshInstance3D{Mesh=pebble,MaterialOverride=mat,Scale=scale,Position=pos};parent.AddChild(part);
        return part;
    }
    private Node3D SmallAnimal(bool rabbit){
        var animal=Group(land);
        string c=rabbit?world==2?"e0dfd4":"a47551":"755144";
        Shape(animal,c,new(0,.15f,0),new(.146f,.158f,.222f));
        Shape(animal,"f7dbb2",new(0,.104f,-.062f),new(.124f,.097f,.17f));
        Shape(animal,c,new(0,.204f,-.187f),new(.128f,.117f,.149f));
        Shape(animal,"302026",new(0,.189f,-.325f),new(.026f,.019f,.028f));
        for(int s=-1;s<2;s+=2){
            float len=rabbit?.151f:.062f;
            Shape(animal,c,new(.075f*s,.28f+len*.6f,-.16f),new(.06f,len,.045f)).Rotation=new(-.31f,0,-.28f*s);
            Shape(animal,"d48f71",new(.076f*s,.28f+len*.6f,-.183f),new(.039f,len*.78f,.029f)).Rotation=new(-.31f,0,-.28f*s);
            Shape(animal,"1f1b1b",new(.089f*s,.232f,-.275f),new(.026f,.032f,.026f));
            Shape(animal,"ffffed",new(.092f*s,.248f,-.296f),Vector3.One*.008f);
            Shape(animal,c,new(.1f*s,.06f,.091f),new(.064f,.078f,.143f));
            Shape(animal,"c99976",new(.064f*s,.039f,-.116f),new(.047f,.045f,.084f));
        }
        Shape(animal,rabbit?"fff3de":"db9687",new(0,rabbit?.18f:.055f,rabbit?.191f:.314f),rabbit?Vector3.One*.074f:new(.014f,.014f,.206f));
        return animal;
    }
    private void CreateVisitors(){
        pebble??=new SphereMesh{Radius=1,Height=2,RadialSegments=10,Rings=6};
        flight=bolt=0;mouse=SmallAnimal(false);burrow=Group(land);
        Shape(burrow,"352426",Vector3.Zero,new(.21f,.048f,.163f));
        for(int i=0;i<hares.Length;i++){
            hares[i]=SmallAnimal(true);
            hiding[i]=sites[1+i*2].Center+new Vector2(1.61f,-.92f);
            pace[i]=hiding[i];
        }
        bird=Group(land);moth=Group(land);
        Shape(bird,"e37039",Vector3.Zero,new(.114f,.127f,.197f));
        Shape(bird,"395970",new(0,.088f,-.131f),new(.11f,.103f,.11f));
        Shape(bird,"ffb349",new(0,.063f,-.242f),new(.043f,.017f,.064f));
        Shape(bird,"2d5264",new(0,.034f,.19f),new(.083f,.028f,.161f)).Rotation=new(-.28f,0,0);
        Shape(moth,"2f3445",Vector3.Zero,new(.012f,.011f,.069f));
        for(int i=0;i<2;i++){
            int side=i*2-1;
            Shape(bird,"15151b",new(side*.078f,.117f,-.193f),Vector3.One*.019f);
            wings[i]=Group(bird);
            Shape(wings[i],"436f86",new(side*.161f,.042f,.012f),new(.194f,.029f,.129f));
            Shape(wings[i],"254353",new(side*.26f,.038f,.069f),new(.136f,.017f,.084f));
            wings[2+i]=Group(moth);
            Shape(moth,"2f3445",new(side*.012f,.02f,-.061f),new(.002f,.027f,.002f)).Rotation=new(-.51f,0,-side*.39f);
            var wing=wings[2+i];
            Shape(wing,"172232",new(side*.083f,0,-.031f),new(.088f,.009f,.071f));
            Shape(wing,world==1?"ffbc42":"41d5ff",new(side*.076f,0,-.026f),new(.073f,.016f,.056f));
            Shape(wing,"76bcfd",new(side*.055f,0,.053f),new(.061f,.009f,.044f));
            for(int j=0;j<3;j++)Shape(wing,"fff7cf",new(side*(.131f-.018f*j),.009f,-.05f-.013f*j),Vector3.One*.006f);
        }
        moth.Visible=bird.Visible=false;
        Visitors(0);
    }
    private void Flee(){
        var dir=(Spot(2)-location).Normalized();
        escape=dir*2.85f;
        bolt=5;Foley("mouse");
    }
    private void CallBird(){flight=5.8f;Foley("bird");}
    private Vector3 GroundAt(Vector2 p,float h)=>XZ(p,Height(p.X,p.Y)+h);
    private void Visitors(float dt){
        bolt=Max(0,bolt-dt);flight=Max(0,flight-dt);
        float t=5-bolt,u=Ease(.29f,1.47f,t);
        var p=Spot(2)+escape*u+new Vector2(-escape.Y,escape.X)*(.097f*Sin(9*u));
        float vanish=Ramp(t,1.34f,1.5f,4.62f,4.98f);
        mouse.Position=GroundAt(p,bolt>0?.128f*Abs(Sin(PI*6*u)):.012f);
        mouse.Rotation=new(.09f*Sin(tick*6),bolt>0?Atan2(-escape.X,-escape.Y):2.32f+.48f*Sin(tick*2),0);
        mouse.Scale=Vector3.One*(1.09f-1.085f*vanish);
        burrow.Position=GroundAt(Spot(2)+escape,.016f);burrow.Visible=bolt>0;
        if(t>4.62f)mouse.Position=GroundAt(Spot(2),.012f);
        for(int i=0;i<hares.Length;i++){
            var delta=pace[i]-location;
            bool startled=delta.Length()<3.54f||calling>0&&delta.Length()<6;
            var dest=startled?pace[i]+delta.Normalized()*3:hiding[i]+new Vector2(Sin(tick*.43f+i),Cos(tick*.31f+i))*.78f;
            var step=pace[i].MoveToward(dest,dt*(startled?3.9f:.55f));
            bool hopping=startled||step.DistanceTo(pace[i])>.33f*dt;
            if(Height(step.X,step.Y)>.06f&&step.Length()<42)pace[i]=step;
            var actor=hares[i];
            float hop=hopping?Abs(Sin(tick*(startled?13:7)+i))*(startled?.26f:.093f):0;
            actor.Position=GroundAt(pace[i],hop);
            actor.Rotation=new(.19f*Sin(tick*7+i),Mathf.LerpAngle(actor.Rotation.Y,Atan2(pace[i].X-dest.X,pace[i].Y-dest.Y),Damp(8,dt)),0);
        }
        float f=flight>0?Ramp(5.8f-flight,0,1.83f,3.54f,5.8f):Perch;
        bird.Visible=f>0;
        if(f>0){
            float d=flight>0?flight/5.8f:(32-SceneTime)/13;
            var a=VisitorPosition(.62f+(d-.5f)*4.5f,1.49f+1.93f*(1-f)+.086f*Sin(tick*5),-.97f-2*(1-f));
            bird.Position=a;bird.Rotation=new(-.1f,1.62f+.21f*Sin(tick),.22f*Sin(tick*4));
        }
        moth.Visible=zen&&Approach>0;
        if(moth.Visible){
            float approach=Approach;
            var offset=new Vector3(-1.72f+1.24f*Sin(tick*1.41f),.88f+.51f*Cos(tick*3),-1.78f-.6f*Cos(tick*2));
            moth.Position=Nose+Vector3.Up*.014f+actor.GlobalBasis*offset*(1-approach);
            moth.Rotation=new(0,angle+.75f+.16f*Sin(tick),0);
            moth.Scale=Vector3.One*(.92f*Featured.Size);
        }
        for(int i=0;i<2;i++){
            float s=i*2-1;
            wings[i].Rotation=new(0,0,s*(.29f+.86f*Sin(tick*17)));
            wings[i+2].Rotation=new(0,0,s*(.75f+.53f*Sin(tick*(Approach>.995f?4:21))));
        }
    }
    private Vector3 VisitorPosition(float x,float y,float z)=>actor.GlobalPosition+new Basis(Vector3.Up,angle)*new Vector3(x,y,z);
}
