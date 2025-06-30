using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public delegate void OnMusic();

public class GameManager : MonoBehaviour
{

    public static GameManager instance;

    // 游戏状态控制
    private bool gameStarted = false;

    public static event OnMusic OnMusicAction;



    // 外部组件引用
    public GameObject player;
    // 音乐系统
    // 地形系统

    // PS: 在Inspector中手动关联


    void Awake()
    {
        // 确保只有一个 GameManager 实例存在
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); // 保持 GameManager 在场景切换时不被销毁
        }
        else
        {
            Destroy(gameObject); // 如果已经存在实例，则销毁新的实例
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        InitializeGame();

    }

    /// <summary>
    /// Function meant to be called from a Callback function. This will push all RhythmActions scripts subscribed to the OnMusicAction OnMusic type Event. 
    /// </summary>
    public static void PushRhythmAction()
    {
        // If nothing is subscribed to it, don't call. 
        if (OnMusicAction != null)
        {
            OnMusicAction();
        }
    }

    // 初始化游戏流程，启动必要的系统
    public void InitializeGame()
    {
        if (!gameStarted || player == null) //TODO: 此处还应该加上对音乐系统和地形系统的检查
        {
            gameStarted = true;
            // 初始化音乐系统
            // 初始化地形系统
            // 其他初始化逻辑
        }
    }

    // 停止游戏流程，清理资源
    public void EndGame()
    {
        gameStarted = false;
        // 清理音乐系统
        // 清理地形系统
        // TODO: 添加结算界面，返回菜单等逻辑

    }

    public bool IsGameRunning()
    {
        return gameStarted;
    }
    // Update is called once per frame
    void Update()
    {

    }
}
