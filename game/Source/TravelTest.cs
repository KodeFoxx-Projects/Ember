using Godot;
namespace kf.ember.game;

public partial class Valley
{
    // Measure synchronous map preparation and travel, excluding rendering.
    // Run using --audio-driver Dummy -- --capture <directory> --travel-test.
    private bool travelTest;
    private int travelFrame;
    private void TravelFrame(){
        if(choosing){LeaveDen(true);return;}
        if(++travelFrame%3!=0)return;
        System.ReadOnlySpan<int> route=[2,6,3,2,6,1,2,6,3,2,6,1];
        int step=travelFrame/3-1;
        if(step==route.Length){
            GD.Print("Ember test: repeated travel, city, camera, music and journal OK.");
            Finish();return;
        }
        int choice=route[step],before=memories;
        ulong start=Time.GetTicksUsec();
        Command(Key.M);
        ulong opened=Time.GetTicksUsec();
        Command((Key)((int)Key.Key1+choice-1));
        ulong entered=Time.GetTicksUsec();
        bool urban=choice==6;
        RequireProfile(world==(urban?1:choice-1)&&City==urban&&!journal,"travel destination");
        RequireProfile(memories==before&&sites.Length==37&&cam.Far==(urban?510:230),"travel state");
        RequireProfile(music.Playing&&musicWorld==world&&layers.StreamCount==5,"travel music");
        RequireProfile(landscapes.Count<=LandscapeLimit&&forest.Count>0&&landscapes[^1].Root.GetParent()==land,"active landscape");
        for(int i=0;i<landscapes.Count-1;i++)
            RequireProfile(landscapes[i].Root.GetParent()==null,"detached landscape");
        GD.Print($"Ember travel {choice}: map {(opened-start)/1000f:F1} ms, enter {(entered-opened)/1000f:F1} ms, {GetTree().GetNodeCount()} nodes, {landscapes.Count} landscapes, {OS.GetStaticMemoryUsage()/1048576} MiB static.");
    }
}
