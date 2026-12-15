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

    // Only search when the rain starts, or if an animal was driven out of cover.
    // Try the sheltered side of an actual tree, then a fruit shrub in open meadows.
    private void FindRefuge(ref Refuge refuge,Vector2 from,float threshold,float dt,bool startled){
        if(startled||Shelter<.14f){
            refuge=default;
            return;
        }
        if(!refuge.Active&&Shelter<threshold)return;
        if(refuge.Active){
            if(refuge.Arrived(from))return;
            refuge.Patience-=dt;
            if(refuge.Patience>0)return;
        }
        var best=float.PositiveInfinity;
        Vector2 goal=from;
        void Consider(Vector2 centre,float radius){
            float d=centre.DistanceSquaredTo(from);
            if(d>best||d<.01f)return;
            var near=(from-centre).Normalized();
            for(int i=0;i<4;i++){
                var offset=i switch{0=>WindDir,1=>near,2=>near.Orthogonal(),_=>-near.Orthogonal()};
                var candidate=centre+offset*radius;
                if(!FreeMeadow(candidate))continue;
                // Don't aim through a trunk or across the pond.
                if(!FreeMeadow(from.Lerp(candidate,.5f))||!FreeMeadow(from.Lerp(candidate,.78f)))continue;
                goal=candidate;best=d;return;
            }
        }
        foreach(var p in forest)Consider(p,1.52f);
        if(best>8*8)foreach(var patch in sites)Consider(patch.Center,patch.Tree?1.32f:1.62f);
        refuge=new Refuge{Active=true,Goal=goal,Patience=7f};
    }
}
