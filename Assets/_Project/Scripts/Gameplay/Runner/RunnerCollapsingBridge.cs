using UnityEngine;

namespace PixelAdventure.Gameplay
{
    public sealed class RunnerCollapsingBridge : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform triggerLine;
        [SerializeField] private Transform[] planks;
        [SerializeField] private Collider2D[] surfaces;
        [SerializeField, Min(0)] private float warningSeconds = .45f;
        [SerializeField, Min(.01f)] private float plankInterval = .065f;
        [SerializeField, Min(.05f)] private float fallSeconds = .4f;
        [SerializeField] private GameObject intactLabel, brokenLabel;
        private Vector3[] starts;
        private Quaternion[] rotations;
        private float elapsed;
        public bool HasTriggered { get; private set; }
        private void Awake()
        {
            starts = new Vector3[planks.Length]; rotations = new Quaternion[planks.Length];
            for (int i = 0; i < planks.Length; i++) { starts[i] = planks[i].localPosition; rotations[i] = planks[i].localRotation; }
            if (brokenLabel != null) brokenLabel.SetActive(false);
        }
        private void FixedUpdate()
        {
            if (!player.IsReady) return;
            if (!HasTriggered)
            {
                if (player.transform.position.x < triggerLine.position.x) return;
                HasTriggered = true;
                if (intactLabel != null) intactLabel.SetActive(false);
                if (brokenLabel != null) brokenLabel.SetActive(true);
            }
            elapsed += Time.fixedDeltaTime;
            for (int i = 0; i < planks.Length; i++)
            {
                float t = (elapsed - warningSeconds - i * plankInterval) / fallSeconds;
                if (t < 0) continue;
                if (i < surfaces.Length && surfaces[i] != null) surfaces[i].enabled = false;
                float fall = Mathf.Clamp01(t);
                planks[i].localPosition = starts[i] + Vector3.down * (fall * fall * .85f);
                planks[i].localRotation = rotations[i] * Quaternion.Euler(0, 0, -85 * fall);
            }
        }
        private void OnDrawGizmosSelected()
        {
            if (triggerLine == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(triggerLine.position + Vector3.down * .3f, triggerLine.position + Vector3.up);
        }
    }
}
