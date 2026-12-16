using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal string SkyLabel=>Underground?CaveTitle:Rain>.72f&&Snow>.5f?"Dichte sneeuw":
        Rain>.44f?(Snow>.5f?"Sneeuwval":"Regenbui"):
        Rain>.055f?(Snow>.5f?"Lichte sneeuw":"Motregen"):
        Nightfall>.76f?(world==2?hour:"Maanlicht"):Nightfall>.22f?"Schemering":world==2||forecast==4?"Daglicht":hour;
    private float wetFur;
    private ShaderMaterial rays=null!,streamer=null!,pillar=null!;
    private MultiMeshInstance3D beams=null!;
    private ImmediateMesh pathLight=null!;
    private MeshInstance3D guide=null!;
    private int lastDetail=-1;
    private int atlasDetail=-1;
    // Apple Silicon also reports integrated graphics. Keep the Metal path independent.
    private readonly bool sharedWindowsGpu=OperatingSystem.IsWindows()&&
        RenderingServer.GetVideoAdapterType()==RenderingDevice.DeviceType.IntegratedGpu;
    private ShaderMaterial GlowShader(string id)=>new(){
        Shader=CachedShader(id)
    };
    private void SetupRays(){
        lastDetail=-1;wetFur=0;
        rays=GlowShader("shafts");
        // Vertical light curtains follow the dominant light and fade into actual depth.
        var sheet=new ImmediateMesh();
        sheet.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip,rays);
        for(int i=0;i<4;i++){
            sheet.SurfaceSetUV(new(i%2,i/2));sheet.SurfaceAddVertex(new(i%2,i/2,0));
        }
        sheet.SurfaceEnd();
        var strips=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=sheet,InstanceCount=16,
            CustomAabb=new Aabb(new(-34,-8,-34),new(68,45,68))};
        for(int i=0;i<16;i++){
            var p=Vector2.FromAngle(i*2.39f)*(2.2f+i%7*1.69f);
            strips.SetInstanceTransform(i,new(Basis.Identity,XZ(p,-2.61f)));
        }
        beams=new MultiMeshInstance3D{Multimesh=strips,Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        land.AddChild(beams);
        streamer=GlowShader("guide");pillar=(ShaderMaterial)streamer.Duplicate();
        pillar.SetShaderParameter("column",true);
        streamer.SetShaderParameter("tint",new Color("ffae46"));pillar.SetShaderParameter("tint",new Color("ffe6a1"));
        pathLight=new ImmediateMesh();
        guide=new MeshInstance3D{Mesh=pathLight,Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        land.AddChild(guide);
    }
    private void WorldDetail(float dt){
        int level=DetailLevel;
        if(level!=lastDetail){
            bool rich=level==2&&!sharedWindowsGpu;
            if(atlasDetail!=level){
                RenderingServer.DirectionalShadowAtlasSetSize(level switch{0=>1024,1=>2048,_=>sharedWindowsGpu?2048:4096},true);
                RenderingServer.DirectionalSoftShadowFilterSetQuality(rich?RenderingServer.ShadowQuality.SoftHigh:RenderingServer.ShadowQuality.SoftVeryLow);
                atlasDetail=level;
            }
            float detailVal=rich?2f:Min(1,level);
            foreach(var mat in materials.Values)mat.SetShaderParameter(DetailParam,detailVal);
            fireTailMat?.SetShaderParameter(DetailParam,detailVal);
            glow.OmniRange=rich?3.4f:2.3f;
            glow.LightVolumetricFogEnergy=rich?2.2f:1f;
            glow.ShadowEnabled=rich;
            keyLight.DirectionalShadowMode=level==0?DirectionalLight3D.ShadowMode.Orthogonal:
                rich?DirectionalLight3D.ShadowMode.Parallel4Splits:DirectionalLight3D.ShadowMode.Parallel2Splits;
            keyLight.DirectionalShadowBlendSplits=rich;
            keyLight.LightVolumetricFogEnergy=1.8f;
            atmosphere.VolumetricFogEnabled=rich;
            keyLight.DirectionalShadowMaxDistance=level switch{0=>19,1=>30,_=>43};
            keyLight.ShadowBlur=level==0?.66f:1.28f;
            GetViewport().Msaa3D=level==0||sharedWindowsGpu&&level==1?Viewport.Msaa.Disabled:Viewport.Msaa.Msaa2X;
            atmosphere.SsaoEnabled=level>0;
            atmosphere.SsaoIntensity=level==2?2.36f:1.59f;
            atmosphere.SsilEnabled=rich;
            atmosphere.GlowEnabled=level>0;
            lights.Multimesh.VisibleInstanceCount=lights.Multimesh.InstanceCount*(level+2)/4;
            lastDetail=level;
        }
        if(!choosing&&!photo&&!settings&&!journal){
            float wetTarget=Max(Max(Rain*(.88f-.48f*Snow),swim),fallContact);
            wetFur=Smooth(wetFur,wetTarget,Damp(wetTarget>wetFur?2.8f:shake>0?1.54f:.095f,dt));
        }
        var wind=new Vector4(WindDir.X,WindDir.Y,Breeze,wetFur);
        foreach(var mat in materials.Values)mat.SetShaderParameter(WeatherParam,wind);
        if(fireTailMat!=null){
            fireTailMat.SetShaderParameter(WeatherParam,wind);
            fireTailMat.SetShaderParameter(ClockParam,tick);
        }
        matFox.SetShaderParameter(ClockParam,tick);
        if(level==2||puddleWet>.01f)matGround.SetShaderParameter(ClockParam,tick);
        CoatDetail(dt);
        beams.Visible=zen&&!choosing;
        if(beams.Visible){
            beams.Position=actor.Position;
            beams.Multimesh.VisibleInstanceCount=level==0?4:level==1?9:16;
            Color tint=new Color(world switch{1=>"ffb15e",2=>"83ffdf",3=>"ffb6cc",4=>"ffb26e",_=>"ffdd89"});
            tint=tint.Lerp(new Color("91ccff"),.65f*Nightfall).Lerp(new Color("d2e7ff"),.56f*Rain);
            rays.SetShaderParameter(TintParam,tint);
            rays.SetShaderParameter(ClockParam,tick);
            rays.SetShaderParameter(SourceParam,new Vector3(sun.X,Max(.5f,sun.Y),sun.Z).Normalized());
            rays.SetShaderParameter(IntensityParam,Ease(0,2.1f,zenAge)*(.271f+.085f*Sin(tick*.53f))*(1-.46f*Rain)*ShaftWeight);
        }
        guide.Visible=!choosing&&Tracking&&!zen;
        if(guide.Visible)ScentPath();
    }
    // Sample the same path for the ribbon, pillars and walking test.
    private Vector2 ScentPoint(Vector2 end,Vector2 side,float f){
        var v=location.Lerp(end,f)+side*(.42f*Sin(f*15+tick*.81f)*Sin(PI*f));
        if(!Underground)return v;
        v.X+=TunnelX(v.Y)-Smooth(TunnelX(location.Y),TunnelX(end.Y),f);
        return Confine(v,1.3f);
    }
    private void ScentPath(){
        var end=Waypoint;
        var side=(end-location).Normalized().Orthogonal();
        float strength=Ease(0,.64f,sniff)*Ease(0,.41f,8-sniff);
        streamer.SetShaderParameter(ClockParam,tick);streamer.SetShaderParameter(AmountParam,strength);
        streamer.SetShaderParameter(DarknessParam,Nightfall);
        pillar.SetShaderParameter(AmountParam,strength);
        Vector3 PathAt(float f){
            var v=ScentPoint(end,side,f);
            return XZ(v,Max(0,Height(v.X,v.Y))+.51f+.114f*Sin(19*f-tick*1.2f));
        }
        pathLight.ClearSurfaces();
        pathLight.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip,streamer);
        for(int j=0;j<=96;j++){
            float f=j/96f;
            var center=PathAt(f);var width=XZ(side*(.49f+.127f*Sin(f*40-tick*2.6f)));
            pathLight.SurfaceSetUV(new(0,f));pathLight.SurfaceAddVertex(center-width);
            pathLight.SurfaceSetUV(new(1,f));pathLight.SurfaceAddVertex(center+width);
        }
        pathLight.SurfaceEnd();
        int count=Math.Clamp((int)(location.DistanceTo(end)/4),1,19);
        var axis=cam.GlobalBasis.X;
        pathLight.SurfaceBegin(Mesh.PrimitiveType.Triangles,pillar);
        ReadOnlySpan<int> corners=[0,1,2,2,1,3];
        for(int j=1;j<=count;j++){
            var p=PathAt((float)j/count)-Vector3.Up*.24f;
            foreach(int corner in corners){
                int u=corner%2,v=corner/2;
                pathLight.SurfaceSetUV(new(u,v));
                pathLight.SurfaceAddVertex(p+axis*((u-.5f)*(j==count?1.28f:.61f))+Vector3.Up*v*(j==count?5.7f:1.8f));
            }
        }
        pathLight.SurfaceEnd();
    }
}
