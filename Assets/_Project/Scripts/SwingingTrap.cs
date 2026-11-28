
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SwingingTrap : MonoBehaviour
{
    [Header("Swing Settings")]
    [SerializeField] private float maxAngle = 45f;
    [SerializeField] private float speed = 0.5f;
    [SerializeField] private float phaseOffset = 0f;

    private Rigidbody2D rb;
    private float initialAngle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        initialAngle = rb.rotation;
    }

    private void FixedUpdate()
    {
        float time = Time.fixedTime;

        float swing = Mathf.Sin(
            time * speed * Mathf.PI * 2f + phaseOffset
        );

        float targetAngle = initialAngle + swing * maxAngle;

        rb.MoveRotation(targetAngle);
    }
}