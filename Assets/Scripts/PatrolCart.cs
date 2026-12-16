using UnityEngine;

// Maintenance cart that patrols between waypoints. Touching the robot knocks it back.
[RequireComponent(typeof(Rigidbody))]
public class PatrolCart : MonoBehaviour
{
    public Transform[] waypoints;
    public float speed = 3.5f;              // set by the GameManager for each shift
    public float turnSpeed = 180f;          // degrees per second
    public Transform[] wheels;
    public float wheelRadius = 0.25f;
    public Renderer warningLight;
    public float blinkSpeed = 3f;

    static readonly Color LightOn = new Color(1f, 0.55f, 0.05f);
    static readonly Color LightOff = new Color(0.35f, 0.18f, 0.05f);

    Rigidbody rbody;
    int nextWaypoint;
    float movedThisStep;

    void Awake()
    {
        rbody = GetComponent<Rigidbody>();
        rbody.isKinematic = true;   // moved by code, not pushed by the robot
    }

    void Start()
    {
        if (waypoints.Length < 2)
        {
            Debug.LogWarning(name + ": a cart needs at least 2 waypoints.");
            return;
        }
        Vector3 start = waypoints[0].position;
        start.y = transform.position.y;
        transform.position = start;
        nextWaypoint = 1;
        Vector3 toNext = waypoints[1].position - start;
        toNext.y = 0f;
        if (toNext.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(toNext);
    }

    void FixedUpdate()
    {
        movedThisStep = 0f;
        if (!GameManager.Playing || waypoints.Length < 2)
            return;

        Vector3 target = waypoints[nextWaypoint].position;
        target.y = rbody.position.y;
        Vector3 toTarget = target - rbody.position;
        if (toTarget.magnitude < 0.05f)
        {
            nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
            return;
        }

        // turn first, drive only when almost facing the waypoint
        Quaternion wanted = Quaternion.LookRotation(toTarget);
        Quaternion rotation = Quaternion.RotateTowards(rbody.rotation, wanted, turnSpeed * Time.fixedDeltaTime);
        rbody.MoveRotation(rotation);

        if (Quaternion.Angle(rotation, wanted) < 20f)
        {
            float step = speed * Time.fixedDeltaTime;
            rbody.MovePosition(Vector3.MoveTowards(rbody.position, target, step));
            movedThisStep = Mathf.Min(step, toTarget.magnitude);
        }
    }

    void Update()
    {
        // wheels roll with the distance driven
        float angle = movedThisStep / Time.fixedDeltaTime * Time.deltaTime / wheelRadius * Mathf.Rad2Deg;
        foreach (Transform wheel in wheels)
        {
            if (wheel != null)
                wheel.Rotate(angle, 0f, 0f, Space.Self);
        }

        if (warningLight != null)
        {
            bool on = Mathf.Repeat(Time.time * blinkSpeed, 1f) < 0.5f;
            warningLight.material.color = on ? LightOn : LightOff;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        CheckRobot(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        CheckRobot(collision);
    }

    void CheckRobot(Collision collision)
    {
        RobotController robot = collision.collider.GetComponentInParent<RobotController>();
        if (robot != null)
            robot.HitByCart(transform.position);
    }
}
