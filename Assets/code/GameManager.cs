using System.Collections.Generic;
using Unity.Services.Core;
using Unity.Services.Analytics;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("UI Panels")]
    public GameObject gameOverPanel;
    public GameObject victoryPanel;

    [Header("Game State")]
    public bool isGameEnded = false;
    private float runStartTime;
    private bool isAnalyticsInitialized = false;

    // --- ตัวแปรสำหรับเก็บข้อมูล Analytics ---
    private int restartCount = 0; // สำหรับคำนวณ Replay Rate

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); // ให้ GameManager อยู่ข้าม Scene เพื่อเก็บค่า Restart
        }
        else Destroy(gameObject);
    }

    async void Start()
    {
        runStartTime = Time.time; // เริ่มจับเวลา Session ของด่านนี้

        try
        {
            await UnityServices.InitializeAsync();
            AnalyticsService.Instance.StartDataCollection();
            isAnalyticsInitialized = true;
            Debug.Log("Unity Analytics Initialized Successfully");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Analytics Initialization Failed: " + e.Message);
        }
    }

    // ฟังก์ชันส่งข้อมูลไปยัง Unity Cloud
    private void SendGameplayAnalytics(bool isWin)
    {
        if (!isAnalyticsInitialized) return;

        // 1. คำนวณ Session Length (เวลาที่ใช้ในด่านนี้)
        float sessionLength = Time.time - runStartTime;

        // 2. ระบุ Level Name
        string currentLevel = SceneManager.GetActiveScene().name;

        // 3. สร้าง Custom Event "LevelReport"
        Dictionary<string, object> parameters = new Dictionary<string, object>
        {
            { "levelName", currentLevel },
            { "sessionLength", (int)sessionLength }, // ส่งเป็นวินาที
            { "isCompleted", isWin },               // Level Completion Rate (True/False)
            { "replayCount", restartCount }         // Replay Rate (ดูว่ากดเริ่มใหม่กี่ครั้ง)
        };

        AnalyticsService.Instance.RecordEvent(new CustomEvent("LevelReport") { { "isCompleted", isWin }, { "replayCount", restartCount }, { "sessionLength", (int)sessionLength } });
        AnalyticsService.Instance.Flush(); // ส่งข้อมูลทันที

        Debug.Log($"Analytics Sent: Win={isWin}, Time={sessionLength}s, Replays={restartCount}");
    }

    public void GameOver()
    {
        if (isGameEnded) return;
        isGameEnded = true;

        SendGameplayAnalytics(false); // ส่งข้อมูลว่าไม่ผ่านด่าน (Completion Rate = false)

        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Victory()
    {
        if (isGameEnded) return;
        isGameEnded = true;

        SendGameplayAnalytics(true); // ส่งข้อมูลว่าผ่านด่าน (Completion Rate = true)

        if (victoryPanel != null) victoryPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        restartCount++; // เพิ่มจำนวนการเล่นใหม่
        Time.timeScale = 1f;
        isGameEnded = false;
        runStartTime = Time.time; // รีเซ็ตเวลาเริ่มเล่นใหม่
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}