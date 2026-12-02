using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Convierte materiales con shader Standard (pipeline antiguo) a URP Lit, conservando textura,
    /// color, normal map, emisión, suavidad y modo (opaco / recorte / transparente).
    /// Menú: Specialties Rush → Convertir materiales Standard a URP.
    /// </summary>
    public static class StandardToUrpConverter
    {
        static readonly string[] Folders =
            { "Assets/LowPoly_Foliage", "Assets/WoodsLifestyle", "Assets/SimpleNaturePack", "Assets/Nicrom", "Assets/BOXOPHOBIC", "Assets/Pandazole_Ultimate_Pack" };

        [MenuItem("Specialties Rush/Convertir materiales Standard a URP")]
        public static void ConvertAll() => Convert(Folders);

        public static int Convert(string[] folders)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("[SpecialtiesRush] No se encontró URP Lit.");
                return 0;
            }

            int converted = 0;
            var skipped = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", folders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                string s = mat.shader.name;
                if (s != "Standard" && s != "Standard (Specular setup)")
                {
                    if (s.Contains("InternalErrorShader") || s == "Hidden/InternalErrorShader") skipped.Add(path);
                    continue;
                }

                ConvertOne(mat, lit);
                EditorUtility.SetDirty(mat);
                converted++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[SpecialtiesRush] Materiales convertidos a URP Lit: {converted}");
            foreach (var p in skipped) Debug.LogWarning($"[SpecialtiesRush] Material con shader roto (revisar a mano): {p}");
            return converted;
        }

        static void ConvertOne(Material m, Shader lit)
        {
            // Leer propiedades del Standard antes de cambiar de shader.
            var mainTex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            var scale = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
            var offset = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;
            var color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            var bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
            float bumpScale = m.HasProperty("_BumpScale") ? m.GetFloat("_BumpScale") : 1f;
            float gloss = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.2f;
            float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            var metallicMap = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
            var occlusion = m.HasProperty("_OcclusionMap") ? m.GetTexture("_OcclusionMap") : null;
            var emissionColor = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            var emissionMap = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
            bool emission = m.IsKeywordEnabled("_EMISSION") && emissionColor.maxColorComponent > 0.001f;
            float cutoff = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f;
            int mode = m.HasProperty("_Mode") ? Mathf.RoundToInt(m.GetFloat("_Mode")) : 0; // 0 opaco, 1 recorte, 2 fade, 3 transparente
            bool doubleSided = m.doubleSidedGI;

            m.shader = lit;
            m.shaderKeywords = new string[0];

            m.SetTexture("_BaseMap", mainTex);
            m.SetTextureScale("_BaseMap", scale);
            m.SetTextureOffset("_BaseMap", offset);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", gloss);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_WorkflowMode", 1f); // Metallic

            if (bump != null)
            {
                m.SetTexture("_BumpMap", bump);
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (metallicMap != null)
            {
                m.SetTexture("_MetallicGlossMap", metallicMap);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (occlusion != null)
            {
                m.SetTexture("_OcclusionMap", occlusion);
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            if (emission)
            {
                m.SetColor("_EmissionColor", emissionColor);
                if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            // Superficie
            bool cutout = mode == 1;
            bool transparent = mode >= 2;
            m.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_Surface", transparent ? 1f : 0f);
            m.SetFloat("_Cull", (float)(cutout || doubleSided ? CullMode.Off : CullMode.Back));
            if (cutout) m.EnableKeyword("_ALPHATEST_ON");

            if (transparent)
            {
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                m.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.renderQueue = cutout ? (int)RenderQueue.AlphaTest : -1;
            }
        }
    }
}
