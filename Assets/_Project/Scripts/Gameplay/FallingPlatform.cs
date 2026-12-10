using System.Collections;
using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class FallingPlatform : MonoBehaviour
    {
        [SerializeField] private float timeWaitToFall = 0.4f;
        [SerializeField] private Sprite offSprite;
        private bool falling;

        [SerializeField] private bool allowFall = true;

        
        public void Configure(Sprite off) => offSprite = off;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!allowFall) return;
            if (falling || collision.collider.GetComponentInParent<PlayerController>() == null
                || collision.transform.position.y < transform.position.y)
                return;   
            falling = true;
            StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            yield return new WaitForSeconds(timeWaitToFall);
            GetComponent<SpriteAnimation>().enabled = false;
            GetComponent<SpriteRenderer>().sprite = offSprite;
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 1.5f;
            Destroy(gameObject, 4);
        }
    }
}
