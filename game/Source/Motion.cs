using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private Vector2 pounceStart;
    private float coil, launch, impact, swim, gait, sprint, lean, arm, zoom, focusHeight, basisYaw;
    private Vector2 lastKeys,lead;
    private bool focusReady;
    private static float Ease(float a,float b,float t){
        float u=Math.Clamp((t-a)/(b-a),0,1);
        return u*u*(3-2*u);
    }
    private static float Ramp(float t,float a,float b,float c,float d)=>Ease(a,b,t)*(1-Ease(c,d,t));
    private static float Damp(float rate,float dt)=>1-Exp(-rate*dt);
    private static Vector2 Forward(float a)=>new(-Sin(a),-Cos(a));
    private static Vector3 XZ(Vector2 p,float y=0)=>new(p.X,y,p.Y);
    private static void Rig(Node3D node,int kind)=>((MeshInstance3D)node).SetInstanceShaderParameter("rig",kind);
    private static void Bend(Node3D node,Vector4 value)=>((MeshInstance3D)node).SetInstanceShaderParameter("bend",value);
    private void ResetMotion(){
        launch=coil=impact=swim=gait=sprint=lean=0;
        lastKeys=lead=Vector2.Zero;focusReady=false;zoom=distance;
    }
    private void ZoomBy(float by){
        distance=Math.Clamp(distance+by,photo?1.38f:1.9f,12f);
    }
    private void Camera(float dt){
        if(zen){ZenCamera(dt);return;}
        bool snap=!focusReady||dt>=1;
        float size=.43f+.57f*Featured.Size;
        zoom=Smooth(zoom,distance,snap?1:Damp(10,dt));
        float close=Ease(1.9f,5.25f,zoom);
        var aim=actor.Position;
        aim.Y+=(photo?.86f:1.09f+.45f*close)*(.3f+.7f*Featured.Size)-(photo?0:.65f*lift);
        focusHeight=Smooth(focusHeight,aim.Y,snap||photo?1:Damp(8,dt));
        aim.Y=focusHeight;
        lead=lead.Lerp(photo?Vector2.Zero:vel*.105f,snap?1:Damp(4.2f,dt));
        aim+=XZ(lead)*close;
        Vector3 back=new(Sin(yaw)*Cos(pitch),Sin(pitch),Cos(yaw)*Cos(pitch));
        float length=zoom*size;
        var axis=new Vector2(back.X,back.Z);
        foreach(var t in obstacles){
            var v=new Vector2(t.X-aim.X,t.Y-aim.Z);
            var d=axis.Dot(v)/Max(.001f,axis.LengthSquared());
            if(d<1.38f||d>length+.5f)continue;
            float clear=Ease(t.Z+.04f,t.Z+.59f,(v-axis*d).Length());
            length=Smooth(Max(1.32f,d-t.Z-.13f),length,clear);
        }
        arm=Smooth(arm,length,snap?1:Damp(length<arm?14:6,dt));focusReady=true;
        var goal=aim+back*arm;
        if(!photo&&!demo&&orbit<=0&&act>0&&action is >=0 and <=3 or 5){
            float time=(picking!=null?pickDuration:1.6f)-act;
            float w=Ease(0,.54f,time)*Ease(0,.41f,act);
            float sign=Mathf.AngleDifference(angle,yaw)<0?-1:1;
            float side=angle+sign*(action==2?1.13f:1.38f);
            var toward=Forward(angle);
            float reach=action==2?1.44f:.57f;
            var center=actor.Position-Vector3.Up*lift+XZ(toward*reach,action==2?.91f:picking?.Tree==true?1.04f:.72f);
            float radius=action==2?5.17f:(picking?.Tree==true?4.44f:3.85f)*size;
            var profile=center+new Vector3(Sin(side)*radius,action==2?1.46f:.72f,Cos(side)*radius);
            goal=goal.Lerp(profile,w);aim=aim.Lerp(center,w);
        }
        goal.Y=Max(goal.Y,Max(.04f,Height(goal.X,goal.Z))+.26f);
        cam.Position=goal;cam.LookAt(aim);
        cam.Fov=Smooth(cam.Fov,photo?48:53+speed*.97f,Damp(4,dt));
    }
    private void Move(float dt)=>MoveInput(dt,Down);
    private void MoveInput(float dt,Func<Key,bool> held){
        bool rotate=photo||wasd;
        float turn=(held(Key.J)||rotate&&held(Key.Left)?1:0)-(held(Key.L)||rotate&&held(Key.Right)?1:0);
        yaw+=turn*dt*1.95f;if(turn!=0)orbit=1.65f;
        if(photo){
            pitch=Math.Clamp(pitch+((held(Key.Up)?1:0)-(held(Key.Down)?1:0))*dt,-.21f,1.15f);
            return;
        }
        Vector2 direction=new((held(Key.D)||!wasd&&held(Key.Right)?1:0)-(held(Key.A)||!wasd&&held(Key.Left)?1:0),(held(Key.S)||held(Key.Down)?1:0)-(held(Key.W)||held(Key.Up)?1:0));
        if(act>0)direction=Vector2.Zero;
        if(direction!=Vector2.Zero)rest=0;
        // Hold the original world heading while the follow camera catches up.
        if(direction!=lastKeys||orbit>0)basisYaw=yaw;
        lastKeys=direction;
        Vector2 wish=direction.Normalized().Rotated(-basisYaw);
        float rate=(toggleRun?running:held(Key.Shift))?6.75f*Condition:3.37f;
        Vector2 old=location;
        vel=vel.MoveToward(wish*rate*(1-.48f*swim),dt*(direction==Vector2.Zero?21:lift>.1f?8:18));
        if(act>0)vel=Vector2.Zero;
        if(vel.LengthSquared()>.002f){
            var desired=Atan2(-vel.X,-vel.Y);
            angle=Mathf.LerpAngle(angle,desired,Damp(12,dt));idle=0;
            if(orbit<=0&&direction!=Vector2.Zero)yaw=Mathf.LerpAngle(yaw,angle,Damp(4.2f,dt));
        }else idle+=dt;
        location=(location+vel*dt).LimitLength(43);
        if(action==2&&act>0)location=pounceStart.Lerp(Spot(2),Ease(.24f,1.12f,1.6f-act)*.78f);
        void KeepClear(Vector2 p,float r){
            if(location.DistanceSquaredTo(p)>=r*r)return;
            var delta=location-p;
            location=p+(delta.LengthSquared()<.0001f?Vector2.Down:delta.Normalized())*r;
        }
        foreach(var t in obstacles)KeepClear(new(t.X,t.Y),t.Z+.32f*Featured.Size);
        foreach(var patch in sites)KeepClear(patch.Center,patch.Tree?.76f:.64f+.76f*Featured.Size);
        KeepClear(Spot(4)-Vector2.Down*.92f,2.52f);
        speed=location.DistanceTo(old)/dt;
        if(act>0)speed=0;
        else speed=Min(6.75f,speed);
        JumpStep(dt);Proximity();
        stride+=dt*(speed*(3.92f-1.09f*sprint)+swim*3.1f)/Featured.Size;
    }
    private void JumpStep(float dt){
        impact=Max(0,impact-dt);
        if(coil>0){
            coil-=dt;
            if(coil>0)return;
            vy=launch;dt=-coil;coil=0;
        }
        if(lift==0&&vy==0)return;
        lift+=vy*dt-6.65f*dt*dt;vy-=dt*13.3f;
        if(lift<=0){
            lift=vy=0;impact=.28f;
            if(Height(location.X,location.Y)<.08f){Droplets(XZ(location));Foley("splash");}
            else if(action==2&&act>0)Scatter(places[2]);
        }
    }
    private void UpdatePose(float dt){
        var dir=Forward(angle);
        float ground=Height(location.X,location.Y),breath=Sin(tick*2.7f);
        swim=Smooth(swim,Ease(-.15f,-.79f,ground),Damp(8,dt));
        sprint=Smooth(sprint,Ease(3.41f,5.91f,speed),Damp(7,dt));
        gait=Smooth(gait,Min(speed/2.5f,1),Damp(13,dt));
        lean=Smooth(lean,Math.Clamp(Mathf.AngleDifference(yaw,angle),-1,1)*gait,Damp(6,dt));
        float sleep=rest>0?Ramp(5-rest,0,.81f,4.32f,5):0;
        float sit=Ease(0,1.18f,zenAge);
        float airPose=Ease(0,.39f,lift),run=Sin(stride),g=gait*(1-airPose);
        float crouch=coil>0?Sin(coil*PI/(launch>5.8f?.23f:.13f)):impact>0?Sin(impact/.28f*PI):0;
        float rise=TreeRise, push=TreePush,lower=Reach;
        float wave=swim*(.043f*Sin(tick*3.6f)+.014f*Sin(tick*5.2f));
        actor.Position=XZ(location,Max(-.535f,ground)+lift+wave);
        actor.Rotation=new(0,angle,0);
        var off=dir*.53f*Featured.Size;
        float slope=(Max(-.535f,Height(location.X+off.X,location.Y+off.Y))-Max(-.535f,Height(location.X-off.X,location.Y-off.Y)))/Featured.Size;
        float bodyPitch=Math.Clamp(slope*.83f,-.46f,.46f)*(1-airPose)*(1-.84f*sit)+vy*.054f*airPose
            +.14f*swim+.54f*sit+rise*.78f-.17f*push-.21f*lower+g*sprint*.109f*Cos(stride);
        float bob=.029f*g*(1-Cos(stride*2))*(1-sprint)+g*sprint*(.025f+.09f*run);
        coat.Position=new(0,-.015f+.011f*breath+bob-.369f*sleep-.114f*crouch-.097f*lower-.078f*sit+.35f*rise,
            .086f*sit-.079f*lower-.478f*rise-.082f*push);
        coat.Rotation=new(bodyPitch,0,.04f*g*run+.093f*lean);
        Bend(coat,new(lower,0,0,0));
        float sniffing=sniff>6.36f?.64f*Ramp(8-sniff,0,.29f,1.21f,1.64f):0;
        float bite=Chew, bark=calling>0?Sin(PI*calling/.87f):0;
        float neck=Max(sniffing,lower);
        float plea=Ramp(2.8f-whine,0,.45f,2,2.8f);
        float nod=.039f*breath-.77f*neck-.47f*sleep-.34f*bodyPitch+.055f*run*g+.11f*bite+.27f*bark-.33f*rise;
        float lookAt=(-.13f+.27f*Sin(tick*1.51f))*(1-gait)*(1-sleep)*(1-neck)*(1-rise)+1.2f*sleep;
        head.Rotation=new(nod+.34f*plea+sit*(ZenNod-.29f),Smooth(lookAt,ZenLook,sit)+bark*.12f+(picking?.Tree==true?-.42f*lower*pickSide:0), .046f*Sin(tick*1.25f)+.128f*bark+.26f*plea);
        head.Position=new(0,1.085f-.267f*neck-.23f*sleep+.018f*bite,-.656f-.045f*neck);
        Bend(head,new(.063f*bite+.066f*bark,0,0,0));
        ears[0].Rotation=new(-.41f*sprint-.62f*plea,0,.06f+.24f*Pow(Max(0,Sin(tick*3.51f)),16)+.14f*bark);
        ears[1].Rotation=new(-.41f*sprint-.62f*plea,0,-.04f-.2f*Pow(Max(0,Sin(tick*2.33f)),12));
        bool fire=Featured.Id=="fire";
        tail.Scale=Vector3.One*(fire?.85f:1);
        float curl=Max(sleep,sit);
        tail.Rotation=new((fire?.15f:-.071f)-.15f*g-.28f*swim+.06f*breath+.092f*run*g-.53f*sit-.99f*rise,
            .19f*(1-g)+.12f*Sin(tick*1.91f)+.17f*run*g-.32f*lean+curl*1.31f,0);
        Bend(tail,new(.15f*Sin(tick*1.46f)+.31f*g*Sin(stride-1)-lean*.39f+curl*1.67f,.042f+.036f*g,tick*3.8f+stride*.27f,.071f*airPose+.05f*g*Sin(stride-1)));
        for(int i=0;i<4;i++){
            bool fore=i<2;
            float side=i%2==0?-1:1;
            float walk=stride+(i is 0 or 3?0:PI),bound=stride+(fore?0:PI)+side*.37f;
            float swing=Smooth(Sin(walk),Sin(bound),sprint);
            float swingUp=Smooth(Max(0,Cos(walk)),Max(0,Cos(bound)),sprint);
            float step=-(.266f+.163f*sprint)*g*swing;
            float tuck=Max(0,1-Abs(vy)/5.8f)*airPose;
            float up=g*swingUp*(.172f+.099f*sprint)+.127f*tuck+.052f*airPose;
            step+=airPose*(fore?-.32f:.34f)+tuck*(fore?.49f:-.47f);
            if(fore){
                step+=sleep*.47f+.12f*sit-.28f*rise-.139f*push;
                up+=rise*.24f+.064f*push;
                if(action==3&&act>0)up+=Max(0,Sin(act*19+side*1.57f))*.25f*lower;
            }else step-=.31f*sleep+.32f*sit;
            var hip=new Vector3(.148f*side,.674f,fore?-.386f:.332f);
            feet[i].Position=hip;feet[i].Rotation=Vector3.Zero;
            var paw=coat.ToGlobal(hip+new Vector3(0,-.674f,step));
            float floor=(Height(paw.X,paw.Z)-paw.Y+lift)/actor.Scale.Y;
            float adjustment=Math.Clamp(floor,-.18f,.39f)*(1-swim)*(1-airPose);
            if(fore)adjustment*=1-rise;
            if(!fore&&rise>0){
                float floorHeight=(Height(location.X-dir.X*.29f*Featured.Size,location.Y-dir.Y*.29f*Featured.Size)-actor.Position.Y)/actor.Scale.Y;
                var floorContact=coat.Transform.AffineInverse()*new Vector3(hip.X,.076f+floorHeight,.29f);
                step=Smooth(step,floorContact.Z-hip.Z-.04f,rise);
                up=Smooth(up,floorContact.Y-hip.Y+.621f,rise);
                adjustment*=1-rise;
            }
            if(fore&&rise>0){
                // Plant each front paw on the moving bark in body-local space.
                float h=1.02f+.061f*side+.046f*push;
                float z=-1.12f+.169f/Featured.Size+h*TreeSway;
                var contact=coat.Transform.AffineInverse()*new Vector3(hip.X,h,z);
                step=Smooth(step,contact.Z-hip.Z+.036f,rise);
                up=Smooth(up,contact.Y-hip.Y+.621f,rise);
            }
            float bend=up*.52f+Max(0,adjustment)*.57f+.06f*swingUp*g+.126f*crouch;
            Bend(feet[i],new(up+adjustment,step,.054f*Abs(step),(fore?1:-1)*bend));
        }
    }
}
