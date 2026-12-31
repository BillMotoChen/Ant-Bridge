using System;
using UnityEngine;

namespace AntBridge
{
    /// <summary>
    /// Plays the music and the sound effects. Each scene has one, but only the first stays,
    /// so the music keeps playing from Home into the game.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        private const int Voices = 8; // sound effects that can be heard at the same time

        private static GameAudio instance;

        [SerializeField] private SoundList sounds;

        private readonly AudioSource[] voices = new AudioSource[Voices];
        private readonly float[] nextTimes = new float[Enum.GetValues(typeof(SoundId)).Length];
        private AudioSource music;
        private int nextVoice;
        private bool isSoundOn = true;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < Voices; i++) voices[i] = AddSource();
            music = AddSource();
            music.loop = true;
            music.clip = sounds.Music;
            music.volume = sounds.MusicVolume;
        }

        private AudioSource AddSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        /// <summary>Uses the choices the player made in the settings.</summary>
        public static void Apply(PlayerData player)
        {
            if (instance == null) return;
            instance.isSoundOn = player.soundOn;
            AudioSource music = instance.music;
            if (!player.musicOn) music.Pause();
            else if (!music.isPlaying)
            {
                music.UnPause(); // goes on where it was
                if (!music.isPlaying) music.Play();
            }
        }

        public static void Play(SoundId id)
        {
            if (instance != null && instance.isSoundOn) instance.PlayVoice(id);
        }

        private void PlayVoice(SoundId id)
        {
            SoundList.Entry sound = sounds.Find(id);
            if (sound == null || sound.clip == null || Time.unscaledTime < nextTimes[(int)id]) return;

            nextTimes[(int)id] = Time.unscaledTime + sound.minInterval;
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            voice.clip = sound.clip;
            voice.volume = sound.volume;
            voice.pitch = 1f + UnityEngine.Random.Range(-sound.pitchChange, sound.pitchChange);
            voice.Play();
        }
    }
}
