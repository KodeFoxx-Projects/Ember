using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal bool zen;
    internal float zenAge;
    private Vector3 entryCam,entryAim;
    private float entryFov,returnTime;
    private Vector3 returnAim,returnPos,lastAim;
    private float returnFov;
    // Keep the published demo and film timecodes independent of live rest sessions.
    private bool FixedRest=>!stagedRest&&(capturing&&profileTest==null&&!guideTest&&!walkTest||reel||demo||benchmark);
    private bool LiveRest=>zen&&!FixedRest;
    private float SceneTime=>LiveRest?visitorClock:zenAge%68;
    private float Approach=>zen?Ramp(SceneTime,4,9.3f,13.4f,17.6f)*VisitorAttention:0;
    private float Perch=>zen?Ramp(SceneTime,19,23.1f,28,32)*VisitorAttention:0;
    private float Wash=>LiveRest?Grooming:zen?Ramp(SceneTime,14.61f,15.95f,18.42f,19.77f):exitWash*GettingUp;
    private float Lick{
        get{
            if(!zen)return exitLick*GettingUp;
            float amount=Wash;
            if(amount<=0)return 0;
            float beat=LiveRest?cueAge*lickPace+lickOffset:(SceneTime-16.2f)*9.1f;
            return amount*Square(.5f+.5f*Cos(beat));
        }
    }
    private float Doze=>LiveRest?SleepingFox:zen?Ramp(SceneTime,31,35.8f,60.9f,65.35f):exitSleep*GettingUp;
    private float Drowsy=>LiveRest?RestBlink:zen?Ramp(SceneTime,19.9f,21.5f,24.3f,26.8f):exitBlink*GettingUp;
    private float ZenNod=>LiveRest?restPitch:!zen?exitNod*GettingUp:.086f*Sin(zenAge*.65f)+.21f*Approach+.41f*Perch;
    private float ZenLook=>LiveRest?restLook:!zen?exitLook*GettingUp:.38f*Sin(zenAge*.59f)*(1-Approach)+.32f*Approach-.47f*Perch;
    private readonly CameraAttributesPractical cinema=new(){
        DofBlurFarEnabled=true,DofBlurNearEnabled=true,DofBlurNearTransition=.84f,DofBlurNearDistance=.4f
    };
    private void Sit(bool active,bool liveTest=false){
        if(active&&Height(location.X,location.Y)<-.19f){
            Talk(false);Say("Natte pootjes","Ga op de oever zitten.",2.5f);return;
        }
        exitWash=!active&&LiveRest?Wash:0;exitSleep=!active&&LiveRest?Doze:0;
        exitLick=!active&&LiveRest?Lick:0;exitBlink=!active&&LiveRest?Drowsy:0;
        exitLook=!active&&LiveRest?restLook:0;exitNod=!active&&LiveRest?restPitch:0;
        exitChin=!active&&LiveRest?Chin:0;
        exitStretch=!active&&LiveRest?Stretch:0;
        stagedRest=liveTest;
        if(!active){
            if(iceStar!=null)iceStar.Visible=false;
            ResetInterludes();
        }
        zen=active;zenAge=0;messageTimer=sniff=0;running=false;vel=Vector2.Zero;speed=0;
        ResetMeditation();
        if(active){
            returnTime=0;entryCam=cam.Position;entryAim=entryCam-cam.GlobalBasis.Z*arm;entryFov=cam.Fov;
            restRate=4.65f+.81f*Sin(location.X+location.Y)+.32f*Cos(tick);
            if(capturing&&!reel&&!walkTest&&!restChecked)CheckRestDirection();
            cam.Attributes=cinema;lastAim=entryAim;
            if(FixedRest){washPaw=1;strings.Stream=restTheme;strings.Play();}
            else BeginRest();
        }else{
            returnTime=1.36f;returnPos=cam.Position;returnFov=cam.Fov;returnAim=lastAim;
            cam.Attributes=null;focusReady=false;hintTimer=4;if(!demo)Save();
        }
    }
    // Interpolate around the subject instead of passing through it on opposite shots.
    private static Vector3 OrbitBlend(Vector3 a,Vector3 b,float t){
        float yawA=Atan2(a.X,a.Z),yawB=Atan2(b.X,b.Z);
        float pan=Mathf.LerpAngle(yawA,yawB,t);
        float elevation=Smooth(Atan2(a.Y,new Vector2(a.X,a.Z).Length()),Atan2(b.Y,new Vector2(b.X,b.Z).Length()),t);
        return new Vector3(Sin(pan)*Cos(elevation),Sin(elevation),Cos(pan)*Cos(elevation))*Smooth(a.Length(),b.Length(),t);
    }
    private void ZenCamera(float dt){
        if(LiveRest){FrameRest(dt);return;}
        float t=SceneTime;
        // A 68 second take, from the nose to the canopy and over the ridge.
        float close=Ramp(t,2,8.6f,13.8f,19),wide=Ramp(t,26,34,36,43);
        float sky=Ramp(t,34,44,47,56),distant=Ramp(t,44,55,58,68);
        float tucked=Ramp(t,54.8f,60.9f,63.8f,68f);
        float a=angle+1.12f+1.32f*Ease(0,8,t)+.27f*Ease(8,15,t)+1.16f*Ease(15,24,t)
            +1.11f*Ease(24,35,t)+.88f*Ease(35,47,t)+1.15f*Ease(47,59,t)+.3931853f*Ease(59,68,t);
        float size=Featured.Size;
        float len=(4.45f-2.27f*close+4.32f*wide-1.11f*Perch)*size;
        len=Smooth(len+19.2f*distant,.33f,sky);
        var aim=actor.Position+Vector3.Up*(size*(.83f+.35f*wide)+1.62f*distant);
        aim=aim.Lerp(head.GlobalPosition+Vector3.Up*(.082f+.103f*Perch),close*.96f+Perch*.8f);
        float elevation=(.74f-.65f*close+.13f*Sin(t*Tau/17))*size+4.48f*wide+14.76f*sky+8.13f*distant;
        var offset=new Vector3(Sin(a)*len,elevation,Cos(a)*len);
        aim=aim.Lerp(head.GlobalPosition+Vector3.Up*.058f,tucked*.69f);
        offset=offset.Lerp(new Vector3(Sin(angle+2.21f)*2.63f,.19f,Cos(angle+2.21f)*2.63f)*size,tucked);
        float intro=Ease(0,2.7f,zenAge);
        aim=entryAim.Lerp(aim,intro);lastAim=aim;
        var pos=aim+OrbitBlend(entryCam-entryAim,offset,intro);
        pos.Y=Max(pos.Y,Max(0,Height(pos.X,pos.Z))+.27f);
        cam.Position=pos;cam.LookAt(aim);
        cam.Fov=Smooth(entryFov,42-6*close+8*wide+11*sky+6*distant,intro);
        float focal=pos.DistanceTo(head.GlobalPosition);
        cinema.DofBlurFarDistance=focal+.37f+.81f*(1-close);
        cinema.DofBlurFarTransition=2.1f+5*(1-close);
        cinema.DofBlurNearDistance=Max(.05f,focal-.72f-2.8f*(1-close));
        cinema.DofBlurAmount=intro*(.19f+.23f*close-.15f*wide)*(1-Max(sky,distant))*(DetailLevel==0?.41f:1);
    }
    private Node3D mouse=null!,bird=null!,moth=null!,burrow=null!;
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
    private Node3D FieldMouse(){
        var animal=Group(land);
        const string c="755144";
        Shape(animal,c,new(0,.15f,0),new(.146f,.158f,.222f));
        Shape(animal,"f7dbb2",new(0,.104f,-.062f),new(.124f,.097f,.17f));
        Shape(animal,c,new(0,.204f,-.187f),new(.128f,.117f,.149f));
        Shape(animal,"302026",new(0,.189f,-.325f),new(.026f,.019f,.028f));
        for(int s=-1;s<2;s+=2){
            Shape(animal,c,new(.075f*s,.317f,-.16f),new(.054f,.055f,.043f)).Rotation=new(-.31f,0,-.28f*s);
            Shape(animal,"d48f71",new(.076f*s,.317f,-.183f),new(.034f,.041f,.029f)).Rotation=new(-.31f,0,-.28f*s);
            Shape(animal,"291b1c",new(.089f*s,.232f,-.275f),new(.026f,.028f,.026f));
            Shape(animal,"ffffed",new(.098f*s,.246f,-.295f),Vector3.One*.0065f);
            Shape(animal,c,new(.1f*s,.06f,.091f),new(.064f,.078f,.143f));
            Shape(animal,"c99976",new(.064f*s,.039f,-.116f),new(.047f,.045f,.084f));
        }
        Shape(animal,"db9687",new(0,.055f,.293f),new(.013f,.013f,.157f));
        var skin=new System.Collections.Generic.List<Marking>();
        foreach(var child in animal.GetChildren())
            if(child is MeshInstance3D { MaterialOverride: StandardMaterial3D material } part)
                skin.Add(new Marking(0,part.Transform,material.AlbedoColor));
        wildlifeCoats.Add(new(animal,Pile.Mouse,skin,[Transform3D.Identity]));
        return animal;
    }
    private void CreateVisitors(){
        wildlifeCoats.Clear();
        pebble??=new SphereMesh{Radius=1,Height=2,RadialSegments=10,Rings=6};
        flight=bolt=0;escape=Vector2.Zero;
        mouse=FieldMouse();burrow=Group(land);
        Shape(burrow,"352426",Vector3.Zero,new(.21f,.048f,.163f));
        SetupHares();
        SetupSongbird();
        SetupMoth();
        Visitors(0);
    }
    private void Flee(){
        if(bolt>0)return;
        var dir=(Spot(2)-location).Normalized();
        escape=(dir==Vector2.Zero?Forward(angle):dir)*2.85f;
        bolt=5;Foley("mouse");
    }
    private Vector3 GroundAt(Vector2 p,float h)=>XZ(p,Height(p.X,p.Y)+h);
    private void Visitors(float dt){
        bolt=Max(0,bolt-dt);
        float t=5-bolt,u=Ease(.29f,1.47f,t);
        var p=Spot(2)+escape*u+new Vector2(-escape.Y,escape.X)*(.097f*Sin(9*u));
        float vanish=Ramp(t,1.34f,1.5f,4.62f,4.98f);
        mouse.Position=GroundAt(p,bolt>0?.128f*Abs(Sin(PI*6*u)):.012f);
        mouse.Rotation=new(.09f*Sin(tick*6),bolt>0?Atan2(-escape.X,-escape.Y):2.32f+.48f*Sin(tick*2),0);
        mouse.Scale=Vector3.One*(1.09f-1.085f*vanish);
        burrow.Position=GroundAt(Spot(2)+escape,.016f);burrow.Visible=bolt>0;
        if(t>4.62f)mouse.Position=GroundAt(Spot(2),.012f);
        if(bolt<=0&&Shelter>.15f){
            float hide=Ease(.15f,.84f,Shelter);
            mouse.Position-=Vector3.Up*(.38f*hide);
            burrow.Position=GroundAt(Spot(2),.016f);
            burrow.Visible=true;
        }
        UpdateHares(dt);
        UpdateSongbird(dt);
        UpdateMoth(dt);
        ObserveRest();
    }
    private Vector3 VisitorPosition(float x,float y,float z)=>actor.GlobalPosition+new Basis(Vector3.Up,angle)*new Vector3(x,y,z);
}
