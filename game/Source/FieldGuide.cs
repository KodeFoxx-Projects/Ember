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
        "wash","nap","moth","robin","deer",
        "w0f","w0g","w0h","w0i","w0j",
        "w1f","w1g","w1h","w1i","w1j",
        "w2f","w2g","w2h","w2i","w2j",
        "w3f","w3g","w3h","w3i","w3j",
        "w4f","w4g","w4h","w4i","w4j",
        "w0k","w0l","w0m","w0n","w0o",
        "w1k","w1l","w1m","w1n","w1o",
        "w2k","w2l","w2m","w2n","w2o",
        "w3k","w3l","w3m","w3n","w3o",
        "w4k","w4l","w4m","w4n","w4o",
        "w1p","w1q","w1r","w1s","w1t",
        "city_a","city_b","city_c","city_d","city_e",
        "meet_deer","meet_hare","meet_moth","meet_robin","meet_gull"];
    private const int CityChapter=21,EncounterChapter=22;
    private static readonly string[] Chapters=["Vossen","Zonvallei","Koperwoud","Maanmeer","Bloesemdal","Duinbaai","Eilandfruit","In de boomgaard","Langs het pad","Van dichtbij",
        "Bij de bron","Langs de rivier","Het gletsjerdal","De eilandjes","Aan de kust",
        "Het vossenhol","Het wortelgewelf","De ijsgrot","De kristalgrot","De zeegrot","De verlaten mijn","Stadsrand","Ontmoetingen"];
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
    internal int TotalNotes=>Notes.Length;
    internal int Chapter=>guidePage;
    internal int Slot=>guideSlot;
    internal bool IslandPage=>guidePage is >=1 and <=5 or >=10 and <=CityChapter;
    internal int PageWorld=>guidePage is 20 or CityChapter?1:guidePage>=10?guidePage%5:guidePage-1;
    // Both maps reach the same root vault, mine and waterside cards.
    private bool PageCity=>guidePage==CityChapter||City&&guidePage is 11 or 16 or 20;
    internal bool PageHere=>PageWorld==world&&PageCity==City;
    internal int SiteChapter(int index)=>index<5?(City?CityChapter:world+1):index<10?10+world:15+world;
    internal bool SiteKnown(int index)=>Known(SiteChapter(index),index%5);
    internal string ChapterName(int page)=>Chapters[page];
    internal int ChapterCount=>Chapters.Length;
    internal bool Known(int page,int slot)=>learned.Contains(Notes[page*5+slot]);
    internal bool HasMeditation(int region){
        for(int i=0;i<5;i++)if(Known(region+1,i)||Known(10+region,i)||region==1&&Known(CityChapter,i))return true;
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
        EncounterChapter=>Tr("Roep een dier als het dichtbij komt. Kijk ook bij de stenen verderop."),
        CityChapter=>Tr("Zoek het gouden blad aan de rand van het eiland."),
        <=5=>Tr("Volg de geur naar de stapel stenen met het gouden blad. Bij de eerste vondst op dit eiland leer je een nieuwe manier om te rusten."),
        20=>Tr("Achter in het wortelgewelf gaat een tweede deur open. Zoek het blauwe licht."),
        >=15 when guideSlot==0=>Tr("Kijk aan het water naar wat er voorbijdrijft."),
        >=15=>Tr("Zoek de ingang en daal af. Volg het licht in de gang naar deze vondst."),
        >=10 when guideSlot==0=>Tr("Volg het spoor naar de verlichte ingang. Je kunt er ook naar binnen."),
        >=10=>Tr("Zoek het gouden blad aan de rand van het eiland."),
        _=>Tr(Clues[(guidePage-6)*5+guideSlot])};
    internal string LockedLabel(int slot)=>guidePage switch{
        0=>Tr(foxes[slot].Name),
        EncounterChapter=>Tr("Nog te ontdekken")+$"  ·  0{slot+1}",
        <=5 or CityChapter=>Tr("Stenen")+$"  ·  0{slot+1}",
        6=>Tr(Regions[slot]),
        20=>slot==0?Tr("De verlaten mijn"):Tr("Vindplaats")+" "+slot,
        >=15=>slot==0?Tr("Aan het water"):Tr("Vindplaats")+" "+slot,
        >=10=>slot==0?Tr(Depths[PageWorld]):Tr("Stenen")+$"  ·  {slot+6:00}",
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
    private bool CanDiscover=>!demo&&!benchmark&&!choosing&&!photo&&(!capturing||guideTest||encounterTest||profileTest!=null);
    private void DiscoverNote(string id,bool write=true){
        if(!CanDiscover||!learned.Add(id))return;
        latest=Array.IndexOf(Notes,id);noteTime=6;
        if(write)Save();
    }
    private void NoteBite(int kind){
        var index=kind switch{0=>30+world,1=>world==1?36:35,2=>world==1?38:37,_=>world==1?40:world==2?41:39};
        DiscoverNote(Notes[index],false);
    }
    internal Vector2 Cairn(int slot)=>slot==10?FloatSite:new(secrets[slot].X,secrets[slot].Z);
    internal string CairnName(int slot)=>slot==5?Tr(Depths[world]):SiteKnown(slot)?NoteName(SiteChapter(slot),slot%5):
        slot==10?Tr("Aan het water"):Tr("Stenen")+$"  ·  {slot+1:00}";
    private void ObserveNature(float dt){
        if(!CanDiscover||zen)return;
        if(!Meeting)noteTime=Max(0,noteTime-dt);
        observeDelay-=dt;
        if(observeDelay>0)return;
        observeDelay=.18f;
        if(Underground)return;
        if(pin==5&&world==2&&destination==IceLake&&FrozenAt(location)){pin=-1;sniff=0;}
        if(!SiteKnown(10)&&ByFloats){
            DiscoverNote(Notes[75+world*5]);
            if(pin==5&&destination==FloatSite){pin=-1;sniff=0;}
        }
        for(int i=0;i<secrets.Length;i++){
            if(location.DistanceSquaredTo(Cairn(i))>(i==5?14:9)||SiteKnown(i))continue;
            bool first=!HasMeditation(world);
            DiscoverNote(Notes[SiteChapter(i)*5+i%5]);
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
    private int NearestFieldSite(){
        int next=-1;
        float distance=float.PositiveInfinity;
        for(int i=0;i<=10;i++){
            if(SiteKnown(i))continue;
            float d=location.DistanceSquaredTo(Cairn(i));
            if(d<distance){distance=d;next=i;}
        }
        return next;
    }
    // An unmarked scent first leads to the five memories. After that, a
    // missing field card can take us all the way through two cave doors.
    private bool FollowMissingNote(){
        int site=NearestFieldSite();
        chamberGoal=-1;toMine=false;
        if(site<0){
            for(int i=1;i<=4;i++)if(!Known(15+world,i)){chamberGoal=i;break;}
            if(chamberGoal<0&&world==1){
                for(int i=0;i<=4;i++)if(!Known(20,i)){chamberGoal=i;toMine=true;break;}
            }
            if(chamberGoal<0)return false;
            site=5;
        }
        FollowCairn(site);
        return true;
    }
    internal void FollowCairn(int i){
        guideOpen=false;
        MarkFruit(Cairn(i),CairnName(i));
        if(pin==5)sniff=8;
    }
    private void GuideKey(Key key){
        if(!Reading){
            guideFromMap=journal;
            guidePage=guideFromMap?(Underground?DeepChapter:SiteChapter(0)):latest/5;
            guideSlot=guideFromMap?(Underground?row%5:0):latest%5;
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
            case Key.G:if(IslandPage)QuickTravel();break;
            case Key.Enter:case Key.KpEnter:
                if(IslandPage){
                    int region=PageWorld;
                    if(!PageHere){Enter(region,PageCity);Save();}
                    if(guidePage==CityChapter){
                        if(Underground)ReturnOutside();
                        chamberGoal=-1;toMine=false;FollowCairn(guideSlot);break;
                    }
                    toMine=guidePage==20;
                    if(toMine){
                        guideOpen=journal=false;
                        if(Foundry){TrackBelow(guideSlot);break;}
                        chamberGoal=guideSlot;
                        if(Underground){pin=-1;MarkFruit(MineEntry,Tr("De verlaten mijn"));sniff=8;}
                        else{pin=-1;FollowCairn(5);}
                        break;
                    }
                    if(guidePage>=15&&guideSlot>0&&Underground&&!Foundry){TrackBelow(guideSlot);break;}
                    if(Underground)ReturnOutside();
                    chamberGoal=guidePage>=15&&guideSlot>0?guideSlot:-1;
                    if(chamberGoal>0&&pin==5&&destination==Cairn(5))pin=-1;
                    FollowCairn(guidePage<10?guideSlot:guidePage<15?guideSlot+5:guideSlot==0?10:5);
                }
                break;
            case Key.U:
                if(Known(guidePage,guideSlot)&&!capturing)OS.ShellOpen(SelectedNote[1]);
                break;
        }
    }
    internal void SelectNote(int slot)=>guideSlot=slot;
    internal void SelectChapter(int page){guidePage=Math.Clamp(page,0,ChapterCount-1);guideSlot=0;}
}
