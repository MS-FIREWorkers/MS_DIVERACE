�ｿusing System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// ==================================================
// ----- Audio Manager -----
// ==================================================

// 髻ｳ縺ｮ蜀咲函��GM繝ｻSE�峨→AudioMixer縺ｮ髻ｳ驥冗ｮ｡逅�ｒ諡�ｽ薙☆繧九せ繧ｯ繝ｪ繝励ヨ�医す繝ｳ繧ｰ繝ｫ繝医Φ�
//
// 繝ｻ髻ｳ縺ｮ險ｭ螳壹�AudioData��criptableObject�峨〒邂｡逅�☆繧
// 繝ｻAudioId縺ｨAudioData縺ｮ蟇ｾ蠢懊�AudioLibrary��criptableObject�峨〒荳蜈�ｮ｡逅�☆繧
// 繝ｻBGM縺ｯAudioSource繧2縺､菴ｿ縺�√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医�繝輔ぉ繝ｼ繝峨う繝ｳ縺ｧ蛻�ｊ譖ｿ縺医ｋ
// 繝ｻSE縺ｯAudioSource縺ｮ繝励�繝ｫ縺九ｉ蜀咲函縺吶ｋ�医Ν繝ｼ繝励☆繧鬼E繧ょ�逕溘〒縺阪√ヵ繧ｧ繝ｼ繝峨う繝ｳ繝ｻ繝輔ぉ繝ｼ繝峨い繧ｦ繝医↓蟇ｾ蠢懊☆繧具ｼ
// 繝ｻ繧ｷ繝ｼ繝ｳ繧偵∪縺溘＞縺ｧ蟶ｸ鬧舌☆繧具ｼ�ontDestroyOnLoad�峨ゅす繝ｼ繝ｳ縺ｫ縺ｯ1縺､縺縺鷹�鄂ｮ縺吶ｋ縺薙→
//
// 菴ｿ縺�婿�
//   AudioManager.Instance.PlayBGM(bgmData, fadeOutTime: 1f, fadeInTime: 1f);
//   AudioManager.Instance.StopBGM(fadeOutTime: 1f);
//   AudioManager.Instance.PlaySE(seData);
//   AudioManager.Instance.PlaySEAt(seData, position);
//   AudioManager.Instance.StopSE(seData);                     // AudioData縺ｫ險ｭ螳壹＠縺溘ヵ繧ｧ繝ｼ繝峨い繧ｦ繝域凾髢薙〒蛛懈ｭ｢
//   AudioManager.Instance.StopSE(seData, fadeOutTime: 0.5f);  // 繝輔ぉ繝ｼ繝峨い繧ｦ繝域凾髢薙ｒ謖�ｮ壹＠縺ｦ蛛懈ｭ｢
//   AudioManager.Instance.StopAllSE();                        // 蜀咲函荳ｭ縺ｮ縺吶∋縺ｦ縺ｮSE繧貞●豁｢
//
// AudioId縺ｧ謖�ｮ壹☆繧句ｴ蜷茨ｼ
//   AudioManager.Instance.PlayBGM(AudioId.BgmTest, fadeOutTime: 1f, fadeInTime: 1f);
//   AudioManager.Instance.PlaySE(AudioId.PlayerJump);
//   AudioManager.Instance.PlaySEAt(AudioId.PlayerJump, position);
//   AudioManager.Instance.StopSE(AudioId.PlayerJump);

[DefaultExecutionOrder(-100)] // ManagedAudioSource縺ｪ縺ｩ縲∽ｻ悶�繧ｹ繧ｯ繝ｪ繝励ヨ縺ｮAwake繧医ｊ蜈医↓蛻晄悄蛹悶☆繧
public class AudioManager : MonoBehaviour
{
    // ==================================================
    // ----- Singleton -----
    // ==================================================

    public static AudioManager Instance { get; private set; }


    // ==================================================
    // ----- Inspector Settings -----
    // ==================================================

    [Header("AudioMixer")]
    [Tooltip("髻ｳ驥冗ｮ｡逅�↓菴ｿ逕ｨ縺吶ｋAudioMixer")]
    [SerializeField] private AudioMixer _audioMixer;

    [Header("蜈ｬ髢九ヱ繝ｩ繝｡繝ｼ繧ｿ蜷")]
    [Tooltip("Master髻ｳ驥上�蜈ｬ髢九ヱ繝ｩ繝｡繝ｼ繧ｿ蜷")]
    [SerializeField] private string _masterVolumeParameter = "MasterVolume";

    [Tooltip("BGM髻ｳ驥上�蜈ｬ髢九ヱ繝ｩ繝｡繝ｼ繧ｿ蜷")]
    [SerializeField] private string _bgmVolumeParameter = "BGMVolume";

    [Tooltip("SE髻ｳ驥上�蜈ｬ髢九ヱ繝ｩ繝｡繝ｼ繧ｿ蜷")]
    [SerializeField] private string _seVolumeParameter = "SEVolume";

    [Header("蜃ｺ蜉帛�Mixer繧ｰ繝ｫ繝ｼ繝")]
    [Tooltip("譛ｪ險ｭ螳壹�蝣ｴ蜷医�縲、udioMixer縺ｮMaster/BGM繧呈爾縺励※菴ｿ逕ｨ縺吶ｋ")]
    [SerializeField] private AudioMixerGroup _bgmGroup;

    [Tooltip("譛ｪ險ｭ螳壹�蝣ｴ蜷医�縲、udioMixer縺ｮMaster/SE繧呈爾縺励※菴ｿ逕ｨ縺吶ｋ")]
    [SerializeField] private AudioMixerGroup _seGroup;

    [Header("SE繝励�繝ｫ")]
    [Tooltip("襍ｷ蜍墓凾縺ｫ逕ｨ諢上☆繧帰udioSource縺ｮ謨ｰ")]
    [SerializeField, Min(1)] private int _initialSePoolSize = 8;

    [Tooltip("蜷梧凾縺ｫ蜀咲函縺ｧ縺阪ｋSE縺ｮ荳企剞縲りｶ�∴縺溷ｴ蜷医�蜿､縺ТE縺九ｉ荳頑嶌縺阪☆繧具ｼ医Ν繝ｼ繝嶺ｸｭ縺ｮSE縺ｯ縲√〒縺阪ｋ縺縺台ｸ頑嶌縺阪＠縺ｪ縺�ｼ")]
    [SerializeField, Min(1)] private int _maxSePoolSize = 24;

    [Header("SE繝輔ぉ繝ｼ繝")]
    [Tooltip("SE縺ｮ繝輔ぉ繝ｼ繝峨〒縲∫┌髻ｳ縺ｨ縺ｿ縺ｪ縺咎浹驥擾ｼ�B�峨ょ､縺悟ｰ上＆縺�⊇縺ｩ縲√ヵ繧ｧ繝ｼ繝峨�邨ゅｏ繧翫∪縺ｧ髻ｳ縺悟ｰ上＆縺上↑繧顔ｶ壹￠繧九ら洒縺�ヵ繧ｧ繝ｼ繝峨〒蛻�ｌ縺ｦ閨槭％縺医ｋ蝣ｴ蜷医�縲∝ｰ上＆縺上☆繧具ｼ井ｾ具ｼ-60�")]
    [SerializeField, Range(-80f, -10f)] private float _seFadeFloorDb = -60f;

    [Header("AudioLibrary")]
    [Tooltip("AudioId縺ｨAudioData縺ｮ蟇ｾ蠢懆｡ｨ縲る壼ｸｸ縺ｯ1縺､縲ゅき繝�ざ繝ｪ縺斐→縺ｫ蛻�￠繧句ｴ蜷医�隍�焚逋ｻ骭ｲ縺吶ｋ")]
    [SerializeField] private AudioLibrary[] _libraries;


    // ==================================================
    // ----- Private Variables -----
    // ==================================================

    // BGM 1譛ｬ蛻��蜀咲函迥ｶ諷具ｼ医ヵ繧ｧ繝ｼ繝牙�繧頑崛縺育畑縺ｫ2縺､菴ｿ逕ｨ縺吶ｋ�
    private class BgmChannel
    {
        public AudioSource _source;
        public AudioData _data;
        public float _level;       // 繝輔ぉ繝ｼ繝我ｿよ焚�0�1�
        public float _targetLevel; // 繝輔ぉ繝ｼ繝峨�逶ｮ讓吝､
        public Coroutine _fade;
    }

    private readonly BgmChannel[] _bgmChannels = new BgmChannel[2];
    private int _activeBgmIndex;

    // SE 1縺､蛻��蜀咲函迥ｶ諷具ｼ医�繝ｼ繝ｫ蜀��AudioSource縺斐→縺ｫ1縺､菴ｿ逕ｨ縺吶ｋ�
    private class SeChannel
    {
        public AudioSource _source;
        public AudioData _data;       // 蜀咲函荳ｭ縺ｮAudioData�亥�逕溘＠縺ｦ縺�↑縺代ｌ縺ｰnull�
        public bool _isFadingOut;     // 繝輔ぉ繝ｼ繝峨い繧ｦ繝医＠縺ｦ蛛懈ｭ｢縺励※縺�ｋ譛荳ｭ縺九←縺�°
        public Coroutine _fade;
        public Coroutine _autoFadeOut; // 自動フェードアウト開始までの待機用
    }

    private readonly List<SeChannel> _sePool = new List<SeChannel>();
    private int _seOverwriteIndex;

    // AudioId縺ｨAudioData縺ｮ蟇ｾ蠢懆｡ｨ�郁ｵｷ蜍墓凾縺ｫAudioLibrary縺九ｉ菴懈�縺吶ｋ�
    private readonly Dictionary<AudioId, AudioData> _audioTable = new Dictionary<AudioId, AudioData>();


    // ==================================================
    // ----- Properties -----
    // ==================================================

    // 迴ｾ蝨ｨ蜀咲函荳ｭ�医ヵ繧ｧ繝ｼ繝峨う繝ｳ荳ｭ繧貞性繧�峨�BGM縲ょ�逕溘＠縺ｦ縺�↑縺代ｌ縺ｰnull
    public AudioData CurrentBGM
    {
        get
        {
            BgmChannel active = _bgmChannels[_activeBgmIndex];
            return (active != null && active._targetLevel > 0f) ? active._data : null;
        }
    }


    // ==================================================
    // ----- Unity Standard Methods -----
    // ==================================================

    // Domain Reload繧堤┌蜉ｹ縺ｫ縺励◆蝣ｴ蜷医〒繧ゅ∝燕蝗槭�Instance縺梧ｮ九ｉ縺ｪ縺�ｈ縺�↓縺吶ｋ
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        Instance = null;
    }

    private void Awake()
    {
        // 縺吶〒縺ｫ蛻･縺ｮAudioManager縺悟ｭ伜惠縺吶ｋ蝣ｴ蜷医�縲√％縺ｮGameObject繧堤ｴ譽�☆繧
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // DontDestroyOnLoad縺ｯ繝ｫ繝ｼ繝医�GameObject縺ｫ縺励°驕ｩ逕ｨ縺輔ｌ縺ｪ縺
        if (transform.parent != null)
        {
            transform.SetParent(null);
        }

        DontDestroyOnLoad(gameObject);

        ResolveMixerGroups();
        CreateBgmChannels();
        CreateSePool();
        BuildAudioTable();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    // ==================================================
    // ----- Initialization -----
    // ==================================================

    // Inspector縺ｧ譛ｪ險ｭ螳壹�蝣ｴ蜷医、udioMixer縺九ｉ繧ｰ繝ｫ繝ｼ繝励ｒ蜿門ｾ励☆繧
    private void ResolveMixerGroups()
    {
        if (_audioMixer == null)
        {
            Debug.LogError("AudioMixer縺瑚ｨｭ螳壹＆繧後※縺�∪縺帙ｓ縲");
            return;
        }

        if (_bgmGroup == null)
        {
            _bgmGroup = FindGroup("BGM");
        }

        if (_seGroup == null)
        {
            _seGroup = FindGroup("SE");
        }
    }

    // AudioMixer縺九ｉ謖�ｮ壹＠縺溷錐蜑阪�繧ｰ繝ｫ繝ｼ繝励ｒ蜿門ｾ励☆繧
    private AudioMixerGroup FindGroup(string groupName)
    {
        AudioMixerGroup[] groups = _audioMixer.FindMatchingGroups("Master/" + groupName);

        foreach (AudioMixerGroup group in groups)
        {
            if (group.name == groupName)
            {
                return group;
            }
        }

        Debug.LogWarning($"AudioMixer縺ｫ繧ｰ繝ｫ繝ｼ繝励′隕九▽縺九ｊ縺ｾ縺帙ｓ: Master/{groupName}");
        return null;
    }

    // BGM逕ｨ縺ｮAudioSource繧2縺､逕滓�縺吶ｋ
    private void CreateBgmChannels()
    {
        for (int i = 0; i < _bgmChannels.Length; i++)
        {
            GameObject child = new GameObject($"BGM_Source_{i}");
            child.transform.SetParent(transform);

            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // BGM縺ｯ2D蝗ｺ螳
            source.outputAudioMixerGroup = _bgmGroup;

            _bgmChannels[i] = new BgmChannel { _source = source };
        }
    }

    // SE逕ｨ縺ｮAudioSource繝励�繝ｫ繧貞�譛溽函謌舌☆繧
    private void CreateSePool()
    {
        for (int i = 0; i < _initialSePoolSize; i++)
        {
            CreateSeChannel();
        }
    }

    // AudioLibrary縺九ｉAudioId縺ｨAudioData縺ｮ蟇ｾ蠢懆｡ｨ繧剃ｽ懈�縺吶ｋ
    // AudioLibrary縺ｫ縺ｯID蜷搾ｼ域枚蟄怜��峨′菫晏ｭ倥＆繧後※縺�ｋ縺溘ａ縲∝錐蜑阪°繧陰udioId繧貞叙蠕励☆繧
    // 蜷後§AudioId縺瑚､�焚逋ｻ骭ｲ縺輔ｌ縺ｦ縺�ｋ蝣ｴ蜷医�縲∝�縺ｫ逋ｻ骭ｲ縺輔ｌ縺溘ｂ縺ｮ繧剃ｽｿ逕ｨ縺吶ｋ
    private void BuildAudioTable()
    {
        _audioTable.Clear();

        if (_libraries == null)
        {
            return;
        }

        foreach (AudioLibrary library in _libraries)
        {
            if (library == null)
            {
                continue;
            }

            foreach (AudioEntry entry in library.Entries)
            {
                // 譛ｪ險ｭ螳壹�陦後�逋ｻ骭ｲ縺励↑縺�ｼ郁ｭｦ蜻翫�AudioLibrary縺ｮInspector荳翫〒陦ｨ遉ｺ縺輔ｌ繧具ｼ
                if (string.IsNullOrEmpty(entry.Name) || entry.Data == null)
                {
                    continue;
                }

                // 蜷榊燕縺九ｉAudioId繧貞叙蠕励☆繧
                // AudioId縺ｯ縲、udioLibrary縺ｫ蜈･蜉帙＠縺溷錐蜑阪ｒ繧ゅ→縺ｫ閾ｪ蜍慕函謌舌＆繧後ｋ縺溘ａ縲
                // 譖ｴ譁ｰ蜑阪�蜷榊燕縺ｯ縺薙％縺ｧ隕九▽縺九ｉ縺ｪ縺
                if (!System.Enum.TryParse(entry.Name, out AudioId id) || id == AudioId.None)
                {
                    Debug.LogWarning(
                        $"AudioId 縺ｫ {entry.Name} 縺悟ｭ伜惠縺励∪縺帙ｓ縲ゅΓ繝九Η繝ｼ縺ｮ Tools 竊 Audio 竊 AudioId繧呈峩譁ｰ 繧貞ｮ溯｡後＠縺ｦ縺上□縺輔＞縲ゑｼ�library.name}�",
                        library);
                    continue;
                }

                if (_audioTable.ContainsKey(id))
                {
                    Debug.LogWarning(
                        $"AudioId {id} 縺碁㍾隍�＠縺ｦ逋ｻ骭ｲ縺輔ｌ縺ｦ縺�∪縺吶ょ�縺ｫ逋ｻ骭ｲ縺輔ｌ縺溘ｂ縺ｮ繧剃ｽｿ逕ｨ縺励∪縺吶ゑｼ�library.name}�",
                        library);
                    continue;
                }

                _audioTable.Add(id, entry.Data);
            }
        }
    }


    // ==================================================
    // ----- BGM -----
    // ==================================================

    // BGM繧貞�逕溘☆繧九ょ�逕滉ｸｭ縺ｮBGM縺後≠繧句ｴ蜷医�縲√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医＆縺帙※蛻�ｊ譖ｿ縺医ｋ
    //
    // fadeOutTime�壼�逕滉ｸｭ縺ｮBGM縺ｮ繝輔ぉ繝ｼ繝峨い繧ｦ繝域凾髢難ｼ育ｧ抵ｼ
    // fadeInTime �壽眠縺励＞BGM縺ｮ繝輔ぉ繝ｼ繝峨う繝ｳ譎る俣�育ｧ抵ｼ
    // waitFadeOut�嗾rue縺ｪ繧峨√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝亥ｮ御ｺ�ｾ後↓譁ｰ縺励＞BGM繧貞�逕溘☆繧
    //              false縺ｪ繧峨√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医→繝輔ぉ繝ｼ繝峨う繝ｳ繧貞酔譎ゅ↓陦後≧�医け繝ｭ繧ｹ繝輔ぉ繝ｼ繝会ｼ
    public void PlayBGM(AudioData data, float fadeOutTime = 1f, float fadeInTime = 1f, bool waitFadeOut = false)
    {
        if (!IsPlayable(data))
        {
            return;
        }

        if (data.Channel != AudioChannel.BGM)
        {
            Debug.LogWarning($"{data.name} 縺ｮChannel縺沓GM縺ｧ縺ｯ縺ゅｊ縺ｾ縺帙ｓ縲�GM繧ｰ繝ｫ繝ｼ繝励〒蜀咲函縺励∪縺吶", data);
        }

        BgmChannel current = _bgmChannels[_activeBgmIndex];

        // 縺吶〒縺ｫ蜷後§BGM縺悟�逕滉ｸｭ�医ヵ繧ｧ繝ｼ繝峨う繝ｳ荳ｭ繧貞性繧�峨↑繧我ｽ輔ｂ縺励↑縺
        if (current._data == data && current._targetLevel > 0f)
        {
            return;
        }

        // 譁ｰ縺励＞BGM縺ｯ縲∫ｩｺ縺�※縺�ｋ譁ｹ縺ｮAudioSource縺ｧ蜀咲函縺吶ｋ
        // 蜑阪�繝輔ぉ繝ｼ繝峨い繧ｦ繝医′騾比ｸｭ縺縺｣縺溷ｴ蜷医�縲√◎縺ｮ髻ｳ繧偵％縺薙〒蛛懈ｭ｢縺吶ｋ
        int nextIndex = 1 - _activeBgmIndex;
        BgmChannel next = _bgmChannels[nextIndex];

        StopChannelImmediately(next);

        next._data = data;
        data.ApplyTo(next._source);
        next._source.outputAudioMixerGroup = _bgmGroup;
        next._source.spatialBlend = 0f;
        next._source.volume = 0f;
        next._level = 0f;

        bool hasCurrent = current._data != null;
        float fadeInDelay = (waitFadeOut && hasCurrent) ? fadeOutTime : 0f;

        StartFade(next, 1f, fadeInTime, fadeInDelay, false, true);

        if (hasCurrent)
        {
            StartFade(current, 0f, fadeOutTime, 0f, true, false);
        }

        _activeBgmIndex = nextIndex;
    }

    // AudioId縺ｧ謖�ｮ壹＠縺ｦBGM繧貞�逕溘☆繧具ｼ亥ｼ墓焚縺ｮ諢丞袖縺ｯPlayBGM(AudioData)縺ｨ蜷後§�
    public void PlayBGM(AudioId id, float fadeOutTime = 1f, float fadeInTime = 1f, bool waitFadeOut = false)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            PlayBGM(data, fadeOutTime, fadeInTime, waitFadeOut);
        }
    }

    // 蜀咲函荳ｭ縺ｮBGM繧偵ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医＠縺ｦ蛛懈ｭ｢縺吶ｋ
    public void StopBGM(float fadeOutTime = 1f)
    {
        BgmChannel current = _bgmChannels[_activeBgmIndex];

        if (current._data == null)
        {
            return;
        }

        StartFade(current, 0f, fadeOutTime, 0f, true, false);
    }

    // BGM縺ｮ繝輔ぉ繝ｼ繝牙�逅�ｒ髢句ｧ九☆繧
    private void StartFade(BgmChannel channel, float target, float duration,
        float delay, bool stopWhenSilent, bool startPlayback)
    {
        if (channel._fade != null)
        {
            StopCoroutine(channel._fade);
        }

        channel._targetLevel = target;
        channel._fade = StartCoroutine(
            FadeRoutine(channel, target, duration, delay, stopWhenSilent, startPlayback));
    }

    // BGM縺ｮ繝輔ぉ繝ｼ繝牙�逅�ｒ螳溯｡後☆繧
    private IEnumerator FadeRoutine(BgmChannel channel, float target, float duration,
        float delay, bool stopWhenSilent, bool startPlayback)
    {
        // 繝輔ぉ繝ｼ繝蛾幕蟋九∪縺ｧ蠕�ｩ溘☆繧具ｼ�ime.timeScale縺ｮ蠖ｱ髻ｿ繧貞女縺代↑縺�ｈ縺�↓unscaled繧剃ｽｿ逕ｨ�
        float waited = 0f;

        while (waited < delay)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (startPlayback)
        {
            channel._source.Play();
        }

        float startLevel = channel._level;

        if (duration > 0f)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                channel._level = Mathf.Lerp(startLevel, target, elapsed / duration);

                ApplyBgmVolume(channel);
                yield return null;
            }
        }

        channel._level = target;
        ApplyBgmVolume(channel);
        channel._fade = null;

        // 辟｡髻ｳ縺ｫ縺ｪ縺｣縺溘ｉ蜀咲函繧貞●豁｢縺吶ｋ
        if (stopWhenSilent && target <= 0f)
        {
            channel._source.Stop();
            channel._data = null;
        }
    }

    // AudioData縺ｮ蝓ｺ貅夜浹驥上↓繝輔ぉ繝ｼ繝我ｿよ焚繧呈寺縺代※蜿肴丐縺吶ｋ
    private void ApplyBgmVolume(BgmChannel channel)
    {
        if (channel._data != null)
        {
            channel._source.volume = channel._data.Volume * channel._level;
        }
    }

    // BGM繝√Ε繝ｳ繝阪Ν繧貞叉蠎ｧ縺ｫ蛛懈ｭ｢縺励※蛻晄悄迥ｶ諷九↓謌ｻ縺
    private void StopChannelImmediately(BgmChannel channel)
    {
        if (channel._fade != null)
        {
            StopCoroutine(channel._fade);
            channel._fade = null;
        }

        channel._source.Stop();
        channel._data = null;
        channel._level = 0f;
        channel._targetLevel = 0f;
    }


    // ==================================================
    // ----- SE -----
    // ==================================================

    // SE繧2D縺ｧ蜀咲函縺吶ｋ��I縺ｮ髻ｳ縺ｪ縺ｩ縲∽ｽ咲ｽｮ縺ｫ髢｢菫ゅ↑縺�浹�
    // 繝ｫ繝ｼ繝励☆繧鬼E縺ｮ蝣ｴ蜷医√☆縺ｧ縺ｫ蜷後§SE縺悟�逕滉ｸｭ縺ｪ繧我ｽ輔ｂ縺励↑縺
    public void PlaySE(AudioData data)
    {
        PlaySEInternal(data, false, Vector3.zero);
    }

    // SE繧呈欠螳壹＠縺滉ｽ咲ｽｮ縺九ｉ3D縺ｧ蜀咲函縺吶ｋ
    // 繝ｫ繝ｼ繝励☆繧鬼E縺ｮ蝣ｴ蜷医�縲∝他縺ｳ蜃ｺ縺吶◆縺ｳ縺ｫ蛻･縺ｮSE縺ｨ縺励※蜀咲函縺吶ｋ��topSE縺ｧ縲∝酔縺牢E繧偵☆縺ｹ縺ｦ蛛懈ｭ｢縺吶ｋ�
    public void PlaySEAt(AudioData data, Vector3 position)
    {
        PlaySEInternal(data, true, position);
    }

    // AudioId縺ｧ謖�ｮ壹＠縺ｦSE繧2D縺ｧ蜀咲函縺吶ｋ
    public void PlaySE(AudioId id)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            PlaySEInternal(data, false, Vector3.zero);
        }
    }

    // AudioId縺ｧ謖�ｮ壹＠縺ｦSE繧呈欠螳壹＠縺滉ｽ咲ｽｮ縺九ｉ3D縺ｧ蜀咲函縺吶ｋ
    public void PlaySEAt(AudioId id, Vector3 position)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            PlaySEInternal(data, true, position);
        }
    }

    // 蜀咲函荳ｭ縺ｮSE繧貞●豁｢縺吶ｋ縲ょ酔縺牢E縺瑚､�焚蜀咲函荳ｭ縺ｮ蝣ｴ蜷医�縲√☆縺ｹ縺ｦ蛛懈ｭ｢縺吶ｋ
    //
    // fadeOutTime�壹ヵ繧ｧ繝ｼ繝峨い繧ｦ繝域凾髢難ｼ育ｧ抵ｼ峨ら怐逡･縺励◆蝣ｴ蜷医�縲、udioData縺ｫ險ｭ螳壹＠縺溘ヵ繧ｧ繝ｼ繝峨い繧ｦ繝域凾髢薙ｒ菴ｿ逕ｨ縺吶ｋ
    //              0莉･荳九�蝣ｴ蜷医�縲√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医○縺壹↓蜊ｳ蠎ｧ縺ｫ蛛懈ｭ｢縺吶ｋ
    public void StopSE(AudioData data, float? fadeOutTime = null)
    {
        if (data == null)
        {
            Debug.LogWarning("AudioData縺系ull縺ｧ縺吶");
            return;
        }

        float duration = fadeOutTime ?? data.FadeOutTime;

        foreach (SeChannel channel in _sePool)
        {
            // 蜷後§AudioData繧貞�逕滉ｸｭ縺ｮ繧ゅ�縺縺代ｒ蟇ｾ雎｡縺ｫ縺吶ｋ
            if (channel._data != data || !channel._source.isPlaying)
            {
                continue;
            }

            StopSeChannel(channel, duration);
        }
    }

    // AudioId縺ｧ謖�ｮ壹＠縺ｦSE繧貞●豁｢縺吶ｋ�亥ｼ墓焚縺ｮ諢丞袖縺ｯStopSE(AudioData)縺ｨ蜷後§�
    public void StopSE(AudioId id, float? fadeOutTime = null)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            StopSE(data, fadeOutTime);
        }
    }

    // 蜀咲函荳ｭ縺ｮ縺吶∋縺ｦ縺ｮSE繧貞●豁｢縺吶ｋ��GM縺ｯ蟇ｾ雎｡螟厄ｼ
    //
    // fadeOutTime�壹ヵ繧ｧ繝ｼ繝峨い繧ｦ繝域凾髢難ｼ育ｧ抵ｼ峨ら怐逡･縺励◆蝣ｴ蜷医�縲√◎繧後◇繧後�AudioData縺ｫ險ｭ螳壹＠縺溘ヵ繧ｧ繝ｼ繝峨い繧ｦ繝域凾髢薙ｒ菴ｿ逕ｨ縺吶ｋ
    //              0莉･荳九�蝣ｴ蜷医�縲√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医○縺壹↓蜊ｳ蠎ｧ縺ｫ蛛懈ｭ｢縺吶ｋ
    public void StopAllSE(float? fadeOutTime = null)
    {
        foreach (SeChannel channel in _sePool)
        {
            // 蜀咲函荳ｭ縺ｮ繧ゅ�縺縺代ｒ蟇ｾ雎｡縺ｫ縺吶ｋ
            if (channel._data == null || !channel._source.isPlaying)
            {
                continue;
            }

            StopSeChannel(channel, fadeOutTime ?? channel._data.FadeOutTime);
        }
    }

    // SE繧貞�逕溘☆繧句�騾壼�逅
    private void PlaySEInternal(AudioData data, bool is3D, Vector3 position)
    {
        if (!IsPlayable(data))
        {
            return;
        }

        if (data.Channel != AudioChannel.SE)
        {
            Debug.LogWarning($"{data.name} 縺ｮChannel縺郡E縺ｧ縺ｯ縺ゅｊ縺ｾ縺帙ｓ縲４E繧ｰ繝ｫ繝ｼ繝励〒蜀咲函縺励∪縺吶", data);
        }

        // 2D縺ｮ繝ｫ繝ｼ繝鈴浹縺ｯ縲√☆縺ｧ縺ｫ蜀咲函荳ｭ縺ｪ繧蛾㍾縺ｭ縺ｦ蜀咲函縺励↑縺
        if (data.Loop && !is3D && IsPlayingSE(data))
        {
            return;
        }

        SeChannel channel = GetSeChannel();

        // 蜑阪�蜀咲函繧�ヵ繧ｧ繝ｼ繝峨�迥ｶ諷九ｒ谿九＆縺ｪ縺�ｈ縺�↓縲∝�譛溽憾諷九↓謌ｻ縺励※縺九ｉ菴ｿ逕ｨ縺吶ｋ
        ResetSeChannel(channel);

        AudioSource source = channel._source;

        data.ApplyTo(source);
        source.outputAudioMixerGroup = _seGroup;

        if (is3D)
        {
            source.transform.position = position;
            source.spatialBlend = 1f;
        }
        else
        {
            source.transform.localPosition = Vector3.zero;
            source.spatialBlend = 0f;
        }

        channel._data = data;

        // 繝輔ぉ繝ｼ繝峨う繝ｳ縺瑚ｨｭ螳壹＆繧後※縺�ｋ蝣ｴ蜷医�縲�浹驥0縺九ｉ蝓ｺ貅夜浹驥上∪縺ｧ縲∵凾髢薙ｒ縺九￠縺ｦ荳翫￡繧
        if (data.FadeInTime > 0f)
        {
            source.volume = 0f;
            channel._fade = StartCoroutine(SeFadeInRoutine(channel, data.Volume, data.FadeInTime));
        }

        source.Play();

        // ループしないSEで、FadeOutTimeが設定されている場合は自動フェードアウトを予約する
        if (!source.loop && data.FadeOutTime > 0f)
        {
            channel._autoFadeOut = StartCoroutine(SeAutoFadeOutRoutine(channel, data.FadeOutTime));
        }
    }

    // 謖�ｮ壹＠縺欖E縺悟�逕滉ｸｭ�医ヵ繧ｧ繝ｼ繝峨い繧ｦ繝井ｸｭ繧帝勁縺擾ｼ峨°縺ｩ縺�°繧定ｿ斐☆
    private bool IsPlayingSE(AudioData data)
    {
        foreach (SeChannel channel in _sePool)
        {
            if (channel._data == data && channel._source.isPlaying && !channel._isFadingOut)
            {
                return true;
            }
        }

        return false;
    }

    // SE繝√Ε繝ｳ繝阪Ν繧偵∵欠螳壹＠縺滓凾髢薙�繝輔ぉ繝ｼ繝峨い繧ｦ繝医〒蛛懈ｭ｢縺吶ｋ
    // duration縺0莉･荳九�蝣ｴ蜷医�縲√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医○縺壹↓蜊ｳ蠎ｧ縺ｫ蛛懈ｭ｢縺吶ｋ
    private void StopSeChannel(SeChannel channel, float duration)
    {
        // 自動フェードアウトの予約が残っていれば解除する
        if (channel._autoFadeOut != null)
        {
            StopCoroutine(channel._autoFadeOut);
            channel._autoFadeOut = null;
        }

        // フェードアウトなしの場合は、即座に停止する
        if (duration <= 0f)
        {
            ResetSeChannel(channel);
            return;
        }

        // 縺吶〒縺ｫ繝輔ぉ繝ｼ繝峨い繧ｦ繝井ｸｭ縺ｮ繧ゅ�縺ｯ縲√◎縺ｮ縺ｾ縺ｾ邯壹￠繧
        if (channel._isFadingOut)
        {
            return;
        }

        // 繝輔ぉ繝ｼ繝峨う繝ｳ荳ｭ縺ｮ蝣ｴ蜷医�縲√ヵ繧ｧ繝ｼ繝峨う繝ｳ繧剃ｸｭ譁ｭ縺励※縲∫樟蝨ｨ縺ｮ髻ｳ驥上°繧峨ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医☆繧
        if (channel._fade != null)
        {
            StopCoroutine(channel._fade);
        }

        channel._isFadingOut = true;
        channel._fade = StartCoroutine(SeFadeOutRoutine(channel, duration));
    }

    // SE繧偵ヵ繧ｧ繝ｼ繝峨う繝ｳ縺輔○繧具ｼ磯浹驥上ｒ0縺九ｉ逶ｮ讓吶�髻ｳ驥上∪縺ｧ荳翫￡繧具ｼ
    private IEnumerator SeFadeInRoutine(SeChannel channel, float targetVolume, float duration)
    {
        channel._source.volume = 0f;
        float elapsed = 0f;

        // Time.timeScale縺ｮ蠖ｱ髻ｿ繧貞女縺代↑縺�ｈ縺�↓unscaled繧剃ｽｿ逕ｨ縺吶ｋ
        while (elapsed < duration)
        {
            yield return null;

            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            channel._source.volume = targetVolume * GetFadeGain(1f - progress);
        }

        channel._source.volume = targetVolume;
        channel._fade = null;
    }

    // SEの再生終了前に、自動でフェードアウトを開始する
    private IEnumerator SeAutoFadeOutRoutine(SeChannel channel, float fadeOutTime)
    {
        AudioSource source = channel._source;
        AudioData data = channel._data;

        if (source.clip == null || !source.isPlaying)
        {
            channel._autoFadeOut = null;
            yield break;
        }

        // AudioSourceのPitchを考慮して、実際の再生時間を計算する
        float playbackSpeed = Mathf.Abs(source.pitch);

        if (playbackSpeed <= 0.01f)
        {
            channel._autoFadeOut = null;
            yield break;
        }

        float playbackLength = source.clip.length / playbackSpeed;

        // フェードアウト時間が音源の長さを超えないようにする
        float fadeDuration = Mathf.Min(fadeOutTime, playbackLength);

        // フェードアウトを開始するまでの待機時間
        float waitDuration = playbackLength - fadeDuration;
        float elapsed = 0f;

        // フェードアウト開始まで待機する
        while (elapsed < waitDuration)
        {
            // 再生対象が変更された場合や、すでに停止している場合は終了する
            if (channel._data != data || !source.isPlaying || channel._isFadingOut)
            {
                channel._autoFadeOut = null;
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // 待機中に停止・変更されていないか、もう一度確認する
        if (channel._data != data || !source.isPlaying || channel._isFadingOut)
        {
            channel._autoFadeOut = null;
            yield break;
        }

        // 自動フェードアウトの予約を解除する
        channel._autoFadeOut = null;

        // AudioDataに設定された時間でフェードアウトする
        StopSeChannel(channel, fadeDuration);
    }

    // SEをフェードアウトして停止する
    private IEnumerator SeFadeOutRoutine(SeChannel channel, float duration)
    {
        float startVolume = channel._source.volume;
        float elapsed = 0f;

        // Time.timeScale縺ｮ蠖ｱ髻ｿ繧貞女縺代↑縺�ｈ縺�↓unscaled繧剃ｽｿ逕ｨ縺吶ｋ
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            channel._source.volume = startVolume * GetFadeGain(progress);

            yield return null;
        }

        channel._fade = null;
        ResetSeChannel(channel);
    }

    // 繝輔ぉ繝ｼ繝峨�騾ｲ縺ｿ蜈ｷ蜷茨ｼ0�1�峨°繧峨�浹驥上�蛟咲紫繧定ｨ育ｮ励☆繧
    // progress縺0縺ｮ縺ｨ縺榊咲紫縺ｯ1�亥�縺ｮ髻ｳ驥擾ｼ峨1縺ｮ縺ｨ縺浩seFadeFloorDb縺ｫ逶ｸ蠖薙☆繧九√⊇縺ｼ辟｡髻ｳ縺ｮ髻ｳ驥上↓縺ｪ繧
    //
    // 莠ｺ縺ｮ閠ｳ縺ｯ縲�浹驥上ｒ逶ｴ邱夂噪�域険蟷�ｼ峨〒縺ｯ縺ｪ縺上∝ｯｾ謨ｰ逧�ｼ�B�峨↓諢溘§繧九
    // 髻ｳ驥上ｒ逶ｴ邱夂噪縺ｫ螟峨∴繧九→縲√ヵ繧ｧ繝ｼ繝峨い繧ｦ繝医�邨ゆｺ�俣髫帙↓縺縺第･縺ｫ蟆上＆縺上↑繧翫
    // 繝輔ぉ繝ｼ繝峨う繝ｳ縺ｯ髢句ｧ狗峩蠕後↓諤･縺ｫ螟ｧ縺阪￥縺ｪ縺｣縺溘ｈ縺�↓閨槭％縺医ｋ縲
    // 縺昴�縺溘ａ縲‥B縺御ｸ螳壹�蜑ｲ蜷医〒螟牙喧縺吶ｋ繧医≧縺ｫ縺励※縲√ヵ繧ｧ繝ｼ繝画凾髢灘�菴薙〒閾ｪ辟ｶ縺ｫ螟牙喧縺励※閨槭％縺医ｋ繧医≧縺ｫ縺吶ｋ
    private float GetFadeGain(float progress)
    {
        return Mathf.Pow(10f, _seFadeFloorDb * progress / 20f);
    }

    // SE繝√Ε繝ｳ繝阪Ν縺ｮ蜀咲函縺ｨ繝輔ぉ繝ｼ繝峨ｒ蛛懈ｭ｢縺励※縲∝�譛溽憾諷九↓謌ｻ縺
    private void ResetSeChannel(SeChannel channel)
    {
        // 自動フェードアウトの予約を解除する
        if (channel._autoFadeOut != null)
        {
            StopCoroutine(channel._autoFadeOut);
            channel._autoFadeOut = null;
        }

        if (channel._fade != null)
        {
            StopCoroutine(channel._fade);
            channel._fade = null;
        }

        channel._source.Stop();
        channel._data = null;
        channel._isFadingOut = false;
    }

    // SE逕ｨ縺ｮAudioSource繧堤函謌舌＠縺ｦ繝励�繝ｫ縺ｫ霑ｽ蜉縺吶ｋ
    private SeChannel CreateSeChannel()
    {
        GameObject child = new GameObject($"SE_Source_{_sePool.Count}");
        child.transform.SetParent(transform);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = _seGroup;

        SeChannel channel = new SeChannel { _source = source };
        _sePool.Add(channel);

        return channel;
    }

    // 蜀咲函縺励※縺�↑縺ТE繝√Ε繝ｳ繝阪Ν繧定ｿ斐☆
    // 遨ｺ縺阪′縺ｪ縺代ｌ縺ｰ繝励�繝ｫ繧貞｢励ｄ縺励∽ｸ企剞縺ｫ驕斐＠縺ｦ縺�ｌ縺ｰ蜿､縺ТE繧剃ｸ頑嶌縺阪☆繧
    // 繝ｫ繝ｼ繝嶺ｸｭ縺ｮSE縺ｯ縲∽ｻ悶↓荳頑嶌縺阪〒縺阪ｋSE縺後≠繧矩剞繧贋ｸ頑嶌縺阪＠縺ｪ縺
    private SeChannel GetSeChannel()
    {
        foreach (SeChannel channel in _sePool)
        {
            if (!channel._source.isPlaying)
            {
                return channel;
            }
        }

        if (_sePool.Count < _maxSePoolSize)
        {
            return CreateSeChannel();
        }

        // 繝ｫ繝ｼ繝嶺ｸｭ縺ｧ縺ｪ縺�ｼ医∪縺溘�繝輔ぉ繝ｼ繝峨い繧ｦ繝井ｸｭ縺ｮ�唄E繧偵∝商縺��↓謗｢縺励※荳頑嶌縺阪☆繧
        for (int i = 0; i < _sePool.Count; i++)
        {
            int index = (_seOverwriteIndex + i) % _sePool.Count;
            SeChannel candidate = _sePool[index];

            if (!candidate._source.loop || candidate._isFadingOut)
            {
                _seOverwriteIndex = (index + 1) % _sePool.Count;
                return candidate;
            }
        }

        // 縺吶∋縺ｦ繝ｫ繝ｼ繝嶺ｸｭ縺ｮ蝣ｴ蜷医�縲∝商縺��↓荳頑嶌縺阪☆繧
        SeChannel overwritten = _sePool[_seOverwriteIndex];
        _seOverwriteIndex = (_seOverwriteIndex + 1) % _sePool.Count;

        return overwritten;
    }


    // ==================================================
    // ----- Common -----
    // ==================================================

    // 繧ｷ繝ｼ繝ｳ荳翫↓驟咲ｽｮ縺励◆AudioSource�3D縺ｮ髮ｻ霆翫�髻ｳ縺ｪ縺ｩ�峨↓險ｭ螳壹☆繧貴ixer繧ｰ繝ｫ繝ｼ繝励ｒ蜿門ｾ励☆繧
    // 萓具ｼ嘖ource.outputAudioMixerGroup = AudioManager.Instance.GetMixerGroup(data.Channel);
    public AudioMixerGroup GetMixerGroup(AudioChannel channel)
    {
        return channel == AudioChannel.BGM ? _bgmGroup : _seGroup;
    }

    // AudioId縺ｫ蟇ｾ蠢懊☆繧帰udioData繧貞叙蠕励☆繧
    // 逋ｻ骭ｲ縺輔ｌ縺ｦ縺�↑縺�ｴ蜷医�隴ｦ蜻翫ｒ陦ｨ遉ｺ縺励※false繧定ｿ斐☆
    private bool TryGetAudioData(AudioId id, out AudioData data)
    {
        if (_audioTable.TryGetValue(id, out data))
        {
            return true;
        }

        Debug.LogWarning($"AudioId {id} 縺窟udioLibrary縺ｫ逋ｻ骭ｲ縺輔ｌ縺ｦ縺�∪縺帙ｓ縲");
        return false;
    }

    // AudioData縺悟�逕溷庄閭ｽ縺狗｢ｺ隱阪☆繧
    private bool IsPlayable(AudioData data)
    {
        if (data == null)
        {
            Debug.LogWarning("AudioData縺系ull縺ｧ縺吶");
            return false;
        }

        if (data.Clip == null)
        {
            Debug.LogWarning($"{data.name} 縺ｫAudioClip縺瑚ｨｭ螳壹＆繧後※縺�∪縺帙ｓ縲", data);
            return false;
        }

        return true;
    }


    // ==================================================
    // ----- Mixer Volume -----
    // ==================================================

    // Master髻ｳ驥上ｒ險ｭ螳壹☆繧
    public void SetMasterVolume(float volume)
    {
        SetVolume(_masterVolumeParameter, volume);
    }

    // BGM髻ｳ驥上ｒ險ｭ螳壹☆繧
    public void SetBGMVolume(float volume)
    {
        SetVolume(_bgmVolumeParameter, volume);
    }

    // SE髻ｳ驥上ｒ險ｭ螳壹☆繧
    public void SetSEVolume(float volume)
    {
        SetVolume(_seVolumeParameter, volume);
    }

    // 髻ｳ驥上ｒ0�1縺九ｉ繝�す繝吶Ν縺ｫ螟画鋤縺励※AudioMixer縺ｸ險ｭ螳壹☆繧
    private void SetVolume(string parameterName, float volume)
    {
        if (_audioMixer == null)
        {
            Debug.LogError("AudioMixer縺瑚ｨｭ螳壹＆繧後※縺�∪縺帙ｓ縲");
            return;
        }

        volume = Mathf.Clamp01(volume);

        float decibel = volume > 0.0001f ? Mathf.Log10(volume) * 20f : -80f;

        bool success = _audioMixer.SetFloat(parameterName, decibel);

        if (!success)
        {
            Debug.LogWarning($"AudioMixer縺ｮ繝代Λ繝｡繝ｼ繧ｿ縺瑚ｦ九▽縺九ｊ縺ｾ縺帙ｓ: {parameterName}");
        }
    }


    // ==================================================
    // ----- Inspector Test Methods -----
    // ==================================================

    [ContextMenu("Test/Master 50%")]
    private void TestMasterVolume()
    {
        SetMasterVolume(0.5f);
    }

    [ContextMenu("Test/BGM 50%")]
    private void TestBGMVolume()
    {
        SetBGMVolume(0.5f);
    }

    [ContextMenu("Test/SE 50%")]
    private void TestSEVolume()
    {
        SetSEVolume(0.5f);
    }

    [ContextMenu("Test/Reset Volume")]
    private void ResetVolume()
    {
        SetMasterVolume(1f);
        SetBGMVolume(1f);
        SetSEVolume(1f);
    }
}
