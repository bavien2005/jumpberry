using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class RunnerCheckpointGag : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private GameObject celebration;
        [SerializeField] private Animator celebrationAnimator;
        [SerializeField] private GameObject beforeLabel;
        [SerializeField] private GameObject afterLabel;
        private bool triggered;
        private void Awake() { celebration.SetActive(false); afterLabel.SetActive(false); }
        private void Update()
        {
            if (triggered || !player.IsReady || player.transform.position.x < transform.position.x) return;
            triggered = true; beforeLabel.SetActive(false); afterLabel.SetActive(true); celebration.SetActive(true);
            celebrationAnimator.Rebind(); celebrationAnimator.Play("Burst", 0, 0);
        }
    }
}