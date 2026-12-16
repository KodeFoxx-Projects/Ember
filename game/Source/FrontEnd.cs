using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Hud
{
    private float Left=>Max(65,w*.049f);
    private float Top=>(h-900)*.5f;
    private static readonly Color Moss=new("224036");
    private bool Over(float x,float y,float a,float b)=>new Rect2(x,y,a,b).HasPoint(GetLocalMousePosition());
    private void Head(Vector2 p,float r,Valley.Fox spec){
        var c=spec.Colors;
        DrawCircle(p,r,Fade(Ink,.75f),true,-1,true);
        Vector2 Point(float x,float y)=>p+new Vector2(x*r,y*r);
        foreach(int s in new[]{-1,1}){
            float height=spec.Id switch{"arctic"=>.45f,"fennec"=>.86f,_=>.7f};
            float width=spec.Id=="fennec"?.78f:.62f;
            if(spec.Id=="arctic")DrawCircle(Point(s*.44f,-.41f),r*.25f,c[0],true,-1,true);
            else DrawColoredPolygon([Point(s*.09f,-.18f),Point(s*width,-height),Point(s*.55f,.01f)],c[0]);
            DrawColoredPolygon([Point(s*.24f,-.21f),Point(s*width*.89f,-height*.78f),Point(s*.49f,-.03f)],c[6]);
            DrawColoredPolygon([Point(0,-.4f),Point(s*.48f,-.21f),Point(s*.7f,.13f),Point(0,.61f)],s>0?c[0]:c[1]);
            DrawColoredPolygon([Point(s*.53f,.026f),Point(s*.74f,.22f),Point(0,.66f),Point(0,.4f)],c[2]);
            DrawCircle(Point(s*.31f,.067f),.071f*r,Ink,true,-1,true);
        }
        DrawCircle(Point(0,.478f),.095f*r,Ink,true,-1,true);
    }
    private void UtilityButtons(){
        float x=w-68;
        foreach(float a in new[]{x-70,x}){
            DrawCircle(new(a,64),26,Over(a-26,38,52,52)?Moss:Fade(Ink,.62f),true,-1,true);
            DrawArc(new(a,64),26,0,Tau,58,Fade(Paper,.4f),1.2f,true);
        }
        Vector2 center=new(x,64);
        DrawArc(center,9.3f,0,Tau,32,Paper,3,true);
        DrawArc(center,3.2f,0,Tau,24,Paper,1.8f,true);
        for(int i=0;i<8;i++){
            Vector2 d=Vector2.Right.Rotated(Tau*i/8);
            Line(center+d*9,center+d*13.4f,Paper,3.4f);
        }
        for(int i=0;i<4;i++){
            var a=Vector2.One.Rotated(PI*.5f*i);
            var b=Vector2.Right.Rotated(PI*.5f*i);
            Vector2 corner=new Vector2(x-70,64)+a*(Game.Fullscreen?4:11);
            float gap=Game.Fullscreen?7:-7;
            Line(corner,corner+b*gap,Paper,2.4f);Line(corner,corner+(a-b)*gap,Paper,2.4f);
        }
        if(Over(x-100,32,131,64)){
            bool gear=GetLocalMousePosition().X>x-35;
            Panel(w-282,101,244,42,Fade(Ink,.91f));
            Text(gear?"Instellingen   ·   O":"Volledig scherm   ·   G",w-160,129,18,Paper,true);
        }
    }
    private void StartScreen(){
        float x=Left,y=Top;
        Fox(new(x+36,y+82),36);
        Text("Ember",x+94,y+107,75,Paper,false,true);
        Text("K I E S   J E   V O S",x+4,y+179,18,Gold);
        if(Game.usingGamepad)DrawPadIcon(PadGlyph.DPadUD,x+397,y+171);
        else Text("↑   ↓",x+397,y+179,22,Paper,true);
        for(int i=0;i<Game.foxes.Length;i++){
            var spec=Game.foxes[i];float a=y+204+i*91;
            bool chosen=i==Game.preview;
            if(chosen||Over(x,a,443,81)){
                Panel(x,a,443,81,chosen?new Color("284a40"):Fade(Moss,.63f),17);
                if(chosen){
                    box.BgColor=Colors.Transparent;box.BorderColor=Gold;box.SetBorderWidthAll(2);
                    DrawStyleBox(box,new Rect2(x,a,443,81));box.SetBorderWidthAll(0);
                }
            }
            Head(new(x+46,a+41),31,spec);
            Text(spec.Name,x+96,a+38,28,chosen?Gold:Paper,false,true);
            Text(spec.Latin,x+97,a+64,17,Dim);
            if(chosen)Gem(x+407,a+41,9,Gold,true);
        }
        float d=y+690;
        Line(new(x,d-19),new(x+443,d-19),Fade(Paper,.21f));
        Text("Demomodus",x+2,d+23,24,Paper);
        if(Game.usingGamepad)DrawPadIcon(PadGlyph.Y,x+309,d+14);
        else Text("D",x+309,d+21,17,Dim,true);
        Panel(x+367,d-5,74,37,Game.showDemo?Gold:new Color("50655e"),19);
        DrawCircle(new(x+(Game.showDemo?423:386),d+13.5f),13,Game.showDemo?Ink:Paper,true,-1,true);
        Text(Game.showDemo?"De vos verkent zelf de vijf werelden.":"Zet aan om de vos zelf op pad te laten gaan.",x+2,d+59,18,Dim);
        Panel(x,y+765,443,44,Over(x,y+765,443,44)?Moss:Fade(Ink,.71f),14);
        Text("Benchmark starten",x+19,y+794,19,Paper);
        if(Game.usingGamepad)DrawPadIcon(PadGlyph.RB,x+405,y+787);
        else Text("K",x+409,y+794,18,Gold,true);
        float b=y+823;
        Panel(x,b,443,66,Over(x,b,443,74)?new Color("ffe9ab"):Gold,19);
        DrawColoredPolygon([new(x+29,b+26),new(x+29,b+48),new(x+46,b+37)],Ink);
        Text(Game.showDemo?"Demo starten":Game.Resuming?"Verder spelen":"Spelen",x+67,b+43,27,Ink,false,false,false);
        if(Game.usingGamepad)DrawPadIcon(PadGlyph.A,x+399,b+33);
        else Text("Enter  ↵",x+373,b+42,18,Ink,true,false,false);
        float column=w*.674f;
        Text(Game.PersonalName.Length>0?Game.PersonalName:Game.Featured.Name,column,h-135,55,Paper,true,true);
        Text(Game.Featured.Detail,column,h-90,22,Paper,true);
        Panel(column-172,h-74,344,50,Over(column-172,h-74,344,50)?Moss:Fade(Ink,.7f),19);
        ControlBadge("N",PadGlyph.X,"Naam",column-149,h-42);
        if(Game.usingGamepad){
            DrawPadIcon(PadGlyph.RS,column+6,h-49);
            Text("Draaien",column+30,h-42,16,Dim);
        }else Text("Sleep om te draaien",column+67,h-42,16,Dim,true);
        DrawGamepadStatus(w-684,46);
        AboutButton(w-471,40);
        UtilityButtons();
    }
    private static readonly string[] Labels=["Bewegen","Shift om te rennen","Cameragevoeligheid","Volledig scherm","Beeldkwaliteit","Geluid","Muziek","Omgevingsgeluid","Taal","Weer    ·    R","Vermoeidheid","Honger","Meditatiestem"];
    private const float RowHeight=39;
    private static float Row(int i)=>i switch{
        8=>90,0 or 1 or 2=>165+42*i,10 or 11=>324+42*(i-10),
        3 or 4=>441+42*(i-3),9=>525,12=>726,_=>600+42*(i-5)
    };
    private void Preferences(){
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("041617"),.68f));
        float x=cx-531,y=cy-438;
        Panel(x,y,1062,876,Fade(Ink,.99f),28);
        Text("Instellingen",x+51,y+73,46,Paper,false,true);
        AboutButton(cx+145,cy-400);
        Text("×",x+1014,y+62,35,Paper,true);
        for(int i=0;i<Labels.Length;i++){
            float a=y+Row(i);
            if(i is 0 or 3 or 5 or 10)Text(i==0?"B E S T U R I N G":i==10?"V E R Z O R G I N G":i==3?"B E E L D":"G E L U I D",x+52,a-12,16,Gold);
            bool active=Game.setting==i;
            Panel(x+40,a,599,RowHeight,active?new Color("315345"):Over(x+40,a,599,RowHeight)?Moss:new Color("192f2d"),10);
            Text(Labels[i],x+62,a+27,21,Paper);
            Text("‹",x+354,a+30,31,Gold,true);
            Text(Game.SettingValue(i),x+465,a+27,19,active?Gold:Paper,true);
            Text("›",x+575,a+30,31,Gold,true);
        }
        Line(new(x+671,y+97),new(x+671,y+731),Fade(Paper,.17f));
        if(Game.usingGamepad){
            Text("C O N T R O L L E R",x+704,y+126,17,Gold);
            PadGlyph[] pads=[PadGlyph.X,PadGlyph.B,PadGlyph.Y,PadGlyph.RB,PadGlyph.View,PadGlyph.A,PadGlyph.RT,PadGlyph.RS,PadGlyph.DPadUD,PadGlyph.R3,PadGlyph.DPadLR,PadGlyph.LS,PadGlyph.Menu];
            string[] padLabels=["Onderzoeken","Roepen","Zitten","Ruiken","Kaart","Springen","Rennen","Rondkijken","Zoomen","Fotomodus","Weer","Stappen","Instellingen"];
            for(int i=0;i<pads.Length;i++){
                float rowY=y+179+i*46;
                DrawPadIcon(pads[i],x+726,rowY-8);
                Text(padLabels[i],x+762,rowY,20,Paper);
            }
            DrawPadIcon(PadGlyph.DPadUD,cx-258,y+774);Text("Kiezen",cx-230,y+782,19,Dim);
            DrawPadIcon(PadGlyph.DPadLR,cx-68,y+774);Text("Wijzigen",cx-40,y+782,19,Dim);
            DrawPadIcon(PadGlyph.B,cx+138,y+774);Text("Terug",cx+166,y+782,19,Dim);
        }else{
            Text("T O E T S E N",x+704,y+126,17,Gold);
            string[] keys=["E","T","X","F","M","Spatie","Shift","J  L","+  −","P","R","G","O"];
            string[] labels=["Onderzoeken","Roepen","Zitten","Ruiken","Kaart","Springen","Rennen","Rondkijken","Zoomen","Fotomodus","Weer","Volledig scherm","Instellingen"];
            for(int i=0;i<keys.Length;i++)Keycap(keys[i],labels[i],x+702,y+179+i*46,88);
            Text("↑ ↓   Kiezen        ← →   Wijzigen        Esc   Terug",cx,y+782,19,Dim,true);
        }
        DrawGamepadStatus(x+428,y+44);
        if(!Game.choosing){
            Panel(x+156,y+803,362,49,Moss,13);
            if(Game.usingGamepad){
                DrawPadIcon(PadGlyph.Y,x+258,y+828);
                Text("Startscherm",x+286,y+836,20,Paper);
            }else Text("V    Startscherm",x+337,y+836,20,Paper,true);
        }
        Panel(Game.choosing?x+350:x+551,y+803,362,49,Gold,13);
        Text("Klaar",Game.choosing?cx:x+732,y+836,21,Ink,true,false,false);
    }
    private bool MenuClick(Vector2 p){
        if(Game.settings){
            float u=p.X-cx+531,v=p.Y-cy+438;
            if((u>956&&v<94)||(v>=803&&(Game.choosing||u>531))||u<0||u>1062||v<0||v>876)Game.Command(Key.Escape);
            else if(v>=803&&!Game.choosing)Game.Command(Key.V);
            else if(u>40&&u<639)for(int i=0;i<Labels.Length;i++)if(v>=Row(i)&&v<Row(i)+RowHeight)Game.Adjust(i,u>=321&&u<465?-1:1);
            return true;
        }
        if(p.DistanceTo(new(w-68,64))<31){Game.Command(Key.O);return true;}
        if(p.DistanceTo(new(w-138,64))<31){Game.Command(Key.F11);return true;}
        if(Game.report){
            if(p.Y>=cy+209&&p.Y<cy+276&&p.X>=cx-357&&p.X<=cx+357)Game.Command(p.X<cx-94?Key.Escape:Key.Enter);
            return true;
        }
        if(Game.choosing){
            if(Abs(p.X-w*.674f)<172&&p.Y>h-74&&p.Y<h-24){Game.Command(Key.N);return true;}
            float u=p.X-Left,v=p.Y-Top;
            if(u>=0&&u<=443){
                if(v>=204&&v<659)Game.Command((Key)((int)Key.Key1+(int)((v-204)/91)));
                if(v>=672&&v<765)Game.Command(Key.D);
                if(v>=765&&v<=809)Game.Command(Key.K);
                if(v>=823&&v<=889)Game.Command(Key.Enter);
            }
            return true;
        }
        if(Game.demo){
            if(p.Y>h-110&&p.X>w-310)Game.Command(Key.Escape);
            return true;
        }
        if(!Game.zen&&!Game.journal&&(p.DistanceTo(new(81,78))<44||p.Y>h-92&&p.X>w-380&&p.X<w-220)){Game.Command(Key.V);return true;}
        return false;
    }
    private void Demonstration(){
        Panel(46,39,311,55,Fade(Ink,.69f),28);
        DrawCircle(new(74,67),6,Gold,true,-1,true);
        Text("DEMO",95,74,19,Gold);
        Text(Game.worldName,184,75,25,Paper,false,true);
        Panel(w-278,h-96,230,51,Fade(Ink,.65f),25);
        if(Game.usingGamepad)ControlBadge("Esc",PadGlyph.B,"Demo stoppen",w-258,h-63);
        else Text("Esc    Demo stoppen",w-163,h-63,20,Paper,true);
        if(Game.messageTimer>0){
            Panel(cx-342,h-163,684,119,Fade(Ink,.64f),23);
            Text(Game.message,cx,h-113,37,Gold,true,true);
            Text(Game.line,cx,h-72,22,Paper,true);
        }
        UtilityButtons();
        if(Game.SceneFade>0)DrawRect(new Rect2(0,0,w,h),Fade(Ink,Game.SceneFade));
    }
}
