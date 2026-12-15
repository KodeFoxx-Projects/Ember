using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private sealed class Patch(Vector2 center,int type,int id)
    {
        public readonly Vector2 Center=center;
        public readonly int Type=type,Id=id;
        public bool Tree=>Type==2;
        public MultiMesh Fruit=null!;
        public Transform3D[] Homes=[];
        public MeshInstance3D? Plant;
        public int Start,Count;
        public bool Dirty=true;
    }
    private Patch[] sites=[];
    private Patch? nearPlant,picking;
    private readonly Dictionary<(int world,int site,int index),float> harvests=[];
    private float worldTime,pickDuration,calling,whine,reminder,restRate;
    private bool eaten,fallen;
    private Vector2 approach;
    private float pickSide;
    internal float energy=100,food=92;
    // Keep the 0.1 save fields. Turning a need off freezes it without losing progress.
    internal bool hungerOn=true,staminaOn=true;
    internal bool Hungry=>hungerOn&&food<32;
    internal bool Tired=>staminaOn&&energy<29;
    internal bool Exercising=>staminaOn&&speed>3.55f;
    private float Condition=>1-(hungerOn?.15f*(1-Ease(3,43,food)):0)
        -(staminaOn?.32f*(1-Ease(2,39,energy)):0);
    private void ToggleNeed(bool hunger){
        if(hunger)hungerOn=!hungerOn;
        else staminaOn=!staminaOn;
        if(message is "Een knorrend buikje" or "Zware pootjes")messageTimer=0;
        if(whine>0){voice.Stop();whine=0;}
        hintTimer=5;reminder=6;
    }
    private void Metabolism(float dt){
        if(zen||rest>0){
            if(staminaOn&&energy<100)energy=Min(100,energy+dt*(zen?restRate*1.35f:12.4f));
            return;
        }
        // Actual movement drives exertion. Holding Shift against a rock costs nothing extra.
        float effort=Ease(3.41f,5.91f,speed);
        float swimCost=swim*Ease(.35f,2.4f,speed);
        if(staminaOn){
            float rate=speed<.4f?1.15f:-.09f-.035f*speed-3.15f*effort-.61f*swimCost;
            energy=Math.Clamp(energy+dt*rate,0,100);
        }
        if(hungerOn)food=Max(0,food-dt*(.078f+speed*.051f+effort*.25f+.08f*swimCost));
    }
    internal int language;
    internal string Prompt=>act>0||rest>0?"":nearest>=0?entries[nearest][1]:nearPlant==null?"":Crop(nearPlant);
    private string Crop(Patch p)=>p.Type switch{
        0=>entries[0][1],1=>world==1?"Pluk een pruim":"Eet bosbessen",
        2=>world==1?"Schud een peer los":"Schud een appel los",
        _=>world switch{0=>"Proef een framboos",1=>"Eet een kornoelje",_=>"Proef een kruipbraam"}
    };
    private Vector2 Spot(int id)=>new(places[id].X,places[id].Z);
    private float PickTime=>picking==null?0:pickDuration-act;
    private float TreeRise=>picking?.Tree==true?Ramp(PickTime,.28f,.84f,1.71f,2.14f):0;
    private float TreeSway=>Ramp(PickTime,.75f,.91f,1.57f,2.32f)*Sin((PickTime-.9f)*15)*.086f;
    private float TreePush=>TreeRise*(.53f+.47f*Sin((PickTime-.9f)*15));
    private float BiteTime=>picking?.Tree==true?PickTime-1.77f:PickTime;
    private float Chew=>Ramp(BiteTime,.73f,.84f,1.34f,1.57f)*(.5f+.5f*Cos(BiteTime*29));
    private float Reach=>picking!=null?Ramp(BiteTime,.1f,.73f,.97f,1.46f)*(picking.Tree?.98f:.54f):
        act>0&&action is 1 or 3?Ramp(1.6f-act,0,.49f,1.08f,1.6f):0;
    private Vector3 Nose=>head.ToGlobal(new(0,.026f,Featured.Id switch{"arctic"=>-.398f,"fennec"=>-.446f,"red"=>-.478f,"gray"=>-.491f,_=>-.521f}));
    private void ResetLife(){
        zen=false;zenAge=0;pin=-1;nearPlant=picking=null;calling=whine=0;
        lake.SetShaderParameter("clock",tick);
    }
    private void Proximity(){
        nearest=-1;nearPlant=null;
        float best=2.28f;
        for(int i=0;i<5;i++)if(DistanceTo(i)<(i==4?3.5:2.28))nearest=i;
        foreach(var p in sites){
            float d=location.DistanceTo(p.Center);
            if(d<best){best=d;nearPlant=p;}
        }
        if(pin>=0&&location.DistanceTo(Waypoint)<(pin==4?3.4f:2.14f)){pin=-1;sniff=0;}
    }
    private float Ripe(Patch p,int i){
        if(demo||!harvests.TryGetValue((world,p.Id,i),out float when))return 1;
        return Ease(when-19,when,worldTime);
    }
    private bool Pick(Patch patch){
        if(!demo&&hungerOn&&food>=99.5f&&!(patch.Id==0&&!Done(0))){
            act=0;Talk(false,"full");Say("Buikje vol","De rest is voor straks.",2.2f);return false;
        }
        var dir=(location-patch.Center).Normalized();
        int start=-1;float best=float.MaxValue;
        int batch=patch.Tree?1:2;
        for(int i=0;i<patch.Homes.Length;i+=batch){
            var v=patch.Homes[i].Origin;
            var sidePoint=new Vector2(-dir.Y,dir.X);
            float sign=Mathf.AngleDifference(Atan2(dir.X,dir.Y),yaw)<0?-1:1;
            float cost=(location-sidePoint*sign*.74f).DistanceTo(new(v.X,v.Z));
            if(cost<best&&Ripe(patch,i)>=1){best=cost;start=i;}
        }
        if(start<0){
            Talk(false);Say("Nog niet rijp","Laat de vruchten nog even groeien.",2.4f);act=0;return false;
        }
        patch.Start=start;patch.Count=batch;
        picking=patch;eaten=fallen=false;sniff=0;
        action=patch.Id==0?0:5;act=pickDuration=patch.Tree?3.44f:1.67f;
        approach=patch.Center+dir*(patch.Tree?1.12f*Featured.Size:.66f+.95f*Featured.Size);
        angle=Atan2(dir.X,dir.Y);
        pickSide=Mathf.AngleDifference(angle,yaw)<0?-1:1;
        messageTimer=0;return true;
    }
    private void LifeStep(float dt){
        if(picking!=null){
            if(!demo){
                var retreat=picking.Tree?Forward(angle)*(.46f*Featured.Size*Ease(1.43f,2.1f,PickTime)):Vector2.Zero;
                location=location.MoveToward(approach-retreat,dt*3.1f);
            }
            if(!fallen&&picking.Tree&&PickTime>.84f){fallen=true;Scatter(XZ(picking.Center,actor.Position.Y+1.43f));}
            if(!eaten&&BiteTime>.84f){
                eaten=true;
                Voice("bite");
                if(!demo){
                    for(int i=picking.Start;i<picking.Start+picking.Count;i++)
                        harvests[(world,picking.Id,i)]=worldTime+158+24*picking.Type+18*Sin(tick*2);
                    if(hungerOn)food=Min(100,food+16+6*picking.Type+4*Sin(tick*3));
                    Save();
                }
            }
        }
        if(demo)return;
        Metabolism(dt);
        if(zen||rest>0)return;
        reminder=Max(0,reminder-dt);
        if((Hungry||Tired)&&reminder==0&&act==0&&calling==0&&messageTimer==0){
            whine=2.8f;Voice("whine");reminder=48;
            Say(Hungry?"Een knorrend buikje":"Zware pootjes",Hungry?"Zoek fruit op de kaart en eet met E.":"Ga zitten met X om uit te rusten.",4);
        }
    }
    private void UpdateHarvest(){
        foreach(var patch in sites){
            bool active=picking==patch;
            if(!active&&!patch.Dirty)continue;
            patch.Dirty=active;
            float phase=active?PickTime:0;
            float sway=patch.Tree?(active?TreeSway:0):
                Ramp(phase,.23f,.58f,.78f,1.33f)*Sin(phase*17)*.09f;
            var pivot=XZ(patch.Center,Height(patch.Center.X,patch.Center.Y));
            var rotation=new Basis(new Vector3(Cos(angle),0,-Sin(angle)),sway);
            if(patch.Plant!=null)patch.Plant.Basis=rotation;
            for(int i=0;i<patch.Homes.Length;i++){
                var home=patch.Homes[i];var pos=pivot+rotation*(home.Origin-pivot);
                float scale=Ripe(patch,i);
                if(scale<1)patch.Dirty=true;
                if(active&&i>=patch.Start&&i<patch.Start+patch.Count){
                    float t=BiteTime-(i-patch.Start)*.044f;
                    if(patch.Tree&&t>-.25f){
                        float u=Math.Clamp((t+.25f)/.66f,0,1);
                        var end=approach+Forward(angle)*.55f*Featured.Size+new Vector2(Cos(angle),-Sin(angle))*(pickSide*.34f*Featured.Size);
                        var dest=XZ(end,Height(end.X,end.Y)+.118f);
                        pos=pos.Lerp(dest,u);
                        pos.Y+=(home.Origin.Y-dest.Y)*u*(1-u)+.097f*Abs(Sin(Max(0,t-.41f)*21))*(1-Ease(.41f,.68f,t));
                    }
                    pos=pos.Lerp(Nose-Vector3.Up*.069f,Ease(patch.Tree?.59f:.34f,.78f,t));
                    scale=1-Ease(.72f,.91f,t);
                }
                patch.Fruit.SetInstanceTransform(i,new(home.Basis.Scaled(Vector3.One*Max(.001f,scale)),pos));
            }
        }
    }
    private void Talk(bool yes=true,string? mood=null){
        if(calling>0||picking!=null||rest>0)return;
        calling=.87f;
        Voice(mood??(yes?"call":"no"));
        if(!yes)return;
        if(location.DistanceTo(Spot(2))<5){Flee();return;}
        if(Height(location.X,location.Y)<.41f||nearest==1){
            Droplets(nearest==1?places[1]:Nose);Foley("splash");return;
        }
        if(!zen&&CallDeer()){
            greetingTime=.001f;messageTimer=sniff=orbit=0;return;
        }
        foreach(var tree in forest){
            if(tree.DistanceTo(location)>2.6f)continue;
            Scatter(GroundAt(tree,1.54f));break;
        }
        CallBird();
    }
}
