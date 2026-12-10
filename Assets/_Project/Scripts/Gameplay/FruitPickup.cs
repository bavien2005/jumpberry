using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(SpriteAnimation))]
    public sealed class FruitPickup : MonoBehaviour
    {
        [SerializeField] private Sprite[] collectedFrames;
        private bool collected;

        [SerializeField] private GameObject trap;

        [SerializeField] private bool canFall = false;
        public void Configure(Sprite[] frames) => collectedFrames = frames;

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (collected || player == null || !player.IsReady)
                return;
            GameplayLevel level = FindFirstObjectByType<GameplayLevel>();
            if (!level.CollectFruit())
                return;
            level.Telemetry?.FruitCollected(this);
            collected = true;
            GetComponent<Collider2D>().enabled = false;
            SpriteAnimation animationPlayer = GetComponent<SpriteAnimation>();
            animationPlayer.Play(collectedFrames, false, 20);
            if (canFall)
            {
                trap.GetComponent<GameplayHazard>().SetCanFall(true);
            }
            Destroy(gameObject, animationPlayer.Duration);
        }
    }
}
