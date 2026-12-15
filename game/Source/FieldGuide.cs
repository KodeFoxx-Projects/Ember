using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace kf.ember.game;

public partial class Valley
{
    // Stable keys, independent of the order of the field notes and the memory bitmask.
    private static readonly string[] Notes=[
        "red","fire","arctic","fennec","gray",
        "w0a","w0b","w0c","w0d","w0e","w1a","w1b","w1c","w1d","w1e",
        "w2a","w2b","w2c","w2d","w2e","w3a","w3b","w3c","w3d","w3e","w4a","w4b","w4c","w4d","w4e",
        "blackberry","rosehip","winterfruit","cherry","seaberry",
        "blueberry","plum","apple","pear","raspberry",
        "dogwood","cloudberry","hare","mouse","fish",
        "wash","nap","moth","robin","deer"];
    private static readonly string[] Chapters=["Vossen","Zonvallei","Koperwoud","Maanmeer","Bloesemdal","Duinbaai","Eilandfruit","In de boomgaard","Langs het pad","Van dichtbij"];
    private static readonly string[] Clues=[
        "Proef de eerste vrucht op de kaart.","Proef de eerste vrucht op de kaart.","Proef de eerste vrucht op de kaart.","Proef de eerste vrucht op de kaart.","Proef de eerste vrucht op de kaart.",
        "Zoek de blauwe bessen aan een struik.","Zoek paarse pruimen in het Koperwoud.","Schud een appel uit een boom.","Schud een peer los in het Koperwoud.","Zoek frambozen in de Zonvallei.",
        "Proef een kornoelje in het Koperwoud.","Zoek kruipbramen aan het Maanmeer.","Kijk rustig naar een haas.","Volg het derde spoor in de Zonvallei.","Kijk bij het water uit naar een vis.",
        "Wacht tot je vos een pootje wast.","Laat je vos in slaap vallen.","Laat een vlinder op je neus landen.","Wacht in rust op een roodborstje.","Begroet een ree en blijf rustig staan."];
    private static readonly Dictionary<string,string[]> Pages=LoadNotes();
    private static Dictionary<string,string[]> LoadNotes(){
        var pages=new Dictionary<string,string[]>();
        foreach(string value in FileAccess.GetFileAsString("res://Data/fieldnotes.txt").Split('\n',StringSplitOptions.RemoveEmptyEntries)){
            var row=value.TrimEnd('\r').Split('\t');
            if(row.Length!=8||!Uri.TryCreate(row[1],UriKind.Absolute,out var link)||link.Scheme!="https")throw new FormatException(row[0]);
            pages.Add(row[0],row);
        }
        foreach(string key in Notes)if(!pages.ContainsKey(key))throw new FormatException(key);
        return pages;
    }
    private readonly HashSet<string> learned=[];
    private int latest,guidePage,guideSlot;
    private float noteTime,observeDelay;
    private bool guideFromMap;
    internal bool guideOpen;
    internal bool Reading=>journal&&guideOpen;
    internal int NoteCount=>learned.Count;
    internal int Chapter=>guidePage;
    internal int Slot=>guideSlot;
    internal bool IslandPage=>guidePage is >=1 and <=5;
    internal string ChapterName(int page)=>Chapters[page];
    internal int ChapterCount=>Chapters.Length;
    internal bool Known(int page,int slot)=>learned.Contains(Notes[page*5+slot]);
    internal bool HasMeditation(int region){
        for(int i=0;i<5;i++)if(Known(region+1,i))return true;
        return false;
    }
    internal int Unlocked{get{
        int result=0;
        for(int i=0;i<RegionCount;i++)if(HasMeditation(i))result++;
        return result;
    }}
    private string[] SelectedNote=>Pages[Notes[guidePage*5+guideSlot]];
    internal string SourceName=>new Uri(SelectedNote[1]).Host.Replace("www.","");
    internal string NoteBody=>SelectedNote[5+language];
    internal string NoteName(int page,int slot)=>Pages[Notes[page*5+slot]][2+language];
    internal string NoteClue=>guidePage switch{
        0=>Tr("Kies deze vos op het startscherm."),
        <=5=>Tr("Volg de geur naar de stapel stenen met het gouden blad. Bij de eerste vondst op dit eiland leer je een nieuwe manier om te rusten."),
        _=>Tr(Clues[(guidePage-6)*5+guideSlot])};
    internal string LockedLabel(int slot)=>guidePage switch{
        0=>Tr(foxes[slot].Name),
        <=5=>Tr("Stenen")+$"  ·  0{slot+1}",
        6=>Tr(Regions[slot]),
        _=>Tr("Nog te ontdekken")+$"  ·  0{slot+1}"};
    internal string NewTitle=>Pages[Notes[latest]][2+language];
    internal bool ShowNotice=>noteTime>0&&!demo&&!zen&&!Meeting;
    private void ReadGuide(ConfigFile file){
        learned.Clear();
        foreach(var id in file.GetValue("field","known","").AsString().Split(','))
            if(Pages.ContainsKey(id))learned.Add(id);
        latest=Math.Max(0,Array.IndexOf(Notes,file.GetValue("field","last","red").AsString()));
    }
    private void SaveGuide(ConfigFile file){
        file.SetValue("field","known",string.Join(',',learned));
        file.SetValue("field","last",Notes[latest]);
    }
    private bool CanDiscover=>!demo&&!benchmark&&!choosing&&!photo&&(!capturing||guideTest||profileTest!=null);
    private void DiscoverNote(string id,bool write=true){
        if(!CanDiscover||!learned.Add(id))return;
        latest=Array.IndexOf(Notes,id);noteTime=6;
        if(write)Save();
    }
    private void NoteBite(int kind){
        var index=kind switch{0=>30+world,1=>world==1?36:35,2=>world==1?38:37,_=>world==1?40:world==2?41:39};
        DiscoverNote(Notes[index],false);
    }
    internal Vector2 Cairn(int slot)=>new(secrets[slot].X,secrets[slot].Z);
    internal string CairnName(int slot)=>Known(world+1,slot)?NoteName(world+1,slot):Tr("Stenen")+$"  ·  0{slot+1}";
    private void ObserveNature(float dt){
        if(!CanDiscover||zen)return;
        if(!Meeting)noteTime=Max(0,noteTime-dt);
        observeDelay-=dt;
        if(observeDelay>0)return;
        observeDelay=.18f;
        for(int i=0;i<secrets.Length;i++){
            if(location.DistanceSquaredTo(Cairn(i))>9||Known(world+1,i))continue;
            bool first=!HasMeditation(world);
            DiscoverNote(Notes[(world+1)*5+i]);
            if(pin==5&&destination==Cairn(i)){pin=-1;sniff=0;}
            Chime(3);PulsePad(.14f,.08f,.18f);
            if(first)Say(MeditationTitle(world+1),"Ga zitten en wissel van meditatie.",5.5f);
            return;
        }
        if(noteTime>0)return;
        bool Seen(Node3D animal)=>animal.Visible&&cam.IsPositionInFrustum(animal.GlobalPosition+Vector3.Up*.12f);
        if(!learned.Contains("hare"))foreach(var h in hares)
            if(h.Point.DistanceSquaredTo(location)<100&&Seen(h.Root)){DiscoverNote("hare");return;}
        if(!learned.Contains("fish")&&pond.Visible)foreach(var f in shoal)
            if(f.Point.DistanceSquaredTo(location)<49&&Seen(f.Root)){DiscoverNote("fish");return;}
    }
    internal void FollowCairn(int i){
        guideOpen=false;
        MarkFruit(Cairn(i),CairnName(i));
        if(pin==5)sniff=9;
    }
    private void GuideKey(Key key){
        if(!Reading){
            guideFromMap=journal;
            guidePage=guideFromMap?world+1:latest/5;
            guideSlot=guideFromMap?0:latest%5;
            guideOpen=journal=true;noteTime=0;
            return;
        }
        switch(key){
            case Key.H:case Key.Escape:case Key.M:case Key.Tab:
                guideOpen=false;journal=guideFromMap||key is Key.M or Key.Tab;
                if(journal)OpenAtlas();
                break;
            case Key.Up:guideSlot=(guideSlot+4)%5;break;
            case Key.Down:guideSlot=(guideSlot+1)%5;break;
            case Key.Left:case Key.Right:
                guidePage=(guidePage+ChapterCount+(key==Key.Left?-1:1))%ChapterCount;guideSlot=0;break;
            case Key.Enter:case Key.KpEnter:
                if(IslandPage){
                    if(world!=guidePage-1){Enter(guidePage-1);Save();}
                    FollowCairn(guideSlot);
                }
                break;
            case Key.U:
                if(Known(guidePage,guideSlot)&&!capturing)OS.ShellOpen(SelectedNote[1]);
                break;
        }
    }
    internal void SelectNote(int slot)=>guideSlot=slot;
}
