using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // One batch of moving geometry and one of solid relief per cave. The
    // animated mesh follows the local clock, including pauses in photo mode.
    private ShaderMaterial? wonderMaterial;
    private void BuildWonders(Node3D root){
        using var relief=new Stonework();
        using var light=new Stonework();
        var rng=new Random(caveSeed^7265);
        float R(float a,float b)=>Smooth(a,b,rng.NextSingle());
        int detail=DetailLevel;
        Vector3 Floor(float z,float u){
            float x=TunnelX(z)+TunnelRadius(z)*u;
            return new(x,CavernFloor(x,z),z);
        }
        void Arc(Vector3 start,Vector3 control,Vector3 finish,float width,Color bark){
            var p=start;
            for(int j=1;j<=16;j++){
                float t=j/16f;
                var q=start.Lerp(control,t).Lerp(control.Lerp(finish,t),t);
                float r=width*(.9f+.17f*Sin(t*12));
                relief.Pillar(p,q,r,r*.94f,bark,9);
                p=q;
            }
        }
        switch(world){
            case 0:
                // Ochre dens. Laminae follow the banks, with curled beds of
                // rushes and swarms that rise from the warm clay when called.
                for(int s=-1;s<=1;s+=2){
                    for(int i=0;i<5;i++){
                        float z=14-7.5f*i+R(-2,2);
                        var p=Floor(z,.78f*s);
                        for(int j=0;j<78+detail*31;j++){
                            float a=R(0,Tau),r=R(.46f,1.08f);
                            var top=p+new Vector3(r*Cos(a),r*.31f+.05f*Sin(9*a),r*Sin(a));
                            var tip=top+new Vector3(-.57f*Sin(a),R(-.12f,.09f),.57f*Cos(a));
                            relief.Pillar(top,tip,.037f,.007f,new Color("dd963d"),4);
                        }
                        for(int j=0;j<26+detail*18;j++){
                            var ember=p+new Vector3(R(-.97f,.97f),R(.46f,2),R(-.83f,.83f));
                            light.Pillar(ember,ember+Vector3.Up*R(.025f,.071f),.022f,.005f,new Color("ffd070"),4);
                        }
                    }
                    for(int j=0;j<4;j++)for(int k=0;k<88;k++){
                        Vector3 Shelf(float z)=>Floor(z,s*(.83f+.038f*Cos(z*1.1f+j)))+Vector3.Up*(.52f+j*.52f+.18f*Sin(z*.96f));
                        float a=-22+k*.5f;
                        relief.Pillar(Shelf(a),Shelf(a+.5f),.21f,.19f,new Color(j%2==0?"d18a48":"945133"),6);
                    }
                }
                break;
            case 1:
                // Interlocking root bridges. Folded leaf pairs grow along
                // pendant stems. The wave travels from the roots to their tips.
                for(int j=0;j<7;j++){
                    int s=j%2==0?1:-1;
                    float z=14.1f-5.3f*j+R(-.84f,.84f);
                    var a=Floor(z,s*.89f);var b=Floor(z-2.1f,-s*.92f);
                    var crown=Floor(z-1,0)+Vector3.Up*R(7.7f,9);
                    for(int i=0;i<3;i++){
                        var offset=new Vector3(i*s*.41f,0,.38f*i);
                        Arc(a+offset,crown+offset*1.3f,b+offset*.5f,.39f-i*.073f,new Color("834920"));
                    }
                    for(int i=0;i<15+detail*6;i++){
                        float u=R(.21f,.79f);
                        var stem=a.Lerp(crown,u).Lerp(crown.Lerp(b,u),u);
                        float droop=Max(.2f,stem.Y-3.52f)*R(.35f,1);
                        for(int k=0;k<8;k++){
                            var tip=stem+new Vector3(.052f*Sin(k*.82f),-droop/8,.041f);
                            relief.Pillar(stem,tip,.018f,.016f,new Color("7ea364"),4);
                            var edge=Vector3.Back*.095f;
                            var leaf=tip+new Vector3(.19f*(k%2==0?1:-1),-.15f,.12f*Sin(i));
                            var mid=tip.Lerp(leaf,.5f)+Vector3.Up*.05f;
                            var c=new Color(k>5?"b9ec66":"39a975");
                            light.Face(tip,mid-edge,leaf,c,Vector3.Up);
                            light.Face(leaf,mid+edge,tip,c,Vector3.Up);
                            stem=tip;
                        }
                    }
                }
                break;
            case 2:
                // Folded aurora sheets and branching fissures in the glacier.
                for(int i=0;i<3;i++)for(int k=0;k<132;k++){
                    Vector3 Curtain(float z){
                        float u=.33f*Sin(.64f*z+branchPhase)+.28f*(i-1);
                        return new(TunnelX(z)+TunnelRadius(z)*u,4.23f+.58f*Cos(z*.86f+i),z);
                    }
                    float z=-22+k/3f;
                    var a=Curtain(z);var b=Curtain(z+1/3f);
                    var h=Vector3.Up*3.2f;
                    var c=new Color(i==0?"30fbba":i==1?"51cdff":"8c77ed");
                    light.Face(a,b,b+h,c,Vector3.Right);light.Face(a,b+h,a+h,c,Vector3.Right);
                }
                for(int i=0;i<32;i++){
                    float z=R(-20,19),u=i%2==0?-.79f:.79f;
                    var a=Floor(z,u)+Vector3.Up*.055f;
                    for(int j=0;j<10;j++){
                        u-=Sign(u)*R(.042f,.13f);z+=R(-.42f,.44f);
                        var b=Floor(z,u)+Vector3.Up*.055f;
                        light.Pillar(a,b,.024f,.012f,new Color("68ddff"),4);
                        light.Pillar(a,a.Lerp(b,.58f)+Vector3.Back*.21f,.01f,.001f,new Color("cceaff"),3);
                        a=b;
                    }
                }
                break;
            case 3:
                // Suspended clusters cut into radial petals above the path.
                for(int i=0;i<7;i++){
                    float z=i==6?-33:12.8f-5.75f*i+R(-.67f,.67f);
                    var hub=new Vector3(TunnelX(z)+(i==6?0:1.9f*Sin(i*4+branchPhase)),Roof(z)-1.21f,z);
                    relief.Pillar(hub,hub+Vector3.Up*1.85f,.24f,.49f,StoneTint);
                    for(int j=0;j<27;j++){
                        float a=j*2.39996f;
                        float length=j/26f*1.96f+.47f;
                        var tip=hub+new Vector3(length*Cos(a),-2.4f+length*.94f,length*Sin(a));
                        Color tint=new Color("ff80bb").Lerp(new Color("7f56ea"),j/27f);
                        Quartz(light,hub,tip,.14f+.12f*Sin(j*.5f)*Sin(j*.5f),tint,j);
                    }
                }
                break;
            case 4:
                // Basalt colonnade, submerged shelves and luminous fans of
                // seaweed. The wet banks light up with each crest.
                for(int s=-1;s<=1;s+=2){
                    for(int i=0;i<60;i++){
                        float z=-21+i*.72f;
                        var p=Floor(z,s*.87f)-Vector3.Up*.32f;
                        var top=p+Vector3.Up*(2.5f+1.6f*Sin(z*.73f)+R(.3f,1.6f));
                        relief.Pillar(p,top,.64f,.57f,new Color("445867"),6);
                        if(i%3==0)continue;
                        for(int j=-3;j<=3;j++){
                            var a=Floor(z,s*R(.67f,.8f));
                            float height=R(.49f,1.73f);
                            for(int k=0;k<7;k++){
                                var b=a+new Vector3(-s*.044f,height/7,j*.023f+.043f*Sin(k*.94f));
                                var edge=new Vector3(-s*.042f,0,.064f);
                                var c=new Color(j%2==0?"13ad9b":"50dfab");
                                light.Face(a-edge,a+edge,b+edge,c,Vector3.Back);
                                light.Face(a-edge,b+edge,b-edge,c,Vector3.Back);
                                a=b;
                            }
                        }
                    }
                }
                break;
        }
        relief.Build(root,false,CaveRock());
        wonderMaterial=new ShaderMaterial{Shader=CachedShader("wonders")};
        wonderMaterial.SetShaderParameter("island",world);
        light.Build(root,true,wonderMaterial);
    }
}
