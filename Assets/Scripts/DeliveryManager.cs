using UnityEngine;

// Creates delivery jobs (pick up at one pad, deliver to another) and checks
// pickups and deliveries. Only one job is active at a time.
public class DeliveryManager : MonoBehaviour
{
    enum JobState { None, GoToPickup, Carrying, WaitingForNextJob }

    public DeliveryPad[] pads;
    public DeliveryPad firstPickupPad;      // the Mailroom: the first job starts there
    public RobotController robot;
    public Package standardPackagePrefab;
    public Package fragilePackagePrefab;
    public TargetArrow arrow;
    public HUDController hud;
    public ParticleSystem deliveryEffect;

    [Header("Rules")]
    public int standardPoints = 10;
    public int fragilePoints = 25;
    public float bonusWindow = 20f;         // seconds: faster deliveries give bonus points
    public float minJobDistance = 20f;      // pickup and drop-off are at least this far apart
    public float nextJobDelay = 1f;

    [Header("Sounds")]
    public AudioClip newJobSound;
    public AudioClip pickupSound;
    public AudioClip deliverSound;
    public AudioClip breakSound;

    static readonly string[] standardItems = { "Exam papers", "Library books", "Coffee order", "Lab notes", "Mail bag" };
    static readonly string[] fragileItems = { "Lab samples", "Glass beakers", "Science project" };

    JobState jobState = JobState.None;
    DeliveryPad pickupPad;
    DeliveryPad dropPad;
    DeliveryPad lastPad;
    Package package;
    float pickupTime;
    float waitTimer;
    float fragileChance;
    bool firstJob;

    public void BeginLevel(float chanceOfFragile)
    {
        fragileChance = chanceOfFragile;
        firstJob = true;
        lastPad = null;
        foreach (DeliveryPad pad in pads)
            pad.SetHighlight(DeliveryPad.Highlight.None);
        CreateJob();
    }

    public void StopJobs()
    {
        jobState = JobState.None;
        foreach (DeliveryPad pad in pads)
            pad.SetHighlight(DeliveryPad.Highlight.None);
        arrow.Hide();
        hud.SetJob("");
    }

    void CreateJob()
    {
        // pickup: the Mailroom for the first job, then any pad except the last one used
        if (firstJob && firstPickupPad != null)
            pickupPad = firstPickupPad;
        else
            pickupPad = RandomPad(null, lastPad, 0f);
        firstJob = false;

        dropPad = RandomPad(pickupPad, null, minJobDistance);

        bool fragile = Random.value < fragileChance;
        Package prefab = fragile ? fragilePackagePrefab : standardPackagePrefab;
        package = Instantiate(prefab);
        package.type = fragile ? Package.PackageType.Fragile : Package.PackageType.Standard;
        package.points = fragile ? fragilePoints : standardPoints;
        string[] names = fragile ? fragileItems : standardItems;
        package.itemName = names[Random.Range(0, names.Length)];
        package.PlaceAt(pickupPad.packageSpot.position);

        pickupPad.SetHighlight(DeliveryPad.Highlight.Pickup);
        arrow.SetTarget(pickupPad.transform, DeliveryPad.PickupColor);
        jobState = JobState.GoToPickup;
        GameManager.instance.PlaySound(newJobSound);
    }

    // Random pad that is not notThis or avoid and at least minDistance from notThis.
    DeliveryPad RandomPad(DeliveryPad notThis, DeliveryPad avoid, float minDistance)
    {
        for (int tries = 0; tries < 30; tries++)
        {
            DeliveryPad pad = pads[Random.Range(0, pads.Length)];
            if (pad == notThis || pad == avoid)
                continue;
            if (notThis != null && Vector3.Distance(pad.transform.position, notThis.transform.position) < minDistance)
                continue;
            return pad;
        }
        foreach (DeliveryPad pad in pads)
        {
            if (pad != notThis && pad != avoid)
                return pad;
        }
        return pads[0];
    }

    void Update()
    {
        if (jobState == JobState.WaitingForNextJob)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f && GameManager.Playing)
                CreateJob();
        }
        UpdateJobText();
    }

    public void OnRobotOnPad(DeliveryPad pad)
    {
        if (!GameManager.Playing)
            return;
        if (jobState == JobState.GoToPickup && pad == pickupPad)
            PickUp();
        else if (jobState == JobState.Carrying && pad == dropPad)
            Deliver();
    }

    void PickUp()
    {
        package.AttachTo(robot.carryPoint);
        pickupTime = Time.time;
        pickupPad.SetHighlight(DeliveryPad.Highlight.None);
        dropPad.SetHighlight(DeliveryPad.Highlight.Dropoff);
        arrow.SetTarget(dropPad.transform, DeliveryPad.DropoffColor);
        jobState = JobState.Carrying;

        GameManager.instance.PlaySound(pickupSound);
        if (package.type == Package.PackageType.Fragile)
            GameManager.instance.ShowMessage("Fragile! Avoid the carts.", HUDController.WarningColor);
        else
            GameManager.instance.ShowMessage("Picked up: " + package.itemName, HUDController.InfoColor);
    }

    void Deliver()
    {
        float seconds = Time.time - pickupTime;
        int bonus = Mathf.Max(0, Mathf.RoundToInt(bonusWindow - seconds));
        int points = package.points + bonus;

        Destroy(package.gameObject);
        package = null;
        dropPad.SetHighlight(DeliveryPad.Highlight.None);
        arrow.Hide();
        lastPad = dropPad;
        jobState = JobState.WaitingForNextJob;
        waitTimer = nextJobDelay;

        if (deliveryEffect != null)
        {
            deliveryEffect.transform.position = dropPad.transform.position + Vector3.up * 0.5f;
            deliveryEffect.Play();
        }
        robot.Celebrate();
        GameManager.instance.PlaySound(deliverSound);
        GameManager.instance.ShowMessage("Delivered! +" + points +
                                         (bonus > 0 ? "  (speed bonus +" + bonus + ")" : ""),
                                         HUDController.GoodColor);
        GameManager.instance.AddDelivery(points);
    }

    public void OnRobotCrashed()
    {
        if (jobState != JobState.Carrying || package == null || package.type != Package.PackageType.Fragile)
            return;

        package.Break(robot.GetComponent<Collider>());
        package = null;
        dropPad.SetHighlight(DeliveryPad.Highlight.None);
        arrow.Hide();
        lastPad = dropPad;
        jobState = JobState.WaitingForNextJob;
        waitTimer = nextJobDelay + 0.5f;
        GameManager.instance.PlaySound(breakSound);
        GameManager.instance.ShowMessage("The fragile package broke! New job coming...", HUDController.BadColor);
    }

    void UpdateJobText()
    {
        string text = "";
        if (jobState == JobState.GoToPickup)
        {
            text = "PICK UP: " + package.itemName + " at the " + pickupPad.locationName +
                   " (" + DistanceTo(pickupPad) + " m)\nDeliver to: " + dropPad.locationName;
            if (package.type == Package.PackageType.Fragile)
                text += "   <color=#FF6B5A>FRAGILE</color>";
        }
        else if (jobState == JobState.Carrying)
        {
            int bonus = Mathf.Max(0, Mathf.RoundToInt(bonusWindow - (Time.time - pickupTime)));
            text = "DELIVER: " + package.itemName + " to the " + dropPad.locationName +
                   " (" + DistanceTo(dropPad) + " m)\nSpeed bonus: +" + bonus;
            if (package.type == Package.PackageType.Fragile)
                text += "   <color=#FF6B5A>FRAGILE</color>";
        }
        else if (jobState == JobState.WaitingForNextJob)
        {
            text = "Next job coming...";
        }
        hud.SetJob(text);
    }

    int DistanceTo(DeliveryPad pad)
    {
        Vector3 d = pad.transform.position - robot.transform.position;
        d.y = 0f;
        return Mathf.RoundToInt(d.magnitude);
    }
}
