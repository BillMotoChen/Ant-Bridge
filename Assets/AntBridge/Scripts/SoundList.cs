using System;
using System.Collections.Generic;
using UnityEngine;

namespace AntBridge
{
    /// <summary>The music and all sound effects. Drag another clip in to replace one.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Sound List")]
    public class SoundList : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SoundId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Plays a little higher or lower each time, so it does not get boring.")]
            [Range(0f, 0.3f)] public float pitchChange = 0.05f;
            [Tooltip("Seconds before it may play again. Keeps six ants from being six times as loud.")]
            public float minInterval = 0.05f;
        }

        [Header("Music")]
        [Tooltip("Placeholder. Drag the final music in here.")]
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.4f;

        [SerializeField] private List<Entry> sounds = new();

        public AudioClip Music => music;
        public float MusicVolume => musicVolume;

        public Entry Find(SoundId id)
        {
            foreach (Entry entry in sounds)
                if (entry.id == id) return entry;
            return null;
        }
    }
}
