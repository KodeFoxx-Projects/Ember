using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal static readonly string[] Regions=["Zonvallei","Koperwoud","Maanmeer","Bloesemdal","Duinbaai"];
    internal const int RegionCount=5;
    private const int AllMemories=(1<<(RegionCount*5))-1;
    internal Vector3[] passages=[];
    internal Vector3[] secrets=[];
    private Vector2? outerPool;
    internal static Vector2 Gate(Vector3 entry)=>new(entry.X,entry.Y);
    internal float crossing;
    private int doorway=-1;
    private float arrival;
    internal float Boundary(float a){
        float r=113+17*Sin(2*a+world*1.1f)+13*Sin(3*a+world*1.72f)+
            8*Cos(5*a+.6f*world)+5*Sin(9*a-.84f*world)+2.4f*Cos(13*a+world);
        float accent=world switch{
            0=>12*Cos(2*a+.5f)+5*Sin(5*a),
            1=>8-11*Cos(2*a-.18f),
            2=>7*Sin(11*a)+3*Cos(18*a-.8f),
            3=>8+11*Cos(5*a-2),
            _=>8+10*Cos(3*a-4)
        };
        float rim=1.21f*(r+accent*(154-r)/(162-r))+6*Sin(7*a+.4f*world)+4*Cos(11*a-2*world);
        return City?rim+Min(186-rim,15)*Min(1,1+Sin(a)):rim;
    }
    private void Travel(float dt){
        if(choosing||demo||photo||zen||act>0)return;
        if(arrival>0){arrival=Max(0,arrival-dt);crossing=Ease(0,1.3f,arrival);return;}
        if(doorway<0){
            for(int i=0;i<passages.Length;i++){
                float gap=location.DistanceTo(Gate(passages[i]));
                if(gap<6.2f&&messageTimer<=0)Say(Regions[(int)passages[i].Z],"Loop de grot in om verder te reizen.",2.7f);
                if(gap<1.88f){doorway=i;Chime(2);break;}
            }
            return;
        }
        crossing=Min(1,crossing+dt*1.66f);
        if(crossing<1)return;
        int direction=doorway;
        Enter((int)passages[direction].Z);
        var exitPoint=Gate(passages[1-direction]);
        location=exitPoint-exitPoint.Normalized()*5.5f;
        angle=yaw=Atan2(exitPoint.X,exitPoint.Y);
        UpdatePose(0);Camera(1);
        crossing=1;arrival=1.3f;
        Say(worldName,hour,4.2f);Save();
    }

    private readonly Dictionary<string,string> names=[];
    private LineEdit nameBox=null!;
    internal const string PadLetters="ABCDEFGHIJKLMNOPQRSTUVWXYZÀÂÉÈÊËÎÏÔÙÛÜÇŸ- '0123456789.";
    internal int letter;
    internal bool upper;
    private void EditPadName(JoyButton key){
        int n=PadLetters.Length;
        switch(key){
            case JoyButton.DpadLeft:letter=(letter+n-1)%n;break;
            case JoyButton.DpadRight:letter=(letter+1)%n;break;
            case JoyButton.DpadUp:letter=(letter+n-9)%n;break;
            case JoyButton.DpadDown:letter=(letter+9)%n;break;
            case JoyButton.Y:upper=!upper;break;
            case JoyButton.X:
                if(nameBox.HasSelection())nameBox.DeleteText(nameBox.GetSelectionFromColumn(),nameBox.GetSelectionToColumn());
                else if(nameBox.CaretColumn>0)nameBox.DeleteText(nameBox.CaretColumn-1,nameBox.CaretColumn);
                break;
            case JoyButton.A:
                if(nameBox.HasSelection())nameBox.DeleteText(nameBox.GetSelectionFromColumn(),nameBox.GetSelectionToColumn());
                char ch=PadLetters[letter];
                nameBox.InsertTextAtCaret((upper?ch:char.ToLowerInvariant(ch)).ToString());upper=false;
                break;
        }
    }
    internal bool Naming=>nameBox.Visible;
    internal string PersonalName=>names.GetValueOrDefault(Featured.Id,"");
    private void SetupNames(CanvasLayer layer){
        nameBox=new LineEdit{Visible=false,MaxLength=16,Alignment=HorizontalAlignment.Center,
            ClearButtonEnabled=true,SelectAllOnFocus=true,Size=new Vector2(448,60)};
        nameBox.AddThemeFontSizeOverride("font_size",27);
        nameBox.AddThemeColorOverride("font_color",new Color("ffe6aa"));
        layer.AddChild(nameBox);
        nameBox.TextSubmitted+=_=>CloseName(true);
    }
    private void EditName(){
        letter=0;upper=true;
        nameBox.Position=GetViewport().GetVisibleRect().Size*.5f-new Vector2(224,43);
        nameBox.Text=PersonalName;nameBox.PlaceholderText=Tr(Featured.Name);
        nameBox.Show();nameBox.GrabFocus();nameBox.SelectAll();
    }
    private void CloseName(bool confirm){
        if(confirm){names[Featured.Id]=nameBox.Text.Trim();Save();}
        nameBox.Hide();nameBox.ReleaseFocus();
    }
}

public partial class Hud
{
    private void Personalize(){
        DrawRect(new Rect2(0,0,w,h),Fade(new Color("041617"),.75f));
        Panel(cx-264,cy-153,528,290,Ink,25);
        Text("Geef je vos een naam",cx,cy-82,32,Paper,true,true);
        Panel(cx-224,cy+47,209,55,Moss,13);
        Text("Terug",cx-118,cy+82,22,Paper,true);
        Panel(cx+15,cy+47,209,55,Gold,13);
        Text("Bewaren",cx+118,cy+82,22,Ink,true,false,false);
        if(!Game.usingGamepad)return;
        DrawPadIcon(PadGlyph.B,cx-193,cy+74);DrawPadIcon(PadGlyph.Menu,cx+195,cy+74);
        Panel(cx-264,cy+147,528,275,Ink,22);
        for(int i=0;i<Valley.PadLetters.Length;i++){
            float x=cx-216+54*(i%9),y=cy+173+35*(i/9);
            bool active=i==Game.letter;
            if(active)Panel(x-23,y-16,46,33,Gold,8);
            char ch=Valley.PadLetters[i];
            Text(ch==' '?"␣":(Game.upper?ch:char.ToLowerInvariant(ch)).ToString(),x,y+7,20,active?Ink:Paper,true);
        }
        ControlBadge("",PadGlyph.A,"Letter",cx-233,cy+398);
        ControlBadge("",PadGlyph.X,"Wissen",cx-85,cy+398);
        ControlBadge("",PadGlyph.Y,"Aa",cx+120,cy+398);
    }
}
