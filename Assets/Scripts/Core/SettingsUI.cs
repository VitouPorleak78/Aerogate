using UnityEngine;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject settingsPanel;

    [Header("Volume Sliders")]
    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider sfxSlider;

    private const string MasterKey = "MasterVolume";
    private const string BgmKey = "BGMVolume";
    private const string SfxKey = "SFXVolume";
    private const string DifficultyKey = "Difficulty"; // 0 = Easy, 1 = Hard

    void Start()
    {
        // Load saved values (defaults to 1f for volume, 0 for Easy)
        float master = PlayerPrefs.GetFloat(MasterKey, 1f);
        float bgm = PlayerPrefs.GetFloat(BgmKey, 1f);
        float sfx = PlayerPrefs.GetFloat(SfxKey, 1f);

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

        ApplyMasterVolume(master);
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(true);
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
        // Hook your AudioManager BGM source or AudioMixer here later
    }

    public void SetSFXVolume(float value)
    {
        PlayerPrefs.SetFloat(SfxKey, value);
        PlayerPrefs.Save();
        // Hook your AudioManager SFX source or AudioMixer here later
    }

    public void SetDifficulty(int level)
    {
        PlayerPrefs.SetInt(DifficultyKey, level);
        PlayerPrefs.Save();
        Debug.Log($"[Settings] Difficulty set to: {(level == 0 ? "Easy" : "Hard")}");
    }

    private void ApplyMasterVolume(float value)
    {
        AudioListener.volume = value;
    }
}