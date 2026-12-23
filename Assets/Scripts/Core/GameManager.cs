using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The rules of "The Last Campfire":
///   collect 5 firewood -> find the matches in the crate -> light the campfire before night.
/// Also controls the menus (start, pause, win, lose), the HUD and the time of day.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    enum State { Menu, Playing, Paused, Won, Lost }
    State state = State.Menu;
    static bool skipMenu;   // static: survives reloading the scene (used by Restart)

    [Header("Rules")]
    public int firewoodNeeded = 5;
    public float secondsUntilNight = 240f;

    [Header("References")]
    public PlayerController player;
    public DayNightCycle dayNight;
    public Campfire campfire;

    [Header("Panels")]
    public GameObject startPanel, pausePanel, winPanel, losePanel, hudPanel;

    [Header("Buttons")]
    public Button startButton, quitButton, resumeButton, restartButton, pauseQuitButton, winRestartButton, loseRestartButton;

    [Header("HUD")]
    public Text objectiveText, firewoodText, timeText, hintText, messageText;

    public int Firewood { get; private set; }
    public bool HasMatches { get; private set; }
    public bool IsPlaying => state == State.Playing;

    float timeLeft;
    float messageTimer;

    void Awake()
    {
        Instance = this;
        startButton.onClick.AddListener(StartGame);
        quitButton.onClick.AddListener(QuitGame);
        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(Restart);
        pauseQuitButton.onClick.AddListener(QuitGame);
        winRestartButton.onClick.AddListener(Restart);
        loseRestartButton.onClick.AddListener(Restart);
    }

    void Start()
    {
        timeLeft = secondsUntilNight;
        UpdateHud();
        ShowOnly(startPanel);
        player.enabled = false;
        AudioManager.Instance.StartAmbience();
        AudioManager.Instance.SetNightAmount(0f);

        if (skipMenu) { skipMenu = false; StartGame(); }
    }

    void Update()
    {
        // Esc: pause / resume
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (state == State.Playing) Pause();
            else if (state == State.Paused) Resume();
        }

        if (state == State.Playing)
        {
            timeLeft -= Time.deltaTime;
            float progress = 1f - timeLeft / secondsUntilNight;   // 0 afternoon -> 1 night
            dayNight.SetProgress(progress);
            AudioManager.Instance.SetNightAmount(progress);
            UpdateHud();

            if (timeLeft <= 0f) Lose();
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }
    }

    // ---------------- game events ----------------

    public void CollectFirewood()
    {
        Firewood++;
        ShowMessage("Firewood " + Firewood + " / " + firewoodNeeded);
        if (Firewood == firewoodNeeded)
        {
            campfire.ShowWood();
            ShowMessage("You have enough wood! Bring it to the campfire.");
        }
        UpdateHud();
    }

    public void FoundMatches()
    {
        HasMatches = true;
        ShowMessage("You found the matches!");
        UpdateHud();
    }

    public void CampfireLit()
    {
        state = State.Won;
        player.enabled = false;
        ShowHint("");
        ShowMessage("The fire is burning. You are safe for the night.");
        AudioManager.Instance.Play(AudioManager.Instance.win);
        Invoke(nameof(ShowWinPanel), 3f);   // let the player enjoy the fire first
    }

    void ShowWinPanel()
    {
        ShowOnly(winPanel);
    }

    void Lose()
    {
        state = State.Lost;
        player.enabled = false;
        ShowHint("");
        AudioManager.Instance.Play(AudioManager.Instance.wolfHowl);
        ShowOnly(losePanel);
    }

    // ---------------- menus ----------------

    public void StartGame()
    {
        AudioManager.Instance.Play(AudioManager.Instance.click);
        state = State.Playing;
        player.enabled = true;
        Time.timeScale = 1f;
        ShowOnly(hudPanel);
        ShowMessage("Collect firewood before the sun goes down!");
    }

    void Pause()
    {
        state = State.Paused;
        Time.timeScale = 0f;      // freezes everything that uses Time.deltaTime
        pausePanel.SetActive(true);
    }

    void Resume()
    {
        AudioManager.Instance.Play(AudioManager.Instance.click);
        state = State.Playing;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }

    void Restart()
    {
        skipMenu = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------- HUD ----------------

    void ShowOnly(GameObject panel)
    {
        startPanel.SetActive(panel == startPanel);
        pausePanel.SetActive(panel == pausePanel);
        winPanel.SetActive(panel == winPanel);
        losePanel.SetActive(panel == losePanel);
        hudPanel.SetActive(panel == hudPanel);
    }

    void UpdateHud()
    {
        firewoodText.text = "Firewood  " + Firewood + " / " + firewoodNeeded + "\nMatches  " + (HasMatches ? "yes" : "no");

        int seconds = Mathf.Max(0, Mathf.CeilToInt(timeLeft));
        timeText.text = "Night falls in  " + seconds / 60 + ":" + (seconds % 60).ToString("00");
        timeText.color = seconds < 60 ? new Color(1f, 0.5f, 0.4f) : Color.white;

        if (Firewood < firewoodNeeded) objectiveText.text = "Collect the glowing firewood";
        else if (!HasMatches) objectiveText.text = "Find the matches in the supply crate (near the tent)";
        else objectiveText.text = "Light the campfire!";
    }

    /// <summary>Used by the debug menu (F4) to test the sunset quickly.</summary>
    public void SkipTime(float seconds)
    {
        if (state == State.Playing) timeLeft = Mathf.Max(1f, timeLeft - seconds);
    }

    public void ShowHint(string text)
    {
        hintText.text = text;
    }

    void ShowMessage(string text)
    {
        messageText.text = text;
        messageTimer = 3f;
    }
}
