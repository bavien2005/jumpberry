using System.Collections;
using System.Linq;
using PixelAdventure.Audio;
using PixelAdventure.UI;
using PixelAdventure.Monetization;
using UnityEngine;
using UnityEngine.Serialization;

namespace PixelAdventure.Gameplay
{
    public sealed class GameplayLevel : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [FormerlySerializedAs("runPrefab")]
        [SerializeField] private ChapterRun run;
        [SerializeField] private int totalFruit;
        [SerializeField] private bool finishAtExit;
        public bool FinishAtExit => finishAtExit;
        [Header("Pickup Audio")]
        [SerializeField] private string pickupSound = "FruitPickup";
        [SerializeField] private string doublePickupSound = "FruitPickupDouble";
        [Tooltip("Pickups within this short interval share the double sound. The fruit count stays unchanged.")]
        [SerializeField, Range(0.01f, 0.12f)] private float pickupSoundWindow = 0.04f;
        private int pendingPickupSounds;
        private bool finished;

        public PlayerController Player => player;
        public int TotalFruit => totalFruit;
        public JumpberryRunTelemetry Telemetry { get; private set; }
        public void RestoreCollectedFruit(int count) => CollectedFruit = Mathf.Clamp(count,0,totalFruit);
        public int CollectedFruit { get; private set; }

        public void Configure(PlayerController actor, ChapterRun sceneUi, int fruitCount)
        {
            player = actor;
            run = sceneUi;
            totalFruit = fruitCount;
        }

        private void Start()
        {
            if (run == null || run.gameObject.scene != gameObject.scene)
                run = gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<ChapterRun>(true)).FirstOrDefault();
            if (run == null)
            {
                Debug.LogError("Assign the Gameplay UI scene instance to Gameplay Level.", this);
                player.StopAllCoroutines();
                player.Freeze();
                player.enabled = false;
                enabled = false;
                return;
            }
            Telemetry = JumpberryRunTelemetry.Attach(this,run);
            run.AttachLevel(this);
            player.DeathFinished += ReportDeath;
            player.ExitFinished += ReportWin;
        }

        public bool CollectFruit()
        {
            if (finished || !player.IsReady)
                return false;
            CollectedFruit++;
            if (++pendingPickupSounds == 1)
                StartCoroutine(PlayPickupAudio());
            run.Hud.SetFruitCount(CollectedFruit, totalFruit);
            if (!finishAtExit && CollectedFruit == totalFruit)
            {
                finished = true;
                player.ExitLevel();
            }
            return true;
        }

        public void ReachExit()
        {
            if (!finishAtExit || finished || !player.IsReady) return;
            finished = true;
            player.ExitLevel();
        }

        private IEnumerator PlayPickupAudio()
        {
            yield return new WaitForSecondsRealtime(pickupSoundWindow);
            string sound = pendingPickupSounds > 1 ? doublePickupSound : pickupSound;
            pendingPickupSounds = 0;
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(sound))
                AudioManager.Instance.PlaySound(sound);
        }

        private void ReportDeath()
        {
            if (finished)
                return;
            finished = true;
            run.FailLevel();
        }

        private void ReportWin() => run.CompleteLevel();

        private void OnDestroy()
        {
            if (player == null)
                return;
            player.DeathFinished -= ReportDeath;
            player.ExitFinished -= ReportWin;
        }
    }
}
