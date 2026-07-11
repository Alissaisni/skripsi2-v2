using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class MusicManager : MonoBehaviour
{
    private const string PLAYER_PREFS_MUSIC_VOLUME = "MusicVolume";


    public static MusicManager Instance { get; private set; }

    private const float VOLUME_STEP = 0.2f; // 6 tingkat: 0/20/40/60/80/100%
    private const float MAX_VOLUME = 1f;

    private AudioSource audioSource;
    private float volume = MAX_VOLUME;

    private void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();

        volume = Mathf.Clamp(PlayerPrefs.GetFloat(PLAYER_PREFS_MUSIC_VOLUME, MAX_VOLUME), 0f, MAX_VOLUME);
        audioSource.volume = volume * volume; // kurva kuadrat biar penurunan kerasa lebih natural di telinga

        AudioClip bgm = Resources.Load<AudioClip>("BGM_01");
        if (bgm != null)
        {
            audioSource.clip = bgm;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    public void ChangeVolume()
    {
        volume = Mathf.Round((volume + VOLUME_STEP) * 10f) / 10f;
        if (volume > MAX_VOLUME)
        {
            volume = 0f;
        }
        audioSource.volume = volume * volume;

        PlayerPrefs.SetFloat(PLAYER_PREFS_MUSIC_VOLUME, volume);
        PlayerPrefs.Save();
    }

    public void StopMusic() => audioSource.Stop();
    public void PlayMusic() { if (!audioSource.isPlaying) audioSource.Play(); }

    public float GetVolume()
    {
        return volume;
    }

}
