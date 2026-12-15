using Godot;
using System;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    internal float energy=100,food=92;
    internal bool hungerOn=true,staminaOn=true;
    internal bool Hungry=>hungerOn&&food<32;
    internal bool Tired=>staminaOn&&energy<29;
    internal bool Exercising=>(staminaOn||hungerOn)&&(showNeeds>0||speed>3.55f||swim>.3f&&speed>.4f||lift>0);
    // Walking stays available. Even at both minima, Shift still moves slightly faster.
    private float Condition=>1-(hungerOn?.15f*(1-Ease(3,43,food)):0)
        -(staminaOn?.32f*(1-Ease(2,39,energy)):0);
    private float showNeeds,hungerDelay,fatigueDelay;
    private bool askingForFood;

    private void ReadNeeds(ConfigFile file){
        // Old journals used integers. Keep the fractional part in new saves so a
        // reload cannot move a fox from just below a warning threshold to above it.
        float Amount(string key,float fallback){
            float value=file.GetValue("settings",key,fallback).AsSingle();
            return float.IsFinite(value)?Math.Clamp(value,0,100):fallback;
        }
        energy=Amount("energy",100);food=Amount("food",92);
        hungerOn=file.GetValue("settings","hungerOn",true).AsBool();
        staminaOn=file.GetValue("settings","staminaOn",true).AsBool();
    }
    private void WriteNeeds(ConfigFile file){
        file.SetValue("settings","energy",energy);file.SetValue("settings","food",food);
        file.SetValue("settings","hungerOn",hungerOn);file.SetValue("settings","staminaOn",staminaOn);
    }
    private void ToggleNeed(bool hunger){
        if(hunger){hungerOn=!hungerOn;hungerDelay=0;}
        else{staminaOn=!staminaOn;fatigueDelay=0;}
        if(askingForFood==hunger)EndPlea();
        showNeeds=5;hintTimer=5;reminder=6;
    }
    private void BeginLeap(bool pounce=false){
        if(!pounce&&(rest>0||coil>0||lift>0||vy!=0||act>0||impact>=.19f))return;
        // A story pounce must still reach the mouse. Free jumps use the condition
        // at take-off, and pay once even if the player keeps the key down.
        launch=pounce?6.1f:5.36f*Condition;
        coil=pounce?.23f:.13f;
        if(demo)return;
        if(staminaOn)energy=Max(0,energy-(pounce?.82f:1.12f));
        if(hungerOn)food=Max(0,food-(pounce?.045f:.065f));
        showNeeds=3.1f;
    }
    private void EatFruit(int type){
        if(!hungerOn||demo)return;
        food=Min(100,food+16+6*type+4*Sin(tick*3));
        showNeeds=3.8f;
        if(!Hungry)hungerDelay=0;
    }
    private void Metabolism(float dt){
        if(demo||dt<=0||!staminaOn&&!hungerOn)return;
        showNeeds=Max(0,showNeeds-dt);
        if(zen||rest>0){
            if(staminaOn)energy=Min(100,energy+dt*(zen?restRate*1.58f:18.6f));
            return;
        }

        // Derive effort from displacement after collisions, independently of the
        // Shift binding. Paddle speed is reduced by the same factor in MoveInput.
        bool airborne=coil>0||lift>0||vy!=0;
        float water=airborne?0:swim;
        float pace=Min(6.75f,speed/(1-.48f*water));
        float moving=Ease(.25f,1.05f,speed);
        float rush=.3f*Ease(3.41f,3.55f,pace)+.7f*Ease(3.45f,5.85f,pace);
        float paddle=water*moving;
        if(rush>.06f||paddle>.24f)showNeeds=2.6f;

        if(staminaOn){
            // A gentle walk lets a winded fox catch its breath. No idle refill
            // while jumping in place, shaking a tree or treading deep water.
            float recover=airborne||act>0?0:1-water;
            float gain=Smooth(2.48f,.64f,moving)*recover*(1-rush);
            energy=Math.Clamp(energy+dt*(gain-.78f*rush-.34f*paddle),0,100);
        }
        // A kilometre on foot costs four points. Only sustained running or
        // swimming makes a meal necessary. Waiting and blocked input are free.
        if(hungerOn)food=Max(0,food-dt*speed*moving*(.004f+.026f*rush+.012f*paddle));
    }
    private void EndPlea(){
        if(message is "Een knorrend buikje" or "Zware pootjes")messageTimer=0;
        if(whine<=0)return;
        // The same player can already be making a new call or bite sound.
        if(sounds.TryGetValue(Featured.Id+"-whine",out var clip)&&voice.Stream==clip)voice.Stop();
        whine=0;
    }
    private void NeedFeedback(float dt){
        if(!hungerOn||food>=38)hungerDelay=0;
        if(!staminaOn||energy>=38)fatigueDelay=0;
        bool resting=zen||rest>0;
        if(!(askingForFood?Hungry:Tired)||resting||calling>0||picking!=null)EndPlea();
        if(resting)return;
        hungerDelay=Max(0,hungerDelay-dt);
        fatigueDelay=Max(0,fatigueDelay-dt);
        reminder=Max(0,reminder-dt);
        bool askFood=Hungry&&hungerDelay<=0,askRest=Tired&&fatigueDelay<=0;
        if(!askFood&&!askRest||reminder>0||act>0||calling>0||messageTimer>0||Meeting||greetingTime>0)return;
        // Leave a quiet interval between the two requests. Neither request can
        // permanently hide the other when both bars are low.
        askingForFood=askFood&&(!askRest||food/32<=energy/29);
        if(askingForFood)hungerDelay=48;else fatigueDelay=48;
        reminder=9;whine=2.8f;
        Voice("whine");
        Say(askingForFood?"Een knorrend buikje":"Zware pootjes",
            askingForFood?"Zoek fruit op de kaart en eet met E.":"Ga zitten met X om uit te rusten.",4);
    }

    private void CheckNeeds(){
        static void Expect(bool ok,string context){
            if(!ok)throw new InvalidOperationException("Needs: "+context);
        }
        var stats=(hungerOn,staminaOn,food,energy);
        var motion=(speed,swim,coil,lift,vy,launch,impact,rest,act,zen,restRate,demo);
        var feedback=(messageTimer,hintTimer,whine,reminder,hungerDelay,fatigueDelay,showNeeds,askingForFood);
        try{
            demo=zen=false;
            speed=swim=coil=lift=vy=impact=rest=act=whine=0;
            using var legacy=new ConfigFile();
            legacy.SetValue("settings","food",24);legacy.SetValue("settings","energy",18);
            ReadNeeds(legacy);
            Expect(Hungry&&Tired&&food==24&&energy==18,"legacy journal");
            for(int mode=0;mode<4;mode++){
                bool eat=(mode&1)!=0,resting=(mode&2)!=0;
                hungerOn=staminaOn=true;
                if(!eat)ToggleNeed(true);
                if(!resting)ToggleNeed(false);
                food=31.75f;energy=28.75f;
                using var saved=JournalConfig();
                using var loaded=new ConfigFile();
                Expect(loaded.Parse(saved.EncodeToText())==Error.Ok,"journal text");
                hungerOn=!eat;staminaOn=!resting;food=energy=100;
                ReadNeeds(loaded);
                Expect(Hungry==eat&&Tired==resting&&food==31.75f&&energy==28.75f,"round trip "+mode);
                Expect((Condition<1)==(mode!=0),"speed "+mode);
                speed=6.75f;Metabolism(.25f);speed=0;
                Expect((food<31.75f)==eat&&(energy<28.75f)==resting,"run "+mode);
                float ration=food,breath=energy;
                BeginLeap();
                Expect((food<ration)==eat&&(energy<breath)==resting,"leap "+mode);
                ration=food;breath=energy;BeginLeap();
                Expect(food==ration&&energy==breath,"one charge per leap");
                Metabolism(.1f);coil=0;
                Expect(energy==breath,"airborne recovery");
                ration=food;EatFruit(1);
                Expect((food>ration)==eat&&energy==breath,"fruit "+mode);
                ration=food;restRate=4.5f;zen=true;Metabolism(2);zen=false;
                Expect((energy>breath)==resting&&food==ration,"stillness "+mode);
            }
            (float food,float energy) Run(int hz){
                food=92;energy=100;
                for(int i=0;i<60*hz;i++){speed=6.75f*Condition;Metabolism(1f/hz);}
                Expect(!Tired&&!Hungry&&energy>52&&food>79&&food<81,"one minute run");
                return (food,energy);
            }
            var slow=Run(25);var fast=Run(120);
            Expect(Abs(slow.food-fast.food)<.1f&&Abs(slow.energy-fast.energy)<.15f,"frame independence");
            for(int i=0;i<40*25;i++){speed=6.75f*Condition;Metabolism(.04f);}
            Expect(Tired&&!Hungry,"fatigue precedes hunger");
            for(int i=0;i<600*25;i++){speed=6.75f*Condition;Metabolism(.04f);}
            Expect(Hungry&&Condition*6.75f>3.37f,"sustained sprint");
            speed=0;food=92;Metabolism(1800);
            Expect(food==92,"no idle hunger");
            speed=3.37f;energy=8;Metabolism(1200);
            Expect(energy==100&&food>75&&!Hungry,"twenty minute walk");
            swim=1;speed=6.75f*.52f;energy=100;Metabolism(30);
            Expect(!Tired&&energy>65&&energy<67,"swim effort");
            rest=5;energy=0;Metabolism(5);
            Expect(energy>=90,"den recovery");
            rest=0;swim=speed=0;food=energy=50;
            BeginLeap(true);
            Expect(food<50&&energy<50&&launch==6.1f,"mouse pounce");
            demo=true;food=energy=50;BeginLeap(true);Metabolism(5);EatFruit(2);
            Expect(food==50&&energy==50,"demo isolation");
            GD.Print("Ember test: all four needs modes, journal, walk, sprint, swim, leap, pounce and recovery OK.");
        }finally{
            (hungerOn,staminaOn,food,energy)=stats;
            (speed,swim,coil,lift,vy,launch,impact,rest,act,zen,restRate,demo)=motion;
            (messageTimer,hintTimer,whine,reminder,hungerDelay,fatigueDelay,showNeeds,askingForFood)=feedback;
        }
    }
}
