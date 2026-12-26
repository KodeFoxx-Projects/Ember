using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // Both models face local -Z. Measure the path outwards from contact so
    // arrival and departure meet at the same spot with the same heading.
    private readonly record struct VisitorArc(int Shape,float Side,float Phase)
    {
        public Vector3 Offset(float u,bool leaving,bool robin){
            float sign=leaving?-1:1;
            float bend=Sin(PI*u);
            float sway=Sin(u*Tau+Phase+(leaving?1.7f:0));
            if(robin){
                // Brake above the ears, then drop the last few centimetres
                // almost vertically. The launch clears them before the downstroke.
                float across=(4.4f+Shape*.56f)*u*u+.5f*bend*bend*sway;
                float along=(leaving?3.7f:2.1f)*u*u+.51f*u;
                float height=(1.03f+Shape*.34f)*u+1.23f*(1-Exp(-6*u))+.34f*bend*sway;
                return new(Side*sign*across,height,sign*along);
            }
            // Cross the muzzle sideways. The lateral coordinate is monotone,
            // even on the more winding paths through the foreground.
            float drift=(1.9f+.29f*Shape)*u;
            float flutter=.12f*bend*Sin((2+Shape)*Tau*u+Phase);
            float up=(1.05f+.18f*Shape)*u+.27f*bend+flutter;
            float front=.18f*u+1.36f*u*u+bend*bend*(.45f+.4f*sway);
            return new(Side*sign*drift,up,-front);
        }
    }

    private VisitorArc robinArc,mothArc;
    private VisitorArc RouteFor(bool robin)=>!LiveRest||arranged
        ?new VisitorArc(1,1,0):robin?robinArc:mothArc;
    private void PickFlight(ref VisitorArc arc){
        int next=(arc.Shape+1+restRandom.Next(3))%4;
        arc=new(next,restRandom.Next(2)==0?-1:1,restRandom.NextSingle()*Tau);
    }
    private bool VisitorStartled=>LiveRest&&retreatAt>=0;
    private float VisitorAttention=>VisitorStartled?1-Ease(0,1.14f,cueAge-retreatAt):1;

    private static float FlightYaw(float yaw,Vector3 velocity,float dt){
        if(velocity.X*velocity.X+velocity.Z*velocity.Z<.0004f)return yaw;
        float target=Atan2(-velocity.X,-velocity.Z);
        float lag=Mathf.AngleDifference(target,yaw)*Exp(-14*dt);
        // A tight turn or a dropped frame must never leave the tail leading.
        return target+Math.Clamp(lag,-.5f,.5f);
    }
}
