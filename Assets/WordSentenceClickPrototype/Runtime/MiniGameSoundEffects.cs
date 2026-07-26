using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyFirst3D.WordSentenceClickPrototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    internal sealed class ButtonClickSound : MonoBehaviour
    {
        private const string ResourcePath = "MiniGameSoundEffects/Messenger_Select";
        private static readonly List<RaycastResult> RaycastResults = new List<RaycastResult>();

        private AudioClip _clip;
        private AudioSource _source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindFirstObjectByType<ButtonClickSound>() != null)
            {
                return;
            }

            var owner = new GameObject("[Button Click Sound]", typeof(AudioSource), typeof(ButtonClickSound));
            DontDestroyOnLoad(owner);
        }

        private void Awake()
        {
            _clip = Resources.Load<AudioClip>(ResourcePath);
            _source = GetComponent<AudioSource>();

            Debug.Assert(_clip != null, $"Button click sound not found: Resources/{ResourcePath}");
            Debug.Assert(_source != null, "ButtonClickSound requires an AudioSource.");

            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            WordSentenceClickAudioSettings.RegisterSfxSource(_source);
        }

        private void Update()
        {
            if (Mouse.current == null ||
                !Mouse.current.leftButton.wasPressedThisFrame ||
                EventSystem.current == null)
            {
                return;
            }

            var eventData = new PointerEventData(EventSystem.current)
            {
                position = Mouse.current.position.ReadValue()
            };

            RaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, RaycastResults);
            if (RaycastResults.Count == 0 || !IsButton(RaycastResults[0].gameObject))
            {
                return;
            }

            _source.PlayOneShot(_clip);
        }

        private static bool IsButton(GameObject hit)
        {
            if (hit == null)
            {
                return false;
            }

            var button = hit.GetComponentInParent<Button>();
            if (button != null)
            {
                return button.isActiveAndEnabled && button.IsInteractable();
            }

            var pressFeedback = hit.GetComponentInParent<WordSentenceClickPressFeedback>();
            return pressFeedback != null && pressFeedback.isActiveAndEnabled;
        }
    }

    internal sealed class MiniGameSoundEffects
    {
        private const string ResourcePath = "MiniGameSoundEffects/";
        private const float MessengerBubbleInterval = 0.08f;
        private const float TypingInterval = 0.055f;

        private readonly AudioSource _source;
        private readonly float _volume;
        private readonly AudioClip _start;
        private readonly AudioClip _action;
        private readonly AudioClip _mistake;
        private readonly AudioClip _success;
        private readonly AudioClip _timeout;
        private readonly AudioClip _chatOpen;
        private readonly AudioClip _messageSend;
        private readonly AudioClip _messageReceive;
        private readonly AudioClip _notification;
        private readonly AudioClip _typing;
        private readonly AudioClip _select;
        private readonly AudioClip _messageFailed;
        private float _lastMessengerBubbleAt = float.NegativeInfinity;
        private float _lastTypingAt = float.NegativeInfinity;

        private MiniGameSoundEffects(GameObject owner, bool messenger, float volume)
        {
            _volume = Mathf.Clamp01(volume);
            _source = owner.GetComponent<AudioSource>();
            if (_source == null)
            {
                _source = owner.AddComponent<AudioSource>();
            }

            _source.playOnAwake = false;
            _source.loop = false;
            _source.pitch = 1f;
            _source.volume = 1f;
            _source.spatialBlend = 0f;
            _source.dopplerLevel = 0f;
            _source.bypassEffects = true;
            _source.bypassListenerEffects = true;
            _source.bypassReverbZones = true;
            WordSentenceClickAudioSettings.RegisterSfxSource(_source);

            if (messenger)
            {
                _chatOpen = LoadClip("Messenger_ChatOpen");
                _messageSend = LoadClip("Messenger_Send");
                _messageReceive = LoadClip("Messenger_Receive");
                _notification = LoadClip("Messenger_Notification");
                _typing = LoadClip("Messenger_Typing");
                _select = LoadClip("Messenger_Select");
                _messageFailed = LoadClip("Messenger_Failed");
                return;
            }

            _start = LoadClip("Cute_Start");
            _action = LoadClip("Cute_Action");
            _mistake = LoadClip("Cute_Mistake");
            _success = LoadClip("Cute_Success");
            _timeout = LoadClip("Cute_Timeout");
        }

        public static MiniGameSoundEffects CreateCute(GameObject owner, float volume = 0.35f)
        {
            return new MiniGameSoundEffects(owner, false, volume);
        }

        public static MiniGameSoundEffects CreateMessenger(GameObject owner, float volume = 0.35f)
        {
            return new MiniGameSoundEffects(owner, true, volume);
        }

        public void PlayStart() => Play(_start);
        public void PlayAction() => Play(_action);
        public void PlayMistake() => Play(_mistake);
        public void PlaySuccess() => Play(_success);
        public void PlayTimeout() => Play(_timeout);
        public void PlayChatOpen() => Play(_chatOpen);
        public void PlayNotification() => Play(_notification);
        public void PlaySelect() => Play(_select);
        public void PlayMessageFailed() => Play(_messageFailed);

        public void PlayMessageSend()
        {
            PlayMessengerBubble(_messageSend);
        }

        public void PlayMessageReceive()
        {
            PlayMessengerBubble(_messageReceive);
        }

        public void PlayTyping()
        {
            var now = Time.unscaledTime;
            if (now - _lastTypingAt < TypingInterval)
            {
                return;
            }

            _lastTypingAt = now;
            Play(_typing, 0.5f);
        }

        private void PlayMessengerBubble(AudioClip clip)
        {
            var now = Time.unscaledTime;
            if (now - _lastMessengerBubbleAt < MessengerBubbleInterval)
            {
                return;
            }

            _lastMessengerBubbleAt = now;
            Play(clip);
        }

        private void Play(AudioClip clip, float volumeScale = 1f)
        {
            if (_source != null && clip != null)
            {
                _source.PlayOneShot(clip, _volume * Mathf.Clamp01(volumeScale));
            }
        }

        private static AudioClip LoadClip(string clipName)
        {
            var clip = Resources.Load<AudioClip>(ResourcePath + clipName);
            if (clip == null)
            {
                Debug.LogWarning($"Mini game sound effect not found: {clipName}");
            }

            return clip;
        }
    }

    internal static class WordSentenceClickAudioSettings
    {
        private const string VideoVolumeKey = "MyFirst3D.WordSentenceClickPrototype.VideoVolume";
        private const string BgmVolumeKey = "MyFirst3D.WordSentenceClickPrototype.BgmVolume";
        private const string SfxVolumeKey = "MyFirst3D.WordSentenceClickPrototype.SfxVolume";

        private const float DefaultVideoVolume = 1f;
        private const float DefaultBgmVolume = 0.5f;
        private const float DefaultSfxVolume = 1f;

        private static bool _loaded;
        private static float _videoVolume = DefaultVideoVolume;
        private static float _bgmVolume = DefaultBgmVolume;
        private static float _sfxVolume = DefaultSfxVolume;
        private static readonly HashSet<AudioSource> RegisteredSfxSources = new HashSet<AudioSource>();

        public static event Action Changed;

        public static float VideoVolume
        {
            get
            {
                EnsureLoaded();
                return _videoVolume;
            }
        }

        public static float BgmVolume
        {
            get
            {
                EnsureLoaded();
                return _bgmVolume;
            }
        }

        public static float SfxVolume
        {
            get
            {
                EnsureLoaded();
                return _sfxVolume;
            }
        }

        public static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            _videoVolume = ClampVolume(PlayerPrefs.GetFloat(VideoVolumeKey, DefaultVideoVolume));
            _bgmVolume = ClampVolume(PlayerPrefs.GetFloat(BgmVolumeKey, DefaultBgmVolume));
            _sfxVolume = ClampVolume(PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume));
            _loaded = true;
        }

        public static void SetVideoVolume(float volume)
        {
            SetVolume(ref _videoVolume, VideoVolumeKey, volume);
        }

        public static void SetBgmVolume(float volume)
        {
            SetVolume(ref _bgmVolume, BgmVolumeKey, volume);
        }

        public static void SetSfxVolume(float volume)
        {
            SetVolume(ref _sfxVolume, SfxVolumeKey, volume);
            ApplySfxVolume();
        }

        public static void RegisterSfxSource(AudioSource source)
        {
            if (source == null)
            {
                return;
            }

            EnsureLoaded();
            RegisteredSfxSources.Add(source);
            ApplySfxVolume(source);
        }

        private static void ApplySfxVolume()
        {
            RegisteredSfxSources.RemoveWhere(source => source == null);
            foreach (var source in RegisteredSfxSources)
            {
                ApplySfxVolume(source);
            }
        }

        private static void ApplySfxVolume(AudioSource source)
        {
            if (source == null)
            {
                return;
            }

            source.volume = _sfxVolume;
            if (_sfxVolume <= 0f && source.isPlaying)
            {
                source.Stop();
            }
        }

        private static void SetVolume(ref float target, string key, float volume)
        {
            EnsureLoaded();
            var clamped = ClampVolume(volume);
            if (Mathf.Approximately(target, clamped))
            {
                return;
            }

            target = clamped;
            PlayerPrefs.SetFloat(key, clamped);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static float ClampVolume(float volume)
        {
            return float.IsNaN(volume) ? 0f : Mathf.Clamp01(volume);
        }
    }
}
