#if DEV
using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SlotsAndAccess.Core
{
    /// <summary>
    /// Development builds only: every object of every loaded scene with its components, texts and pictures (Core/Dev.cs, command dump).
    /// </summary>
    internal static class DevDump
    {
        /// <summary>
        /// Every sprite loaded right now, as PNG in sprites/ (cropped from its texture through a RenderTexture, so
        /// unreadable textures work too). Existing files are kept. For writing picture descriptions from the art.
        /// </summary>
        public static void ExportSprites()
        {
            int n = 0, skipped = 0;
            var atlases = new System.Collections.Generic.Dictionary<Texture, Color32[]>();
            try
            {
                string dir = Path.Combine(Plugin.Dir, "sprites");
                Directory.CreateDirectory(dir);
                var done = new System.Collections.Generic.HashSet<string>();
                foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>())
                {
                    if (sp == null || sp.texture == null || string.IsNullOrEmpty(sp.name)) continue;
                    string safe = sp.name;
                    foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
                    if (!done.Add(safe)) continue;
                    string path = Path.Combine(dir, safe + ".png");
                    if (File.Exists(path)) { skipped++; continue; }
                    try
                    {
                        var png = Render(sp, atlases);
                        if (png == null) continue;
                        File.WriteAllBytes(path, png);
                        n++;
                    }
                    catch (Exception ex) { Log.Warn("Sprite " + sp.name + ": " + ex.Message); }
                }
            }
            catch (Exception ex) { Log.Error("ExportSprites: " + ex); }
            
            Log.Info("Exported " + n + " sprites, " + skipped + " already there.");
        }

        /// <summary>The texture's pixels through a RenderTexture (works for compressed, unreadable atlases).</summary>
        private static Color32[] Pixels(Texture t, System.Collections.Generic.Dictionary<Texture, Color32[]> cache)
        {
            Color32[] px;
            if (cache.TryGetValue(t, out px)) return px;
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            px = tex.GetPixels32();
            UnityEngine.Object.Destroy(tex);
            cache[t] = px;
            return px;
        }

        /// <summary>
        /// Draws the sprite's own mesh (vertices in units around the pivot, uvs into the atlas) into a picture the
        /// size of its rect, so tight-packed sprites come out whole.
        /// </summary>
        private static byte[] Render(Sprite sp, System.Collections.Generic.Dictionary<Texture, Color32[]> cache)
        {
            int w = Mathf.Max(1, (int)sp.rect.width), h = Mathf.Max(1, (int)sp.rect.height);
            if (w > 4096 || h > 4096) return null;
            var t = sp.texture;
            var src = Pixels(t, cache);
            int tw = t.width, th = t.height;
            var outPx = new Color32[w * h];
            var v = sp.vertices; var uv = sp.uv; var tri = sp.triangles;
            float ppu = sp.pixelsPerUnit;
            Vector2 piv = sp.pivot;
            var pts = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) pts[i] = new Vector2(v[i].x * ppu + piv.x, v[i].y * ppu + piv.y);
            for (int k = 0; k + 2 < tri.Length; k += 3)
            {
                int a = tri[k], b = tri[k + 1], c = tri[k + 2];
                Vector2 pa = pts[a], pb = pts[b], pc = pts[c];
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.x, Mathf.Min(pb.x, pc.x))));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(pa.x, Mathf.Max(pb.x, pc.x))));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.y, Mathf.Min(pb.y, pc.y))));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(pa.y, Mathf.Max(pb.y, pc.y))));
                float den = (pb.y - pc.y) * (pa.x - pc.x) + (pc.x - pb.x) * (pa.y - pc.y);
                if (Mathf.Abs(den) < 1e-6f) continue;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float l1 = ((pb.y - pc.y) * (px - pc.x) + (pc.x - pb.x) * (py - pc.y)) / den;
                        float l2 = ((pc.y - pa.y) * (px - pc.x) + (pa.x - pc.x) * (py - pc.y)) / den;
                        float l3 = 1f - l1 - l2;
                        if (l1 < -0.01f || l2 < -0.01f || l3 < -0.01f) continue;
                        Vector2 u = uv[a] * l1 + uv[b] * l2 + uv[c] * l3;
                        int sx = Mathf.Clamp((int)(u.x * tw), 0, tw - 1), sy = Mathf.Clamp((int)(u.y * th), 0, th - 1);
                        outPx[y * w + x] = src[sy * tw + sx];
                    }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(outPx);
            tex.Apply();
            var png = tex.EncodeToPNG();
            UnityEngine.Object.Destroy(tex);
            return png;
        }

        public static bool Inactive;

        public static string Build()
        {
            var sb = new StringBuilder();
            var es = EventSystem.current;
            sb.Append("EventSystem: ").Append(es ? es.name : "none").Append(" selected: ")
              .Append(es && es.currentSelectedGameObject ? PathOf(es.currentSelectedGameObject.transform) : "none").Append('\n');
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                sb.Append("=== scene ").Append(sc.name).Append(" loaded=").Append(sc.isLoaded).Append('\n');
                if (!sc.isLoaded) continue;
                foreach (var root in sc.GetRootGameObjects()) Walk(root.transform, 0, sb);
            }
            // DontDestroyOnLoad objects.
            var probe = new GameObject("probe");
            UnityEngine.Object.DontDestroyOnLoad(probe);
            sb.Append("=== DontDestroyOnLoad\n");
            foreach (var root in probe.scene.GetRootGameObjects()) if (root != probe) Walk(root.transform, 0, sb);
            UnityEngine.Object.Destroy(probe);
            return sb.ToString();
        }

        private static void Walk(Transform t, int depth, StringBuilder sb)
        {
            if (!Inactive && !t.gameObject.activeInHierarchy) return;
            sb.Append(' ', depth * 2).Append(t.gameObject.activeSelf ? "" : "(off) ").Append(t.name);
            foreach (var c in t.GetComponents<Component>())
            {
                if (c == null || c is Transform) continue;
                string n = c.GetType().Name;
                if (n == "CanvasRenderer") continue;
                if (c is Behaviour b && !b.enabled) n += "(off)";
                sb.Append(" [").Append(n);
                if (c is TMPro.TMP_Text tm) sb.Append(" \"").Append(Short(tm.text)).Append('"');
                else if (c is Text tx) sb.Append(" \"").Append(Short(tx.text)).Append('"');
                else if (c is Image im && im.sprite) sb.Append(" ").Append(im.sprite.name);
                else if (c is SpriteRenderer sr && sr.sprite) sb.Append(" ").Append(sr.sprite.name);
                else if (c is Selectable s) sb.Append(s.interactable ? "" : " disabled");
                sb.Append(']');
            }
            var rt = t as RectTransform;
            if (rt == null) sb.Append(" @").Append(t.position.ToString("F2"));
            sb.Append('\n');
            for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i), depth + 1, sb);
        }

        private static string Short(string s)
        {
            if (s == null) return "";
            s = s.Replace("\n", "\\n");
            return s.Length > 160 ? s.Substring(0, 160) + "..." : s;
        }

        public static string PathOf(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }
    }
}
#endif
