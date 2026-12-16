using UnityEngine;

// An invisible trigger over a path or the plaza.
// The robot drives at full speed while it touches one, and slower on the grass.
public class RoadSurface : MonoBehaviour
{
    void OnTriggerStay(Collider other)
    {
        RobotController robot = other.GetComponentInParent<RobotController>();
        if (robot != null)
            robot.SetOnRoad();
    }
}
