using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One plan for the mesh, paws, map and scent. Preserve it across the mine
    // detour. The field guide still indexes finds by identity, never position.
    private int caveSeed,rootSeed,trialVisit,otherIsland;
    private float branchPhase;
    internal bool EchoChamber=>Underground&&world==3;
    internal int CaveDepth=>EchoChamber?42:23;
    private float Bend(float z)=>1.36f*Sin(.21f*z+branchPhase)+.58f*Cos(.39f*z-branchPhase);
    private float WidthChange(float z)=>.44f+.83f*Cos(.33f*z+branchPhase)+
        (world==3?3.6f*Ease(23,31,-z)-2.15f*Ease(7,0,Abs(z+20)):0);
    private void PlanChamber(int seed){
        caveSeed=seed;
        if(MineDoor)rootSeed=caveSeed;
        var rng=new Random(caveSeed);
        branchPhase=rng.NextSingle()*Tau;
        otherIsland=world switch{0=>3,1=>4,2=>1,3=>2,_=>0};
        exhibits[0]=new(TunnelX(21),21);
        for(int i=1;i<=4;i++){
            // Keep the first pool on the opposite bank and the gate clear.
            float z=21-9.6f*i+(Foundry?0:(rng.NextSingle()-.5f)*2.65f);
            int side=Foundry?i%2==0?1:-1:i==1||rng.Next(2)==0?-1:1;
            exhibits[i]=new(TunnelX(z)+side*(TunnelRadius(z)-2.15f),z);
        }
        if(!EchoChamber)return;
        // Every motif visits all three voices. The last note always moves.
        motif[0]=rng.Next(3);
        motif[1]=(motif[0]+1+rng.Next(2))%3;
        motif[2]=3-motif[0]-motif[1];
        motif[3]=motif[rng.Next(2)];
        float x=TunnelX(-33);
        for(int i=0;i<3;i++)bellSites[i]=new(x+(i-1)*4.65f,i==1?-35:-32);
    }

    private Vector2 FarGate=>new(TunnelX(3-CaveDepth),3-CaveDepth);
    private Vector2 Passage=>EchoChamber&&!SongComplete?new(TunnelX(-33),-33):FarGate;
    private bool AtPassage=>Underground&&(!EchoChamber||SongComplete)&&location.DistanceSquaredTo(FarGate)<11;
    private string PassageName=>MineDoor?Tr("De verlaten mijn"):EchoChamber&&!SongComplete?Tr("De klankkamer"):
        Tr("Doorgang naar")+" "+Tr(Regions[otherIsland]);
    private void CrossPassage(){
        int next=otherIsland;
        Enter(next);
        var mouth=Cairn(5);
        var dry=FindLanding(mouth,8.4f);
        SetDoorPose(dry,Atan2(mouth.X-dry.X,mouth.Y-dry.Y));
        Proximity();Save();
        Say(worldName,"Aan de andere kant van de berg.",3.5f);
    }

    private readonly Vector2[] bellSites=new Vector2[3];
    private readonly int[] motif=new int[4];
    private readonly int[] melody=new int[4];
    private int recorded,echoStep=-1;
    private float echoDelay;
    private readonly OmniLight3D?[] bellLights=new OmniLight3D?[3];
    private OmniLight3D? passageSun;
    private MeshInstance3D? passageView;
    private int played,lastBell=-1;
    private float bellFlash,hintGlow,openingLight;
    internal bool InChoir=>EchoChamber&&location.Y< -24;
    internal bool SongComplete=>played==motif.Length;
    internal Vector2 BellSite(int i)=>bellSites[i];
    internal int Played=>played;
    internal bool OwnMelody=>recorded>0;
    internal int BellNote(int i)=>recorded==0?motif[i]:i<recorded?melody[i]:-1;
    internal int HighlightedNote=>!SongComplete?played:echoStep>0?echoStep-1:-1;
    internal int NearestBell{
        get{
            if(InChoir)
                for(int i=0;i<3;i++)if(location.DistanceSquaredTo(bellSites[i])<4.4f)return i;
            return -1;
        }
    }
    private void HintBell(){
        hintGlow=5;
        int next=motif[played];
        pin=5;destination=bellSites[next];destinationName=Tr("Klanksteen")+" "+(next+1);sniff=5;
    }
    private void RingBell(int i){
        lastBell=i;bellFlash=1;
        bellVoices[i]!.Play();
    }
    // The mountain answers at its own tempo. Only paw strikes change the
    // phrase, so a call can be repeated or interrupted without overdubbing.
    private void AnswerSong(){
        echoStep=0;echoDelay=.66f;
    }
    private void StepSong(float dt){
        if(echoStep<0)return;
        if(!InChoir){echoStep=-1;return;}
        echoDelay-=dt;
        if(echoDelay>0)return;
        if(echoStep==(recorded==0?motif.Length:recorded)){echoStep=-1;return;}
        RingBell(BellNote(echoStep++));
        echoDelay+=.58f;
    }
    private bool PlayBell(){
        int i=NearestBell;
        if(i<0)return false;
        RingBell(i);
        if(SongComplete){
            echoStep=-1;
            if(recorded==melody.Length)Array.Copy(melody,1,melody,0,recorded-1);
            else recorded++;
            melody[recorded-1]=i;
            messageTimer=0;
            PulsePad(.08f,.06f,.09f);
            return true;
        }
        if(motif[played]!=i){
            HintBell();
            return true;
        }
        played++;hintGlow=0;pin=-1;sniff=0;
        PulsePad(.12f,.09f,.14f);
        if(SongComplete){
            // A normal map marker would chime over the final stone.
            pin=row=5;destination=FarGate;sniff=8;
            Say("De berg zingt terug","Blijf spelen of loop door de boog.",3.5f);
            AnswerSong();
        }
        return true;
    }
    private void StepPassage(float dt){
        if(!EchoChamber)return;
        bellFlash=Max(0,bellFlash-dt);
        StepSong(dt);
        hintGlow=Max(0,hintGlow-dt);
        for(int i=0;i<3;i++){
            float lift=SongComplete?1.4f:hintGlow>0&&i==motif[played]?2.1f+1.6f*Sin(grottoAge*4):0;
            bellLights[i]!.LightEnergy=.86f+lift+(i==lastBell?bellFlash*5:0);
        }
        if(!SongComplete||openingLight>=1)return;
        openingLight=Min(1,openingLight+dt*.74f);
        passageView!.Scale=new(1,Max(.002f,Ease(0,1,openingLight)),1);
        passageSun!.LightEnergy=.36f+openingLight*4;
    }
    private void ClearPassage(){
        passageSun=null;passageView=null;wonderMaterial=null;
        Array.Clear(bellLights);
        foreach(var player in bellVoices)player?.Stop();
        Array.Clear(bellVoices);
        Array.Clear(melody);
        recorded=0;echoStep=-1;echoDelay=0;
        played=0;lastBell=-1;bellFlash=hintGlow=openingLight=0;
    }

    private void BuildPassage(Node3D root){
        using var stone=new Stonework();
        using var facets=new Stonework();
        var foot=GroundAt(FarGate,-.09f)+Vector3.Forward*1.35f;
        Color glow=new(otherIsland switch{0=>"ffe095",1=>"ffa756",2=>"72eaff",3=>"ffabda",_=>"6afff6"});
        // An arched view of the next island, backed by an actual rock reveal.
        using var view=new SurfaceTool();
        view.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Rim(float t)=>new(1.86f*Cos(t),3.72f*Sin(t),0);
        void Vertex(Vector3 p){
            view.SetUV(new(.5f+p.X/3.72f,p.Y/3.72f));view.AddVertex(p);
        }
        for(int j=0;j<36;j++){
            var a=Rim(PI*j/36);var b=Rim(PI*(j+1)/36);
            Vertex(Vector3.Zero);Vertex(a);Vertex(b);
            var p=foot+a;var q=foot+b;
            float size=.29f+.12f*Sin(j*8+caveSeed%37);
            stone.Pillar(p,q,.32f,size,StoneTint,9);
            var axis=(a+b).Normalized();
            if(world is 2 or 3)Quartz(facets,p,p+axis*(size*2.7f)+Vector3.Back*.28f,.18f,glow,j);
            else stone.Pillar(p,p+axis*(size*2.5f)-Vector3.Back*.16f,.31f,.17f,StoneTint,j%4+5);
        }
        var mat=new ShaderMaterial{Shader=CachedShader("passage")};
        mat.SetShaderParameter("island",otherIsland);
        passageView=new MeshInstance3D{Mesh=view.Commit(),Position=foot,MaterialOverride=mat,
            Scale=EchoChamber?new(1,.002f,1):Vector3.One,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        passageSun=new OmniLight3D{LightColor=glow,OmniRange=7,LightEnergy=EchoChamber?.36f:4,
            Position=foot+new Vector3(0,1.73f,1.1f),LightVolumetricFogEnergy=1.35f};
        root.AddChild(passageView);root.AddChild(passageSun);
        if(EchoChamber){
            for(int i=0;i<3;i++){
                var p=GroundAt(bellSites[i],0);
                Color hue=new(i==0?"61eaff":i==1?"ffac49":"ff72d3");
                stone.Pillar(p-Vector3.Up*.19f,p+Vector3.Up*.43f,.87f,.62f,StoneTint,12);
                for(int k=0;k<=i;k++){
                    var a=p+new Vector3((k-i*.5f)*.38f,.34f,0);
                    var tip=a+new Vector3((k-i*.5f)*.14f,1.44f+.32f*i,.12f);
                    Quartz(facets,a,tip,i==0?.36f:.21f,hue,i*3+k);
                    Gleam(root,tip+Vector3.Up*.21f,hue,.085f);
                }
                var lamp=new OmniLight3D{Position=p+new Vector3(0,1.94f,.26f),LightColor=hue,OmniRange=6};
                root.AddChild(lamp);bellLights[i]=lamp;
            }
            for(int j=0;j<64;j++){
                float z=-24-j*.26f;
                int side=j%2==0?1:-1;
                float px=TunnelX(z)+side*(TunnelRadius(z)-1);
                var p=new Vector3(px,CavernFloor(px,z)-.1f,z);
                Quartz(facets,p,p+new Vector3(-side*.91f,2.4f+1.9f*Sin(7*j),.31f),.51f,GemTint,j);
            }
            root.AddChild(new OmniLight3D{Position=new(TunnelX(-32),5,-32),LightColor=new("cca4fa"),OmniRange=16,LightEnergy=2.1f});
        }
        stone.Build(root,false,CaveRock());
        facets.Build(root,true,caveQuartz);
    }
}

public partial class Hud
{
    private void ChoirGuide(){
        Panel(cx-288,145,576,98,Fade(Ink,.89f),22);
        Text(Game.OwnMelody?"Jouw melodie":Game.SongComplete?"De berg zingt terug":"Speel de reeks op de drie klankstenen",cx,172,20,Paper,true);
        for(int j=0;j<4;j++){
            float x=cx-206+61*j;
            int note=Game.BellNote(j);
            if(j==Game.HighlightedNote)DrawArc(new(x,207),21,0,Tau,32,Gold,2,true);
            Text(note<0?"·":(note+1).ToString(),x,215,23,!Game.SongComplete&&j<Game.Played?Dim:Gold,true);
        }
        ControlBadge("T",PadGlyph.B,Game.SongComplete?"Laat terugklinken":"Hint",cx+36,215);
        for(int i=0;i<3;i++){
            var spot=Game.BellSite(i);
            var p=new Vector3(spot.X,3.75f,spot.Y);
            if(!Game.cam.IsPositionInFrustum(p))continue;
            var at=Game.cam.UnprojectPosition(p);
            if(at.Y<272||at.Y>h-145)continue;
            DrawCircle(at,19,Fade(Ink,.9f),true,-1,true);
            Text((i+1).ToString(),at.X,at.Y+7,20,i==Game.NearestBell?Gold:Paper,true);
        }
    }
}
