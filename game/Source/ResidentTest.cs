using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // --capture <directory> --encounter-test runs the real scene and rigs
    // with an isolated journal. Ambient animals never enter this count.
    private bool encounterTest;
    private int encounterScene,encounterStep,encounterIndex,encounterCount;
    private void EncounterFrame(){
        if(encounterScene==RegionCount+1){
            RequireProfile(encounterCount==14,"fourteen resident encounters");
            for(int i=0;i<5;i++)RequireProfile(Known(EncounterChapter,i),"five animal notes");
            var journal=JournalConfig();
            learned.Clear();ReadGuide(journal);
            for(int i=0;i<5;i++)RequireProfile(Known(EncounterChapter,i),"saved animal note "+i);
            GD.Print("Ember test: five hidden animal cards unlocked and restored.");
            GD.Print("Ember test: 14 encounters across six maps, calls T/B, reactions, rain and sprint OK.");
            Finish();return;
        }
        if(encounterStep==0){
            if(choosing)LeaveDen(true);
            if(encounterIndex==0){
                forecast=4;friends=0;
                Enter(encounterScene==5?1:encounterScene,encounterScene==5);
                WeatherStep(20);
                RequireProfile(deer.Length==(HasResident(Resident.Doe)?1:0),"local roe population "+worldName);
            }
            StageResident(LocalResidents[encounterIndex]);
        }
        var kind=LocalResidents[encounterIndex];
        if(encounterStep==4){
            RequireProfile(NearbyResident()==kind&&CallHint!="","prompt "+worldName+" "+kind);
            Shelter=.86f;
            RequireProfile(CallHint=="","no sheltered prompt "+kind);Shelter=0;
            speed=5.1f;
            RequireProfile(CallHint=="","no sprint prompt "+kind);speed=0;
            usingGamepad=(encounterCount&1)==1;
            if(usingGamepad)GamepadButton(JoyButton.B);else Command(Key.T);
            bool responded=kind switch{
                Resident.Doe=>closestRoe is { Invite:>0 }&&greetingTime>0,
                Resident.Hare=>hares[0].Welcome>0&&hares[0].Hesitate>0,
                Resident.Butterfly=>flowerGuests[0]==1&&flowerEnd>0,
                Resident.Robin=>visit==Visit.Following&&reply>0,
                Resident.Gull=>gullTime>6,
                _=>false
            };
            RequireProfile(responded&&CallHint=="","response and cooldown "+kind);
            // Advance in ordinary physics increments so a fast GPU still
            // captures the answer instead of the instant before take-off.
            for(int i=0;i<24;i++){
                tick+=.04f;AdvanceTimers(.04f);UpdatePose(.04f);Camera(.04f);Effects(.04f);
            }
        }
        if(encounterStep==9){
            Shot($"resident-{encounterScene}-{encounterIndex}");
            encounterCount++;encounterIndex++;encounterStep=0;
            if(encounterIndex==LocalResidents.Length){encounterIndex=0;encounterScene++;}
            return;
        }
        encounterStep++;
    }
    private void StageResident(Resident kind){
        var home=ResidentHome(kind);
        RequireProfile(FreeMeadow(home,1.4f)&&Height(home.X,home.Y)>.41f,"dry clearing "+kind+" "+worldName);
        ClearGreeting();visit=Visit.Away;bird.Visible=false;
        if(closestRoe!=null)closestRoe.Invite=closestRoe.Greet=closestRoe.Companion=0;
        var point=new Vector2(0,13);
        if(encounterIndex>0){
            RequireProfile(home.DistanceTo(Cairn(2*encounterIndex-1))<10,"resident at field site "+kind);
            for(int i=0;i<24;i++){
                point=home+Vector2.FromAngle(i*Tau/24)*4.2f;
                if(!FreeMeadow(point,1.05f)||Height(point.X,point.Y)<.41f||point.DistanceTo(Spot(2))<5)continue;
                location=point;Proximity();if(nearest<0&&nearPlant==null)break;
            }
        }
        SetDoorPose(point,Atan2(point.X-home.X,point.Y-home.Y));
        Proximity();Shelter=0;calling=0;Camera(1);
    }
}
