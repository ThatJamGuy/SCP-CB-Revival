#if UNITY_6000_7_OR_NEWER
#pragma warning disable UAL0010
#pragma warning disable UAL0013
#endif

using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;

[CustomEditor(typeof(BakeryLightmapGroup))]
[CanEditMultipleObjects]
public class ftLMGroupInspector : UnityEditor.Editor
{
    SerializedProperty ftraceResolution;
    SerializedProperty ftraceMode;
    SerializedProperty ftraceRenderMode;
    SerializedProperty ftraceRenderDirMode;
    SerializedProperty ftraceAtlasPacker;
    SerializedProperty ftraceHoleFilling;
    SerializedProperty ftraceBitmask;
    SerializedProperty ftraceThickness;
    SerializedProperty ftraceSSS;
    SerializedProperty ftraceSSSSamples;
    SerializedProperty ftraceSSSDensity;
    SerializedProperty ftraceSSSColor;
    SerializedProperty ftraceFakeShadowBias;
    SerializedProperty ftraceTransparentSelfShadow;
    SerializedProperty ftraceFlipNormal;
    SerializedProperty ftraceSSSScale;
    SerializedProperty ftraceAutoResolution;
    SerializedProperty ftraceVertexSamplingDensity;
    SerializedProperty ftraceDisableFixPos;
    SerializedProperty ftraceCausticMode;
    SerializedProperty ftraceCausticModeTwoPass;
    //SerializedProperty ftraceForceBakeWithNormalMaps;

    static string[] selStrings = new string[] {"0","1","2","3","4","5","6","7","8","9","10","11","12","13","14","15","16",
                                                "17","18","19","20","21","22","23","24","25","26","27","28","29","30"};//,"31"};

    void OnEnable()
    {
        ftraceResolution = serializedObject.FindProperty("resolution");
        ftraceMode = serializedObject.FindProperty("mode");
        ftraceRenderMode = serializedObject.FindProperty("renderMode");
        ftraceRenderDirMode = serializedObject.FindProperty("renderDirMode");
        ftraceAtlasPacker = serializedObject.FindProperty("atlasPacker");
        ftraceHoleFilling = serializedObject.FindProperty("holeFilling");
        ftraceBitmask = serializedObject.FindProperty("bitmask");
        //ftraceThickness = serializedObject.FindProperty("aoIsThickness");
        ftraceSSS = serializedObject.FindProperty("computeSSS");
        ftraceSSSSamples = serializedObject.FindProperty("sssSamples");
        ftraceSSSDensity = serializedObject.FindProperty("sssDensity");
        ftraceSSSColor = serializedObject.FindProperty("sssColor");
        ftraceSSSScale = serializedObject.FindProperty("sssScale");
        ftraceFakeShadowBias = serializedObject.FindProperty("fakeShadowBias");
        ftraceTransparentSelfShadow = serializedObject.FindProperty("transparentSelfShadow");
        ftraceFlipNormal = serializedObject.FindProperty("flipNormal");
        ftraceAutoResolution = serializedObject.FindProperty("autoResolution");
        ftraceVertexSamplingDensity = serializedObject.FindProperty("vertexSamplingDensity");
        ftraceDisableFixPos = serializedObject.FindProperty("disableFixPos");
        ftraceCausticMode = serializedObject.FindProperty("causticMode");
        ftraceCausticModeTwoPass = serializedObject.FindProperty("causticModeTwoPass");
        //ftraceForceBakeWithNormalMaps = serializedObject.FindProperty("forceBakeWithNormalMaps");
    }

    public override void OnInspectorGUI() {
        serializedObject.Update();

        EditorGUILayout.LabelField("Bakery lightmap group parameters");
        EditorGUILayout.Space();

        if (ftraceMode.intValue != 2)
        {
            EditorGUILayout.PropertyField(ftraceAutoResolution, new GUIContent("Auto resolution", "Use Texels Per Unit to determine closest power-of-two resolution."));
            if (!ftraceAutoResolution.boolValue)
            {
                EditorGUI.BeginChangeCheck();
                EditorGUI.showMixedValue = ftraceResolution.hasMultipleDifferentValues;
                int res2 = (int)Mathf.ClosestPowerOfTwo(EditorGUILayout.IntSlider("Resolution", ftraceResolution.intValue, 1, 8192));
                var changedRes = EditorGUI.EndChangeCheck();
                if (changedRes)
                {
                    ftraceResolution.intValue = res2;
                    EditorUtility.SetDirty(target);
                }
            }
        }

        EditorGUILayout.PropertyField(ftraceMode, new GUIContent("Packing mode", "Determines how lightmaps are packed. In Simple mode they are not packed, and all objects sharing this group are drawn on top of each other. This is desired in case they were all unwrapped together and do not overlap. If UVs of different objects overlap, choose PackAtlas to arrange their lightmaps together into a single packed atlas."));

        if (ftraceMode.intValue == (int)BakeryLightmapGroup.ftLMGroupMode.Vertex)
        {
            EditorGUILayout.PropertyField(ftraceVertexSamplingDensity, new GUIContent("Vertex sampling density", "If > 0, computes multiple points on triangles and averages them for each vertex. Since denoising is not available for vertex lightmaps, this option can be used for filtering instead."));
            if (ftraceVertexSamplingDensity.intValue < 0)
            {
                ftraceVertexSamplingDensity.intValue = 0;
            }
        }

        EditorGUILayout.PropertyField(ftraceRenderMode, new GUIContent("Render Mode", ""));

        EditorGUILayout.PropertyField(ftraceRenderDirMode, new GUIContent("Directional mode", ""));

        EditorGUILayout.PropertyField(ftraceAtlasPacker, new GUIContent("Atlas packer", ""));

        if (ftraceAtlasPacker.intValue != (int)BakeryLightmapGroup.AtlasPacker.Default)
        {
            EditorGUILayout.PropertyField(ftraceHoleFilling, new GUIContent("Hole filling", ""));
        }

        ftraceBitmask.intValue = EditorGUILayout.MaskField(new GUIContent("Bitmask", "Lights only affect renderers with overlapping bits"), ftraceBitmask.intValue, selStrings);

        //EditorGUILayout.LabelField("");
        //EditorGUILayout.LabelField("Experimental");

        //EditorGUILayout.PropertyField(ftraceThickness, new GUIContent("Calculate AO as thickness", ""));
        EditorGUILayout.PropertyField(ftraceSSS, new GUIContent("Subsurface scattering", ""));
        if (ftraceSSS.boolValue)
        {
            EditorGUILayout.PropertyField(ftraceSSSSamples, new GUIContent("Samples", ""));
            EditorGUILayout.PropertyField(ftraceSSSDensity, new GUIContent("Density", ""));
            EditorGUILayout.PropertyField(ftraceSSSColor, new GUIContent("Color", ""));
            EditorGUILayout.PropertyField(ftraceSSSScale, new GUIContent("Scale", ""));
        }

        ftraceDisableFixPos.boolValue = !EditorGUILayout.Toggle(new GUIContent("Allow sample adjustment", "Allow performing sample adjustment on this group."), !ftraceDisableFixPos.boolValue);
        EditorGUILayout.PropertyField(ftraceFakeShadowBias, new GUIContent("Normal offset", "Fake normal offset for surface samples. Might be useful when applying very strong normal maps."));
        EditorGUILayout.PropertyField(ftraceTransparentSelfShadow, new GUIContent("Transparent selfshadow", "Start rays behind the surface so it doesn't cast shadows on self. Might be useful for translucent foliage."));
        EditorGUILayout.PropertyField(ftraceFlipNormal, new GUIContent("Flip normal", "Treat faces as flipped."));
        //EditorGUILayout.PropertyField(ftraceForceBakeWithNormalMaps, new GUIContent("Force bake with normal maps", "Take normal maps into account, just like when Directional Mode is set to Baked Normal Maps. This can be useful in conjunction with SH/RNM modes, as ray positions will be optimized to perturbed normal."));

        EditorGUILayout.PropertyField(ftraceCausticMode, new GUIContent("Caustic receiving mode", "Force on/off caustics for this Lightmap Group? Will use global settings, if set to Auto."));
        if (ftraceCausticMode.intValue != (int)BakeryLightmapGroup.CausticMode.ForceOff)
        {
            EditorGUILayout.PropertyField(ftraceCausticModeTwoPass, new GUIContent("Double-pass caustics", "Force on/off caustics double-pass mode for this Lightmap Group? Will use global settings, if set to Auto."));
        }

        serializedObject.ApplyModifiedProperties();
    }
}

