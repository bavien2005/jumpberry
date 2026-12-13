using System;
using System.IO;
using System.Linq;
using PixelAdventure.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PixelAdventure.Editor
{
    [InitializeOnLoad]
    public static class SaboteurAudioSetup
    {
        public const string BankPath="Assets/_Project/Audio/Saboteur/SaboteurSounds.asset";
        const string Folder="Assets/_Project/Audio/Saboteur/";
        const string Request="Logs/Chapter3Audio/Install.command";
        static bool busy;static double nextPoll;
        static SaboteurAudioSetup(){EditorApplication.delayCall+=Poll;EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(busy||EditorApplication.timeSinceStartup<nextPoll||!File.Exists(Request))return;nextPoll=EditorApplication.timeSinceStartup+1;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
            var current=SceneManager.GetSceneByPath(GravityLevelBuilder.ScenePath);
            if(current.IsValid()&&current.isLoaded&&current.isDirty)return;
            busy=true;
            try{Install();File.Delete(Request);}
            catch(Exception e)
            {
                File.WriteAllText("Logs/Chapter3Audio/Install.result","FAIL: "+e);
                if(File.Exists(Request)){File.Copy(Request,"Logs/Chapter3Audio/Install.failed",true);File.Delete(Request);}Debug.LogException(e);
            }
            finally{busy=false;}
        }
        [MenuItem("Tools/Jumpberry/Chapter 3/Set Up Hammer Sounds")]
        public static void Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode before setting up sounds.");
            Directory.CreateDirectory("Logs/Chapter3Audio");var bank=EnsureBank();
            var scene=SceneManager.GetSceneByPath(GravityLevelBuilder.ScenePath);bool open=scene.IsValid()&&scene.isLoaded;
            if(open&&scene.isDirty)throw new InvalidOperationException("Save your Level 1 scene first. No edits were discarded.");
            if(!open)scene=EditorSceneManager.OpenScene(GravityLevelBuilder.ScenePath,OpenSceneMode.Additive);
            try
            {
                string backup="Logs/Chapter3Audio/Before-Level1-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
                File.Copy(GravityLevelBuilder.ScenePath,backup,false);
                var roots=scene.GetRootGameObjects();var actor=roots.SelectMany(r=>r.GetComponentsInChildren<PlayerController>(true)).Single();
                var traps=roots.SelectMany(r=>r.GetComponentsInChildren<SaboteurAmbush>(true)).ToArray();
                if(traps.Length!=3)throw new InvalidOperationException("Expected the three existing hammer arenas.");
                int colliders=roots.Sum(r=>r.GetComponentsInChildren<Collider2D>(true).Length);
                foreach(var trap in traps)Attach(trap,actor);
                Validate(scene,bank);
                if(colliders!=roots.Sum(r=>r.GetComponentsInChildren<Collider2D>(true).Length))throw new InvalidOperationException("Audio setup changed gameplay colliders.");
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save the audio references.");
                AssetDatabase.SaveAssets();
                File.WriteAllText("Logs/Chapter3Audio/Install.result","PASS: three existing hammer arenas wired to SaboteurSounds; 10 cues / 11 WAV clips, separate warning/mechanical/wood channels, user effects volume, pause/death handling. Original timing and colliders preserved. Existing sound set edits preserved. No Play Mode or Android build. Listening in gameplay remains.");
            }
            finally{if(!open)EditorSceneManager.CloseScene(scene,true);}
        }
        public static SaboteurAudio Attach(SaboteurAmbush trap,PlayerController actor)
        {
            var audio=trap.GetComponentInChildren<SaboteurAudio>(true);
            if(audio==null)
            {
                var root=new GameObject("Hammer sounds - editable sources");root.transform.SetParent(trap.transform,false);
                audio=root.AddComponent<SaboteurAudio>();
                audio.Configure(actor,EnsureBank(),Source(root.transform,"Warnings - yellow red lift",32),Source(root.transform,"Hammer - fall impact lift",48),Source(root.transform,"Wood and retaliation",64));
            }
            trap.ConfigureAudio(audio);EditorUtility.SetDirty(trap);EditorUtility.SetDirty(audio);return audio;
        }
        static AudioSource Source(Transform parent,string name,int priority)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);var source=go.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.dopplerLevel=0;source.reverbZoneMix=0;source.ignoreListenerPause=false;source.priority=priority;source.volume=0;return source;
        }
        public static SaboteurSoundSet EnsureBank()
        {
            var existing=AssetDatabase.LoadAssetAtPath<SaboteurSoundSet>(BankPath);if(existing!=null)return existing;
            string[][] files={new[]{"Target_Track"},new[]{"Target_Lock"},new[]{"Hammer_Drop"},new[]{"Hammer_Impact_1","Hammer_Impact_2"},new[]{"Gate_Crack"},new[]{"Gate_Break"},new[]{"Hammer_Lift_Warning"},new[]{"Hammer_Lift"},new[]{"Rebound_Warning"},new[]{"Rebound_Shot"}};
            float[] gains={.42f,.60f,.64f,.85f,.65f,.75f,.42f,.56f,.50f,.66f};
            float[] variations={0,0,.018f,.025f,.025f,.018f,0,.018f,0,.018f};
            AssetDatabase.ImportAsset(Folder.TrimEnd('/'),ImportAssetOptions.ForceSynchronousImport);
            var bank=ScriptableObject.CreateInstance<SaboteurSoundSet>();
            try
            {
                var data=new SerializedObject(bank);var list=data.FindProperty("sounds");list.arraySize=files.Length;
                for(int i=0;i<files.Length;i++)
                {
                    var entry=list.GetArrayElementAtIndex(i);entry.FindPropertyRelative("cue").enumValueIndex=i;entry.FindPropertyRelative("volume").floatValue=gains[i];entry.FindPropertyRelative("pitchVariation").floatValue=variations[i];var clips=entry.FindPropertyRelative("clips");clips.arraySize=files[i].Length;
                    for(int j=0;j<files[i].Length;j++)
                    {
                        string path=Folder+files[i][j]+".wav";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(AudioImporter)AssetImporter.GetAtPath(path);
                        if(importer==null)throw new IOException("Missing clip: "+path);
                        importer.forceToMono=true;importer.loadInBackground=false;
                        var importerData=new SerializedObject(importer);var normalize=importerData.FindProperty("m_Normalize");if(normalize!=null){normalize.boolValue=false;importerData.ApplyModifiedPropertiesWithoutUndo();}
                        var settings=importer.defaultSampleSettings;settings.preloadAudioData=true;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
                        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);if(clip==null)throw new IOException("Could not load "+path);clips.GetArrayElementAtIndex(j).objectReferenceValue=clip;
                    }
                }
                data.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(bank,BankPath);return bank;
            }
            catch{UnityEngine.Object.DestroyImmediate(bank);throw;}
        }
        static void Validate(Scene scene,SaboteurSoundSet bank)
        {
            foreach(SaboteurCue cue in Enum.GetValues(typeof(SaboteurCue)))
            {
                if(!bank.TryGet(cue,out var sound)||sound.clips==null||sound.clips.Length==0||sound.clips.Any(c=>c==null))throw new InvalidOperationException("Unassigned cue: "+cue);
                if(cue==SaboteurCue.Tracking||cue==SaboteurCue.Locked||cue==SaboteurCue.LiftWarning||cue==SaboteurCue.ReboundWarning)
                    if(sound.pitchVariation!=0)throw new InvalidOperationException("Warning pitch must stay consistent.");
            }
            var traps=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SaboteurAmbush>(true)).ToArray();
            foreach(var trap in traps)
            {
                var d=new SerializedObject(trap);var audio=d.FindProperty("soundEffects").objectReferenceValue as SaboteurAudio;
                if(audio==null||audio.SoundSet==null)throw new InvalidOperationException("Trap audio reference missing: "+trap.name);
                var a=new SerializedObject(audio);foreach(string field in new[]{"player","warnings","mechanics","details"})if(a.FindProperty(field).objectReferenceValue==null)throw new InvalidOperationException("Missing audio reference: "+field);
                foreach(var source in audio.GetComponentsInChildren<AudioSource>(true))if(source.playOnAwake||source.loop||source.spatialBlend!=0)throw new InvalidOperationException("Unexpected playback/source setup.");
            }
        }
    }
}
