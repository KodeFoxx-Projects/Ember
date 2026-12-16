using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

// Separate OS processes, a private journal in the capture directory and the
// actual X command. No scripted timeline or access to the player's save.
public partial class Valley
{
    private string? profileTest;
    private string TestProfile=>captureDir+"/candidate-journal.cfg";
    private int profileFrame;
    private static void RequireProfile(bool ok,string part){
        if(!ok)throw new InvalidOperationException("Release check: "+part);
    }
    // The simulation can continue while an obscured window keeps its last
    // rendered frame. Each of these test routes expects distinct pictures.
    private System.Collections.Generic.Dictionary<string,string>? capturedShots;
    private void Shot(string name){
        using var image=GetViewport().GetTexture().GetImage();
        string path=$"{captureDir}/{name}.png";
        RequireProfile(image.SavePng(path)==Error.Ok,name);
        string digest=FileAccess.GetSha256(path);
        RequireProfile(digest.Length==64,"read "+name);
        capturedShots??=new();
        if(!capturedShots.TryAdd(digest,name))
            throw new InvalidOperationException($"Identical captures: {capturedShots[digest]} and {name}. Keep the game visible and the display awake.");
    }
    private void ProfileFrame(){
        if(profileFrame++<5)return;
        if(profileTest=="--write-profile"){
            Select(2);LeaveDen(true);
            DiscoverNote("w3b");DiscoverNote("w3b");RequireProfile(learned.Count==2&&HasMeditation(3),"field observations");
            DiscoverNote("w3f");DiscoverNote("w3k");DiscoverNote("w3o");DiscoverNote("w1t");
            names[Featured.Id]="Étoile";language=2;friends=13;memories=0x1007fff;
            hungerOn=false;staminaOn=true;energy=28.75f;food=31.75f;
            for(int i=0;i<3;i++){
                Command(Key.X);
                RequireProfile(LiveRest&&openings[0]==take.Kind,"opening");
                Command(Key.X);
            }
            for(int i=0;i<4;i++){
                hungerOn=(i&1)!=0;staminaOn=(i&2)!=0;
                using var mode=JournalConfig();
                RequireProfile(mode.Save(TestProfile+i)==Error.Ok,"write switch settings");
            }
            hungerOn=false;staminaOn=true;
            Adjust(12,-3);
            Adjust(4,-1);
            RequireProfile(quality==SuperQuality&&GetViewport().Scaling3DScale==1.5f,"select 150%");
            // Use the real autosave at the far arch. A manual write here
            // would mask a missing save on arrival at the next island.
            Enter(3);VisitDoor();
            for(int j=0;j<motif.Length;j++){
                SetDoorPose(BellSite(motif[j])+Vector2.Down,0);
                Command(Key.E);
            }
            RequireProfile(SongComplete&&echoStep==0,"leave while mountain answers");
            CrossAndCheck();
            RequireProfile(world==2&&echoStep<0&&cam.Environment==null,"arrival at Moon Lake");
            GD.Print($"Ember profile: {Build} {string.Join(",",openings)} {musicPhrase}");
            Finish();return;
        }
        if(profileFrame==6){
            RequireProfile(guideLevel==4,"restore meditation volume");
            RequireProfile(quality==SuperQuality&&GetViewport().Scaling3DScale==1.5f,"restore 150%");
            Adjust(4,1);
            RequireProfile(quality==AutoQuality&&GetViewport().Scaling3DScale==1,"restore automatic");
            RequireProfile(learned.Count==6&&learned.Contains("arctic")&&HasMeditation(3)&&Unlocked==1&&Known(13,0)&&Known(18,0)&&Known(18,4)&&NewTitle==NoteName(20,4),"restore guide and meditation");
            RequireProfile(fox==2&&names[Featured.Id]=="Étoile"&&language==2&&friends==13&&memories==0x1007fff,"identity");
            RequireProfile(!hungerOn&&!Hungry&&Tired&&energy==28.75f&&food==31.75f,"condition");
            GD.Print($"Ember profile: {Build} {string.Join(",",openings)} {musicPhrase}");
            for(int i=0;i<4;i++){
                using var mode=new ConfigFile();
                RequireProfile(mode.Load(TestProfile+i)==Error.Ok,"reload switch settings");
                ReadNeeds(mode);
                RequireProfile(Hungry==((i&1)!=0)&&Tired==((i&2)!=0),"saved switch settings");
            }
            GD.Print("Ember test: four hunger and stamina profiles across a restart OK.");
            int prior=musicPhrase;
            var excluded=(Moment[])openings.Clone();
            RequireProfile(choosing&&world==2&&preview==fox,"restored island at fox selection");
            LeaveDen(true);
            RequireProfile(world==2&&!Underground&&!Tracking&&land.Visible&&Height(location.X,location.Y)>.05f,
                "dry start on the destination island");
            GD.Print("Ember test: cave crossing, autosave and restart at Moon Lake OK.");
            Enter(0);Command(Key.X);
            RequireProfile(LiveRest&&Array.IndexOf(excluded,take.Kind)<0&&musicPhrase!=prior,"first scene after restart");
            Command(Key.X);
            ValidateLongRest();
            ValidateFavourites();
            OpenDen(true);
        }
        // Capture every head on every tier, with both eyes open and then shut.
        int index=(profileFrame-6)/5;
        int tier=index/10;
        bool shut=(index&1)==1;
        if(index==30){
            GD.Print("Ember test: fresh process and 30 portraits OK.");
            Finish();return;
        }
        if((profileFrame-6)%5==0){
            quality=tier;Resolution();Select(index/2%5);
        }
        menuTime=0;ShowFox(0);actor.Rotation=new(0,PI,0);head.Rotation=Vector3.Zero;
        cam.HOffset=0;cam.Attributes=null;
        Vector3 aim=head.GlobalPosition+Vector3.Up*Featured.Size*.079f;
        cam.Position=aim+Vector3.Back*Featured.Size*1.95f;cam.LookAt(aim);
        float lid=shut?1:0;Bend(head,new(0,lid,EyeHeight,lid));
        hud.Visible=shade.Visible=false;
        if((profileFrame-6)%5!=4)return;
        RequireProfile(DetailLevel==tier,"tier");
        Shot($"{Featured.Id}-{tier}-{(shut?"shut":"open")}");
    }
    private void ValidateFavourites(){
        // Start a sunny walk with empty history. No forced scenes, time jumps
        // or trailer cues. Check contact against the live nodes after animation.
        forecast=4;Enter(0);Array.Clear(restWait);
        Array.Fill(openings,Moment.None);Array.Fill(recent,Moment.None);
        Command(Key.X);
        int shots=1,seen=0,licks=0;
        bool touching=false;
        const float dt=.04f;
        for(int i=0;i<11500;i++){
            float before=cueAge;
            zenAge+=dt;tick+=dt;
            WeatherStep(dt);UpdatePose(dt);Camera(dt);UpdateMoth(dt);UpdateSongbird(dt);ObserveRest();
            if(cueAge<before){
                if(shots==6)RequireProfile((seen&7)==7&&licks>=2,"six sunny takes");
                if(++shots>9)break;
            }
            if(!encounterSeen)continue;
            int index=Array.IndexOf(favourites,take.Kind);
            if((seen&(1<<index))==0)GD.Print($"Ember encounter {shots}: {take.Kind} at {zenAge:F1} s");
            seen|=1<<index;
            bool contact=take.Kind==Moment.Wash&&LickedPaw;
            if(contact&&!touching)licks++;
            touching=contact;
        }
        RequireProfile(seen==15&&shots==10&&licks>=2,"groom, sleep and both landings");
        Command(Key.X);UpdateMoth(dt);
        RequireProfile(!zen&&cam.Attributes==null,"return from encounters");
        foreach(var note in new[]{"wash","nap","moth","robin"})RequireProfile(learned.Contains(note),"rest field guide "+note);
        GD.Print("Ember test: live paw washing, sleep, butterfly on nose and robin on head OK.");
    }
    private void ValidateLongRest(){
        const float dt=.05f;
        int shots=0,visits=0;
        float maxPan=0;
        for(int tier=0;tier<3;tier++){
            quality=tier;Resolution();WorldDetail(dt);
            Command(Key.X);
            RequireProfile(LiveRest&&tier==DetailLevel,"start long take");
            var log=new Moment[]{take.Kind,Moment.None,Moment.None,Moment.None};
            for(int i=0;i<6000;i++){
                var direction=cam.GlobalBasis.Z;
                var before=interlude;float age=cueAge;
                tick+=dt;zenAge+=dt;
                WeatherStep(dt);UpdatePose(dt);Camera(dt);UpdateMoth(dt);UpdateSongbird(dt);ObserveRest();
                var p=cam.Position;
                RequireProfile(p.IsFinite()&&cam.GlobalBasis.IsFinite()&&p.Y>=Max(0,Height(p.X,p.Z))+.239f,"camera clearance");
                maxPan=Max(maxPan,direction.AngleTo(cam.GlobalBasis.Z)/dt);
                if(before==Interlude.Quiet&&interlude!=before)visits++;
                if(cueAge>=age)continue;
                RequireProfile(Array.IndexOf(log,take.Kind)<0,"repeated take");
                Remember(log,take.Kind);shots++;
            }
            Command(Key.X);
            RequireProfile(!zen&&cam.Attributes==null,"return");
            for(int n=0;n<40;n++){UpdatePose(dt);Camera(dt);}
        }
        RequireProfile(maxPan<1.6f&&shots>=18&&visits>0,"continuity");
        GD.Print($"Ember test: 3 x 300 simulated seconds, {shots} transitions, {visits} interludes, max camera {maxPan:F2} rad/s OK.");
    }
}
