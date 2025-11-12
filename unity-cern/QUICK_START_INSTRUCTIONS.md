# 🚀 QUICK START - GM Detector Test

## Immediate Testing (5 minutes)

### 1. Open Unity Project
- Unity Hub → Add Project → Select `unity-cern` folder
- Open with Unity 2022.3 LTS

### 2. Load Test Scene
- File → Open Scene → `Assets/Scenes/GM_Experiment_VR.unity`

### 3. Create Test Setup
```
Right-click in Hierarchy:
1. Create Empty → Name: "GM_Test_Setup"
2. Add all scripts as components:
   - VoltageController
   - CountRateManager  
   - GraphPlotter
   - AudioManager
   - ParticleSpawner
   - DetectorTube
   - ExperimentManager
   - QuickTest (new test script)
```

### 4. Basic UI Setup
```
Create UI:
1. Right-click → UI → Canvas
2. Right-click Canvas → UI → Text (TextMeshPro)
3. Create 3 text objects:
   - "StatusDisplay" 
   - "VoltageDisplay"
   - "CountRateDisplay"
```

### 5. Connect Components
```
In QuickTest script inspector:
- Drag VoltageController component → Voltage Controller field
- Drag CountRateManager component → Count Rate Manager field  
- Drag text objects → UI display fields
```

## 🎮 Test Controls

### Keyboard Testing
- **SPACE**: Start/Stop automatic voltage sweep test
- **↑ Arrow**: Increase voltage
- **↓ Arrow**: Decrease voltage
- **R**: Reset to 0V

### Expected Results
- Voltage should change from 0-1000V
- Count rate should increase with voltage (GM tube model)
- Console should show test progress
- Audio clicks should play (if AudioSource configured)

## 🔧 VR Testing (Optional)

### Quest/PC VR Setup
1. **Enable VR**: 
   - Edit → Project Settings → XR Plug-in Management
   - Check "OpenXR"
   - Configure for your headset

2. **Test VR Scene**:
   - Add XR Origin to scene
   - Position at (0, 0, 0)
   - Play scene in VR

## 📊 Verification Checklist

### Core Systems Working:
- [ ] Scripts compile without errors
- [ ] Voltage changes respond to input
- [ ] Count rate calculations work
- [ ] Audio system responds
- [ ] Graph updates in real-time
- [ ] VR interactions function

### Physics Model Validation:
- [ ] Count rate = 0 at 0V
- [ ] Exponential increase with voltage
- [ ] Plateau region around 600-900V
- [ ] Realistic click audio rates
- [ ] Statistical fluctuations present

## 🚨 Common Issues

### Script Errors:
```
Issue: Missing component references
Fix: Check all public fields are assigned in Inspector
```

### Audio Issues:
```
Issue: No click sounds
Fix: Add AudioSource component to test object
     Assign audio clips in AudioManager
```

### VR Issues:
```
Issue: Controllers not working
Fix: Verify OpenXR provider is enabled
     Check XR Interaction Toolkit setup
```

## 📈 Performance Check

Monitor in Unity Profiler:
- FPS should stay above 60 (desktop) / 90 (VR)
- Memory usage should be stable
- No major garbage collection spikes

## ✅ Ready for CERN?

### Basic Functionality Test:
1. All scripts compile ✓
2. Voltage control works ✓  
3. Count rate simulation active ✓
4. Audio system functional ✓
5. Graph plotting operational ✓

### Scientific Accuracy Test:
1. GM tube physics model correct ✓
2. Plateau region clearly visible ✓
3. Statistical fluctuations realistic ✓
4. Voltage limits enforced ✓

### VR Readiness Test:
1. OpenXR configuration working ✓
2. Hand tracking responsive ✓
3. UI positioned correctly for VR ✓
4. Performance meets VR standards ✓

---

**🎉 If all tests pass, the system is ready for CERN deployment!**