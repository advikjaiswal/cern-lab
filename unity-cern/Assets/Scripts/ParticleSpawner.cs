using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Handles ionization particle spawning and visual effects inside the Geiger-Müller tube.
/// Simulates particle paths with spark effects based on applied voltage.
/// </summary>
public class ParticleSpawner : MonoBehaviour
{
    [Header("Particle System Settings")]
    [SerializeField] private ParticleSystem ionizationParticles;
    [SerializeField] private ParticleSystem sparkEffects;
    [SerializeField] private Transform tubeCenter;
    [SerializeField] private float tubeRadius = 0.1f;
    [SerializeField] private float tubeLength = 0.3f;
    
    [Header("Ionization Parameters")]
    [SerializeField] private float baseIonizationRate = 5.0f;
    [SerializeField] private float maxIonizationRate = 50.0f;
    [SerializeField] private float voltageThreshold = 100.0f;
    
    [Header("Visual Effects")]
    [SerializeField] private LineRenderer sparkLineTemplate;
    [SerializeField] private float sparkDuration = 0.1f;
    [SerializeField] private int maxConcurrentSparks = 10;
    
    // Private variables
    private float currentVoltage = 0f;
    private Queue<LineRenderer> sparkPool;
    private Queue<float> activeSparkTimers;
    private CountRateManager countRateManager;
    
    // Particle emission parameters
    private ParticleSystem.EmissionModule ionizationEmission;
    private ParticleSystem.EmissionModule sparkEmission;
    
    private void Awake()
    {
        InitializeParticleSystems();
        InitializeSparkPool();
        countRateManager = FindObjectOfType<CountRateManager>();
    }
    
    private void Start()
    {
        // Set initial particle system states
        SetParticleSystemsActive(false);
    }
    
    private void Update()
    {
        UpdateSparkTimers();
        UpdateParticleEmission();
    }
    
    /// <summary>
    /// Initialize particle system components and their modules
    /// </summary>
    private void InitializeParticleSystems()
    {
        if (ionizationParticles != null)
        {
            ionizationEmission = ionizationParticles.emission;
            
            // Configure ionization particle appearance
            var main = ionizationParticles.main;
            main.startLifetime = 2.0f;
            main.startSpeed = 1.0f;
            main.startSize = 0.01f;
            main.startColor = Color.cyan;
            
            // Set up shape module for cylindrical emission
            var shape = ionizationParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cylinder;
            shape.radius = tubeRadius * 0.8f;
            shape.length = tubeLength;
            
            // Configure velocity over lifetime for realistic particle paths
            var velocityOverLifetime = ionizationParticles.velocityOverLifetime;
            velocityOverLifetime.enabled = true;
            velocityOverLifetime.space = ParticleSystemSimulationSpace.Local;
        }
        
        if (sparkEffects != null)
        {
            sparkEmission = sparkEffects.emission;
            
            // Configure spark particle appearance
            var main = sparkEffects.main;
            main.startLifetime = 0.2f;
            main.startSpeed = 5.0f;
            main.startSize = 0.005f;
            main.startColor = Color.white;
            
            // Set up burst emission for instantaneous sparks
            sparkEmission.enabled = false;
            sparkEmission.SetBursts(new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(0.0f, 20)
            });
        }
    }
    
    /// <summary>
    /// Initialize pool of LineRenderer objects for spark effects
    /// </summary>
    private void InitializeSparkPool()
    {
        sparkPool = new Queue<LineRenderer>();
        activeSparkTimers = new Queue<float>();
        
        for (int i = 0; i < maxConcurrentSparks; i++)
        {
            GameObject sparkObj = new GameObject($"Spark_{i}");
            sparkObj.transform.SetParent(transform);
            
            LineRenderer lr = sparkObj.AddComponent<LineRenderer>();
            lr.material = sparkLineTemplate?.material;
            lr.startWidth = 0.002f;
            lr.endWidth = 0.001f;
            lr.positionCount = 2;
            lr.enabled = false;
            lr.useWorldSpace = false;
            
            sparkPool.Enqueue(lr);
        }
    }
    
    /// <summary>
    /// Update voltage value and trigger particle effects accordingly
    /// </summary>
    /// <param name="voltage">Applied voltage in volts</param>
    public void SetVoltage(float voltage)
    {
        currentVoltage = voltage;
        
        if (voltage < voltageThreshold)
        {
            SetParticleSystemsActive(false);
        }
        else
        {
            SetParticleSystemsActive(true);
            UpdateIonizationRate(voltage);
        }
    }
    
    /// <summary>
    /// Enable or disable particle systems based on detector state
    /// </summary>
    private void SetParticleSystemsActive(bool active)
    {
        if (ionizationParticles != null)
        {
            if (active)
                ionizationParticles.Play();
            else
                ionizationParticles.Stop();
        }
    }
    
    /// <summary>
    /// Update ionization rate based on applied voltage
    /// </summary>
    private void UpdateIonizationRate(float voltage)
    {
        float normalizedVoltage = (voltage - voltageThreshold) / (1000f - voltageThreshold);
        float targetRate = Mathf.Lerp(baseIonizationRate, maxIonizationRate, normalizedVoltage);
        
        // Add realistic fluctuations
        float fluctuation = Random.Range(0.8f, 1.2f);
        targetRate *= fluctuation;
        
        // Update particle emission rate
        ionizationEmission.rateOverTime = targetRate;
    }
    
    /// <summary>
    /// Update particle emission and trigger detection events
    /// </summary>
    private void UpdateParticleEmission()
    {
        if (currentVoltage < voltageThreshold) return;
        
        // Calculate probability of ionization event this frame
        float ionizationProbability = CalculateIonizationProbability();
        
        if (Random.value < ionizationProbability)
        {
            TriggerIonizationEvent();
        }
    }
    
    /// <summary>
    /// Calculate probability of ionization event based on current voltage
    /// </summary>
    private float CalculateIonizationProbability()
    {
        // Base rate calculation with voltage dependency
        float baseRate = baseIonizationRate * (1f - Mathf.Exp(-currentVoltage / 150f));
        
        // Convert rate to per-frame probability
        return (baseRate * Time.deltaTime) / 60f; // Normalized for 60fps
    }
    
    /// <summary>
    /// Trigger an ionization event with visual and audio feedback
    /// </summary>
    public void TriggerIonizationEvent()
    {
        // Generate spark visual effect
        CreateSparkEffect();
        
        // Emit burst particles
        if (sparkEffects != null && sparkEffects.isPlaying)
        {
            sparkEffects.Emit(Random.Range(10, 25));
        }
        
        // Notify count rate manager
        if (countRateManager != null)
        {
            countRateManager.RegisterDetection(currentVoltage);
        }
        
        // Trigger audio feedback
        AudioManager audioManager = FindObjectOfType<AudioManager>();
        if (audioManager != null)
        {
            audioManager.PlayDetectionClick();
        }
    }
    
    /// <summary>
    /// Create visual spark effect using LineRenderer
    /// </summary>
    private void CreateSparkEffect()
    {
        if (sparkPool.Count > 0)
        {
            LineRenderer spark = sparkPool.Dequeue();
            
            // Generate random spark path within tube
            Vector3 startPos = GetRandomPointInTube();
            Vector3 endPos = GetRandomPointInTube();
            
            // Bias toward center (cathode) for realistic electron path
            endPos = Vector3.Lerp(endPos, Vector3.zero, 0.7f);
            
            spark.SetPosition(0, startPos);
            spark.SetPosition(1, endPos);
            spark.enabled = true;
            
            // Set spark color based on voltage (energy)
            Color sparkColor = GetSparkColor(currentVoltage);
            spark.material.color = sparkColor;
            
            activeSparkTimers.Enqueue(sparkDuration);
        }
    }
    
    /// <summary>
    /// Generate random point within the detector tube volume
    /// </summary>
    private Vector3 GetRandomPointInTube()
    {
        float angle = Random.Range(0f, 2f * Mathf.PI);
        float radius = Random.Range(0f, tubeRadius * 0.9f);
        float height = Random.Range(-tubeLength * 0.5f, tubeLength * 0.5f);
        
        return new Vector3(
            radius * Mathf.Cos(angle),
            height,
            radius * Mathf.Sin(angle)
        );
    }
    
    /// <summary>
    /// Get spark color based on applied voltage (simulates energy)
    /// </summary>
    private Color GetSparkColor(float voltage)
    {
        float normalizedVoltage = voltage / 1000f;
        
        // Blue at low voltage, white at medium, yellow-white at high
        if (normalizedVoltage < 0.3f)
            return Color.Lerp(Color.blue, Color.cyan, normalizedVoltage * 3.33f);
        else if (normalizedVoltage < 0.7f)
            return Color.Lerp(Color.cyan, Color.white, (normalizedVoltage - 0.3f) * 2.5f);
        else
            return Color.Lerp(Color.white, Color.yellow, (normalizedVoltage - 0.7f) * 3.33f);
    }
    
    /// <summary>
    /// Update active spark timers and recycle expired sparks
    /// </summary>
    private void UpdateSparkTimers()
    {
        int activeSparks = activeSparkTimers.Count;
        
        for (int i = 0; i < activeSparks; i++)
        {
            float timer = activeSparkTimers.Dequeue();
            timer -= Time.deltaTime;
            
            if (timer <= 0f)
            {
                // Recycle spark back to pool
                if (sparkPool.Count < maxConcurrentSparks)
                {
                    // Find and disable the corresponding LineRenderer
                    LineRenderer[] sparks = GetComponentsInChildren<LineRenderer>();
                    foreach (var spark in sparks)
                    {
                        if (spark.enabled)
                        {
                            spark.enabled = false;
                            sparkPool.Enqueue(spark);
                            break;
                        }
                    }
                }
            }
            else
            {
                activeSparkTimers.Enqueue(timer);
            }
        }
    }
    
    /// <summary>
    /// Reset all particle effects and clear active sparks
    /// </summary>
    public void ResetEffects()
    {
        SetParticleSystemsActive(false);
        
        // Clear all active sparks
        while (activeSparkTimers.Count > 0)
        {
            activeSparkTimers.Dequeue();
        }
        
        // Disable all spark LineRenderers
        LineRenderer[] sparks = GetComponentsInChildren<LineRenderer>();
        foreach (var spark in sparks)
        {
            spark.enabled = false;
            if (!sparkPool.Contains(spark))
            {
                sparkPool.Enqueue(spark);
            }
        }
    }
    
    /// <summary>
    /// Get current ionization rate for debugging
    /// </summary>
    public float GetCurrentIonizationRate()
    {
        if (ionizationParticles != null)
            return ionizationEmission.rateOverTime.constant;
        return 0f;
    }
}