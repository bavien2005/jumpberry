using System;
using System.Collections.Generic;
using System.Linq;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PixelAdventure.Monetization
{
    public static class JumpberryTrialCharacter
    {
        static string trialId,scene;
        public static bool IsActive(string id)=>!string.IsNullOrEmpty(trialId)&&trialId==id;
        public static void Grant(string id){trialId=id;scene=null;}
        public static void Clear(){trialId=scene=null;}
        public static string Resolve(string sceneName,string permanentId)
        {
            if(string.IsNullOrEmpty(trialId))return permanentId;
            if(scene==null)scene=sceneName;
            if(scene!=sceneName){Clear();return permanentId;}
            return trialId;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()=>Clear();
    }
    public sealed class JumpberryRunTelemetry : MonoBehaviour
    {
        sealed class Snapshot
        {
            public string Scene;public Vector2 Position;public HashSet<string> Fruit;public int Revives,Attempt;public double PlayedSeconds;public bool Inverted,HeistTaken;public HashSet<string> Switches,Berries;public Dictionary<string,int> GateHits;public RunawayDoorPuzzle.SavedState RunawayDoor;
        }
        static readonly Dictionary<string,int> attempts=new Dictionary<string,int>();
        static readonly Dictionary<string,int> deaths=new Dictionary<string,int>();
        static Snapshot pending;
        GameplayLevel level;ChapterRun run;
        readonly HashSet<string> collected=new HashSet<string>();
        readonly HashSet<string> reached=new HashSet<string>();
        Component[] hazards;
        Vector2 safePoint;
        bool safeGravityInverted,safeHeistTaken;
        HashSet<string> safeSwitches=new HashSet<string>(),safeBerries=new HashSet<string>();
        Dictionary<string,int> safeGateHits=new Dictionary<string,int>();
        RunawayDoorPuzzle.SavedState safeRunawayDoor;
        static string StateKey(Component item)
        {var ids=new List<string>();for(var t=item.transform;t!=null;t=t.parent)ids.Insert(0,t.name);return string.Join("/",ids);}
        T[] InScene<T>() where T:Component => gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
        float stableGround,nextPoll;
        double playedSeconds;
        int attempt,revives;
        bool died,ended,configured;
        public int ConsecutiveDeaths=>deaths.TryGetValue(gameObject.scene.name,out int n)?n:0;
        public bool CanRevive
        {
            get
            {
                var settings=JumpberryAdsSettings.Load();
                return configured&&died&&settings!=null&&settings.Enabled&&revives<settings.ReviveLimit&&ConsecutiveDeaths>=settings.ReviveThreshold;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){attempts.Clear();deaths.Clear();pending=null;}
        public static void DiscardPending()=>pending=null;
        public static JumpberryRunTelemetry Attach(GameplayLevel level,ChapterRun run)
        {
            var component=level.GetComponent<JumpberryRunTelemetry>()??level.gameObject.AddComponent<JumpberryRunTelemetry>();
            component.Configure(level,run);return component;
        }
        void Configure(GameplayLevel current,ChapterRun owner)
        {
            if(configured)return;
            configured=true;level=current;run=owner;
            string scene=gameObject.scene.name;
            safePoint=level.Player.transform.position;safeGravityInverted=level.Player.IsGravityInverted;
            var restored=pending;pending=null;
            if(restored!=null&&restored.Scene==scene)
            {
                attempt=restored.Attempt;revives=restored.Revives;playedSeconds=restored.PlayedSeconds;
                safePoint=restored.Position;safeGravityInverted=restored.Inverted;collected.UnionWith(restored.Fruit);
                safeHeistTaken=restored.HeistTaken;level.GetComponent<Chapter3Heist>()?.RestoreTreasure(restored.HeistTaken);
                safeSwitches=restored.Switches??new HashSet<string>();safeBerries=restored.Berries??new HashSet<string>();
                foreach(var berry in InScene<GravityBerry>())if(safeBerries.Contains(StateKey(berry)))berry.RestoreConsumed();
                foreach(var plate in InScene<Chapter3EchoSwitch>())if(safeSwitches.Contains(StateKey(plate)))plate.RestoreLatched();
                safeGateHits=restored.GateHits??new Dictionary<string,int>();
                foreach(var gate in InScene<SaboteurGate>())if(safeGateHits.TryGetValue(StateKey(gate),out int hits))gate.RestoreHits(hits);
                safeRunawayDoor=restored.RunawayDoor;level.GetComponent<RunawayDoorPuzzle>()?.RestoreState(safeRunawayDoor);
                level.Player.SetGravityInverted(restored.Inverted);
                level.Player.transform.position=safePoint;
                level.Player.ProtectFromHazards(3);
                foreach(var fruit in FindObjectsByType<FruitPickup>(FindObjectsSortMode.None))
                    if(collected.Contains(FruitId(fruit))){fruit.gameObject.SetActive(false);Destroy(fruit.gameObject);}
                level.RestoreCollectedFruit(collected.Count);
            }
            else {attempts.TryGetValue(scene,out attempt);attempt++;attempts[scene]=attempt;}
            hazards=FindObjectsByType<GameplayHazard>(FindObjectsInactive.Include,FindObjectsSortMode.None).Cast<Component>()
                .Concat(FindObjectsByType<RunnerPackingTrap>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                .Concat(FindObjectsByType<RunnerPressSquash>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                .Concat(FindObjectsByType<RisingPillarTrap>(FindObjectsInactive.Include,FindObjectsSortMode.None)).ToArray();
            foreach(var hazard in hazards) HazardId(hazard.transform);
            JumpberryAnalytics.Event(restored!=null && restored.Scene==scene?"level_revive":"level_start",Params());
        }
        Firebase.Analytics.Parameter[] Params(params Firebase.Analytics.Parameter[] extra)
        {
            return new[]{JumpberryAnalytics.N("chapter",run!=null?run.ChapterIndex+1:0),JumpberryAnalytics.N("level",run!=null?run.DisplayLevelNumber:0),
                JumpberryAnalytics.S("scene",gameObject.scene.name),JumpberryAnalytics.N("attempt",attempt),
                JumpberryAnalytics.N("revives",revives),JumpberryAnalytics.S("character",level!=null&&level.Player!=null?level.Player.CharacterId:"unknown")}.Concat(extra).ToArray();
        }
        public static string HazardId(Transform target)
        {
            if(target==null)return "unknown";
            var identity=target.GetComponent<JumpberryTrapIdentity>();
            if(identity!=null && !string.IsNullOrEmpty(identity.Id)) return identity.Id;
            // Capture the initial position once, not its moving position every sample.
            var names=new List<string>();
            for(var t=target;t!=null&&names.Count<4;t=t.parent)names.Insert(0,t.name);
            string name=string.Join("/",names);
            if(name.Length>75)name=name.Substring(name.Length-75);
            var point=target.position;
            string id=name+"@"+Mathf.RoundToInt(point.x*100)+","+Mathf.RoundToInt(point.y*100);
            if(identity==null)identity=target.gameObject.AddComponent<JumpberryTrapIdentity>();
            identity.Initialize(id);
            return id;
        }
        static string FruitId(FruitPickup fruit)
        {
            var p=fruit.transform.position;
            return fruit.name+"@"+Mathf.RoundToInt(p.x*1000)+","+Mathf.RoundToInt(p.y*1000);
        }
        public void FruitCollected(FruitPickup fruit)=>collected.Add(FruitId(fruit));
        void Update()
        {
            if(!configured||ended)return;
            var p=level.Player;
            if(!p.IsAlive)
            {
                if(!died)
                {
                    died=true;deaths[gameObject.scene.name]=ConsecutiveDeaths+1;
                    JumpberryAnalytics.Event("player_death",Params(JumpberryAnalytics.S("trap_id",p.LastDeathCause),
                        new Firebase.Analytics.Parameter("position_x",(double)p.LastDeathPosition.x),
                        new Firebase.Analytics.Parameter("position_y",(double)p.LastDeathPosition.y),
                        JumpberryAnalytics.N("death_streak",ConsecutiveDeaths),
                        new Firebase.Analytics.Parameter("elapsed_seconds",playedSeconds)));
                }
                return;
            }
            if(!p.IsReady || Time.timeScale==0)return;
            playedSeconds+=Time.unscaledDeltaTime;
            stableGround=p.IsGrounded?stableGround+Time.deltaTime:0;
            if(Time.time<nextPoll)return;nextPoll=Time.time+.2f;
            bool clear=true;
            foreach(var hazard in hazards)
            {
                if(hazard==null||!hazard.gameObject.activeInHierarchy)continue;
                var hit=hazard.GetComponent<Collider2D>();
                if(hit==null||!hit.enabled)continue;
                float distance=Vector2.Distance(p.transform.position,hit.ClosestPoint(p.transform.position));
                if(distance<1.1f)clear=false;
                if(distance<1.2f)
                {
                    string id=HazardId(hazard.transform);
                    if(reached.Add(id))JumpberryAnalytics.Event("trap_reached",Params(JumpberryAnalytics.S("trap_id",id)));
                }
            }
            if(stableGround>=.35f&&clear&&Vector2.Distance(safePoint,p.transform.position)>=2&&StandingOnStaticGround(p))
            {safePoint=p.transform.position;safeGravityInverted=p.IsGravityInverted;safeHeistTaken=level.GetComponent<Chapter3Heist>()?.HasTreasure??false;
                safeSwitches=new HashSet<string>(InScene<Chapter3EchoSwitch>().Where(x=>x.Latched).Select(StateKey));
                safeBerries=new HashSet<string>(InScene<GravityBerry>().Where(x=>x.Consumed).Select(StateKey));
                safeGateHits=InScene<SaboteurGate>().ToDictionary(StateKey,x=>x.Hits);
                safeRunawayDoor=level.GetComponent<RunawayDoorPuzzle>()?.CaptureState();}
        }
        static bool StandingOnStaticGround(PlayerController player)
        {
            var contacts=new ContactPoint2D[12];
            int n=player.GetComponent<Rigidbody2D>().GetContacts(contacts);
            for(int i=0;i<n;i++)
            {
                var c=contacts[i];
                if(c.normal.y*player.UpSign<.65f)continue;
                var other=c.collider.transform.IsChildOf(player.transform)?c.otherCollider:c.collider;
                if(other!=null&&(other.attachedRigidbody==null||other.attachedRigidbody.bodyType==RigidbodyType2D.Static))return true;
            }
            return false;
        }
        public void OfferShown()=>JumpberryAnalytics.Event("reward_offer",Params(JumpberryAnalytics.S("placement","revive")));
        public void OfferChoice(string choice)=>JumpberryAnalytics.Event("reward_choice",Params(JumpberryAnalytics.S("placement","revive"),JumpberryAnalytics.S("choice",choice)));
        public bool PrepareRevive()
        {
            if(!CanRevive)return false;
            pending=new Snapshot{Scene=gameObject.scene.name,Position=safePoint,Inverted=safeGravityInverted,HeistTaken=safeHeistTaken,RunawayDoor=safeRunawayDoor,GateHits=new Dictionary<string,int>(safeGateHits),Switches=new HashSet<string>(safeSwitches),Berries=new HashSet<string>(safeBerries),Fruit=new HashSet<string>(collected),Revives=revives+1,Attempt=attempt,PlayedSeconds=playedSeconds};
            End("rewarded_revive");return true;
        }
        public void Won()
        {
            deaths[gameObject.scene.name]=0;
            End("completed");JumpberryTrialCharacter.Clear();
        }
        public void End(string outcome)
        {
            if(!configured||ended)return;ended=true;
            JumpberryAnalytics.Event("level_end",Params(JumpberryAnalytics.S("outcome",outcome),
                JumpberryAnalytics.N("fruit",level!=null?level.CollectedFruit:0),JumpberryAnalytics.N("deaths",ConsecutiveDeaths),
                new Firebase.Analytics.Parameter("elapsed_seconds",playedSeconds)));
        }
        void OnApplicationPause(bool paused)
        {
            if(configured&&!ended&&!(JumpberryAds.Instance!=null&&JumpberryAds.Instance.IsBusy))
                JumpberryAnalytics.Event(paused?"run_background":"run_foreground",Params());
        }
        void OnDestroy(){if(Application.isPlaying&&configured&&!ended)End("scene_change");}
    }
}
