using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Hud
{
    private void GuideScreen(){
        float x=cx-609,y=cy-416;
        int page=Game.Chapter,slot=Game.Slot;
        bool found=Game.Known(page,slot);
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("041718"),.67f));
        Panel(x,y,1218,832,Fade(Ink,.99f),34);
        Text("Veldgids",x+56,y+81,51,Paper,false,true);
        float headingWidth=roman.GetStringSize(Game.Tr("Veldgids"),HorizontalAlignment.Left,-1,51).X;
        Text(Game.NoteCount+" / "+Game.TotalNotes,x+86+headingWidth,y+77,23,Gold);
        Text(Game.Tr("Meditaties")+"    "+Game.Unlocked+" / 5",x+954,y+75,21,Gold,true);
        Text("×",x+1162,y+71,34,Paper,true);
        Line(new(x+56,y+110),new(x+1162,y+110),Fade(Paper,.22f));
        for(int i=0;i<Game.ChapterCount;i++)
            Panel(x+56+i*446f/Game.ChapterCount,y+139,18,5,i==page?Gold:Fade(Paper,.21f),3);
        foreach(int sign in new[]{-1,1}){
            float b=x+278+sign*196;
            DrawCircle(new(b,y+201),26,Over(b-27,y+174,54,54)?Moss:new Color("29433b"),true,-1,true);
            Text(sign==1?"›":"‹",b,y+211,34,Paper,true);
        }
        string chapter=Game.Tr(Game.ChapterName(page));
        int heading=roman.GetStringSize(chapter,HorizontalAlignment.Left,-1,31).X>326?26:31;
        Text(chapter,x+278,y+212,heading,Gold,true,true);
        for(int i=0;i<5;i++){
            float v=y+262+i*94;
            bool known=Game.Known(page,i);
            Panel(x+55,v,446,81,i==slot?Moss:Over(x+55,v,446,81)?new Color("365346"):new Color("1e3733"),16);
            Gem(x+86,v+41,10,known?Gold:Dim,known);
            string label=known?Game.NoteName(page,i):Game.LockedLabel(i);
            int fontSize=21;
            while(fontSize>16&&sans.GetStringSize(label,HorizontalAlignment.Left,-1,fontSize).X>345)fontSize--;
            Text(label,x+112,v+48,fontSize,i==slot?Paper:known?Gold:Dim);
            if(i==slot)Text("›",x+474,v+50,30,Paper,true);
        }
        Panel(x+540,y+139,624,580,new Color("203c35"),25);
        float left=x+585;
        string place=Game.Tr(Game.ChapterName(page)).ToUpperInvariant();
        Text(place+"     /     0"+(slot+1),left,y+201,18,Gold);
        Paw(x+1104,y+194,23,Gold);
        string title=found?Game.NoteName(page,slot):Game.LockedLabel(slot);
        int size=36;
        while(size>23&&roman.GetStringSize(title,HorizontalAlignment.Left,-1,size).X>533)size--;
        Text(title,left,y+269,size,Paper,false,true);
        string body=found?Game.NoteBody:Game.NoteClue;
        int bodySize=22;
        while(bodySize>17&&sans.GetMultilineStringSize(body,HorizontalAlignment.Left,533,bodySize).Y>171)bodySize--;
        DrawMultilineString(sans,new(left,y+325),body,HorizontalAlignment.Left,533,bodySize,-1,Paper);
        if(found){
            string url=Game.SourceName;
            if(Over(left,y+480,532,56))Panel(left-8,y+480,544,56,Moss,14);
            ControlBadge("U",PadGlyph.X,"Bron",left,y+515);
            Text(url+"   ↗",left+151,y+515,18,Gold);
        }
        Line(new(left,y+554),new(left+531,y+554),Fade(Paper,.24f));
        if(Game.IslandPage){
            bool unlocked=Game.HasMeditation(Game.PageWorld);
            Text(unlocked?"Meditatie":"Nog te ontdekken",left,y+608,18,Dim);
            Text(unlocked?Game.MeditationTitle(Game.PageWorld+1):"Meditatie",left,y+652,27,Gold,false,true);
            Panel(left+262,y+592,276,66,Over(left+262,y+592,276,66)?Moss:new Color("315749"),16);
            ControlBadge("Enter",PadGlyph.A,Game.PageHere?"Volg het spoor":"Reis en volg",left+275,y+633,65);
        }else{
            Text("Ga rustig op ontdekking",left,y+611,26,Gold,false,true);
            DrawMultilineString(sans,new(left,y+648),Game.Tr("Volg op de kaart een ruit naar een stapel stenen. Elk eiland heeft een eigen meditatie."),HorizontalAlignment.Left,531,18,-1,Dim);
        }
        Line(new(x+56,y+755),new(x+1162,y+755),Fade(Paper,.22f));
        ControlBadge("← →",PadGlyph.DPadLR,"Hoofdstuk",x+58,y+800,64);
        ControlBadge("↑ ↓",PadGlyph.DPadUD,"Kiezen",x+332,y+800,55);
        if(Game.IslandPage)ControlBadge("G",PadGlyph.R3,"Snelreizen",x+511,y+800);
        ControlBadge("M",PadGlyph.View,"Kaart",x+754,y+800);
        ControlBadge("Esc",PadGlyph.B,"Terug",x+1006,y+800,53);
    }
    private void GuideClick(Vector2 p){
        float x=p.X-cx+609,y=p.Y-cy+416;
        if(x<0||y<0||x>1218||y>832||x>1119&&y<110||y>754&&x>=990){Game.Command(Key.Escape);return;}
        if(y>754&&x>=503&&x<742&&Game.IslandPage){Game.Command(Key.G);return;}
        if(y>754&&x>=742){Game.Command(Key.M);return;}
        if(x>=55&&x<=501){
            if(y>=122&&y<161){Game.SelectChapter((int)((x-55)*Game.ChapterCount/446f));return;}
            if(y>=168&&y<=232){Game.Command(x<278?Key.Left:Key.Right);return;}
            if(y>=262&&y<732&&(y-262)%94<=81)Game.SelectNote((int)((y-262)/94));
        }
        if(x>=585&&x<=1120&&y>=480&&y<=536)Game.Command(Key.U);
        if(Game.IslandPage&&x>=847&&x<=1123&&y>=592&&y<=658)Game.Command(Key.Enter);
    }
}
