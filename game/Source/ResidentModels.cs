using Godot;
using System;
using System.Text.Json;

namespace kf.ember.game;

public partial class Valley
{
    // One description for Godot and Three.js. Coordinates are joint-local
    // metres, angles are radians, the muzzle faces -Z. A palette key picks
    // a seasonal colour, all other strings are literal sRGB hex values.
    private static readonly JsonElement ResidentModels=ReadResidentModels();
    private static JsonElement ReadResidentModels(){
        using var data=JsonDocument.Parse(FileAccess.GetFileAsString("res://Data/resident-models.json"));
        return data.RootElement.Clone();
    }
    private static Vector3 ModelVector(JsonElement row,int i)=>
        new(row[i].GetSingle(),row[i+1].GetSingle(),row[i+2].GetSingle());

    private Marking[] ModelParts(string species,int joints){
        var model=ResidentModels.GetProperty(species);
        var palette=model.GetProperty("palette");
        var rows=model.GetProperty("parts");
        var result=new Marking[rows.GetArrayLength()];
        int index=0;
        foreach(var row in rows.EnumerateArray()){
            int joint=row[0].GetInt32();
            var size=ModelVector(row,5);
            if(row.GetArrayLength()!=11||joint<0||joint>=joints||size.X<=0||size.Y<=0||size.Z<=0)
                throw new FormatException($"Invalid {species} part {index}");
            string tint=row[1].GetString()!;
            if(palette.TryGetProperty(tint,out var variants))tint=variants[world].GetString()!;
            var basis=Basis.FromEuler(ModelVector(row,8))*Basis.FromScale(size);
            result[index++]=new Marking(joint,new Transform3D(basis,ModelVector(row,2)),new Color(tint));
        }
        return result;
    }
}
