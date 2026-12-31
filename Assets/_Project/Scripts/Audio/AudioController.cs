using System.Collections.Generic;
using UnityEngine;
using SpaceScape.Services;

namespace SpaceScape.Audio
{
    /// <summary>
    /// Controla musica e efeitos sonoros usando os volumes das configuracoes.
    /// Deve ficar na cena 01_Authentication ou em um GameObject persistente.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [AddComponentMenu("Space Scape/Audio/Audio Controller")]
    public sealed class AudioController : MonoBehaviour
    {
        public static AudioController Instance { get; private set; }

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource[] sfxSources;
        [SerializeField] private int sfxPoolSize = 4;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureAudioSources();
        }

        private void OnEnable()
        {
            SettingsService.MasterVolumeChanged += OnMasterVolumeChanged;
            SettingsService.MusicVolumeChanged += OnMusicVolumeChanged;
            SettingsService.SfxVolumeChanged += OnSfxVolumeChanged;
            ApplyVolumes();
        }

        private void OnDisable()
        {
            SettingsService.MasterVolumeChanged -= OnMasterVolumeChanged;
            SettingsService.MusicVolumeChanged -= OnMusicVolumeChanged;
            SettingsService.SfxVolumeChanged -= OnSfxVolumeChanged;
        }

        private void OnMasterVolumeChanged(float _)
        {
            ApplyVolumes();
        }

        private void OnMusicVolumeChanged(float _)
        {
            ApplyVolumes();
        }

        private void OnSfxVolumeChanged(float _)
        {
            ApplyVolumes();
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource == null)
            {
                return;
            }

            if (musicSource.isPlaying && musicSource.clip == clip && musicSource.loop == loop)
            {
                return;
            }

            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.volume = SettingsService.MusicVolume;
            musicSource.Play();
        }

        public void StopMusic()
        {
            musicSource?.Stop();
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (clip == null || sfxSources == null)
            {
                return;
            }

            AudioSource availableSource = null;
            foreach (AudioSource source in sfxSources)
            {
                if (source != null && !source.isPlaying)
                {
                    availableSource = source;
                    break;
                }
            }

            if (availableSource == null)
            {
                return;
            }

            availableSource.volume = SettingsService.SfxVolume * Mathf.Clamp(volumeScale, 0f, 2f);
            availableSource.pitch = Mathf.Clamp(pitch, 0.1f, 3f);
            availableSource.clip = clip;
            availableSource.Play();
        }

        public void StopAllSfx()
        {
            if (sfxSources == null)
            {
                return;
            }

            foreach (AudioSource source in sfxSources)
            {
                source?.Stop();
            }
        }

        private void ApplyVolumes()
        {
            AudioListener.volume = SettingsService.MasterVolume;

            if (musicSource != null)
            {
                musicSource.volume = SettingsService.MusicVolume;
            }

            if (sfxSources != null)
            {
                foreach (AudioSource source in sfxSources)
                {
                    if (source != null)
                    {
                        source.volume = SettingsService.SfxVolume;
                    }
                }
            }
        }

        private void EnsureAudioSources()
        {
            if (musicSource == null)
            {
                GameObject musicObject = new GameObject("MusicSource");
                musicObject.transform.SetParent(transform, false);
                musicSource = musicObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
            }

            int poolSize = Mathf.Clamp(sfxPoolSize, 1, 16);
            List<AudioSource> sources = new List<AudioSource>();

            if (sfxSources != null)
            {
                foreach (AudioSource source in sfxSources)
                {
                    if (source != null)
                    {
                        sources.Add(source);
                    }
                }
            }

            while (sources.Count < poolSize)
            {
                GameObject sfxObject = new GameObject($"SfxSource_{sources.Count + 1}");
                sfxObject.transform.SetParent(transform, false);
                AudioSource source = sfxObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                sources.Add(source);
            }

            sfxSources = sources.ToArray();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
