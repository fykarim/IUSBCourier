using UnityEngine;

// Arrow above the robot that points to the current target pad.
// It is not a child of the robot, so it does not turn with it.
public class TargetArrow : MonoBehaviour
{
    public Transform follow;            // the robot
    public Renderer[] arrowRenderers;
    public float height = 2.4f;
    public float bobAmount = 0.12f;
    public float bobSpeed = 4f;

    Transform target;

    void Awake()
    {
        Hide();
    }

    public void SetTarget(Transform newTarget, Color color)
    {
        target = newTarget;
        foreach (Renderer r in arrowRenderers)
        {
            r.enabled = true;
            r.material.color = color;
        }
    }

    public void Hide()
    {
        target = null;
        foreach (Renderer r in arrowRenderers)
            r.enabled = false;
    }

    void LateUpdate()
    {
        if (follow == null)
            return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        transform.position = follow.position + Vector3.up * (height + bob);

        if (target != null)
        {
            Vector3 direction = target.position - follow.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}
