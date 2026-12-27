using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject loadingPanel;
    public GameObject startPanel;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject endPanel;

    [Header("Loading UI")]
    public Slider loadingBar;
    public TextMeshProUGUI loadingPercentText;
    public TextMeshProUGUI loadingStatusText;

    [Header("HUD Text")]
    public TextMeshProUGUI ringsText;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI objectiveText;

    [Header("Pause Panel UI (Optional)")]
    public TextMeshProUGUI pauseTitleText;
    public TextMeshProUGUI pauseRestartButtonText;
    public TextMeshProUGUI pauseSwitchModeButtonText;

    [Header("End Panel Text")]
    public TextMeshProUGUI endTitleText;
    public TextMeshProUGUI endStatsText;
    public RectTransform endRetryButton;

    [Header("Free Flight Buttons (Optional)")]
    public GameObject startFreeFlightButton;
    public GameObject pauseFreeFlightButton;
    public GameObject endFreeFlightButton;
    public bool alwaysShowEndFreeFlightButton = false;

    // Drone HUD settings
    [Header("Drone HUD")]
    public bool showDroneHUD = true;
    public bool showControls = true;

    [Range(0.7f, 1.5f)]
    public float hudScale = 1f;

    private DroneController droneController;

    private GUIStyle hudTitleStyle;
    private GUIStyle hudTextStyle;
    private GUIStyle hudValueStyle;
    private GUIStyle hudKeyStyle;
    private GUIStyle hudStatusStyle;

    private Color hudBackground =
        new Color(0.02f, 0.05f, 0.09f, 0.80f);

    private Color hudAccent =
        new Color(0.15f, 0.85f, 1f);

    private Color energyGreen =
        new Color(0.2f, 0.95f, 0.55f);

    private Color energyYellow =
        new Color(1f, 0.8f, 0.2f);

    private Color energyRed =
        new Color(1f, 0.25f, 0.25f);

    private void Start()
    {
        FindDrone();
    }

    private void FindDrone()
    {
        droneController =
            FindFirstObjectByType<DroneController>();
    }

    // Existing loading animation
    public IEnumerator PlayBootSequence(Action onComplete)
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
        }

        startPanel.SetActive(false);
        hudPanel.SetActive(false);

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        endPanel.SetActive(false);

        string[] statuses =
        {
            "BOOTING FLIGHT CONTROLLER...",
            "CALIBRATING ROTORS...",
            "LOADING FLIGHT SYSTEMS...",
            "TELEMETRY ONLINE"
        };

        float duration = 1.2f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress =
                Mathf.Clamp01(elapsed / duration);

            if (loadingBar != null)
            {
                loadingBar.value = progress;
            }

            if (loadingPercentText != null)
            {
                loadingPercentText.text =
                    $"{Mathf.RoundToInt(progress * 100f)}%";
            }

            if (loadingStatusText != null)
            {
                int idx = Mathf.Min(
                    Mathf.FloorToInt(progress * statuses.Length),
                    statuses.Length - 1
                );

                loadingStatusText.text = statuses[idx];
            }

            yield return null;
        }

        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        onComplete?.Invoke();
    }

    // Existing start panel
    public void ShowStartPanel(bool freeFlightUnlocked = false)
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        startPanel.SetActive(true);
        hudPanel.SetActive(false);

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        endPanel.SetActive(false);

        if (startFreeFlightButton != null)
        {
            startFreeFlightButton.SetActive(freeFlightUnlocked);
        }
    }

    // Existing gameplay HUD
    public void ShowHUD()
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        startPanel.SetActive(false);
        hudPanel.SetActive(true);

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        endPanel.SetActive(false);

        if (droneController == null)
        {
            FindDrone();
        }
    }

    // Existing pause panel
    public void SetPausePanel(
        bool isPaused,
        bool isFreeFlight = false,
        bool freeFlightUnlocked = false)
    {
        if (pausePanel == null)
        {
            return;
        }

        pausePanel.SetActive(isPaused);

        if (!isPaused)
        {
            SettingsUI settings = FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include);
            if (settings != null) settings.CloseSettings();
            return;
        }

        if (pauseTitleText != null)
        {
            pauseTitleText.text = "PAUSED";
        }

        if (pauseRestartButtonText != null)
        {
            pauseRestartButtonText.text = "RESTART";
        }

        if (pauseSwitchModeButtonText != null)
        {
            pauseSwitchModeButtonText.text = "MAIN MENU";
        }

        if (pauseFreeFlightButton != null)
        {
            pauseFreeFlightButton.SetActive(true);
        }
    }

    // Existing end panel
    public void ShowEndPanel(
        bool won,
        int rings,
        int totalRings,
        float time,
        float bestTime,
        bool showBestTime = true)
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        startPanel.SetActive(false);
        hudPanel.SetActive(false);

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        endPanel.SetActive(true);

        endTitleText.text = won
            ? "TRAINING COMPLETE"
            : "DRONE CRASHED";

        endTitleText.color = won
            ? Color.green
            : Color.red;

        bool showSecondButton =
            alwaysShowEndFreeFlightButton || won;

        if (endFreeFlightButton != null)
        {
            endFreeFlightButton.SetActive(showSecondButton);
        }

        if (endRetryButton != null)
        {
            Vector2 pos = endRetryButton.anchoredPosition;

            pos.x = showSecondButton ? -140f : 0f;

            endRetryButton.anchoredPosition = pos;
        }

        string bestStr = bestTime < 9000f
            ? FormatTime(bestTime)
            : "--:--.-";

        endStatsText.text =
            $"Flight Time: {FormatTime(time)}";

        if (totalRings > 0)
        {
            endStatsText.text =
                $"Gates Cleared: {rings}/{totalRings}\n" +
                endStatsText.text;
        }

        if (showBestTime)
        {
            endStatsText.text +=
                $"\nBest Time: {bestStr}";
        }
    }

    // Existing timer and checkpoint information
    public void UpdateHUD(
        int rings,
        int totalRings,
        float time,
        bool isFreeFlight = false)
    {
        if (ringsText != null)
        {
            ringsText.gameObject.SetActive(
                isFreeFlight || totalRings > 0
            );

            ringsText.text = isFreeFlight
                ? "FREE FLIGHT"
                : $"GATES: {rings}/{totalRings}";
        }

        if (timerText != null)
        {
            timerText.gameObject.SetActive(!isFreeFlight);

            timerText.text =
                $"TIME: {FormatTime(time)}";
        }
    }

    public void SetObjectiveText(string message)
    {
        if (objectiveText != null)
        {
            objectiveText.text = message;
        }
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        float seconds = time % 60f;

        return $"{minutes:00}:{seconds:00.0}";
    }

    // ==========================================
    // DRONE HUD - FLIGHT DATA AND CONTROLS
    // ==========================================

    private void OnGUI()
    {
        if (!showDroneHUD)
        {
            return;
        }

        if (GameManager.Instance == null)
        {
            return;
        }

        if (GameManager.Instance.CurrentState !=
            GameManager.GameState.Playing)
        {
            return;
        }

        if (hudPanel != null &&
            !hudPanel.activeInHierarchy)
        {
            return;
        }

        if (droneController == null)
        {
            FindDrone();

            if (droneController == null)
            {
                return;
            }
        }

        if (hudTitleStyle == null)
        {
            CreateHUDStyles();
        }

        float scale = Mathf.Min(
            Screen.width / 1920f,
            Screen.height / 1080f
        ) * hudScale;

        if (scale <= 0f)
        {
            return;
        }

        Matrix4x4 oldMatrix = GUI.matrix;
        int oldDepth = GUI.depth;
        Color oldColor = GUI.color;

        GUI.color = Color.white;
        GUI.depth = -10;

        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.identity,
            new Vector3(scale, scale, 1f)
        );

        float screenWidth = Screen.width / scale;
        float screenHeight = Screen.height / scale;

        DrawDroneInformation(screenHeight);

        if (showControls)
        {
            DrawDroneControls(screenWidth, screenHeight);
        }

        GUI.matrix = oldMatrix;
        GUI.depth = oldDepth;
        GUI.color = oldColor;
    }

    // Create styles for the drone interface
    private void CreateHUDStyles()
    {
        hudTitleStyle = new GUIStyle(GUI.skin.label);
        hudTitleStyle.fontSize = 20;
        hudTitleStyle.fontStyle = FontStyle.Bold;
        hudTitleStyle.normal.textColor = hudAccent;
        hudTitleStyle.alignment = TextAnchor.MiddleLeft;

        hudTextStyle = new GUIStyle(GUI.skin.label);
        hudTextStyle.fontSize = 17;

        hudTextStyle.normal.textColor =
            new Color(0.8f, 0.85f, 0.9f);

        hudTextStyle.alignment = TextAnchor.MiddleLeft;

        hudValueStyle = new GUIStyle(GUI.skin.label);
        hudValueStyle.fontSize = 17;
        hudValueStyle.fontStyle = FontStyle.Bold;
        hudValueStyle.normal.textColor = Color.white;
        hudValueStyle.alignment = TextAnchor.MiddleRight;

        hudKeyStyle = new GUIStyle(GUI.skin.label);
        hudKeyStyle.fontSize = 16;
        hudKeyStyle.fontStyle = FontStyle.Bold;
        hudKeyStyle.normal.textColor = hudAccent;
        hudKeyStyle.alignment = TextAnchor.MiddleCenter;

        hudStatusStyle = new GUIStyle(GUI.skin.label);
        hudStatusStyle.fontSize = 15;
        hudStatusStyle.fontStyle = FontStyle.Bold;
        hudStatusStyle.alignment = TextAnchor.MiddleLeft;
    }

    // Bottom-left flight information
    private void DrawDroneInformation(float screenHeight)
    {
        float width = 320f;
        float height = 235f;

        float x = 25f;
        float y = screenHeight - height - 25f;

        DrawHUDRectangle(
            new Rect(x, y, width, height),
            hudBackground
        );

        DrawHUDRectangle(
            new Rect(x, y, width, 3f),
            hudAccent
        );

        GUI.Label(
            new Rect(x + 18, y + 10, 280, 30),
            "FLIGHT DATA",
            hudTitleStyle
        );

        DrawHUDRectangle(
            new Rect(x + 18, y + 45, width - 36, 1f),
            new Color(1f, 1f, 1f, 0.2f)
        );

        string mode;

        if (droneController.GetEasyMode())
        {
            mode = "EASY";
        }
        else
        {
            mode = "HARD";
        }

        string preset =
            droneController.GetDronePreset();

        float speed =
            droneController.GetCurrentSpeed();

        float energy =
            droneController.GetBoostEnergy();

        DrawDroneDataRow(
            x,
            y + 53,
            "Flight Mode",
            mode
        );

        DrawDroneDataRow(
            x,
            y + 82,
            "Preset",
            preset
        );

        DrawDroneDataRow(
            x,
            y + 111,
            "Speed",
            speed.ToString("0.0") + " m/s"
        );

        DrawDroneDataRow(
            x,
            y + 140,
            "Boost Energy",
            Mathf.CeilToInt(energy) + "%"
        );

        DrawBoostEnergyBar(
            x + 18,
            y + 175,
            width - 36,
            13f,
            energy
        );

        DrawBoostStatus(
            x + 18,
            y + 195,
            energy
        );
    }

    // Display a label and its current value
    private void DrawDroneDataRow(
        float x,
        float y,
        string label,
        string value)
    {
        GUI.Label(
            new Rect(x + 18, y, 140, 26),
            label,
            hudTextStyle
        );

        GUI.Label(
            new Rect(x + 145, y, 157, 26),
            value,
            hudValueStyle
        );
    }

    // Dynamic battery bar
    private void DrawBoostEnergyBar(
        float x,
        float y,
        float width,
        float height,
        float energy)
    {
        float percentage =
            Mathf.Clamp01(energy / 100f);

        Color energyColor;

        if (energy > 50f)
        {
            energyColor = energyGreen;
        }
        else if (energy > 20f)
        {
            energyColor = energyYellow;
        }
        else
        {
            energyColor = energyRed;
        }

        // Empty battery background
        DrawHUDRectangle(
            new Rect(x, y, width, height),
            new Color(1f, 1f, 1f, 0.15f)
        );

        // Remaining battery energy
        DrawHUDRectangle(
            new Rect(x, y, width * percentage, height),
            energyColor
        );

        // Battery segments
        for (int i = 1; i < 10; i++)
        {
            float segmentX = x + width * i / 10f;

            DrawHUDRectangle(
                new Rect(segmentX, y, 2f, height),
                hudBackground
            );
        }
    }

    // Current boost status
    private void DrawBoostStatus(
        float x,
        float y,
        float energy)
    {
        string status;

        if (energy <= 0f)
        {
            status = "BOOST DEPLETED";
            hudStatusStyle.normal.textColor = energyRed;
        }
        else if (droneController.IsBoosting())
        {
            status = "TURBO BOOST ACTIVE";
            hudStatusStyle.normal.textColor = hudAccent;
        }
        else if (energy <= 20f)
        {
            status = "LOW BOOST ENERGY";
            hudStatusStyle.normal.textColor = energyYellow;
        }
        else
        {
            status = "BOOST READY";
            hudStatusStyle.normal.textColor = energyGreen;
        }

        GUI.Label(
            new Rect(x, y, 280, 28),
            status,
            hudStatusStyle
        );
    }

    // Bottom-right keyboard control guide
    private void DrawDroneControls(
        float screenWidth,
        float screenHeight)
    {
        float width = 285f;
        float height = 317f;

#if UNITY_EDITOR
        height = 353f;
#endif

        float x = screenWidth - width - 25f;
        float y = screenHeight - height - 25f;

        DrawHUDRectangle(
            new Rect(x, y, width, height),
            hudBackground
        );

        DrawHUDRectangle(
            new Rect(x, y, width, 3f),
            hudAccent
        );

        GUI.Label(
            new Rect(x + 18, y + 10, 250, 30),
            "FLIGHT CONTROLS",
            hudTitleStyle
        );

        DrawHUDRectangle(
            new Rect(x + 18, y + 45, width - 36, 1f),
            new Color(1f, 1f, 1f, 0.2f)
        );

        DrawDroneControlRow(
            x,
            y + 56,
            "W A S D",
            "Move"
        );

        DrawDroneControlRow(
            x,
            y + 92,
            "SPACE",
            "Ascend"
        );

        DrawDroneControlRow(
            x,
            y + 128,
            "L CTRL",
            "Descend"
        );

        DrawDroneControlRow(
            x,
            y + 164,
            "Q / E",
            "Rotate"
        );

        DrawDroneControlRow(
            x,
            y + 200,
            "L SHIFT",
            "Turbo Boost"
        );

        DrawDroneControlRow(
            x,
            y + 236,
            "MOUSE",
            "Yaw / Tilt"
        );

        DrawDroneControlRow(
            x,
            y + 272,
            "TAB",
            "FPV / TPV"
        );

#if UNITY_EDITOR
        DrawDroneControlRow(
            x,
            y + 308,
            "1 / 2 / 3",
            "Change Preset"
        );
#endif
    }

    // Display keyboard key and action
    private void DrawDroneControlRow(
        float x,
        float y,
        string key,
        string action)
    {
        DrawHUDRectangle(
            new Rect(x + 18, y, 100, 28),
            new Color(0.15f, 0.85f, 1f, 0.12f)
        );

        GUI.Label(
            new Rect(x + 18, y, 100, 28),
            key,
            hudKeyStyle
        );

        GUI.Label(
            new Rect(x + 132, y, 145, 28),
            action,
            hudTextStyle
        );
    }

    // Draw colored rectangles and backgrounds
    private void DrawHUDRectangle(
        Rect rectangle,
        Color color)
    {
        Color oldColor = GUI.color;

        GUI.color = color;

        GUI.DrawTexture(
            rectangle,
            Texture2D.whiteTexture
        );

        GUI.color = oldColor;
    }
}