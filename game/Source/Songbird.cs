using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    private enum Visit { Away, Incoming, Following, Landing, Perched, Leading, Departing, Crown, Watching }
    private Visit visit;
    private AnimalPose songbird=null!;
    private Vector3 landingSpot,legStart,departure,crownEntry,crownOffset;
    private Basis launchBasis;
    private float departureSize;
    private float visitAge,birdYaw,birdBank,birdSide,wingClock,fold,reply,chirp,still,birdSize;
    private int visits;
    private bool BirdLanded=>visit==Visit.Perched||visit==Visit.Crown&&Perch>=1;
    private bool BirdFollowing=>visit==Visit.Following;
    private int robinSite=-1;
    private readonly Vector3[] robinTrail=new Vector3[8];
    private float trailAge;
    private bool CanAskRobin=>!Underground&&!zen&&!demo&&!choosing&&!benchmark&&pin<0&&!Tracking&&
        (visit==Visit.Perched||visit==Visit.Following&&still>.35f)&&calling<=0&&Shelter<.38f&&
        nearest<0&&nearPlant==null&&speed<.9f&&lift<=0&&coil<=0&&act<=0&&rest<=0&&!Meeting&&DoorPrompt==""&&
        location.DistanceSquaredTo(Spot(2))>=25&&Height(location.X,location.Y)>.41f&&!CanGreet()&&
        NearestFieldSite()>=0;
    internal string CallHint=>CanAskRobin?"Vraag het roodborstje de weg":NearbyResident() switch{
        Resident.Doe=>"Begroet het ree",Resident.Hare=>"Roep de haas",
        Resident.Butterfly=>"Lok de vlinder",Resident.Gull=>"Roep de meeuw",
        Resident.Robin=>"Roep het roodborstje",_=>""
    };
    private readonly SphereMesh robinShape=new(){Radius=1,Height=2,RadialSegments=18,Rings=11};
    private MeshInstance3D upperBill=null!,lowerBill=null!;

    // Two pointed half-shells share a hinge so the bill opens during each chirp.
    private MeshInstance3D RobinBill(bool upper){
        var mesh=new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,new StandardMaterial3D{
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.67f,CullMode=BaseMaterial3D.CullModeEnum.Disabled
        });
        void Face(Vector3 a,Vector3 b,Vector3 c,string tint){
            var n=(b-a).Cross(c-a).Normalized();
            if(n.Y*(upper?1:-1)<0)n=-n;
            mesh.SurfaceSetNormal(n);mesh.SurfaceSetColor(new Color(tint));
            mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);mesh.SurfaceAddVertex(c);
        }
        float side=upper?1:-1;
        Vector3 crown=new(0,side*(upper?.025f:.017f),0);
        Vector3 tip=new(0,-.004f,upper?-.077f:-.071f);
        for(int s=-1;s<=1;s+=2){
            Vector3 rim=new(s*.028f,0,0),ridge=new(s*.019f,.014f*side,0);
            Face(crown,ridge,tip,upper?"594236":"bb7442");
            Face(ridge,rim,tip,upper?"322627":"694231");
            Face(rim,Vector3.Zero,tip,"24191a");
        }
        mesh.SurfaceEnd();
        var bill=new MeshInstance3D{Mesh=mesh};
        bird.AddChild(bill);return bill;
    }

    private void SetupSongbird(){
        robinSite=-1;
        bird=Group(land);bird.Visible=false;
        visit=Visit.Away;visits=0;fold=reply=chirp=still=wingClock=birdBank=birdSize=0;
        var plumage=new AnimalModel();
        string mantle=world switch{1=>"81513c",2=>"756761",3=>"786046",4=>"926a48",_=>"806048"};
        const string bib="dc5224",belly="ffe5bd",quill="523c34";
        plumage.Add(0,mantle,new(0,.012f,.026f),new(.119f,.122f,.181f),.15f);
        plumage.Add(0,belly,new(0,-.024f,-.009f),new(.117f,.116f,.162f),.06f);
        plumage.Add(0,bib,new(0,.036f,-.074f),new(.112f,.111f,.116f),.24f);
        plumage.Add(1,mantle,new(0,.004f,.007f),new(.11f,.109f,.113f));
        plumage.Add(1,"888178",new(0,-.018f,-.024f),new(.107f,.101f,.096f));
        plumage.Add(1,bib,new(0,-.013f,-.052f),new(.099f,.102f,.085f));
        upperBill=RobinBill(true);lowerBill=RobinBill(false);
        for(int i=0;i<2;i++){
            int s=2*i-1;
            // The eye joint's local +Z points out from the cheek.
            plumage.Add(3+i,"723c28",new(0,0,-.005f),new(.036f,.036f,.012f));
            plumage.Add(3+i,"ddb889",Vector3.Zero,new(.0305f,.0305f,.011f));
            plumage.Add(3+i,"170f13",new(0,0,.005f),new(.027f,.027f,.016f));
            plumage.Add(3+i,"fffdf4",new(s*.008f,.01f,.019f),Vector3.One*.0065f);
            plumage.Add(3+i,"e6d6c6",new(-s*.01f,-.009f,.019f),Vector3.One*.0037f);
            plumage.Add(5+i,mantle,new(s*.099f,0,.017f),new(.14f,.042f,.093f));
            plumage.Add(5+i,"a5754e",new(s*.108f,.012f,.035f),new(.112f,.034f,.062f));
            for(int j=0;j<3;j++)
                plumage.Add(5+i,j==2?"c69870":"987454",new(s*(.087f+j*.022f),.034f-j*.005f,.036f),
                    new(.026f,.009f,.047f),0,-s*.14f);
            // Overlapping primaries fan out beyond the wrist on the downstroke.
            for(int j=0;j<5;j++){
                float len=.131f-j*.013f;
                plumage.Add(7+i,j%2==0?quill:"694835",new(s*(len-.03f),-.004f*j,j*.029f-.024f),
                    new(len,.016f,.033f),0,-s*(.09f+.078f*j));
            }
            plumage.Add(7+i,"c99a67",new(s*.036f,.004f,.027f),new(.084f,.021f,.075f));
            plumage.Add(7+i,mantle,new(s*.028f,.011f,.027f),new(.078f,.023f,.073f));
            plumage.Add(9,quill,new(s*.022f,0,.071f),new(.034f,.014f,.097f),0,s*.105f);
            plumage.Add(9,mantle,new(s*.017f,.009f,.046f),new(.036f,.016f,.084f),0,s*.09f);
            plumage.Add(10+i,"aa633b",new(0,-.041f,.007f),new(.01f,.064f,.012f),-.17f);
            for(int j=-1;j<2;j++)plumage.Add(10+i,"774331",new(j*.012f,-.096f,-.014f),new(.007f,.007f,.042f),0,-j*.41f);
        }
        songbird=plumage.Bind(bird,robinShape);
        wildlifeCoats.Add(new(bird,Pile.Bird,songbird.Pieces,songbird.Bone));
    }
    private void ChangeVisit(Visit next){
        visit=next;visitAge=0;legStart=bird.Position;
    }
    private void CallBird(){
        // A second call elicits another song without resetting a bird that is already in frame.
        if(Shelter>.47f){
            // An answer from the canopy, without pulling the bird out into a storm.
            if(!foley.Playing)Foley("bird");
            return;
        }
        reply=.37f;
        flight=10.4f+1.1f*Sin(visits*2.39f);
        if(visit==Visit.Departing)ChangeVisit(Visit.Following);
        if(visit!=Visit.Away)return;
        float phase=++visits*2.39f+world;
        birdSide=visits%2==0?-1:1;
        float heading=zen?angle:yaw;
        Vector2 start=location+new Vector2(birdSide*(8+.85f*Cos(phase)),-4+1.3f*Sin(phase)).Rotated(-heading);
        bird.Position=XZ(start,Max(Height(start.X,start.Y)+1.4f,actor.Position.Y+3.8f+.5f*Cos(phase)));
        birdYaw=Atan2(start.X-location.X,start.Y-location.Y);
        fold=birdBank=still=birdSize=0;
        ChangeVisit(Visit.Incoming);
    }
    private void LeadToNote(int site){
        robinSite=site;
        Array.Fill(robinTrail,bird.Position);
        trailAge=0;
        FollowCairn(site);
        ChangeVisit(Visit.Leading);
        reply=.45f;
        Say("Volg het roodborstje","Het wacht als je even stopt.",3.8f);
    }

    private void LeadFlight(float dt){
        // Stay just ahead, circling while the fox pauses. Walking off in a
        // different direction or taking a detour never costs a discovery.
        var goal=Cairn(robinSite);
        float distance=location.DistanceTo(goal);
        if(zen||pin!=5||destination!=goal||distance<.8f||SiteKnown(robinSite)){
            if(distance<3.8f&&!zen&&Shelter<=.5f)reply=.12f;
            SendOff();
            return;
        }
        var forward=(goal-location)/distance;
        float phase=visitAge*1.72f;
        var mid=location+forward*Min(distance-.8f,3.8f+.38f*speed+.68f*Cos(phase));
        var side=forward.Orthogonal();
        var ahead=mid+side*(birdSide*1.12f*Sin(phase));
        // Slip around trunks. Keep the same side of each obstacle during
        // the sway so the flight doesn't cut through it on the next beat.
        foreach(var obstacle in groundGrid.Near(mid.X,mid.Y)){
            var delta=mid-new Vector2(obstacle.X,obstacle.Y);
            float radius=obstacle.Z+.53f;
            if(delta.LengthSquared()>=radius*radius)continue;
            float gap=radius-Abs(delta.Dot(forward));
            ahead+=side*(birdSide*radius-delta.Dot(side))*Ease(0,radius,gap);
        }
        float ground=Max(actor.Position.Y,Height(ahead.X,ahead.Y));
        var target=XZ(ahead,ground+1.58f+.23f*Sin(phase*1.6f));
        var p=bird.Position.MoveToward(target,Min(dt*9.4f,bird.Position.DistanceTo(target)*Damp(5,dt)));
        p.Y=Max(p.Y,Height(p.X,p.Z)+.65f);
        bird.Position=p;
        trailAge+=dt;
        if(trailAge>=.085f){
            Array.Copy(robinTrail,0,robinTrail,1,robinTrail.Length-1);
            robinTrail[0]=p;trailAge-=.085f;
        }
    }

    // Keep a few motes visible against dark foliage even after scent fades.
    private int RobinMotes(){
        if(visit!=Visit.Leading)return 0;
        for(int i=0;i<robinTrail.Length;i++){
            float age=(i+trailAge/.085f)/robinTrail.Length;
            var p=robinTrail[i]+new Vector3(.13f*Sin(tick*3+i),-.17f-.53f*age,.09f*Cos(tick*3+i));
            float size=.035f*(1-age)*Ease(0,.35f,visitAge);
            scent.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(Vector3.One*size),p));
        }
        return robinTrail.Length;
    }
    private void SendOff(){
        if(visit==Visit.Departing)return;
        bool fromHead=visit==Visit.Crown;
        launchBasis=bird.Basis.Orthonormalized();
        departureSize=fromHead?birdSize:1;
        if(fromHead)birdYaw=Atan2(launchBasis.Z.X,launchBasis.Z.Z);
        Vector2 side=new Vector2(Cos(angle),-Sin(angle))*birdSide;
        var path=(Forward(birdYaw)+Forward(angle)*.87f-side*.64f+WindDir*Breeze*.38f).Normalized();
        if(Shelter>.47f){
            float best=18*18;
            var at=new Vector2(bird.Position.X,bird.Position.Z);
            foreach(var tree in forest){
                float d=at.DistanceSquaredTo(tree);
                if(d<best&&d>3*3){path=(tree-at).Normalized();best=d;}
            }
        }
        // Leave the ears along the beak before looking for cover.
        departure=XZ((fromHead?Forward(birdYaw):path)*5.7f,2.38f);
        ChangeVisit(Visit.Departing);
    }
    private bool FindLanding(){
        for(int i=0;i<6;i++){
            float side=birdSide*(i%2==0?1:-1);
            var rel=new Vector2(side*(1.09f+.29f*(i/2)),-1.23f+.31f*(i/2));
            Vector2 point=location+rel.Rotated(-yaw);
            if(!FreeMeadow(point))continue;
            landingSpot=GroundAt(point,.182f);
            birdSide=side;
            return true;
        }
        return false;
    }
    private Transform3D Brow(){
        // Interpolate the brow between the -0.207 and -0.032 skull rings
        // in tools/valley.mjs. Tilt the foot plane down the forehead.
        var (height,length)=Featured.Id switch{
            "red"=>(.242f,.9225f),"gray"=>(.252f,.94f),
            "arctic"=>(.308f,.77f),"fennec"=>(.286f,.86f),_=>(.286f,1f)
        };
        var at=head.ToGlobal(new(0,height,-.165f*length));
        var right=head.GlobalBasis.X.Normalized();
        var back=head.GlobalBasis*new Vector3(0,.3029f*height/.286f,length);
        var up=back.Cross(right).Normalized();
        return new(new Basis(right,up,right.Cross(up)),at);
    }
    private Basis CrownVisit(float dt,out Vector3 velocity){
        float open=1-Perch;
        var perch=Brow();
        var arc=RouteFor(true);
        var offset=new Basis(Vector3.Up,angle-.47f)*arc.Offset(open,SceneTime>=28,true);
        var at=perch.Origin+perch.Basis.Y*(.18f*.84f*Featured.Size);
        bool first=visit!=Visit.Crown;
        if(first){
            birdSide=arc.Side;
            crownEntry=visit==Visit.Away?Vector3.Zero:bird.Position-at-offset;
            if(visit==Visit.Away){
                birdYaw=angle-.47f+arc.Side*.86f;
                fold=Ease(.90f,.996f,Perch);birdBank=0;
                birdSize=.84f*Featured.Size*Ease(0,.12f,Perch);
            }
            ChangeVisit(Visit.Crown);
            reply=.51f;
        }
        if(SceneTime<23.1f)offset+=crownEntry*Ease(.42f,1,open);
        velocity=first||dt<=0?Vector3.Zero:(offset-crownOffset)/dt;
        crownOffset=offset;
        bird.Position=at+offset;
        return perch.Basis;
    }
    private void UpdateSongbird(float dt){
        bool crown=Perch>0&&!VisitorStartled;
        if(!crown&&visit is Visit.Away or Visit.Watching&&HasResident(Resident.Robin)){
            var home=ResidentHome(Resident.Robin);
            if(!zen&&!demo&&Shelter<.38f&&home.DistanceSquaredTo(location)<24*24){
                if(visit==Visit.Away){ChangeVisit(Visit.Watching);fold=1;birdSide=1;}
                flight=5;
                bird.Position=GroundAt(home,.22f+.094f*Max(0,Sin(visitAge*2.7f)));
            }else if(visit==Visit.Watching)SendOff();
        }
        if(visit==Visit.Away&&!crown)return;
        var before=bird.Position;
        visitAge+=dt;
        flight=Max(0,flight-dt);
        chirp=Max(0,chirp-dt);
        if(reply>0){
            reply=Max(0,reply-dt);
            if(reply==0){
                chirp=.41f;
                if(!foley.Playing)Foley("bird");
            }
        }
        float fade=1;
        Vector3 velocity=Vector3.Zero;
        var resting=Basis.Identity;
        if(crown){
            resting=CrownVisit(dt,out velocity);
            fade=Ease(0,.12f,Perch);
        }else{
            if(visit==Visit.Crown&&zen&&SceneTime>=32){visit=Visit.Away;bird.Visible=false;return;}
            if(visit==Visit.Crown||flight<=0&&visit!=Visit.Leading||Shelter>.5f)SendOff();
            bool canLand=speed<.24f&&!zen&&act<=0&&lift<=0&&swim<.1f;
            still=canLand?still+dt:0;
            if(!canLand&&visit is Visit.Perched or Visit.Landing)ChangeVisit(Visit.Following);
            switch(visit){
                case Visit.Leading:LeadFlight(dt);break;
                case Visit.Incoming:
                case Visit.Following:
                    float direction=speed>.3f||zen?angle:yaw;
                    var offset=new Vector2(birdSide*(1.46f+.42f*Sin(tick*1.74f)),
                        -1.61f-.64f*Sin(tick*1.33f)-.31f*speed);
                    var track=location+offset.Rotated(-direction)+WindDir*Breeze*.36f;
                    float air=Max(Height(track.X,track.Y)+.57f,actor.Position.Y+1.51f+.19f*Sin(tick*3.18f));
                    var target=XZ(track,air);
                    float gap=target.DistanceTo(before);
                    bird.Position=before.MoveToward(target,Min(dt*7.9f,gap*Damp(4.5f,dt)));
                    if(visit==Visit.Incoming){
                        fade=Ease(0,.44f,visitAge);
                        if(visitAge>1.3f&&gap<1.53f)ChangeVisit(Visit.Following);
                    }else if(still>1.73f&&flight>2.31f){
                        if(FindLanding())ChangeVisit(Visit.Landing);
                        else still=1.09f;
                    }
                    break;
                case Visit.Landing:
                    float down=Ease(0,1.05f,visitAge);
                    bird.Position=legStart.Lerp(landingSpot,down)+Vector3.Up*(.18f*Sin(down*PI));
                    if(down>=1){ChangeVisit(Visit.Perched);reply=.42f;}
                    break;
                case Visit.Perched:
                    float hop=Ramp(visitAge,1.12f,1.27f,1.27f,1.42f);
                    bird.Position=landingSpot+Vector3.Up*(hop*.101f);
                    if(flight<1.24f)SendOff();
                    break;
                case Visit.Departing:
                    float t=visitAge;
                    bird.Position=legStart+departure*(t-.26f*(1-Exp(-t*3.84f)))+Vector3.Up*(1-Exp(-3*t));
                    fade=1-Ease(2,3.2f,t);
                    if(fade<=0){bird.Visible=false;visit=Visit.Away;return;}
                    break;
            }
        }
        if(dt<=0)return;
        if(!crown)velocity=(bird.Position-before)/dt;
        float last=birdYaw;
        if(visit is Visit.Perched or Visit.Watching){
            float goal=Atan2(bird.Position.X-location.X,bird.Position.Z-location.Y);
            birdYaw=Mathf.LerpAngle(birdYaw,goal,Damp(8.7f,dt));
        }else birdYaw=FlightYaw(last,velocity,dt);
        float turn=Mathf.AngleDifference(last,birdYaw);
        birdBank=Smooth(birdBank,Math.Clamp(turn,-.51f,.51f),Damp(5,dt));
        float close=crown?Ease(.91f,.996f,Perch):visit==Visit.Landing?Ease(.79f,1.06f,visitAge):BirdLanded||visit==Visit.Watching?1:0;
        fold=crown?close:Smooth(fold,close,Damp(close>fold?15:19,dt));
        wingClock+=dt*(26.7f+2.67f*Sin(tick*3.21f)+3.6f*Rain);
        var scale=crown?.84f*Featured.Size:visit==Visit.Departing?departureSize:1;
        birdSize=Mathf.MoveToward(birdSize,scale*fade,dt*2.85f);
        bird.Visible=birdSize>.002f;
        var basis=new Basis(Vector3.Up,birdYaw);
        if(crown)basis=basis.Slerp(resting,Ease(.926f,.997f,Perch));
        if(visit==Visit.Departing)basis=launchBasis.Slerp(basis,Ease(0,.18f,visitAge));
        bird.Transform=new(basis*Basis.FromScale(Vector3.One*Max(.002f,birdSize)),bird.Position);
        PoseSongbird(velocity.Y);
    }
    private void PoseSongbird(float climb){
        var bones=songbird.Bone;
        float t=tick,fly=1-fold;
        bool crown=visit==Visit.Crown;
        float phase=crown?RouteFor(true).Phase:0;
        float tContact=crown?SceneTime:0;
        float catchStep=Ramp(tContact,23.01f,23.17f,23.19f,23.48f);
        float push=Ramp(tContact,27.61f,27.89f,27.95f,28.16f);
        float spring=catchStep+push;
        float flare=crown?Ease(.81f,.935f,Perch):visit==Visit.Departing?1-Ease(.04f,.25f,visitAge):0;
        float beat=Sin(wingClock+phase);
        float glide=visit is Visit.Following or Visit.Leading?.56f*Ease(.31f,.8f,Sin(t*2.1f)):0;
        float pitch=Math.Clamp(climb*.12f,-.36f,.42f)*fly+.12f*fold+
            .31f*flare*fly-.11f*spring;
        float peck=visit==Visit.Perched?Ramp(visitAge,2,2.23f,2.29f,2.55f):0;
        float song=Sin(PI*chirp/.41f);
        float twitch=Sin(t*3.07f);
        bones[0]=Pivot(new(0,.004f*Sin(t*6)-.025f*fly*beat-.023f*spring,0),pitch-.24f*peck,0,birdBank*fly);
        float glance=crown?birdSide*(-.24f+.27f*Sin(t*2.35f+phase)):.47f*twitch;
        bones[1]=bones[0]*Pivot(new(0,.118f-.03f*peck,-.105f),
            .055f*Sin(t*4.79f)-.7f*peck+.21f*song-.46f*pitch,fold*glance,.16f*fold*Sin(t*2.33f));
        upperBill.Transform=bones[1]*Pivot(new(0,-.009f,-.099f));
        bones[2]=upperBill.Transform*Pivot(Vector3.Zero,-song*(.24f+.21f*Sin(t*46)));
        lowerBill.Transform=bones[2];
        bones[9]=bones[0]*Pivot(new(0,.016f,.149f),-.11f-.22f*fold+.076f*Sin(t*6)-.22f*spring,.097f*Sin(t*2)*fold);
        for(int i=0;i<2;i++){
            int s=2*i-1;
            bones[3+i]=bones[1]*Pivot(new(s*.087f,.015f,-.069f),0,s*2.22f)*new Transform3D(
                Basis.FromScale(new(1,1-.93f*Blink(t+.83f),1)),Vector3.Zero);
            float flap=Smooth((.19f+beat*.92f)*(1-glide),1.04f+.13f*beat,flare);
            bones[5+i]=bones[0]*Pivot(new(s*.109f,.039f,-.043f),-.1f,-s*(.07f+fold*1.47f),s*Smooth(flap,-.23f,fold))
                *new Transform3D(Basis.FromScale(new(1-.32f*fold,1,1-.28f*fold)),Vector3.Zero);
            bones[7+i]=bones[5+i]*Pivot(new(s*.168f,0,0),0,-s*.13f,s*(.42f*Sin(wingClock+phase-.91f)-.17f)*fly);
            float extend=crown?Ease(.81f,.957f,Perch):fold;
            bones[10+i]=Pivot(new(s*.044f,-.082f,.011f),-1.09f*(1-extend));
        }
        songbird.Apply();
    }
}
