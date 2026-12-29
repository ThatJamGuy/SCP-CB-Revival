#if UNITY_6000_7_OR_NEWER
#pragma warning disable UAL0010
#pragma warning disable UAL0013
#endif

#if UNITY_EDITOR

//#define SUPPORT_MBLOCKS

using UnityEngine;
using UnityEditor;
using System.IO;
using System.Reflection;
using System.Collections.Generic;

public class ftUVGBufferGen
{
    static RenderTexture rtAlbedo, rtEmissive, rtNormal, rtAlpha, rtGloss;
    public static Texture2D texAlbedo, texEmissive, texNormal, texBestFit, texAlpha, texGloss;
    //static GameObject dummyCamGO;
    //static Camera dummyCam;
    static float texelSize;
    //static Vector4 shaBlack, shaWhite;
    static Material matFromRGBM;
    static Material matDilate, matMultiply;
    static bool emissiveEnabled = false;
    static bool normalEnabled = false;
    static bool alphaEnabled = false;
    static bool glossEnabled = false;
    static Vector4 metaControl, metaControlAlbedo, metaControlEmission, metaControlNormal, metaControlAlpha, metaControlGloss;
    static Material fallbackMat, normalMat, glossMat, blackMat;
    static int fallbackMatMetaPass;
    static BakeryProjectSettings pstorage;

    public static float[] vertexBakeSamples;
    static int vertexBakeSampleCounter;

    const int PASS_ALBEDO = 0;
    const int PASS_EMISSIVE = 1;
    const int PASS_NORMAL = 2;
    const int PASS_ALPHA = 3;
    const int PASS_GLOSS = 4;
    const int PASS_COUNT = 5; // just a marker

#if SUPPORT_MBLOCKS
    static Material activeMaterial;
    static int activeMaterialPass;
    static MaterialPropertyBlock mb = new MaterialPropertyBlock();
#endif
    static Material tmpMaterial;

    static ComputeShader csFindMaxValue;
    static int kernelMaxValTex = -1;
    static int kernelMaxValBuff = -1;
    static ComputeBuffer[] tempBuffer;
    static int[] tempBufferWidth;

    static ComputeShader csFindPalette;
    static int kernelFind, kernelFindFinal, kernelClear, kernelUnsetBits;
    static uint[] initBounds;
    static uint[] palette;
    static ComputeBuffer[] kbounds;
    static int buffID;

    const int palleteSize = 256;
    const int maxLMIDs = 256; // one kbounds/palette is stored per LMIDs

    public static float[] uvOffset =
    {
        -2, -2,
        2, -2,
        -2, 2,
        2, 2,

        -1, -2,
        1, -2,
        -2, -1,
        2, -1,
        -2, 1,
        2, 1,
        -1, 2,
        1, 2,

        -2, 0,
        2, 0,
        0, -2,
        0, 2,

        -1, -1,
        1, -1,
        -1, 0,
        1, 0,
        -1, 1,
        1, 1,
        0, -1,
        0, 1,

        0, 0
    };

    struct VMeshKey
    {
        public Mesh mesh;
        public bool vertexBake;
        public int vertexSamplingDensity;
    };

    static Dictionary<VMeshKey, Mesh> meshToVLMesh;
    static VMeshKey tmpKey;

    static public void UpdateMatrix(Matrix4x4 worldMatrix, float offsetX, float offsetY)//Matrix4x4 worldMatrix)
    {
        // Generate a projection matrix similar to LoadOrtho
        /*var dummyCamGO = new GameObject();
        dummyCamGO.name = "dummyCam";
        var dummyCam = dummyCamGO.AddComponent<Camera>();
        dummyCam.cullingMask = 0;
        dummyCam.orthographic = true;
        dummyCam.orthographicSize = 0.5f;
        dummyCam.nearClipPlane = -10;
        dummyCam.aspect = 1;
        var proj = dummyCam.projectionMatrix;
        var c3 = proj.GetColumn(3);
        proj.SetColumn(3, new Vector4(-1, -1, c3.z, c3.w));
        Debug.Log(proj);*/

        var proj = new Matrix4x4();
        proj.SetRow(0, new Vector4(2.00000f,  0.00000f, 0.00000f, -1.00000f + offsetX));
        proj.SetRow(1, new Vector4(0.00000f,  2.00000f, 0.00000f, -1.00000f + offsetY));
        proj.SetRow(2, new Vector4(0.00000f,  0.00000f, -0.00198f,    -0.98f));
        proj.SetRow(3, new Vector4(0.00000f,  0.00000f, 0.00000f, 1.00000f));

        //if (ftBuildGraphics.unityVersionMajor < 2018) // Unity 2018 stopped multiplying vertices by world matrix in meta pass
        //{
#if UNITY_2018_1_OR_NEWER
#else
            proj = proj * worldMatrix.inverse;
#endif
        //}

        // If Camera.current is set, multiply our matrix by the inverse of its view matrix
        if (Camera.current != null)
        {
            proj = proj * Camera.current.worldToCameraMatrix.inverse;
        }

        GL.LoadProjectionMatrix(proj);
    }

    static Mesh GenerateVertexBakeSamples(Mesh mesh, int vertexSamplingDensity, Vector3[] wpos)
    {
        int vertexCount = mesh.vertexCount;
        var verts = wpos;//mesh.vertices;
        var normals = mesh.normals;
        var uv = mesh.uv;
        bool hasUV = uv != null && uv.Length > 0;
        Vector2 tA = Vector2.zero;
        Vector2 tB = Vector2.zero;
        Vector2 tC = Vector2.zero;
        int newVertexCount = ftBuildGraphics.GetNumVertexSamples(mesh, vertexSamplingDensity);
        var newMesh = new Mesh();
        if (newVertexCount > 65000)
        {
#if UNITY_2017_3_OR_NEWER
            newMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
#else
            ftBuildGraphics.DebugLogError("Using this vertexSamplingDensity value (" + vertexSamplingDensity + ") on this mesh (" + mesh.name + ") results in more than 65000 new vertices. Please lower the value, split the mesh, or use Unity >= 2017.3. Alternatively, annoy me via email, so I fix it.");
            return null;
#endif
        }
        var newVerts = new Vector3[newVertexCount];
        var newNormals = new Vector3[newVertexCount];
        var newUV = new Vector2[newVertexCount];
        int subMeshCount = mesh.subMeshCount;
        int sampleCount = 0;
        UnityEngine.Random.InitState(vertexCount); // instead of storing barycentrics we will regenerate them
        for(int subMesh=0; subMesh<subMeshCount; subMesh++)
        {
            var inds = mesh.GetIndices(subMesh);
            int tris = inds.Length / 3;
            for(int tri=0; tri<tris; tri++)
            {
                var A = verts[inds[tri*3]];
                var B = verts[inds[tri*3+1]];
                var C = verts[inds[tri*3+2]];
                
                var nA = normals[inds[tri*3]];
                var nB = normals[inds[tri*3+1]];
                var nC = normals[inds[tri*3+2]];

                if (hasUV)
                {
                    tA = uv[inds[tri*3]];
                    tB = uv[inds[tri*3+1]];
                    tC = uv[inds[tri*3+2]];
                }

                for(int i=0; i<vertexSamplingDensity; i++)
                {
                    float rndA = UnityEngine.Random.value;
                    float rndB = UnityEngine.Random.value;
                    float rndC = UnityEngine.Random.value;

                    float baryA = 1.0f - Mathf.Sqrt(rndA);
                    float baryB = Mathf.Sqrt(rndA) * (1.0f - rndB);
                    float baryC = Mathf.Sqrt(rndA) * rndB;
            
                    //var testPos = new Vector3[3];
                    //testPos[0] = A;
                    //testPos[1] = B;
                    //testPos[2] = C;
                    //var testNormal = new Vector3[3];
                    //testNormal[0] = nA;
                    //testNormal[1] = nB;
                    //testNormal[2] = nC;

                    newVerts[sampleCount]   = baryA * A + baryB * B + baryC * C;
                    newNormals[sampleCount] = baryA * nA + baryB * nB + baryC * nC;
                    newUV[sampleCount] = baryA * tA + baryB * tB + baryC * tC;

                    vertexBakeSamples[vertexBakeSampleCounter*4] = newVerts[sampleCount].x;
                    vertexBakeSamples[vertexBakeSampleCounter*4+1] = newVerts[sampleCount].y;
                    vertexBakeSamples[vertexBakeSampleCounter*4+2] = newVerts[sampleCount].z;

                    sampleCount++;
                    vertexBakeSampleCounter++;
                }
                
            }
        }
        newMesh.vertices = newVerts;
        newMesh.normals = newNormals;
        newMesh.uv = newUV;
        newMesh.subMeshCount = subMeshCount;
        int offset = 0;
        for(int subMesh=0; subMesh<subMeshCount; subMesh++)
        {
            int tris = (int)mesh.GetIndexCount(subMesh)/3;
            int samples = tris * vertexSamplingDensity;
            var newIndices = new int[samples];
            for(int i=0; i<samples; i++)
            {
                newIndices[i] = offset + i;
            }
            offset += samples;
            newMesh.SetIndices(newIndices, MeshTopology.Points, subMesh, false);
        }

        return newMesh;
    }

    static RenderTextureFormat GetEmissiveRTFormat()
    {
        return (!ftRenderLightmap.adaptiveLightScale && ftRenderLightmap.lightScale == 1.0f) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGBFloat;
    }

    static TextureFormat GetEmissiveTexFormat()
    {
        return (!ftRenderLightmap.adaptiveLightScale && ftRenderLightmap.lightScale == 1.0f) ? TextureFormat.RGBAHalf : TextureFormat.RGBAFloat;
    }

    static public Texture2D GetPalette()
    {
        var buff = kbounds[buffID];
        buff.GetData(palette);
        var p = new Color32[palleteSize * maxLMIDs];
        //Debug.LogError("maxLMIDs: "+maxLMIDs);
        for(int i=0; i<palleteSize * maxLMIDs; i++)
        {
            if (palette[i*4+3] == 0) continue;
            p[i].r = (byte)(palette[i*4+0] / palette[i*4+3]);
            p[i].g = (byte)(palette[i*4+1] / palette[i*4+3]);
            p[i].b = (byte)(palette[i*4+2] / palette[i*4+3]);
            p[i].a = 255;
            //if (i < palleteSize) Debug.LogError("Palette "+i+": "+(p[i].r/255.0f)+", "+(p[i].g/255.0f)+", "+(p[i].b/255.0f));
        }
        var tex = new Texture2D(palleteSize, maxLMIDs, TextureFormat.RGBA32, false, false);
        tex.SetPixels32(p);
        tex.Apply();
        return tex;
    }

    static public void FinishUVGBufferGloss()
    {
        if (kbounds != null)
        {
            for(int i=0; i<2; i++)
            {
                if (kbounds[i] != null) kbounds[i].Release();
            }
            kbounds = null;
        }
        buffID = 0;
    }

    static public void StartUVGBuffer(int size, bool hasEmissive, bool hasNormal, int vertexBakeSampleBufferSize = 0)
    {
        emissiveEnabled = hasEmissive;
        normalEnabled = hasNormal;
        alphaEnabled = false;
        glossEnabled = false;

        vertexBakeSampleCounter = 0;
        if (vertexBakeSampleBufferSize > 0)
        {
            vertexBakeSamples = new float[vertexBakeSampleBufferSize * 4];
        }

        rtAlbedo = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        texAlbedo = new Texture2D(size, size, TextureFormat.RGBA32, false, false);

        Graphics.SetRenderTarget(rtAlbedo);
        GL.Clear(true, true, new Color(0,0,0,0));

        if (hasEmissive)
        {
            rtEmissive = new RenderTexture(size, size, 0, GetEmissiveRTFormat(), RenderTextureReadWrite.Linear);
            texEmissive = new Texture2D(size, size, GetEmissiveTexFormat(), false, true);
            Graphics.SetRenderTarget(rtEmissive);
            GL.Clear(true, true, new Color(0,0,0,0));
        }

        if (hasNormal)
        {
            rtNormal = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            texNormal = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            Graphics.SetRenderTarget(rtNormal);
            GL.Clear(true, true, new Color(0,0,0,0));
        }

        //GL.sRGBWrite = true;//!hasEmissive;
        GL.invertCulling = false;
        GL.PushMatrix();
        //GL.LoadOrtho();
        //UpdateMatrix();
        /*float ambR, ambG, ambB;
        //ambR = ambG = ambB = emissiveOnly ? 0 : 1;
        Shader.SetGlobalVector("unity_SHBr", Vector4.zero);
        Shader.SetGlobalVector("unity_SHBg", Vector4.zero);
        Shader.SetGlobalVector("unity_SHBb", Vector4.zero);
        Shader.SetGlobalVector("unity_SHC", Vector4.zero);*/
        texelSize = (1.0f / size) / 5;
        //shaBlack = new Vector4(0,0,0,0);
        //shaWhite = new Vector4(0,0,0,1);
        metaControl = new Vector4(1,0,0,0);
        metaControlAlbedo = new Vector4(1,0,0,0);
        metaControlEmission = new Vector4(0,1,0,0);
        metaControlNormal = new Vector4(0,0,1,0);
        metaControlAlpha = new Vector4(0,0,0,1);
        metaControlGloss = new Vector4(0,0,0,0);
        Shader.SetGlobalVector("unity_MetaVertexControl", metaControl);
        Shader.SetGlobalFloat("unity_OneOverOutputBoost", 1.0f);
        Shader.SetGlobalFloat("unity_MaxOutputValue", 10000000.0f);
        Shader.SetGlobalFloat("unity_UseLinearSpace", PlayerSettings.colorSpace == ColorSpace.Linear ? 1.0f : 0.0f);
    }

    static public void InitAlphaBuffer(int size)
    {
        alphaEnabled = true;
        rtAlpha = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        rtAlpha.name = "BakeryRTAlpha";
        texAlpha = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        texAlpha.name = "BakeryTexAlpha";
        Graphics.SetRenderTarget(rtAlpha);
        GL.Clear(true, true, new Color(0,0,0,0));
    }

#if SUPPORT_MBLOCKS
        static void OverrideColor(MaterialPropertyBlock mb, string pname)
        {
    #if UNITY_2021_1_OR_NEWER
            if (!mb.HasColor(pname)) return;
            tmpMaterial.SetColor(pname, mb.GetColor(pname));
    #else
    
        #if UNITY_2017_3_OR_NEWER
                var v = mb.GetColor(pname);
                if (v.r == 0 && v.g == 0 && v.b == 0 && v.a == 0) return; // not the best workaround - can't override with 0 on < 2021.1
                tmpMaterial.SetColor(pname, v);
        #else
            var v = mb.GetVector(pname);
            if (v.x == 0 && v.y == 0 && v.z == 0 && v.w == 0) return; // not the best workaround - can't override with 0 on < 2021.1
            tmpMaterial.SetVector(pname, v);
        #endif

    #endif
        }

        static void OverrideVector(MaterialPropertyBlock mb, string pname)
        {
    #if UNITY_2021_1_OR_NEWER
            if (!mb.HasVector(pname)) return;
            tmpMaterial.SetVector(pname, mb.GetVector(pname));
    #else
            var v = mb.GetVector(pname);
            if (v.x == 0 && v.y == 0 && v.z == 0 && v.w == 0) return; // not the best workaround - can't override with 0 on < 2021.1
            tmpMaterial.SetVector(pname, v);
    #endif
        }

        static void OverrideFloat(MaterialPropertyBlock mb, string pname)
        {
    #if UNITY_2021_1_OR_NEWER
            if (!mb.HasFloat(pname)) return;
            tmpMaterial.SetFloat(pname, mb.GetFloat(pname));
    #else
            var v = mb.GetFloat(pname);
            if (v == 0) return; // not the best workaround - can't override with 0 on < 2021.1
            tmpMaterial.SetFloat(pname, v);
    #endif
        }

        static void OverrideTexture(MaterialPropertyBlock mb, string pname)
        {
    #if UNITY_2021_1_OR_NEWER
            if (!mb.HasTexture(pname)) return;
            tmpMaterial.SetTexture(pname, mb.GetTexture(pname));
    #else
            var v = mb.GetTexture(pname);
            if (v == null) return;
            tmpMaterial.SetTexture(pname, v);
    #endif
        }
#endif

    static void DrawWithOverrides(Renderer renderer, Mesh m, ref Matrix4x4 worldMatrix, int i)
    {
#if SUPPORT_MBLOCKS

    #if UNITY_2018_1_OR_NEWER
            if (renderer.HasPropertyBlock())
    #endif
            {

            //#if UNITY_2018_1_OR_NEWER
              //  renderer.GetPropertyBlock(mb, i);
            //#else
                renderer.GetPropertyBlock(mb);
            //#endif

                var shader = activeMaterial.shader;
                if ((!mb.isEmpty) && activeMaterial != null && shader != null)
                {
                    tmpMaterial = new Material(activeMaterial);

                    int numPropsInShader = ShaderUtil.GetPropertyCount(shader);
                    for(int j=0; j<numPropsInShader; j++)
                    {
                        var pname = ShaderUtil.GetPropertyName(shader, j);
                        int ptype = (int)ShaderUtil.GetPropertyType(shader, j);
                        if (ptype == 0) // color
                        {
                            OverrideColor(mb, pname);
                        }
                        else if (ptype == 1) // vector
                        {
                            OverrideVector(mb, pname);
                        }
                        else if (ptype == 2) // float
                        {
                            OverrideFloat(mb, pname);
                        }
                        else if (ptype == 4) // TexEnv
                        {
                            OverrideTexture(mb, pname);
                        }
                    }

                    tmpMaterial.SetPass(activeMaterialPass);
                }
            }
#endif
        Graphics.DrawMeshNow(m, worldMatrix, i);
    }

    static public void RenderUVGBuffer(Mesh mesh, Renderer renderer, Vector4 scaleOffset, Transform worldTransform, bool vertexBake, int vertexSamplingDensity, Vector3[] tformedPos,
        Vector2[] uvOverride, bool terrainNormals = false, bool metaAlpha = false, BakeryCaustic glossObj = null)
    {
        var worldMatrix = worldTransform.localToWorldMatrix;

        if (pstorage == null) pstorage = ftLightmaps.GetProjectSettings();

        if (metaAlpha && !alphaEnabled)
        {
            int res = rtAlbedo.width * pstorage.alphaMetaPassResolutionMultiplier;
            if (res > 8192) res = 8192;
            InitAlphaBuffer(res);
        }

        bool hasGloss = glossObj != null;

        if (hasGloss && !glossEnabled)
        {
            rtGloss = new RenderTexture(rtAlbedo.width, rtAlbedo.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            texGloss = new Texture2D(rtAlbedo.width, rtAlbedo.height, TextureFormat.RGBA32, false, true);
            Graphics.SetRenderTarget(rtGloss);
            GL.Clear(true, true, new Color(1,1,1,1));
            glossEnabled = true;
        }

        Material[] materials = renderer.sharedMaterials;

        var m = mesh;
        if (uvOverride != null)
        {
            if (meshToVLMesh == null)
            {
                meshToVLMesh = new Dictionary<VMeshKey, Mesh>();
                tmpKey = new VMeshKey();
            }
            tmpKey.mesh = mesh;
            tmpKey.vertexBake = vertexBake;
            tmpKey.vertexSamplingDensity = vertexSamplingDensity;
            if (!meshToVLMesh.TryGetValue(tmpKey, out m))
            {
                if (vertexBake && vertexSamplingDensity > 1)
                {
                    m = GenerateVertexBakeSamples(mesh, vertexSamplingDensity, tformedPos);
                }
                else
                {
                    m = Mesh.Instantiate(mesh);
                    if (vertexBake)
                    {
                        for(int i=0; i<mesh.subMeshCount; i++)
                        {
                            var indices = m.GetIndices(i);
                            m.SetIndices(indices, MeshTopology.Points, i, false);
                        }
                    }
                }
                meshToVLMesh[tmpKey] = m;
            }
            m.uv2 = uvOverride;
        }

        //var scaleOffsetFlipped = new Vector4(scaleOffset.x, -scaleOffset.y, scaleOffset.z, 1.0f - scaleOffset.w);

        //UpdateMatrix(worldMatrix);

        for(int pass=0; pass<PASS_COUNT; pass++)
        {
            if (pass == PASS_EMISSIVE && !emissiveEnabled) continue;
            if (pass == PASS_NORMAL && !normalEnabled) continue;
            
            if (pass == PASS_ALPHA && !alphaEnabled) continue; // per Start-End
            if (pass == PASS_ALPHA && !metaAlpha) continue; // per this object
            
            if (pass == PASS_GLOSS && !glossEnabled) continue; // per Start-End
            if (pass == PASS_GLOSS && !hasGloss) continue; // per this object


            if (pass == PASS_ALBEDO)
            {
                Graphics.SetRenderTarget(rtAlbedo);
            }
            else if (pass == PASS_EMISSIVE)
            {
                Graphics.SetRenderTarget(rtEmissive);
            }
            else if (pass == PASS_NORMAL)
            {
                Graphics.SetRenderTarget(rtNormal);
            }
            else if (pass == PASS_ALPHA)
            {
                Graphics.SetRenderTarget(rtAlpha);
            }
            else if (pass == PASS_GLOSS)
            {
                Graphics.SetRenderTarget(rtGloss);
            }

            for(int i=0; i<mesh.subMeshCount; i++)
            {
                if (materials.Length <= i) break;
                if (materials[i] ==  null) continue;
                if (materials[i].shader ==  null) continue;

                // Optionally skip emission
#if UNITY_7000_0_OR_NEWER
                var bakedFlag = MaterialGlobalIlluminationFlags.BakedEmission;
#else
                var bakedFlag = MaterialGlobalIlluminationFlags.BakedEmissive;
#endif
                bool passAsBlack = (pass == PASS_EMISSIVE && (materials[i].globalIlluminationFlags & bakedFlag) == 0);

                var rpTag = materials[i].GetTag("RenderPipeline", true, "");
                bool isHDRP = rpTag == "HDRenderPipeline";
                if (pass >= PASS_NORMAL) isHDRP = false; // custom meta shaders are not affected
                int bakeryPass = -1;

                if (pass < PASS_NORMAL)
                {
                    int metaPass = -1;
                    if (!materials[i].HasProperty("BAKERY_FORCE_NO_META"))
                    {
                        if (!passAsBlack)
                        {
                            metaPass = materials[i].FindPass("META");
                            if (metaPass < 0)
                            {
                                // Try finding another pass pass with "META" in it
                                for(int mpass=0; mpass<materials[i].passCount; mpass++)
                                {
                                    if (materials[i].GetPassName(mpass).IndexOf("META") >= 0)
                                    {
                                        metaPass = mpass;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                    Shader.SetGlobalVector("unity_LightmapST", scaleOffset);//(isHDRP) ? scaleOffsetFlipped : scaleOffset);
                    Shader.SetGlobalVector("unity_MetaFragmentControl", pass == PASS_ALBEDO ? metaControlAlbedo : metaControlEmission);

                    if (metaPass >= 0)
                    {
                        materials[i].SetPass(metaPass);
#if SUPPORT_MBLOCKS
                        activeMaterial = materials[i];
                        activeMaterialPass = metaPass;
#endif
                    }
                    else
                    {
                        if (passAsBlack)
                        {
                            if (blackMat == null)
                            {
                                blackMat = new Material(Shader.Find("Hidden/ftBlack"));
                            }
                            Shader.SetGlobalVector("unity_LightmapST", scaleOffset);
                            blackMat.SetPass(0);
#if SUPPORT_MBLOCKS
                            activeMaterial = blackMat;
                            activeMaterialPass = 0;
#endif
                        }
                        else
                        {
                            if (fallbackMat == null)
                            {
                                fallbackMat = new Material(Shader.Find("Standard"));
                                fallbackMat.EnableKeyword("_EMISSION");
                                fallbackMatMetaPass = fallbackMat.FindPass("META");
                            }
                            if ((pstorage.logLevel & (int)BakeryProjectSettings.LogLevel.Warning) != 0)
                            {
                                if (materials[i].name != "Hidden/ftFarSphere")
                                {
                                    Debug.LogWarning("Material " + materials[i].name + " doesn't have meta pass - maps are taken by name");
                                }
                            }
                            if (materials[i].HasProperty("_MainTex"))
                            {
                                fallbackMat.mainTexture = materials[i].GetTexture("_MainTex");
                            }
                            else if (materials[i].HasProperty("_BaseColorMap"))
                            {
                                // HDRP
                                fallbackMat.mainTexture = materials[i].GetTexture("_BaseColorMap");
                            }
                            else if (materials[i].HasProperty("_BaseMap"))
                            {
                                // URP
                                fallbackMat.mainTexture = materials[i].GetTexture("_BaseMap");
                            }
                            if (materials[i].HasProperty("_Color"))
                            {
                                fallbackMat.SetVector("_Color", materials[i].GetVector("_Color"));
                            }
                            else
                            {
                                fallbackMat.SetVector("_Color", Color.white);
                            }
                            if (materials[i].HasProperty("_EmissionMap"))
                            {
                                fallbackMat.SetTexture("_EmissionMap", materials[i].GetTexture("_EmissionMap"));
                            }
                            else
                            {
                                fallbackMat.SetTexture("_EmissionMap", null);
                            }
                            if (materials[i].HasProperty("_EmissionColor"))
                            {
                                fallbackMat.SetVector("_EmissionColor", materials[i].GetVector("_EmissionColor"));
                            }
                            else
                            {
                                fallbackMat.SetVector("_EmissionColor", Color.black);
                            }
                            fallbackMat.SetPass(fallbackMatMetaPass);
#if SUPPORT_MBLOCKS
                            activeMaterial = fallbackMat;
                            activeMaterialPass = fallbackMatMetaPass;
#endif
                        }
                    }
                }
                else if (pass == PASS_NORMAL)
                {
                    bool isURP = rpTag == "UniversalPipeline";

                    var metaPass = materials[i].FindPass("META_BAKERY");
                    bakeryPass = metaPass;

                    if (normalMat == null && metaPass < 0)
                    {
                        normalMat = new Material(Shader.Find("Hidden/ftUVNormalMap"));
                    }
                    if (texBestFit == null)
                    {
                        texBestFit = new Texture2D(1024, 1024, TextureFormat.RGBA32, false, true);
                        var edPath = ftLightmaps.GetEditorPath();
                        var fbestfit = new BinaryReader(File.Open(edPath + "NormalsFittingTexture_dds", FileMode.Open, FileAccess.Read));
                        fbestfit.BaseStream.Seek(128, SeekOrigin.Begin);
                        var bytes = fbestfit.ReadBytes(1024 * 1024 * 4);
                        fbestfit.Close();
                        texBestFit.LoadRawTextureData(bytes);
                        texBestFit.Apply();
                    }

                    if (metaPass < 0)
                    {
                        if (materials[i].HasProperty("_BumpMap"))
                        {
                            normalMat.SetTexture("_BumpMap", materials[i].GetTexture("_BumpMap"));
                            if (materials[i].HasProperty("_MainTex_ST"))
                            {
                                normalMat.SetVector("_BumpMap_scaleOffset", materials[i].GetVector("_MainTex_ST"));
                                //Debug.LogError(materials[i].GetVector("_MainTex_ST"));
                            }
                            else
                            {
                                normalMat.SetVector("_BumpMap_scaleOffset", new Vector4(1,1,0,0));
                            }
                        }
                        else if (materials[i].HasProperty("_NormalMap"))
                        {
                            normalMat.SetTexture("_BumpMap", materials[i].GetTexture("_NormalMap"));
                            normalMat.SetVector("_BumpMap_scaleOffset", new Vector4(1,1,0,0));
                        }
                        else
                        {
                            normalMat.SetTexture("_BumpMap", null);
                        }
                        normalMat.SetFloat("_IsTerrain", terrainNormals ? 1.0f : 0.0f);
                        normalMat.SetTexture("bestFitNormalMap", texBestFit);
                        normalMat.SetFloat("_IsPerPixel", (isURP||isHDRP) ? 1.0f : 0.0f);
                        normalMat.SetPass(0);
#if SUPPORT_MBLOCKS
                        activeMaterial = normalMat;
                        activeMaterialPass = 0;
#endif
                    }
                    else
                    {
                        materials[i].SetTexture("bestFitNormalMap", texBestFit);
                        materials[i].SetFloat("_IsPerPixel", (isURP||isHDRP) ? 1.0f : 0.0f);
                        materials[i].SetPass(metaPass);
#if SUPPORT_MBLOCKS
                        activeMaterial = materials[i];
                        activeMaterialPass = metaPass;
#endif
                    }
                    Shader.SetGlobalVector("unity_MetaFragmentControl", metaControlNormal);
                }
                else if (pass == PASS_ALPHA)
                {
                    // Unity does not output alpha in its meta pass, so only custom shaders are supported
                    var metaPass = materials[i].FindPass("META_BAKERY");
                    if (metaPass < 0)
                    {
                        Debug.LogError("BAKERY_META_ALPHA_ENABLE is set, but there is no META_BAKERY pass in " + materials[i].name);
                        continue;
                    }
                    bakeryPass = metaPass;
                    materials[i].SetPass(metaPass);
#if SUPPORT_MBLOCKS
                    activeMaterial = materials[i];
                    activeMaterialPass = metaPass;
#endif
                    Shader.SetGlobalVector("unity_MetaFragmentControl", metaControlAlpha);
                }
                else if (pass == PASS_GLOSS)
                {
                    // Unity does not output specular info in its meta pass, so only custom shaders are supported
                    var _mat = materials[i];
                    var metaPass = -1;//_mat.FindPass("META_BAKERY");
                    bakeryPass = metaPass;
                    if (metaPass < 0)
                    {
                        if (glossMat == null) glossMat = new Material(Shader.Find("Hidden/ftUVGlossMap"));
                        /*if (_mat.HasProperty("_MainTex"))
                        {
                            glossMat.SetTexture("_MainTex", _mat.GetTexture("_MainTex"));
                            if (_mat.HasProperty("_MainTex_ST"))
                            {
                                glossMat.SetVector("_MainTex_scaleOffset", _mat.GetVector("_MainTex_ST"));
                            }
                            else
                            {
                                glossMat.SetVector("_MainTex_scaleOffset", new Vector4(1,1,0,0));
                            }
                        }
                        if (_mat.HasProperty("_Metallic")) glossMat.SetFloat("_Metallic", _mat.GetFloat("_Metallic"));*/

                        glossMat.SetTexture("_MainTex", glossObj.texture);
                        var clr = glossObj.specularTint.linear;
                        glossMat.SetVector("_SpecularTint", new Vector4(clr.r, clr.g, clr.b, glossObj.smoothnessMul));

                        _mat = glossMat;
                        metaPass = 0;
                    }
                    _mat.SetPass(metaPass);
#if SUPPORT_MBLOCKS
                    activeMaterial = glossMat;
                    activeMaterialPass = metaPass;
#endif
                    Shader.SetGlobalVector("unity_MetaFragmentControl", metaControlGloss);
                }

                GL.sRGBWrite = pass == PASS_ALBEDO || pass == PASS_GLOSS;

                if (!vertexBake)
                {
                    for(int j=0; j<uvOffset.Length/2; j++)
                    {
                        if (pass < PASS_NORMAL)
                        {
                            UpdateMatrix(worldMatrix, uvOffset[j*2] * texelSize, uvOffset[j*2+1] * texelSize);
                        }
                        else
                        {
                            // TODO: use in HDRP as well
                            var srcVec = scaleOffset;//(isHDRP) ? scaleOffsetFlipped : scaleOffset;
                            var vec = new Vector4(srcVec.x, srcVec.y, srcVec.z + uvOffset[j*2] * texelSize, srcVec.w + uvOffset[j*2+1] * texelSize);
                            Shader.SetGlobalVector("unity_LightmapST", vec);
                            if (bakeryPass >= 0)
                            {
                                materials[i].SetPass(bakeryPass);
#if SUPPORT_MBLOCKS
                                activeMaterial = materials[i];
                                activeMaterialPass = bakeryPass;
#endif
                            }
                            else if (pass == PASS_GLOSS)
                            {
                                glossMat.SetPass(0);
#if SUPPORT_MBLOCKS
                                activeMaterial = glossMat;
                                activeMaterialPass = 0;
#endif
                            }
                            else
                            {
                                var s = worldTransform.lossyScale;
                                bool isFlipped = Mathf.Sign(s.x*s.y*s.z) < 0;
                                normalMat.SetFloat("_IsFlipped", isFlipped ? -1.0f : 1.0f);
                                normalMat.SetPass(0);
#if SUPPORT_MBLOCKS
                                activeMaterial = normalMat;
                                activeMaterialPass = 0;
#endif
                            }
                        }
                        DrawWithOverrides(renderer, m, ref worldMatrix, i);
                    }
                }
                else
                {
                    UpdateMatrix(worldMatrix, 0, 0);

                    DrawWithOverrides(renderer, m, ref worldMatrix, i);
                }
            }
        }
    }

    static public void EndUVGBuffer()
    {
        GL.PopMatrix();

        Graphics.SetRenderTarget(rtAlbedo);
        texAlbedo.ReadPixels(new Rect(0,0,rtAlbedo.width,rtAlbedo.height), 0, 0, false);
        texAlbedo.Apply();
        Graphics.SetRenderTarget(null);
        rtAlbedo.Release();

        if (emissiveEnabled)
        {
            Graphics.SetRenderTarget(rtEmissive);
            texEmissive.ReadPixels(new Rect(0,0,rtEmissive.width,rtEmissive.height), 0, 0, false);
            texEmissive.Apply();
            Graphics.SetRenderTarget(null);
            rtEmissive.Release();
        }

        if (normalEnabled)
        {
            Graphics.SetRenderTarget(rtNormal);
            texNormal.ReadPixels(new Rect(0,0,rtNormal.width,rtNormal.height), 0, 0, false);
            texNormal.Apply();
            Graphics.SetRenderTarget(null);
            rtNormal.Release();
        }

        if (alphaEnabled)
        {
            Graphics.SetRenderTarget(rtAlpha);
            texAlpha.ReadPixels(new Rect(0,0,rtAlpha.width,rtAlpha.height), 0, 0, false);
            texAlpha.Apply();
            Graphics.SetRenderTarget(null);
            rtAlpha.Release();
            rtAlpha = null;
        }

        if (glossEnabled)
        {
            Graphics.SetRenderTarget(rtGloss);
            texGloss.ReadPixels(new Rect(0,0,rtGloss.width,rtGloss.height), 0, 0, false);
            texGloss.Apply();
            Graphics.SetRenderTarget(null);
            rtGloss.Release();
            rtGloss = null;
        }

        if (meshToVLMesh != null)
        {
            foreach(var pair in meshToVLMesh)
            {
                if (pair.Value != null) Object.DestroyImmediate(pair.Value);
            }
            meshToVLMesh = null;
        }
    }

    static public Texture2D DecodeFromRGBM(Texture2D emissive)
    {
        var rt = new RenderTexture(emissive.width, emissive.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        var tex = new Texture2D(emissive.width, emissive.height, TextureFormat.RGBAHalf, false, true);

        if (matFromRGBM == null) matFromRGBM = new Material(Shader.Find("Hidden/ftRGBM2Half"));

        Graphics.SetRenderTarget(rt);
        GL.sRGBWrite = false;

        matFromRGBM.SetTexture("_MainTex", emissive);

        Graphics.Blit(emissive, rt, matFromRGBM);

        tex.ReadPixels(new Rect(0,0,rt.width,rt.height), 0, 0, false);
        tex.Apply();

        Graphics.SetRenderTarget(null);
        rt.Release();
        Object.DestroyImmediate(emissive);

        return tex;
    }

    static public void Dilate(Texture2D albedo, int pass = 0)
    {
        if (matDilate == null) matDilate = new Material(Shader.Find("Hidden/ftDilate"));

        RenderTexture rt, rt2;
        if (albedo.format == TextureFormat.RGBA32)
        {
            rt = new RenderTexture(albedo.width, albedo.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt2 = new RenderTexture(albedo.width, albedo.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        }
        else
        {
            rt = new RenderTexture(albedo.width, albedo.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            rt2 = new RenderTexture(albedo.width, albedo.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        }

        GL.sRGBWrite = albedo.format == TextureFormat.RGBA32;
        Graphics.Blit(albedo, rt, matDilate, pass);

        for(int i=0; i<8; i++)
        {
            Graphics.Blit(rt, rt2, matDilate, pass);
            Graphics.Blit(rt2, rt, matDilate, pass);
        }

        Graphics.SetRenderTarget(rt);
        albedo.ReadPixels(new Rect(0,0,rt.width,rt.height), 0, 0, false);
        albedo.Apply();

        Graphics.SetRenderTarget(null);
        rt.Release();
        rt2.Release();
    }

    static public void CombineGloss(Texture2D emissive, Texture2D albedo, Texture2D gloss, int lmid)
    {
        // ----- Find most used specular color values and convert to palette -----
        // this version will clump similar colors together...
        if (kbounds == null)
        {
            kbounds = new ComputeBuffer[2];
            palette = new uint[palleteSize*4 * maxLMIDs];
            if (initBounds == null)
            {
                // uniformly distributed points across all colors
                initBounds = new uint[palleteSize*4 * maxLMIDs];
                const float lowDiscrepancy = 1.2207440846057596f;
                const float invLowDiscrepancy = 1.0f / lowDiscrepancy;
                const float invLowDiscrepancy2 = 1.0f / (lowDiscrepancy * lowDiscrepancy);
                const float invLowDiscrepancy3 = 1.0f / (lowDiscrepancy * lowDiscrepancy * lowDiscrepancy);
                for(int i=0; i<palleteSize; i++)
                {
                    // uniform centroids
                    float x = i*invLowDiscrepancy + 0.5f;
                    float y = i*invLowDiscrepancy2 + 0.5f;
                    float z = i*invLowDiscrepancy3 + 0.5f;
                    initBounds[i*4+0] = (uint)((x - Mathf.Floor(x)) * 256);
                    initBounds[i*4+1] = (uint)((y - Mathf.Floor(y)) * 256);
                    initBounds[i*4+2] = (uint)((z - Mathf.Floor(z)) * 256);

                    // init to random centroid
                    //initBounds[i*4+0] = (uint)Random.Range(0, palleteSize);
                    //initBounds[i*4+1] = (uint)Random.Range(0, palleteSize);
                    //initBounds[i*4+2] = (uint)Random.Range(0, palleteSize);

                    //var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    //go.transform.position = new Vector3(initBounds[i*4+0], initBounds[i*4+1], initBounds[i*4+2]);

                    initBounds[i*4+3] = 1;
                }
                // copy to other LMIDs
                for(int j=1; j<maxLMIDs; j++)
                {
                    for(int i=0; i<palleteSize*4; i++)
                    {
                        initBounds[j*palleteSize*4 + i] = initBounds[i];
                    }
                }
            }
            for(int i=0; i<2; i++)
            {
                kbounds[i] = new ComputeBuffer(palleteSize * maxLMIDs, 16); // centroid + divisor per entry
            }
            kbounds[0].SetData(initBounds);
            kbounds[1].SetData(palette); // zero
        }

        // prevent same color being counted twice
        int numUsedBits = (256*256*256)/32;
        var usedBuff = new ComputeBuffer(numUsedBits, 4);
        usedBuff.SetData(new int[numUsedBits]);

        if (csFindPalette == null)
        {
            var bakeryEditorPath = ftLightmaps.GetEditorPath();
            csFindPalette = AssetDatabase.LoadAssetAtPath(bakeryEditorPath + "shaderSrc/ftFindPalette.compute", typeof(ComputeShader)) as ComputeShader;
            if (csFindPalette == null)
            {
                Debug.LogError("Can't find ftFindPalette");
                return;
            }
            kernelFind =  csFindPalette.FindKernel("CSFind");
            kernelFindFinal =  csFindPalette.FindKernel("CSFindFinal");
            kernelClear = csFindPalette.FindKernel("CSClear");
            kernelUnsetBits = csFindPalette.FindKernel("CSUnsetBits");
        }

        // pointers to palette
        var glossEncoded = new RenderTexture(gloss.width, gloss.height, 0, RenderTextureFormat.RInt, RenderTextureReadWrite.Linear);
        glossEncoded.useMipMap = false;
        glossEncoded.autoGenerateMips = false;
        glossEncoded.enableRandomWrite = true;
        glossEncoded.Create();

        // assign colors to closest centroids
        // final pass writes centroid IDs + does 1px dilate
        const int iters = 3;
        //csFindPalette.SetFloat("width", gloss.width);
        //csFindPalette.SetFloat("height", gloss.height);
        csFindPalette.SetInt("lmid", lmid);
        csFindPalette.SetTexture(kernelFind, "inputTex", gloss);
        csFindPalette.SetBuffer(kernelFind, "usedBuff", usedBuff);
        csFindPalette.SetBuffer(kernelUnsetBits, "usedBuff", usedBuff);
        csFindPalette.SetTexture(kernelFindFinal, "inputTex", gloss);
        csFindPalette.SetTexture(kernelFindFinal, "outputTex", glossEncoded);
        csFindPalette.SetBuffer(kernelFindFinal, "usedBuff", usedBuff);
        csFindPalette.SetTexture(kernelFindFinal, "alphaTex", albedo);
        const int threadGroupSize2D = 16;
        int numThreadGroupsX = gloss.width / threadGroupSize2D;
        int numThreadGroupsY = gloss.height / threadGroupSize2D;
        const int threadGroupSize1D = 256;
        int numThreadGroupsClear = palleteSize / threadGroupSize1D;
        int numThreadGroupsUnsetBits = numUsedBits / threadGroupSize1D;
        for(int i=0; i<iters; i++)
        {
            bool last = i == iters-1;
            int kernel = last ? kernelFindFinal : kernelFind;

            csFindPalette.SetBuffer(kernel, "kboundsIn", kbounds[buffID]);
            csFindPalette.SetBuffer(kernel, "kboundsOut", kbounds[1-buffID]);
            csFindPalette.Dispatch(kernel, numThreadGroupsX, numThreadGroupsY, 1);

            if (!last)
            {
                csFindPalette.SetBuffer(kernelClear, "kboundsIn", kbounds[1-buffID]);
                csFindPalette.SetBuffer(kernelClear, "kboundsOut", kbounds[buffID]);
                csFindPalette.Dispatch(kernelClear, numThreadGroupsClear, 1, 1);

                csFindPalette.Dispatch(kernelUnsetBits, numThreadGroupsUnsetBits, 1, 1);
            }
            buffID = 1-buffID;
        }
        // get palette (== final centroids)
        /*kbounds[buffID].GetData(palette);
        for(int i=0; i<palleteSize; i++)
        {
            if (palette[i*4+3] == 0) continue;
            float invMul = 1.0f/255.0f;
            float r = (palette[i*4+0] / palette[i*4+3]) * invMul;
            float g = (palette[i*4+1] / palette[i*4+3]) * invMul;
            float b = (palette[i*4+2] / palette[i*4+3]) * invMul;
            Debug.LogError("Palette "+i+": "+r+", "+g+", "+b);
        }*/
        // cleanup
        usedBuff.Release();
        // ----------

        // combine emissive + glossEncoded
        int pass = 2;
        if (matDilate == null) matDilate = new Material(Shader.Find("Hidden/ftDilate"));
        var rt = new RenderTexture(emissive.width, emissive.height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        matDilate.SetTexture("_MainTex2", glossEncoded);
        Graphics.Blit(emissive, rt, matDilate, pass);

        Graphics.SetRenderTarget(rt);
        emissive.ReadPixels(new Rect(0,0,rt.width,rt.height), 0, 0, false);
        emissive.Apply();

        Graphics.SetRenderTarget(null);
        rt.Release();
        glossEncoded.Release();
    }

    static public float FindMaxValue(Texture2D tex)
    {
        if (csFindMaxValue == null)
        {
            var bakeryEditorPath = ftLightmaps.GetEditorPath();
            csFindMaxValue = AssetDatabase.LoadAssetAtPath(bakeryEditorPath + "shaderSrc/ftBrightestValue.compute", typeof(ComputeShader)) as ComputeShader;
            if (csFindMaxValue == null)
            {
                Debug.LogError("Can't find ftBrightestValue");
                return 0;
            }
        }
        if (kernelMaxValTex < 0) kernelMaxValTex = csFindMaxValue.FindKernel("CSMaxTexture");
        if (kernelMaxValBuff < 0) kernelMaxValBuff = csFindMaxValue.FindKernel("CSMaxBuffer");

        const int numThreadsX = 16;
        int texSize = tex.width;
        
        const int numTempBuffers = 3;
        tempBuffer = new ComputeBuffer[numTempBuffers];
        tempBufferWidth = new int[numTempBuffers];

        for(int i=0; i<numTempBuffers; i++)
        {
            int tempBufferSize;
            if (i == 0)
            {
                tempBufferWidth[i] = texSize / numThreadsX;
                tempBufferWidth[i] = System.Math.Max(tempBufferWidth[i], 1);
                tempBufferSize = tempBufferWidth[i] * tempBufferWidth[i];
            }
            else
            {
                int prevSize = tempBufferWidth[i-1];
                if (i == 1) prevSize *= prevSize;
                tempBufferWidth[i] = (prevSize + (numThreadsX*numThreadsX-1)) / (numThreadsX*numThreadsX); // ceil
                tempBufferWidth[i] = System.Math.Max(tempBufferWidth[i], 1);
                tempBufferSize = tempBufferWidth[i];
            }

            if (tempBuffer[i] != null && tempBuffer[i].count < tempBufferSize)
            {
                tempBuffer[i].Release();
                tempBuffer[i] = null;
            }
            if (tempBuffer[i] == null) tempBuffer[i] = new ComputeBuffer(tempBufferSize, sizeof(float), ComputeBufferType.Default);
        }

        // Texture -> Buffer0 pass
        csFindMaxValue.SetTexture(kernelMaxValTex, "inputTex", tex);
        csFindMaxValue.SetBuffer(kernelMaxValTex, "outputGroupMax", tempBuffer[0]);
        csFindMaxValue.SetInt("bufferWidth", tempBufferWidth[0]);
        csFindMaxValue.Dispatch(kernelMaxValTex, tempBufferWidth[0], tempBufferWidth[0], 1);

        // Rest of the passes
        for(int i=1; i<numTempBuffers; i++)
        {
            csFindMaxValue.SetBuffer(kernelMaxValBuff, "outputGroupMax", tempBuffer[i-1]);
            csFindMaxValue.SetBuffer(kernelMaxValBuff, "outputGroupMax2", tempBuffer[i]);
            csFindMaxValue.Dispatch(kernelMaxValBuff, tempBufferWidth[i], 1, 1);
        }

        // Few samples on the CPU
        int last = numTempBuffers-1;
        int lastBufferSize = tempBufferWidth[last];
        //if (numTempBuffers == 1) lastBufferSize *= lastBufferSize;
        var results = new float[lastBufferSize];
        tempBuffer[last].GetData(results);
        float maxValue = 0;
        for(int i=0; i<lastBufferSize; i++)
        {
            maxValue = Mathf.Max(maxValue, results[i]);
        }

        Debug.Log("Max value of emissive "+tex.name+": "+maxValue);

        return maxValue;
    }

    static public Texture2D Multiply(Texture2D albedo, float val)
    {
        if (matMultiply == null) matMultiply = new Material(Shader.Find("Hidden/ftMultiply"));

        int width = albedo.width;
        int height = albedo.height;
        RenderTexture rt;
        if (albedo.format == TextureFormat.RGBA32)
        {
            rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        }
        else
        {
            rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        }

        GL.sRGBWrite = albedo.format == TextureFormat.RGBA32;
        matMultiply.SetFloat("multiplier", val);
        Graphics.Blit(albedo, rt, matMultiply);

        Graphics.SetRenderTarget(rt);
        if (albedo.format == TextureFormat.RGBAFloat)
        {
            UnityEngine.Object.DestroyImmediate(albedo);
            albedo = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true); // convert after multiply
        }
        albedo.ReadPixels(new Rect(0,0,rt.width,rt.height), 0, 0, false);
        albedo.Apply();

        Graphics.SetRenderTarget(null);
        rt.Release();

        return albedo;
    }
}

#endif

