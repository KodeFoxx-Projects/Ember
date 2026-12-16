using Godot;
using System;
namespace kf.ember.game;

// A repeatable contact sheet for comparing Vulkan and Metal. Reuse each
// chamber seed at both quality levels and leave all player saves alone.
public partial class Valley
{
    private bool landscapeTest;
    private int landscapeFrame;
    private float entryDistance;
    private (Transform3D View,float Fov) lowDoor,lowCall;
    private void LandscapeFrame(){
        hud.Visible=shade.Visible=false;
        int n=landscapeFrame++;
        if(n==0){Command(Key.Enter);return;}
        const int length=24;
        int visit=(n-1)/length,step=(n-1)%length;
        if(visit<RegionCount*6){
            int island=visit/6,variant=visit/2%3;
            string label=$"{island}-{variant}-{(visit%2==0?"low":"high")}";
            void Pair(string scene,ref (Transform3D View,float Fov) low){
                if(visit%2==0)low=(cam.Transform,cam.Fov);
                else RequireProfile(cam.Transform.IsEqualApprox(low.View)&&MathF.Abs(cam.Fov-low.Fov)<.01f,
                    $"camera mismatch at {scene}-{label}");
                Shot(scene+"-"+label);
            }
            switch(step){
                case 0:
                    quality=visit%2==0?0:2;Resolution();
                    if(visit%6==0)Enter(island);
                    trialVisit=variant;
                    Descend();
                    RequireProfile(Underground&&caveSeed==4121+island+97*variant,"paired cave seed");
                    break;
                case 8:
                    Pair("door",ref lowDoor);
                    entryDistance=distance;
                    float z=10,x=TunnelX(z);
                    SetDoorPose(new(x,z),MathF.Atan2(x-CaveWaterSource.X,z-CaveWaterSource.Z));
                    distance=3.1f;pitch=.21f;
                    Camera(1);CaveCamera();
                    Command(Key.T);
                    for(int i=0;i<10;i++)BelowStep(.05f);
                    RequireProfile(echoRadius>0&&voice.Bus==CaveBus,"call "+label);
                    break;
                case 19:
                    if(island==2){
                        var eye=new Vector2(cam.Position.X,cam.Position.Z);
                        var closest=Geometry2D.GetClosestPointToSegment(IceFan,location,eye);
                        RequireProfile(closest.DistanceTo(IceFan)>=IceFanClearance-.01f,"ice fan blocks camera "+label);
                    }
                    Pair("call",ref lowCall);break;
                case length-1:
                    // The close view of the call must not change the next entrance.
                    distance=entryDistance;
                    ReturnOutside();
                    RequireProfile(!Underground&&echoRadius<0&&voice.Bus==SfxBus&&land.Visible,"leave "+label);
                    break;
            }
            return;
        }

        int snowFrame=n-1-RegionCount*6*length;
        bool night=snowFrame>=120;
        string time=night?"night":"day";
        switch(snowFrame%120){
            case 0:
                Enter(2);forecast=2;forecastAge=49;
                weatherClock=night?0:SolarDay*.5f;WeatherStep(0);
                break;
            case 20:
                RequireProfile(Snow==1&&Rain<.32f&&(Nightfall>.5f)==night,"light snow "+time);
                Shot(time+"-light");forecastAge=6;break;
            case 40:
                RequireProfile(Snow==1&&Rain>.9f,"squall");
                Shot(time+"-snow");break;
            case 46:
                Shot(time+"-drift");ChangeForecast(-1);forecastAge=2.2f;break;
            case 64:
                RequireProfile(Snow is >.25f and <.75f,"melting snow");
                Shot(time+"-sleet");forecastAge=ForecastBlend;break;
            case 84:
                RequireProfile(Snow==0&&Rain>.9f,"rain");
                Shot(time+"-rain");
                forecast=2;forecastAge=6;WeatherStep(0);
                Command(Key.X);StageRest(Moment.Snowflake,.47f);break;
            case 103:
                RequireProfile(iceStar!=null&&iceStar.Visible&&iceStar.Position.DistanceTo(Nose)<.095f,"snow crystal landing");
                Shot(time+"-nose");Command(Key.X);break;
            case 119:
                if(!night)break;
                GD.Print("Ember test: 30 cave visits, calls, snow and rain by day and night OK.");
                Finish();break;
        }
    }
}
