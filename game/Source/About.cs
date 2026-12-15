using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal const string Repository="https://github.com/KodeFoxx-Projects/Ember";
    internal bool about,linkError;
    private bool aboutFromSettings;
    private bool AboutKey(Key key){
        if(!about){
            if(key!=Key.I)return false;
            aboutFromSettings=settings;
            settings=about=true;linkError=false;stamp=0;
        }else if(key is Key.I or Key.Escape or Key.O or Key.F1){
            about=false;settings=aboutFromSettings;stamp=0;
        }else if(key is Key.Enter or Key.KpEnter){
            if(!capturing)linkError=OS.ShellOpen(Repository)!=Error.Ok;
        }
        return true;
    }
}

public partial class Hud
{
    private void AboutButton(float x,float y){
        Panel(x,y,244,48,Over(x,y,244,48)?Moss:Fade(Ink,.83f),24);
        Text("Over Ember",x+105,y+31,20,Paper,true);
        Line(new(x+198,y+13),new(x+198,y+35),Fade(Dim,.4f));
        if(Game.usingGamepad)DrawPadIcon(PadGlyph.View,x+220,y+24);
        else Text("I",x+220,y+31,19,Gold,true);
    }
    private void AboutScreen(){
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("041617"),.68f));
        float x=cx-441,y=cy-348;
        Panel(x,y,882,696,Ink,36);
        Text("×",x+839,y+52,34,Paper,true);
        Fox(new(cx,y+82),48);
        for(int i=1;i<=3;i++)foreach(int s in new[]{-1,1}){
            float d=71+i*34;
            Gem(cx+s*d,y+85-12*Sin(i*1.6f),i==2?7:4,Fade(Gold,1-.16f*i),true);
        }
        Text("Over Ember",cx,y+199,54,Paper,true,true);
        Text(Game.Tr("Versie")+"  "+Valley.Build+"     ·     "+Game.Tr("Build")+"  "+Valley.BuildNumber,cx,y+242,20,Gold,true);
        Line(new(x+98,y+269),new(x+784,y+269),Fade(Paper,.16f));
        void Paragraph(string key,float baseline,int size,Color color){
            var words=Game.Tr(key).Split(' ');
            string line="";
            foreach(string word in words){
                string next=line.Length==0?word:line+" "+word;
                if(sans.GetStringSize(next,HorizontalAlignment.Left,-1,size).X>768&&line.Length>0){
                    Text(line,cx,baseline,size,color,true);
                    line=word;baseline+=34;
                }else line=next;
            }
            Text(line,cx,baseline,size,color,true);
        }
        Paragraph("Ik ben Yves Schelpe. Vossen hebben een speciaal plekje in mijn hart.",y+314,23,Paper);
        Paragraph("Ik maakte Ember als meditatiespel. Wandel op je eigen tempo, luister naar de wind of ga gewoon even zitten.",y+397,23,Paper);
        Paragraph("Fork Ember gerust en maak er je eigen avontuur van.",y+492,21,Dim);
        Text(Game.linkError?"GitHub openen lukt niet":Valley.Repository,cx,y+551,19,Game.linkError?Gold:Dim,true);
        Panel(x+103,y+589,244,61,Over(x+103,y+589,244,61)?new Color("335446"):Moss,19);
        if(Game.usingGamepad){DrawPadIcon(PadGlyph.B,x+164,y+620);Text("Terug",x+192,y+628,21,Paper);}
        else Text("Esc    "+Game.Tr("Terug"),x+225,y+628,21,Paper,true);
        Panel(x+371,y+589,408,61,Over(x+371,y+589,408,61)?new Color("ffe9ab"):Gold,19);
        if(Game.usingGamepad){DrawPadIcon(PadGlyph.A,x+418,y+620);Text(Game.Tr("Open op GitHub")+"    ↗",x+588,y+628,23,Ink,true,false,false);}
        else Text(Game.Tr("Open op GitHub")+"    ↗",x+575,y+628,23,Ink,true,false,false);
    }
    private bool AboutClick(Vector2 p){
        if(Game.about){
            float x=p.X-cx+441,y=p.Y-cy+348;
            if(x<0||y<0||x>882||y>696||x>=801&&y<81||x>=103&&x<=347&&y>=589&&y<=650)
                Game.Command(Key.Escape);
            else if(x>=371&&x<=779&&y>=589&&y<=650||x>=172&&x<=710&&y>=521&&y<=565)
                Game.Command(Key.Enter);
            return true;
        }
        if(!Game.choosing&&!Game.settings)return false;
        var origin=Game.settings?new Vector2(cx+145,cy-400):new Vector2(w-471,40);
        if(!new Rect2(origin,new Vector2(244,48)).HasPoint(p))return false;
        Game.Command(Key.I);
        return true;
    }
}
