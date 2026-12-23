using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject settingsPanel;

    [Header("Volume Sliders")]
    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider sfxSlider;

    [Header("Gameplay Sliders")]
    public Slider sensitivitySlider;
    public Slider speedSlider;
    public DroneController droneController;

    private bool hasBuiltDynamicSliders;

    [Header("Difficulty Buttons (Optional)")]
    public Button easyButton;
    public Button hardButton;
    public Color selectedColor = new Color(0.15f, 0.85f, 1f, 1f);
    public Color unselectedColor = new Color(1f, 1f, 1f, 0.65f);

    private const string MasterKey = "MasterVolume";
    private const string BgmKey = "BGMVolume";
    private const string SfxKey = "SFXVolume";
    private const string DifficultyKey = "DifficultyMode"; // 0 = Easy, 1 = Hard
    private const string SensitivityKey = "MouseSensitivity";
    private const string SpeedKey = "DroneSpeedMultiplier";

    void Start()
    {
        // Load saved values (defaults to 1f for volume, 0 for Easy)
        float master = PlayerPrefs.GetFloat(MasterKey, 1f);
        float bgm = PlayerPrefs.GetFloat(BgmKey, 1f);
        float sfx = PlayerPrefs.GetFloat(SfxKey, 1f);
        float sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 2.0f);
        float speed = PlayerPrefs.GetFloat(SpeedKey, 1.0f);

        if (masterSlider != null)
        {
            masterSlider.value = master;
            masterSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        if (bgmSlider != null)
        {
            bgmSlider.value = bgm;
            bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = sfx;
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }

        AutoFindDifficultyButtons();
        EnsureGameplaySliders();

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.5f;
            sensitivitySlider.maxValue = 5.0f;
            sensitivitySlider.wholeNumbers = false;
            sensitivitySlider.value = sensitivity;
            sensitivitySlider.onValueChanged.AddListener(SetMouseSensitivity);
        }

        if (speedSlider != null)
        {
            speedSlider.minValue = 0.5f;
            speedSlider.maxValue = 2.0f;
            speedSlider.wholeNumbers = false;
            speedSlider.value = speed;
            speedSlider.onValueChanged.AddListener(SetDroneSpeedMultiplier);
        }

        UpdateDifficultyVisuals(PlayerPrefs.GetInt(DifficultyKey, 0));
        ApplyMasterVolume(master);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetBGMVolume(bgm);
            AudioManager.Instance.SetSFXVolume(sfx);
        }
    }

    private void EnsureGameplaySliders()
    {
        if (hasBuiltDynamicSliders || settingsPanel == null) return;
        hasBuiltDynamicSliders = true;

        Slider template = bgmSlider != null ? bgmSlider : (sfxSlider != null ? sfxSlider : masterSlider);
        if (template == null) return;

        bool createdAny = false;

        if (sensitivitySlider == null)
        {
            sensitivitySlider = CreateClonedSlider(template, "Slider_Sensitivity", "Mouse Sensitivity", 0.5f, 5.0f);
            createdAny = true;
        }

        if (speedSlider == null)
        {
            speedSlider = CreateClonedSlider(template, "Slider_Speed", "Drone Speed", 0.5f, 2.0f);
            createdAny = true;
        }

        if (!createdAny) return;

        RectTransform panelRect = settingsPanel.GetComponent<RectTransform>();
        if (panelRect != null && panelRect.sizeDelta.y < 620f)
        {
            panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, 640f);
        }

        SetAnchoredY(masterSlider, 190f);
        SetAnchoredY(bgmSlider, 110f);
        SetAnchoredY(sfxSlider, 30f);
        SetAnchoredY(sensitivitySlider, -50f);
        SetAnchoredY(speedSlider, -130f);
        SetAnchoredY(easyButton, -210f);
        SetAnchoredY(hardButton, -210f);
    }

    private Slider CreateClonedSlider(Slider template, string objectName, string labelText, float min, float max)
    {
        GameObject clone = Instantiate(template.gameObject, settingsPanel.transform, false);
        clone.name = objectName;

        Slider slider = clone.GetComponent<Slider>();
        slider.onValueChanged = new Slider.SliderEvent();
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;

        TMP_Text label = clone.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = labelText;
        }

        return slider;
    }

    private void SetAnchoredY(Component target, float y)
    {
        if (target == null) return;
        RectTransform rt = target.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        }
    }

    private void AutoFindDifficultyButtons()
    {
        if (settingsPanel == null) return;

        if (easyButton == null)
        {
            Transform t = settingsPanel.transform.Find("Btn_Easy");
            if (t != null) easyButton = t.GetComponent<Button>();
        }

        if (hardButton == null)
        {
            Transform t = settingsPanel.transform.Find("Btn_Hard");
            if (t != null) hardButton = t.GetComponent<Button>();
        }
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
            AutoFindDifficultyButtons();
            UpdateDifficultyVisuals(PlayerPrefs.GetInt(DifficultyKey, 0));
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    public void SetMasterVolume(float value)
    {
        PlayerPrefs.SetFloat(MasterKey, value);
        PlayerPrefs.Save();
        ApplyMasterVolume(value);
    }

    public void SetBGMVolume(float value)
    {
        PlayerPrefs.SetFloat(BgmKey, value);
        PlayerPrefs.Save();
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetBGMVolume(value);
        }
    }

    public void SetSFXVolume(float value)
    {
        PlayerPrefs.SetFloat(SfxKey, value);
        PlayerPrefs.Save();
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(value);
        }
    }

    public void SetMouseSensitivity(float value)
    {
        PlayerPrefs.SetFloat(SensitivityKey, value);
        PlayerPrefs.Save();

        DroneController target = droneController != null
            ? droneController
            : FindFirstObjectByType<DroneController>();
        if (target != null)
        {
            target.SetMouseSensitivity(value);
        }
    }

    public void SetDroneSpeedMultiplier(float value)
    {
        PlayerPrefs.SetFloat(SpeedKey, value);
        PlayerPrefs.Save();

        DroneController target = droneController != null
            ? droneController
            : FindFirstObjectByType<DroneController>();
        if (target != null)
        {
            target.SetSpeedMultiplier(value);
        }
    }

    public void SetDifficulty(int level)
    {
        int clamped = (level == 1) ? 1 : 0;
        PlayerPrefs.SetInt(DifficultyKey, clamped);
        PlayerPrefs.Save();

        UpdateDifficultyVisuals(clamped);

        DroneController drone = FindFirstObjectByType<DroneController>();
        if (drone != null)
        {
            drone.SetDifficultyMode(clamped == 0);
        }

        Debug.Log($"[Settings] Difficulty set to: {(clamped == 0 ? "Easy" : "Hard")}");
    }

    private void UpdateDifficultyVisuals(int level)
    {
        if (easyButton != null && easyButton.targetGraphic != null)
        {
            easyButton.targetGraphic.color = (level == 0) ? selectedColor : unselectedColor;
        }

        if (hardButton != null && hardButton.targetGraphic != null)
        {
            hardButton.targetGraphic.color = (level == 1) ? selectedColor : unselectedColor;
        }
    }

    private void ApplyMasterVolume(float value)
    {
        AudioListener.volume = value;
    }
}