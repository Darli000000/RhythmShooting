using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OnBeatPushActions : MonoBehaviour
{
    //////////////////////////////////////////////////////////////////////////////////////// TRANSFORM
    [System.Serializable]
    public class ModificationClass
    {
        [Range(0f, 1f)]
        public float x = 0.079f;
        [Range(0f, 1f)]
        public float y = 0.044f;
        [Range(0f, 1f)]
        public float z = 0.041f;
        [Range(0f, 1f)]
        public float Randomness = 0f;

        [HideInInspector]
        public Vector3 ScaleAmount = Vector3.zero;
        [HideInInspector]
        public Vector3 ScaleOriginal;
    }
    public ModificationClass Modifications;
    public IEnumerator ActionProgress;
    [Range(0.1f, 10f)]
    public float Speed = 2.56f;

    [Header("Beat Subscription")]
    [SerializeField] private bool retrySubscribeIfControllerMissing = true;
    [SerializeField] private bool logSubscription = true;
    [SerializeField] private bool logBeatReceived = false;

    private MusicController subscribedController;
    private bool isSubscribed;
    private bool hasStarted;
    private bool hasCachedOriginalScale;

    private Coroutine subscribeRetryCoroutine;
    private Coroutine actionCoroutine;

    //////////////////////////////////////////////////////////////////////////////////////// FUNCTIONS

    private void Awake()
    {
        EnsureModificationObject();
    }

    private void OnEnable()
    {
        /*
         * OnEnable 可能早于 MusicController.Awake / Start。
         * 所以这里只尝试订阅一次。
         * 如果 MusicController.Instance 还不存在，不报错，不强行处理，留给 Start 或 retry coroutine。
         */
        TrySubscribeToMusicController();

        if (hasStarted && !isSubscribed && retrySubscribeIfControllerMissing)
        {
            StartSubscribeRetry();
        }
    }

    //public void Start()
    //{
    //    //GameManager.OnMusicAction += PushActions;

    //    // 先不使用这个动态注册(旧wwise逻辑，弃用)
    //    //RhythmController.Instance.AddCallback(gameObject, "PushActions", AkCallbackType.AK_MusicSyncBeat);
    //    Modifications.ScaleOriginal = transform.localScale;
    //}

    private void Start()
    {
        hasStarted = true;

        CacheOriginalScaleIfNeeded();

        /*
         * Start 阶段再次尝试订阅。
         * 这是为了处理 OnEnable 时 MusicController.Instance 还没准备好的情况。
         */
        if (!TrySubscribeToMusicController() && retrySubscribeIfControllerMissing)
        {
            StartSubscribeRetry();
        }
    }

    private void OnDisable()
    {
        /*
         * 行业里常见原则：
         * OnEnable 订阅，OnDisable 退订。
         * 这样对象被临时禁用时，不会继续接收 Beat。
         */
        StopSubscribeRetry();
        UnsubscribeFromMusicController();

        StopActionAndReset();
    }

    private void OnDestroy()
    {
        /*
         * OnDestroy 再做一次防御性清理。
         * 即使 OnDisable 已经调用过，重复调用也是安全的。
         */
        StopSubscribeRetry();
        UnsubscribeFromMusicController();
    }

    //////////////////////////////////////////////////////////////////////////////////////// SUBSCRIPTION

    private bool TrySubscribeToMusicController()
    {
        if (!isActiveAndEnabled)
            return false;

        MusicController controller = MusicController.Instance;

        if (controller == null)
            return false;

        if (isSubscribed && subscribedController == controller)
            return true;

        if (isSubscribed && subscribedController != controller)
        {
            UnsubscribeFromMusicController();
        }

        subscribedController = controller;

        /*
         * 防御性写法：
         * 先 -= 再 +=，避免因为生命周期顺序问题重复订阅同一个 handler。
         */
        subscribedController.OnBeat -= HandleBeat;
        subscribedController.OnBeat += HandleBeat;

        isSubscribed = true;

        if (logSubscription)
        {
            Debug.Log($"[OnBeatPushActions] Subscribed to MusicController.OnBeat on {gameObject.name}.");
        }

        return true;
    }

    private void UnsubscribeFromMusicController()
    {
        if (!isSubscribed)
        {
            subscribedController = null;
            return;
        }

        if (subscribedController != null)
        {
            subscribedController.OnBeat -= HandleBeat;
        }

        if (logSubscription)
        {
            Debug.Log($"[OnBeatPushActions] Unsubscribed from MusicController.OnBeat on {gameObject.name}.");
        }

        subscribedController = null;
        isSubscribed = false;
    }

    private void StartSubscribeRetry()
    {
        if (subscribeRetryCoroutine != null)
            return;

        if (!isActiveAndEnabled)
            return;

        subscribeRetryCoroutine = StartCoroutine(SubscribeWhenMusicControllerAvailable());
    }

    private void StopSubscribeRetry()
    {
        if (subscribeRetryCoroutine == null)
            return;

        StopCoroutine(subscribeRetryCoroutine);
        subscribeRetryCoroutine = null;
    }

    private IEnumerator SubscribeWhenMusicControllerAvailable()
    {
        while (isActiveAndEnabled && !isSubscribed)
        {
            if (TrySubscribeToMusicController())
                break;

            yield return null;
        }

        subscribeRetryCoroutine = null;
    }

    //////////////////////////////////////////////////////////////////////////////////////// BEAT CALLBACK

    private void HandleBeat(int beatIndex, double beatSongTime)
    {
        if (!isActiveAndEnabled)
            return;

        CacheOriginalScaleIfNeeded();

        if (logBeatReceived)
        {
            Debug.Log(
                $"[OnBeatPushActions] Beat received on {gameObject.name}. " +
                $"beat={beatIndex}, beatSongTime={beatSongTime:F6}"
            );
        }

        PushActions();
    }

    //////////////////////////////////////////////////////////////////////////////////////// ACTIONS

    public void PushActions()
    {
        if (!isActiveAndEnabled)
            return;

        CacheOriginalScaleIfNeeded();

        if (actionCoroutine != null)
        {
            StopCoroutine(actionCoroutine);
            actionCoroutine = null;
            ResetAll();
        }

        actionCoroutine = StartCoroutine(TransformPerformer());
    }

    public void ResetAll()
    {
        if (!hasCachedOriginalScale)
            return;

        transform.localScale = Modifications.ScaleOriginal;
    }

    private void StopActionAndReset()
    {
        if (actionCoroutine != null)
        {
            StopCoroutine(actionCoroutine);
            actionCoroutine = null;
        }

        if (hasCachedOriginalScale)
        {
            ResetAll();
        }
    }

    private IEnumerator TransformPerformer()
    {
        float rand = Modifications.Randomness;

        Vector3 scaleModification = new Vector3(
            Modifications.x + Random.Range(0f, rand),
            Modifications.y + Random.Range(0f, rand),
            Modifications.z + Random.Range(0f, rand)
        );

        Modifications.ScaleAmount = Modifications.ScaleOriginal + scaleModification;

        float speedWithRandom = Speed + rand * 10f;

        bool isModified = false;

        while (!isModified)
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                Modifications.ScaleAmount,
                Time.deltaTime * speedWithRandom
            );

            float dist = Vector3.Distance(transform.localScale, Modifications.ScaleAmount);

            if (dist < 0.01f)
            {
                isModified = true;
                transform.localScale = Modifications.ScaleAmount;
            }

            yield return null;
        }

        bool isNormal = false;

        while (!isNormal)
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                Modifications.ScaleOriginal,
                Time.deltaTime * speedWithRandom
            );

            float dist = Vector3.Distance(transform.localScale, Modifications.ScaleOriginal);

            if (dist < 0.01f)
            {
                isNormal = true;
                transform.localScale = Modifications.ScaleOriginal;
            }

            yield return null;
        }

        actionCoroutine = null;
    }

    //////////////////////////////////////////////////////////////////////////////////////// HELPERS

    private void EnsureModificationObject()
    {
        if (Modifications == null)
        {
            Modifications = new ModificationClass();
        }
    }

    private void CacheOriginalScaleIfNeeded()
    {
        EnsureModificationObject();

        if (hasCachedOriginalScale)
            return;

        Modifications.ScaleOriginal = transform.localScale;
        hasCachedOriginalScale = true;
    }

}

