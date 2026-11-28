using System.Collections;
using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class FallingPlatform : MonoBehaviour
    {
        [SerializeField] private Sprite offSprite;
        private bool falling;

        public void Configure(Sprite off) => offSprite = off;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (falling || collision.collider.GetComponentInParent<PlayerController>() == null
                || collision.transform.position.y < transform.position.y)
                return;
            falling = true;
            StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            yield return new WaitForSeconds(0.6f);
            GetComponent<SpriteAnimation>().enabled = false;
            GetComponent<SpriteRenderer>().sprite = offSprite;
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 1.5f;
            Destroy(gameObject, 4);
        }
    }
}
