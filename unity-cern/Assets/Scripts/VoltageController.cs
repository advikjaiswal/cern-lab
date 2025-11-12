using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controls voltage input for the Geiger-Müller detector with VR interaction support.
/// Handles both traditional UI sliders and XR grab interactions.
/// </summary>
public class VoltageController : MonoBehaviour
{
    [Header("Voltage Settings")]
    [SerializeField] private float minVoltage = 0f;
    [SerializeField] private float maxVoltage = 1000f;
    [SerializeField] private float currentVoltage = 0f;
    [SerializeField] private float voltageStep = 5f;
    
    [Header("UI Components")]
    [SerializeField] private Slider voltageSlider;
    [SerializeField] private TextMeshProUGUI voltageDisplay;
    [SerializeField] private Button increaseButton;
    [SerializeField] private Button decreaseButton;
    [SerializeField] private Button resetButton;
    
    [Header("XR Interaction Components")]
    [SerializeField] private XRGrabInteractable voltageKnob;
    [SerializeField] private Transform knobTransform;
    [SerializeField] private float knobRotationRange = 270f;
    [SerializeField] private Vector3 knobRotationAxis = Vector3.forward;
    
    [Header("Physical Control Panel")]
    [SerializeField] private Transform controlPanelRoot;
    [SerializeField] private Material activeMaterial;
    [SerializeField] private Material inactiveMaterial;
    [SerializeField] private Renderer[] indicatorLights;
    
    [Header("Feedback")]
    [SerializeField] private AudioSource controlAudioSource;
    [SerializeField] private AudioClip knobClickSound;
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField] private float hapticIntensity = 0.5f;
    
    // Events
    public System.Action<float> OnVoltageChanged;
    
    // Private variables
    private float initialKnobRotation;
    private bool isKnobGrabbed = false;
    private Vector3 lastKnobRotation;
    private ParticleSpawner particleSpawner;
    private CountRateManager countRateManager;
    private GraphPlotter graphPlotter;
    private AudioManager audioManager;
    
    // Voltage level indicators
    private enum VoltageLevel { Off, Low, Medium, High, Plateau }
    private VoltageLevel currentLevel = VoltageLevel.Off;
    
    private void Awake()
    {
        FindRequiredComponents();
        InitializeVoltageKnob();
        SetupEventListeners();
    }
    
    private void Start()
    {
        InitializeUI();
        UpdateVoltageDisplay();
        UpdateIndicatorLights();
    }
    
    private void Update()
    {
        if (isKnobGrabbed)
        {
            UpdateVoltageFromKnob();
        }
    }
    
    /// <summary>
    /// Find and cache references to required components
    /// </summary>
    private void FindRequiredComponents()
    {
        particleSpawner = FindObjectOfType<ParticleSpawner>();
        countRateManager = FindObjectOfType<CountRateManager>();
        graphPlotter = FindObjectOfType<GraphPlotter>();
        audioManager = FindObjectOfType<AudioManager>();
        
        if (controlAudioSource == null)
            controlAudioSource = GetComponent<AudioSource>();
    }
    
    /// <summary>
    /// Initialize XR voltage knob interaction
    /// </summary>
    private void InitializeVoltageKnob()
    {
        if (voltageKnob != null && knobTransform != null)
        {
            initialKnobRotation = knobTransform.localRotation.eulerAngles.z;
            lastKnobRotation = knobTransform.localEulerAngles;
            
            // Setup XR interaction events
            voltageKnob.selectEntered.AddListener(OnKnobGrabbed);
            voltageKnob.selectExited.AddListener(OnKnobReleased);
        }
    }
    
    /// <summary>
    /// Setup UI event listeners
    /// </summary>
    private void SetupEventListeners()
    {
        if (voltageSlider != null)
        {
            voltageSlider.onValueChanged.AddListener(OnSliderValueChanged);
        }
        
        if (increaseButton != null)
        {
            increaseButton.onClick.AddListener(() => AdjustVoltage(voltageStep));
        }
        
        if (decreaseButton != null)
        {
            decreaseButton.onClick.AddListener(() => AdjustVoltage(-voltageStep));
        }
        
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(ResetVoltage);
        }
    }
    
    /// <summary>
    /// Initialize UI components with current voltage values
    /// </summary>
    private void InitializeUI()
    {
        if (voltageSlider != null)
        {
            voltageSlider.minValue = minVoltage;
            voltageSlider.maxValue = maxVoltage;
            voltageSlider.value = currentVoltage;
        }
    }
    
    /// <summary>
    /// Handle XR knob grab event
    /// </summary>
    private void OnKnobGrabbed(SelectEnterEventArgs args)
    {
        isKnobGrabbed = true;
        lastKnobRotation = knobTransform.localEulerAngles;
        
        // Provide haptic feedback
        if (args.interactorObject is XRBaseControllerInteractor controller)
        {
            controller.SendHapticImpulse(hapticIntensity, 0.1f);
        }
        
        PlayControlSound(knobClickSound);
    }
    
    /// <summary>
    /// Handle XR knob release event
    /// </summary>
    private void OnKnobReleased(SelectExitEventArgs args)
    {
        isKnobGrabbed = false;
        
        // Snap to nearest voltage step
        float snappedVoltage = Mathf.Round(currentVoltage / voltageStep) * voltageStep;
        SetVoltage(snappedVoltage);
    }
    
    /// <summary>
    /// Update voltage based on knob rotation in VR
    /// </summary>
    private void UpdateVoltageFromKnob()
    {
        if (knobTransform == null) return;
        
        Vector3 currentRotation = knobTransform.localEulerAngles;
        float rotationDelta = Mathf.DeltaAngle(lastKnobRotation.z, currentRotation.z);
        
        // Convert rotation to voltage change
        float voltageChange = (rotationDelta / knobRotationRange) * (maxVoltage - minVoltage);
        float newVoltage = Mathf.Clamp(currentVoltage + voltageChange, minVoltage, maxVoltage);
        
        if (Mathf.Abs(newVoltage - currentVoltage) > 1f) // Threshold to prevent jitter
        {
            SetVoltage(newVoltage);
            PlayControlSound(knobClickSound);
        }
        
        lastKnobRotation = currentRotation;
    }
    
    /// <summary>
    /// Handle UI slider value changes
    /// </summary>
    private void OnSliderValueChanged(float value)
    {
        SetVoltage(value);
    }
    
    /// <summary>
    /// Adjust voltage by a specific amount
    /// </summary>
    public void AdjustVoltage(float adjustment)
    {
        float newVoltage = Mathf.Clamp(currentVoltage + adjustment, minVoltage, maxVoltage);
        SetVoltage(newVoltage);
        PlayControlSound(buttonClickSound);
    }
    
    /// <summary>
    /// Set voltage to a specific value
    /// </summary>
    public void SetVoltage(float voltage)
    {
        float previousVoltage = currentVoltage;
        currentVoltage = Mathf.Clamp(voltage, minVoltage, maxVoltage);
        
        // Update UI components
        if (voltageSlider != null && !isKnobGrabbed)
        {
            voltageSlider.value = currentVoltage;
        }
        
        // Update knob rotation
        UpdateKnobRotation();
        
        // Update displays and indicators
        UpdateVoltageDisplay();
        UpdateIndicatorLights();
        
        // Notify other systems
        OnVoltageChanged?.Invoke(currentVoltage);
        NotifySystemComponents();
        
        // Handle level transitions
        VoltageLevel newLevel = GetVoltageLevel(currentVoltage);
        if (newLevel != currentLevel)
        {
            OnVoltageLevelChanged(currentLevel, newLevel);
            currentLevel = newLevel;
        }
    }
    
    /// <summary>
    /// Update physical knob rotation to match voltage
    /// </summary>
    private void UpdateKnobRotation()
    {
        if (knobTransform != null && !isKnobGrabbed)
        {
            float normalizedVoltage = (currentVoltage - minVoltage) / (maxVoltage - minVoltage);
            float targetRotation = initialKnobRotation + (normalizedVoltage * knobRotationRange);
            
            Vector3 newRotation = knobTransform.localEulerAngles;
            newRotation.z = targetRotation;
            knobTransform.localRotation = Quaternion.Euler(newRotation);
        }
    }
    
    /// <summary>
    /// Update voltage display text
    /// </summary>
    private void UpdateVoltageDisplay()
    {
        if (voltageDisplay != null)
        {
            voltageDisplay.text = $"{currentVoltage:F0} V";
            
            // Color code based on voltage level
            Color displayColor = GetVoltageColor(currentVoltage);
            voltageDisplay.color = displayColor;
        }
    }
    
    /// <summary>
    /// Update indicator lights based on voltage level
    /// </summary>
    private void UpdateIndicatorLights()
    {
        if (indicatorLights == null || indicatorLights.Length == 0) return;
        
        VoltageLevel level = GetVoltageLevel(currentVoltage);
        
        for (int i = 0; i < indicatorLights.Length; i++)
        {
            if (indicatorLights[i] != null)
            {
                bool shouldBeActive = (int)level > i;
                indicatorLights[i].material = shouldBeActive ? activeMaterial : inactiveMaterial;
            }
        }
    }
    
    /// <summary>
    /// Get voltage level enum based on current voltage
    /// </summary>
    private VoltageLevel GetVoltageLevel(float voltage)
    {
        if (voltage < 50f) return VoltageLevel.Off;
        else if (voltage < 300f) return VoltageLevel.Low;
        else if (voltage < 600f) return VoltageLevel.Medium;
        else if (voltage < 900f) return VoltageLevel.High;
        else return VoltageLevel.Plateau;
    }
    
    /// <summary>
    /// Get color representation for voltage level
    /// </summary>
    private Color GetVoltageColor(float voltage)
    {
        VoltageLevel level = GetVoltageLevel(voltage);
        
        switch (level)
        {
            case VoltageLevel.Off: return Color.gray;
            case VoltageLevel.Low: return Color.blue;
            case VoltageLevel.Medium: return Color.cyan;
            case VoltageLevel.High: return Color.yellow;
            case VoltageLevel.Plateau: return Color.green;
            default: return Color.white;
        }
    }
    
    /// <summary>
    /// Handle voltage level transition events
    /// </summary>
    private void OnVoltageLevelChanged(VoltageLevel fromLevel, VoltageLevel toLevel)
    {
        // Special handling for plateau region
        if (toLevel == VoltageLevel.Plateau)
        {
            if (audioManager != null)
            {
                audioManager.PlayPlateauReachedSound();
            }
        }
        
        // Visual feedback for level transitions
        StartCoroutine(FlashIndicators(toLevel));
    }
    
    /// <summary>
    /// Flash indicator lights when voltage level changes
    /// </summary>
    private System.Collections.IEnumerator FlashIndicators(VoltageLevel level)
    {
        if (indicatorLights == null || (int)level >= indicatorLights.Length) yield break;
        
        Renderer targetIndicator = indicatorLights[(int)level];
        if (targetIndicator == null) yield break;
        
        Material originalMaterial = targetIndicator.material;
        
        // Flash 3 times
        for (int i = 0; i < 3; i++)
        {
            targetIndicator.material = activeMaterial;
            yield return new WaitForSeconds(0.1f);
            targetIndicator.material = originalMaterial;
            yield return new WaitForSeconds(0.1f);
        }
        
        // Restore proper state
        UpdateIndicatorLights();
    }
    
    /// <summary>
    /// Notify all system components of voltage change
    /// </summary>
    private void NotifySystemComponents()
    {
        if (particleSpawner != null)
        {
            particleSpawner.SetVoltage(currentVoltage);
        }
        
        if (countRateManager != null)
        {
            countRateManager.SetVoltage(currentVoltage);
        }
        
        if (graphPlotter != null)
        {
            graphPlotter.AddDataPoint(currentVoltage, GetCurrentCountRate());
        }
    }
    
    /// <summary>
    /// Get current count rate from count rate manager
    /// </summary>
    private float GetCurrentCountRate()
    {
        if (countRateManager != null)
            return countRateManager.GetCurrentCountRate();
        return 0f;
    }
    
    /// <summary>
    /// Reset voltage to minimum value
    /// </summary>
    public void ResetVoltage()
    {
        SetVoltage(minVoltage);
        PlayControlSound(buttonClickSound);
        
        // Reset all dependent systems
        if (particleSpawner != null)
        {
            particleSpawner.ResetEffects();
        }
        
        if (countRateManager != null)
        {
            countRateManager.ResetCounters();
        }
        
        if (graphPlotter != null)
        {
            graphPlotter.ClearGraph();
        }
    }
    
    /// <summary>
    /// Play control sound effect
    /// </summary>
    private void PlayControlSound(AudioClip clip)
    {
        if (controlAudioSource != null && clip != null)
        {
            controlAudioSource.PlayOneShot(clip);
        }
    }
    
    /// <summary>
    /// Enable or disable voltage control
    /// </summary>
    public void SetControlEnabled(bool enabled)
    {
        if (voltageSlider != null)
            voltageSlider.interactable = enabled;
        
        if (increaseButton != null)
            increaseButton.interactable = enabled;
        
        if (decreaseButton != null)
            decreaseButton.interactable = enabled;
        
        if (voltageKnob != null)
            voltageKnob.enabled = enabled;
    }
    
    /// <summary>
    /// Get current voltage value
    /// </summary>
    public float GetCurrentVoltage()
    {
        return currentVoltage;
    }
    
    /// <summary>
    /// Set voltage limits
    /// </summary>
    public void SetVoltageLimits(float min, float max)
    {
        minVoltage = min;
        maxVoltage = max;
        
        currentVoltage = Mathf.Clamp(currentVoltage, minVoltage, maxVoltage);
        
        if (voltageSlider != null)
        {
            voltageSlider.minValue = minVoltage;
            voltageSlider.maxValue = maxVoltage;
        }
        
        UpdateVoltageDisplay();
    }
    
    /// <summary>
    /// Check if currently in plateau region
    /// </summary>
    public bool IsInPlateauRegion()
    {
        return currentVoltage >= 600f && currentVoltage <= 900f;
    }
    
    private void OnDestroy()
    {
        // Clean up event listeners
        if (voltageKnob != null)
        {
            voltageKnob.selectEntered.RemoveListener(OnKnobGrabbed);
            voltageKnob.selectExited.RemoveListener(OnKnobReleased);
        }
        
        if (voltageSlider != null)
        {
            voltageSlider.onValueChanged.RemoveListener(OnSliderValueChanged);
        }
    }
}