using TMPro;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement; // ใช้สำหรับโหลดฉากใหม่

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("UI Panels")]
    public GameObject gameOverPanel;
    public GameObject victoryPanel;
    public TextMeshProUGUI scoreText;

    [Header("Game State")]
    public bool isGameEnded = false;

    private bool isAnalyticsInitialized = false;
    private float runStartTime;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    async void Start()
    {
        // 1. Initialize Analytics เมื่อเริ่มเกม
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
                AnalyticsService.Instance.StartDataCollection();
                isAnalyticsInitialized = true;
                Debug.Log("<color=green>Analytics Initialized in GameManager!</color>");
            }
            else
            {
                isAnalyticsInitialized = true;
            }

            // 2. เริ่มจับเวลาและส่ง Event เริ่มเกม
            SendRunStartedEvent();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Analytics Initialization Failed: {e.Message}");
        }
    }

    public void GameOver()
    {
        if (isGameEnded) return;
        isGameEnded = true;

        Debug.Log("YOU DIED!");
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Victory()
    {
        if (isGameEnded) return;
        isGameEnded = true;

        Debug.Log("MISSION COMPLETE!");
        if (victoryPanel != null) victoryPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting Game...");
        Application.Quit();
    }

    // --- เพิ่มฟังก์ชันนี้สำหรับปุ่ม "Main Menu" ---
    public void LoadMainMenu()
    {
        Time.timeScale = 1f; // คืนค่าเวลาก่อนเปลี่ยนฉาก
        SceneManager.LoadScene("MainMenu"); // ต้องตั้งชื่อ Scene เมนูว่า "MainMenu"
    }
    private void SendRunStartedEvent()
    {
        if (!isAnalyticsInitialized) return;
        runStartTime = Time.time;

        try
        {
            AnalyticsService.Instance.RecordEvent(new CustomEvent("runStarted"));
            Debug.Log("Analytics: runStarted"); // เพิ่มเช็กว่าเริ่มเก็บเวลา
        }
        catch (System.Exception e) { Debug.LogError("Analytics Error: " + e.Message); }
    }

    public void SendRunEndedEvent(bool isWin)
    {
        if (!isAnalyticsInitialized) return;

        float playTimeSeconds = Time.time - runStartTime;

        // ย้าย Log มาไว้ข้างบนก่อน เพื่อเช็กว่าฟังก์ชันนี้ถูกเรียกจริงๆ ไหม
        Debug.Log($"[เตรียมส่งข้อมูล] Analytics: Run Ended | {(isWin ? "Win" : "Died")} | Time: {playTimeSeconds}s");

        try
        {
            var endEvent = new CustomEvent("runEnded")
            {
                { "result", isWin ? "completed" : "died" },
                { "playTimeSeconds", playTimeSeconds }
            };

            AnalyticsService.Instance.RecordEvent(endEvent);
            AnalyticsService.Instance.Flush();
            Debug.Log("<color=green>ส่งข้อมูล Analytics สำเร็จ!</color>"); // ถ้าถึงบรรทัดนี้แปลว่าส่งผ่าน
        }
        catch (System.Exception e)
        {
            Debug.LogError($"ส่งข้อมูล Analytics พลาด: {e.Message}");
        }
    }

    public void SendPostDeathActionEvent(string actionType)
    {
        if (!isAnalyticsInitialized) return;

        try
        {
            var actionEvent = new CustomEvent("postDeathAction")
            {
                { "actionTaken", actionType }
            };
            AnalyticsService.Instance.RecordEvent(actionEvent);
            AnalyticsService.Instance.Flush();
            Debug.Log($"<color=green>Analytics: postDeathAction ({actionType}) สำเร็จ!</color>");
        }
        catch (System.Exception e) { Debug.LogError("Analytics Error: " + e.Message); }

    }
}