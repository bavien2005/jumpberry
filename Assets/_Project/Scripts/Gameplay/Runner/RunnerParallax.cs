using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class RunnerParallax : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField, Range(0, 1)] private float followFactor = .65f;
        private Vector3 start;
        private float cameraStart;
        private void Awake() { start = transform.position; cameraStart = cameraTransform.position.x; }
        private void LateUpdate() => transform.position = start + Vector3.right * ((cameraTransform.position.x - cameraStart) * followFactor);
    }
}