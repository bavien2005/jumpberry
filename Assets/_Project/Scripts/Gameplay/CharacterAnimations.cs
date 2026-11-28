using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [CreateAssetMenu(menuName = "Jumpberry/Character Animations")]
    public sealed class CharacterAnimations : ScriptableObject
    {
        public string characterId;
        public Sprite[] idle;
        public Sprite[] run;
        public Sprite[] jump;
        public Sprite[] fall;
        public Sprite[] doubleJump;
        public Sprite[] wallJump;
        public Sprite[] hit;
        public Sprite[] appearing;
        public Sprite[] disappearing;
    }
}
