using Godot;
using System;
namespace kf.ember.game;

public partial class Valley
{
    // This route only runs with --capture. It shares the player's input handlers
    // and proximity checks, but cannot read or write the player's journal.
    private bool guideTest;
    private int guideFrame;
    private void GuideFrame(){
        void Shot(string name){
            using var image=GetViewport().GetTexture().GetImage();
            RequireProfile(image.SavePng($"{captureDir}/{name}.png")==Error.Ok,name);
        }
        switch(++guideFrame){
            case 5:
                RequireProfile(CommandKey(Key.Z,Key.W,true)==Key.Z&&CommandKey(Key.W,Key.Z,true)==Key.W
                    &&CommandKey(Key.Z,Key.W,false)==Key.W,"AZERTY meditation and movement");
                using(var old=new ConfigFile()){
                    old.SetValue("fox","memories",32767);
                    ReadConfig(old);
                    RequireProfile(NoteCount==0&&Unlocked==0&&memories==32767,"legacy journal");
                }
                Select(0);LeaveDen(true);
                RequireProfile(Known(0,0)&&NoteCount==1,"first fox");
                Command(Key.H);RequireProfile(Reading&&Slot==0&&Chapter==0,"open guide");
                break;
            case 10:
                Shot("fox-guide");
                GamepadButton(JoyButton.DpadRight);GamepadButton(JoyButton.DpadDown);
                RequireProfile(Reading&&IslandPage&&!Known(1,1)&&Slot==1,"controller selection");
                GamepadButton(JoyButton.A);
                RequireProfile(!journal&&Tracking&&Waypoint==Cairn(1),"track a cairn");
                location=Cairn(1)+new Vector2(0,4);angle=yaw=0;
                UpdatePose(0);Camera(1);
                break;
            case 26:
                Shot("cairn");
                location=Cairn(1);ObserveNature(.2f);ObserveNature(.2f);
                RequireProfile(HasMeditation(0)&&NoteCount==2&&!Tracking,"first cairn once");
                Command(Key.H);RequireProfile(Reading&&Chapter==1&&Slot==1,"recent note");
                break;
            case 34:
                Shot("field-guide");Command(Key.O);Adjust(8,1);Command(Key.Escape);
                RequireProfile(Reading&&language==1&&NoteBody==SelectedNote[6],"translation EN");
                break;
            case 40:
                Shot("guide-en");Adjust(8,1);
                RequireProfile(Reading&&language==2&&NoteBody==SelectedNote[7],"translation FR");
                break;
            case 46:
                Shot("guide-fr");Adjust(8,1);Command(Key.M);
                RequireProfile(!Reading&&journal,"guide to map");
                break;
            case 55:
                Shot("island-map");GamepadButton(JoyButton.Y);Command(Key.Right);Command(Key.Enter);
                RequireProfile(!journal&&world==1&&Waypoint==Cairn(0)&&Tracking,"cross-island scent");
                demo=true;location=Cairn(0);ObserveNature(.2f);DiscoverNote("deer");demo=false;
                RequireProfile(NoteCount==2,"demo isolation");
                for(int region=0;region<RegionCount;region++){
                    Enter(region);
                    for(int i=0;i<5;i++){
                        location=Cairn(i);ObserveNature(.21f);
                        RequireProfile(Known(region+1,i),"landmark");
                    }
                    foreach(var patch in sites){
                        if(patch.Type==0&&Known(6,region))continue;
                        food=44;location=patch.Center+Vector2.Down*1.1f;
                        RequireProfile(Pick(patch),"ripe patch");
                        act=pickDuration-.25f;LifeStep(.016f);
                        if(patch.Type==0)RequireProfile(!Known(6,region),"wait for bite");
                        act=.12f;LifeStep(.016f);
                        AdvanceTimers(.2f);
                    }
                    RequireProfile(Known(6,region),"local berry");
                }
                for(int i=30;i<42;i++)RequireProfile(learned.Contains(Notes[i]),"fruit "+Notes[i]);
                RequireProfile(Unlocked==5&&memories==32767,"all worlds and original memory bits");
                CheckMeditations();
                Enter(3);Command(Key.X);Command(Key.Z);Command(Key.Z);Command(Key.Z);Command(Key.Z);Command(Key.Z);
                for(int i=0;i<270;i++){tick+=.05f;zenAge+=.05f;UpdatePose(.05f);Camera(.05f);}
                break;
            case 114:
                Shot("drift");Command(Key.X);
                GD.Print("Ember test: 25 landmarks, 12 fruits, controller guide, three languages, demo isolation and cross-island scent OK.");
                Finish();break;
        }
    }
}
