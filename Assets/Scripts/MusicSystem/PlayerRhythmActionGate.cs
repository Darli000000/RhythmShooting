using UnityEngine;

[DisallowMultipleComponent]
public class PlayerRhythmActionGate : MonoBehaviour
{
    [Header("References")]
    private MusicController musicController;

    [Header("Timing")]
    [SerializeField] private double judgeThresholdSeconds = 0.1;

    [Tooltip("If true, TooEarly / TooLate also consume this target beat's action chance.")]
    [SerializeField] private bool consumeFailedAttempts = true;

    [Header("Debug")]
    [SerializeField] private bool logJudgement = true;

    private int lastConsumedTargetBeatIndex = int.MinValue;

    public double JudgeThresholdSeconds => judgeThresholdSeconds;

    private void Awake()
    {
        ResolveMusicController();
    }

    private void Start()
    {
        ResolveMusicController();
        ResetGate();
    }

    public void ResetGate()
    {
        lastConsumedTargetBeatIndex = int.MinValue;
    }

    public bool TryConsumeRhythmAction(string actionName)
    {
        if (!ResolveMusicController())
        {
            Debug.LogWarning($"[PlayerRhythmActionGate] No MusicController found. action={actionName}");
            return false;
        }

        MusicController.RhythmTimingResult timing =
            musicController.EvaluateTiming(judgeThresholdSeconds);

        if (!timing.IsReady)
        {
            if (logJudgement)
            {
                Debug.LogWarning($"[PlayerRhythmActionGate] Timing not ready. action={actionName}");
            }

            return false;
        }

        if (lastConsumedTargetBeatIndex == timing.TargetBeatIndex)
        {
            if (logJudgement)
            {
                Debug.Log(
                    $"[PlayerRhythmActionGate] Redundant Action!!! " +
                    $"action={actionName}, " +
                    $"targetBeat={timing.TargetBeatIndex}, " +
                    $"grade={timing.Grade}, " +
                    $"offset={timing.SignedOffsetSeconds:F6}"
                );
            }

            return false;
        }

        bool shouldConsume = consumeFailedAttempts || timing.IsGood;

        if (shouldConsume)
        {
            lastConsumedTargetBeatIndex = timing.TargetBeatIndex;
        }

        if (logJudgement)
        {
            Debug.Log(
                $"[PlayerRhythmActionGate] Action Timing Checking... " +
                $"action={actionName}, " +
                $"grade={timing.Grade}, " +
                $"targetBeat={timing.TargetBeatIndex}, " +
                $"songTime={timing.SongTimeSeconds:F6}, " +
                $"targetBeatTime={timing.TargetBeatTimeSeconds:F6}, " +
                $"offset={timing.SignedOffsetSeconds:F6}, " +
                $"distance={timing.DistanceSeconds:F6}, " +
                $"threshold={timing.JudgeThresholdSeconds:F6}"
            );
        }

        return timing.IsGood;
    }

    private bool ResolveMusicController()
    {
        if (musicController != null)
            return true;

        musicController = MusicController.Instance;
        return musicController != null;
    }
}
