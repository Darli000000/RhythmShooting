//using AK.Wwise;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityServiceLocator;
//using static AkEvent;
//using static UnityEditor.EditorApplication;

public class RhythmController : MonoBehaviour
{
    // 单例模式，获取静态成员属性，即节奏控制器对象
    public static RhythmController Instance { get; private set; }

    // Wwise MusicEvent, 回调函数注册方案2
    //public AK.Wwise.Event MusicEvent;

    // Wwise中用于控制音乐的主要组件
    //AkEvent akEvent;

    public float bpm = 105.0f; // 音乐的 BPM

    // 进入曲谱前的空出的节拍数
    // public int enterBeat = 8;

    /* 简易乐谱部分 */
    /*// 定义一个公共的枚举
    public enum NoteType
    {
        QuarterNote, // 四分音符
        EighthNote   // 八分音符
    }
    // 乐谱容器
    public int[] musicScore;
    // 音符指针
    int noteIndex = 0;
    // 乐谱中的音符类型（半拍或一拍、八分音符或四分音符）
    public NoteType selectedNote;
*/

    // 当前歌曲位置（以秒为单位）
    //float songPosition = 0.0f;
    // 歌曲上一帧的位置
    //private float lastFrameSongTime = 0.0f;

    // 当前帧为节拍跳动拍的标志字段
    public bool OnBeatParam { get; private set; }

    // 当前歌曲位置（以节拍为单位，从0开始）
    int songPositionInBeats = 0;

    // 自歌曲开始时经过的秒数
    // float dspSongTime = 0.0f;

    // 每拍的间隔时间每个节拍的秒数
    float beatInterval;

    // 距离上一拍的时间
    float timeSinceLastBeat = 0;

    /* 音乐时间校准 */
    /*// 上次校准真实音乐时间的时刻
    private float lastSyncTime = 0f;
    // 校准间隔秒数
    private const float syncInterval = 0.1f;*/

    // 反应阈值
    public float JudgeThreshold = 0.15f;
    // 记录每一拍是否已经用掉了可用行动
    bool availabilityOfCurrentBeat = false;


    /// <summary>
    /// 向 AkEvent 追加一个节奏回调（不覆盖 Designer 已有配置）。
    /// </summary>
    /// <param name="targetGo">接收回调的 GameObject</param>
    /// <param name="methodName">该物体上脚本里的方法名</param>
    /// <param name="flags">需要监听的 AkCallbackType，可组合</param>
    //public void AddCallback(GameObject targetGo, string methodName, AkCallbackType flags)
    //{
    //    if (akEvent == null || akEvent.useCallbacks == false)
    //    {
    //        Debug.LogError("akEvent is null or akEvent.useCallbacks is false");
    //        return;
    //    }
    //    if (targetGo == null || string.IsNullOrEmpty(methodName))
    //        return;

    //    var cbFlags = new CallbackFlags { value = (uint)flags };

    //    var callbackData = new CallbackData
    //    {
    //        GameObject = targetGo,
    //        FunctionName = methodName,
    //        Flags = cbFlags
    //    };

    //    // 线程安全、空安全地追加
    //    (akEvent.Callbacks ??= new List<CallbackData>()).Add(callbackData);
    //}


    //private void Awake()
    //{
    //    // 设置静态实例对象为this
    //    Instance = this;

    //    // 设置on beat为false 
    //    OnBeatParam = false;

    //    akEvent = GetComponent<AkEvent>();
    //    if (akEvent != null)
    //        akEvent.useCallbacks = true;
    //    else
    //        Debug.LogError("RhythmController need component AkEvent!!!");
    //}

    // Start is called before the first frame update
    void Start()
    {
        /* ---- 向GameManager注册注册相关节奏Action ---- */
        // 注册BeatStepForward函数
        GameManager.OnMusicAction += BeatStepForward;

        /* ---- 向AkEvent注册注册相关节奏Action ---- */
        // error：不要用这个函数动态添加
        //AddCallback(gameObject, "BeatStepForward", AkCallbackType.AK_MusicSyncBeat);

        //MusicEvent.Post(gameObject, (uint)AkCallbackType.AK_MusicSyncBeat, CallbackFunction);


        // 计算每拍的时间间隔（以秒为单位）
        beatInterval = 60.0f / bpm;

    }

    //void CallbackFunction(object in_cookie, AkCallbackType in_type, object in_info)
    //{
    //    // 在这里触发节拍相关逻辑，例如：
    //    GameManager.PushRhythmAction();
    //}


    void Update()
    {
        // 记录音乐开始播放的时间
        /*if (dspSongTime == 0.0f)
        {
            songPosition = 0f;
            //lastFrameSongTime = 0f;
            //lastSyncTime = 0f;
        }*/

        // 每帧临时更新songPosition
        //songPosition += Time.deltaTime;
        timeSinceLastBeat += Time.deltaTime;

        // 更新availabilityOfCurrentBeat参数（逻辑：从每一拍开始的点前后+-半个拍子时值来计算）
        if (timeSinceLastBeat >= beatInterval/2 - 0.02)
        {
            // 从每排的终点提前一个很小的间隔开始，基于释放动作的availablity
            availabilityOfCurrentBeat = true;
        }


        // 定期用AudioSettings.dspTime校准songPosition，防止累积误差
        /*if (songPosition - lastSyncTime >= syncInterval)
        {
            songPosition = (float)(AudioSettings.dspTime - dspSongTime);
            lastSyncTime = songPosition;
        }*/

        // 一拍后的处理
        /*if (timeSinceLastBeat >= beatInterval)
        {
            timeSinceLastBeat -= beatInterval; // 保留余量而非置0
        }*/

        // 更新节拍位置
        //songPositionInBeats = (int)(songPosition / beatInterval);

        // 调试信息
        //Debug.Log($"timeSinceLastBeat:{timeSinceLastBeat}; songPosition:{songPosition}; songPositionInBeats:{songPositionInBeats}");
        // 更新上一帧的歌曲位置
        //lastFrameSongTime = songPosition;
    }

    private void LateUpdate()
    {
        // 每一帧结束都要清除beat标志位
        OnBeatParam = false;
    }


    // 回调函数，在wwise触发节拍上的回调事件时调用
    public void BeatStepForward()
    {
        // 调试信息
        Debug.Log($"timeSinceLastBeat:{timeSinceLastBeat}; songPositionInBeats:{songPositionInBeats}");

        songPositionInBeats++;
        timeSinceLastBeat = 0;
        OnBeatParam = true;
    }


    // 调用此函数即代表执行了节奏Action
    public bool RhythmActionAvailablityCheck()
    {
        if (availabilityOfCurrentBeat == false)
        {
            Debug.Log("Redundant Action!!!");
            return false;
        }
        else
        {
            // 若available，则先将available置为false
            availabilityOfCurrentBeat = false;
            Debug.Log($"Action Timing Checking ...... timeSinceLastBeat:{timeSinceLastBeat}; beatInterval:{beatInterval}");

            // 再判断行动时机
            if (timeSinceLastBeat>=beatInterval/2 && timeSinceLastBeat<= beatInterval - JudgeThreshold)
            {
                Debug.Log("Too Early!!!");
                return false;
            }
            else if (timeSinceLastBeat >= beatInterval - JudgeThreshold || timeSinceLastBeat <= JudgeThreshold)
            {
                Debug.Log("Good!!!");
                return true;
            }
            else if (timeSinceLastBeat >= JudgeThreshold && timeSinceLastBeat <= beatInterval / 2)
            {
                Debug.Log("Too Late!!!");
                return false;
            }
            else
            {
                Debug.Log("Unexpected Timing");
                return false;
            }
        }
    }
}
