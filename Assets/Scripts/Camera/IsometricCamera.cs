
using UnityEngine;

public class IsometricCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Camera Settings")]
    public Vector3 offset = new Vector3(8f, 10f, -8f);
    public float smoothTime = 0.15f;
    public float lookHeight = 1f;

    private Vector3 velocity;
    private float groundHeight;

    void Start()
    {
        if (target != null)
        {
            groundHeight = target.position.y;

            Vector3 focus = new Vector3(
                target.position.x,
                groundHeight,
                target.position.z
            );

            transform.position = focus + offset;

            transform.rotation = Quaternion.LookRotation(
                Vector3.up * lookHeight - offset
            );
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 focus = new Vector3(
            target.position.x,
            groundHeight,
            target.position.z
        );

        Vector3 desiredPosition = focus + offset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            smoothTime
        );
    }
}
