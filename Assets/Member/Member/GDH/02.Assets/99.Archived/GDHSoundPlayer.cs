using GGMLib.SoundSystem;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GDH
{
    public class GDHSoundPlayer : MonoBehaviour
    {
        [Serializable]
        public class Clip
        {
            public string name;
            public SoundClipSO clipSO;
        }

        [SerializeField] private SoundPlayer soundPlayer;
        [SerializeField] private Clip[] clips;

        private Dictionary<string, SoundClipSO> _audioDict = new Dictionary<string, SoundClipSO>();

        private void Awake()
        {
            foreach(var clip in clips)
            {
                _audioDict.Add(clip.name, clip.clipSO);
            }
        }

        public void PlaySound(string name)
        {
            _audioDict.TryGetValue(name, out SoundClipSO sound);
            soundPlayer.PlaySound(sound);
        }

        public void StopSound()
        {
            soundPlayer.ForceStopSound();
        }
    }
}
