using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteAnimation : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float frameRate = 12;
        [SerializeField] private bool loop = true;
        private SpriteRenderer target;
        private float started;

        public float Duration => frames == null ? 0 : frames.Length / frameRate;

        private void Awake() => target = GetComponent<SpriteRenderer>();
        private void OnEnable() => started = Time.time;

        public void Play(Sprite[] sprites, bool repeat = true, float rate = 12)
        {
            frames = sprites;
            loop = repeat;
            frameRate = rate;
            started = Time.time;
            if (target == null)
                target = GetComponent<SpriteRenderer>();
            RenderFrame();
        }

        private void Update() => RenderFrame();

        private void RenderFrame()
        {
            if (frames == null || frames.Length == 0)
                return;
            int frame = Mathf.Max(0, (int)((Time.time - started) * frameRate));
            target.sprite = frames[loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1)];
        }
    }
}
