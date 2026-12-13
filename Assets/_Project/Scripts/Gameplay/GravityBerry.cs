using PixelAdventure.Audio;
using PixelAdventure.Monetization;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class GravityBerry : MonoBehaviour
    {
        [SerializeField] private bool inverted=true;
        [SerializeField,TextArea] private string purpose;
        [SerializeField] private SpriteRenderer artwork;
        [SerializeField] private SpriteRenderer glow;
        private bool consumed;
        public bool TargetInverted=>inverted;
        public bool Consumed=>consumed;
        public void RestoreConsumed()
        {
            consumed=true;GetComponent<Collider2D>().enabled=false;
            foreach(var r in GetComponentsInChildren<Renderer>(true))r.enabled=false;
            foreach(var canvas in GetComponentsInChildren<Canvas>(true))canvas.gameObject.SetActive(false);
        }
        public void Configure(bool up,SpriteRenderer image,SpriteRenderer aura,string description)
        {inverted=up;artwork=image;glow=aura;purpose=description;}
        private void Update()
        {if(!consumed&&glow!=null){float a=.17f+.09f*Mathf.Sin(Time.time*4);var c=glow.color;c.a=a;glow.color=c;}}
        private void OnTriggerEnter2D(Collider2D other)=>Collect(other);
        private void OnTriggerStay2D(Collider2D other)=>Collect(other);
        private void Collect(Collider2D other)
        {
            var player=other.GetComponentInParent<PlayerController>();
            if(consumed||player==null||!player.IsReady||player.IsGravityInverted==inverted)return;
            if(!player.SetGravityInverted(inverted))return;
            RestoreConsumed();
            AudioManager.Instance?.TryPlaySound("GemPickup",.65f);
            JumpberryAnalytics.Event("gravity_flip",JumpberryAnalytics.S("scene",gameObject.scene.name),
                JumpberryAnalytics.S("direction",inverted?"up":"down"),JumpberryAnalytics.S("orb",name));
        }
    }
}
