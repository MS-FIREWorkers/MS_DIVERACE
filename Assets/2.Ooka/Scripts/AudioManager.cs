using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// ==================================================
// ----- Audio Manager -----
// ==================================================

// 音の再生（BGM・SE）とAudioMixerの音量管理を担当するスクリプト（シングルトン）
//
// ・音の設定はAudioData（ScriptableObject）で管理する
// ・AudioIdとAudioDataの対応はAudioLibrary（ScriptableObject）で一元管理する
// ・BGMはAudioSourceを2つ使い、フェードアウト・フェードインで切り替える
// ・SEはAudioSourceのプールから再生する（ループするSEも再生でき、フェードイン・フェードアウトに対応する）
// ・シーンをまたいで常駐する（DontDestroyOnLoad）。シーンには1つだけ配置すること
//
// 使い方：
//   AudioManager.Instance.PlayBGM(bgmData, fadeOutTime: 1f, fadeInTime: 1f);
//   AudioManager.Instance.StopBGM(fadeOutTime: 1f);
//   AudioManager.Instance.PlaySE(seData);
//   AudioManager.Instance.PlaySEAt(seData, position);
//   AudioManager.Instance.StopSE(seData);                     // AudioDataに設定したフェードアウト時間で停止
//   AudioManager.Instance.StopSE(seData, fadeOutTime: 0.5f);  // フェードアウト時間を指定して停止
//   AudioManager.Instance.StopAllSE();                        // 再生中のすべてのSEを停止
//
// AudioIdで指定する場合：
//   AudioManager.Instance.PlayBGM(AudioId.BgmTest, fadeOutTime: 1f, fadeInTime: 1f);
//   AudioManager.Instance.PlaySE(AudioId.PlayerJump);
//   AudioManager.Instance.PlaySEAt(AudioId.PlayerJump, position);
//   AudioManager.Instance.StopSE(AudioId.PlayerJump);

[DefaultExecutionOrder(-100)] // ManagedAudioSourceなど、他のスクリプトのAwakeより先に初期化する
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
    [Tooltip("音量管理に使用するAudioMixer")]
    [SerializeField] private AudioMixer _audioMixer;

    [Header("公開パラメータ名")]
    [Tooltip("Master音量の公開パラメータ名")]
    [SerializeField] private string _masterVolumeParameter = "MasterVolume";

    [Tooltip("BGM音量の公開パラメータ名")]
    [SerializeField] private string _bgmVolumeParameter = "BGMVolume";

    [Tooltip("SE音量の公開パラメータ名")]
    [SerializeField] private string _seVolumeParameter = "SEVolume";

    [Header("出力先Mixerグループ")]
    [Tooltip("未設定の場合は、AudioMixerのMaster/BGMを探して使用する")]
    [SerializeField] private AudioMixerGroup _bgmGroup;

    [Tooltip("未設定の場合は、AudioMixerのMaster/SEを探して使用する")]
    [SerializeField] private AudioMixerGroup _seGroup;

    [Header("SEプール")]
    [Tooltip("起動時に用意するAudioSourceの数")]
    [SerializeField, Min(1)] private int _initialSePoolSize = 8;

    [Tooltip("同時に再生できるSEの上限。超えた場合は古いSEから上書きする（ループ中のSEは、できるだけ上書きしない）")]
    [SerializeField, Min(1)] private int _maxSePoolSize = 24;

    [Header("SEフェード")]
    [Tooltip("SEのフェードで、無音とみなす音量（dB）。値が小さいほど、フェードの終わりまで音が小さくなり続ける。短いフェードで切れて聞こえる場合は、小さくする（例：-60）")]
    [SerializeField, Range(-80f, -10f)] private float _seFadeFloorDb = -60f;

    [Header("AudioLibrary")]
    [Tooltip("AudioIdとAudioDataの対応表。通常は1つ。カテゴリごとに分ける場合は複数登録する")]
    [SerializeField] private AudioLibrary[] _libraries;


    // ==================================================
    // ----- Private Variables -----
    // ==================================================

    // BGM 1本分の再生状態（フェード切り替え用に2つ使用する）
    private class BgmChannel
    {
        public AudioSource _source;
        public AudioData _data;
        public float _level;       // フェード係数（0～1）
        public float _targetLevel; // フェードの目標値
        public Coroutine _fade;
    }

    private readonly BgmChannel[] _bgmChannels = new BgmChannel[2];
    private int _activeBgmIndex;

    // SE 1つ分の再生状態（プール内のAudioSourceごとに1つ使用する）
    private class SeChannel
    {
        public AudioSource _source;
        public AudioData _data;       // 再生中のAudioData（再生していなければnull）
        public bool _isFadingOut;     // フェードアウトして停止している最中かどうか
        public Coroutine _fade;
        public Coroutine _autoFadeOut; // 自動フェードアウト開始までの待機用
    }

    private readonly List<SeChannel> _sePool = new List<SeChannel>();
    private int _seOverwriteIndex;

    // AudioIdとAudioDataの対応表（起動時にAudioLibraryから作成する）
    private readonly Dictionary<AudioId, AudioData> _audioTable = new Dictionary<AudioId, AudioData>();


    // ==================================================
    // ----- Properties -----
    // ==================================================

    // 現在再生中（フェードイン中を含む）のBGM。再生していなければnull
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

    // Domain Reloadを無効にした場合でも、前回のInstanceが残らないようにする
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        Instance = null;
    }

    private void Awake()
    {
        // すでに別のAudioManagerが存在する場合は、このGameObjectを破棄する
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // DontDestroyOnLoadはルートのGameObjectにしか適用されない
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

    // Inspectorで未設定の場合、AudioMixerからグループを取得する
    private void ResolveMixerGroups()
    {
        if (_audioMixer == null)
        {
            Debug.LogError("AudioMixerが設定されていません。");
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

    // AudioMixerから指定した名前のグループを取得する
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

        Debug.LogWarning($"AudioMixerにグループが見つかりません: Master/{groupName}");
        return null;
    }

    // BGM用のAudioSourceを2つ生成する
    private void CreateBgmChannels()
    {
        for (int i = 0; i < _bgmChannels.Length; i++)
        {
            GameObject child = new GameObject($"BGM_Source_{i}");
            child.transform.SetParent(transform);

            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // BGMは2D固定
            source.outputAudioMixerGroup = _bgmGroup;

            _bgmChannels[i] = new BgmChannel { _source = source };
        }
    }

    // SE用のAudioSourceプールを初期生成する
    private void CreateSePool()
    {
        for (int i = 0; i < _initialSePoolSize; i++)
        {
            CreateSeChannel();
        }
    }

    // AudioLibraryからAudioIdとAudioDataの対応表を作成する
    // AudioLibraryにはID名（文字列）が保存されているため、名前からAudioIdを取得する
    // 同じAudioIdが複数登録されている場合は、先に登録されたものを使用する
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
                // 未設定の行は登録しない（警告はAudioLibraryのInspector上で表示される）
                if (string.IsNullOrEmpty(entry.Name) || entry.Data == null)
                {
                    continue;
                }

                // 名前からAudioIdを取得する
                // AudioIdは、AudioLibraryに入力した名前をもとに自動生成されるため、
                // 更新前の名前はここで見つからない
                if (!System.Enum.TryParse(entry.Name, out AudioId id) || id == AudioId.None)
                {
                    Debug.LogWarning(
                        $"AudioId に {entry.Name} が存在しません。メニューの Tools → Audio → AudioIdを更新 を実行してください。（{library.name}）",
                        library);
                    continue;
                }

                if (_audioTable.ContainsKey(id))
                {
                    Debug.LogWarning(
                        $"AudioId {id} が重複して登録されています。先に登録されたものを使用します。（{library.name}）",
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

    // BGMを再生する。再生中のBGMがある場合は、フェードアウトさせて切り替える
    //
    // fadeOutTime：再生中のBGMのフェードアウト時間（秒）
    // fadeInTime ：新しいBGMのフェードイン時間（秒）
    // waitFadeOut：trueなら、フェードアウト完了後に新しいBGMを再生する
    //              falseなら、フェードアウトとフェードインを同時に行う（クロスフェード）
    public void PlayBGM(AudioData data, float fadeOutTime = 1f, float fadeInTime = 1f, bool waitFadeOut = false)
    {
        if (!IsPlayable(data))
        {
            return;
        }

        if (data.Channel != AudioChannel.BGM)
        {
            Debug.LogWarning($"{data.name} のChannelがBGMではありません。BGMグループで再生します。", data);
        }

        BgmChannel current = _bgmChannels[_activeBgmIndex];

        // すでに同じBGMが再生中（フェードイン中を含む）なら何もしない
        if (current._data == data && current._targetLevel > 0f)
        {
            return;
        }

        // 新しいBGMは、空いている方のAudioSourceで再生する
        // 前のフェードアウトが途中だった場合は、その音をここで停止する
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

    // AudioIdで指定してBGMを再生する（引数の意味はPlayBGM(AudioData)と同じ）
    public void PlayBGM(AudioId id, float fadeOutTime = 1f, float fadeInTime = 1f, bool waitFadeOut = false)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            PlayBGM(data, fadeOutTime, fadeInTime, waitFadeOut);
        }
    }

    // 再生中のBGMをフェードアウトして停止する
    public void StopBGM(float fadeOutTime = 1f)
    {
        BgmChannel current = _bgmChannels[_activeBgmIndex];

        if (current._data == null)
        {
            return;
        }

        StartFade(current, 0f, fadeOutTime, 0f, true, false);
    }

    // BGMのフェード処理を開始する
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

    // BGMのフェード処理を実行する
    private IEnumerator FadeRoutine(BgmChannel channel, float target, float duration,
        float delay, bool stopWhenSilent, bool startPlayback)
    {
        // フェード開始まで待機する（Time.timeScaleの影響を受けないようにunscaledを使用）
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

        // 無音になったら再生を停止する
        if (stopWhenSilent && target <= 0f)
        {
            channel._source.Stop();
            channel._data = null;
        }
    }

    // AudioDataの基準音量にフェード係数を掛けて反映する
    private void ApplyBgmVolume(BgmChannel channel)
    {
        if (channel._data != null)
        {
            channel._source.volume = channel._data.Volume * channel._level;
        }
    }

    // BGMチャンネルを即座に停止して初期状態に戻す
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

    // SEを2Dで再生する（UIの音など、位置に関係ない音）
    // ループするSEの場合、すでに同じSEが再生中なら何もしない
    public void PlaySE(AudioData data)
    {
        PlaySEInternal(data, false, Vector3.zero);
    }

    // SEを指定した位置から3Dで再生する
    // ループするSEの場合は、呼び出すたびに別のSEとして再生する（StopSEで、同じSEをすべて停止する）
    public void PlaySEAt(AudioData data, Vector3 position)
    {
        PlaySEInternal(data, true, position);
    }

    // AudioIdで指定してSEを2Dで再生する
    public void PlaySE(AudioId id)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            PlaySEInternal(data, false, Vector3.zero);
        }
    }

    // AudioIdで指定してSEを指定した位置から3Dで再生する
    public void PlaySEAt(AudioId id, Vector3 position)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            PlaySEInternal(data, true, position);
        }
    }

    // 再生中のSEを停止する。同じSEが複数再生中の場合は、すべて停止する
    //
    // fadeOutTime：フェードアウト時間（秒）。省略した場合は、AudioDataに設定したフェードアウト時間を使用する
    //              0以下の場合は、フェードアウトせずに即座に停止する
    public void StopSE(AudioData data, float? fadeOutTime = null)
    {
        if (data == null)
        {
            Debug.LogWarning("AudioDataがnullです。");
            return;
        }

        float duration = fadeOutTime ?? data.FadeOutTime;

        foreach (SeChannel channel in _sePool)
        {
            // 同じAudioDataを再生中のものだけを対象にする
            if (channel._data != data || !channel._source.isPlaying)
            {
                continue;
            }

            StopSeChannel(channel, duration);
        }
    }

    // AudioIdで指定してSEを停止する（引数の意味はStopSE(AudioData)と同じ）
    public void StopSE(AudioId id, float? fadeOutTime = null)
    {
        if (TryGetAudioData(id, out AudioData data))
        {
            StopSE(data, fadeOutTime);
        }
    }

    // 再生中のすべてのSEを停止する（BGMは対象外）
    //
    // fadeOutTime：フェードアウト時間（秒）。省略した場合は、それぞれのAudioDataに設定したフェードアウト時間を使用する
    //              0以下の場合は、フェードアウトせずに即座に停止する
    public void StopAllSE(float? fadeOutTime = null)
    {
        foreach (SeChannel channel in _sePool)
        {
            // 再生中のものだけを対象にする
            if (channel._data == null || !channel._source.isPlaying)
            {
                continue;
            }

            StopSeChannel(channel, fadeOutTime ?? channel._data.FadeOutTime);
        }
    }

    // SEを再生する共通処理
    private void PlaySEInternal(AudioData data, bool is3D, Vector3 position)
    {
        if (!IsPlayable(data))
        {
            return;
        }

        if (data.Channel != AudioChannel.SE)
        {
            Debug.LogWarning($"{data.name} のChannelがSEではありません。SEグループで再生します。", data);
        }

        // 2Dのループ音は、すでに再生中なら重ねて再生しない
        if (data.Loop && !is3D && IsPlayingSE(data))
        {
            return;
        }

        SeChannel channel = GetSeChannel();

        // 前の再生やフェードの状態を残さないように、初期状態に戻してから使用する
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

        // フェードインが設定されている場合は、音量0から基準音量まで、時間をかけて上げる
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

    // 指定したSEが再生中（フェードアウト中を除く）かどうかを返す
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

    // SEチャンネルを、指定した時間のフェードアウトで停止する
    // durationが0以下の場合は、フェードアウトせずに即座に停止する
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

        // すでにフェードアウト中のものは、そのまま続ける
        if (channel._isFadingOut)
        {
            return;
        }

        // フェードイン中の場合は、フェードインを中断して、現在の音量からフェードアウトする
        if (channel._fade != null)
        {
            StopCoroutine(channel._fade);
        }

        channel._isFadingOut = true;
        channel._fade = StartCoroutine(SeFadeOutRoutine(channel, duration));
    }

    // SEをフェードインさせる（音量を0から目標の音量まで上げる）
    private IEnumerator SeFadeInRoutine(SeChannel channel, float targetVolume, float duration)
    {
        channel._source.volume = 0f;
        float elapsed = 0f;

        // Time.timeScaleの影響を受けないようにunscaledを使用する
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

        // Time.timeScaleの影響を受けないようにunscaledを使用する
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

    // フェードの進み具合（0～1）から、音量の倍率を計算する
    // progressが0のとき倍率は1（元の音量）、1のとき_seFadeFloorDbに相当する、ほぼ無音の音量になる
    //
    // 人の耳は、音量を直線的（振幅）ではなく、対数的（dB）に感じる。
    // 音量を直線的に変えると、フェードアウトは終了間際にだけ急に小さくなり、
    // フェードインは開始直後に急に大きくなったように聞こえる。
    // そのため、dBが一定の割合で変化するようにして、フェード時間全体で自然に変化して聞こえるようにする
    private float GetFadeGain(float progress)
    {
        return Mathf.Pow(10f, _seFadeFloorDb * progress / 20f);
    }

    // SEチャンネルの再生とフェードを停止して、初期状態に戻す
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

    // SE用のAudioSourceを生成してプールに追加する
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

    // 再生していないSEチャンネルを返す
    // 空きがなければプールを増やし、上限に達していれば古いSEを上書きする
    // ループ中のSEは、他に上書きできるSEがある限り上書きしない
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

        // ループ中でない（またはフェードアウト中の）SEを、古い順に探して上書きする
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

        // すべてループ中の場合は、古い順に上書きする
        SeChannel overwritten = _sePool[_seOverwriteIndex];
        _seOverwriteIndex = (_seOverwriteIndex + 1) % _sePool.Count;

        return overwritten;
    }


    // ==================================================
    // ----- Common -----
    // ==================================================

    // シーン上に配置したAudioSource（3Dの電車の音など）に設定するMixerグループを取得する
    // 例：source.outputAudioMixerGroup = AudioManager.Instance.GetMixerGroup(data.Channel);
    public AudioMixerGroup GetMixerGroup(AudioChannel channel)
    {
        return channel == AudioChannel.BGM ? _bgmGroup : _seGroup;
    }

    // AudioIdに対応するAudioDataを取得する
    // 登録されていない場合は警告を表示してfalseを返す
    private bool TryGetAudioData(AudioId id, out AudioData data)
    {
        if (_audioTable.TryGetValue(id, out data))
        {
            return true;
        }

        Debug.LogWarning($"AudioId {id} がAudioLibraryに登録されていません。");
        return false;
    }

    // AudioDataが再生可能か確認する
    private bool IsPlayable(AudioData data)
    {
        if (data == null)
        {
            Debug.LogWarning("AudioDataがnullです。");
            return false;
        }

        if (data.Clip == null)
        {
            Debug.LogWarning($"{data.name} にAudioClipが設定されていません。", data);
            return false;
        }

        return true;
    }


    // ==================================================
    // ----- Mixer Volume -----
    // ==================================================

    // Master音量を設定する
    public void SetMasterVolume(float volume)
    {
        SetVolume(_masterVolumeParameter, volume);
    }

    // BGM音量を設定する
    public void SetBGMVolume(float volume)
    {
        SetVolume(_bgmVolumeParameter, volume);
    }

    // SE音量を設定する
    public void SetSEVolume(float volume)
    {
        SetVolume(_seVolumeParameter, volume);
    }

    // 音量を0～1からデシベルに変換してAudioMixerへ設定する
    private void SetVolume(string parameterName, float volume)
    {
        if (_audioMixer == null)
        {
            Debug.LogError("AudioMixerが設定されていません。");
            return;
        }

        volume = Mathf.Clamp01(volume);

        float decibel = volume > 0.0001f ? Mathf.Log10(volume) * 20f : -80f;

        bool success = _audioMixer.SetFloat(parameterName, decibel);

        if (!success)
        {
            Debug.LogWarning($"AudioMixerのパラメータが見つかりません: {parameterName}");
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
