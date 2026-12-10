using UnityEngine;

namespace PixelAdventure.Monetization
{
    // Stable within the authored scene and across retries, even when a trap moves.
    public sealed class JumpberryTrapIdentity : MonoBehaviour
    {
        public string Id { get; private set; }
        public void Initialize(string id){if(string.IsNullOrEmpty(Id))Id=id;}
    }
}
