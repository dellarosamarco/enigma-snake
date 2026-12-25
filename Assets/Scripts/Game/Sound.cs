using System.Collections.Generic;
using UnityEngine;

namespace EnigmaSnake
{
    /// <summary>Sounds and music from Resources/Audio. A missing sound becomes a short beep, missing music is silence.</summary>
    public sealed class Sound : MonoBehaviour
    {
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private AudioSource effects;
        private AudioSource music;
        private string track = "";
        private const float MusicVolume = 0.45f;

        public bool EffectsOn = true;
        private bool musicOn = true;

        private void Awake()
        {
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0;
        }

        public void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (!EffectsOn) return;
            AudioClip clip;
            if (!clips.TryGetValue(name, out clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                if (clip == null)
                {
                    Art.Missing.Add("audio " + name);
                    clip = Beep(name);
                }
                clips[name] = clip;
            }
            effects.pitch = pitch;
            effects.PlayOneShot(clip, volume);
        }

        public bool MusicOn
        {
            get { return musicOn; }
            set
            {
                musicOn = value;
                if (music.clip == null) return;
                if (musicOn && !music.isPlaying) music.Play();
                else if (!musicOn) music.Pause();
            }
        }

        public void PlayMusic(string name)
        {
            if (track == name) return;
            track = name;
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) Art.Missing.Add("audio " + name);
            music.Stop();
            music.clip = clip;
            music.volume = 0;
            if (clip != null && musicOn) music.Play();
        }

        private void Update()
        {
            if (music.volume < MusicVolume) music.volume = Mathf.Min(MusicVolume, music.volume + Time.unscaledDeltaTime * 0.4f);
        }

        private static AudioClip Beep(string name)
        {
            const int rate = 22050;
            int hash = 0;
            foreach (char c in name) hash = (hash * 31 + c) & 0xFFFF;
            float hz = 260 + hash % 12 * 45;
            var data = new float[rate / 12];
            for (int i = 0; i < data.Length; i++)
                data[i] = Mathf.Sin(i * hz * 2 * Mathf.PI / rate) * 0.25f * (1 - i / (float)data.Length);
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
