using System;
using System.Collections.Generic;
namespace kf.ember.game;

public partial class Valley
{
    // Dutch is the source language. Translate at draw time, including open messages.
    private static readonly Dictionary<string,string[]> Translations=Catalog();
    private static Dictionary<string,string[]> Catalog(){
        var table=new Dictionary<string,string[]>();
        foreach(string value in Godot.FileAccess.GetFileAsString("res://Data/locale.txt").Split('\n',StringSplitOptions.RemoveEmptyEntries)){
            string[] parts=value.TrimEnd('\r').Split('|');
            if(parts.Length!=3)throw new FormatException(value);
            table.Add(parts[0],parts);
        }
        return table;
    }
    // Resolve the button at draw time, even if the device changes mid-message.
    internal string Tr(string s){
        if(usingGamepad)s=s switch{
            "Ga zitten met X om uit te rusten."=>"Ga zitten met Y om uit te rusten.",
            "Zoek fruit op de kaart en eet met E."=>"Zoek fruit op de kaart en eet met X.",
            "Open je dagboek met M om verder te reizen."=>"Open je dagboek met View om verder te reizen.",
            "Alle vijf sporen gevonden. Reis verder met M."=>"Alle vijf sporen gevonden. Reis verder met View.",
            "Alle sporen gevonden. Reis verder met M."=>"Alle sporen gevonden. Reis verder met View.",
            _=>s};
        return language!=0&&Translations.TryGetValue(s,out var t)?t[language]:s;
    }
}
