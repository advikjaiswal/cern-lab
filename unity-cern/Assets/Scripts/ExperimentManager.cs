using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Central manager for the Geiger-Müller detector experiment.
/// Coordinates all systems and provides experiment control interface.
/// </summary>
public class ExperimentManager : MonoBehaviour
{
    [Header("Experiment Control")]
    [SerializeField] private Button startExperimentButton;
    [SerializeField] private Button stopExperimentButton;
    [SerializeField] private Button resetExperimentButton;
    [SerializeField] private Button pauseExperimentButton;
    [SerializeField] private Toggle autoScanToggle;
    
    [Header("Experiment Status Display")]
    [SerializeField] private TextMeshProUGUI experimentStatusText;
    [SerializeField] private TextMeshProUGUI timerDisplay;
    [SerializeField] private Image statusIndicator;
    [SerializeField] private Slider experimentProgressSlider;
    
    [Header("Auto-Scan Settings")]
    [SerializeField] private float autoScanStartVoltage = 0f;
    [SerializeField] private float autoScanEndVoltage = 1000f;
    [SerializeField] private float autoScanStepSize = 25f;
    [SerializeField] private float autoScanDwellTime = 5f;
    [SerializeField] private bool highlightPlateauDuringAutoScan = true;
    
    [Header("Experiment Phases")]
    [SerializeField] private float calibrationTime = 30f;
    [SerializeField] private float minimumDataCollectionTime = 60f;
    [SerializeField] private float plateauAnalysisTime = 120f;
    
    [Header("Data Collection")]
    [SerializeField] private int minimumCountsRequired = 100;
    [SerializeField] private float statisticalThreshold = 0.05f;
    [SerializeField] private bool enableAutomaticAnalysis = true;
    
    [Header("VR Interaction")]
    [SerializeField] private Transform vrPlayerRig;
    [SerializeField] private Transform[] teleportAreas;
    [SerializeField] private bool enableVRTeleportation = true;
    
    [Header("Safety and Warnings")]
    [SerializeField] private float maxSafeVoltage = 1200f;
    [SerializeField] private float warningVoltage = 1000f;
    [SerializeField] private Image warningIndicator;
    [SerializeField] private TextMeshProUGUI safetyMessageText;
    
    // Experiment state
    public enum ExperimentState
    {
        Idle,
        Calibrating,
        Running,
        AutoScanning,
        Paused,
        Analyzing,
        Complete,
        Error
    }
    
    private ExperimentState currentState = ExperimentState.Idle;
    private float experimentStartTime;
    private float experimentDuration;
    private bool isPaused = false;
    private float pauseStartTime;
    private float totalPauseTime;
    
    // Auto-scan variables
    private bool isAutoScanning = false;
    private float currentAutoScanVoltage;
    private float autoScanTimer;
    private int autoScanStep;
    private List<Vector2> autoScanResults;
    
    // Component references
    private VoltageController voltageController;
    private CountRateManager countRateManager;
    private ParticleSpawner particleSpawner;
    private GraphPlotter graphPlotter;
    private DetectorTube detectorTube;
    private AudioManager audioManager;
    
    // Data analysis
    private List<Vector2> experimentData;
    private float plateauStartVoltage = -1f;
    private float plateauEndVoltage = -1f;
    private float plateauCountRate = -1f;
    private bool plateauDetected = false;
    
    // Events
    public System.Action<ExperimentState> OnStateChanged;
    public System.Action<float> OnProgressUpdated;
    public System.Action OnExperimentCompleted;
    
    private void Awake()
    {
        FindRequiredComponents();
        InitializeExperimentData();
        SetupEventListeners();
    }
    
    private void Start()
    {
        InitializeUI();
        SetExperimentState(ExperimentState.Idle);
        UpdateDisplays();
    }
    
    private void Update()
    {
        UpdateExperimentTimer();
        UpdateAutoScan();
        CheckSafetyConditions();
        UpdateProgressIndicator();
    }
    
    /// <summary>
    /// Find and cache references to required components
    /// </summary>
    private void FindRequiredComponents()
    {
        voltageController = FindObjectOfType<VoltageController>();
        countRateManager = FindObjectOfType<CountRateManager>();
        particleSpawner = FindObjectOfType<ParticleSpawner>();
        graphPlotter = FindObjectOfType<GraphPlotter>();
        detectorTube = FindObjectOfType<DetectorTube>();
        audioManager = FindObjectOfType<AudioManager>();
        
        if (voltageController == null)
            Debug.LogError("VoltageController not found! Experiment will not function properly.");
        
        if (countRateManager == null)
            Debug.LogError("CountRateManager not found! Data collection will not work.");
    }
    
    /// <summary>
    /// Initialize experiment data structures
    /// </summary>
    private void InitializeExperimentData()
    {
        experimentData = new List<Vector2>();
        autoScanResults = new List<Vector2>();
        experimentStartTime = 0f;
        totalPauseTime = 0f;
    }
    
    /// <summary>
    /// Setup UI event listeners
    /// </summary>
    private void SetupEventListeners()
    {
        if (startExperimentButton != null)
            startExperimentButton.onClick.AddListener(StartExperiment);
        
        if (stopExperimentButton != null)
            stopExperimentButton.onClick.AddListener(StopExperiment);
        
        if (resetExperimentButton != null)
            resetExperimentButton.onClick.AddListener(ResetExperiment);
        
        if (pauseExperimentButton != null)
            pauseExperimentButton.onClick.AddListener(TogglePauseExperiment);
        
        if (autoScanToggle != null)
            autoScanToggle.onValueChanged.AddListener(ToggleAutoScan);
        
        // Listen to count rate manager events
        if (countRateManager != null)
        {
            countRateManager.OnCountChanged += OnCountChanged;
            countRateManager.OnRateChanged += OnRateChanged;
            countRateManager.OnPlateauEntered += OnPlateauDetected;
        }
        
        // Listen to voltage controller events
        if (voltageController != null)
        {
            voltageController.OnVoltageChanged += OnVoltageChanged;
        }
    }
    
    /// <summary>
    /// Initialize UI components
    /// </summary>
    private void InitializeUI()
    {
        UpdateButtonStates();
        
        if (experimentProgressSlider != null)
        {
            experimentProgressSlider.value = 0f;
            experimentProgressSlider.interactable = false;
        }
        
        if (autoScanToggle != null)
            autoScanToggle.isOn = false;
    }
    
    /// <summary>
    /// Start the experiment
    /// </summary>
    public void StartExperiment()
    {
        if (currentState != ExperimentState.Idle && currentState != ExperimentState.Complete)
        {
            Debug.LogWarning("Cannot start experiment - already running or in invalid state");
            return;
        }
        
        // Reset all systems
        ResetAllSystems();
        
        // Initialize experiment
        experimentStartTime = Time.time;
        totalPauseTime = 0f;
        plateauDetected = false;
        
        // Start count rate manager
        if (countRateManager != null)
            countRateManager.StartExperiment();
        
        // Play start sound
        if (audioManager != null)
            audioManager.PlayExperimentStart();
        
        // Start with calibration phase
        SetExperimentState(ExperimentState.Calibrating);
        
        // Auto-start auto-scan if enabled
        if (autoScanToggle != null && autoScanToggle.isOn)
        {
            StartCoroutine(BeginAutoScanAfterCalibration());
        }
        
        Debug.Log("Experiment started");
    }
    
    /// <summary>
    /// Stop the experiment
    /// </summary>
    public void StopExperiment()
    {
        if (currentState == ExperimentState.Idle)
            return;
        
        // Stop count rate manager
        if (countRateManager != null)
            countRateManager.StopExperiment();
        
        // Stop auto-scan if running
        StopAutoScan();
        
        // Play stop sound
        if (audioManager != null)
            audioManager.PlayExperimentStop();
        
        // Analyze data if enough collected
        if (experimentData.Count >= minimumCountsRequired)
        {
            StartCoroutine(AnalyzeExperimentData());
        }
        else
        {
            SetExperimentState(ExperimentState.Complete);
        }
        
        Debug.Log("Experiment stopped");
    }
    
    /// <summary>
    /// Reset the experiment to initial state
    /// </summary>
    public void ResetExperiment()
    {
        // Stop current experiment
        if (currentState != ExperimentState.Idle)
            StopExperiment();
        
        // Reset all systems
        ResetAllSystems();
        
        // Clear data
        experimentData.Clear();
        autoScanResults.Clear();
        plateauDetected = false;
        plateauStartVoltage = -1f;
        plateauEndVoltage = -1f;
        plateauCountRate = -1f;
        
        // Reset UI
        if (graphPlotter != null)
            graphPlotter.ClearGraph();
        
        SetExperimentState(ExperimentState.Idle);
        
        Debug.Log("Experiment reset");
    }
    
    /// <summary>
    /// Toggle pause state of the experiment
    /// </summary>
    public void TogglePauseExperiment()
    {
        if (currentState == ExperimentState.Running || currentState == ExperimentState.AutoScanning)
        {
            isPaused = !isPaused;
            
            if (isPaused)
            {
                pauseStartTime = Time.time;
                SetExperimentState(ExperimentState.Paused);
            }
            else
            {
                totalPauseTime += Time.time - pauseStartTime;
                SetExperimentState(isAutoScanning ? ExperimentState.AutoScanning : ExperimentState.Running);
            }
        }
    }
    
    /// <summary>
    /// Toggle auto-scan mode
    /// </summary>
    public void ToggleAutoScan(bool enabled)
    {
        if (enabled && (currentState == ExperimentState.Running || currentState == ExperimentState.Calibrating))
        {
            StartAutoScan();
        }
        else if (!enabled && currentState == ExperimentState.AutoScanning)
        {
            StopAutoScan();
            SetExperimentState(ExperimentState.Running);
        }
    }
    
    /// <summary>
    /// Start auto-scan sequence
    /// </summary>
    private void StartAutoScan()
    {
        if (currentState == ExperimentState.Paused) return;
        
        isAutoScanning = true;
        currentAutoScanVoltage = autoScanStartVoltage;
        autoScanTimer = 0f;
        autoScanStep = 0;
        autoScanResults.Clear();
        
        SetExperimentState(ExperimentState.AutoScanning);
        
        // Set initial voltage
        if (voltageController != null)
            voltageController.SetVoltage(currentAutoScanVoltage);
        
        Debug.Log($"Auto-scan started: {autoScanStartVoltage}V to {autoScanEndVoltage}V, step: {autoScanStepSize}V");
    }
    
    /// <summary>
    /// Stop auto-scan sequence
    /// </summary>
    private void StopAutoScan()
    {
        isAutoScanning = false;
        
        if (autoScanToggle != null)
            autoScanToggle.isOn = false;
    }
    
    /// <summary>
    /// Begin auto-scan after calibration period
    /// </summary>
    private IEnumerator BeginAutoScanAfterCalibration()
    {
        yield return new WaitUntil(() => currentState != ExperimentState.Calibrating);
        
        if (currentState == ExperimentState.Running)
        {
            StartAutoScan();
        }
    }
    
    /// <summary>
    /// Update auto-scan progression
    /// </summary>
    private void UpdateAutoScan()
    {
        if (!isAutoScanning || isPaused) return;
        
        autoScanTimer += Time.deltaTime;
        
        if (autoScanTimer >= autoScanDwellTime)
        {
            // Record current data point
            if (countRateManager != null)
            {
                float currentRate = countRateManager.GetCurrentCountRate();
                Vector2 dataPoint = new Vector2(currentAutoScanVoltage, currentRate);
                autoScanResults.Add(dataPoint);
                experimentData.Add(dataPoint);
                
                // Add to graph
                if (graphPlotter != null)
                    graphPlotter.AddDataPoint(currentAutoScanVoltage, currentRate);
            }
            
            // Move to next voltage step
            currentAutoScanVoltage += autoScanStepSize;
            autoScanStep++;
            autoScanTimer = 0f;
            
            if (currentAutoScanVoltage > autoScanEndVoltage)
            {
                // Auto-scan complete
                StopAutoScan();
                SetExperimentState(ExperimentState.Running);
                
                if (audioManager != null)
                    audioManager.PlayDataExport();
                
                Debug.Log("Auto-scan completed");
            }
            else
            {
                // Set next voltage
                if (voltageController != null)
                    voltageController.SetVoltage(currentAutoScanVoltage);
            }
        }
    }
    
    /// <summary>
    /// Set experiment state and trigger events
    /// </summary>
    private void SetExperimentState(ExperimentState newState)
    {
        if (currentState == newState) return;
        
        ExperimentState previousState = currentState;
        currentState = newState;
        
        OnStateChanged?.Invoke(currentState);
        UpdateButtonStates();
        UpdateStatusDisplay();
        
        // Handle state-specific logic
        switch (currentState)
        {
            case ExperimentState.Calibrating:
                StartCoroutine(CalibrationPhase());
                break;
            
            case ExperimentState.Running:
                // Enable all controls
                EnableExperimentControls(true);
                break;
            
            case ExperimentState.Complete:
                OnExperimentCompleted?.Invoke();
                EnableExperimentControls(false);
                break;
            
            case ExperimentState.Error:
                Debug.LogError("Experiment entered error state");
                EnableExperimentControls(false);
                break;
        }
    }
    
    /// <summary>
    /// Calibration phase coroutine
    /// </summary>
    private IEnumerator CalibrationPhase()
    {
        Debug.Log("Starting calibration phase");
        
        // Set low voltage for baseline
        if (voltageController != null)
            voltageController.SetVoltage(50f);
        
        yield return new WaitForSeconds(calibrationTime);
        
        if (currentState == ExperimentState.Calibrating)
        {
            SetExperimentState(ExperimentState.Running);
            Debug.Log("Calibration complete");
        }
    }
    
    /// <summary>
    /// Analyze experiment data for plateau detection
    /// </summary>
    private IEnumerator AnalyzeExperimentData()
    {
        SetExperimentState(ExperimentState.Analyzing);
        
        yield return new WaitForSeconds(1f); // Brief delay for UI feedback
        
        if (enableAutomaticAnalysis && experimentData.Count > 10)
        {
            PerformPlateauAnalysis();
        }
        
        SetExperimentState(ExperimentState.Complete);
    }
    
    /// <summary>
    /// Perform automatic plateau detection analysis
    /// </summary>
    private void PerformPlateauAnalysis()
    {
        if (experimentData.Count < 10) return;
        
        // Sort data by voltage
        experimentData.Sort((a, b) => a.x.CompareTo(b.x));
        
        // Simple plateau detection algorithm
        float bestPlateauStart = -1f;
        float bestPlateauEnd = -1f;
        float bestPlateauRate = -1f;
        float maxPlateauLength = 0f;
        
        for (int i = 0; i < experimentData.Count - 5; i++)
        {
            for (int j = i + 5; j < experimentData.Count; j++)
            {
                // Check if this voltage range shows stable count rate
                List<float> rates = new List<float>();
                for (int k = i; k <= j; k++)
                {
                    rates.Add(experimentData[k].y);
                }
                
                // Calculate coefficient of variation
                float mean = 0f;
                foreach (float rate in rates)
                    mean += rate;
                mean /= rates.Count;
                
                float variance = 0f;
                foreach (float rate in rates)
                    variance += (rate - mean) * (rate - mean);
                variance /= rates.Count;
                
                float cv = Mathf.Sqrt(variance) / mean;
                
                // Check if this qualifies as a plateau
                if (cv < 0.1f && (experimentData[j].x - experimentData[i].x) > maxPlateauLength)
                {
                    maxPlateauLength = experimentData[j].x - experimentData[i].x;
                    bestPlateauStart = experimentData[i].x;
                    bestPlateauEnd = experimentData[j].x;
                    bestPlateauRate = mean;
                }
            }
        }
        
        // Store results
        if (maxPlateauLength > 50f) // Minimum 50V plateau
        {
            plateauDetected = true;
            plateauStartVoltage = bestPlateauStart;
            plateauEndVoltage = bestPlateauEnd;
            plateauCountRate = bestPlateauRate;
            
            Debug.Log($"Plateau detected: {plateauStartVoltage:F0}V - {plateauEndVoltage:F0}V, Rate: {plateauCountRate:F1} c/s");
        }
    }
    
    /// <summary>
    /// Reset all experiment systems
    /// </summary>
    private void ResetAllSystems()
    {
        if (voltageController != null)
            voltageController.ResetVoltage();
        
        if (countRateManager != null)
            countRateManager.ResetCounters();
        
        if (particleSpawner != null)
            particleSpawner.ResetEffects();
        
        if (detectorTube != null)
            detectorTube.ResetTube();
    }
    
    /// <summary>
    /// Update experiment timer display
    /// </summary>
    private void UpdateExperimentTimer()
    {
        if (currentState == ExperimentState.Idle || currentState == ExperimentState.Complete)
        {
            experimentDuration = 0f;
        }
        else
        {
            float currentTime = isPaused ? pauseStartTime : Time.time;
            experimentDuration = currentTime - experimentStartTime - totalPauseTime;
        }
        
        UpdateTimerDisplay();
    }
    
    /// <summary>
    /// Update timer display UI
    /// </summary>
    private void UpdateTimerDisplay()
    {
        if (timerDisplay != null)
        {
            int minutes = Mathf.FloorToInt(experimentDuration / 60f);
            int seconds = Mathf.FloorToInt(experimentDuration % 60f);
            timerDisplay.text = $"{minutes:D2}:{seconds:D2}";
        }
    }
    
    /// <summary>
    /// Update button states based on current experiment state
    /// </summary>
    private void UpdateButtonStates()
    {
        bool canStart = currentState == ExperimentState.Idle || currentState == ExperimentState.Complete;
        bool canStop = currentState != ExperimentState.Idle && currentState != ExperimentState.Complete;
        bool canPause = currentState == ExperimentState.Running || currentState == ExperimentState.AutoScanning;
        bool canReset = true;
        
        if (startExperimentButton != null)
            startExperimentButton.interactable = canStart;
        
        if (stopExperimentButton != null)
            stopExperimentButton.interactable = canStop;
        
        if (pauseExperimentButton != null)
        {
            pauseExperimentButton.interactable = canPause;
            
            TextMeshProUGUI pauseButtonText = pauseExperimentButton.GetComponentInChildren<TextMeshProUGUI>();
            if (pauseButtonText != null)
                pauseButtonText.text = isPaused ? "Resume" : "Pause";
        }
        
        if (resetExperimentButton != null)
            resetExperimentButton.interactable = canReset;
        
        if (autoScanToggle != null)
            autoScanToggle.interactable = currentState == ExperimentState.Running || currentState == ExperimentState.Idle;
    }
    
    /// <summary>
    /// Update status display
    /// </summary>
    private void UpdateStatusDisplay()
    {
        if (experimentStatusText != null)
        {
            string statusText = GetStatusDisplayText();
            experimentStatusText.text = statusText;
        }
        
        if (statusIndicator != null)
        {
            statusIndicator.color = GetStatusIndicatorColor();
        }
    }
    
    /// <summary>
    /// Get status display text for current state
    /// </summary>
    private string GetStatusDisplayText()
    {
        switch (currentState)
        {
            case ExperimentState.Idle:
                return "Ready to Start";
            case ExperimentState.Calibrating:
                return "Calibrating...";
            case ExperimentState.Running:
                return "Experiment Running";
            case ExperimentState.AutoScanning:
                return $"Auto-Scanning ({currentAutoScanVoltage:F0}V)";
            case ExperimentState.Paused:
                return "Experiment Paused";
            case ExperimentState.Analyzing:
                return "Analyzing Data...";
            case ExperimentState.Complete:
                return plateauDetected ? 
                    $"Complete - Plateau: {plateauStartVoltage:F0}-{plateauEndVoltage:F0}V" : 
                    "Experiment Complete";
            case ExperimentState.Error:
                return "Error - Check Settings";
            default:
                return "Unknown State";
        }
    }
    
    /// <summary>
    /// Get status indicator color for current state
    /// </summary>
    private Color GetStatusIndicatorColor()
    {
        switch (currentState)
        {
            case ExperimentState.Idle:
                return Color.gray;
            case ExperimentState.Calibrating:
                return Color.yellow;
            case ExperimentState.Running:
                return Color.green;
            case ExperimentState.AutoScanning:
                return Color.cyan;
            case ExperimentState.Paused:
                return Color.orange;
            case ExperimentState.Analyzing:
                return Color.blue;
            case ExperimentState.Complete:
                return plateauDetected ? Color.green : Color.blue;
            case ExperimentState.Error:
                return Color.red;
            default:
                return Color.white;
        }
    }
    
    /// <summary>
    /// Update progress indicator
    /// </summary>
    private void UpdateProgressIndicator()
    {
        if (experimentProgressSlider == null) return;
        
        float progress = 0f;
        
        switch (currentState)
        {
            case ExperimentState.Calibrating:
                progress = (Time.time - experimentStartTime) / calibrationTime;
                break;
            
            case ExperimentState.AutoScanning:
                float totalSteps = (autoScanEndVoltage - autoScanStartVoltage) / autoScanStepSize;
                progress = autoScanStep / totalSteps;
                break;
            
            case ExperimentState.Running:
                if (experimentDuration > minimumDataCollectionTime)
                    progress = Mathf.Clamp01(experimentDuration / plateauAnalysisTime);
                else
                    progress = experimentDuration / minimumDataCollectionTime;
                break;
            
            case ExperimentState.Complete:
                progress = 1f;
                break;
        }
        
        experimentProgressSlider.value = Mathf.Clamp01(progress);
        OnProgressUpdated?.Invoke(progress);
    }
    
    /// <summary>
    /// Check safety conditions and update warnings
    /// </summary>
    private void CheckSafetyConditions()
    {
        if (voltageController == null) return;
        
        float currentVoltage = voltageController.GetCurrentVoltage();
        bool showWarning = currentVoltage >= warningVoltage;
        bool isSafe = currentVoltage <= maxSafeVoltage;
        
        if (warningIndicator != null)
        {
            warningIndicator.gameObject.SetActive(showWarning);
            warningIndicator.color = isSafe ? Color.yellow : Color.red;
        }
        
        if (safetyMessageText != null)
        {
            if (!isSafe)
            {
                safetyMessageText.text = "DANGER: Voltage above safe limit!";
                safetyMessageText.color = Color.red;
            }
            else if (showWarning)
            {
                safetyMessageText.text = "Warning: High voltage applied";
                safetyMessageText.color = Color.yellow;
            }
            else
            {
                safetyMessageText.text = "";
            }
        }
        
        // Auto-stop experiment if voltage is too high
        if (!isSafe && currentState != ExperimentState.Idle)
        {
            Debug.LogError("Emergency stop: Voltage exceeded safe limit");
            SetExperimentState(ExperimentState.Error);
            
            if (audioManager != null)
                audioManager.PlayWarning();
        }
    }
    
    /// <summary>
    /// Enable or disable experiment controls
    /// </summary>
    private void EnableExperimentControls(bool enabled)
    {
        if (voltageController != null)
            voltageController.SetControlEnabled(enabled);
    }
    
    /// <summary>
    /// Handle count changed event from count rate manager
    /// </summary>
    private void OnCountChanged(int newCount)
    {
        // Update any count-dependent displays here
    }
    
    /// <summary>
    /// Handle rate changed event from count rate manager
    /// </summary>
    private void OnRateChanged(float newRate)
    {
        // Record data point if not auto-scanning
        if (!isAutoScanning && currentState == ExperimentState.Running)
        {
            float currentVoltage = voltageController.GetCurrentVoltage();
            Vector2 dataPoint = new Vector2(currentVoltage, newRate);
            experimentData.Add(dataPoint);
            
            if (graphPlotter != null)
                graphPlotter.AddDataPoint(currentVoltage, newRate);
        }
    }
    
    /// <summary>
    /// Handle voltage changed event from voltage controller
    /// </summary>
    private void OnVoltageChanged(float newVoltage)
    {
        // Log significant voltage changes during experiment
        if (currentState == ExperimentState.Running)
        {
            Debug.Log($"Voltage changed to {newVoltage:F0}V during experiment");
        }
    }
    
    /// <summary>
    /// Handle plateau detection event
    /// </summary>
    private void OnPlateauDetected()
    {
        if (highlightPlateauDuringAutoScan && isAutoScanning)
        {
            Debug.Log($"Plateau region detected at {currentAutoScanVoltage:F0}V");
        }
    }
    
    /// <summary>
    /// Get current experiment state
    /// </summary>
    public ExperimentState GetCurrentState()
    {
        return currentState;
    }
    
    /// <summary>
    /// Get experiment duration
    /// </summary>
    public float GetExperimentDuration()
    {
        return experimentDuration;
    }
    
    /// <summary>
    /// Get collected experiment data
    /// </summary>
    public List<Vector2> GetExperimentData()
    {
        return new List<Vector2>(experimentData);
    }
    
    /// <summary>
    /// Check if plateau was detected
    /// </summary>
    public bool WasPlateauDetected()
    {
        return plateauDetected;
    }
    
    /// <summary>
    /// Get plateau parameters
    /// </summary>
    public (float start, float end, float rate) GetPlateauParameters()
    {
        return (plateauStartVoltage, plateauEndVoltage, plateauCountRate);
    }
    
    private void OnDestroy()
    {
        // Clean up event listeners
        if (countRateManager != null)
        {
            countRateManager.OnCountChanged -= OnCountChanged;
            countRateManager.OnRateChanged -= OnRateChanged;
            countRateManager.OnPlateauEntered -= OnPlateauDetected;
        }
        
        if (voltageController != null)
        {
            voltageController.OnVoltageChanged -= OnVoltageChanged;
        }
    }
}