using UnityEngine;

namespace ExplorersOfTheRuins.Core
{
       public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource ambientSource;

        [Header("Settings")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 1f;
        [Range(0f, 1f)]
        [SerializeField] private float musicVolume = 0.5f;
        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 0.8f;

        private float musicFadeSpeed = 1f;
        private float targetMusicVolume;
        private bool isFading = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }

            if (ambientSource == null)
            {
                ambientSource = gameObject.AddComponent<AudioSource>();
                ambientSource.loop = true;
                ambientSource.playOnAwake = false;
            }
        }

        private void Update()
        {
            if (isFading)
            {
                musicSource.volume = Mathf.MoveTowards(
                    musicSource.volume,
                    targetMusicVolume,
                    musicFadeSpeed * Time.unscaledDeltaTime
                );

                if (Mathf.Approximately(musicSource.volume, targetMusicVolume))
                {
                    isFading = false;
                    if (targetMusicVolume <= 0f)
                    {
                        musicSource.Stop();
                    }
                }
            }
        }

        public void PlayMusic(AudioClip clip, float fadeInDuration = 1f)
        {
            if (musicSource.clip == clip && musicSource.isPlaying) return;

            musicSource.clip = clip;
            musicSource.volume = 0f;
            musicSource.Play();

            targetMusicVolume = musicVolume * masterVolume;
            musicFadeSpeed = targetMusicVolume / Mathf.Max(fadeInDuration, 0.01f);
            isFading = true;
        }

        public void StopMusic(float fadeOutDuration = 1f)
        {
            targetMusicVolume = 0f;
            musicFadeSpeed = musicSource.volume / Mathf.Max(fadeOutDuration, 0.01f);
            isFading = true;
        }


        public void PlaySFX(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null) return;
            sfxSource.PlayOneShot(clip, volumeScale * sfxVolume * masterVolume);
        }

        public void PlaySFXAtPoint(AudioClip clip, Vector3 position, float volumeScale = 1f)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, position, volumeScale * sfxVolume * masterVolume);
        }

        public void PlayAmbient(AudioClip clip, float volume = 0.3f)
        {
            ambientSource.clip = clip;
            ambientSource.volume = volume * masterVolume;
            ambientSource.Play();
        }

        public void StopAmbient()
        {
            ambientSource.Stop();
        }

        public void SetMasterVolume(float vol)
        {
            masterVolume = Mathf.Clamp01(vol);
            UpdateVolumes();
        }

        public void SetMusicVolume(float vol)
        {
            musicVolume = Mathf.Clamp01(vol);
            UpdateVolumes();
        }

        public void SetSFXVolume(float vol)
        {
            sfxVolume = Mathf.Clamp01(vol);
        }

        private void UpdateVolumes()
        {
            if (!isFading)
            {
                musicSource.volume = musicVolume * masterVolume;
            }
            ambientSource.volume = ambientSource.volume;
        }
    }
}
