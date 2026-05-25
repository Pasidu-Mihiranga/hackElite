using UnityEngine;
using UnityEngine.EventSystems;

public class CameraSwipeInput : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    [SerializeField] ThirdPersonCameraFollow cameraFollow;
    [SerializeField] RectTransform joystickExclusion;
    [SerializeField] float yawDegreesPerPixel = 0.2f;
    [SerializeField] float pitchDegreesPerPixel = 0.12f;
    [SerializeField] bool invertPitch;

    Canvas canvas;
    Camera uiCamera;

    public void SetCameraFollow(ThirdPersonCameraFollow follow)
    {
        cameraFollow = follow;
    }

    public void SetJoystickExclusion(RectTransform exclusion)
    {
        joystickExclusion = exclusion;
    }

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        ResolveCameraFollow();
    }

    void Start()
    {
        ResolveCameraFollow();
    }

    void ResolveCameraFollow()
    {
        if (cameraFollow != null && cameraFollow.HasTarget)
        {
            return;
        }

        var mainCamera = Camera.main;
        if (mainCamera != null)
        {
            var mainFollow = mainCamera.GetComponent<ThirdPersonCameraFollow>();
            if (mainFollow != null && mainFollow.HasTarget)
            {
                cameraFollow = mainFollow;
                return;
            }
        }

        var allFollows = FindObjectsByType<ThirdPersonCameraFollow>(FindObjectsSortMode.None);
        foreach (var follow in allFollows)
        {
            if (follow != null && follow.HasTarget)
            {
                cameraFollow = follow;
                return;
            }
        }

        if (mainCamera != null)
        {
            cameraFollow = mainCamera.GetComponent<ThirdPersonCameraFollow>();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (cameraFollow == null)
        {
            ResolveCameraFollow();
        }

        if (cameraFollow == null || !cameraFollow.HasTarget || IsPointerOverJoystick(eventData))
        {
            return;
        }

        float pitchDelta = -eventData.delta.y * pitchDegreesPerPixel;
        if (invertPitch)
        {
            pitchDelta = -pitchDelta;
        }

        cameraFollow.AddOrbitDelta(eventData.delta.x * yawDegreesPerPixel, pitchDelta);
    }

    bool IsPointerOverJoystick(PointerEventData eventData)
    {
        if (joystickExclusion == null)
        {
            return false;
        }

        return RectTransformUtility.RectangleContainsScreenPoint(
            joystickExclusion,
            eventData.position,
            uiCamera);
    }
}
