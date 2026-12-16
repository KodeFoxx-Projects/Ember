using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

// A timed route for comparing the K recommendation with Auto on the same
// device. Only entered via --capture. No input injection or player saves.
public partial class Valley
{
    private bool walkTest,measureFirst,copperOnly;
    private int walkStep=-1,walkStop,walkWindows,unfocusedFrames;
    private double walkSeconds,windowSeconds;
    private ulong walkStamp;
    private float musicPeak,voicePeak,walkMeters;
    private bool heardCall;
    private readonly List<float> walkIntervals=[];
    private bool WalkInput(Key key)=>key==Key.Up&&walkSeconds is >=2 and <40;
    private void StartWalk(int island){
        Enter(island);
        walkSeconds=windowSeconds=0;
        walkMeters=0;walkWindows=walkStep=unfocusedFrames=0;
        musicPeak=voicePeak=-120;heardCall=false;
        walkIntervals.Clear();
        forecast=world==2?2:1;
        Command(Key.F);
        walkStamp=Time.GetTicksUsec();
        GD.Print($"Ember walk: island {world}, initial {SettingValue(4)}");
    }
    private void WalkFrame(){
        if(benchmark)return;
        if(walkStep<0){
            if(measureFirst&&!report){
                Command(Key.K);
                RequireProfile(benchmark,"start K benchmark");return;
            }
            if(report){
                Command(Key.Enter);
                RequireProfile(quality==trialQuality[recommended],"apply benchmark");
                GD.Print($"Ember walk: applied {SettingValue(4)}");
            }
            GD.Print($"Ember walk: {Build}, {RenderingServer.GetVideoAdapterName()}, {GetWindow().Size}, {AudioServer.GetMixRate()} Hz, controller {gamepadConnected}, mapped {activeJoypad>=0&&Input.IsJoyKnown(activeJoypad)}");
            Command(Key.Enter);
            RequireProfile(!choosing,"leave selection");
            StartWalk(copperOnly?1:0);return;
        }

        ulong now=Time.GetTicksUsec();
        float dt=(now-walkStamp)*.000001f;
        walkStamp=now;
        if(dt<=0)return;
        walkSeconds+=dt;windowSeconds+=dt;walkIntervals.Add(dt);
        if(!GetWindow().HasFocus())unfocusedFrames++;
        walkMeters+=speed*Min(dt,.05f);
        musicPeak=Max(musicPeak,AudioServer.GetBusPeakVolumeLeftDb(AudioServer.GetBusIndex(MusicBus),0));
        if(voice.Playing){
            heardCall=true;
            voicePeak=Max(voicePeak,AudioServer.GetBusPeakVolumeLeftDb(AudioServer.GetBusIndex(SfxBus),0));
        }
        // Repeat short arcs in the playable opening area, then rest at the
        // dry starting point. Use the same command paths as the player.
        if(walkSeconds<40){yaw=-.6f+(float)walkSeconds*.46f;orbit=1;}
        if(walkStep==0&&walkSeconds>=1){Command(Key.T);walkStep++;}
        if(walkStep==1&&walkSeconds>=7){Command(Key.Space);walkStep++;}
        if(walkStep==2&&walkSeconds>=18){Command(Key.T);walkStep++;}
        if(walkStep==3&&walkSeconds>=29){Command(Key.F);walkStep++;}
        if(walkStep==4&&walkSeconds>=40){
            Command(Key.M);Command(Key.R);GamepadButton(JoyButton.Y);GamepadButton(JoyButton.RightShoulder);
            RequireProfile(zen&&GuidedBreath,"walk to breathing");walkStep++;
        }
        if(walkStep==5&&walkSeconds>=53){
            RequireProfile(GuidedBreath&&breathElapsed>=10,"live breathing clock");
            GamepadButton(JoyButton.Y);GamepadButton(JoyButton.B);walkStep++;
        }
        if(walkSeconds<15*(walkWindows+1))return;
        walkIntervals.Sort();
        float low=1/walkIntervals[(int)((walkIntervals.Count-1)*.95f)];
        GD.Print($"Ember walk: {world} {++walkWindows*15}s {SettingValue(4)}, mean {walkIntervals.Count/windowSeconds:F2}, low {low:F2}, unfocused {unfocusedFrames}");
        windowSeconds=0;unfocusedFrames=0;walkIntervals.Clear();
        if(walkWindows==1&&quality!=AutoQuality){
            float accepted=QualityScales[quality];
            quality=AutoQuality;Resolution();
            if(sharedWindowsGpu&&GetWindow().Size==testSize)
                RequireProfile(Mathf.IsEqualApprox(GetViewport().Scaling3DScale,accepted),"start Auto at accepted scale");
            GD.Print($"Ember walk: switched to {SettingValue(4)}");
        }
        if(walkWindows<4)return;
        RequireProfile(walkMeters>5&&heardCall&&music.Playing&&!zen,"walking, call and music");
        RequireProfile(musicPeak>-75&&voicePeak>-75,"signal on music and effects buses");
        GD.Print($"Ember walk: {world}, {walkMeters:F1} m, mix peaks music {musicPeak:F1} dB, voice bus {voicePeak:F1} dB");
        if(++walkStop<RegionCount&&!copperOnly){StartWalk(walkStop);return;}
        GD.Print($"Ember walk: {walkStop*60} real seconds OK.");
        Finish();
    }
}
