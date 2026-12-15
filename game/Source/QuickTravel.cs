using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal void GuideMine(){
        guideOpen=journal=false;pin=-1;chamberGoal=-1;toMine=true;
        MarkFruit(MineEntry,Tr("De verlaten mijn"));sniff=8;
    }

    // Arrive beside a landmark. Do not trigger an encounter or consume food.
    private void QuickTravel(){
        if(!journal||demo||benchmark)return;
        bool book=Reading;
        int page=guidePage,slot=book?guideSlot:row;
        bool mine=book?page==20:Foundry;
        bool below=book?mine||page>=15&&slot>0:Underground;
        int region=book?PageWorld:world;
        guideOpen=journal=false;
        if(region!=world)Enter(region);
        toMine=false;chamberGoal=-1;
        if(Underground&&(!below||mine!=Foundry))ReturnOutside();
        if(below&&!Underground)Descend(mine);
        if(Underground){
            if(slot==0&&!book){ReturnOutside();Save();return;}
            var to=Below(slot);
            float z=slot==0?17:to.Y+1.66f;
            Vector2 start=Confine(new(TunnelX(z),z),1.6f);
            start=start.MoveToward(new Vector2(to.X,start.Y),Max(0,Abs(to.X-start.X)-1.75f));
            SetDoorPose(start,slot==0?0:Atan2(start.X-to.X,start.Y-to.Y));
            CaveCamera();BelowStep();
        }else{
            int id=page>=15?10:page>=10?slot+5:slot;
            var targetPoint=book?Cairn(id):AtlasTarget(slot);
            var arrivalPoint=FindLanding(targetPoint,!book&&slot==6?6f:(book?id:slot)==5?2.9f:!book&&slot==4?3.2f:1.9f);
            SetDoorPose(arrivalPoint,Atan2(arrivalPoint.X-targetPoint.X,arrivalPoint.Y-targetPoint.Y));
            Proximity();ObserveNature(.2f);
        }
        crossing=1;emerging=true;threshold=false;
        Chime(1);PulsePad(.17f,.15f,.12f);Save();
    }
    private Vector2 FindLanding(Vector2 goal,float radius){
        float heading=Atan2(-goal.Y,-goal.X);
        for(int ring=0;ring<14;ring++){
            for(int i=0;i<24;i++){
                var p=goal+Vector2.FromAngle(heading+i*2.399963f)*(radius+.55f*ring);
                if(p.Length()>Boundary(Atan2(p.Y,p.X))-1||Height(p.X,p.Y)<.06f)continue;
                bool blocked=false;
                foreach(var t in groundGrid.Near(p.X,p.Y))
                    if(p.DistanceSquaredTo(new(t.X,t.Y))<Square(t.Z+.58f*Featured.Size)){blocked=true;break;}
                if(blocked)continue;
                foreach(var site in sites)
                    if(p.DistanceTo(site.Center)<(site.Tree?1.13f:1.65f)){blocked=true;break;}
                if(blocked||p.DistanceTo(Spot(4)-Vector2.Down*.92f)<2.63f)continue;
                foreach(var g in passages)if(p.DistanceTo(Gate(g))<4)blocked=true;
                if(!blocked)return p;
            }
        }
        return new(0,13);
    }
}
