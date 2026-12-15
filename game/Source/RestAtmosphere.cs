using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One clock belongs to the camera. The other belongs to the world and
    // continues across shots so a visit need not start or end on a camera cue.
    private enum Interlude { Quiet, Gust, Fireflies, Rustle, Glimmer, Dream }
    private enum TravelStyle { Still, Arc, Approach, Retreat, Ascend }
    private TravelStyle travelStyle,previousStyle;
    private Interlude interlude,pastInterlude;
    private float due,elapsedVisit,visitLength,phaseSeed,driftSide,notice,spotlight,listenAt;
    private float holdAt,framing,delay,entryPan;
    private bool arranged,heard;
    private Vector3 attention;
    private MultiMesh? petals,glints;
    private float Between(float lo,float hi)=>lo+(hi-lo)*restRandom.NextSingle();

    private void ResetInterludes(){
        if(petals!=null)petals.VisibleInstanceCount=0;
        if(glints!=null)glints.VisibleInstanceCount=0;
        notice=spotlight=listenAt=0;
        interlude=Interlude.Quiet;
        due=Between(5.8f,16.3f);
        attention=actor.Position;
    }

    private void ChoosePath(){
        // Avoid repeating a move even when the subject is different.
        int next=restRandom.Next(4);
        if(next>=(int)previousStyle)next++;
        travelStyle=arranged?TravelStyle.Arc:(TravelStyle)next;
        if(!arranged)previousStyle=travelStyle;
        holdAt=arranged?.5f:Between(.39f,.68f);
        framing=arranged?0:Between(-1,1);
        delay=arranged?0:Between(.3f,1.35f);
        entryPan=0;
    }

    private void Glide(float f,float size,ref Vector3 aim,ref Vector3 focus,ref float span,
        ref float rise,ref float fov,ref float swing,ref float blur){
        float arc=Ease(.08f,.96f,f);
        float glide=Ease(.04f,holdAt,f);
        bool wide=take.Kind is Moment.Above or Moment.ValleyView or Moment.Twilight;
        bool portrait=take.Kind is Moment.Robin or Moment.Moth or Moment.Snowflake or Moment.Wash or Moment.Chin;
        float freedom=wide?.33f:portrait?.47f:1;
        switch(travelStyle){
            case TravelStyle.Still:
                swing*=.16f;span*=1.08f;
                fov-=2.7f*glide;
                break;
            case TravelStyle.Approach:
                span*=1+(.63f-.71f*arc)*freedom;
                rise+=(1-glide)*1.46f*freedom;
                swing*=.53f;
                break;
            case TravelStyle.Retreat:
                span*=1+Ease(holdAt-.19f,1,f)*1.37f*freedom;
                rise+=arc*arc*2.35f*freedom;
                blur*=1-.63f*arc;
                break;
            case TravelStyle.Ascend:
                float crane=Ramp(f,.1f,holdAt,.86f,1);
                span*=1+.34f*crane*freedom;
                rise+=crane*(wide?3.7f:2.86f)*freedom;
                swing*=1.21f;blur*=1-.62f*crane;
                break;
        }
        // A little space on one side of the frame gives a passing leaf room to enter.
        var right=XZ(Forward(angle).Orthogonal());
        aim+=right*(size*framing*freedom*(.12f+.17f*arc));
        if(notice>0&&!wide&&!portrait){
            aim=aim.Lerp(attention,.16f*notice);
            focus=focus.Lerp(attention,notice*.55f);
        }
    }

    private MultiMesh Leaves(){
        // A folded blade with a light underside, instanced for one gust.
        var mesh=new ImmediateMesh();
        var material=new StandardMaterial3D{CullMode=BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true};
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,material);
        var tint=new Color(world switch{1=>"f19037",3=>"ffafca",4=>"f7dc91",_=>"bad46a"});
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var a=new Vector3(-1,0,0);
            var b=new Vector3(.04f,.22f,.51f*side);
            var c=new Vector3(1,.17f,0);
            mesh.SurfaceSetNormal((b-a).Cross(c-a).Normalized()*side);
            mesh.SurfaceSetColor(i==0?tint:tint.Lightened(.31f));
            mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);mesh.SurfaceAddVertex(c);
        }
        mesh.SurfaceEnd();
        var batch=new MultiMesh{Mesh=mesh,TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=8};
        land.AddChild(new MultiMeshInstance3D{Multimesh=batch,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        return batch;
    }

    private void StartInterlude(Interlude kind){
        interlude=kind;pastInterlude=kind;
        phaseSeed=Between(0,Tau);
        elapsedVisit=0;heard=false;
        driftSide=restRandom.Next(2)==0?-1:1;
        visitLength=kind switch{
            Interlude.Fireflies=>Between(9,15),
            Interlude.Gust=>Between(6,10),
            Interlude.Glimmer=>Between(6,13),
            _=>Between(4.3f,7.6f)
        };
        if(kind==Interlude.Gust)petals??=Leaves();
        if(kind is Interlude.Fireflies or Interlude.Glimmer)
            glints??=Sparks(15,new Color(world==2?"c5f8ff":kind==Interlude.Glimmer?"fff8e6":"ffde7a"));
    }

    private void RestWorld(float dt){
        if(interlude==Interlude.Quiet){
            if(arranged)return;
            due-=dt*(1+.87f*ForestSound);
            if(due>0)return;
            // Keep close-ups quiet while a visitor is landing or a paw is being licked.
            if(Approach>.12f||Perch>.12f||Wash>.16f||FlakeContact>0){
                due=Between(2.4f,5.6f);return;
            }
            float chance=restRandom.NextSingle();
            var next=Doze>.6f?Interlude.Dream:
                Rain>.35f||Snow>.46f?chance<.63f?Interlude.Glimmer:Interlude.Rustle:
                chance<.63f*ForestSound?Interlude.Rustle:
                Nightfall>.42f&&chance<.77f?Interlude.Fireflies:
                Breeze>.17f&&chance<(world is 1 or 3?.74f:.4f)?Interlude.Gust:
                chance>.72f?Interlude.Glimmer:Interlude.Rustle;
            if(next==pastInterlude){
                if(next==Interlude.Dream){due=Between(7,15);return;}
                next=next==Interlude.Rustle?Interlude.Glimmer:Interlude.Rustle;
            }
            StartInterlude(next);
        }
        elapsedVisit+=dt;
        float t=Math.Clamp(elapsedVisit/visitLength,0,1);
        float pulse=Ramp(t,.04f,.34f,.65f,.97f);
        float busy=Max(Max(Approach,Perch),Max(Wash,FlakeContact));
        notice=pulse*(1-busy)*(1-Doze)*(1-alertTime);
        spotlight=0;
        float lateral=driftSide*(2.08f-4.16f*t);
        float phase=phaseSeed+elapsedVisit;
        attention=VisitorPosition(lateral,1.39f+.32f*Sin(phase),-1.11f);
        if(interlude==Interlude.Gust&&petals!=null){
            int count=world is 1 or 3?4+2*DetailLevel:2+DetailLevel;
            petals.VisibleInstanceCount=count;
            float amplitude=1-Ease(.3f,.89f,Rain);
            for(int i=0;i<count;i++){
                float lag=i/(float)count;
                float age=Math.Clamp((t-.21f*lag)/.79f,0,1);
                float spin=phase*1.83f+i*2.4f;
                float cross=driftSide*(2.73f-5.46f*age)+.27f*Cos(spin);
                var p=VisitorPosition(cross,2.38f-2.27f*age+.23f*Sin(spin),-.98f-.46f*Sin(spin*.76f)+.67f*lag);
                p.Y=Max(p.Y,Height(p.X,p.Z)+.067f);
                if(i==0)attention=p;
                float r=(.092f+.036f*lag)*Ramp(age,0,.135f,.82f,1)*amplitude;
                var basis=Basis.FromEuler(new(spin,spin*.48f,.65f*Sin(spin))).Scaled(Vector3.One*Max(.0001f,r));
                petals.SetInstanceTransform(i,new(basis,p));
            }
            if(!heard&&t>.16f&&!foley.Playing){heard=true;Foley("leaves");}
        }else if(interlude is Interlude.Fireflies or Interlude.Glimmer&&glints!=null){
            bool fireflies=interlude==Interlude.Fireflies;
            int count=5+DetailLevel*5;
            glints.VisibleInstanceCount=count;
            spotlight=pulse*(fireflies?.43f:.82f);
            for(int i=0;i<count;i++){
                float spin=phase*(fireflies?.87f:.47f)+2.4f*i;
                float distance=.69f+.16f*i;
                var at=VisitorPosition(Cos(spin)*distance,1.26f+Sin(spin*1.51f)*.48f+1.47f*(t-.5f),-.78f+Sin(spin)*distance);
                float scale=Ramp(t,0,.22f,.76f,1)*(.005f+.016f*Pow(.5f+.5f*Cos(spin*3.6f),2));
                glints.SetInstanceTransform(i,new(Basis.FromScale(Vector3.One*Max(.0001f,scale)),at));
                if(i==0)attention=at;
            }
        }else if(interlude==Interlude.Rustle){
            attention=VisitorPosition(driftSide*1.93f,1.73f,-1.03f);
            if(!heard&&t>.095f&&!foley.Playing){heard=true;Foley(Rain>.28f||Shelter>.25f||Nightfall>.62f?"leaves":"bird");}
        }else if(interlude==Interlude.Dream){
            listenAt=Sin(elapsedVisit*17)*Ramp(t,.21f,.33f,.54f,.64f);
        }
        if(t>=1){
            ResetInterludes();
            due=Between(7.5f,22.5f);
        }
    }
}
