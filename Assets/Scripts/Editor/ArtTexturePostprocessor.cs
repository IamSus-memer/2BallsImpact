using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShadowFight2D.Editor
{
    /// <summary>
    /// Automatically configures all V2 PNG artwork imported under Assets/Resources/Art/ and Assets/Resources/VFX/
    /// for crisp 2D Sprite rendering (FullRect, Bilinear, no mipmaps, AlphaIsTransparency, MaxSize 2048).
    /// Also provides a clean border-flood-fill alpha cutout utility for generated Boss/Elite character PNGs.
    /// </summary>
    public class ArtTexturePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith("Assets/Resources/Art/") && !path.StartsWith("Assets/Resources/VFX/"))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;
            if (importer == null) return;

            bool isVfx = path.StartsWith("Assets/Resources/VFX/");
            bool isKenneySprite = path.StartsWith("Assets/Resources/VFX/Kenney/");
            bool isTile = path.Contains("/Tiles/");
            bool isPortraitOrCutscene = path.Contains("/Portraits/") || path.Contains("/Cutscenes/");

            importer.textureType = (isVfx && !isKenneySprite) ? TextureImporterType.Default : TextureImporterType.Sprite;
            if (!isVfx || isKenneySprite)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteExtrude = 1;
                importer.SetTextureSettings(settings);
            }

            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.maxTextureSize = isPortraitOrCutscene ? 2048 : 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.isReadable = path.Contains("/Bosses/") || isPortraitOrCutscene;
        }

        /// <summary>
        /// Cleanly removes solid uniform background (e.g. pure black, magenta, or dark studio backdrop) from
        /// generated Boss/Elite character PNGs using border-connected flood fill + soft anti-aliased edge feathering,
        /// preserving all dark armor details inside the character silhouette!
        /// </summary>
        [MenuItem("ShadowFight2D/Art/Process Boss PNG Transparency")]
        public static void ProcessAllBossSpritesTransparency()
        {
            string bossDir = Path.Combine(Application.dataPath, "Resources/Art/Bosses");
            if (!Directory.Exists(bossDir))
            {
                Debug.Log("[ArtAlphaProcessor] No Assets/Resources/Art/Bosses directory found yet.");
                return;
            }

            string[] files = Directory.GetFiles(bossDir, "*.png");
            int processed = 0;
            foreach (string file in files)
            {
                if (RemoveBorderConnectedBackground(file))
                {
                    processed++;
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"[ArtAlphaProcessor] Processed transparency on {processed}/{files.Length} Boss PNG files.");
        }

        public static bool RemoveBorderConnectedBackground(string fullFilePath, float colorTolerance = 0.14f, float featherRange = 0.08f)
        {
            if (!File.Exists(fullFilePath)) return false;

            byte[] raw = File.ReadAllBytes(fullFilePath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(raw)) return false;

            int w = tex.width;
            int h = tex.height;
            Color[] pixels = tex.GetPixels();

            // Check if image ALREADY has real transparency along borders -> skip destructive re-processing
            int transparentBorderCount = 0;
            int sampleTotal = 0;
            for (int x = 0; x < w; x += Mathf.Max(1, w / 32))
            {
                if (pixels[x].a < 0.25f) transparentBorderCount++;
                if (pixels[(h - 1) * w + x].a < 0.25f) transparentBorderCount++;
                sampleTotal += 2;
            }
            if (sampleTotal > 0 && transparentBorderCount > sampleTotal * 0.65f)
            {
                Object.DestroyImmediate(tex);
                return false;
            }

            // Sample average corner background color (4 corners)
            Color c0 = pixels[0];
            Color c1 = pixels[w - 1];
            Color c2 = pixels[(h - 1) * w];
            Color c3 = pixels[(h - 1) * w + (w - 1)];
            Color bg = (c0 + c1 + c2 + c3) * 0.25f;

            bool[] visited = new bool[w * h];
            bool[] isBg = new bool[w * h];
            Queue<int> queue = new Queue<int>(w * 4);

            void TrySeed(int idx)
            {
                if (visited[idx]) return;
                if (ColorDist(pixels[idx], bg) <= colorTolerance + featherRange)
                {
                    visited[idx] = true;
                    isBg[idx] = true;
                    queue.Enqueue(idx);
                }
            }

            for (int x = 0; x < w; x++)
            {
                TrySeed(x);
                TrySeed((h - 1) * w + x);
            }
            for (int y = 0; y < h; y++)
            {
                TrySeed(y * w);
                TrySeed(y * w + (w - 1));
            }

            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            while (queue.Count > 0)
            {
                int curr = queue.Dequeue();
                int cx = curr % w;
                int cy = curr / w;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    int nIdx = ny * w + nx;
                    if (visited[nIdx]) continue;
                    if (ColorDist(pixels[nIdx], bg) <= colorTolerance)
                    {
                        visited[nIdx] = true;
                        isBg[nIdx] = true;
                        queue.Enqueue(nIdx);
                    }
                }
            }

            // Apply transparent cutout + 1-pixel soft anti-aliased edge feathering
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (isBg[idx])
                    {
                        pixels[idx].a = 0f;
                        continue;
                    }

                    // Check if adjacent to background for smooth feather edge
                    bool nearBg = false;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + dx[d];
                        int ny = y + dy[d];
                        if (nx >= 0 && nx < w && ny >= 0 && ny < h && isBg[ny * w + nx])
                        {
                            nearBg = true;
                            break;
                        }
                    }

                    if (nearBg)
                    {
                        float dist = ColorDist(pixels[idx], bg);
                        if (dist < colorTolerance + featherRange)
                        {
                            float alpha = Mathf.Clamp01((dist - colorTolerance * 0.7f) / Mathf.Max(0.01f, featherRange));
                            pixels[idx].a *= alpha;
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(fullFilePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return true;
        }

        private static float ColorDist(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db) * 0.57735f;
        }
    }
}
