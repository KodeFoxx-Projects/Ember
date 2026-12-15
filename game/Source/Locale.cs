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
    internal string Tr(string s)=>language!=0&&Translations.TryGetValue(s,out var t)?t[language]:s;
}
