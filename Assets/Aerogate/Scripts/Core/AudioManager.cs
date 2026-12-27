using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Menu Audio Clips")]
    [SerializeField] private AudioClip menuBGM;
    [SerializeField] private AudioClip buttonHoverClip;
    [SerializeField] private AudioClip buttonClickClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        ApplySavedVolumes();
        PlayMenuBGM();
    }

    public void ApplySavedVolumes()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        SetBGMVolume(PlayerPrefs.GetFloat("BGMVolume", 1f));
        SetSFXVolume(PlayerPrefs.GetFloat("SFXVolume", 1f));
    }

    public void SetBGMVolume(float value)
    {
        if (bgmSource != null)
        {
            bgmSource.volume = Mathf.Clamp01(value);
        }
    }

    public void SetSFXVolume(float value)
    {
        if (sfxSource != null)
        {
            sfxSource.volume = Mathf.Clamp01(value);
        }
    }

    public void PlayMenuBGM()
    {
        if (bgmSource == null || menuBGM == null) return;

        bgmSource.clip = menuBGM;
        bgmSource.loop = true;
        if (!bgmSource.isPlaying)
        {
            bgmSource.Play();
        }
    }

    public void PlayButtonHover()
    {
        if (sfxSource == null || buttonHoverClip == null) return;
        sfxSource.PlayOneShot(buttonHoverClip);
    }

    public void PlayButtonClick()
    {
        if (sfxSource == null || buttonClickClip == null) return;
        sfxSource.PlayOneShot(buttonClickClip);
    }
} 