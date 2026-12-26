using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private Hud hud=null!;
    private ColorRect shade=null!;
    private ShaderMaterial gradient=null!;
    private void SetupUi(){
        var layer=new CanvasLayer();AddChild(layer);
        shade=new ColorRect{MouseFilter=Control.MouseFilterEnum.Ignore,Material=gradient=new ShaderMaterial{
            Shader=CachedShader("frame")}};
        layer.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        hud=new Hud{Game=this,MouseFilter=Control.MouseFilterEnum.Ignore};layer.AddChild(hud);
        SetupNames(layer);
        hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }
    private bool ClickHud(Vector2 p)=>hud!=null&&hud.Click(p);
    private bool quietFrame,lastHudPad;
    private bool? menuShader;
    private static readonly StringName BreathFrameParam="breath_frame";
    private float breathFrame,frameWave;
    private void RefreshHud(){
        bool visible=!photo||settings;
        if(hud.Visible!=visible)hud.Visible=shade.Visible=visible;
        bool menu=choosing&&!Intro;
        if(menuShader!=menu){gradient.SetShaderParameter(ChoosingParam,menu);menuShader=menu;}
        if(!zen||choosing)breathFrame=0;
        if(breathFrame>0||frameLit){
            gradient.SetShaderParameter(BreathFrameParam,new Vector3(breathFrame,frameWave,pattern));
            frameLit=breathFrame>0;
        }
        // Godot retains the letterbox drawing. Redraw it once as the overlay
        // fades, and immediately on hover, resizing, settings or movement.
        bool padChanged=lastHudPad!=usingGamepad;lastHudPad=usingGamepad;
        bool still=!padChanged&&visible&&zen&&!GuidedBreath&&!demo&&!settings&&!journal&&crossing<=0&&zenAge>=4.2f&&MeditationLabel<=0&&!hud.ShowRestControls;
        if(visible&&!(still&&quietFrame))hud.QueueRedraw();
        quietFrame=still;
    }
    private bool frameLit;
}

public partial class Hud : Control
{
    public Valley Game=null!;
    private static readonly Color Ink=new("122322"),Paper=new("fff6df"),Gold=new("ffd27b"),Dim=new("bbccc3");
    private readonly Font roman=new SystemFont{FontNames=["Georgia","Baskerville","serif"]};
    private readonly Font sans=new SystemFont{FontNames=["Avenir Next","Helvetica Neue","Segoe UI","sans-serif"],FontWeight=550};
    private readonly StyleBoxFlat box=new(){AntiAliasing=true};
    private readonly Vector2[] poly3=new Vector2[3],poly4=new Vector2[4],poly5=new Vector2[5];
    private float w,h,cx,cy;
    private static Color Fade(Color c,float a)=>new(c,a);
    private void Panel(float x,float y,float a,float b,Color c,int radius=14){
        box.BgColor=c;box.SetCornerRadiusAll(radius);DrawStyleBox(box,new Rect2(x,y,a,b));
    }
    private void Line(Vector2 a,Vector2 b,Color c,float width=1.6f)=>DrawLine(a,b,c,width,true);
    private void Text(string s,float x,float y,int size,Color c,bool center=false,bool serif=false,bool shade=true){
        s=Game.Tr(s);
        Font font=serif?roman:sans;
        if(center)x-=font.GetStringSize(s,HorizontalAlignment.Left,-1,size).X*.5f;
        Vector2 p=new(Round(x),Round(y));
        if(shade)DrawStringOutline(font,p+new Vector2(0,1),s,HorizontalAlignment.Left,-1,size,4,new Color(0,0,0,.24f*c.A));
        DrawString(font,p,s,HorizontalAlignment.Left,-1,size,c);
    }
    private void Gem(float x,float y,float s,Color c,bool filled){
        poly5[0]=new(x,y-s);poly5[1]=new(x+s*.78f,y);poly5[2]=new(x,y+s);poly5[3]=new(x-s*.78f,y);poly5[4]=poly5[0];
        if(filled)DrawColoredPolygon(poly5,c);else DrawPolyline(poly5,c,1.8f,true);
    }
    private void Paw(float x,float y,float r,Color col){
        DrawCircle(new(x,y+.24f*r),r*.41f,col,true,-1,true);
        for(int i=0;i<4;i++){
            float a=(i-1.5f)*.72f;
            DrawCircle(new(x+.69f*r*Sin(a),y-.71f*r*Cos(a)),r*.195f,col,true,-1,true);
        }
    }
    private void Fox(Vector2 p,float s){
        DrawCircle(p,s,Fade(Ink,.49f),true,-1,true);
        DrawArc(p,s,0,Tau,75,Fade(Paper,.8f),1.6f,true);
        Vector2 Point(float x,float y)=>p+new Vector2(x*s,y*s);
        foreach(int sign in new[]{-1,1}){
            DrawColoredPolygon([Point(.54f*sign,-.56f),Point(.18f*sign,-.29f),Point(0,-.32f),Point(0,.39f),Point(.47f*sign,.025f)],Gold);
            DrawColoredPolygon([Point(.47f*sign,-.055f),Point(.66f*sign,.14f),Point(.034f*sign,.556f),Point(0,.32f)],Paper);
            Line(Point(.19f*sign,.045f),Point(.31f*sign,-.016f),Ink,2);
        }
        DrawCircle(Point(0,.435f),s*.089f,Ink,true,-1,true);
    }
    private void Keycap(string key,string label,float x,float y,float width=35){
        Panel(x,y-25,width,34,Fade(Ink,.66f),8);
        box.BgColor=Colors.Transparent;box.BorderColor=Fade(Paper,.28f);box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(8);DrawStyleBox(box,new Rect2(x,y-25,width,34));box.SetBorderWidthAll(0);
        Text(key,x+width/2,y,18,Paper,true);
        if(label.Length>0)Text(label,x+width+11,y,20,Paper);
    }
    private float Bearing(){
        var d=Game.Waypoint-Game.Pos;
        return Mathf.Wrap(Atan2(d.X,-d.Y)+Game.Facing,-PI,PI);
    }
    private void Compass(){
        float y=65;
        for(int i=-24;i<24;i++){
            var a=Mathf.Wrap(i*PI/24+Game.Facing,-PI,PI);
            if(Abs(a)>.94f)continue;
            float x=cx+a*233,f=1-Pow(Abs(a)/.94f,2);
            if(i%12==0)Text((Game.language==0?"NOZW":Game.language==1?"NESW":"NESO")[(i/12+4)%4].ToString(),x,y+6,21,Fade(Paper,f),true);
            else Line(new(x,y-3),new(x,y+(i%3==0?6:1)),Fade(Paper,f*.86f),2);
        }
        DrawColoredPolygon([new(cx-5,39),new(cx+5,39),new(cx,46)],Gold);
        if(Game.Tracking||Game.pin>=0){
            float a=Bearing();
            float x=cx+Math.Clamp(a,-.88f,.88f)*233;
            Gem(x,88,9,Gold,true);
            if(Abs(a)>.88f)Text(a>0?"›":"‹",x+Sign(a)*18,96,28,Gold,true);
            Text(Game.Tr(Game.WaypointName)+"   ·   "+Ceiling(Game.Pos.DistanceTo(Game.Waypoint))+" m",cx,126,23,Paper,true);
        }
    }
    private void InGame(){
        if(Game.Meeting)return;
        Head(new(81,78),37,Game.Featured);
        Text(Game.PersonalName.Length>0?Game.PersonalName:Game.worldName,135,81,39,Paper,false,true);
        Text((Game.PersonalName.Length>0?Game.Tr(Game.worldName)+"   ·   ":"")+Game.Tr(Game.SkyLabel).ToUpperInvariant(),137,110,16,Gold);
        Compass();
        if(Game.InChoir)ChoirGuide();
        UtilityButtons();
        Panel(w-387,37,104,54,Fade(Ink,.46f),27);
        Paw(w-358,65,17,Gold);
        Text(Game.Score(Game.world)+" / 5",w-332,72,21,Paper);
        DrawCircle(new(w-222,64),27,Fade(Ink,.55f),true,-1,true);
        foreach(int i in new[]{-1,1})Line(new(w-222+i*5,55),new(w-222+i*5,73),Paper,4);
        for(int i=0;!Game.Underground&&i<Game.places.Length;i++){
            if(Game.Done(i)&&Game.pin!=i||Game.nearest==i||(Game.Tracking&&(Game.pin==5||Game.target!=i)))continue;
            var p=Game.places[i]+Vector3.Up*(i==4?2.45f:1.55f+.08f*Sin(Game.tick*2+i));
            if(!Game.cam.IsPositionInFrustum(p)||(!Game.Tracking&&Game.pin!=i&&Game.DistanceTo(i)>12))continue;
            var xy=Game.cam.UnprojectPosition(p);
            if(xy.Y<138||xy.Y>h-128)continue;
            Gem(xy.X,xy.Y,15,Fade(Ink,.48f),true);Gem(xy.X,xy.Y,12,Gold,false);Gem(xy.X,xy.Y,5,Paper,true);
        }
        if(Game.messageTimer>0&&Game.DoorPrompt==""){
            float length=Max(450,sans.GetStringSize(Game.Tr(Game.line),HorizontalAlignment.Left,-1,20).X+64);
            Panel(cx-length/2,h-224,length,104,Fade(Ink,.8f),26);
            Text(Game.message,cx,h-181,32,Gold,true,true);
            Text(Game.line,cx,h-146,20,Paper,true);
        }else if(Game.Prompt!=""||Game.CallHint!=""){
            bool greet=Game.Prompt=="";
            string prompt=Game.Tr(greet?Game.CallHint:Game.Prompt);
            float width=sans.GetStringSize(prompt,HorizontalAlignment.Left,-1,20).X+93;
            Panel(cx-width/2,h-176,width,60,Fade(Ink,.84f),30);
            ControlBadge(greet?"T":"E",greet?PadGlyph.B:PadGlyph.X,prompt,cx-width/2+14,h-138);
        }
        float bottom=h-54;
        if(Game.hintTimer>0){
            ControlBadge(Game.wasd?"WASD":"←↑↓→",PadGlyph.LS,"Stappen",51,bottom,86);
            ControlBadge("Shift",PadGlyph.RT,"Rennen",Game.usingGamepad?216:266,bottom,64);
            ControlBadge("Spatie",PadGlyph.A,"Springen",Game.usingGamepad?378:465,bottom,82);
        }
        ControlBadge("F",PadGlyph.RB,"Ruiken",Game.hintTimer>0?(Game.usingGamepad?548:685):51,bottom);
        ControlBadge("T",PadGlyph.B,"Roepen",w-741,bottom);
        ControlBadge("X",PadGlyph.Y,"Zitten",w-539,bottom);
        ControlBadge("V",PadGlyph.DPadLR,"Vos",w-358,bottom);
        ControlBadge("M",PadGlyph.View,"Kaart",w-192,bottom);
        Needs();
        if(Game.ShowNotice){
            Panel(48,232,354,86,Fade(Ink,.87f),18);
            Text(Game.Tr("Veldgids")+"    ·    "+(Game.usingGamepad?"View  ›  Y":"H"),71,263,18,Gold);
            string title=Game.NewTitle;
            int titleSize=roman.GetStringSize(title,HorizontalAlignment.Left,-1,21).X>307?18:21;
            Text(title,71,297,titleSize,Paper,false,true);
        }
    }
    private void Needs(){
        int count=(Game.hungerOn?1:0)+(Game.staminaOn?1:0);
        if(count==0||Game.hintTimer<=0&&!Game.Exercising&&!Game.Hungry&&!Game.Tired&&Game.Prompt=="")return;
        Panel(47,136,270,19+31*count,Fade(Ink,.64f),17);
        for(int i=0;i<2;i++){
            if(i==0?!Game.hungerOn:!Game.staminaOn)continue;
            float y=162+(Game.hungerOn?31*i:0);
            float amount=i==0?Game.food:Game.energy;
            Text(i==0?"Buikje":"Conditie",64,y+5,17,Paper);
            Panel(166,y-5,131,10,Fade(Paper,.21f),5);
            Panel(166,y-5,1+1.3f*amount,10,(i==0?Game.Hungry:Game.Tired)?new Color("ff9968"):i==0?Gold:new Color("a6e2bf"),5);
        }
    }
    internal bool ShowRestControls{
        get{
            var p=GetLocalMousePosition();
            return (p.Y<98||p.Y>Size.Y-90)&&new Rect2(Vector2.Zero,Size).HasPoint(p);
        }
    }
    private void Cinema(){
        float t=Game.zenAge,k=Game.GuidedBreath?1:Min(1,t/1.6f);
        DrawRect(new Rect2(0,0,w,h*.068f*k),new Color("071214"));
        DrawRect(new Rect2(0,h*(1-.068f*k),w,h*.068f*k),new Color("071214"));
        if(Game.GuidedBreath){BreathingHud();return;}
        if(Game.BreathFinished&&Game.MeditationLabel>0)
            Text("Oefening afgerond",cx,42,26,Gold,true,true);
        if(Game.MeditationLabel>0||ShowRestControls){
            int index=Game.MeditationIndex;
            ControlBadge("F",PadGlyph.RB,"Samen ademen",cx-410,h-27);
            if(Game.Unlocked>0)ControlBadge("Z",PadGlyph.DPadUD,Game.MeditationTitle(index),cx-168,h-27);
            Text(Game.MeditationHint(index),cx+55,h-27,17,Dim);
        }
        if(t<4.2f||ShowRestControls){
            Text(Game.worldName,55,48,30,Paper,false,true);
            if(Game.usingGamepad)ControlBadge("X",PadGlyph.Y,"Verder",w-205,h-27);
            else Text("X    Verder",w-159,h-27,20,Paper,true);
            if(Game.staminaOn){
                Text("Conditie",56,h-27,19,Dim);
                Panel(174,h-40,188,10,Fade(Paper,.2f),5);
                Panel(174,h-40,1.88f*Game.energy,10,Gold,5);
            }
            UtilityButtons();
        }
    }
    public bool Click(Vector2 p){
        if(Game.GuidedBreath&&!Game.settings)return BreathClick(p);
        if(Game.photo&&!Game.settings)return false;
        if(AboutClick(p)||MenuClick(p))return true;
        if(Game.zen){
            if(p.Y>h-90&&p.X>w-299)Game.Command(Key.X);
            else if(p.Y>h-80&&p.X>=cx-424&&p.X<cx-181)Game.Command(Key.F);
            else if(Game.Unlocked>0&&p.Y>h-80&&p.X>=cx-181&&p.X<cx+360)Game.Command(Key.Z);
            return true;
        }
        if(!Game.journal){
            if(Game.ShowNotice&&p.X>=48&&p.X<=402&&p.Y>=232&&p.Y<=318){Game.Command(Key.H);return true;}
            if(p.Y>h-94&&p.X>w-751&&p.X<w-563){Game.Command(Key.T);return true;}
            if(p.Y>h-94&&p.X>w-549&&p.X<w-391){Game.Command(Key.X);return true;}
            if(Game.InChoir&&p.Y>=184&&p.Y<=235&&p.X>=cx+36&&p.X<cx+270){Game.Command(Key.T);return true;}
            if(p.Y>h-181&&p.Y<h-111&&Abs(p.X-cx)<206&&(Game.Prompt!=""||Game.CallHint!="")){Game.Command(Game.Prompt!=""?Key.E:Key.T);return true;}
            if(p.DistanceTo(new(w-222,64))<31||(p.Y>h-94&&p.X>w-200)){Game.Command(Key.M);return true;}
            return false;
        }
        if(Game.Reading)GuideClick(p);else if(Game.Underground)BelowClick(p);else AtlasClick(p);return true;
    }
    public override void _Draw(){
        w=Size.X;h=Size.Y;cx=w/2;cy=h/2;
        if(Game.Intro){IntroScreen();return;}
        if(Game.about)AboutScreen();
        else if(Game.settings)Preferences();
        else if(Game.benchmark||Game.report)Performance();
        else if(Game.choosing)StartScreen();
        else if(Game.demo)Demonstration();
        else if(Game.journal){if(Game.Reading)GuideScreen();else if(Game.Underground)BelowMap();else Menu();UtilityButtons();}
        else if(Game.zen)Cinema();else InGame();
        if(Game.Naming)Personalize();
        if(Game.crossing>0&&!Game.journal&&!Game.settings&&!Game.about)DrawRect(new Rect2(0,0,w,h),Fade(new Color("0d0e18"),Game.crossing));
    }
}
