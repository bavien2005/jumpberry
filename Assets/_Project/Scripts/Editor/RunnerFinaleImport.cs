using System;
using System.IO;
using UnityEditor;
using PixelAdventure.Editor;

// Consume an explicit scene-authoring request after import. Never enters Play Mode or builds a player.
[InitializeOnLoad]
internal static class RunnerFinaleImport
{
    const string Request="Logs/Chapter2Level6/Create.command";
    static RunnerFinaleImport() { EditorApplication.delayCall += CreateRequestedScene; }
    static void CreateRequestedScene()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(Request);
        try { RunnerLevelBuilder.ExtendFinale(); }
        catch(Exception e)
        {
            Directory.CreateDirectory("Logs/Chapter2Level6");
            File.WriteAllText("Logs/Chapter2Level6/Build.result","FAIL: "+e);
            UnityEngine.Debug.LogException(e);
        }
    }
}
