using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private Shader? grottoShader;
    private ShaderMaterial? grottoLight,caveQuartz;
    private static readonly StringName EchoFront="echo_front";
    private float echoRadius=-1;
    private Vector2 callSource;
    private void CaveCall(){
        callSource=location;
        echoRadius=0;
    }
    private void AdvanceEcho(float dt){
        if(echoRadius<0)return;
        echoRadius+=dt*11.5f;
        if(echoRadius>55)echoRadius=-1;
        var front=new Vector3(callSource.X,callSource.Y,echoRadius);
        caveQuartz?.SetShaderParameter(EchoFront,front);
        grottoLight?.SetShaderParameter(EchoFront,front);
        wonderMaterial?.SetShaderParameter(EchoFront,front);
    }
    private float grottoAge;
    private static readonly StringName GrottoTime="grotto_time";
    private readonly List<(SpotLight3D beam,float power,float phase)> skylights=[];
    private static readonly StringName Brilliance="brilliance";
    private sealed class Jewel(MeshInstance3D cut,ShaderMaterial material,OmniLight3D glow,float phase){
        public readonly MeshInstance3D Cut=cut;
        public readonly ShaderMaterial Material=material;
        public readonly OmniLight3D Glow=glow;
        public readonly Vector3 Rest=cut.Position;
        public readonly float Phase=phase;
        public float Near;
    }
    private readonly List<Jewel> jewels=[];
    private Vector3 gemGlance,unturned,turned;

    // A small cut stone replaces the spherical marker on each find. Keep one
    // material per find so its own warm-up can finish after the fox has passed.
    private void CaveGem(Node3D root,Vector3 mark,Color hue,int id){
        float side=Sign(TunnelX(mark.Z)-mark.X),phase=id*2.39f+.85f*world;
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        int sides=world switch{0=>8,1=>5,2=>6,3=>10,_=>7};
        Vector3 Edge(float j,float r,float y){
            float a=Tau*j/sides+phase;
            return new Vector3(Cos(a)*r,y*(world==2?1.32f:1),Sin(a)*r);
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,float value){
            var n=(b-a).Cross(c-a);
            if(n.Dot(a+b+c)<0){(b,c)=(c,b);n=-n;}
            tool.SetNormal(n.Normalized());
            tool.SetColor(hue.Lerp(Colors.White,value));
            tool.AddVertex(a);tool.AddVertex(c);tool.AddVertex(b);
        }
        for(int i=0;i<sides;i++){
            var a=Edge(i,.191f,-.015f);var b=Edge(i+1,.191f,-.015f);
            var c=Edge(i,.19f,.021f);var d=Edge(i+1,.19f,.021f);
            var mid=Edge(i+.5f,.135f,-.101f);var tip=Vector3.Down*.24f;
            var e=Edge(i-.5f,.094f,.163f);var f=Edge(i+.5f,.094f,.163f);
            Face(a,b,mid,.13f);Face(a,mid,tip,.05f);Face(mid,b,tip,.29f);
            Face(a,b,c,.31f);Face(c,b,d,.46f);
            Face(c,d,f,.07f+.21f*(i%2));Face(c,e,f,.45f);
            Face(e,f,Vector3.Up*(world==2?.29f:.181f),.28f);
        }
        var material=new ShaderMaterial{Shader=CachedShader("quartz")};
        // Clear the tall ice cluster, the limestone column and the basalt fan.
        float reach=(world,id) switch{(2,1) or (3,3) or (3,4) or (4,1)=>1.16f,_=>.48f};
        var cut=new MeshInstance3D{Mesh=tool.Commit(),MaterialOverride=material,
            Position=mark+new Vector3(side*reach,1.58f,.26f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        var glow=new OmniLight3D{LightColor=hue,LightEnergy=.42f,OmniRange=4.5f,LightSpecular=.73f,
            Position=cut.Position+new Vector3(side*.43f,.28f,.22f),OmniAttenuation=1.09f,LightVolumetricFogEnergy=.37f};
        root.AddChild(cut);root.AddChild(glow);
        jewels.Add(new Jewel(cut,material,glow,phase));
    }

    // A single transparent pass for the luminous edges, shafts and drifting
    // motes. Positive radii move, negative radii stay attached to the wall.
    // The local clock stops in photo mode, unlike the shader's built-in TIME.
    private const string GrottoCode="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, blend_add, fog_disabled;
        uniform float grotto_time;
        uniform vec3 echo_front=vec3(0.,0.,-1.);
        varying float pulse;
        void vertex(){
            float phase=UV.y+grotto_time*.48;
            float depth=distance(INV_VIEW_MATRIX[3].xyz,VERTEX);
            pulse=(.83+.17*sin(phase))*smoothstep(.42,1.52,depth)*(1.-smoothstep(11.,33.,depth));
            if(echo_front.z>=0. && UV.x!=0.){
                float d=distance(VERTEX.xz,echo_front.xy);
                pulse*=1.+3.*(1.-smoothstep(.18,2.4,abs(d-echo_front.z)));
            }
            if(UV.x>0.){
                VERTEX+=vec3(.31*sin(phase*.7),.26*cos(phase*.44),.17*sin(phase*.51));
                pulse*=.61+.39*sin(phase*1.63);
            }
            if(UV.x!=0.){
                VERTEX+=abs(UV.x)*(INV_VIEW_MATRIX[0].xyz*UV2.x+INV_VIEW_MATRIX[1].xyz*UV2.y);
            }
        }
        void fragment(){
            float mask=max(0.,1.-dot(UV2,UV2));
            float intensity=UV.x==0.0 ? 1.0 : mask*mask*(.46+1.84*pow(mask,11.));
            ALBEDO=pow(COLOR.rgb,vec3(2.2))*2.3;
            ALPHA=COLOR.a*intensity*pulse;
        }
        """;

    private void SetupCaveDetails(Node3D root){
        var rng=new Random(caveSeed^87311);
        int detail=DetailLevel;
        float R(float lo,float hi)=>lo+rng.NextSingle()*(hi-lo);
        using var stone=new Stonework();
        using var shine=new SurfaceTool();
        shine.Begin(Mesh.PrimitiveType.Triangles);
        Color light=new(world switch{0=>"ffda84",1=>"8affc7",2=>"72eaff",3=>"ffafdf",_=>"6afff6"});
        var up=Vector3.Up;
        var along=Vector3.Back;
        void Vertex(Vector3 p,Color c,float opacity,float phase,float radius=0,float u=0,float v=0){
            shine.SetColor(new Color(c,opacity));
            shine.SetUV(new Vector2(radius,phase));
            shine.SetUV2(new Vector2(u,v));
            shine.AddVertex(p);
        }
        void Halo(Vector3 p,float radius,Color tint,float opacity,bool drift=false){
            float phase=R(0,Tau),r=drift?radius:-radius;
            void Corner(float x,float y)=>Vertex(p,tint,opacity,phase,r,x,y);
            Corner(-1,-1);Corner(1,-1);Corner(1,1);
            Corner(-1,-1);Corner(1,1);Corner(-1,1);
        }
        // Two ridges fading to zero on the outside, with no rectangular border.
        void Veil(Vector3 a,Vector3 b,Vector3 widthA,Vector3 widthB,Color tint,float start,float end,float phase){
            for(int side=-1;side<=1;side+=2){
                var edgeA=a+widthA*side;
                var edgeB=b+widthB*side;
                Vertex(a,tint,start,phase);Vertex(b,tint,end,phase);Vertex(edgeB,tint,0,phase);
                Vertex(a,tint,start,phase);Vertex(edgeB,tint,0,phase);Vertex(edgeA,tint,0,phase);
            }
        }
        Vector3 Wall(float z,int side,float above,float inset){
            float x=TunnelX(z)+side*(TunnelRadius(z)-inset);
            return new Vector3(x,CavernFloor(x,z)+above,z);
        }

        // Ochre bands follow the actual tunnel profile. A few sheaves of
        // curling grasses collect against the margin of the den.
        void Clay(float z,int side){
            for(int band=0;band<3;band++){
                float h=.74f+.43f*band;
                Vector3 Layer(float t)=>Wall(t,side,h+.15f*Sin(t*1.82f+band)+.09f*Cos(t*4),.28f+.11f*band);
                var a=Layer(z-1.6f);
                for(int j=1;j<=12;j++){
                    var b=Layer(z-1.6f+j*.26f);
                    float r=.065f+.04f*Sin(j*.45f);
                    var tint=new Color(band==1?"985536":"c68b4f").Darkened(R(0,.15f));
                    stone.Face(a-up*r,b+up*r,b-up*r,tint,Vector3.Left*side);
                    stone.Face(a-up*r,a+up*r,b+up*r,tint,Vector3.Left*side);
                    a=b;
                }
            }
            for(int j=0;j<17+4*detail;j++){
                var foot=Wall(z+R(-.44f,.44f),side,-.04f,R(.76f,1.22f));
                var mid=foot+new Vector3(-side*R(.025f,.17f),R(.15f,.4f),R(-.12f,.12f));
                var tip=mid+new Vector3(-side*.16f,R(-.12f,.13f),R(-.26f,.26f));
                var tint=new Color(j%3==0?"d89845":"fbda8a");
                stone.Face(foot,mid-along*.034f,mid+along*.034f,tint,Vector3.Left*side);
                stone.Face(mid+along*.034f,mid-along*.034f,tip,tint,up);
            }
        }

        // Each fungus has a bent stem, a ribbed underside and a bell-shaped cap.
        void Fungi(float z,int side){
            for(int j=0;j<5+detail;j++){
                float s=R(.38f,1.15f),r=.32f*s;
                var foot=Wall(z+R(-.72f,.72f),side,R(.55f,1.72f),.09f);
                var bend=foot+new Vector3(-.43f*side,.06f,0);
                var top=bend+new Vector3(-side*.21f,.31f*s,0);
                var bark=new Color("a99b73");
                stone.Pillar(foot,bend,.085f*s,.071f*s,bark,5);
                stone.Pillar(bend,top,.071f*s,.046f*s,bark,5);
                Color cap=new(j%3==0?"c9dd68":"5cceb0");
                Vector3 Edge(int n)=>top+new Vector3(Cos(n*Tau/10),.07f*Sin(n*Tau*.3f),Sin(n*Tau/10))*r;
                for(int i=0;i<10;i++){
                    var a=Edge(i);var b=Edge(i+1);
                    stone.Face(a,b,top+up*r*.68f,cap.Lightened((i%2)*.13f),up);
                    stone.Face(b,a,top+up*r*.09f,new Color(i%2==0?"ffeda6":"c2c693"),-up);
                    Veil(a,b,up*.036f,up*.036f,light,.59f,.59f,j);
                }
                Halo(top+up*r*.53f,r*2.4f,cap,.17f);
            }
        }

        // Radial frost grows in six branches. Geodes use nested scalloped
        // mineral bands around a dark cavity and a few bright internal facets.
        void Mineral(float z,int side,bool frost){
            float s=R(.51f,1.01f);
            var p=Wall(z,side,R(1.81f,2.7f),.81f);
            var normal=Vector3.Left*side;
            Vector3 Ray(float a)=>up*Sin(a)+along*Cos(a);
            if(frost){
                for(int j=0;j<6;j++){
                    var dir=Ray(Tau*j/6+.18f);
                    var end=p+dir*s;
                    Veil(p,end,dir.Cross(normal)*.078f,dir.Cross(normal)*.026f,light,.53f,.31f,z);
                    for(int i=1;i<=3;i++)for(int branch=-1;branch<=1;branch+=2){
                        var start=p+dir*s*(.21f*i);
                        var tip=start+Ray(Tau*j/6+.18f+.91f*branch)*(.26f*s);
                        Veil(start,tip,dir*.034f,dir*.015f,new Color("ddffff"),.74f,.26f,z);
                    }
                }
                Halo(p,s*.76f,light,.21f);
                return;
            }
            Vector3 Band(int i,int band){
                float a=Tau*i/16;
                float eccentric=.87f+.15f*Sin(5*a+z)+.11f*Cos(3*a-z);
                var radial=Ray(a)*s*(.22f*band)*eccentric;
                radial.Y*=1.24f;
                return p+radial+normal*band*(.091f+.024f*Sin(3*a));
            }
            for(int i=0;i<16;i++){
                // Embed the rim in the irregular rock face rather than
                // leaving a gap when the tunnel widens behind a geode.
                Vector3 Anchor(Vector3 v){
                    v.X=TunnelX(v.Z)+side*(TunnelRadius(v.Z)+.28f);
                    return v;
                }
                var edge=Band(i,5);var next=Band(i+1,5);
                var outwards=Ray(Tau*(i+.5f)/16);
                stone.Face(edge,next,Anchor(edge),StoneTint,outwards);
                stone.Face(Anchor(edge),next,Anchor(next),StoneTint.Darkened(.13f),outwards);
                if(i%3==0){
                    var shard=Band(i,3);
                    var tip=shard.Lerp(p+normal*.42f,R(.32f,.74f));
                    stone.Pillar(shard,tip,s*.103f,.009f,new Color("edcdff"),5);
                    Halo(tip,.14f,light,.41f);
                }
                for(int j=0;j<5;j++){
                    Color tint=new(j switch{0=>"41315f",1=>"724a9d",2=>"df9fe4",3=>"af82ca",_=>"624a79"});
                    var a=Band(i,j);var b=Band(i+1,j);var c=Band(i,j+1);var d=Band(i+1,j+1);
                    stone.Face(a,b,c,tint,normal);stone.Face(c,b,d,tint.Lightened(.11f),normal);
                    if(j==2)Veil(a,b,Ray(Tau*i/16)*.064f,Ray(Tau*(i+1)/16)*.064f,light,.6f,.6f,i*.18f);
                }
            }
            Halo(p+normal*.42f,s*.78f,light,.21f);
        }

        void Reef(float z,int side){
            var foot=Wall(z,side,-.04f,.87f);
            Color tint=new(R(0,1)<.45f?"fdac80":"df687b");
            void Coral(Vector3 a,float angle,float length,int level){
                var b=a+new Vector3(-.14f*side,Cos(angle),Sin(angle))*length;
                stone.Pillar(a,b,.022f*level,.022f*(level-.82f),tint,5);
                if(level==1){Halo(b,.087f,light,.37f);return;}
                Coral(b,angle+R(.27f,.76f),length*.71f,level-1);
                Coral(b,angle-R(.24f,.72f),length*.74f,level-1);
            }
            Coral(foot,R(-.38f,.38f),.7f,4);
            for(int i=0;i<6;i++){
                var p=Wall(z+R(-.91f,.91f),side,.04f,R(.82f,1.48f));
                float a=R(0,Tau),r=R(.18f,.39f);
                Vector3 Ridge(int j)=>p+new Vector3(Cos(a+j*.19f),.44f+.09f*(j%2),Sin(a+j*.19f))*r;
                for(int j=0;j<11;j++)stone.Face(p,Ridge(j),Ridge(j+1),new Color(j%2==0?"f6c596":"ffede0"),up);
            }
        }

        for(int i=0;i<17;i++){
            int side=i%2==0?1:-1;
            float z=-20+2.5f*i+R(-.78f,.78f);
            if(world==3&&i%3==0||world==2&&i%4==3)continue;
            switch(world){
                case 0:Clay(z,side);break;
                case 1:Fungi(z,side);break;
                case 2:Mineral(z,side,true);break;
                case 3:Mineral(z,side,false);break;
                case 4:Reef(z,side);break;
            }
        }
        // A pool of light beneath a fissure, then several metres of deep shade.
        // The beam reaches the floor at every ceiling height. The thin veil
        // keeps the shaft legible at the lowest non-volumetric quality level.
        for(int i=0;i<3;i++){
            float z=11.3f-i*13.6f+R(-1.4f,1.4f),side=world is 1 or 3?-1:1;
            float x=TunnelX(z);
            var opening=new Vector3(x-R(.64f,1.68f)*side,Roof(z)-.55f,z);
            float landing=z+R(.7f,1.9f),px=TunnelX(landing)+R(.38f,1.42f)*side;
            var floor=new Vector3(px,CavernFloor(px,landing)+.035f,landing);
            float length=opening.DistanceTo(floor);
            float power=length*(i==1?1.12f:1.55f);
            Color ray=light.Lerp(new Color("fff7db"),world==2?.29f:.49f);
            var spot=new SpotLight3D{LightColor=ray,LightEnergy=power,LightSpecular=.5f,
                LightVolumetricFogEnergy=1.65f,SpotAngle=Atan2(i==1?1.55f:2.28f,length)*180/PI,
                SpotAngleAttenuation=1.45f,SpotAttenuation=.9f,SpotRange=length*1.48f};
            root.AddChild(spot);spot.LookAtFromPosition(opening,floor,up);
            skylights.Add((spot,power,i*2.17f+world*.67f));
            if(detail>0){
                var haze=new FogMaterial{Density=.038f,Albedo=ray,EdgeFade=1.7f};
                root.AddChild(new FogVolume{Shape=RenderingServer.FogVolumeShape.Ellipsoid,
                    Size=new Vector3(4.5f,length+2,3.8f),Position=opening.Lerp(floor,.58f),Material=haze});
            }
            var width=new Vector3(R(.52f,1.16f),.02f,.41f);
            for(int j=0;j<3;j++){
                float a=j-1;
                Veil(opening+along*.17f*a,floor+along*.94f*a,width*.42f,width*1.6f,
                    ray,(detail==0?.079f:.034f)*(j==1?1:.64f),0,i+j*.3f);
            }
            Halo(opening,.74f,ray,.22f);
            for(int j=0;j<9+detail*6;j++){
                var p=opening.Lerp(floor,R(.09f,.89f))+new Vector3(R(-.62f,.62f),0,R(-.56f,.56f));
                Halo(p,R(.014f,.039f),ray,.52f,true);
            }
        }
        if(world==2){
            for(int i=0;i<96;i++){
                float z=-22+i*.45f;
                Vector3 Ribbon(float t)=>new(TunnelX(t)+1.62f*Sin(t*.69f),Roof(t)-1.95f+.51f*Cos(.9f*t),t);
                Veil(Ribbon(z),Ribbon(z+.45f),up*.89f,up*.89f,light,.235f,.235f,z*.61f);
            }
        }
        for(int i=0;i<72+60*detail;i++){
            float z=R(-21,21);
            float x=TunnelX(z)+R(-.74f,.74f)*TunnelRadius(z);
            float y=R(CavernFloor(x,z)+.6f,Roof(z)-.64f);
            Halo(new Vector3(x,y,z),R(.027f,.073f),light,R(.17f,.46f),true);
        }
        // Fine hanging threads catch the light in pockets of the high vault.
        // Attach both the filament and its beads to the same static curve.
        if(world==1){
            for(int k=0;k<9;k++){
                float side=k%2==0?1:-1,z=16.7f-4.2f*k;
                float length=R(.42f,.79f);
                for(int j=0;j<8+detail*5;j++){
                    float t=z+R(-.68f,.68f);
                    float x=TunnelX(t)+side*TunnelRadius(t)*R(.28f,.71f);
                    var top=new Vector3(x,Roof(t)+.37f,t);
                    float fall=(top.Y-CavernFloor(x,t)-1.12f)*length*R(.5f,1.1f);
                    var tip=top+new Vector3(.08f*Sin(j),-fall,.08f*Cos(j));
                    var width=Vector3.Right*.013f;
                    Veil(top,tip,width,width,light,.03f,.25f,j*.84f);
                    for(int i=0;i<4;i++){
                        var bead=top.Lerp(tip,i==3?1:R(.24f,.94f));
                        Halo(bead,i==3?.069f:.024f,light,i==3?.73f:.45f);
                    }
                }
            }
        }
        stone.Build(root,world is 2 or 3);
        grottoShader??=new Shader{Code=GrottoCode};
        grottoLight=new ShaderMaterial{Shader=grottoShader};
        root.AddChild(new MeshInstance3D{Mesh=shine.Commit(),MaterialOverride=grottoLight,
            ExtraCullMargin=2f,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        grottoAge=0;
    }

    private void CaveDetailsStep(float dt){
        if(grottoLight==null)return;
        // Photo mode rebuilds the normal head pose every frame. Reapply just
        // the cached glance while the pendants and lighting clock stay frozen.
        if(dt>0){
            grottoAge+=dt;
            AdvanceEcho(dt);
            grottoLight.SetShaderParameter(GrottoTime,grottoAge);
            wonderMaterial?.SetShaderParameter(GrottoTime,grottoAge);
            foreach(var (beam,power,phase) in skylights){
                float slow=.5f+.5f*Sin(.33f*grottoAge+phase);
                beam.LightEnergy=power*(.74f+.22f*slow+.04f*Cos(.59f*grottoAge-phase));
            }
            if(lantern!=null)
                lantern.LightEnergy=1.12f+.075f*Sin(.86f*grottoAge)+.035f*Cos(.43f*grottoAge);
            float best=0;
            Vector3 glance=Vector3.Zero;
            foreach(var gem in jewels){
                float distance=location.DistanceTo(new Vector2(gem.Rest.X,gem.Rest.Z));
                float target=1-Ease(1.7f,5.6f,distance);
                gem.Near=Smooth(gem.Near,target,Damp(gem.Near<target?1.93f:.83f,dt));
                // Infrequent swells peak one at a time. Proximity answers the
                // fox independently, with a slower fade once they turn away.
                float rate=.31f+.064f*Cos(gem.Phase);
                float wave=.5f+.5f*Sin(rate*grottoAge+gem.Phase);
                float crest=Square(Square(Square(wave)))*(.74f+.26f*Cos(.13f*grottoAge-gem.Phase));
                float lift=gem.Near*(.91f+.09f*Sin(1.74f*grottoAge+gem.Phase));
                gem.Cut.Position=gem.Rest+Vector3.Up*(.123f*lift+.043f*crest);
                gem.Cut.Rotation=new Vector3(.16f*lift,gem.Phase+.26f*grottoAge,.09f*crest);
                float echo=echoRadius<0?0:1-Ease(.2f,3.8f,Abs(callSource.DistanceTo(new(gem.Rest.X,gem.Rest.Z))-echoRadius));
                gem.Material.SetShaderParameter(Brilliance,.54f+.44f*crest+.73f*lift+1.8f*echo);
                gem.Glow.LightEnergy=.39f+.84f*crest+1.91f*lift+4.3f*echo;
                if(zen||act>0||speed>3.9f||gem.Near<.025f)continue;
                var local=actor.ToLocal(gem.Cut.Position);
                float turn=Atan2(-local.X,-local.Z);
                float interest=gem.Near*(1-Ease(.86f,1.94f,Abs(turn)))*(1-Ease(1.3f,3.9f,speed));
                if(interest<=best)continue;
                best=interest;
                glance=new Vector3(.14f,Math.Clamp(turn,-.51f,.51f),-.13f*Sin(turn*2))*interest;
            }
            gemGlance=gemGlance.Lerp(glance,Damp(3.75f,dt));
        }
        if(zen||act>0)return;
        // Light simulation may run several ticks between pose evaluations.
        if(!head.Rotation.IsEqualApprox(turned))unturned=head.Rotation;
        head.Rotation=unturned+gemGlance;
        turned=head.Rotation;
    }

    private void ClearCaveDetails(){
        echoRadius=-1;caveQuartz=grottoLight=null;grottoAge=0;gemGlance=unturned=turned=Vector3.Zero;
        skylights.Clear();jewels.Clear();
    }
}
