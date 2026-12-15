using Godot;
using System;
namespace kf.ember.game;

// A fixed timestep capture of the real game. Never load or update a player's journal.
public partial class Valley
{
    private bool reel,restReel,visitsReel;
    private void StartReel(){
        Command(Key.Key1);Command(Key.Enter);frame=-3;
        energy=100;food=42;angle=0;
        hud.Visible=shade.Visible=false;
    }
    private bool ReelInput(Key key)=>frame switch{
        >=0 and <61=>key==Key.Up||key==Key.Shift&&frame>21,
        >=172 and <231=>key==Key.Up,
        >=238 and <292=>key==Key.Up,
        >=302 and <360=>key is Key.Up or Key.Shift,
        _=>false
    };
    private void ReelFrame(){
        hud.Visible=shade.Visible=false;
        if(frame>=0){
            using var image=GetViewport().GetTexture().GetImage();
            if(image.SaveJpg($"{captureDir}/{frame:D4}.jpg",.96f)!=Error.Ok)throw new Exception("Reel frame failed");
        }
        frame++;
        void Scene(int region,int selected){
            fox=selected;Enter(region);angle=0;
        }
        if(restReel){
            // Display authentic excerpts of live camera paths. Make each cut reproducible.
            void Chapter(int region,int selected,Moment shot,float offset){
                if(zen)Sit(false);
                Scene(region,selected);
                Command(Key.X);StageRest(shot,offset);
                for(int i=0;i<18;i++){UpdatePose(.02f);Camera(.02f);}
            }
            if(visitsReel){
                switch(frame){
                    case 0:Chapter(4,0,Moment.Wash,.232f);break;
                    case 150:Chapter(1,0,Moment.Nap,.264f);break;
                    case 300:Chapter(3,0,Moment.Moth,.246f);break;
                    case 450:Chapter(0,0,Moment.Robin,.257f);break;
                    case 600:GD.Print("Ember visits reel: 600 frames");Finish();break;
                }
                return;
            }
            switch(frame){
                case 0:Chapter(1,0,Moment.Stretch,.115f);StartInterlude(Interlude.Gust);break;
                case 150:Chapter(0,0,Moment.Chin,.294f);break;
                case 300:Chapter(2,2,Moment.Snowflake,.325f);break;
                case 450:Chapter(3,0,Moment.Above,.215f);break;
                case 600:GD.Print("Ember rest reel: 600 frames");Finish();break;
            }
            return;
        }
        switch(frame){
            case 29:Command(Key.Space);break;
            case 68:
                Scene(0,0);Command(Key.T);break;
            case 172:
                Scene(1,1);yaw=0;
                distance=zoom=5.28f;pitch=.082f;break;
            case 236:
                Scene(3,4);weatherClock=24;
                location=new Vector2(-6,-1.7f);distance=zoom=4.82f;pitch=.08f;break;
            case 300:
                Scene(2,2);distance=zoom=4.05f;pitch=.09f;break;
            case 318:Command(Key.Space);break;
            case 366:
                Scene(3,0);Command(Key.X);zenAge=7.51f;break;
            case 450:
                Scene(4,3);Command(Key.X);zenAge=22.51f;break;
            case 510:
                Scene(4,0);Command(Key.X);zenAge=50.55f;break;
            case 600:GD.Print("Ember reel: 600 frames");Finish();break;
        }
    }
}
