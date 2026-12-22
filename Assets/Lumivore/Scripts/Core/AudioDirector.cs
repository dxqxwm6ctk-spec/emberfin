using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector I { get; private set; }
        readonly Dictionary<string, AudioClip> clips = new();
        AudioSource[] pool; AudioSource a, b; int next; float duck = 1;
        public static AudioDirector Create(GameCatalog cat, Transform parent)
        {
            var d = new GameObject("Audio").AddComponent<AudioDirector>(); d.transform.SetParent(parent); I = d;
            foreach (var c in cat.sfx) if (c) d.clips[c.name] = c;
            d.pool = new AudioSource[12]; for (int i = 0; i < 12; i++) d.pool[i] = d.gameObject.AddComponent<AudioSource>();
            d.a = d.gameObject.AddComponent<AudioSource>(); d.b = d.gameObject.AddComponent<AudioSource>(); d.a.loop = d.b.loop = true; return d;
        }
        public void Music(AudioClip c) { if (a.clip == c && a.isPlaying) return; (a, b) = (b, a); a.clip = c; a.volume = 0; a.Play(); }
        public static void Play(string n, float vol = 1, float pitch = 1)
        {
            if (!I || !I.clips.TryGetValue(n, out var c)) return;
            var s = I.pool[I.next = (I.next + 1) % I.pool.Length]; s.clip = c; s.volume = vol * SaveService.Data.sfx; s.pitch = pitch; s.Play();
        }
        public static void Duck(float to) { if (I) I.duck = Mathf.Min(I.duck, to); }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; duck = Mathf.MoveTowards(duck, 1, dt * .7f); float v = SaveService.Data.music * .55f * duck;
            a.volume = Mathf.MoveTowards(a.volume, v, dt * .6f); b.volume = Mathf.MoveTowards(b.volume, 0, dt * .5f); if (b.volume <= 0 && b.isPlaying) b.Stop();
        }
    }
}
