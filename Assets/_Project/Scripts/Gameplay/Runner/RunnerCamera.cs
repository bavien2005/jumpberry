using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class RunnerCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float lookAhead = .95f;
        [SerializeField] private float cameraY = .35f;
        [SerializeField] private float minimumX = 2.23f;
        [SerializeField] private float maximumX = 49.5f;
        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = new Vector3(Mathf.Clamp(target.position.x + lookAhead,
                minimumX, maximumX), cameraY, transform.position.z);
        }
    }
}
