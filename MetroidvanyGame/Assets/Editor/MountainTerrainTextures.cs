using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fortress.EditorTools
{
    /// <summary>
    /// Текстуры горы из готовых наборов Poly Haven (CC0, 2K): снег Snow 02, камень Cliff Side — вместо самодельных T_Mtn*.
    /// Каждый материал — два слоя террейна: крупная плитка и мелкая, их доля плавно меняется по горе (MountainBuilder.RepaintSnow),
    /// поэтому с высоты не видно сетки повтора. Маска HDRP собирается из arm (AO/шероховатость/металл) и disp (высота для смешивания).
    /// </summary>
    public static class MountainTerrainTextures
    {
        const string Src = "Assets/Location/Mountain/Textures/PolyHaven";
        const string Dir = "Assets/Location/Mountain";

        // размер плитки, м: крупная и мелкая с некратным отношением — их сетки не совпадают
        // яркость альбедо (множитель цвета слоя): у Cliff Side после холодной перекраски средняя 0.07 (уголь), у Snow 02 — 0.38;
        // живой гранит ≈ 0.2, свежий снег ≈ 0.7 — иначе склон тёмный при любом свете (замер с игровой камеры 12.12: кадр 0.17)
        public static float RockAlbedo = 2.8f, SnowAlbedo = 1.8f;
        public static float SnowBig = 11f, SnowFine = 2.6f, RockBig = 17f, RockFine = 4.3f;

        [MenuItem("Fortress/Mountain/Terrain Look (готовые текстуры Poly Haven)")]
        public static void Menu() { Debug.Log(Apply()); }

        public static string Apply()
        {
            var terrain = Terrain.activeTerrain; if (!terrain) return "[Mountain] в сцене нет террейна";
            var snow = Set("snow_02", false); var rock = Set("cliff_side", true);
            var td = terrain.terrainData;
            td.terrainLayers = new[]
            {
                Layer("Layer_Snow", snow, SnowBig, 0.8f, SnowAlbedo), Layer("Layer_Rock", rock, RockBig, 1.0f, RockAlbedo),
                Layer("Layer_SnowFine", snow, SnowFine, 0.8f, SnowAlbedo), Layer("Layer_RockFine", rock, RockFine, 1.0f, RockAlbedo),
            };
            var tm = terrain.materialTemplate;
            if (tm)
            {   // смешивание по высоте из маски: снег ложится во впадины камня, а не размытой полосой
                tm.SetFloat("_EnableHeightBlend", 1f); tm.SetFloat("_HeightTransition", 0.15f); tm.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
                EditorUtility.SetDirty(tm);
            }
            AssetDatabase.SaveAssets();
            return "[Mountain] текстуры горы — Poly Haven snow_02 / cliff_side, по два слоя (крупный и мелкий); " + MountainBuilder.RepaintSnow();
        }

        static (Texture2D albedo, Texture2D normal, Texture2D mask) Set(string n, bool cold)
        {
            string P(string m) => $"{Src}/{n}_{m}_2k.jpg";
            string albedoPath = P("diff");
            if (cold)
            {   // Cliff Side — рыжий песчаник; для снежной горы — холодный серый: насыщенность 15 %, лёгкая синева, чуть темнее
                albedoPath = $"{Src}/{n}_diff_cold.png";
                Import(P("diff"), TextureImporterType.Default, true, readable: true);
                if (!File.Exists(albedoPath))
                {
                    var src = AssetDatabase.LoadAssetAtPath<Texture2D>(P("diff")).GetPixels();
                    for (int i = 0; i < src.Length; i++)
                    {
                        var c = src[i]; float y = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                        var g = Color.Lerp(new Color(y, y, y), c, 0.15f);
                        src[i] = new Color(g.r * 0.80f, g.g * 0.84f, g.b * 0.92f, 1f);
                    }
                    var t = new Texture2D(2048, 2048, TextureFormat.RGBA32, false); t.SetPixels(src); t.Apply();
                    File.WriteAllBytes(albedoPath, t.EncodeToPNG()); Object.DestroyImmediate(t);
                    AssetDatabase.ImportAsset(albedoPath);
                }
            }
            Import(albedoPath, TextureImporterType.Default, true);
            Import(P("nor_gl"), TextureImporterType.NormalMap, false);
            Import(P("arm"), TextureImporterType.Default, false, readable: true);
            Import(P("disp"), TextureImporterType.Default, false, readable: true);
            string maskPath = $"{Src}/{n}_mask_hdrp.png";
            if (!File.Exists(maskPath))
            {   // HDRP маска: R металл, G затенение, B высота, A гладкость = 1 − шероховатость
                var arm = AssetDatabase.LoadAssetAtPath<Texture2D>(P("arm")); var disp = AssetDatabase.LoadAssetAtPath<Texture2D>(P("disp"));
                var a = arm.GetPixels(); var d = disp.GetPixels(); var m = new Color[a.Length];
                for (int i = 0; i < a.Length; i++) m[i] = new Color(a[i].b, a[i].r, d[i].r, 1f - a[i].g);
                var t = new Texture2D(arm.width, arm.height, TextureFormat.RGBA32, false, true); t.SetPixels(m); t.Apply();
                File.WriteAllBytes(maskPath, t.EncodeToPNG()); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(maskPath);
            }
            Import(maskPath, TextureImporterType.Default, false);
            return (AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath), AssetDatabase.LoadAssetAtPath<Texture2D>(P("nor_gl")), AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
        }

        static void Import(string path, TextureImporterType type, bool srgb, bool readable = false)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.textureType == type && ti.sRGBTexture == srgb && ti.isReadable == readable && ti.maxTextureSize == 2048) return;
            ti.textureType = type; ti.sRGBTexture = srgb; ti.isReadable = readable; ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.wrapMode = TextureWrapMode.Repeat;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        static TerrainLayer Layer(string name, (Texture2D albedo, Texture2D normal, Texture2D mask) t, float tile, float normalScale, float albedo)
        {
            string p = $"{Dir}/{name}.terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (!l) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, p); }
            l.diffuseTexture = t.albedo; l.normalMapTexture = t.normal; l.maskMapTexture = t.mask;
            l.tileSize = new Vector2(tile, tile); l.normalScale = normalScale; l.metallic = 0f; l.smoothness = 0.5f;
            l.maskMapRemapMin = Vector4.zero; l.maskMapRemapMax = Vector4.one;
            l.diffuseRemapMin = Vector4.zero; l.diffuseRemapMax = new Vector4(albedo, albedo, albedo, 1f);
            EditorUtility.SetDirty(l);
            return l;
        }
    }
}
