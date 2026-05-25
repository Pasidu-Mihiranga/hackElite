using UnityEngine;

public class ThirdPersonCameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float distance = 5f;
    [SerializeField] float heightOffset = 2.5f;
    [SerializeField] float lookHeight = 1.2f;
    [SerializeField] float minPitch = -15f;
    [SerializeField] float maxPitch = 55f;
    [SerializeField] float followSmooth = 8f;
    [SerializeField] float rotationSmooth = 12f;

    float yaw;
    float pitch = 15f;

    public bool HasTarget => target != null;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void AddOrbitDelta(float yawDelta, float pitchDelta)
    {
        yaw += yawDelta;
        pitch = Mathf.Clamp(pitch + pitchDelta, minPitch, maxPitch);
    }

    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 lookTarget = target.position + Vector3.up * lookHeight;
        Vector3 desiredPosition = target.position
            + Vector3.up * heightOffset
            + Quaternion.Euler(pitch, yaw, 0f) * (Vector3.back * distance);

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSmooth * Time.deltaTime);

        Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            rotationSmooth * Time.deltaTime);
    }
}
