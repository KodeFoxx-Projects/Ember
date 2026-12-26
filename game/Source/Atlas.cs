using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal int pin=-1,row;
    internal static readonly Vector2 IceLake=new(70,-54);
    internal int AtlasRows=>Underground?6:world==2?7:6;
    internal Vector2 AtlasTarget(int index)=>index==6?IceLake:index==5||City?Cairn(index):Spot(index);
    internal static readonly string[] CityStops=["Het viaduct","De koperen reiger","De tramhalte","Het uitzichtpunt","De moestuin"];
    internal int CityScore{
        get{
            int count=0;
            for(int i=0;i<5;i++)if(Known(CityChapter,i))count++;
            return count;
        }
    }
    internal float Heading=>angle;
    internal readonly List<Vector2> forest=[];
    internal ImageTexture? atlas;
    internal Vector2 destination;
    internal Vector2 Waypoint=>pin==5?destination:Spot(target);
    internal string WaypointName{
        get{
            if(pin!=5)return entries[target][0];
            if(!Underground&&world==2&&destination==IceLake)return Tr("Bevroren meer");
            if(Underground){
                if(EchoChamber)for(int i=0;i<3;i++)if(bellSites[i]==destination)return Tr("Klanksteen")+" "+(i+1);
                for(int i=0;i<AtlasRows;i++)if(Below(i)==destination)return BelowName(i);
            }
            for(int i=0;i<=secrets.Length;i++)if(Cairn(i)==destination)return City&&i<5?Tr(CityStops[i]):CairnName(i);
            return destinationName;
        }
    }
    internal string destinationName="";
    internal void MarkFruit(Vector2 where,string name){
        pin=pin==5&&where==destination?-1:5;
        if(!Underground&&(pin<0||where!=Cairn(5))){chamberGoal=-1;toMine=false;}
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
        chamberGoal=-1;toMine=false;
        if(City&&id<5){row=id;FollowCairn(id);return;}
        if(id>=5){
            row=id;
            MarkFruit(AtlasTarget(id),id==6?"Bevroren meer":Depths[world]);
            if(pin==5)sniff=8;
            return;
        }
        pin=pin==id?-1:id;row=id;
        sniff=0;messageTimer=0;journal=false;
        if(pin>=0){target=pin;Chime(0);}
    }
    private void OpenAtlas(){
        if(Underground){row=0;return;}
        row=pin>=0&&pin<5?pin:0;
        if(pin==5)for(int i=City?0:5;i<AtlasRows;i++)if(AtlasTarget(i)==destination)row=i;
        int index=City?RegionCount:world;
        atlas??=mapCache[index];
        if(atlas!=null)return;
        // Derive bathymetry, ridges and trails directly from the playable terrain.
        const int n=640;
        byte[] pixels=new byte[n*n*4];
        var low=new Color(new[]{"629076","a07951","75959f","8eae84","baa16e","476a60"}[index]);
        var high=new Color(new[]{"baad6c","dca65b","dcebdd","ffd3e4","ffe0ad","abbf8c"}[index]);
        var deep=new Color("174862");var shore=new Color("5fb9b4");var sand=new Color("f5cf82");
        System.Threading.Tasks.Parallel.For(0,n,i=>{
            for(int j=0;j<n;j++){
                float x=(j-n/2)*400f/n,z=(i-n/2)*400f/n;
                float radius=Sqrt(x*x+z*z);
                float border=Boundary(Atan2(z,x));
                if(radius>border+2.3f)continue;
                float h=Height(x,z);
                float light=Height(x+.28f,z+.31f)-h;
                float path=TrailX(z);
                var col=h<0?deep.Lerp(shore,Exp(h*1.13f)):low.Lerp(high,Ease(.6f,4.7f,h));
                if(h>=0)col=col.Lerp(sand,.68f*(1-Ease(.39f,.79f,Abs(x-path))));
                float contour=Abs(h*1.28f-Round(h*1.28f));
                col*=.94f+light*.64f+.081f*Sin(i*13.8f+j*1.53f)*Cos(j*2.35f)+.109f*(1-Ease(0,.1f,contour));
                if(OnIce(x,z))col=col.Lerp(new Color("95ecff"),.88f);
                if(Abs(h)<.066f)col=col.Lerp(sand,.64f);
                int k=(i*n+j)*4;
                pixels[k]=(byte)Math.Clamp(col.R8,0,255);pixels[k+1]=(byte)Math.Clamp(col.G8,0,255);pixels[k+2]=(byte)Math.Clamp(col.B8,0,255);pixels[k+3]=(byte)(255*(1-Ease(border,border+2.3f,radius)));
            }
        });
        using var image=Image.CreateFromData(n,n,false,Image.Format.Rgba8,pixels);
        atlas=mapCache[index]=ImageTexture.CreateFromImage(image);
    }
}

public partial class Hud
{
    private static readonly Color CityAccent=new("ffbc8f");
    // Both drawing and hit testing use this same 3 by 2 travel grid.
    private static Rect2 TravelTile(int index)=>new(692+158*(index%3),640+55*(index/3),152,50);
    private void TravelTiles(float x,float y){
        for(int i=0;i<=Valley.RegionCount;i++){
            bool city=i==Valley.RegionCount;
            bool active=city?Game.City:!Game.City&&Game.world==i;
            var box=TravelTile(i);
            float left=x+box.Position.X,top=y+box.Position.Y;
            var accent=city?CityAccent:Gold;
            var fill=city?new Color("433238"):new Color("1c3331");
            if(active)fill=city?new Color("78493b"):Moss;
            else if(!Game.usingGamepad&&Over(left,top,box.Size.X,box.Size.Y))fill=fill.Lightened(.14f);
            Panel(left,top,box.Size.X,box.Size.Y,fill,10);
            if(active)Panel(left+5,top+9,3,32,accent,2);
            Text((i+1).ToString(),left+22,top+32,20,accent,true);
            Text(city?"Stadsrand":Valley.Regions[i],left+39,top+20,15,city||active?accent:Paper);
            Text((city?Game.CityScore:Game.Score(i))+" / 5",left+39,top+40,14,Dim);
            if(city){
                // Three copper towers and a beacon, drawn without font symbols.
                for(int j=0;j<3;j++){
                    float height=j==1?14:7+j;
                    DrawRect(new Rect2(left+85+j*7,top+41-height,5,height),accent);
                }
                DrawCircle(new(left+94.5f,top+24),1.45f,accent);
            }
            if(Game.usingGamepad&&(Game.City?i==1:city))
                DrawPadIcon(PadGlyph.DPadLR,left+131,top+32);
        }
    }
    private Vector2 MapCenter=>new(cx-264,cy+21);
    private Vector2 MapPoint(Vector2 p)=>MapCenter+p*(650.48f/400f);
    private Vector2 MapAnchor(int i)=>MapPoint(new(Game.places[i].X,Game.places[i].Z));
    // The first two memories sit on opposite banks, only a few metres apart.
    private Vector2 MapSpot(int i){
        if(Game.City)return MapPoint(Game.AtlasTarget(i));
        if(i>=5)return MapPoint(Game.AtlasTarget(i));
        var a=MapAnchor(i);
        if(i>1)return a;
        var away=a-MapAnchor(1-i);
        return a+away.Normalized()*Max(0,(38-away.Length())*.5f);
    }
    private void Menu(){
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("031416"),.65f));
        float x=cx-609,y=cy-416;
        Panel(x,y,1218,832,Fade(Ink,.99f),32);
        var center=MapCenter;
        Text("Kaart",x+56,y+76,49,Paper,false,true);
        Text(Game.worldName,x+228,y+72,31,Gold,false,true);
        Panel(x+440,y+34,230,54,Over(x+440,y+34,230,54)?Moss:new Color("27463e"),17);
        ControlBadge("H",PadGlyph.Y,"Veldgids",x+452,y+69);
        Text(Game.NoteCount+"/"+Game.TotalNotes,x+632,y+68,15,Gold,true);
        Text("×",x+1162,y+61,34,Paper,true);
        if(Game.atlas!=null)DrawTextureRect(Game.atlas,new Rect2(center-Vector2.One*325.24f,Vector2.One*650.48f),false);
        Vector2 Rim(float a)=>MapPoint(Vector2.FromAngle(a)*Game.Boundary(a));
        for(int i=0;i<180;i++)Line(Rim(Tau*i/180),Rim(Tau*(i+1)/180),Fade(Paper,.55f),1.5f);
        for(int i=0;i<48;i++){
            Vector2 dir=Vector2.Up.Rotated(Tau*i/48);
            Line(center+dir*306,center+dir*(i%3==0?314:309),Fade(Gold,.65f));
            if(i%12==0){
                var p=center+dir*325;
                Text((Game.language==0?"NOZW":Game.language==1?"NESW":"NESO")[i/12].ToString(),p.X,p.Y+6,18,Gold,true);
            }
        }
        var treeTint=Fade(Ink,.61f);
        foreach(var tree in Game.forest){
            var p=MapPoint(tree);
            poly3[0]=new(p.X,p.Y-3);poly3[1]=new(p.X+2.5f,p.Y+2.4f);poly3[2]=new(p.X-2.5f,p.Y+2.4f);
            DrawColoredPolygon(poly3,treeTint);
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
        foreach(var entry in Game.passages){
            var cave=MapPoint(Valley.Gate(entry));
            bool hover=cave.DistanceTo(GetLocalMousePosition())<22;
            DrawCircle(cave,17,hover?Moss:Ink,true,-1,true);
            DrawArc(cave+Vector2.Down*4,9,PI,Tau,24,Gold,4,true);
            Line(cave+new Vector2(-10,6),cave+new Vector2(10,6),Gold,2);
            if(hover){fruitName=Valley.Regions[(int)entry.Z];hovered=cave;}
        }
        for(int i=0;i<=Game.secrets.Length;i++){
            if(Game.City&&i<5)continue; // Draw numbered landmarks above the route.
            var p=MapPoint(Game.Cairn(i));
            bool found=Game.SiteKnown(i);
            DrawCircle(p,13,Ink,true,-1,true);
            if(i==5){
                DrawArc(p+Vector2.Down*3,7,PI,Tau,18,new Color("a6effa"),3,true);
                Gem(p.X,p.Y+3,4,Gold,true);
            }else if(i==10){
                DrawArc(p,7,0,Tau,18,new Color("a6effa"),2,true);
                if(found)DrawCircle(p,4,Gold);
            }else Gem(p.X,p.Y,9,found?Gold:Paper,found);
            if(p.DistanceTo(GetLocalMousePosition())<16){fruitName=Game.CairnName(i);hovered=p;}
        }
        var player=MapPoint(Game.Pos);
        int selected=Game.row;
        int spacing=Game.world==2?51:59;
        for(int i=0;i<Game.AtlasRows&&!Game.usingGamepad;i++){
            if(MapSpot(i).DistanceTo(GetLocalMousePosition())<17||Over(x+692,y+146+i*spacing,467,spacing-4))selected=i;
            if(Game.City&&i<5&&MapSpot(i).DistanceTo(GetLocalMousePosition())<17){
                fruitName=Valley.CityStops[i];hovered=MapSpot(i);
            }
        }
        if(Game.world==2){
            var lake=MapSpot(6);
            DrawCircle(lake,17,Ink,true,-1,true);
            DrawArc(lake,17,0,Tau,32,selected==6?Gold:new Color("88eafa"),2,true);
            for(int j=0;j<6;j++){
                var axis=Vector2.Up.Rotated(Tau*j/6);
                Line(lake,lake+axis*12,Paper,2);
                for(int sign=-1;sign<=1;sign+=2)Line(lake+axis*6,lake+axis*10+axis.Orthogonal()*3*sign,Paper,1.5f);
            }
        }
        if(Game.usingGamepad)hovered=null;
        var mark=hovered??(Game.pin==5&&selected==Game.row&&selected<5?MapPoint(Game.destination):MapSpot(selected));
        if(Game.pin==5)DrawArc(MapPoint(Game.destination),12,0,Tau,30,Gold,2.4f,true);
        for(float d=20;d<mark.DistanceTo(player)-20;d+=11)
            DrawCircle(player.MoveToward(mark,d),2.3f,Paper,true,-1,true);
        for(int i=0;i<5;i++){
            var p=MapSpot(i);
            bool done=Game.City?Game.SiteKnown(i):Game.Done(i);
            Color accent=Game.City?CityAccent:Gold;
            DrawCircle(p,14,Game.City&&done?accent:Ink,true,-1,true);
            DrawArc(p,14,0,Tau,34,i==selected||Game.City?accent:Paper,i==selected?3:1.5f,true);
            if(Game.City?Game.pin==5&&Game.destination==Game.Cairn(i):Game.pin==i)DrawArc(p,18,0,Tau,38,Gold,2,true);
            Text((i+1).ToString(),p.X,p.Y+6,18,done?(Game.City?Ink:Gold):Paper,true);
        }
        Vector2 forward=Vector2.Up.Rotated(-Game.Heading),side=forward.Orthogonal();
        DrawCircle(player,10,Fade(Ink,.9f),true,-1,true);
        DrawColoredPolygon([player+forward*13,player+side*7-forward*6,player-forward*3,player-side*7-forward*6],Gold);
        if(hovered is Vector2 tip&&fruitName!=null){
            Panel(tip.X-145,tip.Y-63,290,43,Ink,12);
            Text(fruitName,tip.X,tip.Y-35,19,Gold,true);
        }
        Text(Game.City?"Stadsontdekkingen":"Dagboek",x+699,y+77,Game.City?29:44,Paper,false,true);
        Text((Game.City?Game.CityScore:Game.Score(Game.world))+" / 5",x+1081,y+74,21,Game.City?CityAccent:Gold,true);
        Panel(x+928,y+90,227,46,Over(x+928,y+90,227,46)?Moss:new Color("315749"),13);
        ControlBadge("G",PadGlyph.R3,"Snelreizen",x+940,y+122);
        Text("Kiezen",x+700,y+122,19,Dim);
        for(int i=0;i<Game.AtlasRows;i++){
            float a=y+146+i*spacing,mid=a+(spacing-4)*.5f;
            Panel(x+692,a,467,spacing-4,selected==i?new Color("365a49"):new Color("1d3632"),12);
            if(i<5)Text((i+1).ToString(),x+720,mid+7,20,Game.City?CityAccent:Gold,true);
            else if(i==5)DrawArc(new(x+720,mid+6),9,PI,Tau,24,Gold,3,true);
            else for(int j=0;j<3;j++){
                var v=Vector2.Up.Rotated(PI*j/3)*11;
                Line(new Vector2(x+720,mid)-v,new Vector2(x+720,mid)+v,Paper,2);
            }
            Text(i<5?(Game.City?Valley.CityStops[i]:Game.entries[i][0]):i==5?Valley.Depths[Game.world]:"Bevroren meer",x+748,mid+7,21,i<5?Paper:new Color("a6effa"));
            Text(Ceiling(Game.Pos.DistanceTo(Game.AtlasTarget(i)))+" m",x+1081,mid+7,18,Dim,true);
            if(i<5){
                bool done=Game.City?Game.SiteKnown(i):Game.Done(i);
                Gem(x+1133,mid,10,done?(Game.City?CityAccent:Gold):Dim,done);
            }
        }
        bool following=selected<5&&!Game.City?Game.pin==selected:Game.pin==5&&Game.destination==Game.AtlasTarget(selected);
        string title=selected<5?(Game.City?"Volg het spoor":Game.entries[selected][1]):selected==5?"Bij de ingang":"Op het ijs";
        Text(following?"Stop met volgen":title,x+700,y+527,21,Gold);
        string info=selected==6?"Volg het spoor naar het ijs in het noordoosten.":selected==5?"Volg het spoor en daal af bij de blauwe boog.":
            Game.City?Game.CairnName(selected):Game.Done(selected)?Game.entries[selected][2]:"Je schrijft hier iets na je eerste bezoek.";
        DrawMultilineString(sans,new(x+700,y+551),Game.Tr(info),HorizontalAlignment.Left,460,17,2,Dim);
        Line(new(x+697,y+588),new(x+1153,y+588),Fade(Paper,.21f));
        if(Game.FriendHere){
            Paw(x+961,y+618,14,Gold);
            Text("Ree begroet",x+985,y+624,18,Gold);
        }
        Text("Reizen",x+700,y+628,28,Paper,false,true);
        if(Game.usingGamepad){
            DrawPadIcon(PadGlyph.LB,x+814,y+620);
            DrawPadIcon(PadGlyph.RB,x+862,y+620);
        }
        TravelTiles(x,y);
        Line(new(x+57,y+757),new(x+1160,y+757),Fade(Paper,.21f));
        Fruit(new(x+67,y+792),true);Text("Fruit",x+84,y+798,18,Dim);
        Gem(x+207,y+792,8,Gold,true);Text("Gevonden",x+225,y+798,18,Dim);
        DrawArc(new(x+386,y+797),8,PI,Tau,24,Gold,3,true);Text("Grot",x+402,y+798,18,Dim);
        ControlBadge("R",PadGlyph.X,"Startplek",x+481,y+799);
        ControlBadge("↑ ↓",PadGlyph.DPadUD,"Kiezen",x+683,y+799,55);
        ControlBadge("Enter",PadGlyph.A,"Volgen",x+856,y+799,64);
        ControlBadge("M",PadGlyph.B,"Terug",x+1040,y+799);
    }
    private void AtlasClick(Vector2 p){
        float x=p.X-cx+609,y=p.Y-cy+416;
        if(x>=928&&x<=1155&&y>=90&&y<=136){Game.Command(Key.G);return;}
        if(x>=440&&x<670&&y>=34&&y<88){Game.Command(Key.H);return;}
        int spacing=Game.world==2?51:59;
        for(int i=0;i<Game.AtlasRows;i++)if(x>=692&&x<=1159&&y>=146+i*spacing&&y<142+(i+1)*spacing){Game.Mark(i);return;}
        if(Game.world==2&&p.DistanceTo(MapSpot(6))<17){Game.Mark(6);return;}
        for(int i=0;i<=Game.secrets.Length;i++)if(p.DistanceTo(MapPoint(Game.Cairn(i)))<(i==10?8:16)){Game.FollowCairn(i);return;}
        for(int i=0;i<5;i++)if(p.DistanceTo(MapSpot(i))<21){Game.Mark(i);return;}
        foreach(var entry in Game.passages){
            var point=Valley.Gate(entry);
            if(p.DistanceTo(MapPoint(point))<22){Game.MarkFruit(point,Valley.Regions[(int)entry.Z]);return;}
        }
        foreach(var (pos,ready,label) in Game.Orchard()){
            if(p.DistanceTo(MapPoint(pos))>=13)continue;
            if(ready||Game.pin==5&&Game.destination==pos)Game.MarkFruit(pos,label);
            return;
        }
        for(int i=0;i<=Valley.RegionCount;i++)if(TravelTile(i).HasPoint(new Vector2(x,y))){
            Game.Command((Key)((int)Key.Key1+i));return;
        }
        if(y>=757&&x>408&&x<600)Game.Command(Key.R);
        else if(y>=757&&x>856&&x<1011)Game.Mark(Game.row);
        else if(x>1134&&y<97||x<0||y<0||x>1218||y>832||y>=757&&x>1040)Game.Command(Key.M);
    }
}
