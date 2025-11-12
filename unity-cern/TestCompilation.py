#!/usr/bin/env python3
"""
Unity C# Script Validation Tool
Checks for common Unity API usage, syntax patterns, and dependencies
"""
import os
import re

def analyze_unity_script(filepath):
    """Analyze a Unity C# script for common patterns and issues"""
    issues = []
    good_patterns = []
    
    with open(filepath, 'r', encoding='utf-8') as f:
        content = f.read()
        lines = content.split('\n')
    
    # Check using statements
    using_statements = [line.strip() for line in lines if line.strip().startswith('using ')]
    
    # Required Unity namespaces
    required_unity_namespaces = ['UnityEngine']
    found_namespaces = []
    
    for using in using_statements:
        if 'UnityEngine' in using:
            found_namespaces.append('UnityEngine')
        if 'TMPro' in using:
            found_namespaces.append('TextMeshPro')
        if 'XR' in using:
            found_namespaces.append('XR')
    
    # Check class structure
    class_matches = re.findall(r'public class (\w+)\s*:\s*(\w+)', content)
    if class_matches:
        class_name, base_class = class_matches[0]
        if base_class == 'MonoBehaviour':
            good_patterns.append(f"✓ MonoBehaviour class: {class_name}")
        else:
            issues.append(f"⚠ Unusual base class: {base_class}")
    
    # Check Unity-specific patterns
    serialized_fields = len(re.findall(r'\[SerializeField\]', content))
    if serialized_fields > 0:
        good_patterns.append(f"✓ SerializeField usage: {serialized_fields} fields")
    
    # Check Unity lifecycle methods
    unity_methods = ['Awake', 'Start', 'Update', 'OnDestroy']
    found_methods = []
    for method in unity_methods:
        if f'void {method}(' in content or f'private void {method}(' in content:
            found_methods.append(method)
    
    if found_methods:
        good_patterns.append(f"✓ Unity lifecycle methods: {', '.join(found_methods)}")
    
    # Check for common Unity APIs
    unity_apis = ['Transform', 'GameObject', 'Component', 'Renderer', 'AudioSource', 'ParticleSystem']
    found_apis = []
    for api in unity_apis:
        if api in content:
            found_apis.append(api)
    
    if found_apis:
        good_patterns.append(f"✓ Unity APIs used: {', '.join(found_apis[:5])}...")
    
    # Check for potential syntax issues
    if content.count('{') != content.count('}'):
        issues.append("⚠ Mismatched braces")
    
    # Check for incomplete statements
    if '// TODO' in content or 'TODO:' in content:
        issues.append("⚠ Contains TODO comments")
    
    # Check for proper XML documentation
    xml_docs = len(re.findall(r'/// <summary>', content))
    if xml_docs > 0:
        good_patterns.append(f"✓ XML documentation: {xml_docs} documented methods")
    
    # Check for XR/VR specific APIs
    xr_patterns = ['XRGrabInteractable', 'XRBaseControllerInteractor', 'OpenXR']
    found_xr = [pattern for pattern in xr_patterns if pattern in content]
    if found_xr:
        good_patterns.append(f"✓ VR/XR APIs: {', '.join(found_xr)}")
    
    return issues, good_patterns, found_namespaces

def main():
    scripts_dir = 'Assets/Scripts'
    total_issues = 0
    total_good = 0
    
    print("🔬 Unity Geiger-Müller Detector VR - Script Analysis")
    print("=" * 60)
    
    for script_file in os.listdir(scripts_dir):
        if script_file.endswith('.cs'):
            filepath = os.path.join(scripts_dir, script_file)
            print(f"\n📄 Analyzing: {script_file}")
            print("-" * 40)
            
            issues, good_patterns, namespaces = analyze_unity_script(filepath)
            
            # File size check
            file_size = os.path.getsize(filepath)
            print(f"📊 Size: {file_size} bytes ({len(open(filepath).readlines())} lines)")
            
            if namespaces:
                print(f"📦 Namespaces: {', '.join(namespaces)}")
            
            if good_patterns:
                for pattern in good_patterns:
                    print(pattern)
                    total_good += 1
            
            if issues:
                for issue in issues:
                    print(issue)
                    total_issues += 1
            else:
                print("✅ No obvious issues detected")
    
    print(f"\n📈 SUMMARY")
    print("=" * 60)
    print(f"✅ Good patterns found: {total_good}")
    print(f"⚠️  Potential issues: {total_issues}")
    
    if total_issues == 0:
        print("🎉 All scripts appear to be well-structured Unity C# code!")
        return True
    else:
        print("⚠️  Some issues detected - may need Unity editor for proper compilation")
        return False

if __name__ == '__main__':
    main()