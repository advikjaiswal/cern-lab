using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages count rate calculations and statistics for the Geiger-Müller detector.
/// Implements realistic count rate model: countRate = baseRate * (1 - exp(-voltage/150)) with jitter
/// </summary>
public class CountRateManager : MonoBehaviour
{
    [Header("Count Rate Model Parameters")]
    [SerializeField] private float baseCountRate = 10f;      // Base count rate at high voltage (counts/second)
    [SerializeField] private float voltageConstant = 150f;   // Voltage constant for exponential model
    [SerializeField] private float backgroundRate = 0.5f;    // Background radiation rate
    [SerializeField] private float deadTime = 0.0001f;       // Dead time in seconds (100μs typical for GM)
    
    [Header("Statistical Parameters")]
    [SerializeField] private float jitterAmplitude = 0.15f;  // Random fluctuation amplitude (15%)
    [SerializeField] private float averagingWindow = 5f;     // Time window for rate averaging (seconds)
    [SerializeField] private int minCountsForStats = 10;     // Minimum counts for statistical display
    
    [Header("UI Display")]
    [SerializeField] private TextMeshProUGUI currentRateDisplay;
    [SerializeField] private TextMeshProUGUI totalCountsDisplay;
    [SerializeField] private TextMeshProUGUI averageRateDisplay;
    [SerializeField] private TextMeshProUGUI statisticsDisplay;
    [SerializeField] private Image rateIndicator;
    [SerializeField] private Gradient rateColorGradient;
    
    [Header("Digital Counter Display")]
    [SerializeField] private TextMeshProUGUI digitalCounter;
    [SerializeField] private Image counterBackground;
    [SerializeField] private Color normalCounterColor = Color.green;
    [SerializeField] private Color plateauCounterColor = Color.cyan;
    
    [Header("Audio Feedback")]
    [SerializeField] private AudioSource clickAudioSource;
    [SerializeField] private AudioClip[] clickSounds;
    [SerializeField] private float maxClickRate = 20f;       // Maximum click rate for audio (to prevent spam)
    [SerializeField] private bool enableAudioClicks = true;
    
    // Private variables for count management
    private float currentVoltage = 0f;
    private float theoreticalCountRate = 0f;
    private float actualCountRate = 0f;
    private int totalCounts = 0;
    private float experimentStartTime;
    private bool experimentRunning = false;
    
    // Statistical tracking
    private Queue<float> recentDetectionTimes;
    private Queue<float> recentCountRates;
    private float lastDetectionTime;
    private float lastRateUpdateTime;
    
    // Plateau detection
    private bool inPlateauRegion = false;
    private float plateauStartVoltage = 600f;
    private float plateauEndVoltage = 900f;
    
    // Audio rate limiting
    private float lastAudioTime;
    private float audioRateLimit;
    
    // Events
    public System.Action<int> OnCountChanged;
    public System.Action<float> OnRateChanged;
    public System.Action OnPlateauEntered;
    public System.Action OnPlateauExited;
    
    private void Awake()
    {
        InitializeDataStructures();
        InitializeAudioSettings();
    }
    
    private void Start()
    {
        ResetCounters();
        UpdateDisplays();
    }
    
    private void Update()
    {
        if (experimentRunning)
        {
            UpdateCountRateCalculations();
            UpdateDisplays();
            CheckPlateauRegion();
        }
    }
    
    /// <summary>
    /// Initialize data structures for statistical tracking
    /// </summary>
    private void InitializeDataStructures()
    {
        recentDetectionTimes = new Queue<float>();
        recentCountRates = new Queue<float>();
        experimentStartTime = Time.time;
        lastRateUpdateTime = Time.time;
        audioRateLimit = 1f / maxClickRate;
    }
    
    /// <summary>
    /// Initialize audio settings and components
    /// </summary>
    private void InitializeAudioSettings()
    {
        if (clickAudioSource == null)
            clickAudioSource = GetComponent<AudioSource>();
        
        if (clickAudioSource != null && clickSounds.Length > 0)
        {
            clickAudioSource.clip = clickSounds[0];
            clickAudioSource.volume = 0.3f;
        }
    }
    
    /// <summary>
    /// Set the applied voltage and update theoretical count rate
    /// </summary>
    /// <param name="voltage">Applied voltage in volts</param>
    public void SetVoltage(float voltage)
    {
        currentVoltage = voltage;
        CalculateTheoreticalCountRate();
        UpdatePlateauStatus();
    }
    
    /// <summary>
    /// Calculate theoretical count rate based on voltage using GM tube model
    /// </summary>
    private void CalculateTheoreticalCountRate()
    {
        if (currentVoltage < 50f) // Below threshold voltage
        {
            theoreticalCountRate = backgroundRate;
        }
        else
        {
            // GM tube characteristic: rate = baseRate * (1 - exp(-V/Vc)) + background
            float exponentialTerm = 1f - Mathf.Exp(-currentVoltage / voltageConstant);
            theoreticalCountRate = (baseCountRate * exponentialTerm) + backgroundRate;
            
            // Apply dead time correction for high count rates
            theoreticalCountRate = ApplyDeadTimeCorrection(theoreticalCountRate);
        }
    }
    
    /// <summary>
    /// Apply dead time correction to count rate
    /// </summary>
    private float ApplyDeadTimeCorrection(float observedRate)
    {
        // True rate = observed rate / (1 - observed rate * dead time)
        float denominator = 1f - (observedRate * deadTime);
        return denominator > 0f ? observedRate / denominator : observedRate;
    }
    
    /// <summary>
    /// Register a detection event from the particle spawner
    /// </summary>
    /// <param name="detectionVoltage">Voltage at which detection occurred</param>
    public void RegisterDetection(float detectionVoltage)
    {
        if (!experimentRunning) return;
        
        float currentTime = Time.time;
        totalCounts++;
        lastDetectionTime = currentTime;
        
        // Add to recent detections for rate calculation
        recentDetectionTimes.Enqueue(currentTime);
        
        // Clean old detections outside the averaging window
        while (recentDetectionTimes.Count > 0 && 
               currentTime - recentDetectionTimes.Peek() > averagingWindow)
        {
            recentDetectionTimes.Dequeue();
        }
        
        // Play audio click if enabled and not rate-limited
        PlayDetectionAudio(currentTime);
        
        // Trigger events
        OnCountChanged?.Invoke(totalCounts);
        
        // Update statistics
        UpdateStatistics();
    }
    
    /// <summary>
    /// Play detection audio with rate limiting
    /// </summary>
    private void PlayDetectionAudio(float currentTime)
    {
        if (!enableAudioClicks || clickAudioSource == null) return;
        
        if (currentTime - lastAudioTime >= audioRateLimit)
        {
            // Vary click sound based on voltage/energy
            AudioClip clickSound = GetClickSoundForVoltage();
            if (clickSound != null)
            {
                clickAudioSource.PlayOneShot(clickSound);
            }
            lastAudioTime = currentTime;
        }
    }
    
    /// <summary>
    /// Get appropriate click sound based on current voltage
    /// </summary>
    private AudioClip GetClickSoundForVoltage()
    {
        if (clickSounds == null || clickSounds.Length == 0) return null;
        
        // Use different sounds based on voltage level
        float normalizedVoltage = Mathf.Clamp01(currentVoltage / 1000f);
        int soundIndex = Mathf.FloorToInt(normalizedVoltage * clickSounds.Length);
        soundIndex = Mathf.Clamp(soundIndex, 0, clickSounds.Length - 1);
        
        return clickSounds[soundIndex];
    }
    
    /// <summary>
    /// Update count rate calculations with statistical fluctuations
    /// </summary>
    private void UpdateCountRateCalculations()
    {
        float currentTime = Time.time;
        
        // Calculate instantaneous rate from recent detections
        if (recentDetectionTimes.Count > 1)
        {
            float timeSpan = currentTime - recentDetectionTimes.Peek();
            if (timeSpan > 0f)
            {
                float measuredRate = recentDetectionTimes.Count / timeSpan;
                actualCountRate = measuredRate;
            }
        }
        else
        {
            // Use theoretical rate with fluctuations when no recent detections
            float jitter = 1f + (Random.Range(-jitterAmplitude, jitterAmplitude));
            actualCountRate = theoreticalCountRate * jitter;
        }
        
        // Add to rate history for trending
        if (currentTime - lastRateUpdateTime >= 1f) // Update every second
        {
            recentCountRates.Enqueue(actualCountRate);
            
            // Keep only recent rate data
            while (recentCountRates.Count > 60) // Last 60 seconds
            {
                recentCountRates.Dequeue();
            }
            
            lastRateUpdateTime = currentTime;
            OnRateChanged?.Invoke(actualCountRate);
        }
    }
    
    /// <summary>
    /// Update statistical calculations
    /// </summary>
    private void UpdateStatistics()
    {
        if (totalCounts < minCountsForStats) return;
        
        float experimentDuration = Time.time - experimentStartTime;
        float averageRate = totalCounts / experimentDuration;
        
        // Calculate standard deviation of rate
        if (recentCountRates.Count > 1)
        {
            float meanRate = recentCountRates.Average();
            float variance = recentCountRates.Select(rate => (rate - meanRate) * (rate - meanRate)).Average();
            float standardDeviation = Mathf.Sqrt(variance);
            
            // Update statistics display
            UpdateStatisticsDisplay(averageRate, standardDeviation, experimentDuration);
        }
    }
    
    /// <summary>
    /// Update statistics display UI
    /// </summary>
    private void UpdateStatisticsDisplay(float avgRate, float stdDev, float duration)
    {
        if (statisticsDisplay != null)
        {
            string statsText = $"Avg: {avgRate:F1} c/s\n";
            statsText += $"σ: {stdDev:F1} c/s\n";
            statsText += $"Time: {duration:F0} s\n";
            statsText += $"√N: {Mathf.Sqrt(totalCounts):F1}";
            
            statisticsDisplay.text = statsText;
        }
    }
    
    /// <summary>
    /// Check and handle plateau region entry/exit
    /// </summary>
    private void CheckPlateauRegion()
    {
        bool shouldBeInPlateau = currentVoltage >= plateauStartVoltage && currentVoltage <= plateauEndVoltage;
        
        if (shouldBeInPlateau && !inPlateauRegion)
        {
            inPlateauRegion = true;
            OnPlateauEntered?.Invoke();
        }
        else if (!shouldBeInPlateau && inPlateauRegion)
        {
            inPlateauRegion = false;
            OnPlateauExited?.Invoke();
        }
    }
    
    /// <summary>
    /// Update plateau status and related visual indicators
    /// </summary>
    private void UpdatePlateauStatus()
    {
        if (counterBackground != null)
        {
            counterBackground.color = inPlateauRegion ? plateauCounterColor : normalCounterColor;
        }
    }
    
    /// <summary>
    /// Update all UI displays
    /// </summary>
    private void UpdateDisplays()
    {
        UpdateCurrentRateDisplay();
        UpdateTotalCountsDisplay();
        UpdateAverageRateDisplay();
        UpdateDigitalCounter();
        UpdateRateIndicator();
    }
    
    /// <summary>
    /// Update current rate display
    /// </summary>
    private void UpdateCurrentRateDisplay()
    {
        if (currentRateDisplay != null)
        {
            string rateText = actualCountRate > 100f ? 
                $"{actualCountRate:F0} counts/s" : 
                $"{actualCountRate:F1} counts/s";
            
            currentRateDisplay.text = rateText;
            
            // Color coding based on rate
            if (inPlateauRegion)
                currentRateDisplay.color = Color.cyan;
            else if (actualCountRate > theoreticalCountRate * 0.8f)
                currentRateDisplay.color = Color.green;
            else
                currentRateDisplay.color = Color.yellow;
        }
    }
    
    /// <summary>
    /// Update total counts display
    /// </summary>
    private void UpdateTotalCountsDisplay()
    {
        if (totalCountsDisplay != null)
        {
            totalCountsDisplay.text = $"Total: {totalCounts:N0}";
        }
    }
    
    /// <summary>
    /// Update average rate display
    /// </summary>
    private void UpdateAverageRateDisplay()
    {
        if (averageRateDisplay != null && experimentRunning)
        {
            float experimentDuration = Time.time - experimentStartTime;
            float avgRate = experimentDuration > 0f ? totalCounts / experimentDuration : 0f;
            
            averageRateDisplay.text = $"Avg: {avgRate:F1} c/s";
        }
    }
    
    /// <summary>
    /// Update digital counter display with retro styling
    /// </summary>
    private void UpdateDigitalCounter()
    {
        if (digitalCounter != null)
        {
            digitalCounter.text = totalCounts.ToString("D8"); // 8-digit display with leading zeros
            
            // Plateau region indication
            if (inPlateauRegion)
            {
                digitalCounter.color = plateauCounterColor;
            }
            else
            {
                digitalCounter.color = normalCounterColor;
            }
        }
    }
    
    /// <summary>
    /// Update rate indicator bar/gauge
    /// </summary>
    private void UpdateRateIndicator()
    {
        if (rateIndicator != null && rateColorGradient != null)
        {
            float normalizedRate = Mathf.Clamp01(actualCountRate / (baseCountRate * 1.5f));
            rateIndicator.fillAmount = normalizedRate;
            rateIndicator.color = rateColorGradient.Evaluate(normalizedRate);
        }
    }
    
    /// <summary>
    /// Start the experiment and begin counting
    /// </summary>
    public void StartExperiment()
    {
        experimentRunning = true;
        experimentStartTime = Time.time;
        ResetCounters();
    }
    
    /// <summary>
    /// Stop the experiment
    /// </summary>
    public void StopExperiment()
    {
        experimentRunning = false;
    }
    
    /// <summary>
    /// Reset all counters and statistics
    /// </summary>
    public void ResetCounters()
    {
        totalCounts = 0;
        actualCountRate = 0f;
        theoreticalCountRate = 0f;
        
        recentDetectionTimes.Clear();
        recentCountRates.Clear();
        
        experimentStartTime = Time.time;
        lastDetectionTime = 0f;
        lastRateUpdateTime = Time.time;
        
        UpdateDisplays();
    }
    
    /// <summary>
    /// Enable or disable audio clicks
    /// </summary>
    public void SetAudioClicksEnabled(bool enabled)
    {
        enableAudioClicks = enabled;
    }
    
    /// <summary>
    /// Set maximum click rate for audio feedback
    /// </summary>
    public void SetMaxClickRate(float maxRate)
    {
        maxClickRate = Mathf.Max(1f, maxRate);
        audioRateLimit = 1f / maxClickRate;
    }
    
    /// <summary>
    /// Get current count rate
    /// </summary>
    public float GetCurrentCountRate()
    {
        return actualCountRate;
    }
    
    /// <summary>
    /// Get theoretical count rate
    /// </summary>
    public float GetTheoreticalCountRate()
    {
        return theoreticalCountRate;
    }
    
    /// <summary>
    /// Get total counts
    /// </summary>
    public int GetTotalCounts()
    {
        return totalCounts;
    }
    
    /// <summary>
    /// Get experiment duration
    /// </summary>
    public float GetExperimentDuration()
    {
        return experimentRunning ? Time.time - experimentStartTime : 0f;
    }
    
    /// <summary>
    /// Check if currently in plateau region
    /// </summary>
    public bool IsInPlateauRegion()
    {
        return inPlateauRegion;
    }
    
    /// <summary>
    /// Get statistical uncertainty (Poisson statistics)
    /// </summary>
    public float GetStatisticalUncertainty()
    {
        return totalCounts > 0 ? Mathf.Sqrt(totalCounts) : 0f;
    }
    
    /// <summary>
    /// Get count rate history for plotting
    /// </summary>
    public float[] GetRateHistory()
    {
        return recentCountRates.ToArray();
    }
}