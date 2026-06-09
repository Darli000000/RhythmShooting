using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicController : MonoBehaviour
{
    public static MusicController Instance { get; private set; }

    [Header("Audio")]
    [SerializeField] private AudioSource musicSource = null;

    [Header("Rhythm Settings")]
    [SerializeField] private double bpm = 100.0;
    [SerializeField] private int beatsPerBar = 4;

    [Tooltip("First Beat Offset Setting")]
    [SerializeField] private double firstBeatOffsetSeconds = 0.0;

    [Header("Playback")]
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool loop = true;

    [Header("Debug")]
    [SerializeField] private bool logEveryBeat = true;

    public bool OnBeatParam { get; private set; }
    public int CurrentBeatIndex { get; private set; } = -1;
    public int CurrentBarIndex { get; private set; } = -1;
    public int CurrentBeatInBar { get; private set; } = -1;

    // Callback Events
    public event Action<int, double> OnBeat;


    public double CurrentSongTimeSeconds { get; private set; }
    public double TimeSinceLastBeatSeconds { get; private set; }

    private int previousRawSample;
    private long loopCount;

    private int nextBeatIndex;
    private double lastBeatSongTime = -1.0;
    private float lastBeatGameTime = -1.0f;

    public double BeatIntervalSeconds => 60.0 / bpm;
    public double Bpm => bpm;

    public enum RhythmTimingGrade
    {
        NotReady,
        Good,
        TooEarly,
        TooLate
    }

    public struct RhythmTimingResult
    {
        public RhythmTimingGrade Grade;

        public int TargetBeatIndex;
        public double SongTimeSeconds;
        public double TargetBeatTimeSeconds;
        public double SignedOffsetSeconds;
        public double DistanceSeconds;
        public double BeatIntervalSeconds;
        public double JudgeThresholdSeconds;

        public bool IsGood => Grade == RhythmTimingGrade.Good;
        public bool IsReady => Grade != RhythmTimingGrade.NotReady;
    }

    // test param
    //private int numOfOnBeatFrames = 2;
    //private int onBeatFrameCount = 0;

    private void Reset()
    {
        musicSource = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[MusicController] Multiple MusicControllers found. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();

        if (musicSource == null)
        {
            Debug.LogError("[MusicController] Missing AudioSource.");
            enabled = false;
            return;
        }

        musicSource.loop = loop;
    }

    private void Start()
    {
        ResetRuntimeState();

        AudioClip clip = musicSource.clip;

        Debug.Log(
            $"[MusicProbe Clip Runtime Info]\n" +
            $"clip={clip}\n" +
            $"clipName={clip?.name}\n" +
            $"loadState={clip?.loadState}\n" +
            $"loadType={clip?.loadType}\n" +
            $"preloadAudioData={clip?.preloadAudioData}\n" +
            $"loadInBackground={clip?.loadInBackground}\n" +
            $"length={clip?.length}\n" +
            $"samples={clip?.samples}\n" +
            $"frequency={clip?.frequency}\n" +
            $"channels={clip?.channels}"
        );

        if (playOnStart)
        {
            //musicSource.Play();

            //Debug.Log(
            //    $"[MusicProbe After Play] " +
            //    $"isPlaying={musicSource.isPlaying}, " +
            //    $"timeSamples={musicSource.timeSamples}, " +
            //    $"clip={musicSource.clip}, " +
            //    $"clipName={musicSource.clip?.name}"
            //);

            TryLoadAndPlay();

        }
    }

    private void TryLoadAndPlay()
    {
        AudioClip clip = musicSource.clip;

        if (clip == null)
        {
            Debug.LogError("[MusicProbe] clip is null.");
            return;
        }

        Debug.Log($"[MusicProbe] Before LoadAudioData: {clip.loadState}");

        bool loadRequested = clip.LoadAudioData();

        Debug.Log(
            $"[MusicProbe] LoadAudioData returned={loadRequested}, " +
            $"after request loadState={clip.loadState}"
        );

        StartCoroutine(PlayWhenLoaded());
    }

    private System.Collections.IEnumerator PlayWhenLoaded()
    {
        AudioClip clip = musicSource.clip;

        while (clip.loadState == AudioDataLoadState.Loading)
        {
            Debug.Log("[MusicProbe] Clip is loading...");
            yield return null;
        }

        Debug.Log($"[MusicProbe] Final loadState={clip.loadState}");

        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogError($"[MusicProbe] Clip not loaded. Cannot play. loadState={clip.loadState}");
            yield break;
        }

        musicSource.Play();

        Debug.Log(
            $"[MusicProbe] Play called. " +
            $"isPlaying={musicSource.isPlaying}, " +
            $"timeSamples={musicSource.timeSamples}"
        );
    }


    private void Update()
    {
        if (musicSource == null || musicSource.clip == null)
            return;

        if (!musicSource.isPlaying)
            return;

        UpdateSongTimeFromSamples();
        DispatchDueBeats();
    }

    private void LateUpdate()
    {
        // 保持和你旧版类似：OnBeatParam 只在触发 Beat 的那一帧为 true

        OnBeatParam = false;
    }

    private void ResetRuntimeState()
    {
        previousRawSample = 0;
        loopCount = 0;

        nextBeatIndex = 0;
        CurrentBeatIndex = -1;
        CurrentBarIndex = -1;
        CurrentBeatInBar = -1;

        CurrentSongTimeSeconds = 0.0;
        TimeSinceLastBeatSeconds = 0.0;

        lastBeatSongTime = -1.0;
        lastBeatGameTime = -1.0f;

        OnBeatParam = false;
    }

    private void UpdateSongTimeFromSamples()
    {
        int rawSample = musicSource.timeSamples;
        AudioClip clip = musicSource.clip;

        // 如果 loop 后 timeSamples 从接近 clip.samples 回到 0，就记录 loop 次数
        if (loop && rawSample < previousRawSample)
        {
            loopCount++;
            Debug.Log($"[MusicController] Loop detected. loopCount={loopCount}");
        }

        previousRawSample = rawSample;

        long totalSamples = loopCount * (long)clip.samples + rawSample;
        CurrentSongTimeSeconds = totalSamples / (double)clip.frequency;

        if (lastBeatSongTime >= 0.0)
        {
            TimeSinceLastBeatSeconds = CurrentSongTimeSeconds - lastBeatSongTime;
        }
    }

    private void DispatchDueBeats()
    {
        AudioClip clip = musicSource.clip;
        double sampleRate = clip.frequency;

        double beatIntervalSamples = BeatIntervalSeconds * sampleRate;
        double firstBeatSample = firstBeatOffsetSeconds * sampleRate;

        long currentTotalSamples = loopCount * (long)clip.samples + musicSource.timeSamples;

        while (true)
        {
            double nextBeatSample = firstBeatSample + nextBeatIndex * beatIntervalSamples;

            if (currentTotalSamples < nextBeatSample)
                break;

            DispatchBeat(nextBeatIndex, nextBeatSample / sampleRate);
            nextBeatIndex++;
        }
    }

    private void DispatchBeat(int beatIndex, double beatSongTime)
    {
        float currentGameTime = Time.time;

        double deltaSongTime = lastBeatSongTime < 0.0
            ? -1.0
            : beatSongTime - lastBeatSongTime;

        float deltaGameTime = lastBeatGameTime < 0.0f
            ? -1.0f
            : currentGameTime - lastBeatGameTime;

        CurrentBeatIndex = beatIndex;
        CurrentBarIndex = beatIndex / beatsPerBar;
        CurrentBeatInBar = beatIndex % beatsPerBar;

        lastBeatSongTime = beatSongTime;
        lastBeatGameTime = currentGameTime;

        TimeSinceLastBeatSeconds = 0.0;
        OnBeatParam = true;

        // Beat callback
        OnBeat?.Invoke(beatIndex, beatSongTime);

        // test
        //onBeatFrameCount = numOfOnBeatFrames;

        if (logEveryBeat)
        {
            Debug.Log(
                $"[SyncBeat] " +
                $"beat={CurrentBeatIndex}, " +
                $"bar={CurrentBarIndex}, " +
                $"beatInBar={CurrentBeatInBar}, " +
                $"gameTime={currentGameTime:F6}, " +
                $"songTime={CurrentSongTimeSeconds:F6}, " +
                $"theoreticalBeatTime={beatSongTime:F6}, " +
                $"deltaGameTime={deltaGameTime:F6}, " +
                $"deltaSongTime={deltaSongTime:F6}, " +
                $"timeSamples={musicSource.timeSamples},"
                //+ $"onBeatParam={OnBeatParam},"
            );
        }
    }


    // 用于Rhythm Action判定的函数
    // 判定当前输入距离最近的目标拍点有多远。
    public RhythmTimingResult EvaluateTiming(double judgeThresholdSeconds)
    {
        RhythmTimingResult result = new RhythmTimingResult
        {
            Grade = RhythmTimingGrade.NotReady,
            TargetBeatIndex = -1,
            SongTimeSeconds = CurrentSongTimeSeconds,
            TargetBeatTimeSeconds = -1.0,
            SignedOffsetSeconds = 0.0,
            DistanceSeconds = double.PositiveInfinity,
            BeatIntervalSeconds = BeatIntervalSeconds,
            JudgeThresholdSeconds = judgeThresholdSeconds
        };

        if (musicSource == null || musicSource.clip == null || !musicSource.isPlaying)
        {
            return result;
        }

        if (bpm <= 0.0)
        {
            Debug.LogError("[MusicController] BPM must be greater than 0.");
            return result;
        }

        // 关键：输入判定时主动刷新一次 song time，避免读到上一帧缓存
        UpdateSongTimeFromSamples();

        double songTime = CurrentSongTimeSeconds;
        double interval = BeatIntervalSeconds;

        // 当前音乐时间相对第一拍的位置
        double beatPosition = (songTime - firstBeatOffsetSeconds) / interval;

        // 找最近的目标拍点
        int targetBeatIndex = Math.Max(0, (int)Math.Floor(beatPosition + 0.5));

        double targetBeatTime = firstBeatOffsetSeconds + targetBeatIndex * interval;
        double signedOffset = songTime - targetBeatTime;
        double distance = Math.Abs(signedOffset);

        RhythmTimingGrade grade;

        if (distance <= judgeThresholdSeconds)
        {
            grade = RhythmTimingGrade.Good;
        }
        else if (signedOffset < 0.0)
        {
            grade = RhythmTimingGrade.TooEarly;
        }
        else
        {
            grade = RhythmTimingGrade.TooLate;
        }

        result.Grade = grade;
        result.TargetBeatIndex = targetBeatIndex;
        result.SongTimeSeconds = songTime;
        result.TargetBeatTimeSeconds = targetBeatTime;
        result.SignedOffsetSeconds = signedOffset;
        result.DistanceSeconds = distance;
        result.BeatIntervalSeconds = interval;
        result.JudgeThresholdSeconds = judgeThresholdSeconds;

        return result;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        OnBeat = null;
    }
}