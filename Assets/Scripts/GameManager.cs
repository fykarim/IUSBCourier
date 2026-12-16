using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Game flow: shift settings, countdown, timer, score, pause, end panels and scene changes.
public class GameManager : MonoBehaviour
{
    public enum GameState { Countdown, Playing, Paused, LevelComplete, GameOver, Won }

    // Settings for one shift (level)
    [System.Serializable]
    public class LevelSettings
    {
        public string shiftName = "Morning";
        public int deliveriesNeeded = 4;
        public float timeLimit = 120f;
        public int activeCarts = 2;
        public float cartSpeed = 3.5f;
        public int activeSprinklers = 2;
        [Range(0f, 1f)] public float fragileChance = 0.2f;
        public Color sunColor = Color.white;
        public float sunIntensity = 1.2f;
        public Vector3 sunAngles = new Vector3(50f, -30f, 0f);
        public Color ambientColor = new Color(0.55f, 0.6f, 0.7f);
        public bool lampsOn = false;
    }

    public static GameManager instance;

    // static, so they keep their values when the Campus scene is reloaded
    public static int currentLevel = 0;
    public static int scoreAtLevelStart = 0; // total score when this shift started

    const string BestScoreKey = "IUSBCourier_BestScore";
    const string MenuSceneName = "MainMenu";

    public LevelSettings[] levels;
    public GameState state = GameState.Countdown;

    [Header("Scene references")]
    public RobotController robot;
    public DeliveryManager deliveryManager;
    public HUDController hud;
    public Light sun;
    public PatrolCart[] carts;          // the first 'activeCarts' are used
    public Sprinkler[] sprinklers;      // the first 'activeSprinklers' are used
    public Light[] lampLights;

    [Header("Rules")]
    public float countdownTime = 3f;
    public float crashTimePenalty = 5f;
    public int pointsPerSecondLeft = 2;
    public float warningTime = 10f;

    [Header("Sounds")]
    public AudioClip countdownSound;
    public AudioClip goSound;
    public AudioClip tickSound;
    public AudioClip levelCompleteSound;
    public AudioClip gameOverSound;
    public AudioClip winSound;
    public AudioClip clickSound;

    AudioSource audioSource;
    LevelSettings level;
    CourierInputs inputActions;
    float timeLeft;
    float countdown;
    int lastCountdownNumber;
    int lastTickSecond;
    int score;
    int deliveriesDone;
    GameState stateBeforePause;
    bool changingScene;

    public static bool Playing
    {
        get { return instance != null && instance.state == GameState.Playing; }
    }

    public LevelSettings Level { get { return level; } }
    public float TimeLeft { get { return timeLeft; } }

    void Awake()
    {
        instance = this;
        Time.timeScale = 1f;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        inputActions = new CourierInputs();

        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("GameManager: no levels are set up.");
            levels = new LevelSettings[] { new LevelSettings() };
        }
        currentLevel = Mathf.Clamp(currentLevel, 0, levels.Length - 1);
        level = levels[currentLevel];
    }

    void OnEnable()
    {
        inputActions.Player.Enable();
        inputActions.Player.pause.performed += OnPause;
        inputActions.Player.restart.performed += OnRestart;
        inputActions.Player.confirm.performed += OnConfirm;
    }

    void OnDisable()
    {
        inputActions.Player.pause.performed -= OnPause;
        inputActions.Player.restart.performed -= OnRestart;
        inputActions.Player.confirm.performed -= OnConfirm;
        inputActions.Player.Disable();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        inputActions.Dispose();
        Time.timeScale = 1f;
    }

    void Start()
    {
        ApplyLevelSettings();

        score = scoreAtLevelStart;
        deliveriesDone = 0;
        timeLeft = level.timeLimit;
        countdown = countdownTime;
        lastCountdownNumber = 0;
        lastTickSecond = -1;
        state = GameState.Countdown;

        hud.HidePanel();
        hud.SetLevel(currentLevel + 1, levels.Length, level.shiftName);
        hud.SetDeliveries(deliveriesDone, level.deliveriesNeeded);
        hud.SetScore(score);
        hud.SetTimer(timeLeft, false);
        hud.ShowMessage("Shift " + (currentLevel + 1) + ": " + level.shiftName +
                        "  -  deliver " + level.deliveriesNeeded + " packages!", HUDController.InfoColor, 3f);

        deliveryManager.BeginLevel(level.fragileChance);
    }

    void ApplyLevelSettings()
    {
        if (sun != null)
        {
            sun.color = level.sunColor;
            sun.intensity = level.sunIntensity;
            sun.transform.rotation = Quaternion.Euler(level.sunAngles);
        }
        RenderSettings.ambientLight = level.ambientColor;

        for (int i = 0; i < carts.Length; i++)
        {
            carts[i].gameObject.SetActive(i < level.activeCarts);
            carts[i].speed = level.cartSpeed;
        }
        for (int i = 0; i < sprinklers.Length; i++)
            sprinklers[i].gameObject.SetActive(i < level.activeSprinklers);
        for (int i = 0; i < lampLights.Length; i++)
            lampLights[i].enabled = level.lampsOn;
    }

    void Update()
    {
        if (state == GameState.Countdown)
            UpdateCountdown();
        else if (state == GameState.Playing)
            UpdateTimer();
    }

    void UpdateCountdown()
    {
        countdown -= Time.deltaTime;
        int number = Mathf.CeilToInt(countdown);
        if (number > 0 && number != lastCountdownNumber)
        {
            lastCountdownNumber = number;
            hud.ShowCountdown(number.ToString());
            PlaySound(countdownSound);
        }
        if (countdown <= 0f)
        {
            state = GameState.Playing;
            hud.ShowCountdown("GO!");
            PlaySound(goSound);
        }
    }

    void UpdateTimer()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            hud.SetTimer(0f, true);
            GameOver();
            return;
        }

        bool warning = timeLeft <= warningTime;
        hud.SetTimer(timeLeft, warning);

        if (warning)
        {
            int second = Mathf.CeilToInt(timeLeft);
            if (second != lastTickSecond)
            {
                lastTickSecond = second;
                PlaySound(tickSound);
            }
        }
    }

    public void AddDelivery(int points)
    {
        if (state != GameState.Playing)
            return;
        deliveriesDone++;
        AddScore(points);
        hud.SetDeliveries(deliveriesDone, level.deliveriesNeeded);
        if (deliveriesDone >= level.deliveriesNeeded)
            CompleteLevel();
    }

    public void AddScore(int points)
    {
        score += points;
        hud.SetScore(score);
    }

    // positive seconds = clock power-up, negative = penalty
    public void AddTime(float seconds)
    {
        timeLeft = Mathf.Max(0f, timeLeft + seconds);
        hud.SetTimer(timeLeft, timeLeft <= warningTime);
        hud.PulseTimer();
    }

    public void OnRobotCrashed()
    {
        if (state != GameState.Playing)
            return;
        AddTime(-crashTimePenalty);
        ShowMessage("Crash! -" + crashTimePenalty.ToString("0") + " s", HUDController.BadColor);
        deliveryManager.OnRobotCrashed();
    }

    public void ShowMessage(string text, Color color)
    {
        hud.ShowMessage(text, color, 2f);
    }

    public void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }

    void CompleteLevel()
    {
        int seconds = Mathf.CeilToInt(timeLeft);
        int timeBonus = seconds * pointsPerSecondLeft;
        AddScore(timeBonus);
        deliveryManager.StopJobs();
        scoreAtLevelStart = score;

        if (currentLevel >= levels.Length - 1)
        {
            Win(timeBonus);
            return;
        }

        state = GameState.LevelComplete;
        PlaySound(levelCompleteSound);
        hud.ShowPanel("Shift Complete!",
            "All " + level.deliveriesNeeded + " packages delivered.\n" +
            "Time bonus: " + seconds + " s x " + pointsPerSecondLeft + " = +" + timeBonus + "\n" +
            "Score: " + score + "\n\nNext: " + levels[currentLevel + 1].shiftName + " shift",
            "Next Shift", "Main Menu");
    }

    void Win(int timeBonus)
    {
        state = GameState.Won;
        bool newBest = SaveBestScore(score);
        PlaySound(winSound);
        hud.ShowPanel("All Shifts Done!",
            "Finals week is saved. Every package arrived.\n" +
            "Time bonus: +" + timeBonus + "\n" +
            "Final score: " + score + "\n" +
            (newBest ? "New best score!" : "Best score: " + GetBestScore()),
            "Play Again", "Main Menu");
    }

    void GameOver()
    {
        state = GameState.GameOver;
        deliveryManager.StopJobs();
        bool newBest = SaveBestScore(score);
        PlaySound(gameOverSound);
        hud.ShowPanel("Time's Up!",
            "You delivered " + deliveriesDone + " of " + level.deliveriesNeeded + " packages.\n" +
            "Score: " + score + "\n" +
            (newBest ? "New best score!" : "Best score: " + GetBestScore()) +
            "\n\nRetry the " + level.shiftName + " shift?",
            "Retry Shift", "Main Menu");
    }

    void OnPause(InputAction.CallbackContext context)
    {
        if (state == GameState.Paused)
            Resume();
        else if (state == GameState.Playing || state == GameState.Countdown)
            Pause();
    }

    void OnRestart(InputAction.CallbackContext context)
    {
        if (state != GameState.LevelComplete && state != GameState.Won)
            RestartLevel();
    }

    void OnConfirm(InputAction.CallbackContext context)
    {
        PrimaryAction();
    }

    void Pause()
    {
        stateBeforePause = state;
        state = GameState.Paused;
        Time.timeScale = 0f;
        hud.ShowPanel("Paused", "Press P or Esc to continue.\nPress R to restart the shift.", "Resume", "Main Menu");
    }

    void Resume()
    {
        state = stateBeforePause;
        Time.timeScale = 1f;
        hud.HidePanel();
    }

    // left panel button (or Enter)
    public void PrimaryAction()
    {
        switch (state)
        {
            case GameState.Paused:
                PlaySound(clickSound);
                Resume();
                break;
            case GameState.LevelComplete:
                currentLevel++;
                LoadScene(SceneManager.GetActiveScene().name);
                break;
            case GameState.GameOver:
                RestartLevel();
                break;
            case GameState.Won:
                StartNewRun();
                LoadScene(SceneManager.GetActiveScene().name);
                break;
        }
    }

    // right panel button
    public void SecondaryAction()
    {
        if (state == GameState.Paused || state == GameState.LevelComplete ||
            state == GameState.GameOver || state == GameState.Won)
        {
            LoadScene(MenuSceneName);
        }
    }

    public void RestartLevel()
    {
        // the score goes back to what it was when the shift started
        LoadScene(SceneManager.GetActiveScene().name);
    }

    void LoadScene(string sceneName)
    {
        if (changingScene)
            return;     // a button and the Enter key can fire in the same frame
        changingScene = true;
        Time.timeScale = 1f;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        SceneManager.LoadScene(sceneName);
    }

    public static void StartNewRun()
    {
        currentLevel = 0;
        scoreAtLevelStart = 0;
    }

    public static int GetBestScore()
    {
        return PlayerPrefs.GetInt(BestScoreKey, 0);
    }

    // returns true if this is a new best score
    static bool SaveBestScore(int value)
    {
        if (value <= GetBestScore())
            return false;
        PlayerPrefs.SetInt(BestScoreKey, value);
        PlayerPrefs.Save();
        return true;
    }
}
