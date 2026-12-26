using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

internal enum PadGlyph { None, A, B, X, Y, LB, RB, LT, RT, LS, RS, DPad, DPadUD, DPadLR, View, Menu, L3, R3 }

public partial class Valley
{
    internal bool usingGamepad,gamepadConnected;
    internal string gamepadName="";
    private int activeJoypad=-1;
    private Vector2 padMove;
    private bool triggerHeld;
    private bool padSprint;
    private float navRepeatX,navRepeatY;
    private int lastNavX,lastNavY;

    private void SetupGamepad(){
        Input.Singleton.JoyConnectionChanged+=OnJoyConnectionChanged;
        var pads=Input.GetConnectedJoypads();
        if(pads.Count>0){
            activeJoypad=pads[0];
            gamepadConnected=true;
            gamepadName=Input.GetJoyName(activeJoypad);
            if(!capturing)usingGamepad=true;
        }
    }

    private void ReleasePad(){
        padMove=Vector2.Zero;triggerHeld=padSprint=false;
        lastNavX=lastNavY=0;navRepeatX=navRepeatY=0;
        if(usingGamepad)running=false;
    }

    private void OnJoyConnectionChanged(long device,bool connected){
        int id=(int)device;
        if(!connected&&id!=activeJoypad)return;
        ReleasePad();
        if(connected){
            activeJoypad=id;
            gamepadConnected=true;
            gamepadName=Input.GetJoyName(id);
            if(!capturing)usingGamepad=true;
            return;
        }
        var pads=Input.GetConnectedJoypads();
        if(pads.Count>0){
            activeJoypad=pads[0];
            gamepadConnected=true;
            gamepadName=Input.GetJoyName(activeJoypad);
        }else{
            activeJoypad=-1;
            gamepadConnected=false;
            gamepadName="";
            usingGamepad=false;
        }
    }

    private void NoteKeyboardOrMouse(InputEvent e){
        if(capturing||!usingGamepad)return;
        if(e is InputEventKey {Pressed:true} or InputEventMouseButton {Pressed:true}){
            usingGamepad=false;
        }else if(e is InputEventMouseMotion m&&m.Relative.LengthSquared()>36&&
                 (m.ButtonMask!=0||choosing||settings||journal||about||Naming)){
            usingGamepad=false;
        }
    }

    internal void PulsePad(float weak,float strong,float duration){
        if(capturing||!usingGamepad||!gamepadConnected||activeJoypad<0)return;
        Input.StartJoyVibration(activeJoypad,weak,strong,duration);
    }

    private static Vector2 FilterStick(Vector2 raw,float deadzone=.18f){
        float len=raw.Length();
        if(len<=deadzone)return Vector2.Zero;
        float mag=Math.Clamp((len-deadzone)/(1-deadzone),0,1);
        return raw/len*(mag*mag*.35f+mag*.65f);
    }

    private float ReadTrigger(JoyAxis axis)=>activeJoypad<0?0:Math.Clamp(Input.GetJoyAxis(activeJoypad,axis),0,1);

    private void ActivatePad(int device){
        if(!gamepadConnected||activeJoypad!=device){
            activeJoypad=device;triggerHeld=false;lastNavX=lastNavY=0;
            gamepadConnected=true;
            gamepadName=Input.GetJoyName(device);
        }
        if(!capturing)usingGamepad=true;
    }

    private bool HandleGamepadInput(InputEvent e){
        if(e is InputEventJoypadMotion or InputEventJoypadButton && !GetWindow().HasFocus())return true;
        if(e is InputEventJoypadMotion jm){
            bool trigger=jm.Axis is JoyAxis.TriggerLeft or JoyAxis.TriggerRight;
            if(trigger?jm.AxisValue>.2f:Abs(jm.AxisValue)>.18f)ActivatePad(jm.Device);
            return true;
        }
        if(e is InputEventJoypadButton jb){
            if(!jb.Pressed)return true;
            ActivatePad(jb.Device);
            GamepadButton(jb.ButtonIndex);
            return true;
        }
        return false;
    }

    private void GamepadButton(JoyButton btn){
        if(Naming){
            if(btn==JoyButton.B)CloseName(false);
            else if(btn==JoyButton.Start)CloseName(true);
            else EditPadName(btn);
            return;
        }
        if(about){
            if(btn==JoyButton.A)Command(Key.Enter);
            else if(btn is JoyButton.B or JoyButton.Back or JoyButton.Start)Command(Key.Escape);
            return;
        }
        if(settings){
            switch(btn){
                case JoyButton.DpadUp:Command(Key.Up);break;
                case JoyButton.DpadDown:Command(Key.Down);break;
                case JoyButton.DpadLeft:Command(Key.Left);break;
                case JoyButton.DpadRight:Command(Key.Right);break;
                case JoyButton.A:Command(Key.Enter);break;
                case JoyButton.B:case JoyButton.Start:Command(Key.Escape);break;
                case JoyButton.Y:Command(Key.V);break;
                case JoyButton.Back:Command(Key.I);break;
            }
            return;
        }
        if(report){
            if(btn==JoyButton.A)Command(Key.Enter);
            else if(btn==JoyButton.B)Command(Key.Escape);
            else if(btn is JoyButton.Y or JoyButton.RightShoulder)Command(Key.K);
            return;
        }
        if(benchmark){
            if(btn is JoyButton.B or JoyButton.Start)Command(Key.Escape);
            return;
        }
        if(choosing){
            switch(btn){
                case JoyButton.DpadUp:case JoyButton.DpadLeft:Command(Key.Up);break;
                case JoyButton.DpadDown:case JoyButton.DpadRight:Command(Key.Down);break;
                case JoyButton.A:Command(Key.Enter);break;
                case JoyButton.B:Command(Key.Escape);break;
                case JoyButton.X:Command(Key.N);break;
                case JoyButton.Y:Command(Key.D);break;
                case JoyButton.RightShoulder:Command(Key.K);break;
                case JoyButton.Start:Command(Key.O);break;
                case JoyButton.Back:Command(Key.I);break;
            }
            return;
        }
        if(demo){
            if(btn==JoyButton.B)Command(Key.Escape);
            else if(btn==JoyButton.Start)Command(Key.O);
            return;
        }
        if(journal&&!settings&&btn==JoyButton.RightStick){Command(Key.G);return;}
        if(Reading){
            Command(btn switch{
                JoyButton.DpadLeft or JoyButton.LeftShoulder=>Key.Left,
                JoyButton.DpadRight or JoyButton.RightShoulder=>Key.Right,
                JoyButton.DpadUp=>Key.Up,JoyButton.DpadDown=>Key.Down,
                JoyButton.A=>Key.Enter,JoyButton.X=>Key.U,JoyButton.Start=>Key.O,
                JoyButton.Back=>Key.M,JoyButton.B or JoyButton.Y=>Key.Escape,_=>Key.None});
            return;
        }
        if(journal){
            switch(btn){
                case JoyButton.Y:Command(Key.H);break;
                case JoyButton.DpadUp:Command(Key.Up);break;
                case JoyButton.DpadDown:Command(Key.Down);break;
                case JoyButton.A:Command(Key.Enter);break;
                case JoyButton.B:case JoyButton.Back:Command(Key.M);break;
                case JoyButton.X:Command(Key.R);break;
                case JoyButton.DpadLeft:case JoyButton.DpadRight:
                    if(!Underground)Command(City?Key.Key2:Key.Key6);
                    break;
                case JoyButton.LeftShoulder:case JoyButton.RightShoulder:
                    int steps=RegionCount+1,current=City?RegionCount:world;
                    int next=(current+steps+(btn==JoyButton.LeftShoulder?-1:1))%steps;
                    Command((Key)((int)Key.Key1+next));
                    break;
                case JoyButton.Start:Command(Key.O);break;
            }
            return;
        }
        if(zen){
            if(BreathInfo){
                Command(btn switch{
                    JoyButton.A=>Key.U,JoyButton.LeftShoulder=>Key.E,JoyButton.Y=>Key.X,
                    JoyButton.DpadLeft=>Key.Left,JoyButton.DpadRight=>Key.Right,
                    JoyButton.RightStick or JoyButton.B or JoyButton.Back=>Key.H,_=>Key.None});
                return;
            }
            switch(btn){
                case JoyButton.RightShoulder:Command(Key.F);break;
                case JoyButton.LeftShoulder:Command(Key.E);break;
                case JoyButton.LeftStick:Command(Key.C);break;
                case JoyButton.RightStick:Command(Key.H);break;
                case JoyButton.DpadUp:case JoyButton.DpadDown:Command(Key.Z);break;
                case JoyButton.DpadRight:Command(Key.R);break;
                case JoyButton.A:Command(GuidedBreath?Key.Space:Key.X);break;
                case JoyButton.Y:case JoyButton.B:Command(Key.X);break;
                case JoyButton.X:Command(Key.T);break;
                case JoyButton.Back:Command(Key.M);break;
                case JoyButton.Start:Command(Key.O);break;
            }
            return;
        }
        if(photo){
            switch(btn){
                case JoyButton.A:Command(Key.Enter);break;
                case JoyButton.B:case JoyButton.RightStick:Command(Key.P);break;
                case JoyButton.DpadUp:Command(Key.Plus);break;
                case JoyButton.DpadDown:Command(Key.Minus);break;
                case JoyButton.Start:Command(Key.O);break;
            }
            return;
        }
        switch(btn){
            case JoyButton.A:Command(Key.Space);break;
            case JoyButton.X:Command(Key.E);break;
            case JoyButton.Y:Command(Key.X);break;
            case JoyButton.B:Command(Key.T);break;
            case JoyButton.RightShoulder:Command(Key.F);break;
            case JoyButton.LeftShoulder:case JoyButton.LeftStick:
                if(toggleRun)Command(Key.Shift);break;
            case JoyButton.DpadUp:Command(Key.Plus);break;
            case JoyButton.DpadDown:Command(Key.Minus);break;
            case JoyButton.DpadRight:Command(Key.R);break;
            case JoyButton.DpadLeft:Command(Key.V);break;
            case JoyButton.RightStick:Command(Key.P);break;
            case JoyButton.Back:Command(Key.M);break;
            case JoyButton.Start:Command(Key.O);break;
        }
    }

    private void PollGamepad(float dt){
        padMove=Vector2.Zero;
        padSprint=false;
        if(capturing||!gamepadConnected||activeJoypad<0||!GetWindow().HasFocus())return;

        Vector2 Stick(JoyAxis x,JoyAxis y)=>FilterStick(new(Input.GetJoyAxis(activeJoypad,x),Input.GetJoyAxis(activeJoypad,y)));
        Vector2 ls=Stick(JoyAxis.LeftX,JoyAxis.LeftY);
        Vector2 rs=Stick(JoyAxis.RightX,JoyAxis.RightY);
        float lt=ReadTrigger(JoyAxis.TriggerLeft);
        float rt=ReadTrigger(JoyAxis.TriggerRight);
        bool lb=Input.IsJoyButtonPressed(activeJoypad,JoyButton.LeftShoulder);
        // Held controls must not continually steal the keyboard prompts back.
        if(rt>.35f&&!triggerHeld){
            if(toggleRun&&!Naming&&!choosing&&!settings&&!journal&&!zen&&!photo&&!demo&&!benchmark)Command(Key.Shift);
            triggerHeld=true;
        }else if(rt<.2f)triggerHeld=false;

        if(Naming||BreathInfo||BreathPaused&&!settings)return;

        bool inMenu=settings||journal||choosing||report||about;
        if(inMenu){
            int dirY=ls.Y<-.55f?-1:ls.Y>.55f?1:0;
            int dirX=ls.X<-.55f?-1:ls.X>.55f?1:0;
            if(dirY!=0){
                if(dirY!=lastNavY){
                    Command(dirY<0?Key.Up:Key.Down);
                    navRepeatY=.36f;
                }else{
                    navRepeatY-=dt;
                    if(navRepeatY<=0){Command(dirY<0?Key.Up:Key.Down);navRepeatY=.14f;}
                }
            }else navRepeatY=0;
            lastNavY=dirY;

            if((settings||Reading||choosing&&!report&&!about)&&dirX!=0&&dirY==0){
                if(dirX!=lastNavX){
                    Command(dirX<0?Key.Left:Key.Right);
                    navRepeatX=.36f;
                }else{
                    navRepeatX-=dt;
                    if(navRepeatX<=0){Command(dirX<0?Key.Left:Key.Right);navRepeatX=.14f;}
                }
            }else navRepeatX=0;
            lastNavX=dirX;

            if(choosing&&!settings&&!report&&!about&&rs!=Vector2.Zero)spin+=rs.X*dt*2.6f;
            return;
        }
        lastNavX=lastNavY=0;navRepeatX=navRepeatY=0;

        if(demo||benchmark)return;

        if(zen){
            if(ls.LengthSquared()>.35f*.35f)Sit(false);
            return;
        }

        if(photo){
            Vector2 aim=rs!=Vector2.Zero?rs:ls;
            if(aim!=Vector2.Zero){
                yaw-=aim.X*dt*(1.35f+sensitivity*.24f);
                pitch=Math.Clamp(pitch+aim.Y*dt*(.95f+sensitivity*.18f),-.21f,1.15f);
            }
            float zoomDelta=(lt-rt)*dt*4.5f;
            if(Abs(zoomDelta)>.001f)ZoomBy(zoomDelta);
            return;
        }

        padMove=ls;
        padSprint=lb||rt>.35f;
        if(rs!=Vector2.Zero){
            yaw-=rs.X*dt*(1.25f+sensitivity*.26f);
            pitch=Math.Clamp(pitch+rs.Y*dt*(.95f+sensitivity*.19f),-.21f,1.15f);
            orbit=1.65f;
        }
        if(lt>.28f)ZoomBy((lt-.28f)*dt*3.4f);
    }
}

public partial class Hud
{
    private static readonly Color XboxA=new("56d977"),XboxB=new("f26a60"),XboxX=new("5aaeff"),XboxY=new("ffd25c");

    private void DrawPadIcon(PadGlyph glyph,float x,float y){
        Vector2 c=new(x,y);
        switch(glyph){
            case PadGlyph.A:
            case PadGlyph.B:
            case PadGlyph.X:
            case PadGlyph.Y:{
                Color rim=glyph switch{PadGlyph.A=>XboxA,PadGlyph.B=>XboxB,PadGlyph.X=>XboxX,_=>XboxY};
                string letter=glyph switch{PadGlyph.A=>"A",PadGlyph.B=>"B",PadGlyph.X=>"X",_=>"Y"};
                DrawCircle(c,14.5f,Fade(Ink,.88f),true,-1,true);
                DrawArc(c,14.5f,0,Tau,36,rim,2.4f,true);
                Text(letter,x,y+6.5f,17,rim,true);
                break;
            }
            case PadGlyph.LB:
            case PadGlyph.RB:{
                Panel(x-20,y-12,40,24,Fade(Ink,.88f),9);
                box.BgColor=Colors.Transparent;box.BorderColor=Fade(Paper,.72f);box.SetBorderWidthAll(1);
                box.SetCornerRadiusAll(9);DrawStyleBox(box,new Rect2(x-20,y-12,40,24));box.SetBorderWidthAll(0);
                Text(glyph==PadGlyph.LB?"LB":"RB",x,y+6,14,Paper,true);
                break;
            }
            case PadGlyph.LT:
            case PadGlyph.RT:{
                Panel(x-19,y-13,38,26,Fade(Ink,.88f),7);
                box.BgColor=Colors.Transparent;box.BorderColor=Gold;box.SetBorderWidthAll(1);
                box.SetCornerRadiusAll(7);DrawStyleBox(box,new Rect2(x-19,y-13,38,26));box.SetBorderWidthAll(0);
                Text(glyph==PadGlyph.LT?"LT":"RT",x,y+6,14,Gold,true);
                break;
            }
            case PadGlyph.LS:
            case PadGlyph.RS:
            case PadGlyph.L3:
            case PadGlyph.R3:{
                DrawCircle(c,14.5f,Fade(Ink,.88f),true,-1,true);
                DrawArc(c,14.5f,0,Tau,32,Fade(Paper,.68f),1.8f,true);
                DrawArc(c,10.2f,0,Tau,28,Fade(Gold,.72f),1.2f,true);
                string t=glyph switch{PadGlyph.LS=>"L",PadGlyph.RS=>"R",PadGlyph.L3=>"L3",_=>"R3"};
                Text(t,x,y+5.5f,t.Length>1?12:14,Paper,true);
                break;
            }
            case PadGlyph.DPad:
            case PadGlyph.DPadUD:
            case PadGlyph.DPadLR:{
                DrawCircle(c,14.5f,Fade(Ink,.82f),true,-1,true);
                Color ud=glyph is PadGlyph.DPad or PadGlyph.DPadUD?Gold:Fade(Paper,.42f);
                Color lr=glyph is PadGlyph.DPad or PadGlyph.DPadLR?Gold:Fade(Paper,.42f);
                DrawRect(new Rect2(x-3,y-10,6,20),ud);
                DrawRect(new Rect2(x-10,y-3,20,6),lr);
                DrawCircle(c,2.2f,Ink,true,-1,true);
                break;
            }
            case PadGlyph.View:{
                DrawCircle(c,14.5f,Fade(Ink,.88f),true,-1,true);
                DrawArc(c,14.5f,0,Tau,32,Fade(Paper,.68f),1.6f,true);
                DrawRect(new Rect2(x-6.5f,y-5.5f,8,6.5f),Paper,false,1.5f);
                DrawRect(new Rect2(x-1.5f,y-1f,8,6.5f),Paper,false,1.5f);
                break;
            }
            case PadGlyph.Menu:{
                DrawCircle(c,14.5f,Fade(Ink,.88f),true,-1,true);
                DrawArc(c,14.5f,0,Tau,32,Fade(Paper,.68f),1.6f,true);
                for(int i=-1;i<=1;i++)Line(new(x-6.5f,y+i*4.2f),new(x+6.5f,y+i*4.2f),Paper,1.8f);
                break;
            }
        }
    }

    private float PadIconWidth(PadGlyph glyph)=>glyph is PadGlyph.LB or PadGlyph.RB or PadGlyph.LT or PadGlyph.RT?42:34;

    private void ControlBadge(string kbKey,PadGlyph pad,string label,float x,float y,float kbWidth=35){
        if(Game.usingGamepad&&pad!=PadGlyph.None){
            float width=PadIconWidth(pad);
            DrawPadIcon(pad,x+width*.5f,y-8);
            if(label.Length>0)Text(label,x+width+10,y,20,Paper);
            return;
        }
        Keycap(kbKey,label,x,y,kbWidth);
    }

    private void DrawGamepadStatus(float x,float y){
        if(!Game.gamepadConnected)return;
        Panel(x,y,196,36,Fade(Game.usingGamepad?Moss:Ink,.84f),18);
        DrawCircle(new(x+22,y+18),5,Game.usingGamepad?XboxA:Gold,true,-1,true);
        Text("Xbox-controller",x+36,y+24,15,Game.usingGamepad?Paper:Dim);
    }
}
