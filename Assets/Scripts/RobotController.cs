using UnityEngine;
using UnityEngine.EventSystems;

// Drives the robot with the keyboard (WASD/arrows) or the mouse (hold the button to
// drive toward the pointer). Also handles grass, boost, slow-down and cart knockback.
[RequireComponent(typeof(Rigidbody))]
public class RobotController : MonoBehaviour
{
    [Header("Driving")]
    public float maxSpeed = 7f;
    public float reverseSpeed = 3.5f;
    public float acceleration = 12f;
    public float braking = 18f;
    public float turnSpeed = 150f;          // degrees per second

    [Header("Grass, boost, slow-down and crashes")]
    public float grassMultiplier = 0.75f;   // speed on the grass (paths and plaza are full speed)
    public float slowMultiplier = 0.5f;     // speed in sprinkler water
    public float knockbackSpeed = 7f;
    public float knockbackTime = 0.4f;
    public float invulnerableTime = 1.5f;

    [Header("Mouse driving")]
    public float mouseStopDistance = 1.5f;  // stop when the pointer is this close to the robot
    public float mouseFullTurnAngle = 30f;  // turn at full speed when the target is this many degrees off
    public float mouseDriveAngle = 70f;     // drive forward only when the target is within this angle

    [Header("Parts")]
    public Transform carryPoint;
    public Transform[] wheels;
    public float wheelRadius = 0.22f;
    public Renderer[] flashRenderers;
    public AudioClip crashSound;
    public AudioClip bumpSound;

    Rigidbody rbody;
    Animator anim;
    CourierInputs inputActions;
    Vector2 moveInput;
    Camera mainCamera;
    bool mouseDriveAllowed;
    float currentSpeed;
    float boostTimer;
    float boostMultiplier = 1f;
    float slowTimer;
    float roadTimer;
    float knockbackTimer;
    float invulnerableTimer;
    Vector3 startPosition;
    Quaternion startRotation;

    public float BoostTimeLeft { get { return boostTimer; } }
    public bool IsSlowed { get { return slowTimer > 0f; } }
    public bool OnGrass { get { return roadTimer <= 0f; } }

    void Awake()
    {
        rbody = GetComponent<Rigidbody>();
        rbody.sleepThreshold = 0f;          // keep trigger checks working when standing still
        anim = GetComponent<Animator>();
        inputActions = new CourierInputs();
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    void OnEnable()
    {
        inputActions.Player.Enable();
    }

    void OnDisable()
    {
        inputActions.Player.Disable();
    }

    void OnDestroy()
    {
        inputActions.Dispose();
    }

    void Update()
    {
        moveInput = inputActions.Player.move.ReadValue<Vector2>();
        UpdateMouseDriving();

        if (boostTimer > 0f) boostTimer -= Time.deltaTime;
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;
        UpdateFlash();
        TurnWheels();

        if (anim != null)
            anim.SetBool("isDriving", Mathf.Abs(currentSpeed) > 0.3f);

        // safety net if the robot falls off the map
        if (transform.position.y < -5f)
        {
            rbody.position = startPosition;
            rbody.rotation = startRotation;
            rbody.linearVelocity = Vector3.zero;
            currentSpeed = 0f;
        }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (roadTimer > 0f) roadTimer -= dt;

        if (knockbackTimer > 0f)
        {
            // the knockback velocity was set in HitByCart; let physics move the robot
            knockbackTimer -= dt;
            rbody.angularVelocity = Vector3.zero;
            return;
        }

        float targetSpeed = 0f;
        float turnInput = 0f;
        if (GameManager.Playing)
        {
            if (moveInput.y >= 0f)
                targetSpeed = moveInput.y * maxSpeed;
            else
                targetSpeed = moveInput.y * reverseSpeed;
            targetSpeed *= SpeedMultiplier();
            turnInput = moveInput.x;
        }

        // speed up smoothly, and stop a little faster than we speed up
        float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : braking;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * dt);

        if (turnInput != 0f)
        {
            Quaternion turn = Quaternion.Euler(0f, turnInput * turnSpeed * dt, 0f);
            rbody.MoveRotation(rbody.rotation * turn);
        }

        // keep the vertical velocity so gravity still works
        Vector3 velocity = transform.forward * currentSpeed;
        velocity.y = rbody.linearVelocity.y;
        rbody.linearVelocity = velocity;
        rbody.angularVelocity = Vector3.zero;   // bumping into things should not spin the robot
    }

    void UpdateMouseDriving()
    {
        // a click that starts on a button (pause panel) must not drive the robot
        if (inputActions.Player.mouseDrive.WasPressedThisFrame())
            mouseDriveAllowed = !PointerOverUI();
        if (!inputActions.Player.mouseDrive.IsPressed())
            mouseDriveAllowed = false;

        // keyboard first; the mouse is used only when no driving key is pressed
        if (mouseDriveAllowed && moveInput.sqrMagnitude < 0.01f)
            moveInput = MouseDriveInput();
    }

    // Turns the pointer position into the same kind of input as the keys:
    // x = turn (-1 left .. 1 right), y = forward (0 or 1).
    Vector2 MouseDriveInput()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
        if (mainCamera == null)
            return Vector2.zero;

        // find the point on the ground under the pointer
        Vector2 pointer = inputActions.Player.pointer.ReadValue<Vector2>();
        Ray ray = mainCamera.ScreenPointToRay(pointer);
        Plane ground = new Plane(Vector3.up, transform.position);
        Vector3 target;
        float hitDistance;
        if (ground.Raycast(ray, out hitDistance))
            target = ray.GetPoint(hitDistance);
        else
            target = transform.position + new Vector3(ray.direction.x, 0f, ray.direction.z) * 50f;  // pointer above the horizon

        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        if (toTarget.magnitude < mouseStopDistance)
            return Vector2.zero;

        // turn toward the target; drive only when it is roughly in front
        float angle = Vector3.SignedAngle(transform.forward, toTarget, Vector3.up);
        float turn = Mathf.Clamp(angle / mouseFullTurnAngle, -1f, 1f);
        float forward = Mathf.Abs(angle) < mouseDriveAngle ? 1f : 0f;
        return new Vector2(turn, forward);
    }

    static bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    // water and grass do not add up: in water the robot is at half speed, wet grass or not
    float SpeedMultiplier()
    {
        float m = 1f;
        if (slowTimer > 0f) m = slowMultiplier;
        else if (OnGrass) m = grassMultiplier;
        if (boostTimer > 0f) m *= boostMultiplier;
        return m;
    }

    void TurnWheels()
    {
        // distance travelled this frame / radius = angle in radians
        float angle = currentSpeed * Time.deltaTime / wheelRadius * Mathf.Rad2Deg;
        foreach (Transform wheel in wheels)
        {
            if (wheel != null)
                wheel.Rotate(angle, 0f, 0f, Space.Self);
        }
    }

    // blink the robot while it cannot be hit again
    void UpdateFlash()
    {
        if (invulnerableTimer <= 0f)
            return;
        invulnerableTimer -= Time.deltaTime;
        bool visible = invulnerableTimer <= 0f || Mathf.Repeat(invulnerableTimer * 10f, 1f) > 0.5f;
        foreach (Renderer r in flashRenderers)
        {
            if (r != null)
                r.enabled = visible;
        }
    }

    public void StartBoost(float duration, float multiplier)
    {
        boostTimer = duration;
        boostMultiplier = multiplier;
    }

    // called by a sprinkler while the robot is in the water
    public void SetSlowed(float duration)
    {
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    // called by a RoadSurface while the robot is on a path or the plaza
    public void SetOnRoad()
    {
        roadTimer = 0.1f;
    }

    public void Celebrate()
    {
        if (anim != null)
            anim.SetTrigger("celebrate");
    }

    public void HitByCart(Vector3 cartPosition)
    {
        if (invulnerableTimer > 0f || !GameManager.Playing)
            return;

        invulnerableTimer = invulnerableTime;
        knockbackTimer = knockbackTime;
        currentSpeed = 0f;

        // push the robot away from the cart and a little up
        Vector3 away = transform.position - cartPosition;
        away.y = 0f;
        if (away.sqrMagnitude < 0.001f)
            away = -transform.forward;
        rbody.linearVelocity = away.normalized * knockbackSpeed + Vector3.up * 2f;

        GameManager.instance.PlaySound(crashSound);
        GameManager.instance.OnRobotCrashed();
    }

    // bumping into a building or a tree slows the robot down
    void OnCollisionEnter(Collision collision)
    {
        if (collision.rigidbody != null || !GameManager.Playing || collision.contactCount == 0)
            return;     // carts are handled by PatrolCart; the ground is skipped below
        if (Mathf.Abs(currentSpeed) > 3f && collision.GetContact(0).normal.y < 0.5f)
        {
            currentSpeed *= 0.3f;
            GameManager.instance.PlaySound(bumpSound);
        }
    }
}
