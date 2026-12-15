using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private enum CavernVisitor { Vole,Peacock,Crab }
    private sealed class DenGuest(CavernVisitor kind,Node3D body,float z,float side,float phase)
    {
        public readonly CavernVisitor Kind=kind;
        public readonly Node3D Body=body;
        public readonly float Home=z,Side=side,Phase=phase;
        public readonly Node3D[] Parts=new Node3D[4];
        public float Alert,Wait,Stride,Heading=PI;
        public float VisitTime,VisitEnd,Response,Direction;
        public Vector2 Point;
    }

    private DenGuest[] denGuests=[];
    private float denClock;

    private void SetupCaveLife(Node3D root){
        // The small clearings between exhibits leave room to retreat sideways.
        float[] places=world switch{
            0=>[13.3f,6.1f,-3.3f,-13.1f],
            1=>[12.9f,8.2f,5.6f,-2.8f,-11.8f],
            2=>[13.7f,6.6f],
            3=>[12.7f,7.5f,-3.1f,-12.1f,-14.2f],
            _=>[13.5f,6.2f,-2.7f,-12.3f]
        };
        denGuests=new DenGuest[places.Length];
        denClock=0;
        for(int i=0;i<places.Length;i++){
            var species=world switch{
                4=>CavernVisitor.Crab,
                3=>CavernVisitor.Peacock,
                1 when i!=2=>CavernVisitor.Peacock,
                _=>CavernVisitor.Vole
            };
            // Share the outdoor meshes without registering new coats or borrowing
            // the actor's current animation. The cavern owns all duplicate nodes.
            Node3D node;
            if(species==CavernVisitor.Crab)node=Group(root);
            else{
                var model=species==CavernVisitor.Vole?mouse:moth;
                node=(Node3D)model.Duplicate(0);
                root.AddChild(node);
                node.Visible=true;
            }
            float side=(i+world)%2==0?1:-1,z=places[i];
            var g=denGuests[i]=new DenGuest(species,node,z,side,i*2.39f+.71f*world);
            g.Point=new(TunnelX(z)+side*(.81f+.25f*Cos(g.Phase)),z);
            if(species==CavernVisitor.Crab)BuildShoreCrab(g,i);
            if(species==CavernVisitor.Peacock){
                g.Parts[0]=node.GetChild<Node3D>(0);
                g.Parts[1]=node.GetChild<Node3D>(1);
            }
            node.Scale=Vector3.One*((species==CavernVisitor.Peacock?1.19f:.91f)+.09f*Sin(g.Phase));
            PoseGuest(g,0,0);
        }
    }

    private void BuildShoreCrab(DenGuest g,int index){
        var root=g.Body;
        string back=index%2==0?"848644":"ad6539";
        Shape(root,back,new(0,.122f,0),new(.211f,.092f,.15f));
        Shape(root,"ebb978",new(0,.085f,0),new(.194f,.057f,.136f));
        using var shell=new Stonework();
        for(int i=0;i<2;i++){
            int s=2*i-1;
            var eye=new Vector3(.091f*s,.182f,-.112f);
            shell.Pillar(eye-Vector3.Up*.061f,eye,.018f,.012f,new Color(back));
            Shape(root,"231e28",eye,Vector3.One*.022f);
            Shape(root,"fff4cd",eye+new Vector3(.005f,.009f,-.016f),Vector3.One*.007f);
            for(int j=0;j<5;j++){
                float a=j*.245f-.84f;
                var p=new Vector3(.192f*s*Cos(a),.134f,.142f*Sin(a));
                shell.Pillar(p,p+new Vector3(.035f*s,.007f,-.014f),.021f,.002f,new Color("d9a14d"),5);
            }
            // The two groups each include four alternating walking legs.
            var legs=g.Parts[i]=Group(root);
            using var limbs=new Stonework();
            for(int j=0;j<4;j++){
                int sign=j%2==0?s:-s;
                float z=(j-1.5f)*.088f;
                var foot=new Vector3(sign*(.38f-.026f*Abs(j-1.5f)),.009f,z*1.72f);
                var knee=new Vector3(.294f*sign,.168f,z*1.43f);
                limbs.Pillar(new(.117f*sign,.095f,z*.73f),knee,.026f,.018f,new Color(back));
                limbs.Pillar(knee,foot,.02f,.004f,new Color("eba155"));
            }
            limbs.Build(legs);
            var claw=g.Parts[i+2]=Group(root,new(.125f*s,.119f,-.064f));
            using var arm=new Stonework();
            var wrist=new Vector3(s*.121f,.013f,-.112f);
            arm.Pillar(Vector3.Zero,wrist,.03f,.043f,new Color("c87438"));
            Shape(claw,"eb9750",wrist,new(.054f,.051f,.073f));
            for(int j=-1;j<=1;j+=2){
                var basePoint=wrist+new Vector3(j*.033f,0,-.041f);
                arm.Pillar(basePoint,basePoint+new Vector3(-j*.022f,.012f,-.078f),.021f,.003f,new Color("ffe6ae"));
            }
            arm.Build(claw);
            if(i==1)claw.Scale=Vector3.One*1.13f;
        }
        shell.Build(root);
    }

    private void CaveLifeStep(float dt){
        if(dt<=0)return;
        denClock+=dt;
        foreach(var g in denGuests){
            float distance=g.Point.DistanceTo(location);
            float radius=calling>0?6.3f:3.05f+1.35f*sprint;
            // A guest in cover waits for the fox to leave its clearing, rather
            // than running repeatedly between the wall and a stationary fox.
            var home=new Vector2(TunnelX(g.Home)+g.Side*.87f,g.Home);
            if(distance<radius||g.Wait>0&&home.DistanceSquaredTo(location)<9)
                g.Wait=2.1f+.89f*Sin(g.Phase);
            else g.Wait=Max(0,g.Wait-dt);
            g.Alert=Smooth(g.Alert,g.Wait>0?1:0,Damp(g.Wait>0?4.6f:.7f,dt));
            float t=denClock+g.Phase;
            bool wing=g.Kind==CavernVisitor.Peacock;
            float z=g.Home+Sin(t*1.21f)*(wing?.83f:.31f)-.41f*g.Alert;
            float reach=Smooth(.87f+(wing?.61f:.38f)*Cos(t*1.72f),TunnelRadius(z)-1.35f,g.Alert);
            var target=new Vector2(TunnelX(z)+g.Side*reach,z);
            float rate=wing?1.29f:g.Kind==CavernVisitor.Crab?.43f:.65f;
            if(g.VisitEnd>0){
                g.VisitTime+=dt;
                float u=g.VisitTime;
                if(speed>2.6f||distance>15)g.VisitEnd=Min(g.VisitEnd,Max(1.7f,u+1.4f));
                g.Response=Ease(0,.71f,u)*(1-Ease(g.VisitEnd-1.42f,g.VisitEnd,u));
                if(u>=g.VisitEnd)g.VisitEnd=g.Response=0;
                else if(u>=0){
                    // The animals already visible in the chamber approach at their
                    // own speed, so a companion can arrive a few beats later.
                    float a=angle+g.Direction*(u*.97f+g.Phase);
                    Vector2 aim;
                    if(wing){
                        aim=location+Forward(a)*(1.43f+.41f*Sin(t*2));
                        rate=2.23f;
                    }else if(g.Kind==CavernVisitor.Crab){
                        aim=location+new Vector2(g.Direction*1.72f*Sin(u*1.9f),-1.65f-.36f*Cos(u));
                        rate=.28f+1.58f*Ease(-.52f,.28f,Sin(u*4.9f));
                    }else{
                        var offset=g.Point-location;
                        var radial=distance>.08f?offset/distance:Forward(angle);
                        aim=location+radial.Rotated(.36f*g.Direction)*(1.81f+.45f*Cos(u*2.7f));
                        rate=2.48f*Ease(-.24f,.39f,Sin(4.4f*u-1.36f));
                        if(u>=1.78f&&u-dt<1.78f&&distance<4.8f&&calling<=0&&!foley.Playing)
                            Foley("mouse");
                    }
                    target=target.Lerp(Confine(aim,1.37f),Ease(0,.22f,g.Response));
                }
            }
            // Pause to sniff between short runs. In the colder chamber these
            // pauses last longer, but the escape response is just as quick.
            if(!wing&&g.Wait<=0&&g.Alert<.05f&&g.Response<=0)
                rate*=Ease(-.13f,.19f,Sin(t*(world==2?.87f:1.55f)));
            var delta=g.Point.MoveToward(target,dt*(rate+(g.Wait>0&&g.Response<=0?2.54f:0)))-g.Point;
            if(g.VisitEnd>0&&g.VisitTime<0)delta=Vector2.Zero;
            if(g.Response>0)delta=Confine(g.Point+delta,.91f)-g.Point;
            g.Point+=delta;
            float pace=delta.Length()/dt;
            if(pace>.08f&&g.Kind!=CavernVisitor.Crab)
                g.Heading=Mathf.LerpAngle(g.Heading,Atan2(-delta.X,-delta.Y),Damp(8,dt));
            else if(g.Response>0){
                var gaze=g.Point-location;
                g.Heading=Mathf.LerpAngle(g.Heading,Atan2(gaze.X,gaze.Y),Damp(5,dt));
            }
            g.Stride+=wing?dt*(15+9*g.Alert):delta.Length()*14;
            PoseGuest(g,t,Math.Clamp(pace*.83f,0,1));
        }
    }

    private void PoseGuest(DenGuest g,float t,float pace){
        float y=CavernFloor(g.Point.X,g.Point.Y);
        float swing=Sin(g.Stride);
        switch(g.Kind){
            case CavernVisitor.Peacock:
                float opening=.78f+.57f*swing;
                g.Parts[0].Rotation=new(0,0,opening);
                g.Parts[1].Rotation=new(0,0,PI-opening);
                g.Body.Rotation=new(.12f*Sin(4*t),g.Heading,.18f*Cos(t*2));
                y+=1.02f+.24f*Sin(3*t)+.85f*g.Alert+g.Response*(.28f*Cos(t*2)-.38f);
                break;
            case CavernVisitor.Crab:
                for(int i=0;i<2;i++){
                    float stride=(i*2-1)*swing*pace;
                    g.Parts[i].Position=new(.039f*stride,.04f*Max(0,stride),0);
                    float wave=g.Response*(.37f+.54f*Sin(g.VisitTime*6+i*PI));
                    g.Parts[i+2].Rotation=new(.12f+.64f*g.Alert+.11f*Sin(t*3+i)+wave,.1f*Sin(t+i),0);
                }
                g.Body.Rotation=new(0,Mathf.LerpAngle(PI+.21f*Sin(t),g.Heading,g.Response),.047f*swing*pace);
                y+=.017f;
                break;
            default:
                float sniff=g.Response*(1-pace)*(.5f+.5f*Cos(t*7));
                g.Body.Rotation=new(.066f*Sin(t*6)-.12f*swing*pace+.32f*sniff,g.Heading,.04f*swing+.16f*sniff*g.Side);
                y+=.014f+.094f*Abs(swing)*pace+.043f*sniff;
                break;
        }
        g.Body.Position=XZ(g.Point,y);
    }

    private void ClearCaveLife(){
        // ReturnOutside frees the complete cavern in one pass.
        denGuests=[];
        denClock=0;
    }
}
