using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private ShaderMaterial season=null!;
    private int Basin=>world<3?world:world-3;
    private Vector2 LakeCenter=>new((world<3?1:-1)*(9-5*Basin),-11);
    internal float TrailX(float z){
        if(world==0)return 3.2f*Sin((z-13)*.24f)-.21f*(13-z);
        if(world==3){
            if(z>39&&z<85)return -31+3*Sin((z-64)*.15f);
            if(z< -51&&z> -103)return 16-7*Sin((z+82)*.15f);
        }
        return 1000;
    }
    private static readonly StringName SeasonClock="clock", SeasonPaws="paws";
    private enum Drift { Rooted, Floating, Falling, Crystal }

    // One faceted mesh per motif. Wide fields share it across spatial batches.
    private sealed class Motif(Drift motion)
    {
        private readonly List<Vector3> vertices=[], normals=[];
        private readonly List<Color> colors=[];
        private readonly List<(Transform3D transform,Color data)> copies=[];
        private static Vector3 Radial(float a,float r)=>new(Cos(a)*r,0,Sin(a)*r);
        private static readonly Vector3 Up=Vector3.Up;

        private void Face(Vector3 a,Vector3 b,Vector3 c,Color tint){
            var n=(b-a).Cross(c-a).Normalized();
            vertices.Add(a);vertices.Add(c);vertices.Add(b);
            for(int i=0;i<3;i++){normals.Add(n);colors.Add(tint);}
        }
        private void Band(Vector3 lo,float r,Vector3 hi,float s,Color tint,int sides=6){
            for(int i=0;i<sides;i++){
                var a=Radial(Tau*i/sides,1);
                var b=Radial(Tau*(i+1)/sides,1);
                Face(lo+a*r,hi+a*s,lo+b*r,tint);
                if(s>0)Face(lo+b*r,hi+a*s,hi+b*s,tint);
            }
        }
        private void Blade(Vector3 root,float a,float reach,float rise,float width,Color tint){
            var tip=root+Radial(a,reach)+Up*rise;
            var mid=root.Lerp(tip,.53f)+Up*.038f;
            var edge=Radial(a+PI*.5f,width);
            Face(root,mid+edge,tip,tint);
            Face(root,tip,mid-edge,tint.Lightened(.11f));
        }
        public static Motif Reeds(bool autumn){
            var m=new Motif(Drift.Rooted);
            Color leaf=new(autumn?"b8782b":"6a973d"),grain=new(autumn?"f8b563":"eacc89");
            for(int i=0;i<10;i++)
                m.Blade(Vector3.Zero,i*2.4f,.26f+.08f*(i%3),.52f+.14f*(i%4),.042f,leaf);
            for(int i=0;i<3;i++){
                var dir=Radial(i*2.12f,.25f)+Up*(.85f+.18f*i);
                m.Band(Vector3.Zero,.02f,dir,.012f,leaf,3);
                m.Band(dir,.024f,dir*1.12f,.053f,grain,4);
                m.Band(dir*1.12f,.053f,dir*1.34f,0,grain.Lightened(.26f),4);
            }
            return m;
        }
        public static Motif Lupine(){
            var m=new Motif(Drift.Rooted);
            Color violet=new("6438af"),lilac=new("ebcdff");
            m.Band(Vector3.Zero,.024f,Up*.89f,.012f,new("629950"),3);
            for(int i=0;i<8;i++)
                m.Blade(Up*(.04f*i),2.4f*i,.21f,.16f,.053f,new("669a55"));
            for(int i=0;i<24;i++){
                float t=i/24f;
                m.Blade(Up*(.42f+.48f*t),i*2.4f,.132f-.083f*t,.105f,.063f-.035f*t,violet.Lerp(lilac,t));
            }
            return m;
        }
        public static Motif Blossom(bool drifting){
            var m=new Motif(drifting?Drift.Falling:Drift.Rooted);
            if(drifting){
                m.Blade(Vector3.Zero,0,.137f,.03f,.061f,new("ffbbd5"));
                m.Blade(Vector3.Zero,PI,.072f,.025f,.034f,new("fff2e2"));
                return m;
            }
            for(int i=0;i<3;i++){
                var top=Radial(i*2.1f,.19f)+Up*(.57f+.14f*i);
                m.Band(Vector3.Zero,.02f,top,.012f,new("779553"),3);
                m.Blade(top*.45f,i*2.1f,.21f,.1f,.058f,new("8baf51"));
                for(int j=0;j<5;j++)m.Blade(top,j*Tau/5,.15f,.054f,.069f,new(i==1?"f68daa":"ffe4ed"));
                m.Band(top,.059f,top+Up*.089f,0,new("ffbd39"),5);
            }
            return m;
        }
        public static Motif Kelp(){
            var m=new Motif(Drift.Floating);
            for(int i=0;i<7;i++)
                m.Blade(Vector3.Zero,i*.54f,.25f+.063f*(i%3),.015f,.041f,new(i%2==0?"bda53a":"9b8722"));
            return m;
        }
        public static Motif Shell(){
            var m=new Motif(Drift.Rooted);
            for(int i=0;i<12;i++){
                Vector3 Ridge(int j)=>Radial(j*.21f,.276f-.007f*Abs(j-6))+Up*(.118f+.042f*(j%2));
                var a=Ridge(i);
                var b=Ridge(i+1);
                m.Face(Up*.05f,b,a,new(i%2==0?"ffb681":"fff3cc"));
                m.Face(a,b,b-Up*.23f,new("e49d88"));
                m.Face(a,b-Up*.23f,a-Up*.23f,new("ffe6be"));
            }
            return m;
        }
        public static Motif Lily(bool bloom){
            var m=new Motif(Drift.Floating);
            for(int i=0;i<13;i++){
                var a=Radial(Tau*i/14,.34f);
                var b=Radial(Tau*(i+1)/14,.34f);
                m.Face(Up*.012f,b,a,new(i%3==0?"75ad53":"58984f"));
            }
            if(!bloom)return m;
            for(int i=0;i<8;i++){
                float a=i*Tau/8;
                m.Blade(Up*.013f,a,.225f,.099f,.063f,new("ff9cb2"));
                m.Blade(Up*.02f,a+.38f,.135f,.14f,.041f,new("fff2e1"));
            }
            m.Band(Up*.051f,.071f,Up*.166f,0,new("ffb735"));
            return m;
        }
        public static Motif Toadstool(){
            var m=new Motif(Drift.Rooted);
            var cap=new Vector3(.026f,.34f,0);
            m.Band(Vector3.Zero,.088f,cap,.047f,new("f2ddba"));
            m.Band(cap-Up*.049f,.052f,cap,.236f,new("ffe9c9"),8);
            m.Band(cap,.236f,cap+Up*.113f,.149f,new("c9311d"),8);
            m.Band(cap+Up*.113f,.149f,cap+Up*.17f,0,new("fd6230"),8);
            for(int i=0;i<6;i++){
                var dot=cap+Up*.136f+Radial(i*Tau/6,.093f);
                m.Band(dot-Up*.009f,.034f,dot+Up*.018f,0,new("ffefd6"),4);
            }
            return m;
        }
        public static Motif Maple(Drift drift,bool gold=false){
            var m=new Motif(drift);
            // Smaller lobes at the stalk and a folded central vein.
            Vector3 root=new(0,0,.033f);
            for(int i=-2;i<=2;i++){
                float a=-PI*.5f+i*.91f;
                var tip=root+Radial(a,.186f-.037f*Abs(i))+Up*.022f;
                Color tint=gold?new(i%2==0?"ebc236":"bea53a"):new(i%2==0?"ff9230":"e6571d");
                m.Face(root,root+Radial(a+.56f,.071f),tip,tint);
                m.Face(root,tip,root+Radial(a-.56f,.071f),tint.Lightened(.16f));
            }
            m.Face(root-Vector3.Right*.013f,root+Vector3.Back*.1f,root+Vector3.Right*.013f,new("b44c1f"));
            return m;
        }
        public static Motif Frost(bool shore){
            var m=new Motif(shore?Drift.Crystal:Drift.Rooted);
            for(int i=0;i<7;i++){
                float a=i*2.4f, h=(.46f+.135f*(i%4))*(shore?1.12f:.83f);
                var foot=Radial(a,.117f);
                var shoulder=Radial(a,.37f-.055f*(i%4))+Up*h*.74f;
                var tip=shoulder*1.36f;
                if(shore){
                    m.Band(foot,.092f,shoulder,.072f,new("5099d1"),5);
                    m.Band(shoulder,.072f,tip,0,new("b7f9ff"),5);
                }else{
                    m.Band(foot,.024f,tip,0,new("78adcd"),3);
                    for(int j=0;j<4;j++)
                        m.Blade(foot.Lerp(tip,.35f+.16f*j),a+(j%2==0?1.34f:-1.34f),
                            .17f,.12f,.036f,new(j>1?"def9ff":"82bdef"));
                }
            }
            return m;
        }
        public static Motif Ice(){
            var m=new Motif(Drift.Floating);
            var crown=Up*.063f;
            for(int i=0;i<7;i++){
                Vector3 Edge(int j)=>Radial(j*Tau/7,.59f+.091f*Sin(j%7*4.2f))*new Vector3(1,1,.71f);
                var a=Edge(i);
                var b=Edge(i+1);
                var c=a*.86f+crown;
                var d=b*.86f+crown;
                m.Face(a-Up*.094f,c,b-Up*.094f,new("69aacd"));
                m.Face(b-Up*.094f,c,d,new("b4edff"));
                m.Face(c,crown+Up*.016f,d,new(i%3==0?"bce7fe":"d4f7ff"));
            }
            return m;
        }
        public void Place(Vector3 point,float size,Random rng){
            var basis=new Basis(Up,rng.NextSingle()*Tau).Scaled(Vector3.One*size);
            float phase=rng.NextSingle(),rate=rng.NextSingle();
            copies.Add((new Transform3D(basis,point),new Color((int)motion/3f,phase,rate,(13*phase+41*rate)%1)));
        }
        public void Draw(Node3D land,ShaderMaterial material,float range=0){
            if(copies.Count==0)return;
            using var data=new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
            data[(int)Mesh.ArrayType.Normal]=normals.ToArray();
            data[(int)Mesh.ArrayType.Color]=colors.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            mesh.SurfaceSetMaterial(0,material);
            var cells=new Dictionary<Vector2I,List<int>>();
            for(int i=0;i<copies.Count;i++){
                var p=copies[i].transform.Origin;
                var cell=range>0?new Vector2I((int)Floor(p.X/18),(int)Floor(p.Z/18)):Vector2I.Zero;
                if(!cells.TryGetValue(cell,out var items))cells[cell]=items=[];
                items.Add(i);
            }
            foreach(var items in cells.Values){
                var batch=new MultiMesh{Mesh=mesh,TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                    UseCustomData=true,InstanceCount=items.Count};
                for(int i=0;i<items.Count;i++){
                    var copy=copies[items[i]];
                    batch.SetInstanceTransform(i,copy.transform);
                    batch.SetInstanceCustomData(i,copy.data);
                }
                land.AddChild(new MultiMeshInstance3D{Multimesh=batch,ExtraCullMargin=motion==Drift.Falling?8f:1f,
                    VisibilityRangeEnd=range,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            }
        }
    }

    private void SetupSeason(){
        season=ShaderFor("seasons");
        var rng=new Random(731+world);
        var verge=world switch{1=>Motif.Toadstool(),2=>Motif.Frost(false),3=>Motif.Blossom(false),
            4=>Motif.Reeds(true),_=>Motif.Lupine()};
        var bank=world switch{2=>Motif.Frost(true),4=>Motif.Shell(),_=>Motif.Reeds(world==1)};
        var raft=world switch{1=>Motif.Maple(Drift.Floating),2=>Motif.Ice(),4=>Motif.Kelp(),_=>Motif.Lily(false)};
        var bloom=world is 0 or 3?Motif.Lily(true):null;
        var leaves=world switch{1=>Motif.Maple(Drift.Falling),3=>Motif.Blossom(true),_=>null};
        float Range(float low,float high)=>low+(high-low)*rng.NextSingle();
        bool Clear(Vector2 p){
            if(OnIce(p.X,p.Y)||Abs(p.X-TrailX(p.Y))<1.78f||p.LengthSquared()>Square(Boundary(Atan2(p.Y,p.X))-1))return false;
            foreach(var spot in places)
                if(Square(p.X-spot.X)+Square(p.Y-spot.Z)<4f)return false;
            for(int i=0;i<secrets.Length;i++){
                var spot=secrets[i];
                if(Square(p.X-spot.X)+Square(p.Y-spot.Z)<(i==5?25:1.44f))return false;
            }
            foreach(var passage in passages)
                if(p.DistanceSquaredTo(Gate(passage))<36)return false;
            foreach(var site in sites)
                if(site.Center.DistanceSquaredTo(p)<2.56f)return false;
            foreach(var o in groundGrid.Near(p.X,p.Y))
                if(Square(p.X-o.X)+Square(p.Y-o.Y)<Square(o.Z+.28f))return false;
            return true;
        }
        float Ground(Vector2 p)=>Height(p.X,p.Y);
        void Grove(Vector2 center){
            float scale=Range(.85f,1.3f);
            if(world==4)scale*=.63f;
            for(int j=0;j<4;j++){
                float radius=(world==1?.59f:.39f)*scale*Sqrt(j);
                var p=center+Vector2.FromAngle(2.4f*j+center.Y)*radius;
                float y=Ground(p);
                if(y<.29f||!Clear(p))continue;
                verge.Place(new Vector3(p.X,y-.052f,p.Y),scale*(1.15f-.15f*j),rng);
            }
            if(leaves!=null)
                for(int i=0;i<3;i++){
                    var q=center+Vector2.FromAngle(i*2.4f)*Range(.6f,2.4f);
                    leaves.Place(new Vector3(q.X,Max(.04f,Ground(q)),q.Y),Range(.64f,1.12f),rng);
                }
        }
        for(int i=0;world==0&&i<36;i++){
            float z=12.4f-i*1.84f;
            if(z< -32)z+=66;
            float side=i%2==0?-1:1;
            Grove(new Vector2(TrailX(z)+side*Range(2.1f,3.8f),z));
        }
        for(int i=0;i<76;i++)Grove(Vector2.FromAngle(i*2.4f)*Range(6,39));

        // Find the actual waterline of the rolled terrain. Leave open bays between groups.
        var floating=new List<Vector2>();
        var discovery=secrets[world switch{0 or 1=>6,3=>8,_=>7}];
        for(int i=0;i<(outerPool.HasValue?44:22);i++){
            var lakeCenter=i<22?LakeCenter:outerPool.GetValueOrDefault();
            var radii=i<22?new Vector2(14-1.6f*Basin,12+1.4f*Basin):new Vector2(13,9);
            float a=(i+Range(-.32f,.32f))*Tau/22;
            var ray=Vector2.FromAngle(a)*radii;
            var tangent=ray.Normalized().Orthogonal();
            float lo=.56f,hi=1.48f;
            for(int k=0;k<8;k++){
                float mid=(lo+hi)*.5f;
                if(Ground(lakeCenter+mid*ray)>0)hi=mid;else lo=mid;
            }
            var shore=lakeCenter+ray*hi;
            for(int j=0;j<6;j++){
                var p=shore+tangent*Range(-1.28f,1.28f)+ray*Range(-.035f,.055f);
                float y=Ground(p);
                if(y<(world==4?-.036f:-.31f)||y>.54f||!Clear(p))continue;
                bank.Place(new Vector3(p.X,y-.064f,p.Y),Range(.72f,1.21f),rng);
            }
            var cove=shore-ray*Range(.14f,.36f);
            float gap=world switch{1=>.35f,2=>1.15f,_=>.71f};
            for(int j=0;j<2;j++){
                var p=cove+Vector2.FromAngle(j*2.4f)*Sqrt(j)*gap*.84f;
                if(p.DistanceSquaredTo(Spot(1))<25||Square(p.X-discovery.X)+Square(p.Y-discovery.Z)<100)continue;
                if(Ground(p)>-.32f||!Clear(p)||floating.Exists(q=>q.DistanceSquaredTo(p)<gap*gap))continue;
                floating.Add(p);
                var model=j%3==0&&bloom!=null?bloom:raft;
                model.Place(new Vector3(p.X,.028f,p.Y),Range(.7f,1.11f),rng);
            }
        }
        for(int i=0;i<42;i++)Grove(Vector2.FromAngle(i*2.4f)*Range(43,67));
        for(int i=0;i<206;i++){
            float a=i*2.4f;
            Grove(Vector2.FromAngle(a)*Range(68,Boundary(a)-3));
        }
        for(int i=0;i<secrets.Length;i++){
            if(i==5)continue;
            var spot=secrets[i];
            for(int j=0;j<5;j++)
                Grove(new Vector2(spot.X,spot.Z)+Vector2.FromAngle(j*2.4f)*Range(2.4f,4.7f));
        }
        if(world==0)leaves=Motif.Maple(Drift.Falling,true);
        if(leaves!=null){
            // Sample all tree groups without baking another canopy or running a
            // particle emitter per tree. A stronger breeze releases more of them.
            int count=Math.Min(forest.Count,world switch{1=>480,3=>320,_=>184});
            for(int i=0;i<count;i++){
                int index=(int)((i+rng.NextSingle())*forest.Count/count);
                var p=forest[Math.Min(index,forest.Count-1)]+Vector2.FromAngle(i*2.4f)*Range(.6f,1.9f);
                leaves.Place(XZ(p,Max(.04f,Ground(p))),Range(.61f,1.06f),rng);
            }
        }
        float waterRange=outerPool.HasValue?48:0;
        verge.Draw(land,season,39);bank.Draw(land,season,waterRange);raft.Draw(land,season,waterRange);
        bloom?.Draw(land,season,waterRange);leaves?.Draw(land,season,46);
        SetupWeather();
    }
    private void SeasonStep(float dt){
        WeatherStep(dt);
        drift.SetShaderParameter(WeatherParam,new Vector4(WindDir.X*Breeze,WindDir.Y*Breeze,Rain,Snow));
        season.SetShaderParameter(SeasonClock,tick);
        season.SetShaderParameter(SeasonPaws,location);
    }
}
