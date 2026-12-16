using UnityEngine;

// Power-up: Coffee = speed boost, Clock = extra time. Comes back after respawnDelay seconds.
public class PowerUp : MonoBehaviour
{
    public enum PowerUpType { Coffee, Clock }

    public PowerUpType type = PowerUpType.Coffee;
    public float boostDuration = 5f;
    public float boostMultiplier = 1.5f;
    public float extraTime = 10f;
    public float respawnDelay = 15f;

    public GameObject visual;
    public float bobHeight = 0.2f;
    public float bobSpeed = 2f;
    public float spinSpeed = 90f;
    public AudioClip pickupSound;

    Collider trigger;
    Vector3 visualStart;
    bool available = true;
    float respawnTimer;

    void Awake()
    {
        trigger = GetComponent<Collider>();
        visualStart = visual.transform.localPosition;
    }

    void Update()
    {
        if (!available)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
                SetAvailable(true);
            return;
        }
        visual.transform.localPosition = visualStart + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        visual.transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!available || !GameManager.Playing)
            return;
        RobotController robot = other.GetComponentInParent<RobotController>();
        if (robot == null)
            return;

        if (type == PowerUpType.Coffee)
        {
            robot.StartBoost(boostDuration, boostMultiplier);
            GameManager.instance.ShowMessage("Coffee! Speed boost for " + boostDuration.ToString("0") + " s",
                                             HUDController.GoodColor);
        }
        else
        {
            GameManager.instance.AddTime(extraTime);
            GameManager.instance.ShowMessage("Clock! +" + extraTime.ToString("0") + " s", HUDController.GoodColor);
        }
        GameManager.instance.PlaySound(pickupSound);

        SetAvailable(false);
        respawnTimer = respawnDelay;
    }

    void SetAvailable(bool value)
    {
        available = value;
        visual.SetActive(value);
        trigger.enabled = value;
    }
}
