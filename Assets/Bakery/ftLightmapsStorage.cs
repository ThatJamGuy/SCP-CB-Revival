#if UNITY_6000_7_OR_NEWER
#pragma warning disable UAL0010
#pragma warning disable UAL0013
#endif

#if UNITY_6000_5_OR_NEWER
#pragma warning disable UAC1015
#endif

#define USE_TERRAINS
//#define BAKERY_STORE_OUTSIDE_OF_SCENE

#if UNITY_EDITOR
#define VALIDATE_MULTIPLE_STORAGES
#endif

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class ftLightmapsStorage : MonoBehaviour{

#if BAKERY_STORE_OUTSIDE_OF_SCENE
    public const bool externalStorage = true;
#else
    public const bool externalStorage = false;
#endif

#if UNITY_EDITOR
        [System.Serializable]
        public class LightData
        {
            public Matrix4x4 tform;
            public Color color;
            public float intensity, range, radius;
            public int samples, samples2;
            public int bitmask;
            public bool bakeToIndirect;
            public bool selfShadow = false;
            public bool realisticFalloff = false;
            public int projMode;
            public Object cookie;
            public float angle = 30.0f;
            public int UID;
        }

        public class ImplicitLightmapData
        {
            public Dictionary<GameObject, Object> implicitGroupMap = null;
        }

        // Saved render settings
        public int renderSettingsBounces = 5;
        public int renderSettingsGISamples = 16;
        public float renderSettingsGIBackFaceWeight = 0;
        public int renderSettingsTileSize = 512;
        public float renderSettingsPriority = 2;
        public float renderSettingsTexelsPerUnit = 20;
        public bool renderSettingsForceRefresh = true;
        public bool renderSettingsForceRebuildGeometry = true;
        public bool renderSettingsPerformRendering = true;
        public int renderSettingsUserRenderMode = 0;
        public bool renderSettingsDistanceShadowmask = false;
        public int renderSettingsSettingsMode = 0;
        public bool renderSettingsFixSeams = true;
        public bool renderSettingsDenoise = true;
        public bool renderSettingsDenoise2x = false;
        public bool renderSettingsEncode = true;
        public int renderSettingsEncodeMode = 0;
        public bool renderSettingsOverwriteWarning = false;
        public bool renderSettingsAutoAtlas = true;
        public bool renderSettingsUnwrapUVs = true;
        public bool renderSettingsForceDisableUnwrapUVs = false;
        public int renderSettingsMaxAutoResolution = 4096;
        public int renderSettingsMinAutoResolution = 16;
        public bool renderSettingsUnloadScenes = true;
        public bool renderSettingsAdjustSamples = true;
        public bool renderSettingsCheckOverlaps = false;
        public bool renderSettingsSkipOutOfBoundsUVs = true;
        public float renderSettingsHackEmissiveBoost = 1;
        public float renderSettingsHackIndirectBoost = 1;
        public string renderSettingsTempPath = "";
        public string renderSettingsOutPath = "";
        public bool renderSettingsUseScenePath = false;
        public float renderSettingsHackAOIntensity = 0;
        public int renderSettingsHackAOSamples = 16;
        public bool renderSettingsHackAOSofter = false;
        public bool renderSettingsHackAOProbes = false;
        public float renderSettingsHackAORadius = 1;
        public bool renderSettingsShowAOSettings = false;
        public bool renderSettingsShowTasks = true;
        public bool renderSettingsShowTasks2 = false;
        public bool renderSettingsShowPaths = true;
        public bool renderSettingsShowNet = true;
        public bool renderSettingsShowSettingsAsset = false;
        public bool renderSettingsShowAPV = false;
        public bool renderSettingsUseAPVSkyOcclusion = false;
        public bool renderSettingsOcclusionProbes = false;
        public bool renderSettingsTexelsPerMap = false;
        public float renderSettingsTexelsColor = 1;
        public float renderSettingsTexelsMask = 1;
        public float renderSettingsTexelsDir = 1;
        public bool renderSettingsShowDirWarning = true;
        public int renderSettingsRenderDirMode = 0;
        public bool renderSettingsShowCheckerSettings = false;
        public bool renderSettingsSamplesWarning = true;
        public bool renderSettingsSuppressPopups = false;
        public bool renderSettingsSectorWarning = false;
        public bool renderSettingsPrefabWarning = true;
        public bool renderSettingsSplitByScene = false;
        public bool renderSettingsSplitByTag = false;
        public bool renderSettingsUVPaddingMax = false;
        public bool renderSettingsUVPaddingPreserveIfExisted = false;
        public bool renderSettingsPostPacking = true;
        public bool renderSettingsHoleFilling = false;
        public bool renderSettingsBruteForce = true;
        public bool renderSettingsAlphaDithering = false;
        public bool renderSettingsBeepOnFinish = false;
        public bool renderSettingsExportTerrainAsHeightmap = false;
        public bool renderSettingsTraceInstances = false;
        public bool renderSettingsRTXMode = false;
        public int renderSettingsLightProbeMode = 1;
        public bool renderSettingsClientMode = false;
        public string renderSettingsServerAddress = "127.0.0.1";
        public int renderSettingsUnwrapper = 0;
        public int renderSettingsDenoiserType = (int)ftGlobalStorage.DenoiserType.OpenImageDenoise;
        public bool renderSettingsExportTerrainTrees = false;
        public bool renderSettingsTripleSH = false;
        public bool renderSettingsShowPerf = true;
        public int renderSettingsSampleDiv = 1;
        public ftGlobalStorage.AtlasPacker renderSettingsAtlasPacker = ftGlobalStorage.AtlasPacker.xatlas;
        public bool renderSettingsBatchPoints = true;
        public bool renderSettingsCompressVolumes = false;
        public int renderSettingsBatchAreaLightSampleLimit = 0;
        public UnityEngine.Object renderSettingsSector = null;
        public UnityEngine.Object renderSettingsAsset = null;
        public bool renderSettingsRTPVExport = true;
        public bool renderSettingsRTPVSceneView = false;
        public bool renderSettingsRTPVHDR = false;
        public int renderSettingsRTPVWidth = 640;
        public int renderSettingsRTPVHeight = 360;
        public float renderSettingsRTPVExposure = 1.0f;
        public bool renderSettingsRemoveDuplicateLightmaps = false;
        public bool renderSettingsAdaptiveLightScale = false;
        public bool renderSettingsShowCausticSettings = false;
        public bool renderSettingsEnableCaustics = false;
        public bool renderSettingsCausticTwoPass = false;
        public bool renderSettingsCausticScatter = true;
        public bool renderSettingsCausticBakeReflections = false;
        public Transform renderSettingsCausticReflectionPos;
        public int lastBakeTime = 0;

        public bool enlightenWarningShown = false;
        public bool enlightenWarningShown2 = false;

        // Light settings from the last bake
        public List<GameObject> uniqueLights = new List<GameObject>();
        public Dictionary<GameObject, LightData> lightsDict;

        // List of implicit groups
        //public List<BakeryLightmapGroup> implicitGroups = new List<BakeryLightmapGroup>();
        public List<Object> implicitGroups = new List<Object>();
        public List<GameObject> implicitGroupedObjects;

#if BAKERY_STORE_OUTSIDE_OF_SCENE
#else
        //public List<BakeryLightmapGroupPlain> previouslyBakedGroups = new List<BakeryLightmapGroupPlain>();

        // List of baked lightmap world-space bounds
        public List<Bounds> bounds = new List<Bounds>();

        // Per-lightmap flags
        public List<bool> hasEmissive = new List<bool>();

        //public float[][] uvSrc;
        //public float[][] uvDest;
        //public int[][] lmrIndices;
        public int[] uvBuffOffsets;
        public int[] uvBuffLengths;
        public float[] uvSrcBuff;
        public float[] uvDestBuff;
        public int[] lmrIndicesOffsets;
        public int[] lmrIndicesLengths;
        public int[] lmrIndicesBuff;

        public int[] lmGroupLODResFlags; // bits which lods are needed for which LMGroups
        public int[] lmGroupMinLOD; // minimum possible resolution for given LMGroup given UV island count
        public int[] lmGroupLODMatrix;

        // Reuired for network bakes
        public List<string> serverGetFileList = new List<string>();
        public List<bool> lightmapHasColor = new List<bool>();
        public List<int> lightmapHasMask = new List<int>();
        public List<bool> lightmapHasDir = new List<bool>();
        public List<bool> lightmapHasRNM = new List<bool>();
        public List<bool> lightmapHasGloss = new List<bool>();

        public List<LightData> lights = new List<LightData>();

        // Partial copy of GlobalStorage to recover UV padding if needed
        public List<string> modifiedAssetPathList = new List<string>();
        public List<ftGlobalStorage.AdjustedMesh> modifiedAssets = new List<ftGlobalStorage.AdjustedMesh>();
#endif

#if VALIDATE_MULTIPLE_STORAGES
        static Dictionary<Scene, ftLightmapsStorage> sceneToStorage = new Dictionary<Scene, ftLightmapsStorage>();
#endif

        //public Texture2D debugTex;
        //public RenderTexture debugRT;

        public void Init(bool forceRefresh)
        {
            lightsDict = new Dictionary<GameObject, LightData>();
            if (uniqueLights == null) uniqueLights = new List<GameObject>();
            if (lights == null || uniqueLights == null)
            {
                forceRefresh = true;
            }
            else if (lights.Count != uniqueLights.Count)
            {
                forceRefresh = true;
            }

            if (forceRefresh)
            {
                lights = new List<LightData>();
                uniqueLights = new List<GameObject>();
            }
            else
            {
                for(int i=0; i<lights.Count; i++)
                {
                    if (uniqueLights[i] != null)
                    {
                        lightsDict[uniqueLights[i]] = lights[i];
                    }
                }
            }
        }

        public void StoreLight(GameObject u, LightData light)
        {
            if (uniqueLights == null) uniqueLights = new List<GameObject>();
            if (lights == null) lights = new List<LightData>();
            light.UID = uniqueLights.Count + 1;
            uniqueLights.Add(u);
            lights.Add(light);
            lightsDict[u] = light;
        }

        public static void CopySettings(ftLightmapsStorage src, ftLightmapsStorage dest)
        {
            dest.renderSettingsBounces = src.renderSettingsBounces;
            dest.renderSettingsGISamples = src.renderSettingsGISamples;
            dest.renderSettingsGIBackFaceWeight = src.renderSettingsGIBackFaceWeight;
            dest.renderSettingsTileSize = src.renderSettingsTileSize;
            dest.renderSettingsPriority = src.renderSettingsPriority;
            dest.renderSettingsTexelsPerUnit = src.renderSettingsTexelsPerUnit;
            dest.renderSettingsForceRefresh = src.renderSettingsForceRefresh;
            dest.renderSettingsForceRebuildGeometry = src.renderSettingsForceRebuildGeometry;
            dest.renderSettingsPerformRendering = src.renderSettingsPerformRendering;
            dest.renderSettingsUserRenderMode = src.renderSettingsUserRenderMode;
            dest.renderSettingsDistanceShadowmask = src.renderSettingsDistanceShadowmask;
            dest.renderSettingsSettingsMode = src.renderSettingsSettingsMode;
            dest.renderSettingsFixSeams = src.renderSettingsFixSeams;
            dest.renderSettingsDenoise = src.renderSettingsDenoise;
            dest.renderSettingsDenoise2x = src.renderSettingsDenoise2x;
            dest.renderSettingsEncode = src.renderSettingsEncode;
            dest.renderSettingsEncodeMode = src.renderSettingsEncodeMode;
            dest.renderSettingsOverwriteWarning = src.renderSettingsOverwriteWarning;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsUnwrapUVs = src.renderSettingsUnwrapUVs;
            dest.renderSettingsForceDisableUnwrapUVs = src.renderSettingsForceDisableUnwrapUVs;
            dest.renderSettingsMaxAutoResolution = src.renderSettingsMaxAutoResolution;
            dest.renderSettingsMinAutoResolution = src.renderSettingsMinAutoResolution;
            dest.renderSettingsUnloadScenes = src.renderSettingsUnloadScenes;
            dest.renderSettingsAdjustSamples = src.renderSettingsAdjustSamples;
            dest.renderSettingsCheckOverlaps = src.renderSettingsCheckOverlaps;
            dest.renderSettingsSkipOutOfBoundsUVs = src.renderSettingsSkipOutOfBoundsUVs;
            dest.renderSettingsHackEmissiveBoost = src.renderSettingsHackEmissiveBoost;
            dest.renderSettingsHackIndirectBoost = src.renderSettingsHackIndirectBoost;
            dest.renderSettingsTempPath = src.renderSettingsTempPath;
            dest.renderSettingsOutPath = src.renderSettingsOutPath;
            dest.renderSettingsUseScenePath = src.renderSettingsUseScenePath;
            dest.renderSettingsHackAOIntensity = src.renderSettingsHackAOIntensity;
            dest.renderSettingsHackAOSamples = src.renderSettingsHackAOSamples;
            dest.renderSettingsHackAOSofter = src.renderSettingsHackAOSofter;
            dest.renderSettingsHackAOProbes = src.renderSettingsHackAOProbes;
            dest.renderSettingsHackAORadius = src.renderSettingsHackAORadius;
            dest.renderSettingsShowAOSettings = src.renderSettingsShowAOSettings;
            dest.renderSettingsShowTasks = src.renderSettingsShowTasks;
            dest.renderSettingsShowTasks2 = src.renderSettingsShowTasks2;
            dest.renderSettingsShowPaths = src.renderSettingsShowPaths;
            dest.renderSettingsShowNet = src.renderSettingsShowNet;
            dest.renderSettingsShowSettingsAsset = src.renderSettingsShowSettingsAsset;
            dest.renderSettingsShowAPV = src.renderSettingsShowAPV;
            dest.renderSettingsUseAPVSkyOcclusion = src.renderSettingsUseAPVSkyOcclusion;
            dest.renderSettingsOcclusionProbes = src.renderSettingsOcclusionProbes;
            dest.renderSettingsTexelsPerMap = src.renderSettingsTexelsPerMap;
            dest.renderSettingsTexelsColor = src.renderSettingsTexelsColor;
            dest.renderSettingsTexelsMask = src.renderSettingsTexelsMask;
            dest.renderSettingsTexelsDir = src.renderSettingsTexelsDir;
            dest.renderSettingsShowDirWarning = src.renderSettingsShowDirWarning;
            dest.renderSettingsRenderDirMode = src.renderSettingsRenderDirMode;
            dest.renderSettingsShowCheckerSettings = src.renderSettingsShowCheckerSettings;
            dest.renderSettingsSamplesWarning = src.renderSettingsSamplesWarning;
            dest.renderSettingsSuppressPopups = src.renderSettingsSuppressPopups;
            dest.renderSettingsPrefabWarning = src.renderSettingsPrefabWarning;
            dest.renderSettingsSectorWarning = src.renderSettingsSectorWarning;
            dest.renderSettingsSplitByScene = src.renderSettingsSplitByScene;
            dest.renderSettingsSplitByTag = src.renderSettingsSplitByTag;
            dest.renderSettingsUVPaddingMax = src.renderSettingsUVPaddingMax;
            dest.renderSettingsUVPaddingPreserveIfExisted = src.renderSettingsUVPaddingPreserveIfExisted;
            dest.renderSettingsPostPacking = src.renderSettingsPostPacking;
            dest.renderSettingsHoleFilling = src.renderSettingsHoleFilling;
            dest.renderSettingsBruteForce = src.renderSettingsBruteForce;
            dest.renderSettingsAlphaDithering = src.renderSettingsAlphaDithering;
            dest.renderSettingsBeepOnFinish = src.renderSettingsBeepOnFinish;
            dest.renderSettingsExportTerrainAsHeightmap = src.renderSettingsExportTerrainAsHeightmap;
            dest.renderSettingsTraceInstances = src.renderSettingsTraceInstances;
            dest.renderSettingsRTXMode = src.renderSettingsRTXMode;
            dest.renderSettingsLightProbeMode = src.renderSettingsLightProbeMode;
            dest.renderSettingsClientMode = src.renderSettingsClientMode;
            dest.renderSettingsServerAddress = src.renderSettingsServerAddress;
            dest.renderSettingsUnwrapper = src.renderSettingsUnwrapper;
            dest.renderSettingsDenoiserType = src.renderSettingsDenoiserType;
            dest.renderSettingsExportTerrainTrees = src.renderSettingsExportTerrainTrees;
            dest.renderSettingsTripleSH = src.renderSettingsTripleSH;
            dest.renderSettingsSampleDiv = src.renderSettingsSampleDiv;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsBatchPoints = src.renderSettingsBatchPoints;
            dest.renderSettingsCompressVolumes = src.renderSettingsCompressVolumes;
            dest.renderSettingsBatchAreaLightSampleLimit = src.renderSettingsBatchAreaLightSampleLimit;
            dest.renderSettingsRTPVExport = src.renderSettingsRTPVExport;
            dest.renderSettingsRTPVSceneView = src.renderSettingsRTPVSceneView;
            dest.renderSettingsRTPVHDR = src.renderSettingsRTPVHDR;
            dest.renderSettingsRTPVWidth = src.renderSettingsRTPVWidth;
            dest.renderSettingsRTPVHeight = src.renderSettingsRTPVHeight;
            dest.renderSettingsRTPVExposure = src.renderSettingsRTPVExposure;
            dest.renderSettingsAtlasPacker = src.renderSettingsAtlasPacker;
            dest.renderSettingsRemoveDuplicateLightmaps = src.renderSettingsRemoveDuplicateLightmaps;
            dest.renderSettingsAdaptiveLightScale = src.renderSettingsAdaptiveLightScale;
            dest.renderSettingsShowCausticSettings = src.renderSettingsShowCausticSettings;
            dest.renderSettingsEnableCaustics = src.renderSettingsEnableCaustics;
            dest.renderSettingsCausticTwoPass = src.renderSettingsCausticTwoPass;
            dest.renderSettingsCausticScatter = src.renderSettingsCausticScatter;
            dest.renderSettingsCausticBakeReflections = src.renderSettingsCausticBakeReflections;
            dest.renderSettingsShowPerf = src.renderSettingsShowPerf;
        }

        public static void CopySettings(ftLightmapsStorage src, ftGlobalStorage dest)
        {
            dest.renderSettingsBounces = src.renderSettingsBounces;
            dest.renderSettingsGISamples = src.renderSettingsGISamples;
            dest.renderSettingsGIBackFaceWeight = src.renderSettingsGIBackFaceWeight;
            dest.renderSettingsTileSize = src.renderSettingsTileSize;
            dest.renderSettingsPriority = src.renderSettingsPriority;
            dest.renderSettingsTexelsPerUnit = src.renderSettingsTexelsPerUnit;
            dest.renderSettingsForceRefresh = src.renderSettingsForceRefresh;
            dest.renderSettingsForceRebuildGeometry = src.renderSettingsForceRebuildGeometry;
            dest.renderSettingsPerformRendering = src.renderSettingsPerformRendering;
            dest.renderSettingsUserRenderMode = src.renderSettingsUserRenderMode;
            dest.renderSettingsDistanceShadowmask = src.renderSettingsDistanceShadowmask;
            dest.renderSettingsSettingsMode = src.renderSettingsSettingsMode;
            dest.renderSettingsFixSeams = src.renderSettingsFixSeams;
            dest.renderSettingsDenoise = src.renderSettingsDenoise;
            dest.renderSettingsDenoise2x = src.renderSettingsDenoise2x;
            dest.renderSettingsEncode = src.renderSettingsEncode;
            dest.renderSettingsEncodeMode = src.renderSettingsEncodeMode;
            dest.renderSettingsOverwriteWarning = src.renderSettingsOverwriteWarning;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsUnwrapUVs = src.renderSettingsUnwrapUVs;
            dest.renderSettingsForceDisableUnwrapUVs = src.renderSettingsForceDisableUnwrapUVs;
            dest.renderSettingsMaxAutoResolution = src.renderSettingsMaxAutoResolution;
            dest.renderSettingsMinAutoResolution = src.renderSettingsMinAutoResolution;
            dest.renderSettingsUnloadScenes = src.renderSettingsUnloadScenes;
            dest.renderSettingsAdjustSamples = src.renderSettingsAdjustSamples;
            dest.renderSettingsCheckOverlaps = src.renderSettingsCheckOverlaps;
            dest.renderSettingsSkipOutOfBoundsUVs = src.renderSettingsSkipOutOfBoundsUVs;
            dest.renderSettingsHackEmissiveBoost = src.renderSettingsHackEmissiveBoost;
            dest.renderSettingsHackIndirectBoost = src.renderSettingsHackIndirectBoost;
            dest.renderSettingsTempPath = src.renderSettingsTempPath;
            dest.renderSettingsOutPath = src.renderSettingsOutPath;
            dest.renderSettingsUseScenePath = src.renderSettingsUseScenePath;
            dest.renderSettingsHackAOIntensity = src.renderSettingsHackAOIntensity;
            dest.renderSettingsHackAOSamples = src.renderSettingsHackAOSamples;
            dest.renderSettingsHackAOSofter = src.renderSettingsHackAOSofter;
            dest.renderSettingsHackAOProbes = src.renderSettingsHackAOProbes;
            dest.renderSettingsHackAORadius = src.renderSettingsHackAORadius;
            dest.renderSettingsShowAOSettings = src.renderSettingsShowAOSettings;
            dest.renderSettingsShowTasks = src.renderSettingsShowTasks;
            dest.renderSettingsShowTasks2 = src.renderSettingsShowTasks2;
            dest.renderSettingsShowPaths = src.renderSettingsShowPaths;
            dest.renderSettingsShowNet = src.renderSettingsShowNet;
            dest.renderSettingsShowSettingsAsset = src.renderSettingsShowSettingsAsset;
            dest.renderSettingsShowAPV = src.renderSettingsShowAPV;
            dest.renderSettingsUseAPVSkyOcclusion = src.renderSettingsUseAPVSkyOcclusion;
            dest.renderSettingsOcclusionProbes = src.renderSettingsOcclusionProbes;
            dest.renderSettingsTexelsPerMap = src.renderSettingsTexelsPerMap;
            dest.renderSettingsTexelsColor = src.renderSettingsTexelsColor;
            dest.renderSettingsTexelsMask = src.renderSettingsTexelsMask;
            dest.renderSettingsTexelsDir = src.renderSettingsTexelsDir;
            dest.renderSettingsShowDirWarning = src.renderSettingsShowDirWarning;
            dest.renderSettingsRenderDirMode = src.renderSettingsRenderDirMode;
            dest.renderSettingsShowCheckerSettings = src.renderSettingsShowCheckerSettings;
            dest.renderSettingsSamplesWarning = src.renderSettingsSamplesWarning;
            dest.renderSettingsSuppressPopups = src.renderSettingsSuppressPopups;
            dest.renderSettingsSectorWarning = src.renderSettingsSectorWarning;
            dest.renderSettingsPrefabWarning = src.renderSettingsPrefabWarning;
            dest.renderSettingsSplitByScene = src.renderSettingsSplitByScene;
            dest.renderSettingsSplitByTag = src.renderSettingsSplitByTag;
            dest.renderSettingsUVPaddingMax = src.renderSettingsUVPaddingMax;
            dest.renderSettingsUVPaddingPreserveIfExisted = src.renderSettingsUVPaddingPreserveIfExisted;
            dest.renderSettingsPostPacking = src.renderSettingsPostPacking;
            dest.renderSettingsHoleFilling = src.renderSettingsHoleFilling;
            dest.renderSettingsBruteForce = src.renderSettingsBruteForce;
            dest.renderSettingsAlphaDithering = src.renderSettingsAlphaDithering;
            dest.renderSettingsBeepOnFinish = src.renderSettingsBeepOnFinish;
            dest.renderSettingsExportTerrainAsHeightmap = src.renderSettingsExportTerrainAsHeightmap;
            dest.renderSettingsTraceInstances = src.renderSettingsTraceInstances;
            dest.renderSettingsRTXMode = src.renderSettingsRTXMode;
            dest.renderSettingsLightProbeMode = src.renderSettingsLightProbeMode;
            dest.renderSettingsClientMode = src.renderSettingsClientMode;
            dest.renderSettingsServerAddress = src.renderSettingsServerAddress;
            dest.renderSettingsUnwrapper = src.renderSettingsUnwrapper;
            dest.renderSettingsDenoiserType = src.renderSettingsDenoiserType;
            dest.renderSettingsExportTerrainTrees = src.renderSettingsExportTerrainTrees;
            dest.renderSettingsTripleSH = src.renderSettingsTripleSH;
            dest.renderSettingsShowPerf = src.renderSettingsShowPerf;
            dest.renderSettingsSampleDiv = src.renderSettingsSampleDiv;
            dest.renderSettingsBatchPoints = src.renderSettingsBatchPoints;
            dest.renderSettingsCompressVolumes = src.renderSettingsCompressVolumes;
            dest.renderSettingsBatchAreaLightSampleLimit = src.renderSettingsBatchAreaLightSampleLimit;
            dest.renderSettingsRTPVExport = src.renderSettingsRTPVExport;
            dest.renderSettingsRTPVSceneView = src.renderSettingsRTPVSceneView;
            dest.renderSettingsRTPVHDR = src.renderSettingsRTPVHDR;
            dest.renderSettingsRTPVWidth = src.renderSettingsRTPVWidth;
            dest.renderSettingsRTPVHeight = src.renderSettingsRTPVHeight;
            dest.renderSettingsRTPVExposure = src.renderSettingsRTPVExposure;
            dest.renderSettingsAtlasPacker = src.renderSettingsAtlasPacker;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsRemoveDuplicateLightmaps = src.renderSettingsRemoveDuplicateLightmaps;
            dest.renderSettingsAdaptiveLightScale = src.renderSettingsAdaptiveLightScale;
            dest.renderSettingsShowCausticSettings = src.renderSettingsShowCausticSettings;
            dest.renderSettingsEnableCaustics = src.renderSettingsEnableCaustics;
            dest.renderSettingsCausticTwoPass = src.renderSettingsCausticTwoPass;
            dest.renderSettingsCausticScatter = src.renderSettingsCausticScatter;
            dest.renderSettingsCausticBakeReflections = src.renderSettingsCausticBakeReflections;
        }

        public static void CopySettings(ftGlobalStorage src, ftLightmapsStorage dest)
        {
            dest.renderSettingsBounces = src.renderSettingsBounces;
            dest.renderSettingsGISamples = src.renderSettingsGISamples;
            dest.renderSettingsGIBackFaceWeight = src.renderSettingsGIBackFaceWeight;
            dest.renderSettingsTileSize = src.renderSettingsTileSize;
            dest.renderSettingsPriority = src.renderSettingsPriority;
            dest.renderSettingsTexelsPerUnit = src.renderSettingsTexelsPerUnit;
            dest.renderSettingsForceRefresh = src.renderSettingsForceRefresh;
            dest.renderSettingsForceRebuildGeometry = src.renderSettingsForceRebuildGeometry;
            dest.renderSettingsPerformRendering = src.renderSettingsPerformRendering;
            dest.renderSettingsUserRenderMode = src.renderSettingsUserRenderMode;
            dest.renderSettingsDistanceShadowmask = src.renderSettingsDistanceShadowmask;
            dest.renderSettingsSettingsMode = src.renderSettingsSettingsMode;
            dest.renderSettingsFixSeams = src.renderSettingsFixSeams;
            dest.renderSettingsDenoise = src.renderSettingsDenoise;
            dest.renderSettingsDenoise2x = src.renderSettingsDenoise2x;
            dest.renderSettingsEncode = src.renderSettingsEncode;
            dest.renderSettingsEncodeMode = src.renderSettingsEncodeMode;
            dest.renderSettingsOverwriteWarning = src.renderSettingsOverwriteWarning;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsUnwrapUVs = src.renderSettingsUnwrapUVs;
            dest.renderSettingsForceDisableUnwrapUVs = src.renderSettingsForceDisableUnwrapUVs;
            dest.renderSettingsMaxAutoResolution = src.renderSettingsMaxAutoResolution;
            dest.renderSettingsMinAutoResolution = src.renderSettingsMinAutoResolution;
            dest.renderSettingsUnloadScenes = src.renderSettingsUnloadScenes;
            dest.renderSettingsAdjustSamples = src.renderSettingsAdjustSamples;
            dest.renderSettingsCheckOverlaps = src.renderSettingsCheckOverlaps;
            dest.renderSettingsSkipOutOfBoundsUVs = src.renderSettingsSkipOutOfBoundsUVs;
            dest.renderSettingsHackEmissiveBoost = src.renderSettingsHackEmissiveBoost;
            dest.renderSettingsHackIndirectBoost = src.renderSettingsHackIndirectBoost;
            dest.renderSettingsTempPath = src.renderSettingsTempPath;
            dest.renderSettingsOutPath = src.renderSettingsOutPath;
            dest.renderSettingsUseScenePath = src.renderSettingsUseScenePath;
            dest.renderSettingsHackAOIntensity = src.renderSettingsHackAOIntensity;
            dest.renderSettingsHackAOSamples = src.renderSettingsHackAOSamples;
            dest.renderSettingsHackAOSofter = src.renderSettingsHackAOSofter;
            dest.renderSettingsHackAOProbes = src.renderSettingsHackAOProbes;
            dest.renderSettingsHackAORadius = src.renderSettingsHackAORadius;
            dest.renderSettingsShowAOSettings = src.renderSettingsShowAOSettings;
            dest.renderSettingsShowTasks = src.renderSettingsShowTasks;
            dest.renderSettingsShowTasks2 = src.renderSettingsShowTasks2;
            dest.renderSettingsShowPaths = src.renderSettingsShowPaths;
            dest.renderSettingsShowNet = src.renderSettingsShowNet;
            dest.renderSettingsShowSettingsAsset = src.renderSettingsShowSettingsAsset;
            dest.renderSettingsShowAPV = src.renderSettingsShowAPV;
            dest.renderSettingsUseAPVSkyOcclusion = src.renderSettingsUseAPVSkyOcclusion;
            dest.renderSettingsOcclusionProbes = src.renderSettingsOcclusionProbes;
            dest.renderSettingsTexelsPerMap = src.renderSettingsTexelsPerMap;
            dest.renderSettingsTexelsColor = src.renderSettingsTexelsColor;
            dest.renderSettingsTexelsMask = src.renderSettingsTexelsMask;
            dest.renderSettingsTexelsDir = src.renderSettingsTexelsDir;
            dest.renderSettingsShowDirWarning = src.renderSettingsShowDirWarning;
            dest.renderSettingsRenderDirMode = src.renderSettingsRenderDirMode;
            dest.renderSettingsShowCheckerSettings = src.renderSettingsShowCheckerSettings;
            dest.renderSettingsSamplesWarning = src.renderSettingsSamplesWarning;
            dest.renderSettingsSuppressPopups = src.renderSettingsSuppressPopups;
            dest.renderSettingsSectorWarning = src.renderSettingsSectorWarning;
            dest.renderSettingsPrefabWarning = src.renderSettingsPrefabWarning;
            dest.renderSettingsSplitByScene = src.renderSettingsSplitByScene;
            dest.renderSettingsSplitByTag = src.renderSettingsSplitByTag;
            dest.renderSettingsUVPaddingMax = src.renderSettingsUVPaddingMax;
            dest.renderSettingsUVPaddingPreserveIfExisted = src.renderSettingsUVPaddingPreserveIfExisted;
            dest.renderSettingsPostPacking = src.renderSettingsPostPacking;
            dest.renderSettingsHoleFilling = src.renderSettingsHoleFilling;
            dest.renderSettingsBruteForce = src.renderSettingsBruteForce;
            dest.renderSettingsAlphaDithering = src.renderSettingsAlphaDithering;
            dest.renderSettingsBeepOnFinish = src.renderSettingsBeepOnFinish;
            dest.renderSettingsExportTerrainAsHeightmap = src.renderSettingsExportTerrainAsHeightmap;
            dest.renderSettingsTraceInstances = src.renderSettingsTraceInstances;
            dest.renderSettingsRTXMode = src.renderSettingsRTXMode;
            dest.renderSettingsLightProbeMode = src.renderSettingsLightProbeMode;
            dest.renderSettingsClientMode = src.renderSettingsClientMode;
            dest.renderSettingsServerAddress = src.renderSettingsServerAddress;
            dest.renderSettingsUnwrapper = src.renderSettingsUnwrapper;
            dest.renderSettingsDenoiserType = src.renderSettingsDenoiserType;
            dest.renderSettingsExportTerrainTrees = src.renderSettingsExportTerrainTrees;
            dest.renderSettingsTripleSH = src.renderSettingsTripleSH;
            dest.renderSettingsShowPerf = src.renderSettingsShowPerf;
            dest.renderSettingsSampleDiv = src.renderSettingsSampleDiv;
            dest.renderSettingsBatchPoints = src.renderSettingsBatchPoints;
            dest.renderSettingsCompressVolumes = src.renderSettingsCompressVolumes;
            dest.renderSettingsBatchAreaLightSampleLimit = src.renderSettingsBatchAreaLightSampleLimit;
            dest.renderSettingsRTPVExport = src.renderSettingsRTPVExport;
            dest.renderSettingsRTPVSceneView = src.renderSettingsRTPVSceneView;
            dest.renderSettingsRTPVHDR = src.renderSettingsRTPVHDR;
            dest.renderSettingsRTPVWidth = src.renderSettingsRTPVWidth;
            dest.renderSettingsRTPVHeight = src.renderSettingsRTPVHeight;
            dest.renderSettingsRTPVExposure = src.renderSettingsRTPVExposure;
            dest.renderSettingsAtlasPacker = src.renderSettingsAtlasPacker;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsRemoveDuplicateLightmaps = src.renderSettingsRemoveDuplicateLightmaps;
            dest.renderSettingsAdaptiveLightScale = src.renderSettingsAdaptiveLightScale;
            dest.renderSettingsShowCausticSettings = src.renderSettingsShowCausticSettings;
            dest.renderSettingsEnableCaustics = src.renderSettingsEnableCaustics;
            dest.renderSettingsCausticTwoPass = src.renderSettingsCausticTwoPass;
            dest.renderSettingsCausticScatter = src.renderSettingsCausticScatter;
            dest.renderSettingsCausticBakeReflections = src.renderSettingsCausticBakeReflections;
        }

        public static void CopySettings(ftLightmapsStorage src, ftSettingsAsset dest)
        {
            dest.renderSettingsBounces = src.renderSettingsBounces;
            dest.renderSettingsGISamples = src.renderSettingsGISamples;
            dest.renderSettingsGIBackFaceWeight = src.renderSettingsGIBackFaceWeight;
            dest.renderSettingsTileSize = src.renderSettingsTileSize;
            dest.renderSettingsPriority = src.renderSettingsPriority;
            dest.renderSettingsTexelsPerUnit = src.renderSettingsTexelsPerUnit;
            dest.renderSettingsForceRefresh = src.renderSettingsForceRefresh;
            dest.renderSettingsForceRebuildGeometry = src.renderSettingsForceRebuildGeometry;
            dest.renderSettingsPerformRendering = src.renderSettingsPerformRendering;
            dest.renderSettingsUserRenderMode = src.renderSettingsUserRenderMode;
            dest.renderSettingsDistanceShadowmask = src.renderSettingsDistanceShadowmask;
            dest.renderSettingsSettingsMode = src.renderSettingsSettingsMode;
            dest.renderSettingsFixSeams = src.renderSettingsFixSeams;
            dest.renderSettingsDenoise = src.renderSettingsDenoise;
            dest.renderSettingsDenoise2x = src.renderSettingsDenoise2x;
            dest.renderSettingsEncode = src.renderSettingsEncode;
            dest.renderSettingsEncodeMode = src.renderSettingsEncodeMode;
            dest.renderSettingsOverwriteWarning = src.renderSettingsOverwriteWarning;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsUnwrapUVs = src.renderSettingsUnwrapUVs;
            dest.renderSettingsForceDisableUnwrapUVs = src.renderSettingsForceDisableUnwrapUVs;
            dest.renderSettingsMaxAutoResolution = src.renderSettingsMaxAutoResolution;
            dest.renderSettingsMinAutoResolution = src.renderSettingsMinAutoResolution;
            dest.renderSettingsUnloadScenes = src.renderSettingsUnloadScenes;
            dest.renderSettingsAdjustSamples = src.renderSettingsAdjustSamples;
            dest.renderSettingsCheckOverlaps = src.renderSettingsCheckOverlaps;
            dest.renderSettingsSkipOutOfBoundsUVs = src.renderSettingsSkipOutOfBoundsUVs;
            dest.renderSettingsHackEmissiveBoost = src.renderSettingsHackEmissiveBoost;
            dest.renderSettingsHackIndirectBoost = src.renderSettingsHackIndirectBoost;
            dest.renderSettingsTempPath = src.renderSettingsTempPath;
            dest.renderSettingsOutPath = src.renderSettingsOutPath;
            dest.renderSettingsUseScenePath = src.renderSettingsUseScenePath;
            dest.renderSettingsHackAOIntensity = src.renderSettingsHackAOIntensity;
            dest.renderSettingsHackAOSamples = src.renderSettingsHackAOSamples;
            dest.renderSettingsHackAOSofter = src.renderSettingsHackAOSofter;
            dest.renderSettingsHackAOProbes = src.renderSettingsHackAOProbes;
            dest.renderSettingsHackAORadius = src.renderSettingsHackAORadius;
            dest.renderSettingsShowAOSettings = src.renderSettingsShowAOSettings;
            dest.renderSettingsShowTasks = src.renderSettingsShowTasks;
            dest.renderSettingsShowTasks2 = src.renderSettingsShowTasks2;
            dest.renderSettingsShowPaths = src.renderSettingsShowPaths;
            dest.renderSettingsShowNet = src.renderSettingsShowNet;
            dest.renderSettingsShowSettingsAsset = src.renderSettingsShowSettingsAsset;
            dest.renderSettingsShowAPV = src.renderSettingsShowAPV;
            dest.renderSettingsUseAPVSkyOcclusion = src.renderSettingsUseAPVSkyOcclusion;
            dest.renderSettingsOcclusionProbes = src.renderSettingsOcclusionProbes;
            dest.renderSettingsTexelsPerMap = src.renderSettingsTexelsPerMap;
            dest.renderSettingsTexelsColor = src.renderSettingsTexelsColor;
            dest.renderSettingsTexelsMask = src.renderSettingsTexelsMask;
            dest.renderSettingsTexelsDir = src.renderSettingsTexelsDir;
            dest.renderSettingsShowDirWarning = src.renderSettingsShowDirWarning;
            dest.renderSettingsRenderDirMode = src.renderSettingsRenderDirMode;
            dest.renderSettingsShowCheckerSettings = src.renderSettingsShowCheckerSettings;
            dest.renderSettingsSamplesWarning = src.renderSettingsSamplesWarning;
            dest.renderSettingsSuppressPopups = src.renderSettingsSuppressPopups;
            dest.renderSettingsSectorWarning = src.renderSettingsSectorWarning;
            dest.renderSettingsPrefabWarning = src.renderSettingsPrefabWarning;
            dest.renderSettingsSplitByScene = src.renderSettingsSplitByScene;
            dest.renderSettingsSplitByTag = src.renderSettingsSplitByTag;
            dest.renderSettingsUVPaddingMax = src.renderSettingsUVPaddingMax;
            dest.renderSettingsUVPaddingPreserveIfExisted = src.renderSettingsUVPaddingPreserveIfExisted;
            dest.renderSettingsPostPacking = src.renderSettingsPostPacking;
            dest.renderSettingsHoleFilling = src.renderSettingsHoleFilling;
            dest.renderSettingsBruteForce = src.renderSettingsBruteForce;
            dest.renderSettingsAlphaDithering = src.renderSettingsAlphaDithering;
            dest.renderSettingsBeepOnFinish = src.renderSettingsBeepOnFinish;
            dest.renderSettingsExportTerrainAsHeightmap = src.renderSettingsExportTerrainAsHeightmap;
            dest.renderSettingsTraceInstances = src.renderSettingsTraceInstances;
            dest.renderSettingsRTXMode = src.renderSettingsRTXMode;
            dest.renderSettingsLightProbeMode = src.renderSettingsLightProbeMode;
            dest.renderSettingsClientMode = src.renderSettingsClientMode;
            dest.renderSettingsServerAddress = src.renderSettingsServerAddress;
            dest.renderSettingsUnwrapper = src.renderSettingsUnwrapper;
            dest.renderSettingsDenoiserType = src.renderSettingsDenoiserType;
            dest.renderSettingsExportTerrainTrees = src.renderSettingsExportTerrainTrees;
            dest.renderSettingsTripleSH = src.renderSettingsTripleSH;
            dest.renderSettingsShowPerf = src.renderSettingsShowPerf;
            dest.renderSettingsSampleDiv = src.renderSettingsSampleDiv;
            dest.renderSettingsBatchPoints = src.renderSettingsBatchPoints;
            dest.renderSettingsCompressVolumes = src.renderSettingsCompressVolumes;
            dest.renderSettingsBatchAreaLightSampleLimit = src.renderSettingsBatchAreaLightSampleLimit;
            dest.renderSettingsRTPVExport = src.renderSettingsRTPVExport;
            dest.renderSettingsRTPVSceneView = src.renderSettingsRTPVSceneView;
            dest.renderSettingsRTPVHDR = src.renderSettingsRTPVHDR;
            dest.renderSettingsRTPVWidth = src.renderSettingsRTPVWidth;
            dest.renderSettingsRTPVHeight = src.renderSettingsRTPVHeight;
            dest.renderSettingsRTPVExposure = src.renderSettingsRTPVExposure;
            dest.renderSettingsAtlasPacker = src.renderSettingsAtlasPacker;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsRemoveDuplicateLightmaps = src.renderSettingsRemoveDuplicateLightmaps;
            dest.renderSettingsAdaptiveLightScale = src.renderSettingsAdaptiveLightScale;
            dest.renderSettingsShowCausticSettings = src.renderSettingsShowCausticSettings;
            dest.renderSettingsEnableCaustics = src.renderSettingsEnableCaustics;
            dest.renderSettingsCausticTwoPass = src.renderSettingsCausticTwoPass;
            dest.renderSettingsCausticScatter = src.renderSettingsCausticScatter;
            dest.renderSettingsCausticBakeReflections = src.renderSettingsCausticBakeReflections;
        }

        public static void CopySettings(ftSettingsAsset src, ftLightmapsStorage dest)
        {
            dest.renderSettingsBounces = src.renderSettingsBounces;
            dest.renderSettingsGISamples = src.renderSettingsGISamples;
            dest.renderSettingsGIBackFaceWeight = src.renderSettingsGIBackFaceWeight;
            dest.renderSettingsTileSize = src.renderSettingsTileSize;
            dest.renderSettingsPriority = src.renderSettingsPriority;
            dest.renderSettingsTexelsPerUnit = src.renderSettingsTexelsPerUnit;
            dest.renderSettingsForceRefresh = src.renderSettingsForceRefresh;
            dest.renderSettingsForceRebuildGeometry = src.renderSettingsForceRebuildGeometry;
            dest.renderSettingsPerformRendering = src.renderSettingsPerformRendering;
            dest.renderSettingsUserRenderMode = src.renderSettingsUserRenderMode;
            dest.renderSettingsDistanceShadowmask = src.renderSettingsDistanceShadowmask;
            dest.renderSettingsSettingsMode = src.renderSettingsSettingsMode;
            dest.renderSettingsFixSeams = src.renderSettingsFixSeams;
            dest.renderSettingsDenoise = src.renderSettingsDenoise;
            dest.renderSettingsDenoise2x = src.renderSettingsDenoise2x;
            dest.renderSettingsEncode = src.renderSettingsEncode;
            dest.renderSettingsEncodeMode = src.renderSettingsEncodeMode;
            dest.renderSettingsOverwriteWarning = src.renderSettingsOverwriteWarning;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsUnwrapUVs = src.renderSettingsUnwrapUVs;
            dest.renderSettingsForceDisableUnwrapUVs = src.renderSettingsForceDisableUnwrapUVs;
            dest.renderSettingsMaxAutoResolution = src.renderSettingsMaxAutoResolution;
            dest.renderSettingsMinAutoResolution = src.renderSettingsMinAutoResolution;
            dest.renderSettingsUnloadScenes = src.renderSettingsUnloadScenes;
            dest.renderSettingsAdjustSamples = src.renderSettingsAdjustSamples;
            dest.renderSettingsCheckOverlaps = src.renderSettingsCheckOverlaps;
            dest.renderSettingsSkipOutOfBoundsUVs = src.renderSettingsSkipOutOfBoundsUVs;
            dest.renderSettingsHackEmissiveBoost = src.renderSettingsHackEmissiveBoost;
            dest.renderSettingsHackIndirectBoost = src.renderSettingsHackIndirectBoost;
            dest.renderSettingsTempPath = src.renderSettingsTempPath;
            dest.renderSettingsOutPath = src.renderSettingsOutPath;
            dest.renderSettingsUseScenePath = src.renderSettingsUseScenePath;
            dest.renderSettingsHackAOIntensity = src.renderSettingsHackAOIntensity;
            dest.renderSettingsHackAOSamples = src.renderSettingsHackAOSamples;
            dest.renderSettingsHackAOSofter = src.renderSettingsHackAOSofter;
            dest.renderSettingsHackAOProbes = src.renderSettingsHackAOProbes;
            dest.renderSettingsHackAORadius = src.renderSettingsHackAORadius;
            dest.renderSettingsShowAOSettings = src.renderSettingsShowAOSettings;
            dest.renderSettingsShowTasks = src.renderSettingsShowTasks;
            dest.renderSettingsShowTasks2 = src.renderSettingsShowTasks2;
            dest.renderSettingsShowPaths = src.renderSettingsShowPaths;
            dest.renderSettingsShowNet = src.renderSettingsShowNet;
            dest.renderSettingsShowSettingsAsset = src.renderSettingsShowSettingsAsset;
            dest.renderSettingsShowAPV = src.renderSettingsShowAPV;
            dest.renderSettingsUseAPVSkyOcclusion = src.renderSettingsUseAPVSkyOcclusion;
            dest.renderSettingsOcclusionProbes = src.renderSettingsOcclusionProbes;
            dest.renderSettingsTexelsPerMap = src.renderSettingsTexelsPerMap;
            dest.renderSettingsTexelsColor = src.renderSettingsTexelsColor;
            dest.renderSettingsTexelsMask = src.renderSettingsTexelsMask;
            dest.renderSettingsTexelsDir = src.renderSettingsTexelsDir;
            dest.renderSettingsShowDirWarning = src.renderSettingsShowDirWarning;
            dest.renderSettingsRenderDirMode = src.renderSettingsRenderDirMode;
            dest.renderSettingsShowCheckerSettings = src.renderSettingsShowCheckerSettings;
            dest.renderSettingsSamplesWarning = src.renderSettingsSamplesWarning;
            dest.renderSettingsSuppressPopups = src.renderSettingsSuppressPopups;
            dest.renderSettingsSectorWarning = src.renderSettingsSectorWarning;
            dest.renderSettingsPrefabWarning = src.renderSettingsPrefabWarning;
            dest.renderSettingsSplitByScene = src.renderSettingsSplitByScene;
            dest.renderSettingsSplitByTag = src.renderSettingsSplitByTag;
            dest.renderSettingsUVPaddingMax = src.renderSettingsUVPaddingMax;
            dest.renderSettingsUVPaddingPreserveIfExisted = src.renderSettingsUVPaddingPreserveIfExisted;
            dest.renderSettingsPostPacking = src.renderSettingsPostPacking;
            dest.renderSettingsHoleFilling = src.renderSettingsHoleFilling;
            dest.renderSettingsBruteForce = src.renderSettingsBruteForce;
            dest.renderSettingsAlphaDithering = src.renderSettingsAlphaDithering;
            dest.renderSettingsBeepOnFinish = src.renderSettingsBeepOnFinish;
            dest.renderSettingsExportTerrainAsHeightmap = src.renderSettingsExportTerrainAsHeightmap;
            dest.renderSettingsTraceInstances = src.renderSettingsTraceInstances;
            dest.renderSettingsRTXMode = src.renderSettingsRTXMode;
            dest.renderSettingsLightProbeMode = src.renderSettingsLightProbeMode;
            dest.renderSettingsClientMode = src.renderSettingsClientMode;
            dest.renderSettingsServerAddress = src.renderSettingsServerAddress;
            dest.renderSettingsUnwrapper = src.renderSettingsUnwrapper;
            dest.renderSettingsDenoiserType = src.renderSettingsDenoiserType;
            dest.renderSettingsExportTerrainTrees = src.renderSettingsExportTerrainTrees;
            dest.renderSettingsTripleSH = src.renderSettingsTripleSH;
            dest.renderSettingsShowPerf = src.renderSettingsShowPerf;
            dest.renderSettingsSampleDiv = src.renderSettingsSampleDiv;
            dest.renderSettingsBatchPoints = src.renderSettingsBatchPoints;
            dest.renderSettingsCompressVolumes = src.renderSettingsCompressVolumes;
            dest.renderSettingsBatchAreaLightSampleLimit = src.renderSettingsBatchAreaLightSampleLimit;
            dest.renderSettingsRTPVExport = src.renderSettingsRTPVExport;
            dest.renderSettingsRTPVSceneView = src.renderSettingsRTPVSceneView;
            dest.renderSettingsRTPVHDR = src.renderSettingsRTPVHDR;
            dest.renderSettingsRTPVWidth = src.renderSettingsRTPVWidth;
            dest.renderSettingsRTPVHeight = src.renderSettingsRTPVHeight;
            dest.renderSettingsRTPVExposure = src.renderSettingsRTPVExposure;
            dest.renderSettingsAtlasPacker = src.renderSettingsAtlasPacker;
            dest.renderSettingsAutoAtlas = src.renderSettingsAutoAtlas;
            dest.renderSettingsRemoveDuplicateLightmaps = src.renderSettingsRemoveDuplicateLightmaps;
            dest.renderSettingsAdaptiveLightScale = src.renderSettingsAdaptiveLightScale;
            dest.renderSettingsShowCausticSettings = src.renderSettingsShowCausticSettings;
            dest.renderSettingsEnableCaustics = src.renderSettingsEnableCaustics;
            dest.renderSettingsCausticTwoPass = src.renderSettingsCausticTwoPass;
            dest.renderSettingsCausticScatter = src.renderSettingsCausticScatter;
            dest.renderSettingsCausticBakeReflections = src.renderSettingsCausticBakeReflections;
        }
#endif

    public List<Renderer> bakedRenderers = new List<Renderer>();
    public List<Renderer> nonBakedRenderers = new List<Renderer>();
    public List<Light> bakedLights = new List<Light>();
#if USE_TERRAINS
    public List<Terrain> bakedRenderersTerrain = new List<Terrain>();
#endif

#if BAKERY_STORE_OUTSIDE_OF_SCENE
    
    public ftStorageAsset _s;

    void _init()
    {
        var curScenePath = gameObject.scene.path;
        if (_s == null)
        {
            var s = ScriptableObject.CreateInstance<ftStorageAsset>();
            s.path = curScenePath;
            AssetDatabase.CreateAsset(s, System.IO.Path.ChangeExtension(curScenePath, null) + "_lightmapStorage.asset");
            AssetDatabase.SaveAssets();
            _s = s;
        }
        else
        {
            if (_s.path != curScenePath)
            {
                var s = ScriptableObject.CreateInstance<ftStorageAsset>();
                s.path = curScenePath;
                EditorUtility.CopySerialized(_s, s);
                AssetDatabase.CreateAsset(s, System.IO.Path.ChangeExtension(curScenePath, null) + "_lightmapStorage.asset");
                AssetDatabase.SaveAssets();
                _s = s;
            }
        }
        EditorUtility.SetDirty(_s);
    }

    public int[] idremap{get{_init();return _s.idremap;} set{_init();_s.idremap=value;}}

    public List<Texture2D> maps{get{_init();return _s.maps;} set{_init();_s.maps=value;}}
    public List<Texture2D> masks{get{_init();return _s.masks;} set{_init();_s.masks=value;}}
    public List<Texture2D> dirMaps{get{_init();return _s.dirMaps;} set{_init();_s.dirMaps=value;}}
    public List<Texture2D> rnmMaps0{get{_init();return _s.rnmMaps0;} set{_init();_s.rnmMaps0=value;}}
    public List<Texture2D> rnmMaps1{get{_init();return _s.rnmMaps1;} set{_init();_s.rnmMaps1=value;}}
    public List<Texture2D> rnmMaps2{get{_init();return _s.rnmMaps2;} set{_init();_s.rnmMaps2=value;}}
    public List<int> mapsMode{get{_init();return _s.mapsMode;} set{_init();_s.mapsMode=value;}}

    public List<int> bakedIDs{get{_init();return _s.bakedIDs;} set{_init();_s.bakedIDs=value;}}
    public List<Vector4> bakedScaleOffset{get{_init();return _s.bakedScaleOffset;} set{_init();_s.bakedScaleOffset=value;}}
    public List<Mesh> bakedVertexColorMesh{get{_init();return _s.bakedVertexColorMesh;} set{_init();_s.bakedVertexColorMesh=value;}}
    public List<int> bakedLightChannels{get{_init();return _s.bakedLightChannels;} set{_init();_s.bakedLightChannels=value;}}

#if USE_TERRAINS
    public List<int> bakedIDsTerrain{get{_init();return _s.bakedIDsTerrain;} set{_init();_s.bakedIDsTerrain=value;}}
    public List<Vector4> bakedScaleOffsetTerrain{get{_init();return _s.bakedScaleOffsetTerrain;} set{_init();_s.bakedScaleOffsetTerrain=value;}}
#endif

#if UNITY_EDITOR
    public List<LightData> lights{get{_init();return _s.lights;} set{_init();_s.lights=value;}}
    public List<int> bakedVertexOffset{get{_init();return _s.bakedVertexOffset;} set{_init();_s.bakedVertexOffset=value;}}

    public int[] uvBuffOffsets{get{_init();return _s.uvBuffOffsets;} set{_init();_s.uvBuffOffsets=value;}}
    public int[] uvBuffLengths{get{_init();return _s.uvBuffLengths;} set{_init();_s.uvBuffLengths=value;}}
    public float[] uvSrcBuff{get{_init();return _s.uvSrcBuff;} set{_init();_s.uvSrcBuff=value;}}
    public float[] uvDestBuff{get{_init();return _s.uvDestBuff;} set{_init();_s.uvDestBuff=value;}}
    public int[] lmrIndicesOffsets{get{_init();return _s.lmrIndicesOffsets;} set{_init();_s.lmrIndicesOffsets=value;}}
    public int[] lmrIndicesLengths{get{_init();return _s.lmrIndicesLengths;} set{_init();_s.lmrIndicesLengths=value;}}
    public int[] lmrIndicesBuff{get{_init();return _s.lmrIndicesBuff;} set{_init();_s.lmrIndicesBuff=value;}}

    public int[] lmGroupLODResFlags{get{_init();return _s.lmGroupLODResFlags;} set{_init();_s.lmGroupLODResFlags=value;}}
    public int[] lmGroupMinLOD{get{_init();return _s.lmGroupMinLOD;} set{_init();_s.lmGroupMinLOD=value;}}
    public int[] lmGroupLODMatrix{get{_init();return _s.lmGroupLODMatrix;} set{_init();_s.lmGroupLODMatrix=value;}}

    public List<bool> hasEmissive{get{_init();return _s.hasEmissive;} set{_init();_s.hasEmissive=value;}}

    public List<Bounds> bounds{get{_init();return _s.bounds;} set{_init();_s.bounds=value;}}

    public List<string> modifiedAssetPathList{get{_init();return _s.modifiedAssetPathList;} set{_init();_s.modifiedAssetPathList=value;}}
    public List<ftGlobalStorage.AdjustedMesh> modifiedAssets{get{_init();return _s.modifiedAssets;} set{_init();_s.modifiedAssets=value;}}

    public List<string> serverGetFileList{get{_init();return _s.serverGetFileList;} set{_init();_s.serverGetFileList=value;}}
    public List<bool> lightmapHasColor{get{_init();return _s.lightmapHasColor;} set{_init();_s.lightmapHasColor=value;}}
    public List<int> lightmapHasMask{get{_init();return _s.lightmapHasMask;} set{_init();_s.lightmapHasMask=value;}}
    public List<bool> lightmapHasDir{get{_init();return _s.lightmapHasDir;} set{_init();_s.lightmapHasDir=value;}}
    public List<bool> lightmapHasRNM{get{_init();return _s.lightmapHasRNM;} set{_init();_s.lightmapHasRNM=value;}}
    public List<bool> lightmapHasGloss{get{_init();return _s.lightmapHasGloss;} set{_init();_s.lightmapHasGloss=value;}}
    
    public L2[] prevBakedProbes{get{_init();return _s.prevBakedProbes;} set{_init();_s.prevBakedProbes=value;}}
    public Vector3[] prevBakedProbePos{get{_init();return _s.prevBakedProbePos;} set{_init();_s.prevBakedProbePos=value;}}
#endif

#else
    // List of baked lightmaps
    public List<Texture2D> maps = new List<Texture2D>();
    public List<Texture2D> masks = new List<Texture2D>();
    public List<Texture2D> dirMaps = new List<Texture2D>();
    public List<Texture2D> rnmMaps0 = new List<Texture2D>();
    public List<Texture2D> rnmMaps1 = new List<Texture2D>();
    public List<Texture2D> rnmMaps2 = new List<Texture2D>();
    public List<int> mapsMode = new List<int>();

    // new props
    public List<int> bakedIDs = new List<int>();
    public List<Vector4> bakedScaleOffset = new List<Vector4>();
#if UNITY_EDITOR
    public List<int> bakedVertexOffset = new List<int>();
#endif
    public List<Mesh> bakedVertexColorMesh = new List<Mesh>();

    public List<int> bakedLightChannels = new List<int>();

#if USE_TERRAINS
    public List<int> bakedIDsTerrain = new List<int>();
    public List<Vector4> bakedScaleOffsetTerrain = new List<Vector4>();
#endif

    public List<string> assetList = new List<string>();
    public List<int> uvOverlapAssetList = new List<int>(); // -1 = no UV1, 0 = no overlap, 1 = overlap

    public int[] idremap;
#endif

    public bool usesRealtimeGI;

    public Texture2D emptyDirectionTex;

    public bool anyVolumes = false;
    public bool compressedVolumes = false;
    public bool multiVolumes = false;
    public bool tripleSH = false;

    public bool applyViaLightingDataAsset = false;

#if UNITY_EDITOR
    [System.Serializable]
    public class SectorData
    {
        public string name;

        public List<Texture2D> maps = new List<Texture2D>();
        public List<Texture2D> masks = new List<Texture2D>();
        public List<Texture2D> dirMaps = new List<Texture2D>();
        public List<Texture2D> rnmMaps0 = new List<Texture2D>();
        public List<Texture2D> rnmMaps1 = new List<Texture2D>();
        public List<Texture2D> rnmMaps2 = new List<Texture2D>();
        public List<int> mapsMode = new List<int>();

        public List<Renderer> bakedRenderers = new List<Renderer>();
        public List<int> bakedIDs = new List<int>();
        public List<Vector4> bakedScaleOffset = new List<Vector4>();
        public List<Mesh> bakedVertexColorMesh = new List<Mesh>();

#if USE_TERRAINS
        public List<Terrain> bakedRenderersTerrain = new List<Terrain>();
        public List<int> bakedIDsTerrain = new List<int>();
        public List<Vector4> bakedScaleOffsetTerrain = new List<Vector4>();
#endif

        public List<Renderer> nonBakedRenderers = new List<Renderer>();
    }

    public List<SectorData> sectors = new List<SectorData>();

    // Unity cannot serialize SphericalHarmonicsL2
    [System.Serializable]
    public struct L2
    {
        public float f00;
        public float f10;
        public float f20;

        public float f01;
        public float f11;
        public float f21;

        public float f02;
        public float f12;
        public float f22;

        public float f03;
        public float f13;
        public float f23;

        public float f04;
        public float f14;
        public float f24;

        public float f05;
        public float f15;
        public float f25;

        public float f06;
        public float f16;
        public float f26;

        public float f07;
        public float f17;
        public float f27;

        public float f08;
        public float f18;
        public float f28;

        public SphericalHarmonicsL2 GetSH()
        {
            var sh = new SphericalHarmonicsL2();

            sh[0,0] = f00;
            sh[1,0] = f10;
            sh[2,0] = f20;

            sh[0,1] = f01;
            sh[1,1] = f11;
            sh[2,1] = f21;

            sh[0,2] = f02;
            sh[1,2] = f12;
            sh[2,2] = f22;

            sh[0,3] = f03;
            sh[1,3] = f13;
            sh[2,3] = f23;

            sh[0,4] = f04;
            sh[1,4] = f14;
            sh[2,4] = f24;

            sh[0,5] = f05;
            sh[1,5] = f15;
            sh[2,5] = f25;

            sh[0,6] = f06;
            sh[1,6] = f16;
            sh[2,6] = f26;

            sh[0,7] = f07;
            sh[1,7] = f17;
            sh[2,7] = f27;

            sh[0,8] = f08;
            sh[1,8] = f18;
            sh[2,8] = f28;

            return sh;
        }

        public void SetSH(SphericalHarmonicsL2 sh)
        {
            f00 = sh[0,0];
            f10 = sh[1,0];
            f20 = sh[2,0];

            f01 = sh[0,1];
            f11 = sh[1,1];
            f21 = sh[2,1];

            f02 = sh[0,2];
            f12 = sh[1,2];
            f22 = sh[2,2];

            f03 = sh[0,3];
            f13 = sh[1,3];
            f23 = sh[2,3];

            f04 = sh[0,4];
            f14 = sh[1,4];
            f24 = sh[2,4];

            f05 = sh[0,5];
            f15 = sh[1,5];
            f25 = sh[2,5];

            f06 = sh[0,6];
            f16 = sh[1,6];
            f26 = sh[2,6];

            f07 = sh[0,7];
            f17 = sh[1,7];
            f27 = sh[2,7];
            
            f08 = sh[0,8];
            f18 = sh[1,8];
            f28 = sh[2,8];
        }
    };

#if BAKERY_STORE_OUTSIDE_OF_SCENE
#else
    public L2[] prevBakedProbes;
    public Vector3[] prevBakedProbePos;
#endif

#endif

    public bool refreshOnAwakeAndStart = true;

    public void Awake()
    {
        if (!refreshOnAwakeAndStart) return;
        ftLightmaps.RefreshScene(gameObject.scene, this, false, true, false);
    }

    public void Start()
    {
        if (!refreshOnAwakeAndStart) return;
        // Unity can for some reason alter lightmapIndex after the scene is loaded in a multi-scene setup, so fix that
#if UNITY_2021_1_OR_NEWER
         ftLightmaps.RefreshScene(gameObject.scene, this, false, false, false); // new Unity can destroy lightmaps after Awake if the lighting data asset is set
#endif
        ftLightmaps.RefreshScene2(gameObject.scene, this, false);//, appendOffset);

#if VALIDATE_MULTIPLE_STORAGES
        if (sceneToStorage == null) sceneToStorage = new Dictionary<Scene, ftLightmapsStorage>();
        if (gameObject.name == "!ftraceLightmaps")
        {
            ftLightmapsStorage existing;
            sceneToStorage.TryGetValue(gameObject.scene, out existing);
            if (existing != null && existing != this)
            {
                Debug.LogError("Multiple lightmap storages detected. Try Bakery->Utilities->Clear baked data (Data and Settings) and rebaking. If you remember a specific sequence of actions leading to this error, please report to https://github.com/guycalledfrank/bakery-issues/issues");
            }
            sceneToStorage[gameObject.scene] = this;
        }
#endif
    }

    void OnDestroy()
    {
        ftLightmaps.UnloadScene(this);
    }
}
