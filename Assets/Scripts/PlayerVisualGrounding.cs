using UnityEngine;

public class PlayerVisualGrounding : MonoBehaviour
{
    [SerializeField] Transform visualRoot;
    [SerializeField] float groundPadding = 0.02f;
    [SerializeField] float maxCorrectionPerFrame = 0.12f;
    [SerializeField] float maxTotalLift = 0.5f;

    Vector3 visualRootBaseLocal;
    bool initialized;

    void Awake()
    {
        ResolveVisualRoot();
    }

    void LateUpdate()
    {
        ApplyGrounding();
    }

    public void ResolveVisualRoot()
    {
        if (visualRoot == null)
        {
            visualRoot = transform.Find("root_armature_student");
        }

        if (visualRoot != null)
        {
            visualRootBaseLocal = visualRoot.localPosition;
            initialized = true;
        }
    }

    void ApplyGrounding()
    {
        if (!initialized || visualRoot == null)
        {
            return;
        }

        var minFootY = GetLowestFootBoneY();
        if (float.IsPositiveInfinity(minFootY))
        {
            return;
        }

        var floorY = transform.position.y + groundPadding;
        if (minFootY >= floorY)
        {
            return;
        }

        var totalLift = visualRoot.localPosition.y - visualRootBaseLocal.y;
        if (totalLift >= maxTotalLift)
        {
            return;
        }

        var correction = Mathf.Min(floorY - minFootY, maxCorrectionPerFrame);
        correction = Mathf.Min(correction, maxTotalLift - totalLift);

        if (correction > 0f)
        {
            visualRoot.position += Vector3.up * correction;
        }
    }

    float GetLowestFootBoneY()
    {
        var minY = float.PositiveInfinity;

        foreach (var bone in GetComponentsInChildren<Transform>(true))
        {
            if (!IsLegBone(bone.name))
            {
                continue;
            }

            minY = Mathf.Min(minY, bone.position.y);
        }

        return minY;
    }

    static bool IsLegBone(string boneName)
    {
        return boneName.Contains("DEF-foot")
            || boneName.Contains("DEF-toe")
            || boneName.Contains("DEF-shin");
    }
}
