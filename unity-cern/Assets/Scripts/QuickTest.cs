using UnityEngine;
using TMPro;

/// <summary>
/// Quick test script to verify GM detector simulation without full VR setup
/// </summary>
public class QuickTest : MonoBehaviour
{
    [Header("Test Components")]
    public VoltageController voltageController;
    public CountRateManager countRateManager;
    public GraphPlotter graphPlotter;
    public AudioManager audioManager;
    
    [Header("Test UI")]
    public TextMeshProUGUI statusDisplay;
    public TextMeshProUGUI voltageDisplay;
    public TextMeshProUGUI countRateDisplay;
    
    private float testVoltage = 0f;
    private bool autoTest = false;
    
    void Start()
    {
        // Initialize test
        if (statusDisplay) statusDisplay.text = "GM Detector Test Ready";
        Debug.Log("🔬 GM Detector Quick Test Started");
    }
    
    void Update()
    {
        // Keyboard controls for testing
        if (Input.GetKeyDown(KeyCode.Space))
        {
            StartAutoTest();
        }
        
        if (Input.GetKey(KeyCode.UpArrow))
        {
            IncreaseVoltage();
        }
        
        if (Input.GetKey(KeyCode.DownArrow))
        {
            DecreaseVoltage();
        }
        
        // Update displays
        UpdateDisplays();
    }
    
    void StartAutoTest()
    {
        autoTest = !autoTest;
        if (autoTest)
        {
            Debug.Log("🚀 Starting Auto Test - Voltage sweep 0-1000V");
            if (statusDisplay) statusDisplay.text = "Running Auto Test...";
            StartCoroutine(AutoTestSequence());
        }
        else
        {
            StopAllCoroutines();
            if (statusDisplay) statusDisplay.text = "Auto Test Stopped";
        }
    }
    
    void IncreaseVoltage()
    {
        testVoltage = Mathf.Min(testVoltage + 10f, 1000f);
        if (voltageController) voltageController.SetVoltage(testVoltage);
    }
    
    void DecreaseVoltage()
    {
        testVoltage = Mathf.Max(testVoltage - 10f, 0f);
        if (voltageController) voltageController.SetVoltage(testVoltage);
    }
    
    void UpdateDisplays()
    {
        if (voltageController && voltageDisplay)
        {
            voltageDisplay.text = $"Voltage: {testVoltage:F0}V";
        }
        
        if (countRateManager && countRateDisplay)
        {
            float countRate = countRateManager.GetCurrentCountRate();
            countRateDisplay.text = $"Count Rate: {countRate:F1} cps";
        }
    }
    
    System.Collections.IEnumerator AutoTestSequence()
    {
        for (float v = 0f; v <= 1000f; v += 25f)
        {
            if (!autoTest) break;
            
            testVoltage = v;
            if (voltageController) voltageController.SetVoltage(testVoltage);
            
            Debug.Log($"📊 Test Voltage: {v}V");
            yield return new WaitForSeconds(0.5f);
        }
        
        if (statusDisplay) statusDisplay.text = "Auto Test Complete";
        Debug.Log("✅ Auto Test Complete");
        autoTest = false;
    }
    
    void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 300, 120), "GM Detector Quick Test");
        GUI.Label(new Rect(20, 40, 280, 20), $"Voltage: {testVoltage:F0}V");
        
        if (countRateManager)
        {
            float countRate = countRateManager.GetCurrentCountRate();
            GUI.Label(new Rect(20, 60, 280, 20), $"Count Rate: {countRate:F1} cps");
        }
        
        GUI.Label(new Rect(20, 80, 280, 20), "Controls: SPACE=AutoTest, ↑↓=Voltage");
        
        if (GUI.Button(new Rect(20, 100, 100, 20), "Reset"))
        {
            testVoltage = 0f;
            if (voltageController) voltageController.SetVoltage(0f);
        }
    }
}