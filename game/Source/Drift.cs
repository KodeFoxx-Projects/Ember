using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // A fixed bank for the guide. The same discovery works at the outlying
    // pools and on the river, even when the wind has carried the subject away.
    internal Vector2 FloatSite{get;private set;}
    internal bool ByFloats{
        get{
            foreach(var p in flotsam)
                if(location.DistanceSquaredTo(p.Home+p.Offset)<Square(p.Large?3.5f:1.75f))return true;
            return false;
        }
    }

    private sealed class FloatPiece(Vector2 home,bool large,float size,float radius,float phase,Vector2 flow){
        public readonly Vector2 Home=home,Flow=flow;
        public readonly List<FloatPiece> Neighbours=[];
        public readonly bool Large=large;
        public readonly float Size=size,Radius=radius,Phase=phase;
        public Vector2 Offset,Velocity;
        public float Pressure,Spin;
    }
    private readonly List<FloatPiece> flotsam=[];
    private readonly List<Vector2> backwaters=[];
    private readonly Mesh?[,] floatModels=new Mesh?[RegionCount,2];
    private MultiMesh afloat=null!,fragments=null!;
    private float wakeDelay;
    private const float FloatTravel=.83f;

    private Vector2 ChannelFlow(Vector2 p){
        if(world>1)return Vector2.Zero;
        // A twig caught in an eddy still points downstream. Respect bends
        // and the different directions of the two arms of the river.
        float closest=float.PositiveInfinity;
        Vector2 direction=Vector2.Zero;
        foreach(var s in relief){
            if(s.Level>=0)continue;
            Vector2 start=new(s.X,s.Z),axis=new(s.EndX-s.X,s.EndZ-s.Z);
            if(axis.LengthSquared()<.01f)continue;
            var nearest=start+axis*Math.Clamp((p-start).Dot(axis)/axis.LengthSquared(),0,1);
            float d=nearest.DistanceSquaredTo(p);
            if(d>=closest||d>Square(s.Radius+1))continue;
            closest=d;direction=axis.Normalized();
        }
        return direction;
    }

    private float FloatClearance(Vector2 p){
        float gap=3;
        foreach(var item in flotsam){
            // Loose petals move aside. A branch or a slab of ice does not.
            if(!item.Large&&world!=2)continue;
            var delta=item.Home+item.Offset-p;
            if(delta.LengthSquared()<16)gap=Min(gap,delta.Length()-item.Radius);
        }
        return gap;
    }

    private bool WaterRoom(Vector2 p,float margin){
        // Check the entire envelope once on entry, including horizontal motion.
        // The underside of the deep blue ice tapers towards the bottom.
        if(Height(p.X,p.Y)>(world==2?-.59f:-.28f))return false;
        for(int i=0;i<24;i++){
            var q=p+Vector2.FromAngle(i*Tau/24)*margin;
            if(Height(q.X,q.Y)>-.08f)return false;
        }
        return true;
    }

    private void SetupDrift(){
        flotsam.Clear();backwaters.Clear();wakeDelay=0;
        var rng=new Random(64021+world);
        int big=0;
        float Range(float a,float b)=>a+(b-a)*rng.NextSingle();
        float largeRadius=world switch{0=>.55f,1=>.79f,2=>.77f,3=>.54f,_=>.8f};
        float chipRadius=world switch{0=>.38f,1=>.27f,2=>.37f,3=>.21f,_=>.51f};
        bool Place(Vector2 p,bool large,float size){
            float radius=(large?largeRadius:chipRadius)*size;
            foreach(var other in flotsam)
                if(other.Home.DistanceSquaredTo(p)<Square(radius+other.Radius+.43f))return false;
            if(!WaterRoom(p,radius+FloatTravel))return false;
            var item=new FloatPiece(p,large,size,radius,Range(0,Tau),ChannelFlow(p));
            // Only neighbours whose excursions can overlap need collision checks.
            foreach(var other in flotsam){
                if(other.Home.DistanceSquaredTo(p)>Square(radius+other.Radius+.19f+2*FloatTravel))continue;
                item.Neighbours.Add(other);
                other.Neighbours.Add(item);
            }
            if(large)big++;
            flotsam.Add(item);
            return true;
        }
        void Scatter(Vector2 p,bool sparse=false){
            int count=sparse?3:world switch{0=>6,1=>9,2=>4,3=>11,_=>5};
            for(int i=0;i<32&&count>0;i++){
                var q=p+Vector2.FromAngle(i*2.4f+world)*Range(1.22f,4.6f);
                bool large=!sparse&&i%7==3;
                if(Place(q,large,Range(.64f,large?.93f:1.22f)))count--;
            }
        }
        // Find the bank a few metres to the side of the drinking spot. This
        // keeps the fox's muzzle clear while drinking and gives the camera room.
        var ray=(Spot(1)-LakeCenter).Normalized().Rotated(world is 1 or 3?.21f:-.21f);
        float wet=4,dry=22;
        for(int i=0;i<12;i++){
            float mid=(wet+dry)*.5f;
            var p=LakeCenter+ray*mid;
            if(Height(p.X,p.Y)>0)dry=mid;else wet=mid;
        }
        FloatSite=LakeCenter+ray*(dry+.04f);
        var primary=FloatSite-ray*2.24f;
        if(!Place(primary,true,1)){
            primary-=ray*.54f;
            Place(primary,true,.82f);
        }
        Scatter(primary);
        void Around(Vector2 bank){
            // Search outwards from a known waterside landmark, so a curved
            // channel needs no hard-coded flow path or second depth map.
            for(int i=0;i<196;i++){
                var p=bank+Vector2.FromAngle(i*2.4f)*(.83f*Sqrt(i));
                if(Height(p.X,p.Y)>-.62f)continue;
                if(!Place(p,true,.9f))continue;
                backwaters.Add(p);
                Scatter(p);
                break;
            }
        }
        if(outerPool is Vector2 pool)Around(pool);
        int landmark=world switch{2 or 4=>7,3=>8,_=>6};
        if(landmark<secrets.Length)Around(new(secrets[landmark].X,secrets[landmark].Z));
        // Follow every submerged stretch of the generated relief. Skip the
        // fords and leave open water between groups for swooping shots.
        foreach(var s in relief){
            if(s.Level>=0)continue;
            Vector2 start=new(s.X,s.Z),end=new(s.EndX,s.EndZ);
            int n=Math.Max(1,(int)Ceiling(start.DistanceTo(end)/25));
            for(int i=0;i<n;i++){
                var p=start.Lerp(end,(i+.5f)/n);
                if(Height(p.X,p.Y)>-.68f||p.Length()>Boundary(Atan2(p.Y,p.X))-3)continue;
                if(backwaters.Exists(q=>p.DistanceSquaredTo(q)<19*19))continue;
                if(!Place(p,true,Range(.72f,1)))continue;
                backwaters.Add(p);Scatter(p,true);
            }
        }
        // Two draw calls for the whole region. A distant group costs only a
        // squared distance test and never uploads transforms to the renderer.
        afloat=Instances(floatModels[world,0]??=FloatMesh.Build(world,true),Math.Max(1,big));
        fragments=Instances(floatModels[world,1]??=FloatMesh.Build(world,false),Math.Max(1,flotsam.Count-big));
        DriftStep(0);
    }

    private void DriftStep(float dt){
        int large=0,small=0;
        int tier=DetailLevel;
        wakeDelay-=dt;
        foreach(var p in flotsam){
            float distance=p.Home.DistanceSquaredTo(location);
            float range=p.Large?34+5*tier:21+5*tier;
            if(distance>=range*range)continue;
            float visibility=1-Ease(Square(range-6),Square(range),distance);
            float phase=tick*(.43f+.037f*p.Phase)+p.Phase;
            var at=p.Home+p.Offset;
            var gap=at-location;
            float near=gap.Length();
            var away=near>.01f?gap/near:Vector2.FromAngle(p.Phase);
            float push=1-Ease(.34f+p.Radius,1.52f+p.Radius,near);
            if(push>.57f&&p.Pressure<=.57f&&wakeDelay<=0&&dt>0){
                Ripple(XZ(at));wakeDelay=.54f;
            }
            p.Pressure=push;
            // Use the very same five travelling wavefronts as lake.gdshader.
            float swell=0;
            for(int i=0;i<ages.Length;i++){
                if(ages[i]>=1.8f)continue;
                var origin=new Vector2(ripples[i].X,ripples[i].Z);
                float d=at.DistanceTo(origin)-ages[i]*1.35f;
                swell+=(1-Ease(0,.42f,Abs(d)))*(1-Ease(.1f,1.8f,ages[i]))*Cos(d*12);
            }
            swell=Math.Clamp(swell,-1,1);
            var current=WindDir*(Breeze*(.27f+.15f*Sin(phase)))+Vector2.FromAngle(phase*.47f)*.16f;
            current+=p.Flow*(.24f+.09f*Sin(.64f*phase));
            var goal=current+away*(push*(1+.11f*speed)+.09f*swell);
            foreach(var other in p.Neighbours){
                var separation=at-(other.Home+other.Offset);
                float limit=p.Radius+other.Radius+.19f;
                if(separation.LengthSquared()<limit*limit)
                    goal+=separation.Normalized()*((limit-separation.Length())*1.72f);
            }
            float inertia=world==2?3.4f:p.Large?4.7f:6.4f;
            p.Velocity=(p.Velocity+(goal-p.Offset)*(inertia*inertia*dt))*Exp(-1.68f*inertia*dt);
            p.Offset=(p.Offset+p.Velocity*dt).LimitLength(FloatTravel);
            float pitch=.023f*Sin(phase*3.1f)+.063f*swell+.11f*push*away.X;
            p.Spin=Smooth(p.Spin,p.Velocity.Cross(away),Damp(4.2f,dt));
            float baseYaw=p.Large&&p.Flow!=Vector2.Zero?-p.Flow.Angle():p.Phase;
            float yaw=baseYaw+.26f*Sin(phase)+WindDir.Cross(Vector2.FromAngle(p.Phase))*Breeze*.15f+p.Spin*.19f;
            float roll=.029f*Cos(phase*2.4f)+.07f*push*away.Y;
            float bob=.007f+.008f*Sin(phase*3.7f)+.022f*swell-.018f*push;
            var basis=Basis.FromEuler(new(pitch,yaw,roll)).Scaled(Vector3.One*Max(.001f,p.Size*visibility));
            var transform=new Transform3D(basis,XZ(p.Home+p.Offset,bob));
            if(p.Large)afloat.SetInstanceTransform(large++,transform);
            else fragments.SetInstanceTransform(small++,transform);
        }
        afloat.VisibleInstanceCount=large;
        fragments.VisibleInstanceCount=small;
    }

    private void CheckDrift(){
        // Check the playable bank and every actual outer anchor, including
        // motion at the edge of its envelope. Leave the guide state untouched.
        RequireProfile(flotsam.Count>0&&flotsam[0].Large&&backwaters.Count>0,"drift anchors "+world);
        var saved=location;
        var wind=WindDir;
        int previous=splash;
        var oldWaves=(Vector3[])ripples.Clone();
        var oldAges=(float[])ages.Clone();
        float breeze=Breeze,clock=tick,delay=wakeDelay;
        wakeDelay=0;
        try{
            foreach(var fish in shoal)
                RequireProfile(Height(fish.Home.X,fish.Home.Y)<-.58f,"fish home underwater "+world);
            foreach(var p in flotsam){
                for(int i=0;i<24;i++){
                    var q=p.Home+Vector2.FromAngle(i*Tau/24)*(FloatTravel+p.Radius);
                    RequireProfile(Height(q.X,q.Y)<0,"floating on water "+world);
                }
            }
            foreach(var p in backwaters){
                location=p;DriftStep(0);
                RequireProfile(ByFloats&&afloat.VisibleInstanceCount>0,"outer discovery "+world);
            }
            location=FloatSite;DriftStep(0);
            RequireProfile(ByFloats&&afloat.VisibleInstanceCount>0&&Abs(Height(location.X,location.Y))<.12f,"float bank "+world);
            var lead=flotsam[0];
            location=lead.Home+Vector2.Right*.33f;
            Breeze=0;
            DriftStep(.05f);
            RequireProfile(splash!=previous&&ages[previous]==0,"ripples after contact "+world);
            Array.Fill(ages,9f);wakeDelay=100;
            for(int i=0;i<22;i++){tick+=.05f;DriftStep(.05f);}
            float pushed=lead.Offset.X;
            RequireProfile(pushed<-.19f&&lead.Offset.Length()<=FloatTravel+.001f,"passing fox "+world);
            location=FloatSite;WindDir=Vector2.Right;Breeze=1;
            for(int i=0;i<56;i++){tick+=.05f;DriftStep(.05f);}
            RequireProfile(lead.Offset.X>pushed+.15f&&ByFloats,"wind and return "+world);
            GD.Print($"Ember test: {world}, {flotsam.Count} floating pieces, {backwaters.Count} outlying groups, water clearance and wake OK.");
        }finally{
            foreach(var p in flotsam){p.Offset=p.Velocity=Vector2.Zero;p.Spin=p.Pressure=0;}
            location=saved;WindDir=wind;Breeze=breeze;tick=clock;
            oldWaves.CopyTo(ripples,0);oldAges.CopyTo(ages,0);splash=previous;
            wakeDelay=delay;DriftStep(0);
        }
    }

    private sealed class FloatMesh
    {
        private readonly ImmediateMesh mesh=new();
        private static readonly Vector3 Up=Vector3.Up;
        private static Vector3 Radial(float a)=>new(Cos(a),0,Sin(a));
        public static Mesh Build(int region,bool large){
            var model=new FloatMesh();
            var mat=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                Roughness=region==2?.27f:.46f,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
            model.mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
            switch(region){
                case 0:model.Lily(large);break;
                case 1:model.Autumn(large);break;
                case 2:model.Ice(large);break;
                case 3:model.Cherry(large);break;
                case 4:model.Wrack(large);break;
            }
            model.mesh.SurfaceEnd();
            return model.mesh;
        }
        private void Face(Vector3 a,Vector3 b,Vector3 c,Color tint){
            mesh.SurfaceSetNormal((b-a).Cross(c-a).Normalized());
            mesh.SurfaceSetColor(tint);
            mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(c);mesh.SurfaceAddVertex(b);
        }
        private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){
            Face(a,b,c,tint);Face(a,c,d,tint);
        }
        private void Rod(Vector3 from,Vector3 to,float a,float b,Color tint,int sides=6){
            var axis=(to-from).Normalized();
            var cross=axis.Cross(Abs(axis.Y)<.85f?Up:Vector3.Right).Normalized();
            var side=axis.Cross(cross);
            Vector3 Edge(int i)=>cross*Cos(i*Tau/sides)+side*Sin(i*Tau/sides);
            for(int i=0;i<sides;i++){
                var l=Edge(i);
                var r=Edge(i+1);
                Quad(from+a*l,from+a*r,to+b*r,to+b*l,tint.Lightened(.06f*(i%3)));
                Face(to,to+b*l,to+b*r,tint.Lightened(.29f));
            }
        }
        private void Gem(Vector3 center,float size,Color tint){
            for(int i=0;i<6;i++){
                var a=Radial(i*Tau/6)*size;
                var b=Radial((i+1)*Tau/6)*size;
                Face(center-Up*size,center+a,center+b,tint.Darkened(.23f));
                Quad(center+a,center+Up*size*.67f+a*.68f,center+Up*size*.67f+b*.68f,center+b,tint);
                Face(center+Up*size,center+Up*size*.67f+b*.68f,center+Up*size*.67f+a*.68f,tint.Lightened(.23f));
            }
        }
        // Cupped petals, with a folded midrib and a separate tip on each side.
        private void Petal(Vector3 p,float a,float reach,float width,float rise,Color tint,bool notch=false){
            var along=Radial(a)*reach;
            var edge=Radial(a+PI*.5f)*width;
            var middle=p+along*.57f+Up*(rise*.39f);
            var tip=p+along*(notch?.81f:1)+Up*rise;
            for(int side=-1;side<=1;side+=2){
                var lip=middle+edge*side+Up*(width*.31f);
                var end=p+along*(notch?.95f:.83f)+edge*(.66f*side)+Up*(rise+width*.11f);
                var color=side==1?tint:tint.Lightened(.12f);
                if(side>0){
                    Face(p,lip,middle,color);Quad(middle,lip,end,tip,color.Lightened(.13f));
                }else{
                    Face(p,middle,lip,color);Quad(middle,tip,end,lip,color.Lightened(.13f));
                }
            }
        }

        private void Lily(bool large){
            // A notched, scalloped leaf and its radiating veins. The flower
            // rises next to the notch, with three staggered whorls of petals.
            float radius=large?.48f:.33f;
            Vector3 core=new(-.039f,.014f,0);
            Vector3 Edge(int i){
                float a=.26f+i*(Tau-.52f)/24;
                return Radial(a)*(radius*(1+.029f*Cos(a*7)))+Up*(.016f+.009f*Sin(a*5));
            }
            for(int i=0;i<24;i++){
                var a=Edge(i);
                var b=Edge(i+1);
                var c=core.Lerp(a,.88f);
                var d=core.Lerp(b,.88f);
                Face(core,d,c,new(i%3==2?"51812e":"3d7638"));
                Quad(c,d,b,a,new("79a543"));
                Quad(a,b,b-Up*.032f,a-Up*.032f,new("3f6827"));
                if(i%2==0){
                    var end=core.Lerp(a,.82f)+Up*.002f;
                    var start=core+Up*.002f;
                    Face(start,start+(b-a)*.09f,end,new("9fb951"));
                }
            }
            if(!large)return;
            var bulb=new Vector3(.173f,.036f,.013f);
            for(int i=0;i<9;i++){
                float a=Tau*i/9;
                Petal(bulb,a,.29f,.078f,.098f,new("e5c7ba"));
                Petal(bulb+Up*.013f,a+.29f,.227f,.07f,.174f,new("fff2e4"));
                Petal(bulb+Up*.026f,a+.52f,.151f,.049f,.198f,new("fff9da"));
                var filament=bulb+Radial(a)*.06f;
                Rod(filament,filament+Up*.147f,.009f,.016f,new("f7bb35"),4);
            }
            Gem(bulb+Up*.144f,.058f,new("e49d16"));
        }

        private void Maple(Vector3 p,float angle,float size,Color tint){
            var stem=Radial(angle)*size;
            Rod(p-stem*.119f,p,.011f,.006f,new("af491c"),4);
            for(int i=-2;i<=2;i++){
                float a=angle+.67f*i;
                var tip=p+Radial(a)*((.244f-.046f*Abs(i))*size)+Up*.024f;
                var vein=p.Lerp(tip,.63f)+Up*.022f;
                var l=p+Radial(a-.37f)*(.102f*size);
                var r=p+Radial(a+.37f)*(.102f*size);
                var lateral=Radial(a+PI*.5f)*(.057f*size);
                var ridge=vein-Up*.017f;
                Face(p,r,vein,tint);Face(p,vein,l,tint.Lightened(.11f));
                Face(vein,r,ridge+lateral,tint);
                Face(vein,ridge+lateral,tip,tint.Lightened(.13f));
                Face(vein,tip,ridge-lateral,tint.Lightened(.19f));
                Face(vein,ridge-lateral,l,tint);
                Face(p+Up*.002f,p+Up*.002f+lateral*.085f,vein+Up*.002f,new("ffd57e"));
            }
        }
        private void Autumn(bool large){
            if(!large){Maple(new(-.05f,.012f,0),0,1,new("f9761e"));return;}
            Color bark=new("683524");
            Vector3 a=new(-.66f,0,-.116f),b=new(-.21f,.028f,.052f),
                c=new(.147f,.064f,.04f),d=new(.63f,.011f,.196f);
            Rod(b,a,.058f,.088f,bark,8);
            Rod(a,a+new Vector3(-.009f,0,-.003f),.061f,.061f,new("ae662b"));
            Rod(b,c,.063f,.041f,bark);Rod(c,d,.047f,.018f,bark);
            var fork=new Vector3(.29f,.085f,-.21f);
            Rod(b,fork,.034f,.019f,bark);Rod(fork,fork+new Vector3(.27f,.023f,-.18f),.021f,.005f,bark);
            Rod(fork,fork+new Vector3(.04f,.131f,-.21f),.017f,.008f,bark);
            Maple(fork,-.38f,.9f,new("f94815"));
            Maple(new(-.31f,.066f,.17f),1.85f,1.15f,new("e9990e"));
            Maple(new(.32f,.043f,.199f),1.37f,.85f,new("cd3013"));
        }

        private void Ice(bool large){
            // The dark keel reaches well below the waterline. A pale bevel
            // catches moonlight, while narrow blue fractures split the cap.
            int sides=large?11:7;
            float size=large?1:.49f;
            Vector3 Edge(int index){
                int i=index%sides;
                float radius=.62f+.09f*Sin(i*3.48f)+.04f*Cos(i*1.41f)-(i==2?.18f:0);
                return Radial(i*Tau/sides)*new Vector3(1,1,.78f)*radius*size;
            }
            var center=Up*(.082f*size);
            for(int i=0;i<sides;i++){
                var a=Edge(i);
                var b=Edge(i+1);
                var top=a*.94f+Up*((.061f+.01f*Sin(i*2.7f))*size);
                var end=b*.94f+Up*((.061f+.01f*Sin(((i+1)%sides)*2.7f))*size);
                var baseA=a*.69f-Up*(.43f*size);
                var baseB=b*.69f-Up*(.43f*size);
                Quad(baseA,a,b,baseB,new(i%3==1?"277fb0":"479dbd"));
                Face(-Up*(.49f*size),baseA,baseB,new("226494"));
                Quad(a,top,end,b,new(i%2==0?"87d9f9":"b5f1ff"));
                var capA=top*.88f+Up*(.021f*size);
                var capB=end*.88f+Up*(.021f*size);
                Quad(top,capA,capB,end,new("edfaff"));
                Face(center,capB,capA,new(i%3==0?"caefff":"b3e4fc"));
                if(i is 2 or 6 or 9){
                    var root=center.Lerp(capA,.23f)+Up*.002f;
                    Face(root,capA+Up*.002f+(capB-capA)*.053f,capA+Up*.002f,new("569cce"));
                }
            }
        }

        private void Cherry(bool large){
            void Flower(Vector3 p,float angle,float size){
                for(int i=0;i<5;i++){
                    float a=angle+i*Tau/5;
                    Petal(p,a,.17f*size,.084f*size,.037f*size,new(i%2==0?"ff8eb6":"ffc1da"),true);
                    Gem(p+Radial(a)*(.035f*size)+Up*(.039f*size),.011f*size,new("ffdc6b"));
                }
                Gem(p+Up*(.024f*size),.036f*size,new("ce446b"));
            }
            if(!large){Flower(Up*.005f,0,1);return;}
            Rod(new(-.35f,.004f,-.09f),new(.33f,.027f,.095f),.026f,.009f,new("6d3e2d"));
            Rod(Vector3.Zero,new(.067f,.036f,-.224f),.018f,.007f,new("743534"));
            Flower(new(-.24f,.027f,-.07f),.25f,1.26f);
            Flower(new(.09f,.037f,-.197f),1.8f,.93f);
            Flower(new(.28f,.039f,.091f),.03f,1.17f);
            for(int i=0;i<5;i++)
                Petal(Radial(i*.64f)*.35f,i*2.4f,.13f,.051f,.027f,new("ffbace"),true);
        }

        private void Wrack(bool large){
            // Bladder wrack branches into forks. Air bladders grow in pairs,
            // on either side of the central rib of the flattened frond.
            void Frond(Vector3 root,float angle,float size){
                var axis=Radial(angle);
                var side=Radial(angle+PI*.5f);
                Vector3 At(float t)=>root+size*(axis*(t*.46f)+side*(.04f*Sin(t*Tau))+Up*(.019f*Sin(t*PI)));
                for(int i=0;i<6;i++){
                    var a=At(i/6f);
                    var b=At((i+1)/6f);
                    var edgeA=side*(size*(i==0?.019f:.067f))+Up*(.013f*Cos(i*2.2f));
                    var edgeB=side*(size*(i==5?.025f:.067f))+Up*(.013f*Cos((i+1)*2.2f));
                    Quad(a,a+edgeA,b+edgeB,b,new("899337"));
                    Quad(a,b,b-edgeB,a-edgeA,new("58672c"));
                    Quad(a+Up*.004f,a+Up*.004f+side*.01f,b+Up*.004f+side*.01f,b+Up*.004f,new("beb047"));
                }
                for(int sign=-1;sign<=1;sign+=2){
                    Gem(At(.52f)+side*(sign*.041f*size)+Up*.013f,.047f*size,new("b38929"));
                    Petal(At(1),angle+sign*.44f,.24f*size,.052f*size,.029f,new("847323"));
                }
            }
            if(!large){Frond(new(-.21f,0,0),0,.87f);return;}
            Color wood=new("b47e50");
            Vector3 a=new(-.67f,.014f,-.23f),b=new(-.22f,.007f,.014f),
                c=new(.23f,.016f,-.04f),d=new(.59f,.011f,.04f);
            Rod(b,a,.091f,.059f,wood,8);
            Rod(b,c,.099f,.066f,wood,8);
            Rod(c,d,.074f,.046f,wood,8);
            Rod(c,c+new Vector3(.17f,.12f,-.22f),.049f,.014f,wood);
            Frond(new(-.21f,.022f,.04f),2.02f,.84f);
            Frond(new(-.23f,.01f,-.06f),-1.42f,.79f);
            Frond(new(.21f,.02f,.04f),.86f,.77f);
        }
    }
}
