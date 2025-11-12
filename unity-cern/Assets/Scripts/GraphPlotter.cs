using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Real-time graph plotter for voltage vs count rate curves.
/// Highlights plateau region and provides interactive graph features.
/// </summary>
public class GraphPlotter : MonoBehaviour
{
    [Header("Graph Canvas")]
    [SerializeField] private RectTransform graphContainer;
    [SerializeField] private Image graphBackground;
    [SerializeField] private RectTransform plotArea;
    
    [Header("Graph Settings")]
    [SerializeField] private Vector2 voltageRange = new Vector2(0f, 1000f);
    [SerializeField] private Vector2 countRateRange = new Vector2(0f, 50f);
    [SerializeField] private bool autoScaleY = true;
    [SerializeField] private float autoScaleMargin = 0.1f;
    
    [Header("Visual Elements")]
    [SerializeField] private LineRenderer dataLine;
    [SerializeField] private LineRenderer plateauHighlight;
    [SerializeField] private Color dataLineColor = Color.cyan;
    [SerializeField] private Color plateauColor = Color.yellow;
    [SerializeField] private float lineWidth = 2f;
    [SerializeField] private int maxDataPoints = 1000;
    
    [Header("Grid System")]
    [SerializeField] private GameObject gridLinePrefab;
    [SerializeField] private Color gridColor = Color.gray;
    [SerializeField] private int voltageGridLines = 10;
    [SerializeField] private int countRateGridLines = 5;
    [SerializeField] private bool showGrid = true;
    
    [Header("Axis Labels")]
    [SerializeField] private TextMeshProUGUI xAxisLabel;
    [SerializeField] private TextMeshProUGUI yAxisLabel;
    [SerializeField] private Transform xAxisTickContainer;
    [SerializeField] private Transform yAxisTickContainer;
    [SerializeField] private GameObject axisTickPrefab;
    [SerializeField] private Font axisFont;
    
    [Header("Plateau Region")]
    [SerializeField] private float plateauStartVoltage = 600f;
    [SerializeField] private float plateauEndVoltage = 900f;
    [SerializeField] private Image plateauRegionOverlay;
    [SerializeField] private Color plateauOverlayColor = new Color(1f, 1f, 0f, 0.2f);
    
    [Header("Interactive Features")]
    [SerializeField] private RectTransform cursorLine;
    [SerializeField] private TextMeshProUGUI cursorValueDisplay;
    [SerializeField] private Button resetZoomButton;
    [SerializeField] private Button exportDataButton;
    [SerializeField] private Toggle showPlateauToggle;
    
    // Data storage
    private List<Vector2> dataPoints;
    private List<GameObject> gridLines;
    private List<GameObject> xAxisTicks;
    private List<GameObject> yAxisTicks;
    
    // Graph state
    private Vector2 currentVoltageRange;
    private Vector2 currentCountRateRange;
    private bool plateauHighlightVisible = true;
    private Camera graphCamera;
    
    // Interactive features
    private bool isDragging = false;
    private Vector2 lastMousePosition;
    
    private void Awake()
    {
        InitializeGraph();
        InitializeDataStructures();
        SetupEventListeners();
    }
    
    private void Start()
    {
        CreateGrid();
        CreateAxisLabels();
        UpdatePlateauRegion();
        ResetZoom();
    }
    
    private void Update()
    {
        HandleInput();
    }
    
    /// <summary>
    /// Initialize graph components and settings
    /// </summary>
    private void InitializeGraph()
    {
        currentVoltageRange = voltageRange;
        currentCountRateRange = countRateRange;
        
        // Setup data line renderer
        if (dataLine != null)
        {
            dataLine.material = new Material(Shader.Find("Sprites/Default"));
            dataLine.color = dataLineColor;
            dataLine.startWidth = lineWidth * 0.001f;
            dataLine.endWidth = lineWidth * 0.001f;
            dataLine.positionCount = 0;
            dataLine.useWorldSpace = false;
        }
        
        // Setup plateau highlight line
        if (plateauHighlight != null)
        {
            plateauHighlight.material = new Material(Shader.Find("Sprites/Default"));
            plateauHighlight.color = plateauColor;
            plateauHighlight.startWidth = lineWidth * 0.002f;
            plateauHighlight.endWidth = lineWidth * 0.002f;
            plateauHighlight.positionCount = 0;
            plateauHighlight.useWorldSpace = false;
        }
        
        // Find graph camera
        graphCamera = Camera.main;
    }
    
    /// <summary>
    /// Initialize data storage structures
    /// </summary>
    private void InitializeDataStructures()
    {
        dataPoints = new List<Vector2>();
        gridLines = new List<GameObject>();
        xAxisTicks = new List<GameObject>();
        yAxisTicks = new List<GameObject>();
    }
    
    /// <summary>
    /// Setup UI event listeners
    /// </summary>
    private void SetupEventListeners()
    {
        if (resetZoomButton != null)
            resetZoomButton.onClick.AddListener(ResetZoom);
        
        if (exportDataButton != null)
            exportDataButton.onClick.AddListener(ExportData);
        
        if (showPlateauToggle != null)
        {
            showPlateauToggle.isOn = plateauHighlightVisible;
            showPlateauToggle.onValueChanged.AddListener(SetPlateauHighlightVisible);
        }
    }
    
    /// <summary>
    /// Add a new data point to the graph
    /// </summary>
    /// <param name="voltage">Voltage value</param>
    /// <param name="countRate">Count rate value</param>
    public void AddDataPoint(float voltage, float countRate)
    {
        Vector2 newPoint = new Vector2(voltage, countRate);
        
        // Check if this point should replace an existing point (same voltage)
        bool pointReplaced = false;
        for (int i = dataPoints.Count - 1; i >= 0; i--)
        {
            if (Mathf.Abs(dataPoints[i].x - voltage) < 1f) // Within 1V tolerance
            {
                dataPoints[i] = newPoint;
                pointReplaced = true;
                break;
            }
        }
        
        if (!pointReplaced)
        {
            dataPoints.Add(newPoint);
        }
        
        // Limit data points to prevent memory issues
        while (dataPoints.Count > maxDataPoints)
        {
            dataPoints.RemoveAt(0);
        }
        
        // Sort points by voltage for proper line rendering
        dataPoints.Sort((a, b) => a.x.CompareTo(b.x));
        
        // Auto-scale if enabled
        if (autoScaleY)
        {
            AutoScaleYAxis();
        }
        
        // Update the graph display
        UpdateGraphDisplay();
    }
    
    /// <summary>
    /// Update the visual representation of the graph
    /// </summary>
    private void UpdateGraphDisplay()
    {
        UpdateDataLine();
        UpdatePlateauHighlight();
    }
    
    /// <summary>
    /// Update the main data line
    /// </summary>
    private void UpdateDataLine()
    {
        if (dataLine == null || dataPoints.Count == 0) return;
        
        dataLine.positionCount = dataPoints.Count;
        
        for (int i = 0; i < dataPoints.Count; i++)
        {
            Vector3 screenPos = DataPointToScreenPosition(dataPoints[i]);
            dataLine.SetPosition(i, screenPos);
        }
    }
    
    /// <summary>
    /// Update plateau region highlight
    /// </summary>
    private void UpdatePlateauHighlight()
    {
        if (plateauHighlight == null || !plateauHighlightVisible) 
        {
            if (plateauHighlight != null)
                plateauHighlight.positionCount = 0;
            return;
        }
        
        // Find data points within plateau region
        var plateauPoints = dataPoints.Where(p => p.x >= plateauStartVoltage && p.x <= plateauEndVoltage).ToList();
        
        if (plateauPoints.Count < 2)
        {
            plateauHighlight.positionCount = 0;
            return;
        }
        
        plateauHighlight.positionCount = plateauPoints.Count;
        
        for (int i = 0; i < plateauPoints.Count; i++)
        {
            Vector3 screenPos = DataPointToScreenPosition(plateauPoints[i]);
            plateauHighlight.SetPosition(i, screenPos);
        }
    }
    
    /// <summary>
    /// Convert data point to screen position within the plot area
    /// </summary>
    private Vector3 DataPointToScreenPosition(Vector2 dataPoint)
    {
        if (plotArea == null) return Vector3.zero;
        
        // Normalize data point to [0,1] range
        float normalizedX = Mathf.InverseLerp(currentVoltageRange.x, currentVoltageRange.y, dataPoint.x);
        float normalizedY = Mathf.InverseLerp(currentCountRateRange.x, currentCountRateRange.y, dataPoint.y);
        
        // Convert to plot area coordinates
        Rect plotRect = plotArea.rect;
        float screenX = Mathf.Lerp(plotRect.xMin, plotRect.xMax, normalizedX);
        float screenY = Mathf.Lerp(plotRect.yMin, plotRect.yMax, normalizedY);
        
        return new Vector3(screenX, screenY, 0f);
    }
    
    /// <summary>
    /// Auto-scale Y-axis based on current data
    /// </summary>
    private void AutoScaleYAxis()
    {
        if (dataPoints.Count == 0) return;
        
        float minRate = dataPoints.Min(p => p.y);
        float maxRate = dataPoints.Max(p => p.y);
        
        float margin = (maxRate - minRate) * autoScaleMargin;
        
        currentCountRateRange.x = Mathf.Max(0f, minRate - margin);
        currentCountRateRange.y = maxRate + margin;
        
        UpdateGrid();
        UpdateAxisLabels();
    }
    
    /// <summary>
    /// Create grid lines for the graph
    /// </summary>
    private void CreateGrid()
    {
        if (!showGrid || gridLinePrefab == null || plotArea == null) return;
        
        ClearGrid();
        
        Rect plotRect = plotArea.rect;
        
        // Vertical grid lines (voltage)
        for (int i = 0; i <= voltageGridLines; i++)
        {
            float t = (float)i / voltageGridLines;
            float x = Mathf.Lerp(plotRect.xMin, plotRect.xMax, t);
            
            GameObject gridLine = Instantiate(gridLinePrefab, plotArea);
            RectTransform rt = gridLine.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(1f, plotRect.height);
            
            Image img = gridLine.GetComponent<Image>();
            if (img != null) img.color = gridColor;
            
            gridLines.Add(gridLine);
        }
        
        // Horizontal grid lines (count rate)
        for (int i = 0; i <= countRateGridLines; i++)
        {
            float t = (float)i / countRateGridLines;
            float y = Mathf.Lerp(plotRect.yMin, plotRect.yMax, t);
            
            GameObject gridLine = Instantiate(gridLinePrefab, plotArea);
            RectTransform rt = gridLine.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(plotRect.width, 1f);
            
            Image img = gridLine.GetComponent<Image>();
            if (img != null) img.color = gridColor;
            
            gridLines.Add(gridLine);
        }
    }
    
    /// <summary>
    /// Update existing grid lines
    /// </summary>
    private void UpdateGrid()
    {
        CreateGrid(); // Recreate for simplicity
    }
    
    /// <summary>
    /// Clear all grid lines
    /// </summary>
    private void ClearGrid()
    {
        foreach (GameObject gridLine in gridLines)
        {
            if (gridLine != null)
                DestroyImmediate(gridLine);
        }
        gridLines.Clear();
    }
    
    /// <summary>
    /// Create axis labels and tick marks
    /// </summary>
    private void CreateAxisLabels()
    {
        // Set main axis labels
        if (xAxisLabel != null)
            xAxisLabel.text = "Voltage (V)";
        
        if (yAxisLabel != null)
            yAxisLabel.text = "Count Rate (counts/s)";
        
        CreateAxisTicks();
    }
    
    /// <summary>
    /// Create axis tick marks and labels
    /// </summary>
    private void CreateAxisTicks()
    {
        if (axisTickPrefab == null) return;
        
        ClearAxisTicks();
        
        // X-axis ticks (voltage)
        if (xAxisTickContainer != null)
        {
            for (int i = 0; i <= voltageGridLines; i++)
            {
                float t = (float)i / voltageGridLines;
                float voltage = Mathf.Lerp(currentVoltageRange.x, currentVoltageRange.y, t);
                
                GameObject tick = Instantiate(axisTickPrefab, xAxisTickContainer);
                TextMeshProUGUI tickLabel = tick.GetComponent<TextMeshProUGUI>();
                if (tickLabel != null)
                {
                    tickLabel.text = voltage.ToString("F0");
                    tickLabel.fontSize = 8f;
                }
                
                RectTransform rt = tick.GetComponent<RectTransform>();
                if (rt != null && plotArea != null)
                {
                    float x = Mathf.Lerp(plotArea.rect.xMin, plotArea.rect.xMax, t);
                    rt.anchoredPosition = new Vector2(x, 0f);
                }
                
                xAxisTicks.Add(tick);
            }
        }
        
        // Y-axis ticks (count rate)
        if (yAxisTickContainer != null)
        {
            for (int i = 0; i <= countRateGridLines; i++)
            {
                float t = (float)i / countRateGridLines;
                float countRate = Mathf.Lerp(currentCountRateRange.x, currentCountRateRange.y, t);
                
                GameObject tick = Instantiate(axisTickPrefab, yAxisTickContainer);
                TextMeshProUGUI tickLabel = tick.GetComponent<TextMeshProUGUI>();
                if (tickLabel != null)
                {
                    tickLabel.text = countRate.ToString("F1");
                    tickLabel.fontSize = 8f;
                }
                
                RectTransform rt = tick.GetComponent<RectTransform>();
                if (rt != null && plotArea != null)
                {
                    float y = Mathf.Lerp(plotArea.rect.yMin, plotArea.rect.yMax, t);
                    rt.anchoredPosition = new Vector2(0f, y);
                }
                
                yAxisTicks.Add(tick);
            }
        }
    }
    
    /// <summary>
    /// Update axis labels and ticks
    /// </summary>
    private void UpdateAxisLabels()
    {
        CreateAxisTicks(); // Recreate for simplicity
    }
    
    /// <summary>
    /// Clear axis tick marks
    /// </summary>
    private void ClearAxisTicks()
    {
        foreach (GameObject tick in xAxisTicks)
        {
            if (tick != null)
                DestroyImmediate(tick);
        }
        xAxisTicks.Clear();
        
        foreach (GameObject tick in yAxisTicks)
        {
            if (tick != null)
                DestroyImmediate(tick);
        }
        yAxisTicks.Clear();
    }
    
    /// <summary>
    /// Update plateau region visual overlay
    /// </summary>
    private void UpdatePlateauRegion()
    {
        if (plateauRegionOverlay == null || plotArea == null) return;
        
        Rect plotRect = plotArea.rect;
        
        // Calculate plateau region screen coordinates
        float startX = Mathf.InverseLerp(currentVoltageRange.x, currentVoltageRange.y, plateauStartVoltage);
        float endX = Mathf.InverseLerp(currentVoltageRange.x, currentVoltageRange.y, plateauEndVoltage);
        
        startX = Mathf.Lerp(plotRect.xMin, plotRect.xMax, startX);
        endX = Mathf.Lerp(plotRect.xMin, plotRect.xMax, endX);
        
        RectTransform overlayRT = plateauRegionOverlay.GetComponent<RectTransform>();
        overlayRT.anchoredPosition = new Vector2((startX + endX) * 0.5f, plotRect.center.y);
        overlayRT.sizeDelta = new Vector2(endX - startX, plotRect.height);
        
        plateauRegionOverlay.color = plateauOverlayColor;
    }
    
    /// <summary>
    /// Handle mouse/touch input for interaction
    /// </summary>
    private void HandleInput()
    {
        if (plotArea == null) return;
        
        Vector2 mousePos = Input.mousePosition;
        
        // Handle zoom with scroll wheel
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0f && IsMouseOverPlotArea())
        {
            ZoomGraph(scroll * 0.1f, mousePos);
        }
        
        // Handle pan with mouse drag
        if (Input.GetMouseButtonDown(0) && IsMouseOverPlotArea())
        {
            isDragging = true;
            lastMousePosition = mousePos;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }
        else if (isDragging && Input.GetMouseButton(0))
        {
            Vector2 deltaPos = mousePos - lastMousePosition;
            PanGraph(deltaPos);
            lastMousePosition = mousePos;
        }
    }
    
    /// <summary>
    /// Check if mouse is over the plot area
    /// </summary>
    private bool IsMouseOverPlotArea()
    {
        if (plotArea == null) return false;
        
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            plotArea, Input.mousePosition, graphCamera, out localPoint);
        
        return plotArea.rect.Contains(localPoint);
    }
    
    /// <summary>
    /// Zoom the graph around a point
    /// </summary>
    private void ZoomGraph(float zoomFactor, Vector2 zoomCenter)
    {
        // Implementation for zooming would go here
        // For simplicity, just scale the ranges uniformly
        float voltageRange = currentVoltageRange.y - currentVoltageRange.x;
        float countRateRange = currentCountRateRange.y - currentCountRateRange.x;
        
        voltageRange *= (1f - zoomFactor);
        countRateRange *= (1f - zoomFactor);
        
        // Clamp to reasonable limits
        voltageRange = Mathf.Clamp(voltageRange, 10f, 2000f);
        countRateRange = Mathf.Clamp(countRateRange, 1f, 200f);
        
        float voltageCenter = (currentVoltageRange.x + currentVoltageRange.y) * 0.5f;
        float countRateCenter = (currentCountRateRange.x + currentCountRateRange.y) * 0.5f;
        
        currentVoltageRange = new Vector2(
            voltageCenter - voltageRange * 0.5f,
            voltageCenter + voltageRange * 0.5f
        );
        
        currentCountRateRange = new Vector2(
            countRateCenter - countRateRange * 0.5f,
            countRateCenter + countRateRange * 0.5f
        );
        
        UpdateGraphDisplay();
        UpdateGrid();
        UpdateAxisLabels();
        UpdatePlateauRegion();
    }
    
    /// <summary>
    /// Pan the graph view
    /// </summary>
    private void PanGraph(Vector2 deltaPos)
    {
        // Convert screen delta to data delta
        float voltageRange = currentVoltageRange.y - currentVoltageRange.x;
        float countRateRange = currentCountRateRange.y - currentCountRateRange.x;
        
        Vector2 dataDelta = new Vector2(
            -deltaPos.x / Screen.width * voltageRange,
            -deltaPos.y / Screen.height * countRateRange
        );
        
        currentVoltageRange += new Vector2(dataDelta.x, dataDelta.x);
        currentCountRateRange += new Vector2(dataDelta.y, dataDelta.y);
        
        UpdateGraphDisplay();
        UpdateGrid();
        UpdateAxisLabels();
        UpdatePlateauRegion();
    }
    
    /// <summary>
    /// Reset zoom to show all data
    /// </summary>
    public void ResetZoom()
    {
        currentVoltageRange = voltageRange;
        
        if (autoScaleY && dataPoints.Count > 0)
        {
            AutoScaleYAxis();
        }
        else
        {
            currentCountRateRange = countRateRange;
        }
        
        UpdateGraphDisplay();
        UpdateGrid();
        UpdateAxisLabels();
        UpdatePlateauRegion();
    }
    
    /// <summary>
    /// Clear all data points from the graph
    /// </summary>
    public void ClearGraph()
    {
        dataPoints.Clear();
        
        if (dataLine != null)
            dataLine.positionCount = 0;
        
        if (plateauHighlight != null)
            plateauHighlight.positionCount = 0;
    }
    
    /// <summary>
    /// Toggle plateau region highlight visibility
    /// </summary>
    public void SetPlateauHighlightVisible(bool visible)
    {
        plateauHighlightVisible = visible;
        
        if (plateauRegionOverlay != null)
            plateauRegionOverlay.gameObject.SetActive(visible);
        
        UpdatePlateauHighlight();
    }
    
    /// <summary>
    /// Export graph data to CSV format
    /// </summary>
    public void ExportData()
    {
        if (dataPoints.Count == 0)
        {
            Debug.LogWarning("No data to export!");
            return;
        }
        
        string csv = "Voltage (V),Count Rate (counts/s)\n";
        foreach (Vector2 point in dataPoints)
        {
            csv += $"{point.x:F1},{point.y:F2}\n";
        }
        
        // In a real implementation, you would save this to a file
        Debug.Log("Exported data:\n" + csv);
        
        // Copy to clipboard if available
        GUIUtility.systemCopyBuffer = csv;
    }
    
    /// <summary>
    /// Get current data points for analysis
    /// </summary>
    public List<Vector2> GetDataPoints()
    {
        return new List<Vector2>(dataPoints);
    }
    
    /// <summary>
    /// Set graph ranges manually
    /// </summary>
    public void SetGraphRanges(Vector2 newVoltageRange, Vector2 newCountRateRange)
    {
        currentVoltageRange = newVoltageRange;
        currentCountRateRange = newCountRateRange;
        
        UpdateGraphDisplay();
        UpdateGrid();
        UpdateAxisLabels();
        UpdatePlateauRegion();
    }
}