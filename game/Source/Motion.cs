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
    private static readonly StringName RigParam=new("rig");
    private readonly Vector4[] partBend=new Vector4[7],pawPoses=new Vector4[4];
    private static void Rig(Node3D node,int kind)=>((MeshInstance3D)node).SetInstanceShaderParameter(RigParam,kind);
    private void Bend(Node3D node,Vector4 value){
        ((MeshInstance3D)node).SetInstanceShaderParameter(FurBend,value);
        if(ReferenceEquals(node,coat))partBend[0]=value;
        else if(ReferenceEquals(node,head))partBend[1]=value;
        else if(ReferenceEquals(node,tail))partBend[2]=value;
        else for(int i=0;i<4;i++)if(ReferenceEquals(node,feet[i])){partBend[3+i]=value;break;}
    }
    private float brush,drenched,shake,greetingTime,greetingBlend;
    private bool met;
    private int friends;
    internal bool Meeting=>greetingBlend>.15f&&!demo;
    internal bool FriendHere=>(friends&(1<<world))!=0;
    private float EyeHeight=>.051f*(Featured.Id=="red"?.845f:Featured.Id=="gray"?.88f:1f);
    private static float Blink(float t){
        float at=Mathf.PosMod(t,11.31f);
        return Max(Ramp(at,2.52f,2.61f,2.65f,2.79f),
            Max(Ramp(at,6.11f,6.19f,6.23f,6.36f),Ramp(at,6.49f,6.55f,6.57f,6.69f)));
    }
    private void ResetMotion(){
        returnTime=0;Array.Clear(planted);brush=drenched=shake=greetingBlend=greetingTime=0;met=false;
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
        // The tall plume otherwise masks the ears and the route directly ahead.
        // Shift the chase camera only, preserving the player's movement basis.
        float plume=Featured.Id=="fire"&&!photo?Ease(.47f,.93f,Cos(angle-yaw)):0;
        float followYaw=yaw+.295f*plume,followPitch=pitch+.121f*plume;
        Vector3 back=new(Sin(followYaw)*Cos(followPitch),Sin(followPitch),Cos(followYaw)*Cos(followPitch));
        float length=zoom*size;
        var axis=new Vector2(back.X,back.Z);
        if(!Underground)foreach(var t in length<=15?cameraGrid.Near(aim.X,aim.Z):obstacles){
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
        if(greetingBlend>0&&!photo&&closestRoe!=null){
            Vector3 deerCenter=NearestDeer,foxCenter=actor.Position+Vector3.Up*Featured.Size*.89f;
            Vector3 center=foxCenter.Lerp(deerCenter,.47f);
            var toward=(deerCenter-foxCenter);toward.Y=0;
            var side=toward.Normalized().Cross(Vector3.Up);
            float pushIn=Ease(.25f,3.8f,greetingTime);
            var profile=center+side*(4.08f-1.42f*pushIn)+Vector3.Up*(.75f-.54f*pushIn);
            aim=aim.Lerp(center,greetingBlend);goal=goal.Lerp(profile,greetingBlend);
        }
        float fov=photo?48:53+speed*.97f;
        if(returnTime>0){
            returnTime=Max(0,returnTime-dt);
            float blend=1-Ease(0,1.36f,returnTime);
            var offset=OrbitBlend(returnPos-returnAim,goal-aim,blend);
            aim=returnAim.Lerp(aim,blend);goal=aim+offset;
            fov=Smooth(returnFov,fov,blend);
        }
        goal.Y=Max(goal.Y,Max(.04f,Height(goal.X,goal.Z))+.26f);
        cam.Position=goal;cam.LookAt(aim);
        cam.Fov=Smooth(cam.Fov,fov,returnTime>0?1:Damp(4,dt));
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
        Vector2 kbDir=new((held(Key.D)||!wasd&&held(Key.Right)?1:0)-(held(Key.A)||!wasd&&held(Key.Left)?1:0),(held(Key.S)||held(Key.Down)?1:0)-(held(Key.W)||held(Key.Up)?1:0));
        if(kbDir.LengthSquared()>1)kbDir=kbDir.Normalized();
        Vector2 direction=kbDir.LengthSquared()>.01f?kbDir:padMove;
        if(act>0||threshold)direction=Vector2.Zero;
        if(direction!=Vector2.Zero)rest=0;
        // Hold the original world heading while the follow camera catches up.
        // A slightly noisy analog stick must not feed the camera's own rotation
        // back into the desired direction while strafing.
        if(direction==Vector2.Zero||lastKeys==Vector2.Zero||orbit>0||
            kbDir!=Vector2.Zero&&direction!=lastKeys)basisYaw=yaw;
        lastKeys=direction;
        Vector2 wish=direction.LimitLength(1).Rotated(-basisYaw);
        float rate=(toggleRun?running:(held(Key.Shift)||padSprint))?6.75f*Condition:3.37f;
        Vector2 old=location;
        vel=vel.MoveToward(wish*rate*(1-.48f*swim),dt*(direction==Vector2.Zero?21:lift>.1f?8:18));
        if(act>0)vel=Vector2.Zero;
        if(vel.LengthSquared()>.002f){
            var desired=Atan2(-vel.X,-vel.Y);
            angle=Mathf.LerpAngle(angle,desired,Damp(12,dt));idle=0;
            if(orbit<=0&&direction!=Vector2.Zero)yaw=Mathf.LerpAngle(yaw,angle,Damp(4.2f,dt));
        }else idle+=dt;
        location+=vel*dt;
        location=location.LimitLength(Boundary(Atan2(location.Y,location.X)));
        if(doorway>=0)location=location.MoveToward(Gate(passages[doorway]),dt*2);
        if(action==2&&act>0)location=pounceStart.Lerp(Spot(2),Ease(.24f,1.12f,1.6f-act)*.78f);
        void KeepClear(Vector2 p,float r){
            if(location.DistanceSquaredTo(p)>=r*r)return;
            var delta=location-p;
            location=p+(delta.LengthSquared()<.0001f?Vector2.Down:delta.Normalized())*r;
        }
        if(Underground){
            location=Confine(location,1.42f);
            for(int i=1;i<=4;i++)KeepClear(Below(i),1.04f);
            if(EchoChamber)foreach(var bell in bellSites)KeepClear(bell,.81f);
            location=Confine(location,1.42f);
        }else{
        foreach(var t in groundGrid.Near(location.X,location.Y))KeepClear(new(t.X,t.Y),t.Z+.32f*Featured.Size);
        foreach(var patch in sites)KeepClear(patch.Center,patch.Tree?.76f:.64f+.76f*Featured.Size);
        KeepClear(Spot(4)-Vector2.Down*.92f,2.52f);
            var mouth=Cairn(5);
            KeepClear(mouth+mouth.Normalized()*.76f,1.66f);
        }
        speed=location.DistanceTo(old)/dt;
        if(act>0)speed=0;
        else speed=Min(6.75f,speed);
        JumpStep(dt);if(!Underground)Proximity();
        stride+=dt*(speed*(3.92f-1.09f*sprint)+swim*3.1f)/Featured.Size;
    }
    private void JumpStep(float dt){
        impact=Max(0,impact-dt);
        if(coil>0){
            coil-=dt;
            if(coil>0)return;
            vy=launch;dt=-coil;coil=0;
            if(dt==0)return;
        }
        if(lift==0&&vy==0)return;
        lift+=vy*dt-6.65f*dt*dt;vy-=dt*13.3f;
        if(lift<=0){
            lift=vy=0;impact=.28f;
            PulsePad(.12f,.05f,.08f);
            float floor=Height(location.X,location.Y);
            if(floor<.08f){Droplets(XZ(location));Foley("splash");lastFootfall=tick;}
            else{
                Footfall(XZ(location,floor),0,true);
                if(action==2&&act>0)Scatter(places[2]);
            }
        }
    }
    private void Greeting(float dt){
        if(dt<=0)return;
        if(greetingTime>0&&closestRoe!=null&&!demo&&(closestRoe.Invite>0||DeerGreeting)&&
            speed<.9f&&coil<=0&&lift<=0&&!zen&&act<=0&&orbit<=0){
            greetingTime+=dt;
            angle=Mathf.LerpAngle(angle,Atan2(location.X-NearestDeer.X,location.Y-NearestDeer.Z),Damp(5,dt));
            greetingBlend=Ease(0,1.22f,greetingTime);
            if(DeerGreeting){
                greetingBlend*=Ease(0,1.04f,closestRoe.Greet);
                if(!met&&closestRoe.Greet<2.1f){
                    met=true;ContentedPurr(.78f);DiscoverNote("deer",FriendHere);
                    if(!FriendHere){
                        friends|=1<<world;Save();Chime(5);PulsePad(.16f,.1f,.15f);
                        Say("Neus aan neus","Een nieuwe ontmoeting in je dagboek.",5);
                    }
                }
            }
        }else{
            if(greetingTime>0&&closestRoe!=null){
                closestRoe.Invite=closestRoe.Greet=0;
                greetingTime=0;
            }
            greetingBlend=Max(0,greetingBlend-dt*2.18f);
            if(greetingBlend==0)met=false;
        }
    }
    private void UpdatePose(float dt){
        if(LiveRest)DirectRest(dt);
        Greeting(dt);
        float bow=DeerGreeting?Ramp(3.55f-closestRoe!.Greet,.12f,.73f,1.01f,1.77f)*greetingBlend:0;
        var dir=Forward(angle);
        float ground=Height(location.X,location.Y),breath=GuidedBreath?2*breathWave-1:Sin(tick*2.7f);
        swim=Smooth(swim,Ease(-.15f,-.79f,ground),Damp(8,dt));
        sprint=Smooth(sprint,Ease(3.41f,5.91f,speed),Damp(7,dt));
        gait=Smooth(gait,Min(speed/2.5f,1),Damp(13,dt));
        lean=Smooth(lean,Math.Clamp(Mathf.AngleDifference(yaw,angle),-1,1)*gait,Damp(6,dt));
        brush=Smooth(brush,lean,Damp(3.8f,dt));
        float breeze=Breeze*Sin(tick*3.47f+location.Y)*WindDir.Dot(dir.Orthogonal());
        if(swim>.59f)drenched=1;
        if(dt>0&&drenched>0&&ground>.12f&&lift<=0&&act==0&&!zen){
            drenched=0;shake=.89f;Droplets(actor.Position+Vector3.Up*.72f*Featured.Size,true);Foley("splash");
        }
        ShakePowder(dt);
        shake=Max(0,shake-dt);
        float drying=Ramp(.89f-shake,0,.1f,.58f,.89f);
        float twist=Sin(shake*33)*drying;
        float sleep=rest>0?Ramp(5-rest,0,.81f,4.32f,5):Doze;
        float sit=zen?Ease(0,1.18f,zenAge):Ease(.71f,1.36f,returnTime)*(1-gait);
        float stretch=Stretch;
        bow=Max(bow,stretch);
        sit*=(1-sleep)*(1-stretch);
        float airPose=Ease(0,.39f,lift),run=Sin(stride),g=gait*(1-airPose);
        float crouch=coil>0?Sin(coil*PI/(launch>5.8f?.23f:.13f)):impact>0?Sin(impact/.28f*PI):0;
        float rise=TreeRise, push=TreePush,lower=Reach;
        float wave=swim*(.043f*Sin(tick*3.6f)+.014f*Sin(tick*5.2f));
        actor.Position=XZ(location,Max(-.535f,ground)+lift+wave);
        actor.Rotation=new(0,angle,0);
        var off=dir*.53f*Featured.Size;
        float slope=(Max(-.535f,Height(location.X+off.X,location.Y+off.Y))-Max(-.535f,Height(location.X-off.X,location.Y-off.Y)))/Featured.Size;
        float bodyPitch=Math.Clamp(slope*.83f,-.46f,.46f)*(1-airPose)*(1-.84f*sit)+vy*.054f*airPose
            -.235f*bow+.14f*swim+.54f*sit+rise*.78f-.17f*push-.21f*lower+g*sprint*.109f*Cos(stride);
        float bob=.029f*g*(1-Cos(stride*2))*(1-sprint)+g*sprint*(.025f+.09f*run);
        coat.Position=new(0,-.015f+.011f*breath+bob-.369f*sleep-.114f*crouch-.097f*lower-.078f*sit+.35f*rise-.091f*bow,
            .086f*sit-.079f*lower-.478f*rise-.082f*push);
        coat.Rotation=new(bodyPitch,twist*.09f,.04f*g*run+.093f*lean+twist*.132f);
        Bend(coat,new(lower,0,0,0));
        float sniffing=sniff>6.36f?.64f*Ramp(8-sniff,0,.29f,1.21f,1.64f):0;
        float bite=Chew, bark=CallGesture;
        float neck=Max(sniffing,lower);
        float plea=Ramp(2.8f-whine,0,.45f,2,2.8f);
        float nod=.039f*breath-.77f*neck-.47f*sleep-.34f*bodyPitch+.055f*run*g+.11f*bite+.27f*bark-.33f*rise;
        float lookAt=(-.13f+.27f*Sin(tick*1.51f))*(1-gait)*(1-sleep)*(1-neck)*(1-rise)+1.2f*sleep;
        float chin=Chin,stir=Stir;
        lookAt-=1.2f*chin+.18f*stir*earSide;
        nod+=.20f*chin+.074f*stir;
        lookAt*=1-greetingBlend;
        nod+=.122f*greetingBlend+.058f*bow;
        head.Rotation=new(nod+.34f*plea+sit*(ZenNod-.29f),Smooth(lookAt,ZenLook,sit)+.42f*drying*Sin(shake*33-.79f)+bark*.12f+(picking?.Tree==true?-.42f*lower*pickSide:0), .046f*Sin(tick*1.25f)+.128f*bark+.26f*plea+.19f*greetingBlend*Sin(greetingTime*1.72f)+twist*.26f);
        head.Position=new(0,1.085f-.267f*neck-.23f*sleep+.018f*bite-.125f*chin+.036f*stir,-.656f-.045f*neck-.129f*chin);
        if(Wash>0){
            int side=washPaw==1?1:-1;
            head.Rotation=head.Rotation.Lerp(new(-1.21f-.13f*Lick,-.24f*side,.16f*side),Wash);
            head.Position+=new Vector3(.084f*side,-.21f,.086f)*Wash;
        }
        if(tongue!=null)tongue.Visible=Wash>.83f&&Lick>.09f;
        float blink=Max(Max(sleep,Max(drying,Rain*.46f)),Max(Blink(tick),.85f*bow));
        blink=Max(blink,Max(Drowsy,.83f*Wash));
        float peek=zen&&BirdLanded?Ramp(SceneTime,23.12f,23.54f,24.16f,24.82f):0;
        Bend(head,new(.063f*bite+.066f*bark+.058f*Lick,
            blink*(1-.89f*peek)*(earSide<0?1-.83f*stir:1),EyeHeight,blink*(earSide>0?1-.83f*stir:1)));
        ears[0].Rotation=new(-.41f*sprint-.62f*plea-.25f*drying-.19f*Rain+.087f*breeze,.36f*lookAt+.2f*greetingBlend,.06f+.24f*Pow(Max(0,Sin(tick*3.51f)),16)+.14f*bark);
        ears[1].Rotation=new(-.41f*sprint-.62f*plea-.19f*drying-.23f*Rain+.073f*breeze,.34f*lookAt-.15f*greetingBlend,-.04f-.2f*Pow(Max(0,Sin(tick*2.33f)),12));
        bool fire=Featured.Id=="fire";
        tail.Scale=Vector3.One*(fire?.85f:1);
        float curl=Max(sleep,sit);
        tail.Rotation=new((fire?.15f:-.071f)-.15f*g-.28f*swim+.06f*breath+.092f*run*g-.53f*sit-.99f*rise-.25f*bow,
            .19f*(1-g)-(fire?.33f:0)+.12f*Sin(tick*1.91f)+.17f*run*g-.32f*brush+.097f*breeze+curl*(fire?1.64f:1.31f)+.3f*greetingBlend*Sin(tick*9)+.16f*twist,0);
        Bend(tail,new(.15f*Sin(tick*1.46f)+.31f*g*Sin(stride-1)-brush*.39f+curl*1.67f+.48f*greetingBlend*Sin(tick*9-1.25f),.042f+.036f*g,tick*3.8f+stride*.27f,.071f*airPose+.05f*g*Sin(stride-1)));
        if(LiveRest){RestGestures(sit);FloatSnowflake();}
        // The fox eases both ears apart as the robin flares above the brow.
        // Keep the longest ears clear of the primaries during the launch too.
        if(Perch>.72f){
            float room=Ease(.72f,.96f,Perch);
            float spread=Featured.Id=="fennec"?.34f:.19f;
            for(int i=0;i<2;i++)ears[i].Rotation+=new Vector3(.28f,0,(1-2*i)*spread)*room;
        }
        PlacePaws(sleep,sit,rise,push,lower,airPose,bow,dt);
    }
}
