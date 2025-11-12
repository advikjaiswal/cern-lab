using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages all audio feedback for the Geiger-Müller detector experiment.
/// Handles detection clicks, UI sounds, and ambient laboratory audio.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    [Header("Detection Sounds")]
    [SerializeField] private AudioClip[] detectionClicks;
    [SerializeField] private AudioClip[] plateauClicks;
    [SerializeField] private AudioClip continuousDischargeSound;
    [SerializeField] private float clickVolumeRange = 0.3f;
    [SerializeField] private float clickPitchVariation = 0.2f;
    
    [Header("UI Interaction Sounds")]
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField] private AudioClip knobTurnSound;
    [SerializeField] private AudioClip sliderMoveSound;
    [SerializeField] private AudioClip plateauReachedSound;
    [SerializeField] private AudioClip experimentStartSound;
    [SerializeField] private AudioClip experimentStopSound;
    
    [Header("System Sounds")]
    [SerializeField] private AudioClip powerOnSound;
    [SerializeField] private AudioClip powerOffSound;
    [SerializeField] private AudioClip warningSound;
    [SerializeField] private AudioClip dataExportSound;
    
    [Header("Ambient Audio")]
    [SerializeField] private AudioClip labAmbientSound;
    [SerializeField] private AudioClip electricalHumSound;
    [SerializeField] private float ambientVolume = 0.1f;
    [SerializeField] private bool enableAmbientAudio = true;
    
    [Header("Audio Sources")]
    [SerializeField] private AudioSource mainAudioSource;
    [SerializeField] private AudioSource ambientAudioSource;
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioSource continuousAudioSource;
    
    [Header("Volume Control")]
    [SerializeField] private float masterVolume = 1f;
    [SerializeField] private float detectionVolume = 1f;
    [SerializeField] private float uiVolume = 0.8f;
    [SerializeField] private float systemVolume = 0.9f;
    
    [Header("Click Rate Management")]
    [SerializeField] private float maxClickRate = 30f;
    [SerializeField] private bool enableRateBasedVolume = true;
    [SerializeField] private AnimationCurve volumeVsRateCurve = AnimationCurve.Linear(0f, 1f, 30f, 0.3f);
    
    [Header("3D Audio Settings")]
    [SerializeField] private bool use3DAudio = true;
    [SerializeField] private float maxHearingDistance = 10f;
    [SerializeField] private AnimationCurve distanceAttenuation = AnimationCurve.Linear(0f, 1f, 10f, 0f);
    
    // Private variables
    private Queue<float> recentClickTimes;
    private float lastClickTime;
    private bool continuousDischargeActive = false;
    private CountRateManager countRateManager;
    private VoltageController voltageController;
    
    // Audio pools for performance
    private Queue<AudioSource> audioSourcePool;
    private List<AudioSource> activeAudioSources;
    
    // Voltage-based audio parameters
    private float currentVoltage = 0f;
    private bool inPlateauRegion = false;
    
    private void Awake()
    {
        InitializeAudioSources();
        InitializeAudioPool();
        FindRequiredComponents();
        SetupRecentClickTracking();
    }
    
    private void Start()
    {
        SetupAmbientAudio();
        ApplyVolumeSettings();
        SetupEventListeners();
    }
    
    private void Update()
    {
        UpdateClickRateTracking();
        UpdateContinuousAudio();
        UpdateVoltageBasedAudio();
    }
    
    /// <summary>
    /// Initialize audio source components
    /// </summary>
    private void InitializeAudioSources()
    {
        // Main audio source for detection clicks
        if (mainAudioSource == null)
            mainAudioSource = GetComponent<AudioSource>();
        
        // Create additional audio sources if not assigned
        if (ambientAudioSource == null)
        {
            GameObject ambientGO = new GameObject("AmbientAudioSource");
            ambientGO.transform.SetParent(transform);
            ambientAudioSource = ambientGO.AddComponent<AudioSource>();
        }
        
        if (uiAudioSource == null)
        {
            GameObject uiGO = new GameObject("UIAudioSource");
            uiGO.transform.SetParent(transform);
            uiAudioSource = uiGO.AddComponent<AudioSource>();
        }
        
        if (continuousAudioSource == null)
        {
            GameObject contGO = new GameObject("ContinuousAudioSource");
            contGO.transform.SetParent(transform);
            continuousAudioSource = contGO.AddComponent<AudioSource>();
        }
        
        // Configure audio sources
        ConfigureAudioSource(mainAudioSource, false);
        ConfigureAudioSource(uiAudioSource, false);
        ConfigureAudioSource(continuousAudioSource, true);
        
        if (enableAmbientAudio)
        {
            ConfigureAudioSource(ambientAudioSource, true);
        }
    }
    
    /// <summary>
    /// Configure individual audio source settings
    /// </summary>
    private void ConfigureAudioSource(AudioSource audioSource, bool isLooping)
    {
        if (audioSource == null) return;
        
        audioSource.loop = isLooping;
        audioSource.playOnAwake = false;
        
        if (use3DAudio)
        {
            audioSource.spatialBlend = 1f; // Full 3D
            audioSource.maxDistance = maxHearingDistance;
            audioSource.rolloffMode = AudioRolloffMode.Custom;
            audioSource.SetCustomCurve(AudioSourceCurveType.CustomRolloff, distanceAttenuation);
        }
        else
        {
            audioSource.spatialBlend = 0f; // 2D audio
        }
    }
    
    /// <summary>
    /// Initialize audio source pool for performance
    /// </summary>
    private void InitializeAudioPool()
    {
        audioSourcePool = new Queue<AudioSource>();
        activeAudioSources = new List<AudioSource>();
        
        // Create pool of audio sources for simultaneous clicks
        for (int i = 0; i < 10; i++)
        {
            GameObject poolGO = new GameObject($"PooledAudioSource_{i}");
            poolGO.transform.SetParent(transform);
            AudioSource pooledSource = poolGO.AddComponent<AudioSource>();
            ConfigureAudioSource(pooledSource, false);
            pooledSource.gameObject.SetActive(false);
            audioSourcePool.Enqueue(pooledSource);
        }
    }
    
    /// <summary>
    /// Find required component references
    /// </summary>
    private void FindRequiredComponents()
    {
        countRateManager = FindObjectOfType<CountRateManager>();
        voltageController = FindObjectOfType<VoltageController>();
    }
    
    /// <summary>
    /// Setup tracking for recent click times
    /// </summary>
    private void SetupRecentClickTracking()
    {
        recentClickTimes = new Queue<float>();
    }
    
    /// <summary>
    /// Setup ambient audio playback
    /// </summary>
    private void SetupAmbientAudio()
    {
        if (!enableAmbientAudio || ambientAudioSource == null) return;
        
        if (labAmbientSound != null)
        {
            ambientAudioSource.clip = labAmbientSound;
            ambientAudioSource.volume = ambientVolume * masterVolume;
            ambientAudioSource.Play();
        }
    }
    
    /// <summary>
    /// Apply volume settings to all audio sources
    /// </summary>
    private void ApplyVolumeSettings()
    {
        if (mainAudioSource != null)
            mainAudioSource.volume = detectionVolume * masterVolume;
        
        if (uiAudioSource != null)
            uiAudioSource.volume = uiVolume * masterVolume;
        
        if (continuousAudioSource != null)
            continuousAudioSource.volume = systemVolume * masterVolume;
        
        if (ambientAudioSource != null)
            ambientAudioSource.volume = ambientVolume * masterVolume;
    }
    
    /// <summary>
    /// Setup event listeners for other components
    /// </summary>
    private void SetupEventListeners()
    {
        if (countRateManager != null)
        {
            countRateManager.OnPlateauEntered += OnPlateauEntered;
            countRateManager.OnPlateauExited += OnPlateauExited;
        }
    }
    
    /// <summary>
    /// Play detection click sound with voltage-appropriate characteristics
    /// </summary>
    public void PlayDetectionClick()
    {
        AudioClip clickSound = GetAppropriateClickSound();
        if (clickSound == null) return;
        
        // Calculate current click rate for volume adjustment
        float currentClickRate = CalculateCurrentClickRate();
        
        // Get audio source from pool or use main source
        AudioSource audioSource = GetAvailableAudioSource() ?? mainAudioSource;
        if (audioSource == null) return;
        
        // Set volume based on click rate and settings
        float volumeMultiplier = enableRateBasedVolume ? 
            volumeVsRateCurve.Evaluate(currentClickRate) : 1f;
        
        audioSource.volume = detectionVolume * masterVolume * volumeMultiplier;
        
        // Add pitch variation for realism
        float pitchVariation = Random.Range(-clickPitchVariation, clickPitchVariation);
        audioSource.pitch = 1f + pitchVariation;
        
        // Play the click
        audioSource.PlayOneShot(clickSound);
        
        // Track click time
        lastClickTime = Time.time;
        recentClickTimes.Enqueue(lastClickTime);
        
        // Start coroutine to return audio source to pool
        if (audioSource != mainAudioSource)
        {
            StartCoroutine(ReturnAudioSourceToPool(audioSource, clickSound.length));
        }
    }
    
    /// <summary>
    /// Get appropriate click sound based on current voltage and mode
    /// </summary>
    private AudioClip GetAppropriateClickSound()
    {
        if (inPlateauRegion && plateauClicks != null && plateauClicks.Length > 0)
        {
            return plateauClicks[Random.Range(0, plateauClicks.Length)];
        }
        else if (detectionClicks != null && detectionClicks.Length > 0)
        {
            // Select click sound based on voltage (higher voltage = different tone)
            float normalizedVoltage = Mathf.Clamp01(currentVoltage / 1000f);
            int soundIndex = Mathf.FloorToInt(normalizedVoltage * detectionClicks.Length);
            soundIndex = Mathf.Clamp(soundIndex, 0, detectionClicks.Length - 1);
            
            return detectionClicks[soundIndex];
        }
        
        return null;
    }
    
    /// <summary>
    /// Get available audio source from pool
    /// </summary>
    private AudioSource GetAvailableAudioSource()
    {
        if (audioSourcePool.Count > 0)
        {
            AudioSource source = audioSourcePool.Dequeue();
            source.gameObject.SetActive(true);
            activeAudioSources.Add(source);
            return source;
        }
        
        return null;
    }
    
    /// <summary>
    /// Return audio source to pool after use
    /// </summary>
    private IEnumerator ReturnAudioSourceToPool(AudioSource source, float delay)
    {
        yield return new WaitForSeconds(delay + 0.1f);
        
        if (source != null)
        {
            source.gameObject.SetActive(false);
            activeAudioSources.Remove(source);
            audioSourcePool.Enqueue(source);
        }
    }
    
    /// <summary>
    /// Calculate current click rate from recent clicks
    /// </summary>
    private float CalculateCurrentClickRate()
    {
        float currentTime = Time.time;
        float timeWindow = 2f; // 2-second window
        
        // Remove old clicks from tracking
        while (recentClickTimes.Count > 0 && 
               currentTime - recentClickTimes.Peek() > timeWindow)
        {
            recentClickTimes.Dequeue();
        }
        
        return recentClickTimes.Count / timeWindow;
    }
    
    /// <summary>
    /// Update click rate tracking and cleanup
    /// </summary>
    private void UpdateClickRateTracking()
    {
        // This is called in Update() to continuously clean old clicks
        CalculateCurrentClickRate();
    }
    
    /// <summary>
    /// Update continuous audio effects (electrical hum, discharge)
    /// </summary>
    private void UpdateContinuousAudio()
    {
        if (continuousAudioSource == null) return;
        
        // Check if continuous discharge should be active
        bool shouldHaveContinuousDischarge = currentVoltage > 950f;
        
        if (shouldHaveContinuousDischarge && !continuousDischargeActive)
        {
            StartContinuousDischarge();
        }
        else if (!shouldHaveContinuousDischarge && continuousDischargeActive)
        {
            StopContinuousDischarge();
        }
        
        // Update electrical hum volume based on voltage
        if (electricalHumSound != null && currentVoltage > 100f)
        {
            if (!continuousAudioSource.isPlaying || continuousAudioSource.clip != electricalHumSound)
            {
                continuousAudioSource.clip = electricalHumSound;
                continuousAudioSource.Play();
            }
            
            float humVolume = Mathf.Clamp01((currentVoltage - 100f) / 900f) * 0.3f;
            continuousAudioSource.volume = humVolume * systemVolume * masterVolume;
        }
    }
    
    /// <summary>
    /// Start continuous discharge audio
    /// </summary>
    private void StartContinuousDischarge()
    {
        if (continuousDischargeSound == null || continuousAudioSource == null) return;
        
        continuousDischargeActive = true;
        continuousAudioSource.clip = continuousDischargeSound;
        continuousAudioSource.volume = systemVolume * masterVolume;
        continuousAudioSource.Play();
    }
    
    /// <summary>
    /// Stop continuous discharge audio
    /// </summary>
    private void StopContinuousDischarge()
    {
        continuousDischargeActive = false;
        
        if (continuousAudioSource != null)
        {
            continuousAudioSource.Stop();
        }
    }
    
    /// <summary>
    /// Update audio parameters based on current voltage
    /// </summary>
    private void UpdateVoltageBasedAudio()
    {
        if (voltageController != null)
        {
            currentVoltage = voltageController.GetCurrentVoltage();
            inPlateauRegion = voltageController.IsInPlateauRegion();
        }
    }
    
    /// <summary>
    /// Handle plateau region entry
    /// </summary>
    private void OnPlateauEntered()
    {
        inPlateauRegion = true;
        PlayPlateauReachedSound();
    }
    
    /// <summary>
    /// Handle plateau region exit
    /// </summary>
    private void OnPlateauExited()
    {
        inPlateauRegion = false;
    }
    
    /// <summary>
    /// Play UI button click sound
    /// </summary>
    public void PlayButtonClick()
    {
        if (buttonClickSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(buttonClickSound);
        }
    }
    
    /// <summary>
    /// Play knob turn sound
    /// </summary>
    public void PlayKnobTurn()
    {
        if (knobTurnSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(knobTurnSound);
        }
    }
    
    /// <summary>
    /// Play slider movement sound
    /// </summary>
    public void PlaySliderMove()
    {
        if (sliderMoveSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(sliderMoveSound);
        }
    }
    
    /// <summary>
    /// Play plateau reached notification sound
    /// </summary>
    public void PlayPlateauReachedSound()
    {
        if (plateauReachedSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(plateauReachedSound);
        }
    }
    
    /// <summary>
    /// Play experiment start sound
    /// </summary>
    public void PlayExperimentStart()
    {
        if (experimentStartSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(experimentStartSound);
        }
    }
    
    /// <summary>
    /// Play experiment stop sound
    /// </summary>
    public void PlayExperimentStop()
    {
        if (experimentStopSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(experimentStopSound);
        }
    }
    
    /// <summary>
    /// Play power on sound
    /// </summary>
    public void PlayPowerOn()
    {
        if (powerOnSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(powerOnSound);
        }
    }
    
    /// <summary>
    /// Play power off sound
    /// </summary>
    public void PlayPowerOff()
    {
        if (powerOffSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(powerOffSound);
        }
    }
    
    /// <summary>
    /// Play warning sound
    /// </summary>
    public void PlayWarning()
    {
        if (warningSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(warningSound);
        }
    }
    
    /// <summary>
    /// Play data export completion sound
    /// </summary>
    public void PlayDataExport()
    {
        if (dataExportSound != null && uiAudioSource != null)
        {
            uiAudioSource.PlayOneShot(dataExportSound);
        }
    }
    
    /// <summary>
    /// Set master volume
    /// </summary>
    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }
    
    /// <summary>
    /// Set detection click volume
    /// </summary>
    public void SetDetectionVolume(float volume)
    {
        detectionVolume = Mathf.Clamp01(volume);
        if (mainAudioSource != null)
            mainAudioSource.volume = detectionVolume * masterVolume;
    }
    
    /// <summary>
    /// Set UI sound volume
    /// </summary>
    public void SetUIVolume(float volume)
    {
        uiVolume = Mathf.Clamp01(volume);
        if (uiAudioSource != null)
            uiAudioSource.volume = uiVolume * masterVolume;
    }
    
    /// <summary>
    /// Enable or disable ambient audio
    /// </summary>
    public void SetAmbientAudioEnabled(bool enabled)
    {
        enableAmbientAudio = enabled;
        
        if (ambientAudioSource != null)
        {
            if (enabled)
            {
                if (!ambientAudioSource.isPlaying)
                    SetupAmbientAudio();
            }
            else
            {
                ambientAudioSource.Stop();
            }
        }
    }
    
    /// <summary>
    /// Set maximum click rate for rate limiting
    /// </summary>
    public void SetMaxClickRate(float rate)
    {
        maxClickRate = Mathf.Max(1f, rate);
    }
    
    /// <summary>
    /// Enable or disable rate-based volume adjustment
    /// </summary>
    public void SetRateBasedVolumeEnabled(bool enabled)
    {
        enableRateBasedVolume = enabled;
    }
    
    /// <summary>
    /// Get current click rate
    /// </summary>
    public float GetCurrentClickRate()
    {
        return CalculateCurrentClickRate();
    }
    
    private void OnDestroy()
    {
        // Clean up event listeners
        if (countRateManager != null)
        {
            countRateManager.OnPlateauEntered -= OnPlateauEntered;
            countRateManager.OnPlateauExited -= OnPlateauExited;
        }
    }
}