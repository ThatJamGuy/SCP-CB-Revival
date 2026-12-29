#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

public class BakeryProjectSettings : ScriptableObject
{
    // Affects texture import settings for lightmaps
    [SerializeField]
    public bool mipmapLightmaps = false;

    // Use PNG instead of TGA for shadowmasks, directions and L1 maps?
    // 'Asset' converts to Unity's own format. It is possible to limit the mipmap count here.
    public enum FileFormat
    {
        TGA = 0,
        PNG = 1,
        Asset = 2
    }
    [SerializeField]
    public FileFormat format8bit = FileFormat.TGA;

    // Use .hdr files or Unity assets for color/RNM/L0 lightmaps
    public enum FileFormatHDR
    {
        HDR = 0,
        Asset = 1,
        EXR = 2
    }

    public enum Rounding
    {
        ToSmaller = 0,
        ToLarger = 1
    }

    [SerializeField]
    public FileFormatHDR formatHDR = FileFormatHDR.HDR;

    // Compress lightmaps?
    public enum Compression
    {
        CompressButAllowOverridingAsset = 0, // default behaviour
        ForceCompress = 1,
        ForceNoCompress = 2
    }
    [SerializeField]
    public Compression lightmapCompression = Compression.CompressButAllowOverridingAsset;

    // Max mipmap count when format8bit or formatHDR are set to Asset
    [SerializeField]
    public int maxAssetMip = 100;

    // Use high quality compression for directional and SH L1 maps? (on desktop, high = BC7, not high = DXT1)
    [SerializeField]
    public bool dirHighQuality = true;

    // Padding values for atlas packers
    [SerializeField]
    public int texelPaddingForDefaultAtlasPacker = 3;
    [SerializeField]
    public int texelPaddingForXatlasAtlasPacker = 1;

    // Scales resolution for alpha Meta Pass maps
    [SerializeField]
    public int alphaMetaPassResolutionMultiplier = 2;

    // Render mode for all volumes in the scene. Defaults to Auto, which uses global scene render mode.
    [SerializeField]
    public int volumeRenderMode = 1000;//BakeryLightmapGroup.RenderMode.Auto;

    // Should previously rendered Bakery lightmaps be deleted before the new bake?
    // Turned off by default because I'm scared of deleting anything
    [SerializeField]
    public bool deletePreviousLightmapsBeforeBake = false;

    // Print information about the bake process to console?
    [System.FlagsAttribute]
    public enum LogLevel
    {
        Nothing = 0,
        Info = 1,   // print to Debug.Log
        Warning = 2 // print to Debug.LogWarning
    }
    [SerializeField]
    public int logLevel = (int)(LogLevel.Info | LogLevel.Warning);

    // Make it work more similar to original Unity behaviour
    [SerializeField]
    public bool alternativeScaleInLightmap = false;

    // How texels are rounded
    [SerializeField]
    public Rounding texelRoundingBehaviour = Rounding.ToSmaller;

    // Another approach to maintain better texel uniformity, suggested by Jan
    [SerializeField]
    public bool alternativeGroupPacking = false;

    // Make xatlas align charts to 4x4 block boundaries to make texture compression happy
    [SerializeField]
    public bool alignToTextureBlocksWithXatlas = true;

    // Should we adjust sample positions to prevent incorrect shadowing on very low-poly meshes with smooth normals?
    [SerializeField]
    public bool generateSmoothPos = true;

    [SerializeField]
    public bool perTriangleSmoothPos = true;

    [SerializeField]
    public bool fullyCorrectSmoothPos = false;

    // Use renderer.receiveGI
    [SerializeField]
    public bool takeReceiveGIIntoAccount = true;

    // Remove ringing in Legacy light probes?
    [SerializeField]
    public bool removeRinging = false;

    // Remove directional/point light ringing in Legacy light probes?
    [SerializeField]
    public bool removeDirectRinging = true;

    // Deringing parameter for L2 light probes / APVs
    [SerializeField]
    public int deringL2MaxLaplacian = 0;

    // Render ref probes automatically after the lightmap render?
    [SerializeField]
    public bool autoRenderRefProbes = false;

    // Use the old volume position adjustment algorithm?
    [SerializeField]
    public bool legacyFixPos3D = false;

    // Use new fast LOD tracing technique?
    [SerializeField]
    public bool optimizedLODs = true;

    // Enable "streaming" option on the texture importer?
    [SerializeField]
    public bool streamingMipmaps = false;

    // Set the "streaming priority" on the texture importer
    [SerializeField]
    public int streamingPriority = 0;

    [SerializeField]
    public TextureImporterFormat forceSpecificColorFormat = (TextureImporterFormat)(-1);

    [SerializeField]
    public TextureImporterFormat forceSpecificDirFormat = (TextureImporterFormat)(-1);

    [SerializeField]
    public TextureImporterFormat forceSpecificMaskFormat = (TextureImporterFormat)(-1);

    // Don't wait for the manual "Get data" click
    [SerializeField]
    public bool autoServerGetData = false;

    // Run on multiple GPUs
    [SerializeField]
    public bool multiGPULaunch = false;

    // Put map/renderer links into LightingDataAssets for improved startup performance
    [SerializeField]
    public bool newLightingDataPatch = false;

#if UNITY_7000_0_OR_NEWER
    // URP on Unity 7 divides by PI in the shader, so compensate for it on the light intensity level
    [SerializeField]
    public bool compensatePi = true;
#endif
}

#endif
