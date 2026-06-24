using UnityEngine;

public class SoftCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Distance")]
    [SerializeField] private float distance = 7f;

    [Header("Height")]
    [SerializeField] private float height = 3f;

    [Header("Smooth")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Look")]
    [SerializeField] private float rotationSpeed = 4f;

    [Header("Freedom")]
    [SerializeField] private float sideFreedom = 2f;

    private Vector3 _velocity;

    private void FixedUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 toCamera =
            (transform.position - target.position).normalized;

        Vector3 desiredDirection =
            Vector3.Lerp(
                toCamera,
                -target.forward,
                0.02f);

        desiredDirection.y = 0f;
        desiredDirection.Normalize();

        Vector3 desiredPosition =
            target.position +
            desiredDirection * distance;

        desiredPosition.y =
            target.position.y + height;

        Vector3 sideOffset =
            transform.right *
            Mathf.Sin(Time.time * 0.5f) *
            sideFreedom;

        desiredPosition += sideOffset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref _velocity,
            1f / moveSpeed);

        Vector3 lookPoint =
            target.position + Vector3.up * 1.5f;

        Quaternion targetRotation =
            Quaternion.LookRotation(
                lookPoint - transform.position);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime);
    }
}