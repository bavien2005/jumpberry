using UnityEngine;

namespace PixelAdventure.Services
{
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    public sealed class RemoteGameplayControls : MonoBehaviour
    {
        [SerializeField] private RectTransform left;
        [SerializeField] private RectTransform right;
        [SerializeField] private RectTransform jump;

        private void Awake()
        {
            JumpberryRemoteConfig remote = JumpberryRemoteConfig.Instance;
            if (remote == null) return;
            Apply(remote, left, "ch1_left_button");
            Apply(remote, right, "ch1_right_button");
            Apply(remote, jump, "ch1_jump_button");
        }

        private static void Apply(JumpberryRemoteConfig remote, RectTransform button, string prefix)
        {
            if (button == null) return;
            if (remote.TryGetFloat(prefix + "_scale", out float scale)) button.localScale *= scale;
            Vector2 position = button.anchoredPosition;
            if (remote.TryGetFloat(prefix + "_offset_x", out float x)) position.x += x;
            if (remote.TryGetFloat(prefix + "_offset_y", out float y)) position.y += y;
            button.anchoredPosition = position;
        }
    }
}
