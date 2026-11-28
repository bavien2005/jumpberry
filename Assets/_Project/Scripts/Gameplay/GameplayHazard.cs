using UnityEngine;
using static UnityEngine.GraphicsBuffer;

namespace PixelAdventure.Gameplay
{
    public sealed class GameplayHazard : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed , moveSpeed;

        [SerializeField] private GameObject[] position;
        [SerializeField] private bool canFall;
        public void Configure(float speed) => rotationSpeed = speed;
        Vector3[] pos ;
        Vector3 target;
        [SerializeField]  private bool canMove = false;

        private int currentIndex = 0;
        private void Awake()
        {
            if (position != null && position.Length > 0)
            {
                pos = new Vector3[position.Length];
                for (int i = 0; i < position.Length; i++)
                {
                    pos[i] = position[i].transform.position;
                }
                target = pos[0];
            }
        }
        private void Update()
        {
            Moving();
            if (rotationSpeed != 0)
                transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null)
                player.Die();
        }

        private void Moving()
        {

            if (canFall)
            {
                transform.position = Vector3.MoveTowards(transform.position, pos[0]
                    , moveSpeed * Time.deltaTime);
                if(transform.position == pos[0])
                {
                   gameObject.SetActive(false);
                }

            }
            else if (canMove && currentIndex < pos.Length)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    target,
                    moveSpeed * Time.deltaTime
                );

                if (transform.position == target)
                {
                    currentIndex++;

                    if (currentIndex < pos.Length)
                    {
                        target = pos[currentIndex];
                    }
                }
            }
        }

        public void SetCanFall(bool value)
        {
            this.canFall = value;
        }
    }
}
