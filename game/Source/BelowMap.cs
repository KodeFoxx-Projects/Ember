using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Hud
{
    private Vector2 CavePoint(Vector2 at)=>new Vector2(cx-271,cy+9)+(at+Vector2.Down*((Game.CaveDepth-23)*.5f))*(578f/(Game.CaveDepth+23));
    private void BelowMap(){
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("031416"),.68f));
        float x=cx-609,y=cy-416;
        Panel(x,y,1218,832,Fade(Ink,.99f),32);
        Text("Kaart",x+56,y+76,49,Paper,false,true);
        Text(Game.worldName,x+228,y+72,31,Gold,false,true);
        Panel(x+853,y+34,230,54,Over(x+853,y+34,230,54)?Moss:new Color("27463e"),17);
        ControlBadge("H",PadGlyph.Y,"Veldgids",x+864,y+69);
        Text(Game.NoteCount+"/"+Game.TotalNotes,x+1040,y+68,15,Gold,true);
        Text("×",x+1162,y+61,34,Paper,true);
        Panel(x+54,y+113,556,626,new Color("0d1d21"),22);
        var glow=new Color("a6effa");
        // Draw the same cross sections used to carve the walkable passage.
        for(int band=0;band<3;band++){
            var hue=new Color(band==0?"486464":band==1?"314949":"233d40");
            for(int j=0;j<=4*(Game.CaveDepth+23);j++){
                float z=-Game.CaveDepth+j*.25f,r=Game.TunnelRadius(z)-band*.64f,c=Game.TunnelX(z);
                Line(CavePoint(new(c-r,z)),CavePoint(new(c+r,z)),hue,4);
                if(band==2&&j%4==0)DrawCircle(CavePoint(new(c,z)),1.9f,Fade(glow,.48f),true,-1,true);
            }
        }
        Text("Onder de grond",x+663,y+156,21,Gold);
        Text(Game.CaveTitle,x+661,y+218,40,Paper,false,true);
        for(int i=0;i<Game.AtlasRows;i++){
            var spot=CavePoint(Game.Below(i));
            float top=y+241+82*i;
            bool found=i is 0 or 5||Game.Known(Game.DeepChapter,i);
            bool hover=spot.DistanceTo(GetLocalMousePosition())<22||Over(x+657,top,500,74);
            bool current=Game.pin==5&&Game.destination==Game.Below(i);
            Color tint=i is 0 or 5?glow:found?Gold:Dim;
            Panel(x+657,top,500,74,hover?new Color("365346"):Game.row==i?Moss:new Color("1e3733"),16);
            DrawCircle(spot,18,Ink,true,-1,true);
            if(current||Game.row==i||hover)DrawArc(spot,21,0,Tau,36,current?Gold:glow,2,true);
            if(i is 0 or 5)DrawArc(spot+Vector2.Down*4,9,PI,Tau,24,glow,4,true);
            else Text(i.ToString(),spot.X,spot.Y+7,20,tint,true);
            Gem(x+684,top+39,10,tint,found);
            Text(Game.BelowName(i),x+711,top+47,22,Paper);
            Text(Ceiling(Game.Pos.DistanceTo(Game.Below(i)))+" m",x+1117,top+46,17,tint,true);
        }
        if(Game.EchoChamber)for(int j=0;j<3;j++)Gem(CavePoint(Game.BellSite(j)).X,CavePoint(Game.BellSite(j)).Y,6,Gold,true);
        Panel(x+338,y+766,234,50,Over(x+338,y+766,234,50)?Moss:new Color("315749"),13);
        ControlBadge("G",PadGlyph.R3,"Snelreizen",x+354,y+799);
        var fox=CavePoint(Game.Pos);
        var f=Vector2.Up.Rotated(-Game.Heading);
        DrawCircle(fox,10,Ink,true,-1,true);
        DrawCircle(fox,6,Paper,true,-1,true);
        Line(fox+f*10,fox+f*20,Gold,4);
        ControlBadge("R",PadGlyph.X,"Naar buiten",x+60,y+799);
        ControlBadge("↑ ↓",PadGlyph.DPadUD,"Kiezen",x+660,y+799,55);
        ControlBadge("Enter",PadGlyph.A,"Volgen",x+845,y+799,64);
        ControlBadge("M",PadGlyph.B,"Terug",x+1040,y+799);
    }
    private void BelowClick(Vector2 p){
        float x=p.X-cx+609,y=p.Y-cy+416;
        if(y>=757&&x>=338&&x<=572){Game.Command(Key.G);return;}
        if(x>=853&&x<1083&&y>=34&&y<88){Game.Command(Key.H);return;}
        for(int i=0;i<Game.AtlasRows;i++)
            if(p.DistanceTo(CavePoint(Game.Below(i)))<22||x>=657&&x<=1157&&y>=241+82*i&&y<315+82*i){
                Game.TrackBelow(i);return;
            }
        if(y>=757&&x>40&&x<295)Game.Command(Key.R);
        else if(y>=757&&x>845&&x<1011)Game.TrackBelow(Game.row);
        else if(x>1134&&y<97||x<0||y<0||x>1218||y>832||y>=757&&x>1040)Game.Command(Key.M);
    }
}
