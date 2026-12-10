using UnityEngine;
using PixelAdventure.Monetization;

namespace PixelAdventure.Gameplay
{
    public sealed class RunnerPackingTrap : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private RunnerMotor motor;
        [SerializeField] private Transform packedPose;
        [SerializeField] private GameObject packedJar, failureLabel;
        public bool HasCaughtPlayer { get; private set; }
        private void Awake()
        {
            if (packedJar != null) packedJar.SetActive(false);
            if (failureLabel != null) failureLabel.SetActive(false);
        }
        private void OnTriggerEnter2D(Collider2D other) { TryPack(other); }
        private void OnTriggerStay2D(Collider2D other) { TryPack(other); }
        private void TryPack(Collider2D other)
        {
            if (HasCaughtPlayer || !player.IsReady || motor.IsSliding
                || other.GetComponentInParent<PlayerController>() != player) return;
            if (!player.TryDieFrom(JumpberryRunTelemetry.HazardId(transform))) return;
            HasCaughtPlayer = true;
            player.transform.position = packedPose.position;
            if (packedJar != null) packedJar.SetActive(true);
            if (failureLabel != null) failureLabel.SetActive(true);
        }
    }
}
