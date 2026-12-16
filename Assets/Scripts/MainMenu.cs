using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: Play (or Enter) starts a new game, Quit closes the game.
public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "Campus";
    public Text bestScoreText;
    public Transform displayRobot;
    public float spinSpeed = 30f;

    CourierInputs inputActions;
    bool starting;

    void Awake()
    {
        Time.timeScale = 1f;
        inputActions = new CourierInputs();
    }

    void OnEnable()
    {
        inputActions.Player.Enable();
        inputActions.Player.confirm.performed += OnConfirm;
    }

    void OnDisable()
    {
        inputActions.Player.confirm.performed -= OnConfirm;
        inputActions.Player.Disable();
    }

    void OnDestroy()
    {
        inputActions.Dispose();
    }

    void Start()
    {
        int best = GameManager.GetBestScore();
        bestScoreText.text = best > 0 ? "Best score: " + best : "Best score: -";
    }

    void Update()
    {
        if (displayRobot != null)
            displayRobot.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    void OnConfirm(InputAction.CallbackContext context)
    {
        PlayGame();
    }

    public void PlayGame()
    {
        if (starting)
            return;
        starting = true;
        GameManager.StartNewRun();
        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
