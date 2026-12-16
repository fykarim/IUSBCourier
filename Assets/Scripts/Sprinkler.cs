using UnityEngine;

// A lawn sprinkler that turns on and off on a timer.
// While it is on, the robot moves at half speed inside the wet area.
public class Sprinkler : MonoBehaviour
{
    public float onTime = 3f;
    public float offTime = 3f;
    public float startDelay = 0f;           // so the sprinklers are not all in sync
    public ParticleSystem water;
    public GameObject wetZone;
    public Transform head;
    public float headSpinSpeed = 240f;
    public float slowDuration = 0.25f;

    public bool IsOn { get; private set; }
    float timer;

    void Start()
    {
        SetOn(false);
        timer = offTime + startDelay;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            SetOn(!IsOn);
            timer = IsOn ? onTime : offTime;
        }
        if (IsOn && head != null)
            head.Rotate(0f, headSpinSpeed * Time.deltaTime, 0f);
    }

    void SetOn(bool on)
    {
        IsOn = on;
        if (water != null)
        {
            if (on) water.Play();
            else water.Stop();
        }
        if (wetZone != null)
            wetZone.SetActive(on);
    }

    void OnTriggerStay(Collider other)
    {
        if (!IsOn)
            return;
        RobotController robot = other.GetComponentInParent<RobotController>();
        if (robot != null)
            robot.SetSlowed(slowDuration);
    }
}
