using UnityEngine;

[RequireComponent(typeof(ThirdPersonMover))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] RuntimeAnimatorController controller;
    [SerializeField] float dampTime = 0.1f;

    static readonly int SpeedHash = Animator.StringToHash("Speed");

    ThirdPersonMover mover;

    void Awake()
    {
        mover = GetComponent<ThirdPersonMover>();
        EnsureGrounding();
        ResolveAnimator();
    }

    void EnsureGrounding()
    {
        var grounding = GetComponent<PlayerVisualGrounding>();
        if (grounding == null)
        {
            grounding = gameObject.AddComponent<PlayerVisualGrounding>();
        }

        grounding.ResolveVisualRoot();
    }

    void Start()
    {
        ResolveAnimator();
    }

    void ResolveAnimator()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        if (animator == null)
        {
            return;
        }

        var resolvedController = controller;
        if (resolvedController == null)
        {
            resolvedController = Resources.Load<RuntimeAnimatorController>("ChibiPlayer");
        }

        if (animator.runtimeAnimatorController == null && resolvedController != null)
        {
            animator.runtimeAnimatorController = resolvedController;
        }
    }

    bool IsReady()
    {
        return animator != null
            && animator.isActiveAndEnabled
            && animator.runtimeAnimatorController != null;
    }

    void Update()
    {
        if (!IsReady() || mover == null)
        {
            return;
        }

        animator.SetFloat(SpeedHash, mover.AnimationBlendSpeed, dampTime, Time.deltaTime);
    }
}
