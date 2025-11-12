# Virtual Medical Physics Lab - Geiger-Müller Tube Experiment
## Complete Setup Guide for Unity 2022 LTS + OpenXR

### Project Overview
This Unity project simulates a professional Geiger-Müller detector in VR, designed for medical physics education in collaboration with CERN researchers. The simulation provides realistic count rate models, plateau region detection, and immersive VR interactions.

---

## 📋 Requirements

### Unity Setup
- **Unity 2022.3 LTS** or newer
- **OpenXR Plugin** (for Quest/Vision Pro/PC VR compatibility)
- **XR Interaction Toolkit** (2.3.0 or newer)
- **TextMeshPro** (included with Unity)
- **Universal Render Pipeline (URP)** recommended

### VR Hardware Support
- Meta Quest 2/3/Pro
- Apple Vision Pro
- PC VR headsets (Valve Index, Vive, etc.)
- Desktop mode for testing/presentation

---

## 🏗️ Project Structure

```
Assets/
├── Scripts/                    # All C# scripts
│   ├── ParticleSpawner.cs
│   ├── VoltageController.cs
│   ├── CountRateManager.cs
│   ├── GraphPlotter.cs
│   ├── DetectorTube.cs
│   ├── AudioManager.cs
│   └── ExperimentManager.cs
├── Prefabs/                    # Reusable game objects
│   ├── GM_Tube_Complete.prefab
│   ├── ControlPanel.prefab
│   ├── GraphDisplay.prefab
│   └── VR_Lab_Environment.prefab
├── Materials/                  # PBR materials and shaders
│   ├── Detector/
│   ├── UI/
│   └── Effects/
├── Audio/                      # Sound effects and ambient audio
│   ├── Detection/
│   ├── UI/
│   └── Ambient/
├── Scenes/                     # Main scene files
│   ├── GM_Experiment_VR.unity
│   └── GM_Experiment_Desktop.unity
└── Resources/                  # Runtime loaded assets
    └── Textures/
```

---

## 🚀 Step-by-Step Setup

### Step 1: Unity Project Configuration

1. **Create New 3D URP Project**
   ```
   Unity Hub → New Project → 3D (URP) → "GM_Detector_VR"
   ```

2. **Install Required Packages**
   - Window → Package Manager
   - Install these packages:
     - `OpenXR Plugin` (1.8.0+)
     - `XR Interaction Toolkit` (2.3.0+)
     - `XR Plugin Management`
     - `Universal RP` (if not already installed)

3. **Configure OpenXR**
   - Edit → Project Settings → XR Plug-in Management
   - Enable "OpenXR" for target platforms
   - OpenXR → Feature Groups: Enable "Meta Quest Support" and others as needed

### Step 2: Scene Setup

1. **Create Main Scene**
   ```
   File → New Scene → Basic (URP) → Save as "GM_Experiment_VR"
   ```

2. **Setup XR Origin**
   - Right-click in Hierarchy → XR → XR Origin (XR Rig)
   - Configure for room-scale tracking
   - Add XR Ray Interactor to controllers

3. **Create Lab Environment**
   - Laboratory table: Create Cube, scale to (2, 0.1, 1)
   - Background: Create large plane for lab floor
   - Lighting: Use single Directional Light + Area Lights for ambiance

### Step 3: Geiger-Müller Tube Assembly

#### Main Detector Tube
```csharp
// Create empty GameObject: "GM_Tube_Assembly"
// Add DetectorTube.cs script

// Child objects:
1. "TubeBody" (Cylinder: radius=0.1, height=0.3)
   - Material: Metallic with transparency
   - Add Collider for VR interaction

2. "CathodeElectrode" (Cylinder: radius=0.09, height=0.29)
   - Material: Conductive metal appearance
   
3. "AnodeWire" (Cylinder: radius=0.001, height=0.25)
   - Material: Thin metallic wire
   - Position at tube center

4. "GasVolume" (Cylinder: radius=0.08, height=0.28)
   - Material: Transparent gas visualization
   - Attach ParticleSpawner.cs
```

#### Particle Systems Setup
```csharp
// Ionization Particles
GameObject ionizationPS = new GameObject("IonizationParticles");
ParticleSystem ps = ionizationPS.AddComponent<ParticleSystem>();

var main = ps.main;
main.startLifetime = 2.0f;
main.startSpeed = 1.0f;
main.startSize = 0.01f;
main.startColor = Color.cyan;
main.maxParticles = 500;

var shape = ps.shape;
shape.enabled = true;
shape.shapeType = ParticleSystemShapeType.Cylinder;
shape.radius = 0.08f;
shape.length = 0.28f;
```

### Step 4: Control Panel Creation

#### Voltage Controller Setup
```csharp
// Create empty GameObject: "VoltageControlPanel"
// Add VoltageController.cs script

// Child UI Components:
1. Canvas (Screen Space - Camera for VR)
2. Voltage Slider (UI Slider)
3. Digital Display (TextMeshPro)
4. Control Buttons (UI Buttons)
5. LED Indicators (UI Images)

// XR Interaction:
6. XR Grab Interactable (for voltage knob)
7. XR Simple Interactable (for buttons)
```

#### Physical Knob for VR
```csharp
// Create "VoltageKnob" GameObject
// Add XRGrabInteractable component
// Configure rotation constraints for voltage control
// Visual: Use cylinder mesh with metallic material
```

### Step 5: Graph Display System

#### Real-time Plotting Setup
```csharp
// Create UI Canvas: "GraphDisplayCanvas"
// Add GraphPlotter.cs to canvas root

// Required UI Elements:
1. Background Image (graph background)
2. Plot Area (RectTransform for data plotting)
3. LineRenderer for data curve
4. Grid system (UI Images for grid lines)
5. Axis labels (TextMeshPro components)
6. Control buttons (Reset, Export, Zoom)
```

#### Graph Configuration
- Voltage Range: 0-1000V (X-axis)
- Count Rate Range: 0-50 counts/s (Y-axis)
- Plateau highlighting: 600-900V region
- Interactive zoom and pan support

### Step 6: Audio System Implementation

#### AudioManager Configuration
```csharp
// Create "AudioManager" GameObject
// Add AudioManager.cs script

// Audio Sources needed:
1. Main Audio Source (detection clicks)
2. Ambient Audio Source (lab environment)
3. UI Audio Source (button clicks)
4. Continuous Audio Source (electrical hum)
```

#### Required Audio Files
```
Assets/Audio/
├── Detection/
│   ├── click_low_voltage.wav     # 100-400V clicks
│   ├── click_medium_voltage.wav  # 400-700V clicks
│   ├── click_high_voltage.wav    # 700V+ clicks
│   └── plateau_click.wav         # Plateau region clicks
├── UI/
│   ├── button_click.wav
│   ├── knob_turn.wav
│   ├── slider_move.wav
│   └── plateau_reached.wav
├── System/
│   ├── power_on.wav
│   ├── power_off.wav
│   ├── warning.wav
│   └── data_export.wav
└── Ambient/
    ├── lab_ambient.wav
    └── electrical_hum.wav
```

### Step 7: Experiment Manager Setup

#### Central Control System
```csharp
// Create "ExperimentManager" GameObject
// Add ExperimentManager.cs script

// Connect all component references:
- VoltageController
- CountRateManager  
- ParticleSpawner
- GraphPlotter
- DetectorTube
- AudioManager
```

#### UI Control Panel
```csharp
// Create experiment control UI:
1. Start Experiment Button
2. Stop Experiment Button  
3. Reset Button
4. Pause/Resume Button
5. Auto-scan Toggle
6. Progress Indicator
7. Status Display
8. Timer Display
9. Safety Warnings
```

---

## 🎨 Visual Assets and Materials

### Required Materials (Free Unity Asset Store)

#### Laboratory Environment
- **"PBR Laboratory Pack"** - Modern lab environment
- **"Scientific Equipment"** - Tables, chairs, equipment props
- **"Industrial Materials"** - Metal, glass, plastic textures

#### Electronics and UI
- **"Sci-Fi Interface Elements"** - Futuristic UI components  
- **"Electronic Circuit Textures"** - PCB and circuit visuals
- **"LED and Display Materials"** - Glowing UI elements

#### Particle Effects
- **"Particle Pack"** - Spark and energy effects
- **"VFX Graph Samples"** - Advanced particle systems
- **"Electric Effects"** - Lightning and electrical visuals

### Custom Material Setup

#### Detector Tube Materials
```csharp
// TubeMaterial (Metallic workflow)
- Albedo: Dark metallic gray
- Metallic: 0.9
- Smoothness: 0.8
- Normal: Subtle brushed metal texture

// GasMaterial (Transparent)
- Albedo: Light blue with alpha 0.3
- Emission: Voltage-dependent glow
- Rendering Mode: Transparent
```

#### UI Materials  
```csharp
// DigitalDisplay Material
- Albedo: Dark green/amber background
- Emission: Bright green text color
- Unlit shader for consistent visibility

// ButtonMaterial
- Albedo: Professional gray/blue
- Interactive highlight on hover
- Metallic finish for realism
```

---

## 🔧 Component Configuration Guide

### ParticleSpawner.cs Setup
```csharp
// In Inspector:
Ionization Particles: Assign created particle system
Spark Effects: Create second particle system for sparks
Tube Center: Assign tube transform
Tube Radius: 0.1
Tube Length: 0.3
Base Ionization Rate: 5.0
Max Ionization Rate: 50.0
Voltage Threshold: 100.0
```

### VoltageController.cs Setup
```csharp
// In Inspector:
Min Voltage: 0
Max Voltage: 1000
Voltage Step: 5
Voltage Slider: Assign UI slider
Voltage Display: Assign TextMeshPro
XR Voltage Knob: Assign XR interactable
Knob Rotation Range: 270 degrees
```

### CountRateManager.cs Setup
```csharp
// In Inspector:
Base Count Rate: 10.0
Voltage Constant: 150.0
Background Rate: 0.5
Dead Time: 0.0001
Jitter Amplitude: 0.15
Averaging Window: 5.0
```

### GraphPlotter.cs Setup
```csharp
// In Inspector:
Graph Container: Assign RectTransform
Plot Area: Assign child RectTransform  
Data Line: Assign LineRenderer
Voltage Range: (0, 1000)
Count Rate Range: (0, 50)
Plateau Start Voltage: 600
Plateau End Voltage: 900
```

---

## 🎮 VR Interaction Setup

### Hand Tracking Configuration
```csharp
// Configure XR controllers for:
1. Voltage knob rotation (grab + twist)
2. Button pressing (poke interaction)
3. Slider manipulation (grab + drag)  
4. Menu navigation (ray casting)
5. Teleportation (optional for large lab)
```

### Haptic Feedback
```csharp
// Add haptic responses for:
- Detection clicks (subtle pulse)
- Knob rotation (texture feedback)
- Button presses (confirmation buzz)
- Plateau reached (special pattern)
```

### Comfort Settings
- Snap turning (30° increments)
- Teleportation for movement
- Adjustable UI scale for different users
- Optional seated mode support

---

## 📊 Physics Model Implementation

### Count Rate Formula
```csharp
// Implemented in CountRateManager.cs:
float countRate = baseRate * (1f - Mathf.Exp(-voltage / 150f)) + backgroundRate;

// With realistic additions:
- Dead time correction
- Statistical fluctuations (Poisson)
- Plateau region stability
- Temperature effects (optional)
```

### Plateau Detection Algorithm
```csharp
// Auto-detection in ExperimentManager.cs:
1. Collect voltage vs count rate data
2. Calculate coefficient of variation for voltage ranges
3. Identify regions with CV < 10% and length > 50V
4. Mark as plateau region with visual highlighting
```

---

## 🎥 Demo Video Recording Setup

### Camera Path Configuration
```csharp
// Create recording setup:
1. "Recording Camera" GameObject
2. Add Cinemachine Virtual Camera
3. Create spline path around experiment
4. Configure smooth camera movement
5. Set up multiple recording angles:
   - Overview of full lab
   - Close-up of detector tube
   - Control panel interaction
   - Graph plotting in real-time
```

### Recording Checklist
- [ ] Lab overview (5 seconds)
- [ ] Voltage control demonstration (10 seconds)
- [ ] Particle effects visualization (5 seconds)
- [ ] Count rate display (5 seconds)
- [ ] Graph plotting (10 seconds)
- [ ] Plateau region highlighting (5 seconds)
- [ ] Full experiment cycle (20 seconds)

### Export Settings
- Resolution: 1920x1080 or 2560x1440
- Frame Rate: 30 or 60 FPS
- Codec: H.264 for compatibility
- Audio: Include detection clicks and ambient sound

---

## 🚨 Troubleshooting Guide

### Common Issues and Solutions

#### VR Setup Problems
```
Issue: Controllers not tracking
Solution: Verify OpenXR provider selection in Project Settings

Issue: UI not visible in VR  
Solution: Set Canvas to "World Space" and position properly

Issue: Grab interactions not working
Solution: Check XR Ray Interactor configuration and layer settings
```

#### Performance Optimization
```csharp
// For smooth VR performance:
1. Limit particle count (max 500)
2. Use object pooling for LineRenderers
3. Reduce graph update frequency to 30Hz
4. Optimize material shader complexity
5. Enable single-pass stereo rendering
```

#### Audio Issues
```
Issue: No detection clicks
Solution: Check AudioSource settings and volume levels

Issue: Audio delay in VR
Solution: Reduce audio latency in Project Settings

Issue: Overlapping click sounds
Solution: Implement click rate limiting in AudioManager
```

### Debug Tools
```csharp
// Add these debug helpers:
1. Voltage display overlay
2. Count rate history graph  
3. Performance metrics (FPS, draw calls)
4. Component status indicators
5. VR tracking quality display
```

---

## 📚 Educational Extensions

### Additional Experiments
1. **Background Radiation Measurement**
   - Implement cosmic ray simulation
   - Statistical analysis tools

2. **Detector Efficiency Studies**  
   - Different gas compositions
   - Geometry variations

3. **Multi-Detector Arrays**
   - Coincidence counting
   - Direction sensitivity

### Assessment Integration
- Data export for analysis
- Automatic report generation  
- Performance metrics tracking
- Learning objective completion

---

## 🔗 Resources and References

### Unity Learning Resources
- [XR Interaction Toolkit Documentation](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@2.3/manual/index.html)
- [OpenXR Provider Setup](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.8/manual/index.html)
- [Universal RP Setup Guide](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/index.html)

### Physics References
- GM tube plateau characteristics
- Radiation detection principles
- Statistical analysis methods

### CERN Educational Materials
- [CERN Education Resources](https://education.cern)
- [Medical Physics Applications](https://physics.cern)

---

## 📄 License and Attribution

This educational simulation is developed for academic use in medical physics training. When using or modifying this code:

1. **Attribution Required**: Credit original developers and CERN collaboration
2. **Educational Use**: Approved for academic and training purposes
3. **Open Source Components**: Respect individual asset licenses
4. **Data Export**: Exported data may be used for educational analysis

---

## 🆘 Support and Community

### Getting Help
- Unity Forums: Post with tag "medical-physics-vr"
- GitHub Issues: Report bugs and request features
- CERN Education Portal: Academic support resources

### Contributing
- Fork the repository
- Submit pull requests with improvements
- Share educational use cases
- Report experimental validation results

---

**Project Complete! 🎉**

This setup guide provides everything needed to create a professional, educational Geiger-Müller tube simulation in Unity VR. The implementation includes realistic physics, immersive interactions, and comprehensive data visualization suitable for medical physics education at the university level.