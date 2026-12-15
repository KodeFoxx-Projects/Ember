using Godot;
using System;
namespace kf.ember.game;

// Opt-in, fixed timestep footage from the actual game, independent of the player's save.
public partial class Valley
{
    private bool reel;
    private void StartReel(){
        Command(Key.Key1);Command(Key.Enter);frame=-3;
        energy=100;food=42;angle=0;
        hud.Visible=shade.Visible=false;
    }
    private bool ReelInput(Key key)=>frame switch{
        >=0 and <61=>key==Key.Up||key==Key.Shift&&frame>21,
        >=225 and <288=>key==Key.Up,
        _=>false
    };
    private void ReelFrame(){
        hud.Visible=shade.Visible=false;
        if(frame>=0){
            using var image=GetViewport().GetTexture().GetImage();
            if(image.SaveJpg($"{captureDir}/{frame:D4}.jpg",.96f)!=Error.Ok)throw new Exception("Reel frame failed");
        }
        frame++;
        switch(frame){
            case 29:Command(Key.Space);break;
            case 72:
                ResetMotion();location=sites[2].Center+Vector2.Down*1.35f;
                angle=0;yaw=1.29f;pitch=.12f;distance=zoom=4.28f;focusReady=false;
                break;
            case 78:Command(Key.E);break;
            case 168:
                location=Spot(2)+Vector2.Down*1.57f;distance=zoom=4.28f;pitch=.11f;
                yaw=1.23f;focusReady=false;break;
            case 179:Command(Key.E);break;
            case 225:
                location=new Vector2(6,-1.7f);angle=yaw=0;distance=zoom=4.82f;pitch=.08f;focusReady=false;break;
            case 292:
                Enter(0);angle=0;Command(Key.X);break;
            case 347:zenAge=6.9f;break;
            case 453:zenAge=22.3f;break;
            case 522:zenAge=31.6f;break;
            case 600:GD.Print("Ember reel: 600 frames");Finish();break;
        }
    }
}
