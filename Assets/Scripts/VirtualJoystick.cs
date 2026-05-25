using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [SerializeField] RectTransform background;
    [SerializeField] RectTransform handle;
    [SerializeField] float handleRange = 80f;
    [SerializeField] ThirdPersonMover mover;

    Vector2 input;
    Canvas canvas;
    Camera uiCamera;

    public Vector2 InputVector => input;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        ResolveMover();
    }

    void Start()
    {
        ResolveMover();
    }

    void ResolveMover()
    {
        if (mover != null)
        {
            return;
        }

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            mover = player.GetComponent<ThirdPersonMover>();
        }
    }

    public void SetMover(ThirdPersonMover targetMover)
    {
        mover = targetMover;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (mover == null)
        {
            ResolveMover();
        }

        if (background == null || handle == null)
        {
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background,
            eventData.position,
            uiCamera,
            out Vector2 localPoint);

        Vector2 clamped = Vector2.ClampMagnitude(localPoint, handleRange);
        handle.anchoredPosition = clamped;
        input = clamped / handleRange;

        if (mover != null)
        {
            mover.SetMoveInput(input);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        input = Vector2.zero;

        if (handle != null)
        {
            handle.anchoredPosition = Vector2.zero;
        }

        if (mover != null)
        {
            mover.SetMoveInput(Vector2.zero);
        }
    }
}
