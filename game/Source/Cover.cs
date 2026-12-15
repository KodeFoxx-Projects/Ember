using Godot;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // Keep source order within each cell, including trees whose trunks cross its edges.
    // The camera uses a wider neighbourhood than paws and hooves.
    private sealed class TrunkGrid(int cellWidth,float padding)
    {
        private readonly Dictionary<Vector2I,List<Vector3>> cells=[];
        private readonly List<Vector3> empty=[];
        private int Cell(float x)=>(int)Floor(x/cellWidth);
        public List<Vector3> Near(float x,float z)=>cells.TryGetValue(new(Cell(x),Cell(z)),out var found)?found:empty;
        public void Build(List<Vector3> trunks){
            cells.Clear();
            foreach(var tree in trunks){
                float r=padding+tree.Z;
                int right=Cell(tree.X+r),top=Cell(tree.Y+r);
                for(int x=Cell(tree.X-r);x<=right;x++)
                    for(int z=Cell(tree.Y-r);z<=top;z++){
                        var key=new Vector2I(x,z);
                        if(!cells.TryGetValue(key,out var bucket))cells[key]=bucket=[];
                        bucket.Add(tree);
                    }
            }
        }
    }
    private readonly TrunkGrid groundGrid=new(6,1.8f),cameraGrid=new(10,17);
    private void IndexTrunks(){
        groundGrid.Build(obstacles);
        cameraGrid.Build(obstacles);
    }

    private struct Refuge
    {
        public bool Active;
        public Vector2 Goal;
        public float Patience;
        public bool Arrived(Vector2 from)=>Active&&from.DistanceSquaredTo(Goal)<.34f;
    }

    // Keep an animal under cover through a brief lull. Individuals venture
    // back out at different times, well below their threshold for going in.
    private void FindRefuge(ref Refuge refuge,Vector2 from,float threshold,float dt,bool startled){
        if(startled||Shelter<threshold*.39f){
            refuge=default;
            return;
        }
        if(!refuge.Active&&Shelter<threshold)return;
        if(refuge.Arrived(from))return;
        refuge.Patience-=dt;
        if(refuge.Patience>0)return;
        refuge=SeekCover(from,threshold,refuge.Active?refuge.Goal:null);
    }

    private bool RefugePath(Vector2 from,Vector2 goal){
        // One-time path check. Two fixed samples used to miss narrow trunks
        // and the shore on longer crossings. The last sample is the landing.
        int samples=System.Math.Max(1,Mathf.CeilToInt(from.DistanceTo(goal)/.64f));
        float margin=Min(3.85f,from.DistanceTo(location));
        for(int i=samples;i>0;i--){
            var p=from.Lerp(goal,(float)i/samples);
            if(p.DistanceSquaredTo(location)<margin*margin||!FreeMeadow(p))return false;
        }
        return true;
    }

    private Refuge SeekCover(Vector2 from,float threshold,Vector2? stalled){
        // A missed search is not a shelter. Wait before trying again, instead
        // of declaring the exposed starting point safe for the entire storm.
        var choice=new Refuge{Patience=1.95f+threshold*2};
        float best=15;
        var lee=WindDir.Rotated(.33f*Sin(threshold*137));
        void Consider(Vector2 centre,float radius){
            float d=centre.DistanceSquaredTo(from);
            if(d>Square(best+radius)||d<.01f)return;
            var near=(from-centre).Normalized();
            for(int i=0;i<4;i++){
                var offset=i switch{0=>lee,1=>near,2=>near.Orthogonal(),_=>-near.Orthogonal()};
                var candidate=centre+offset*radius;
                float travel=candidate.DistanceTo(from);
                float score=travel+(.52f+.71f*Breeze)*(1-offset.Dot(WindDir));
                if(score>=best||stalled is Vector2 old&&old.DistanceSquaredTo(candidate)<.8f)continue;
                if(!RefugePath(from,candidate))continue;
                choice=new Refuge{Active=true,Goal=candidate,Patience=3.5f+.96f*travel};
                best=score;
            }
        }
        foreach(var p in forest)Consider(p,1.52f);
        if(best>7)foreach(var patch in sites)Consider(patch.Center,patch.Tree?1.32f:1.62f);
        return choice;
    }
}
