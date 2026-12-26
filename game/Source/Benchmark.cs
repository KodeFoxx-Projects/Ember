using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal bool benchmark,report;
    internal int stage,recommended;
    internal float progress;
    internal Vector2I testSize;
    internal readonly float[] fps=new float[3],slow=new float[3];
    private readonly List<float> samples=[];
    private readonly float[] worst=new float[3];
    private readonly float[] trialFps=new float[Trials],trialLow=new float[Trials];
    private int selection;
    private int DetailLevel=>GetViewport().Scaling3DScale switch{<.74f=>0,<.92f=>1,_=>2};
    private const int Trials=RegionCount*3;
    private bool fullBenchmark;
    internal int TrialCount=>fullBenchmark?Trials:3;
    private int TrialWorld(int trial)=>fullBenchmark?trial/3:1;
    private float Warmup=>fullBenchmark?1.4f:.42f;
    private float Measure=>fullBenchmark?4.2f:1.26f;
    private ulong benchmarkStart;
    private double stageTime;
    private ulong stamp;
    private FrameGate presentation;
    internal bool BenchmarkPaused=>benchmark&&presentation.Paused;
    private int interruptions;
    private static readonly int[] StandardTrials=[0,1,2],SuperTrials=[1,2,SuperQuality];
    private int[] trialQuality=StandardTrials;
    internal string Percent(int i)=>trialQuality[i]==SuperQuality?"150%":QualityLabels[trialQuality[i]];
    private void StartBenchmark(){
        fullBenchmark=capturing?Array.IndexOf(OS.GetCmdlineUserArgs(),"--full-benchmark")>=0:
            Input.IsKeyPressed(Key.Shift);
        benchmarkStart=Time.GetTicksUsec();
        if(capturing)CheckFrameGate();
        interruptions=0;
        presentation=default;
        trialQuality=quality==SuperQuality?SuperTrials:StandardTrials;
        // Borrow the demo controller. The profile and save file are never changed by a trial.
        beforeDemo=(world,memories,location,angle,yaw,pitch,distance,City);
        savedSky=weatherClock;selection=preview;choosing=report=false;demo=benchmark=true;
        ApplyFox(selection);cam.Attributes=null;cam.HOffset=0;cam.Fov=54;
        ResetTrials();
    }
    private void ResetTrials(){
        testSize=GetWindow().Size;
        Array.Clear(fps);Array.Fill(worst,float.MaxValue);Array.Fill(slow,float.MaxValue);
        stage=0;progress=0;
        BeginTrial();
    }
    private void BeginTrial(){
        int id=TrialWorld(stage);
        weatherClock=fallDistance=0;lightAt=-1;windTravel=Vector2.Zero;
        BeginTour(id,stage%3==0);
        ApplyFox(selection);samples.Clear();
        pauseAtStop=.35f;stageTime=0;stamp=0;
        ApplyRenderScale(QualityScales[trialQuality[2-stage%3]]);
        ResetMotion();UpdatePose(0);Camera(1);
    }
    private static int Recommend(float[] mean,float[] low){
        for(int i=2;i>=0;i--)if(mean[i]>=55&&low[i]>=40)return i;
        // A CPU-bound scene can make all three trials similar. Prefer detail within 5% of the fastest.
        float best=0;int choice=0;
        for(int i=0;i<3;i++){
            float score=Min(mean[i],low[i]*1.3f);
            if(score>=best*.95f){best=Max(best,score);choice=i;}
        }
        return choice;
    }
    private void InactiveFrame(){
        if((!benchmark&&!walkTest)||presentation.Paused)return;
        // A minimized window can stop receiving callbacks entirely. Break
        // both clocks on the notification, even if the next frame has focus.
        presentation.Suspend(Time.GetTicksUsec());
        PauseMeasurement();
    }
    private void PauseMeasurement(){
        stamp=walkStamp=0;
        measured=0;frames=0;
        if(benchmark){interruptions++;hud.QueueRedraw();}
        if(capturing)GD.Print("Ember measurement paused. Keep the game visible and in focus.");
    }
    private bool ReadyToFrame(){
        var window=GetWindow();
        bool focused=window.HasFocus();
        bool visible=window.CanDraw()&&window.Mode!=Window.ModeEnum.Minimized;
        ulong now=Time.GetTicksUsec();
        bool waiting=presentation.Paused;
        if(presentation.Ready(now,Engine.GetFramesDrawn(),visible,focused,benchmark||walkTest))return true;
        if(!waiting&&(benchmark||walkTest))PauseMeasurement();
        if(walkTest&&!benchmark&&!focused)unfocusedFrames++;
        if(benchmark&&waiting&&!presentation.Paused)hud.QueueRedraw();
        if(capturing&&presentation.Expired(now)){
            GD.PushError("Capture stalled for 30 seconds. Keep Ember visible and in focus, then run the test again.");
            Finish(1);
        }
        return false;
    }
    private static void CheckFrameGate(){
        FrameGate gate=default;
        RequireProfile(gate.Ready(1,1,true,true,true),"first drawn frame");
        RequireProfile(!gate.Ready(2,2,true,false,true)&&!gate.Ready(3,3,true,false,true),"ignore unfocused frames");
        RequireProfile(!gate.Ready(4,4,true,true,true)&&gate.Ready(5,5,true,true,true),"resume after focus");
        RequireProfile(!gate.Ready(6,5,true,true,true)&&!gate.Ready(7,6,false,true,false),"ignore stale and hidden frames");
        RequireProfile(!gate.Expired(30_000_005)&&gate.Expired(30_000_006),"capture timeout");
        gate.Suspend(30_000_007);
        RequireProfile(!gate.Ready(30_000_008,7,true,true,true)&&gate.Ready(30_000_009,8,true,true,true),"reprime after minimization");
    }
    private void BenchmarkFrame(float dt){
        ulong now=Time.GetTicksUsec();
        if(testSize!=GetWindow().Size){ResetTrials();return;}
        if(stamp==0){stamp=now;return;}
        float interval=(now-stamp)*.000001f;stamp=now;
        if(interval<=0)return;
        stageTime+=interval;
        if(stageTime>Warmup)samples.Add(interval);
        progress=(stage+Min(1,(float)stageTime/(Warmup+Measure)))/TrialCount;
        // A slow frame must cover the same distance as several fast ones.
        // Advance the same route at higher speed. FPS samples remain wall-clock intervals.
        float remaining=Min(interval,1)*(fullBenchmark?1:10f/3);
        while(remaining>0){float step=Min(.05f,remaining);Tour(step);remaining-=step;}
        if(stageTime<Warmup+Measure)return;
        int i=2-stage%3;
        samples.Sort();
        float total=0;foreach(float d in samples)total+=d;
        float rate=samples.Count/Max(total,.001f);
        trialFps[stage]=rate;
        trialLow[stage]=1/samples[(int)((samples.Count-1)*.95f)];
        fps[i]+=rate/(TrialCount/3);
        worst[i]=Min(worst[i],rate);
        slow[i]=Min(slow[i],trialLow[stage]);
        if(capturing)GD.Print($"Ember trial {stage+1}: {samples.Count} frames on {Percent(i)}, engine frame {Engine.GetFramesDrawn()}");
        if(++stage<TrialCount){BeginTrial();return;}
        recommended=Recommend(worst,slow);
        GD.Print($"Ember benchmark {testSize}: {Percent(0)} {fps[0]:F1}, {Percent(1)} {fps[1]:F1}, {Percent(2)} {fps[2]:F1} FPS, recommended {Percent(recommended)}");
        SaveBenchmark();
        StopBenchmark();report=true;
    }
    private void SaveBenchmark(){
        // Local only. Deliberately omit player names, journal data and machine identifiers.
        string path=capturing?$"{captureDir}/benchmark.json":"user://benchmark.json";
        using var output=FileAccess.Open(path,FileAccess.ModeFlags.Write);
        if(output==null){GD.Print("Cannot write benchmark.json");return;}
        var results=new List<object>(TrialCount);
        for(int trial=0;trial<TrialCount;trial++){
            results.Add(new {
                world=TrialWorld(trial)+1,scale=Percent(2-trial%3),
                fps=Round(trialFps[trial],2),slowFps=Round(trialLow[trial],2)
            });
        }
        output.StoreString(System.Text.Json.JsonSerializer.Serialize(new {
            build=Build,system=OS.GetName(),version=OS.GetVersion(),
            gpu=RenderingServer.GetVideoAdapterName(),width=testSize.X,height=testSize.Y,
            sharedWindowsGpu,interruptions,mode=fullBenchmark?"full":"quick",
            seconds=(Time.GetTicksUsec()-benchmarkStart)*.000001,recommendedScale=Percent(recommended),results
        },new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
    }
    private void StopBenchmark(){
        benchmark=false;Resolution();OpenDen(canResume);Select(selection);
    }
    private bool BenchmarkKey(Key key){
        if(report){
            if(key is Key.Enter or Key.KpEnter or Key.Space){
                quality=trialQuality[recommended];
                if(sharedWindowsGpu)autoScale.Remember(testSize,(int)Round(QualityScales[quality]*100));
                Resolution();Save();report=false;
            }
            if(key==Key.Escape)report=false;
            if(key==Key.K)StartBenchmark();
            return true;
        }
        if(benchmark){
            if(key==Key.Escape)StopBenchmark();
            return true;
        }
        if(choosing&&key==Key.K){StartBenchmark();return true;}
        return false;
    }
}
public partial class Hud
{
    private void Performance(){
        if(!Game.report){
            Panel(48,39,563,117,Fade(Ink,.89f),21);
            if(Game.BenchmarkPaused)Text("Benchmark gepauzeerd",75,81,25,Paper,false,true);
            else{
                Text("Benchmark",75,81,27,Paper,false,true);
                Text((Game.stage+1)+" / "+Game.TrialCount,272,79,20,Gold);
            }
            Text(Game.Percent(2-Game.stage%3),535,79,20,Gold,true);
            Text(Game.worldName,75,111,19,Dim);
            Panel(75,130,505,6,Fade(Paper,.18f),3);
            Panel(75,130,Max(1,505*Game.progress),6,Gold,3);
            Panel(w-275,h-93,226,52,Fade(Ink,.73f),24);
            if(Game.usingGamepad)ControlBadge("Esc",PadGlyph.B,"Stoppen",w-245,h-60);
            else Text("Esc    Stoppen",w-162,h-60,20,Paper,true);
            UtilityButtons();return;
        }
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("031416"),.67f));
        float x=cx-404,y=cy-318;
        Panel(x,y,808,636,Fade(Ink,.99f),26);
        Text("Benchmark",x+50,y+79,48,Paper,false,true);
        Text(Game.testSize.X+" × "+Game.testSize.Y,x+649,y+72,20,Dim,true);
        Text("Beeldkwaliteit",x+69,y+143,19,Dim);
        Text("Gemiddeld",x+340,y+143,19,Dim,true);
        Text("Trage frames",x+533,y+143,19,Dim,true);
        for(int i=0;i<3;i++){
            float a=y+161+(2-i)*64;
            bool pick=Game.recommended==i;
            Panel(x+47,a,714,56,pick?new Color("36594b"):new Color("1c3431"),10);
            Text(Game.Percent(i),x+70,a+36,22,pick?Gold:Paper);
            Text(Game.fps[i].ToString("F1")+" fps",x+340,a+36,21,Paper,true);
            Text(Game.slow[i].ToString("F1")+" fps",x+533,a+36,21,Paper,true);
            if(pick)Gem(x+722,a+28,11,Gold,true);
        }
        Text("Aanbevolen",x+50,y+402,30,Gold,false,true);
        Text(Game.Percent(Game.recommended),x+342,y+402,30,Gold,false,true);
        DrawMultilineString(sans,new(x+50,y+449),Game.Tr(Game.TrialCount==3?
            "Snelle meting in het Koperwoud. Druk op Shift + K om alle vijf eilanden te vergelijken.":
            "Het advies houdt rekening met de zwaarste wereld. Trage frames toont de laagste snelheid op de grens van de traagste 5%."),HorizontalAlignment.Left,704,19,3,Dim);
        Panel(x+47,y+527,249,67,Over(x+47,y+527,249,67)?Moss:new Color("1e3733"),16);
        if(Game.usingGamepad){DrawPadIcon(PadGlyph.B,x+112,y+561);Text("Terug",x+142,y+569,22,Paper);}
        else Text("Terug",x+171,y+569,22,Paper,true);
        Panel(x+320,y+527,441,67,Over(x+320,y+527,441,67)?Paper:Gold,16);
        if(Game.usingGamepad){DrawPadIcon(PadGlyph.A,x+384,y+561);Text("Advies toepassen",x+556,y+569,23,Ink,true,false,false);}
        else Text("Advies toepassen",x+540,y+569,23,Ink,true,false,false);
        UtilityButtons();
    }
}
