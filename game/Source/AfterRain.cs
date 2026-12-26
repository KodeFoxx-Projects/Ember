using Godot;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One reservoir per island. A shower leaves damp soil longer than standing
    // water. Snow packs down gradually and some of it melts into the soil.
    private readonly Vector3[] residue=new Vector3[RegionCount];
    private float puddleWet,powderDepth;
    private static readonly StringName SoilParam=new("soil_state"),SplashParam=new("paw_splash");
    private void ReadSoil(){
        var saved=demo||benchmark||capturing?Vector3.Zero:residue[world];
        puddleWet=saved.X;powderDepth=saved.Y;
        Absorb(0,0,0,Max(0,worldTime-saved.Z));
        matGround.SetShaderParameter(SplashParam,new Vector3(0,0,-10));
    }
    private void Absorb(float rain,float snow,float drying,float dt){
        float old=powderDepth;
        float melt=(world==2?.0038f:.012f)+.024f*rain;
        powderDepth=Clamp01(old+dt*(snow*.069f-melt*(1-snow)));
        float loss=(.006f+.008f*drying)*(world==4?1.42f:world==1?.76f:1);
        puddleWet=Clamp01(puddleWet+dt*(.072f*rain-loss*(1-rain)-snow*.018f)+Max(0,old-powderDepth)*.31f);
        static float Clamp01(float value)=>Mathf.Clamp(value,0,1);
    }
    private void SoilStep(float dt){
        float rain=Rain*(1-Snow);
        Absorb(rain,Rain*Snow,.67f*(1-Nightfall)+.33f*Breeze,dt);
        if(!demo&&!benchmark&&!capturing&&!choosing)residue[world]=new(puddleWet,powderDepth,worldTime);
        matGround.SetShaderParameter(SoilParam,new Vector4(puddleWet,powderDepth,rain,world==2?1:0));
    }
    private bool FrozenAt(Vector2 p)=>OnIce(p.X,p.Y);
    private bool InPuddle(Vector2 p){
        if(puddleWet<.105f||Underground||FrozenAt(p))return false;
        float h=Height(p.X,p.Y);
        if(h<.04f)return false;
        // Match the projected hollows and their retreating edges in land.gdshader.
        float x=p.X,z=p.Y;
        float basin=.48f+.19f*Sin(1.71f*x+.86f*Sin(2.42f*z))+.21f*Cos(2.33f*z+.91f*Sin(.79f*x))+.12f*Sin(x*3.2f-z*2.9f);
        if(basin+.44f*puddleWet<1.035f)return false;
        var normal=new Vector3(Height(x-.15f,z)-Height(x+.15f,z),.3f,Height(x,z-.15f)-Height(x,z+.15f)).Normalized();
        return normal.Y>.964f;
    }
    private void CheckSoil(){
        float wet=puddleWet,powder=powderDepth;
        puddleWet=powderDepth=0;
        Absorb(.92f,0,.4f,18);
        int Cells(){
            int n=0;
            for(int i=-12;i<=12;i++)for(int j=0;j<=18;j++)if(InPuddle(new(i*.43f,9+j*.42f)))n++;
            return n;
        }
        int full=Cells();
        Absorb(0,0,1,25);
        int shrinking=Cells();
        RequireProfile(full>shrinking&&shrinking>0,"drying puddles "+world);
        Absorb(0,0,1,140);
        RequireProfile(Cells()==0&&puddleWet==0,"dry soil");
        Absorb(0,.94f,0,19);Absorb(0,0,1,12);
        RequireProfile(powderDepth>.78f&&powderDepth<1,"fresh snow");
        if(world==2){
            RequireProfile(FrozenAt(new(70,-54))&&Abs(Height(70,-54)-.46f)<.01f,"frozen lake");
            CheckCoatWeather();
        }
        GD.Print($"Ember test: {world}, wet ground {full} to {shrinking} to 0 samples, snow settles OK.");
        puddleWet=wet;powderDepth=powder;
    }
}
