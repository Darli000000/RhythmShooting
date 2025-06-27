using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RhythmController : MonoBehaviour
{
    // 单例模式，获取静态成员属性，即节奏控制器对象
    public static RhythmController Instance { get; private set; }

    public float bpm = 120.0f; // 音乐的 BPM
    //public float noteSpeed = 500.0f; // 音符滚动速度

    // 进入曲谱前的空出的节拍数
    public int enterBeat = 8;

    // 音乐源
    private AudioSource audioSource;

    /* 简易乐谱部分 */
    // 定义一个公共的枚举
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


    // 当前歌曲位置（以秒为单位）
    float songPosition = 0.0f;
    // 歌曲上一帧的位置
    private float lastFrameSongTime = 0.0f;

    // 当前歌曲位置（以节拍为单位，从0开始）
    int songPositionInBeats = 0;

    // 自歌曲开始时经过的秒数
    float dspSongTime = 0.0f;

    // 每拍的间隔时间每个接拍的秒数
    float beatInterval;

    // 距离上一拍的时间
    float timeSinceLastBeat = 0;

    /* 音乐时间校准 */
    // 上次校准真实音乐时间的时刻
    private float lastSyncTime = 0f;
    // 校准间隔秒数
    private const float syncInterval = 0.1f;

    // 反应阈值
    public float JudgeThreshold = 0.05f;


    private void Awake()
    {
        // 设置静态实例对象为this
        Instance = this;
    }

    // Start is called before the first frame update
    void Start()
    {
        // 计算每拍的时间间隔（以秒为单位）
        beatInterval = 60.0f / bpm;

        // 获取声音源
        audioSource = GetComponent<AudioSource>();

        // 播放音乐
        if(audioSource != null )
        {
            audioSource.Play();
        }
        else
        {
            Debug.LogError("Cannot find AudioSource");
        }
    }


    // Update is called once per frame
    /*void Update()
    {
        // 记录音乐开始播放的时间
        if (dspSongTime == 0.0f)
        {
            dspSongTime = (float)AudioSettings.dspTime;
            lastFrameSongTime = 0f;
            Debug.Log("dspSongTime:"+dspSongTime);
        }

        // 确定自歌曲开始以来经过了多少秒
        songPosition = (float)(AudioSettings.dspTime - dspSongTime);

        // 距离上一帧经过的时间差
        float deltaTime = songPosition - lastFrameSongTime;

        // 更新距离上一拍的时间
        timeSinceLastBeat += deltaTime;

        // 记录一拍内的时间
        if (timeSinceLastBeat >= beatInterval)
        {
            //Debug.Log("timeSinceLastBeat:" + timeSinceLastBeat + "; songPosition:" + songPosition + "; songPositionInBeats:" + songPositionInBeats + "; musicSystemTime:" + AudioSettings.dspTime);
            timeSinceLastBeat -= beatInterval;
            //Debug.Log("deltaInterval:" + (AudioSettings.dspTime - songPosition - dspSongTime));
        }

        // 确定自歌曲开始以来经过了多少个节拍
        songPositionInBeats = (int)(songPosition / beatInterval);

        Debug.Log("timeSinceLastBeat:" + timeSinceLastBeat + "; songPosition:" + songPosition + "; songPositionInBeats:" + songPositionInBeats + "; lastFrameSongTime:" + lastFrameSongTime);
        
        // 更新上一帧的歌曲位置
        lastFrameSongTime = songPosition;
    }*/
    void Update()
    {
        // 记录音乐开始播放的时间
        if (dspSongTime == 0.0f)
        {
            dspSongTime = (float)AudioSettings.dspTime;
            songPosition = 0f;
            lastFrameSongTime = 0f;
            lastSyncTime = 0f;
            Debug.Log("dspSongTime:" + dspSongTime);
        }

        // 每帧临时更新songPosition
        songPosition += Time.deltaTime;
        timeSinceLastBeat += Time.deltaTime;

        // 定期用AudioSettings.dspTime校准songPosition，防止累积误差
        /*if (songPosition - lastSyncTime >= syncInterval)
        {
            songPosition = (float)(AudioSettings.dspTime - dspSongTime);
            lastSyncTime = songPosition;
        }*/

        // 一拍后的处理
        if (timeSinceLastBeat >= beatInterval)
        {
            timeSinceLastBeat -= beatInterval; // 保留余量而非置0
        }

        // 更新节拍位置
        songPositionInBeats = (int)(songPosition / beatInterval);

        // 调试信息
        Debug.Log($"timeSinceLastBeat:{timeSinceLastBeat}; songPosition:{songPosition}; songPositionInBeats:{songPositionInBeats}");
        Debug.Log($"AudioSongPosition:{(float)AudioSettings.dspTime - dspSongTime}");
        // 更新上一帧的歌曲位置
        lastFrameSongTime = songPosition;
    }



    // 判断最后一个音符是否在判定范围内
    public bool CanLaunch()
    {
        /*if (currentNotes[0].Count <= 0)
        {
            return false;
        }

        Image note = currentNotes[1][0];

        RectTransform childRectTransform = note.GetComponent<RectTransform>();
        Vector2 pos = childRectTransform.anchoredPosition;

        if (pos.x <= noteValidRange)
            return true;
        else
            return false;*/

        return false;

    }
}
