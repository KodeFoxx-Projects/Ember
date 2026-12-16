namespace kf.ember.game;

// Godot can keep delivering _Process while the last visible image is frozen.
// Wait for one fresh presentation before advancing simulation or sampling again.
internal struct FrameGate
{
    private long previousDraw;
    private ulong since;
    internal bool Paused{get;private set;}
    internal bool Expired(ulong now)=>Paused&&now-since>=30_000_000;

    internal void Suspend(ulong now){
        if(!Paused)since=now;
        Paused=true;
    }

    internal bool Ready(ulong now,long drawn,bool visible,bool focused,bool timing){
        bool fresh=drawn>previousDraw;
        previousDraw=drawn;
        if(!fresh||!visible||timing&&!focused){
            Suspend(now);
            return false;
        }
        bool resume=Paused;
        Paused=false;
        return !resume;
    }
}
