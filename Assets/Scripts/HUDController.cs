using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// On-screen interface: shift, deliveries, timer, score, job, messages, countdown
// and the pause/end panel. The panel buttons call the GameManager.
public class HUDController : MonoBehaviour
{
    public static readonly Color InfoColor = new Color(0.55f, 0.85f, 1f);
    public static readonly Color GoodColor = new Color(0.45f, 1f, 0.55f);
    public static readonly Color WarningColor = new Color(1f, 0.75f, 0.25f);
    public static readonly Color BadColor = new Color(1f, 0.42f, 0.35f);

    [Header("Top bar")]
    public Text levelText;
    public Text deliveriesText;
    public Text timerText;
    public Text scoreText;

    [Header("Bottom")]
    public Text jobText;
    public Text statusText;

    [Header("Center")]
    public Text messageText;
    public Text countdownText;

    [Header("Panel")]
    public GameObject panel;
    public Text panelTitle;
    public Text panelBody;
    public Button primaryButton;
    public Button secondaryButton;
    public Text primaryLabel;
    public Text secondaryLabel;

    public RobotController robot;

    static readonly Color TimerNormal = Color.white;
    static readonly Color TimerWarning = new Color(1f, 0.35f, 0.3f);

    float messageTimer;
    float messagePop;
    float countdownTimer;
    float timerPulse;

    void Update()
    {
        // unscaled time: the messages still fade while the game is paused
        float dt = Time.unscaledDeltaTime;

        if (messageTimer > 0f)
        {
            messageTimer -= dt;
            if (messageTimer <= 0f)
                messageText.gameObject.SetActive(false);
        }
        if (messagePop > 0f)
        {
            messagePop -= dt;
            float s = 1f + 0.25f * Mathf.Clamp01(messagePop / 0.2f);
            messageText.transform.localScale = new Vector3(s, s, 1f);
        }

        if (countdownTimer > 0f)
        {
            countdownTimer -= dt;
            float s = 1f + 0.5f * Mathf.Clamp01(countdownTimer - 0.5f);
            countdownText.transform.localScale = new Vector3(s, s, 1f);
            if (countdownTimer <= 0f)
                countdownText.gameObject.SetActive(false);
        }

        if (timerPulse > 0f)
        {
            timerPulse -= dt;
            float s = 1f + 0.3f * Mathf.Clamp01(timerPulse / 0.3f);
            timerText.transform.localScale = new Vector3(s, s, 1f);
        }

        UpdateStatus();
    }

    void UpdateStatus()
    {
        string text = "";
        if (robot != null)
        {
            if (robot.BoostTimeLeft > 0f)
                text = "<color=#7DFF8C>Coffee boost " + robot.BoostTimeLeft.ToString("0.0") + " s</color>";
            if (robot.IsSlowed)
                text += (text.Length > 0 ? "     " : "") + "<color=#7CC8FF>Wet! Slowed down</color>";
        }
        statusText.text = text;
    }

    public void SetLevel(int number, int total, string shiftName)
    {
        levelText.text = "SHIFT " + number + "/" + total + "  " + shiftName.ToUpper();
    }

    public void SetDeliveries(int done, int needed)
    {
        deliveriesText.text = "Deliveries: " + done + " / " + needed;
    }

    public void SetTimer(float seconds, bool warning)
    {
        int total = Mathf.CeilToInt(seconds);
        timerText.text = (total / 60) + ":" + (total % 60).ToString("00");
        timerText.color = warning ? TimerWarning : TimerNormal;
    }

    public void PulseTimer()
    {
        timerPulse = 0.3f;
    }

    public void SetScore(int score)
    {
        scoreText.text = "Score: " + score;
    }

    public void SetJob(string text)
    {
        jobText.text = text;
    }

    public void ShowMessage(string text, Color color, float duration)
    {
        messageText.text = text;
        messageText.color = color;
        messageText.gameObject.SetActive(true);
        messageTimer = duration;
        messagePop = 0.2f;
    }

    public void ShowCountdown(string text)
    {
        countdownText.text = text;
        countdownText.gameObject.SetActive(true);
        countdownTimer = 1f;
    }

    public void ShowPanel(string title, string body, string primary, string secondary)
    {
        panelTitle.text = title;
        panelBody.text = body;
        primaryLabel.text = primary;
        secondaryLabel.text = secondary;
        panel.SetActive(true);
        // nothing selected, so Enter is handled only once (by the GameManager)
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void HidePanel()
    {
        panel.SetActive(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // connected to the panel buttons in the scene
    public void OnPrimaryButton()
    {
        GameManager.instance.PrimaryAction();
    }

    public void OnSecondaryButton()
    {
        GameManager.instance.SecondaryAction();
    }
}
