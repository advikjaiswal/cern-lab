using UnityEngine;
using System.Collections;

/// <summary>
/// Visual representation and animation controller for the Geiger-Müller detector tube.
/// Handles tube appearance, electrode visualization, and voltage-dependent effects.
/// </summary>
public class DetectorTube : MonoBehaviour
{
    [Header("Tube Geometry")]
    [SerializeField] private Transform tubeBody;
    [SerializeField] private Transform cathodeElectrode;
    [SerializeField] private Transform anodeWire;
    [SerializeField] private Transform gasVolume;
    [SerializeField] private float tubeRadius = 0.1f;
    [SerializeField] private float tubeLength = 0.3f;
    
    [Header("Visual Materials")]
    [SerializeField] private Material tubeMaterial;
    [SerializeField] private Material cathodeMaterial;
    [SerializeField] private Material anodeMaterial;
    [SerializeField] private Material gasMaterial;
    [SerializeField] private Material chargedMaterial;
    
    [Header("Gas Visualization")]
    [SerializeField] private ParticleSystem gasParticles;
    [SerializeField] private Color neutralGasColor = new Color(0.5f, 0.5f, 1f, 0.3f);
    [SerializeField] private Color ionizedGasColor = new Color(1f, 0.8f, 0.3f, 0.5f);
    [SerializeField] private float gasOpacityRange = 0.2f;
    
    [Header("Electrode Effects")]
    [SerializeField] private LineRenderer electricFieldLines;
    [SerializeField] private int fieldLineCount = 8;
    [SerializeField] private Material fieldLineMaterial;
    [SerializeField] private bool showElectricField = true;
    
    [Header("Voltage Response")]
    [SerializeField] private AnimationCurve voltageGlowCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private Color lowVoltageColor = Color.blue;
    [SerializeField] private Color highVoltageColor = Color.red;
    [SerializeField] private float maxGlowIntensity = 2f;
    
    [Header("Detection Feedback")]
    [SerializeField] private Light detectionFlash;
    [SerializeField] private float flashDuration = 0.1f;
    [SerializeField] private float flashIntensity = 5f;
    [SerializeField] private Color flashColor = Color.white;
    
    [Header("Tube Labels and Info")]
    [SerializeField] private Canvas infoCanvas;
    [SerializeField] private TMPro.TextMeshProUGUI tubeInfoText;
    [SerializeField] private TMPro.TextMeshProUGUI voltageStatusText;
    [SerializeField] private bool showTubeInfo = true;
    
    // Private variables
    private float currentVoltage = 0f;
    private bool isOperational = false;
    private float operationalThreshold = 100f;
    private Renderer tubeRenderer;
    private Renderer cathodeRenderer;
    private Renderer anodeRenderer;
    private Renderer gasRenderer;
    
    // Animation coroutines
    private Coroutine flashCoroutine;
    private Coroutine gasAnimationCoroutine;
    
    // Material property IDs for performance
    private int emissionColorID;
    private int glowIntensityID;
    private int mainColorID;
    
    private void Awake()
    {
        InitializeComponents();
        CacheMaterialProperties();
        SetupElectricFieldVisualization();
    }
    
    private void Start()
    {
        InitializeTubeAppearance();
        UpdateTubeInfo();
        UpdateVoltageStatus();
    }
    
    /// <summary>
    /// Initialize tube components and renderers
    /// </summary>
    private void InitializeComponents()
    {
        // Get renderers for each tube component
        if (tubeBody != null)
            tubeRenderer = tubeBody.GetComponent<Renderer>();
        
        if (cathodeElectrode != null)
            cathodeRenderer = cathodeElectrode.GetComponent<Renderer>();
        
        if (anodeWire != null)
            anodeRenderer = anodeWire.GetComponent<Renderer>();
        
        if (gasVolume != null)
            gasRenderer = gasVolume.GetComponent<Renderer>();
        
        // Setup detection flash light
        if (detectionFlash != null)
        {
            detectionFlash.enabled = false;
            detectionFlash.color = flashColor;
            detectionFlash.intensity = 0f;
        }
        
        // Setup gas particles
        if (gasParticles != null)
        {
            var main = gasParticles.main;
            main.startColor = neutralGasColor;
            main.maxParticles = 100;
            
            var emission = gasParticles.emission;
            emission.rateOverTime = 10f;
            
            var shape = gasParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Cylinder;
            shape.radius = tubeRadius * 0.9f;
            shape.length = tubeLength * 0.9f;
        }
    }
    
    /// <summary>
    /// Cache material property IDs for performance
    /// </summary>
    private void CacheMaterialProperties()
    {
        emissionColorID = Shader.PropertyToID("_EmissionColor");
        glowIntensityID = Shader.PropertyToID("_GlowIntensity");
        mainColorID = Shader.PropertyToID("_Color");
    }
    
    /// <summary>
    /// Setup electric field line visualization
    /// </summary>
    private void SetupElectricFieldVisualization()
    {
        if (electricFieldLines == null || cathodeElectrode == null || anodeWire == null) return;
        
        electricFieldLines.material = fieldLineMaterial;
        electricFieldLines.startWidth = 0.001f;
        electricFieldLines.endWidth = 0.001f;
        electricFieldLines.positionCount = fieldLineCount * 2; // Each field line has start and end
        electricFieldLines.useWorldSpace = false;
        
        UpdateElectricFieldLines();
    }
    
    /// <summary>
    /// Initialize tube appearance with default materials
    /// </summary>
    private void InitializeTubeAppearance()
    {
        // Apply materials
        if (tubeRenderer != null && tubeMaterial != null)
        {
            tubeRenderer.material = tubeMaterial;
        }
        
        if (cathodeRenderer != null && cathodeMaterial != null)
        {
            cathodeRenderer.material = cathodeMaterial;
        }
        
        if (anodeRenderer != null && anodeMaterial != null)
        {
            anodeRenderer.material = anodeMaterial;
        }
        
        if (gasRenderer != null && gasMaterial != null)
        {
            gasRenderer.material = gasMaterial;
        }
        
        // Set initial transparency for gas
        UpdateGasVisualization();
    }
    
    /// <summary>
    /// Set the applied voltage and update tube appearance
    /// </summary>
    /// <param name="voltage">Applied voltage in volts</param>
    public void SetVoltage(float voltage)
    {
        currentVoltage = voltage;
        isOperational = voltage >= operationalThreshold;
        
        UpdateElectrodeAppearance();
        UpdateGasVisualization();
        UpdateElectricFieldLines();
        UpdateVoltageStatus();
    }
    
    /// <summary>
    /// Update electrode materials based on applied voltage
    /// </summary>
    private void UpdateElectrodeAppearance()
    {
        if (!isOperational) return;
        
        float normalizedVoltage = Mathf.Clamp01(currentVoltage / 1000f);
        float glowAmount = voltageGlowCurve.Evaluate(normalizedVoltage);
        
        // Update cathode appearance (more negative, stronger glow)
        if (cathodeRenderer != null)
        {
            Material cathodeMat = cathodeRenderer.material;
            Color emissionColor = Color.Lerp(lowVoltageColor, highVoltageColor, normalizedVoltage);
            emissionColor *= glowAmount * maxGlowIntensity;
            
            cathodeMat.SetColor(emissionColorID, emissionColor);
            cathodeMat.EnableKeyword("_EMISSION");
        }
        
        // Update anode appearance (subtle glow)
        if (anodeRenderer != null)
        {
            Material anodeMat = anodeRenderer.material;
            Color emissionColor = Color.white * glowAmount * 0.5f;
            
            anodeMat.SetColor(emissionColorID, emissionColor);
            anodeMat.EnableKeyword("_EMISSION");
        }
    }
    
    /// <summary>
    /// Update gas visualization based on ionization level
    /// </summary>
    private void UpdateGasVisualization()
    {
        if (gasRenderer == null) return;
        
        Material gasMat = gasRenderer.material;
        
        if (!isOperational)
        {
            // Neutral gas appearance
            Color gasColor = neutralGasColor;
            gasColor.a = 0.1f;
            gasMat.SetColor(mainColorID, gasColor);
            
            if (gasParticles != null)
            {
                var main = gasParticles.main;
                main.startColor = neutralGasColor;
                
                var emission = gasParticles.emission;
                emission.rateOverTime = 5f;
            }
        }
        else
        {
            // Ionized gas appearance
            float ionizationLevel = Mathf.Clamp01(currentVoltage / 1000f);
            Color gasColor = Color.Lerp(neutralGasColor, ionizedGasColor, ionizationLevel);
            gasColor.a = Mathf.Lerp(0.1f, 0.4f, ionizationLevel);
            gasMat.SetColor(mainColorID, gasColor);
            
            if (gasParticles != null)
            {
                var main = gasParticles.main;
                main.startColor = gasColor;
                
                var emission = gasParticles.emission;
                emission.rateOverTime = Mathf.Lerp(5f, 25f, ionizationLevel);
            }
        }
    }
    
    /// <summary>
    /// Update electric field line visualization
    /// </summary>
    private void UpdateElectricFieldLines()
    {
        if (electricFieldLines == null || !showElectricField || !isOperational) 
        {
            if (electricFieldLines != null)
                electricFieldLines.enabled = false;
            return;
        }
        
        electricFieldLines.enabled = true;
        
        Vector3 anodePos = anodeWire != null ? anodeWire.localPosition : Vector3.zero;
        Vector3 cathodePos = cathodeElectrode != null ? cathodeElectrode.localPosition : Vector3.zero;
        
        // Create radial field lines from anode to cathode
        for (int i = 0; i < fieldLineCount; i++)
        {
            float angle = (float)i / fieldLineCount * 2f * Mathf.PI;
            
            Vector3 startPos = anodePos;
            Vector3 endPos = cathodePos + new Vector3(
                Mathf.Cos(angle) * tubeRadius * 0.9f,
                0f,
                Mathf.Sin(angle) * tubeRadius * 0.9f
            );
            
            electricFieldLines.SetPosition(i * 2, startPos);
            electricFieldLines.SetPosition(i * 2 + 1, endPos);
        }
        
        // Adjust field line visibility based on voltage
        Material fieldMat = electricFieldLines.material;
        if (fieldMat != null)
        {
            float alpha = Mathf.Clamp01(currentVoltage / 500f) * 0.5f;
            Color fieldColor = Color.cyan;
            fieldColor.a = alpha;
            fieldMat.SetColor(mainColorID, fieldColor);
        }
    }
    
    /// <summary>
    /// Trigger detection flash animation
    /// </summary>
    public void TriggerDetectionFlash()
    {
        if (!isOperational) return;
        
        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);
        
        flashCoroutine = StartCoroutine(DetectionFlashAnimation());
    }
    
    /// <summary>
    /// Detection flash animation coroutine
    /// </summary>
    private IEnumerator DetectionFlashAnimation()
    {
        if (detectionFlash == null) yield break;
        
        detectionFlash.enabled = true;
        detectionFlash.intensity = flashIntensity;
        
        // Flash fade out
        float elapsedTime = 0f;
        while (elapsedTime < flashDuration)
        {
            float normalizedTime = elapsedTime / flashDuration;
            detectionFlash.intensity = Mathf.Lerp(flashIntensity, 0f, normalizedTime);
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        detectionFlash.intensity = 0f;
        detectionFlash.enabled = false;
        flashCoroutine = null;
    }
    
    /// <summary>
    /// Start gas ionization animation
    /// </summary>
    public void StartGasIonizationAnimation()
    {
        if (gasAnimationCoroutine != null)
            StopCoroutine(gasAnimationCoroutine);
        
        gasAnimationCoroutine = StartCoroutine(GasIonizationAnimation());
    }
    
    /// <summary>
    /// Gas ionization animation coroutine
    /// </summary>
    private IEnumerator GasIonizationAnimation()
    {
        if (gasParticles == null) yield break;
        
        // Burst emission for ionization event
        gasParticles.Emit(Random.Range(20, 40));
        
        // Temporarily increase particle rate
        var emission = gasParticles.emission;
        float originalRate = emission.rateOverTime.constant;
        emission.rateOverTime = originalRate * 3f;
        
        yield return new WaitForSeconds(0.5f);
        
        // Restore original rate
        emission.rateOverTime = originalRate;
        gasAnimationCoroutine = null;
    }
    
    /// <summary>
    /// Update tube information display
    /// </summary>
    private void UpdateTubeInfo()
    {
        if (tubeInfoText == null || !showTubeInfo) return;
        
        string infoText = "Geiger-Müller Tube\n";
        infoText += $"Radius: {tubeRadius * 100f:F1} cm\n";
        infoText += $"Length: {tubeLength * 100f:F1} cm\n";
        infoText += "Gas: Argon + 10% Ethane\n";
        infoText += $"Threshold: {operationalThreshold:F0} V";
        
        tubeInfoText.text = infoText;
    }
    
    /// <summary>
    /// Update voltage status display
    /// </summary>
    private void UpdateVoltageStatus()
    {
        if (voltageStatusText == null) return;
        
        string statusText = $"Applied Voltage: {currentVoltage:F0} V\n";
        
        if (!isOperational)
        {
            statusText += "Status: Below Threshold\n";
            statusText += "Mode: Inactive";
            voltageStatusText.color = Color.red;
        }
        else if (currentVoltage < 400f)
        {
            statusText += "Status: Proportional Region\n";
            statusText += "Mode: Ion Chamber";
            voltageStatusText.color = Color.yellow;
        }
        else if (currentVoltage < 600f)
        {
            statusText += "Status: Limited Proportional\n";
            statusText += "Mode: Proportional Counter";
            voltageStatusText.color = Color.orange;
        }
        else if (currentVoltage <= 900f)
        {
            statusText += "Status: Geiger Plateau\n";
            statusText += "Mode: Geiger Counter";
            voltageStatusText.color = Color.green;
        }
        else
        {
            statusText += "Status: Above Plateau\n";
            statusText += "Mode: Continuous Discharge";
            voltageStatusText.color = Color.red;
        }
        
        voltageStatusText.text = statusText;
    }
    
    /// <summary>
    /// Show or hide tube information display
    /// </summary>
    public void SetInfoDisplayVisible(bool visible)
    {
        showTubeInfo = visible;
        
        if (infoCanvas != null)
            infoCanvas.gameObject.SetActive(visible);
    }
    
    /// <summary>
    /// Show or hide electric field lines
    /// </summary>
    public void SetElectricFieldVisible(bool visible)
    {
        showElectricField = visible;
        
        if (electricFieldLines != null)
            electricFieldLines.enabled = visible && isOperational;
    }
    
    /// <summary>
    /// Set tube geometry parameters
    /// </summary>
    public void SetTubeGeometry(float radius, float length)
    {
        tubeRadius = radius;
        tubeLength = length;
        
        // Update tube scale
        if (tubeBody != null)
        {
            tubeBody.localScale = new Vector3(radius * 2f, length, radius * 2f);
        }
        
        // Update particle system shape
        if (gasParticles != null)
        {
            var shape = gasParticles.shape;
            shape.radius = radius * 0.9f;
            shape.length = length * 0.9f;
        }
        
        UpdateTubeInfo();
        UpdateElectricFieldLines();
    }
    
    /// <summary>
    /// Get current operational status
    /// </summary>
    public bool IsOperational()
    {
        return isOperational;
    }
    
    /// <summary>
    /// Get current voltage
    /// </summary>
    public float GetCurrentVoltage()
    {
        return currentVoltage;
    }
    
    /// <summary>
    /// Set operational threshold voltage
    /// </summary>
    public void SetOperationalThreshold(float threshold)
    {
        operationalThreshold = threshold;
        isOperational = currentVoltage >= operationalThreshold;
        UpdateTubeInfo();
    }
    
    /// <summary>
    /// Animate tube response to detection event
    /// </summary>
    public void AnimateDetectionResponse()
    {
        TriggerDetectionFlash();
        StartGasIonizationAnimation();
    }
    
    /// <summary>
    /// Reset tube to initial state
    /// </summary>
    public void ResetTube()
    {
        SetVoltage(0f);
        
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        
        if (gasAnimationCoroutine != null)
        {
            StopCoroutine(gasAnimationCoroutine);
            gasAnimationCoroutine = null;
        }
        
        if (detectionFlash != null)
        {
            detectionFlash.enabled = false;
            detectionFlash.intensity = 0f;
        }
    }
    
    private void OnDestroy()
    {
        // Clean up coroutines
        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);
        
        if (gasAnimationCoroutine != null)
            StopCoroutine(gasAnimationCoroutine);
    }
}