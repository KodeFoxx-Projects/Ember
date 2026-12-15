using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal int pin=-1,row;
    internal float Heading=>angle;
    internal readonly List<Vector2> forest=[];
    internal ImageTexture? atlas;
    internal Vector2 destination;
    internal Vector2 Waypoint=>pin==5?destination:Spot(target);
    internal string WaypointName=>pin==5?destinationName:entries[target][0];
    internal string destinationName="";
    internal void MarkFruit(Vector2 where,string name){
        pin=pin==5&&where==destination?-1:5;
        destination=where;destinationName=name;sniff=0;messageTimer=0;journal=false;
        if(pin==5)Chime(0);
    }
    internal IEnumerable<(Vector2 point,bool ready,string label)> Orchard(){
        foreach(var p in sites){
            if(p.Id==0)continue;
            bool available=false;
            for(int i=0;i<p.Homes.Length;i++)if(Ripe(p,i)>=1){available=true;break;}
            yield return (p.Center,available,available?Crop(p):"Nog niet rijp");
        }
    }
    internal void Mark(int id){
        pin=pin==id?-1:id;row=id;
        sniff=0;messageTimer=0;journal=false;
        if(pin>=0){target=pin;Chime(0);}
    }
    private void OpenAtlas(){
        row=pin>=0&&pin<5?pin:0;
        if(atlas!=null)return;
        // Derive bathymetry, ridges and trails directly from the playable terrain.
        const int n=640;
        byte[] pixels=new byte[n*n*4];
        var low=new Color(new[]{"629076","a07951","75959f"}[world]);
        var high=new Color(new[]{"baad6c","dca65b","dcebdd"}[world]);
        var deep=new Color("174862");var shore=new Color("5fb9b4");var sand=new Color("f5cf82");
        for(int i=0;i<n;i++)for(int j=0;j<n;j++){
            float x=(j-n/2)*94f/n,z=(i-n/2)*94f/n;
            float radius=Sqrt(x*x+z*z);
            if(radius>46.5f)continue;
            float h=Height(x,z);
            float light=Height(x+.28f,z+.31f)-h;
            float path=3.2f*Sin((z-13)*.24f)-.21f*(13-z)+world*.65f*Sin(z*.37f);
            var col=h<0?deep.Lerp(shore,Exp(h*1.13f)):low.Lerp(high,Ease(.6f,4.7f,h));
            if(h>=0)col=col.Lerp(sand,.68f*(1-Ease(.39f,.79f,Abs(x-path))));
            float contour=Abs(h*1.28f-Round(h*1.28f));
            col*=.94f+light*.64f+.081f*Sin(i*13.8f+j*1.53f)*Cos(j*2.35f)+.109f*(1-Ease(0,.1f,contour));
            if(Abs(h)<.066f)col=col.Lerp(sand,.64f);
            int k=(i*n+j)*4;
            pixels[k]=(byte)Math.Clamp(col.R8,0,255);pixels[k+1]=(byte)Math.Clamp(col.G8,0,255);pixels[k+2]=(byte)Math.Clamp(col.B8,0,255);pixels[k+3]=(byte)(255*(1-Ease(43,46.5f,radius)));
        }
        atlas=ImageTexture.CreateFromImage(Image.CreateFromData(n,n,false,Image.Format.Rgba8,pixels));
    }
}

public partial class Hud
{
    private Vector2 MapCenter=>new(cx-264,cy+21);
    private Vector2 MapPoint(Vector2 p)=>MapCenter+p*6.92f;
    private Vector2 MapSpot(int i)=>MapPoint(new(Game.places[i].X,Game.places[i].Z));
    private void Menu(){
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("031416"),.65f));
        float x=cx-609,y=cy-416;
        Panel(x,y,1218,832,Fade(Ink,.99f),32);
        var center=MapCenter;
        Text("Kaart",x+56,y+76,49,Paper,false,true);
        Text(Game.worldName,x+228,y+72,31,Gold,false,true);
        Text("×",x+1162,y+61,34,Paper,true);
        if(Game.atlas!=null)DrawTextureRect(Game.atlas,new Rect2(center-Vector2.One*325.24f,Vector2.One*650.48f),false);
        DrawArc(center,302,0,Tau,152,Fade(Paper,.4f),1.6f,true);
        for(int i=0;i<48;i++){
            Vector2 dir=Vector2.Up.Rotated(Tau*i/48);
            Line(center+dir*306,center+dir*(i%3==0?314:309),Fade(Gold,.65f));
            if(i%12==0){
                var p=center+dir*325;
                Text((Game.language==0?"NOZW":Game.language==1?"NESW":"NESO")[i/12].ToString(),p.X,p.Y+6,18,Gold,true);
            }
        }
        foreach(var tree in Game.forest){
            var p=MapPoint(tree);
            DrawColoredPolygon([p+new Vector2(0,-5),p+new Vector2(3.9f,3.8f),p+new Vector2(-3.9f,3.8f)],Fade(Ink,.61f));
        }
        void Fruit(Vector2 p,bool ready){
            DrawCircle(p,6,Ink,true,-1,true);
            DrawCircle(p,4.6f,ready?new Color("ff9469"):Dim,true,-1,true);
            Line(p+new Vector2(0,-5),p+new Vector2(4,-9),Paper,2.4f);
        }
        string? fruitName=null;
        Vector2? hovered=null;
        foreach(var (pos,ripe,label) in Game.Orchard()){
            var berry=MapPoint(pos);Fruit(berry,ripe);
            if(berry.DistanceTo(GetLocalMousePosition())<13){fruitName=label;hovered=berry;}
        }
        var player=MapPoint(Game.Pos);
        int selected=Game.row;
        for(int i=0;i<5;i++){
            if(MapSpot(i).DistanceTo(GetLocalMousePosition())<21||Over(x+692,y+146+i*63,467,57))selected=i;
        }
        var mark=hovered??(Game.pin==5&&selected==Game.row?MapPoint(Game.destination):MapSpot(selected));
        if(Game.pin==5)DrawArc(MapPoint(Game.destination),12,0,Tau,30,Gold,2.4f,true);
        for(float d=20;d<mark.DistanceTo(player)-20;d+=11)
            DrawCircle(player.MoveToward(mark,d),2.3f,Paper,true,-1,true);
        for(int i=0;i<5;i++){
            var p=MapSpot(i);
            DrawCircle(p,17,Ink,true,-1,true);
            DrawArc(p,17,0,Tau,34,i==selected?Gold:Paper,i==selected?3:1.5f,true);
            if(Game.pin==i)DrawArc(p,22,0,Tau,38,Gold,2,true);
            Text((i+1).ToString(),p.X,p.Y+6,18,Game.Done(i)?Gold:Paper,true);
        }
        Vector2 forward=Vector2.Up.Rotated(-Game.Heading),side=forward.Orthogonal();
        DrawCircle(player,14,Fade(Ink,.9f),true,-1,true);
        DrawColoredPolygon([player+forward*19,player+side*9-forward*8,player-forward*4,player-side*9-forward*8],Gold);
        if(hovered is Vector2 tip&&fruitName!=null){
            Panel(tip.X-145,tip.Y-63,290,43,Ink,12);
            Text(fruitName,tip.X,tip.Y-35,19,Gold,true);
        }
        Text("Dagboek",x+699,y+77,44,Paper,false,true);
        Text(Game.Score(Game.world)+" / 5",x+1081,y+74,21,Gold,true);
        Text("Kies een plek om te volgen",x+700,y+126,19,Dim);
        for(int i=0;i<5;i++){
            float a=y+146+i*63;
            Panel(x+692,a,467,57,selected==i?new Color("365a49"):new Color("1d3632"),12);
            Text((i+1).ToString(),x+720,a+36,20,Gold,true);
            Text(Game.entries[i][0],x+748,a+36,22,Paper);
            Text(Ceiling(Game.DistanceTo(i))+" m",x+1081,a+36,18,Dim,true);
            Gem(x+1133,a+29,10,Game.Done(i)?Gold:Dim,Game.Done(i));
        }
        var item=Game.entries[selected];
        Text(Game.pin==selected?"Stop met volgen":item[1],x+700,y+500,22,Gold);
        string info=Game.Done(selected)?item[2]:"Je schrijft hier iets na je eerste bezoek.";
        DrawMultilineString(sans,new(x+700,y+536),Game.Tr(info),HorizontalAlignment.Left,460,18,2,Dim);
        Line(new(x+697,y+588),new(x+1153,y+588),Fade(Paper,.21f));
        Text("Reizen",x+700,y+628,28,Paper,false,true);
        for(int i=0;i<3;i++){
            float b=x+692+i*159;
            Panel(b,y+647,151,73,Game.world==i?Moss:Over(b,y+647,151,73)?new Color("365346"):new Color("1c3331"),12);
            Text(new[]{"Zonvallei","Koperwoud","Maanmeer"}[i],b+76,y+677,18,Game.world==i?Gold:Paper,true);
            Text((i+1)+"   ·   "+Game.Score(i)+" / 5",b+76,y+704,16,Dim,true);
        }
        Line(new(x+57,y+757),new(x+1160,y+757),Fade(Paper,.21f));
        Fruit(new(x+67,y+792),true);Text("Fruit",x+84,y+798,18,Dim);
        Gem(x+207,y+792,8,Gold,true);Text("Gevonden",x+225,y+798,18,Dim);
        Keycap("R","Startplek",x+408,y+799);
        Keycap("↑ ↓","Kiezen",x+683,y+799,55);
        Keycap("Enter","Volgen",x+856,y+799,64);
        Keycap("M","Terug",x+1040,y+799);
    }
    private void AtlasClick(Vector2 p){
        float x=p.X-cx+609,y=p.Y-cy+416;
        for(int i=0;i<5;i++)if(p.DistanceTo(MapSpot(i))<21||x>=692&&x<=1159&&y>=146+i*63&&y<203+i*63){Game.Mark(i);return;}
        foreach(var (pos,ready,label) in Game.Orchard()){
            if(p.DistanceTo(MapPoint(pos))>=13)continue;
            if(ready||Game.pin==5&&Game.destination==pos)Game.MarkFruit(pos,label);
            return;
        }
        if(x>=692&&x<1169&&y>=647&&y<720)Game.Command((Key)((int)Key.Key1+(int)((x-692)/159)));
        else if(y>=757&&x>408&&x<600)Game.Command(Key.R);
        else if(y>=757&&x>856&&x<1011)Game.Mark(Game.row);
        else if(x>1134&&y<97||x<0||y<0||x>1218||y>832||y>=757&&x>1040)Game.Command(Key.M);
    }
}
