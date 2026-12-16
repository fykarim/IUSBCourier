using UnityEngine;
using UnityEngine.InputSystem;

// Camera that follows behind the robot.
// C switches between the chase view and an overview; scroll or Z/X zooms.
public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Chase view")]
    public float chaseDistance = 7f;
    public float chaseHeight = 3.5f;

    [Header("Overview")]
    public float overviewDistance = 9f;
    public float overviewHeight = 20f;

    [Header("Zoom")]
    public float minZoom = 0.6f;
    public float maxZoom = 1.8f;
    public float scrollZoomStep = 0.04f;
    public float keyZoomSpeed = 1f;

    [Header("Movement")]
    public float followSmoothness = 6f;
    public float lookHeight = 1f;
    public float wallPadding = 0.3f;

    CourierInputs inputActions;
    bool overview = false;
    float zoom = 1f;

    void Awake()
    {
        inputActions = new CourierInputs();
    }

    void OnEnable()
    {
        inputActions.Player.Enable();
        inputActions.Player.switchCamera.performed += OnSwitchCamera;
    }

    void OnDisable()
    {
        inputActions.Player.switchCamera.performed -= OnSwitchCamera;
        inputActions.Player.Disable();
    }

    void OnDestroy()
    {
        inputActions.Dispose();
    }

    void Start()
    {
        if (target != null)
        {
            transform.position = DesiredPosition();
            transform.LookAt(LookPoint());
        }
    }

    void OnSwitchCamera(InputAction.CallbackContext context)
    {
        if (Time.timeScale > 0f)
            overview = !overview;
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        ReadZoom();

        // frame-rate independent smoothing
        float t = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime);
        Vector3 position = Vector3.Lerp(transform.position, DesiredPosition(), t);
        transform.position = KeepInFrontOfWalls(position);
        transform.LookAt(LookPoint());
    }

    void ReadZoom()
    {
        // scroll up / Z = closer, scroll down / X = farther
        float scroll = inputActions.Player.zoom.ReadValue<float>();
        if (scroll != 0f)
            zoom -= Mathf.Clamp(scroll, -1f, 1f) * scrollZoomStep;

        float keys = inputActions.Player.zoomKeys.ReadValue<float>();
        zoom -= keys * keyZoomSpeed * Time.deltaTime;

        zoom = Mathf.Clamp(zoom, minZoom, maxZoom);
    }

    Vector3 LookPoint()
    {
        return target.position + Vector3.up * lookHeight;
    }

    Vector3 DesiredPosition()
    {
        Vector3 back = target.forward;
        back.y = 0f;
        if (back.sqrMagnitude < 0.001f)
            back = Vector3.forward;
        back.Normalize();

        float distance = (overview ? overviewDistance : chaseDistance) * zoom;
        float height = (overview ? overviewHeight : chaseHeight) * zoom;
        return target.position - back * distance + Vector3.up * height;
    }

    // If a wall or tree is between the robot and the camera, move the camera in front of it.
    Vector3 KeepInFrontOfWalls(Vector3 cameraPosition)
    {
        Vector3 from = LookPoint();
        Vector3 toCamera = cameraPosition - from;
        float distance = toCamera.magnitude;
        if (distance < 0.01f)
            return cameraPosition;

        RaycastHit[] hits = Physics.RaycastAll(from, toCamera / distance, distance,
                                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float closest = distance;
        Vector3 result = cameraPosition;
        foreach (RaycastHit hit in hits)
        {
            if (hit.rigidbody != null)
                continue;   // skip the robot and the carts
            if (hit.distance < closest)
            {
                closest = hit.distance;
                result = hit.point + hit.normal * wallPadding;
            }
        }
        return result;
    }
}
