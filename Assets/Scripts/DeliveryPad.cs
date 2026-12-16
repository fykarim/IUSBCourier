using UnityEngine;

// Delivery pad in front of a building. Glows yellow for a pickup and green
// for a drop-off, and tells the DeliveryManager when the robot is on it.
public class DeliveryPad : MonoBehaviour
{
    public enum Highlight { None, Pickup, Dropoff }

    public string locationName = "Library";
    public DeliveryManager manager;
    public Renderer ring;
    public GameObject beam;
    public Transform packageSpot;

    public static readonly Color IdleColor = new Color(0.55f, 0.58f, 0.62f);
    public static readonly Color PickupColor = new Color(1f, 0.80f, 0.15f);
    public static readonly Color DropoffColor = new Color(0.25f, 0.95f, 0.45f);

    public float pulseSpeed = 4f;
    public float pulseAmount = 0.08f;

    Highlight highlight = Highlight.None;
    Vector3 ringScale;
    Renderer beamRenderer;

    void Awake()
    {
        ringScale = ring.transform.localScale;
        if (beam != null)
            beamRenderer = beam.GetComponent<Renderer>();
        SetHighlight(Highlight.None);
    }

    public void SetHighlight(Highlight value)
    {
        highlight = value;
        Color color = IdleColor;
        if (value == Highlight.Pickup) color = PickupColor;
        else if (value == Highlight.Dropoff) color = DropoffColor;

        ring.material.color = color;
        if (beam != null)
        {
            beam.SetActive(value != Highlight.None);
            if (beamRenderer != null)
                beamRenderer.material.color = new Color(color.r, color.g, color.b, 0.35f);
        }
        if (value == Highlight.None)
            ring.transform.localScale = ringScale;
    }

    void Update()
    {
        if (highlight == Highlight.None)
            return;
        float s = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        ring.transform.localScale = new Vector3(ringScale.x * s, ringScale.y, ringScale.z * s);
    }

    // OnTriggerStay (not Enter) so it also works if the robot is already on the pad.
    void OnTriggerStay(Collider other)
    {
        if (manager == null)
            return;
        RobotController robot = other.GetComponentInParent<RobotController>();
        if (robot != null)
            manager.OnRobotOnPad(this);
    }
}
