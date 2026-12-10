using UnityEngine;
using PixelAdventure.Monetization;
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
        [SerializeField] private bool pingPong = false;

        [Header("Movement warning")]
        [SerializeField] private bool waitForPlayerReady;
        [SerializeField, Min(0)] private float movementDelay;
        [SerializeField] private GameObject movementWarning;
        private PlayerController levelPlayer;
        private float movementElapsed;
        private bool movementStarted;

        private int currentIndex = 0;
        private int moveDirection = 1;
        private void Awake()
        {
            if (movementWarning != null) movementWarning.SetActive(false);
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
            if (CanAdvanceMovement()) Moving();
            if (rotationSpeed != 0)
                transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null)
                player.DieFrom(JumpberryRunTelemetry.HazardId(transform));
        }

        private void OnTriggerStay2D(Collider2D other) => OnTriggerEnter2D(other);

        private bool CanAdvanceMovement()
        {
            if ((!canFall && !canMove) || pos == null || pos.Length == 0) return false;
            if (waitForPlayerReady)
            {
                if (levelPlayer == null) levelPlayer = FindFirstObjectByType<PlayerController>();
                if (levelPlayer == null || !levelPlayer.IsReady) return false;
            }
            if (!movementStarted)
            {
                movementElapsed += Time.deltaTime;
                bool waiting = movementElapsed < movementDelay;
                if (movementWarning != null) movementWarning.SetActive(waiting);
                if (waiting) return false;
                movementStarted = true;
            }
            return true;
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
                    if (pingPong && pos.Length > 1)
                    {
                        if (currentIndex == pos.Length - 1) moveDirection = -1;
                        else if (currentIndex == 0) moveDirection = 1;
                        currentIndex += moveDirection;
                    }
                    else currentIndex++;

                    if (currentIndex < pos.Length)
                    {
                        target = pos[currentIndex];
                    }
                }
            }
        }

        public void SetCanFall(bool value)
        {
            if (value && !canFall)
            {
                movementElapsed = 0;
                movementStarted = false;
            }
            this.canFall = value;
        }
    }
}
