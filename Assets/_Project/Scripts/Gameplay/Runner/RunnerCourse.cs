using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Gameplay
{
    public sealed class RunnerCourse : MonoBehaviour
    {
        [SerializeField] private GameplayLevel level;
        [SerializeField] private Transform startPoint;
        [SerializeField] private Transform finishPoint;
        [SerializeField, Min(1)] private int goalMeters = 400;
        [SerializeField] private Text distanceLabel;
        [SerializeField] private Image distanceFill;
        public float Progress => Mathf.Clamp01((level.Player.transform.position.x - startPoint.position.x) / (finishPoint.position.x - startPoint.position.x));
        public int Distance => Mathf.RoundToInt(Progress * goalMeters);
        public Transform FinishPoint => finishPoint;
        private void Update()
        {
            distanceLabel.text = $"{Distance} / {goalMeters} m";
            distanceFill.fillAmount = Progress;
            if (level.Player.IsReady && level.Player.transform.position.x >= finishPoint.position.x) level.ReachExit();
        }
    }
}