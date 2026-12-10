using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class RunnerSceneryMotion : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond;
        [SerializeField] private Vector2 bobAmplitude;
        [SerializeField] private float frequency = 2;
        private Vector3 origin;
        private void Awake() { origin = transform.localPosition; }
        private void Update()
        {
            transform.Rotate(0,0,degreesPerSecond*Time.deltaTime);
            transform.localPosition = origin + (Vector3)(bobAmplitude * Mathf.Sin(Time.time*frequency));
        }
    }
}
