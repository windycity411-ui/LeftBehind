#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LeftBehind.Rendering.Editor
{
    /// <summary>
    /// Unity Editor utility to configure the seamless watercolor paper texture,
    /// create preset URP watercolor low-poly materials (Character & World),
    /// and safely apply them to selected objects with full Undo support.
    /// </summary>
    public static class LBWatercolorMaterialTool
    {
        private const string ShaderName = "LeftBehind/URP/Watercolor Low-Poly";
        private const string RootFolder = "Assets/Game/Rendering";
        private const string MaterialsFolder = "Assets/Game/Rendering/Materials";
        private const string PaperTexPath = "Assets/Game/Rendering/Textures/LB_WatercolorPaper_512.png";
        private const string CharacterMatPath = "Assets/Game/Rendering/Materials/Mat_LB_Watercolor_Character.mat";
        private const string WorldMatPath = "Assets/Game/Rendering/Materials/Mat_LB_Watercolor_World.mat";
        private const string PreviewFbxPath = "Assets/Game/Rendering/Preview/CH_Heroine_blockout.fbx";
        private const string PreviewScenePath = "Assets/Game/Rendering/Preview/LB_WatercolorTestScene.unity";

        [MenuItem("LeftBehind/Rendering/1. Setup Watercolor Paper & Preset Materials")]
        public static void SetupPresets()
        {
            ConfigurePaperTexture();
            EnsureFolder(MaterialsFolder);

            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[LBWatercolor] Shader not found: {ShaderName}. Check Console for shader compile errors.");
                return;
            }

            Texture2D paperTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaperTexPath);
            if (paperTex == null)
            {
                Debug.LogWarning($"[LBWatercolor] Paper texture missing at {PaperTexPath}. Materials will be created without it.");
            }

            // Character preset (local-Y dust, subtle thin graphite outline)
            Material charMat = LoadOrCreateMaterial(CharacterMatPath, shader);
            charMat.SetColor("_BaseColor", new Color(0.84f, 0.83f, 0.80f, 1f));
            charMat.SetColor("_MatteTint", new Color(1f, 0.985f, 0.96f, 1f));
            charMat.SetColor("_ShadowTint", new Color(0.56f, 0.54f, 0.62f, 1f));
            charMat.SetFloat("_RampCenter", 0.08f);
            charMat.SetFloat("_RampSoftness", 0.28f);
            charMat.SetFloat("_AmbientStrength", 0.58f);
            charMat.SetFloat("_RimStrength", 0.12f);
            charMat.SetFloat("_EdgeDarken", 0.10f);
            charMat.SetTexture("_PaperTex", paperTex);
            charMat.SetFloat("_PaperScale", 3.5f);
            charMat.SetFloat("_PaperStrength", 0.12f);
            SetKeyword(charMat, "_PAPER_SCREENSPACE", true);
            SetKeyword(charMat, "_USE_WORLD_DUST", false);
            charMat.SetColor("_DustColor", new Color(0.43f, 0.37f, 0.31f, 1f));
            charMat.SetFloat("_DustStartY", 0.0f);
            charMat.SetFloat("_DustEndY", 0.55f);
            charMat.SetFloat("_DustStrength", 0.28f);
            charMat.SetColor("_OutlineColor", new Color(0.23f, 0.20f, 0.18f, 1f));
            charMat.SetFloat("_OutlineWidth", 0.0035f);
            EditorUtility.SetDirty(charMat);

            // World preset (world-Y bottom grime, very subtle or zero outline)
            Material worldMat = LoadOrCreateMaterial(WorldMatPath, shader);
            worldMat.SetColor("_BaseColor", new Color(0.78f, 0.77f, 0.74f, 1f));
            worldMat.SetColor("_MatteTint", new Color(1f, 0.985f, 0.96f, 1f));
            worldMat.SetColor("_ShadowTint", new Color(0.52f, 0.53f, 0.60f, 1f));
            worldMat.SetFloat("_RampCenter", 0.05f);
            worldMat.SetFloat("_RampSoftness", 0.32f);
            worldMat.SetFloat("_AmbientStrength", 0.52f);
            worldMat.SetFloat("_RimStrength", 0.06f);
            worldMat.SetFloat("_EdgeDarken", 0.08f);
            worldMat.SetTexture("_PaperTex", paperTex);
            worldMat.SetFloat("_PaperScale", 4.0f);
            worldMat.SetFloat("_PaperStrength", 0.10f);
            SetKeyword(worldMat, "_PAPER_SCREENSPACE", true);
            SetKeyword(worldMat, "_USE_WORLD_DUST", true);
            worldMat.SetColor("_DustColor", new Color(0.40f, 0.36f, 0.31f, 1f));
            worldMat.SetFloat("_DustStartY", 0.0f);
            worldMat.SetFloat("_DustEndY", 1.8f);
            worldMat.SetFloat("_DustStrength", 0.25f);
            worldMat.SetColor("_OutlineColor", new Color(0.24f, 0.21f, 0.19f, 1f));
            worldMat.SetFloat("_OutlineWidth", 0.0f);
            EditorUtility.SetDirty(worldMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[LBWatercolor] Preset materials ready in {MaterialsFolder}");
        }

        [MenuItem("LeftBehind/Rendering/2. Convert Selected Renderers to Watercolor (Preserve Textures & Colors)")]
        public static void ConvertSelected()
        {
            GameObject[] selected = Selection.gameObjects;
            if (selected == null || selected.Length == 0)
            {
                Debug.LogWarning("[LBWatercolor] Select one or more GameObjects (buildings, props, or character root) first.");
                return;
            }

            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[LBWatercolor] Shader not found: {ShaderName}.");
                return;
            }

            ConfigurePaperTexture();
            Texture2D paperTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaperTexPath);
            string convertedDir = Path.Combine(MaterialsFolder, "Converted").Replace("\\", "/");
            EnsureFolder(convertedDir);

            int rendererCount = 0;
            int materialCount = 0;

            foreach (GameObject root in selected)
            {
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in renderers)
                {
                    Material[] sharedMats = r.sharedMaterials;
                    bool changed = false;

                    for (int i = 0; i < sharedMats.Length; i++)
                    {
                        Material src = sharedMats[i];
                        if (src == null || src.shader == shader)
                            continue;

                        string safeName = SanitizeFileName(src.name);
                        string dstPath = $"{convertedDir}/WC_{safeName}.mat";
                        Material dst = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
                        if (dst == null)
                        {
                            dst = new Material(shader);
                            CopyBaseProperties(src, dst, paperTex);
                            AssetDatabase.CreateAsset(dst, dstPath);
                            materialCount++;
                        }

                        sharedMats[i] = dst;
                        changed = true;
                    }

                    if (changed)
                    {
                        Undo.RecordObject(r, "Convert to Watercolor Low-Poly");
                        r.sharedMaterials = sharedMats;
                        EditorUtility.SetDirty(r);
                        rendererCount++;
                    }
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[LBWatercolor] Converted {rendererCount} renderer(s) and created {materialCount} material(s) in {convertedDir}. Original materials were untouched.");
        }

        [MenuItem("LeftBehind/Rendering/3. Open CH_Heroine Watercolor Test Scene")]
        public static void CreateOrOpenTestScene()
        {
            ConfigurePaperTexture();
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[LBWatercolor] Shader not found: {ShaderName}.");
                return;
            }

            Texture2D paperTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaperTexPath);
            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PreviewFbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[LBWatercolor] Preview FBX not found at {PreviewFbxPath}.");
                return;
            }

            EnsureFolder("Assets/Game/Rendering/Preview");
            EnsureFolder(MaterialsFolder + "/Converted");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Soft warm-neutral studio ground plane
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "StudioGround";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(1.2f, 1f, 1.2f);
            Material groundMat = LoadOrCreateMaterial("Assets/Game/Rendering/Materials/Mat_LB_StudioGround.mat", shader);
            groundMat.SetColor("_BaseColor", new Color(0.88f, 0.87f, 0.84f, 1f));
            groundMat.SetColor("_ShadowTint", new Color(0.68f, 0.67f, 0.72f, 1f));
            groundMat.SetTexture("_PaperTex", paperTex);
            groundMat.SetFloat("_PaperScale", 4.0f);
            groundMat.SetFloat("_PaperStrength", 0.08f);
            groundMat.SetFloat("_DustStrength", 0.0f);
            groundMat.SetFloat("_OutlineWidth", 0.0f);
            SetKeyword(groundMat, "_PAPER_SCREENSPACE", true);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // Instantiate CH_Heroine blockout and convert materials to watercolor shader
            GameObject heroine = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            heroine.name = "CH_Heroine_Blockout";
            heroine.transform.position = Vector3.zero;
            heroine.transform.rotation = Quaternion.identity;

            string convertedDir = MaterialsFolder + "/Converted";
            foreach (Renderer r in heroine.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null)
                        continue;

                    string safeName = SanitizeFileName(src.name);
                    string dstPath = $"{convertedDir}/WC_{safeName}.mat";
                    Material dst = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
                    if (dst == null)
                    {
                        dst = new Material(shader);
                        CopyBaseProperties(src, dst, paperTex);
                        AssetDatabase.CreateAsset(dst, dstPath);
                    }
                    else
                    {
                        dst.shader = shader;
                        dst.SetTexture("_PaperTex", paperTex);
                    }

                    // Character-tuned settings (local-Y dust wash + thin graphite outline)
                    SetKeyword(dst, "_USE_WORLD_DUST", false);
                    SetKeyword(dst, "_PAPER_SCREENSPACE", true);
                    dst.SetFloat("_PaperScale", 3.5f);
                    dst.SetFloat("_PaperStrength", 0.12f);
                    dst.SetFloat("_DustStartY", 0.0f);
                    dst.SetFloat("_DustEndY", 0.55f);
                    dst.SetFloat("_DustStrength", 0.22f);
                    dst.SetColor("_OutlineColor", new Color(0.23f, 0.20f, 0.18f, 1f));
                    dst.SetFloat("_OutlineWidth", 0.0035f);
                    EditorUtility.SetDirty(dst);
                    mats[i] = dst;
                }
                r.sharedMaterials = mats;
            }

            // Soft directional studio sunlight
            GameObject lightGo = new GameObject("StudioKeyLight");
            Light keyLight = lightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.96f, 0.90f);
            keyLight.intensity = 1.25f;
            keyLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

            // Framing camera
            GameObject camGo = new GameObject("PreviewCamera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.92f, 0.92f, 0.90f, 1f);
            cam.fieldOfView = 28f;
            camGo.transform.position = new Vector3(0.0f, 0.92f, 3.85f);
            camGo.transform.LookAt(new Vector3(0.0f, 0.80f, 0.0f));

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, PreviewScenePath);
            Selection.activeGameObject = heroine;
            Debug.Log($"[LBWatercolor] Created test scene at {PreviewScenePath}. Press Play or orbit in Scene view!");
        }

        private static void CopyBaseProperties(Material src, Material dst, Texture2D paperTex)
        {
            if (src.HasProperty("_BaseColor"))
                dst.SetColor("_BaseColor", src.GetColor("_BaseColor"));
            else if (src.HasProperty("_Color"))
                dst.SetColor("_BaseColor", src.GetColor("_Color"));

            if (src.HasProperty("_BaseMap"))
            {
                dst.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                dst.SetTextureScale("_BaseMap", src.GetTextureScale("_BaseMap"));
                dst.SetTextureOffset("_BaseMap", src.GetTextureOffset("_BaseMap"));
            }
            else if (src.HasProperty("_MainTex"))
            {
                dst.SetTexture("_BaseMap", src.GetTexture("_MainTex"));
                dst.SetTextureScale("_BaseMap", src.GetTextureScale("_MainTex"));
                dst.SetTextureOffset("_BaseMap", src.GetTextureOffset("_MainTex"));
            }

            dst.SetTexture("_PaperTex", paperTex);
            dst.SetFloat("_PaperScale", 4.0f);
            dst.SetFloat("_PaperStrength", 0.10f);
            SetKeyword(dst, "_PAPER_SCREENSPACE", true);
            SetKeyword(dst, "_USE_WORLD_DUST", true);
            dst.SetFloat("_DustStartY", 0.0f);
            dst.SetFloat("_DustEndY", 1.8f);
            dst.SetFloat("_DustStrength", 0.25f);
            dst.SetFloat("_OutlineWidth", 0.0f);
        }

        private static void ConfigurePaperTexture()
        {
            TextureImporter importer = AssetImporter.GetAtPath(PaperTexPath) as TextureImporter;
            if (importer == null)
                return;

            bool dirty = false;
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                dirty = true;
            }
            if (importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }
            if (dirty)
                importer.SaveAndReimport();
        }

        private static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static void SetKeyword(Material mat, string keyword, bool enabled)
        {
            if (enabled)
                mat.EnableKeyword(keyword);
            else
                mat.DisableKeyword(keyword);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
                return;

            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "Material";
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Replace(' ', '_');
        }
    }
}
#endif
