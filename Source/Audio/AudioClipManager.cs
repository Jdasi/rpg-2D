using Aleya.Audio;
using Aleya.Serialization;
using RPG.Core;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Audio;

internal class AudioClipManager
{
    private const int CACHE_SIZE = 5;
    private const float BASE_UI_CLIP_VOLUME = 0.25f;

    [NotNull] private static AudioClipManager? _instance = null;

    private readonly SoundEffect[] _clipCache;
    private readonly SoundEffect[] _uiClips;

    private int _nextClipSlot;
    private uint _lastUIClipFrame;
    private UIAudioClips? _lastUIAudioClip;

    public AudioClipManager()
    {
        _instance = this;
        _clipCache = new SoundEffect[CACHE_SIZE];
        _uiClips = new SoundEffect[(int)UIAudioClips.Count];

        for (int i = 0; i < _uiClips.Length; ++i)
        {
            var clip = _uiClips[i] = new SoundEffect($"Sfx/UI/Blik_{i}.mp3");
            clip.Volume = BASE_UI_CLIP_VOLUME;
        }
    }

    public static void Play(string name, float volume = 1)
    {
        var sfx = new SoundEffect($"Sfx/{name}") { Volume = volume };
        sfx.Play();

        _instance._clipCache[_instance._nextClipSlot++] = sfx;

        if (_instance._nextClipSlot >= _instance._clipCache.Length)
        {
            _instance._nextClipSlot = 0;
        }
    }

    public static void Play(PropertyTree? param1, PropertyTree? param2)
    {
        Log.Assert(param1 != null, LogChannel.AudioClipManager, $"Play - param1 was null");
        Play(param1.AsString(), param2?.AsFloat() ?? 1);
    }

    public static void Play(UIAudioClips clip, float volume = BASE_UI_CLIP_VOLUME)
    {
        if (Time.Frame - _instance._lastUIClipFrame < 3
            && clip == _instance._lastUIAudioClip)
        {
            return;
        }

        _instance._lastUIClipFrame = Time.Frame;
        _instance._lastUIAudioClip = clip;

        var soundEffect = _instance._uiClips[(int)clip];
        soundEffect.Volume = volume;
        soundEffect.Play();
    }
}
