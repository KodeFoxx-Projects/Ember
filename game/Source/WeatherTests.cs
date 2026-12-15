using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private void CheckClimate(){
        static void Check(bool success,string what){
            if(!success)throw new InvalidOperationException("Climate test: "+what);
        }
        // Exercise the regular, unscripted game even in a reproducible capture.
        // Sample both sides of solar midnight and vary the launch seed.
        for(int zone=0;zone<5;zone++){
            float earliest=SolarDay,latest=0;
            bool nextDayDiffers=false;
            for(uint seed=1;seed<=5;seed++){
                float first=-1;
                WeatherFront last=default;
                for(int day=0;day<2;day++){
                    float peak=0,start=-1;
                    for(float second=0;second<SolarDay;second+=.5f){
                        float t=day*SolarDay+second;
                        var orbit=Vector2.FromAngle(Tau*t/SolarDay+(zone==2?PI:0));
                        var sky=LocalWeather(t,zone,seed,orbit);
                        Check(sky.Amount is >=0 and <=1&&sky.Cloud is >=0 and <=1,"range");
                        Check(sky.Ice==(zone==2?1:0),"snow region");
                        if(t>0)Check(Abs(last.Amount-sky.Amount)<.19f&&Abs(last.Cloud-sky.Cloud)<.13f,"seam");
                        if(sky.Cloud>.4f&&start<0)start=second;
                        peak=Max(peak,sky.Amount);
                        last=sky;
                    }
                    if(zone==2)Check(peak>.69f,"polar squall");
                    if(day==0){first=start;Check(first>=0,"opening");}
                    else if(start!=first)nextDayDiffers=true;
                }
                earliest=Min(first,earliest);latest=Max(first,latest);
            }
            Check(latest-earliest>1,"different launch times");
            Check(nextDayDiffers,"different days");
        }
        // A missing tree must never count as a successful arrival. Validate one
        // genuine route against this world's geometry without moving a live animal.
        var open=SeekCover(new(1000,1000),.4f,null);
        Check(!open.Active&&open.Patience>0,"retry when exposed");
        bool reached=false;
        foreach(var trunk in forest){
            var from=trunk+2.42f*WindDir;
            if(!FreeMeadow(from))continue;
            var refuge=SeekCover(from,.4f,null);
            if(!refuge.Active)continue;
            Check(RefugePath(from,refuge.Goal)&&refuge.Arrived(refuge.Goal),"dry landing");
            float saved=Shelter;
            try{
                var other=refuge;
                Shelter=.28f;
                FindRefuge(ref refuge,refuge.Goal,.4f,.02f,false);
                Check(refuge.Active,"wait through a lull");
                Shelter=.14f;
                FindRefuge(ref refuge,refuge.Goal,.4f,.02f,false);
                FindRefuge(ref other,other.Goal,.3f,.02f,false);
                Check(!refuge.Active&&other.Active,"staggered return");
                Shelter=.9f;
                FindRefuge(ref other,other.Goal,.3f,.02f,true);
                Check(!other.Active,"startled animal leaves cover");
            }finally{Shelter=saved;}
            reached=true;
            break;
        }
        Check(reached,"tree cover");
        GD.Print("Ember test: varied weather, continuous fronts, snow and wildlife cover OK.");
    }
}
