using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CodeWalker.GameFiles;

namespace ClancyModConverter
{
    internal class TexImg
    {
        public string Name;
        public int W, H;
        public byte[] Rgba; // W*H*4
    }
    internal struct Vert
    {
        public float X, Y, Z, Nx, Ny, Nz, U, V;
        public byte R, G, B, A;
    }
    internal class Tri
    {
        public Vert A, B, C;
        public TexImg Tex;
        public float TintR = 1, TintG = 1, TintB = 1;
        public bool Transparent;
        public float Spec = 0.25f;
        public float Opacity = 1f;
        public bool AlphaTest;
        public bool DoubleSided = true;
        public string MatName = "";
        public string PartName = "";
    }
    internal static class Preview3D
    {
        public static string LastInfo = "";
        public static string TexStats(List<Tri> tris)
        {
            int withTex = 0; var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in tris) if (t.Tex != null) { withTex++; if (!string.IsNullOrEmpty(t.Tex.Name)) names.Add(t.Tex.Name); }
            return "texTris=" + withTex + "/" + tris.Count + " texNames=" + names.Count;
        }
        // Color plausible cuando el mod referencia una textura que no trae (genérica del juego o .ytd ausente).
        public static bool SemanticTint(string name, out float r, out float g, out float b)
        {
            r = g = b = 0.55f;
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLower();
            if (n.Contains("preto") || n.Contains("black") || n.Contains("negro") || n.Contains("escuro") || n.Contains("oscuro") || n.Contains("dinghyblack")) { r = g = b = 0.09f; return true; }
            if (n.Contains("cinza") || n.Contains("gris") || n.Contains("gray") || n.Contains("grey") || n.Contains("silver") || n.Contains("prata")) { r = 0.42f; g = 0.45f; b = 0.48f; return true; }
            if (n.Contains("branco") || n.Contains("white") || n.Contains("blanco")) { r = g = b = 0.86f; return true; }
            if (n.Contains("vermelho") || n.Contains("red") || n.Contains("rojo") || n.Contains("lanterna")) { r = 0.62f; g = 0.07f; b = 0.06f; return true; }
            if (n.Contains("azul") || n.Contains("blue")) { r = 0.08f; g = 0.22f; b = 0.55f; return true; }
            if (n.Contains("laranja") || n.Contains("orange") || n.Contains("naranja")) { r = 0.85f; g = 0.38f; b = 0.06f; return true; }
            if (n.Contains("amarelo") || n.Contains("yellow") || n.Contains("amarillo")) { r = 0.9f; g = 0.72f; b = 0.1f; return true; }
            if (n.Contains("verde") || n.Contains("green")) { r = 0.08f; g = 0.42f; b = 0.18f; return true; }
            if (n.Contains("bege") || n.Contains("beige") || n.Contains("creme")) { r = 0.72f; g = 0.64f; b = 0.5f; return true; }
            if (n.Contains("marrom") || n.Contains("brown") || n.Contains("couro") || n.Contains("leather") || n.Contains("tapizado") || n.Contains("banco")) { r = 0.32f; g = 0.24f; b = 0.18f; return true; }
            if (n.Contains("painel") || n.Contains("panel") || n.Contains("interior") || n.Contains("carpete") || n.Contains("volante") || n.Contains("dash")) { r = 0.16f; g = 0.16f; b = 0.17f; return true; }
            if (n.Contains("pneu") || n.Contains("tyre") || n.Contains("tire") || n.Contains("fate")) { r = g = b = 0.07f; return true; }
            if (n.Contains("cromo") || n.Contains("chrome") || n.Contains("metal") || n.Contains("alpine") || n.Contains("roda") || n.Contains("wheel") || n.Contains("rim")) { r = 0.62f; g = 0.65f; b = 0.68f; return true; }
            if (n.Contains("farol") || n.Contains("farot") || n.Contains("light") || n.Contains("optica") || n.Contains("giro")) { r = 0.82f; g = 0.86f; b = 0.88f; return true; }
            if (n.Contains("placa") || n.Contains("patente") || n.Contains("plate") || n.Contains("logo") || n.Contains("badge")) { r = g = b = 0.85f; return true; }
            if (n.Contains("motor") || n.Contains("engine") || n.Contains("mangueira") || n.Contains("fundo")) { r = 0.2f; g = 0.2f; b = 0.21f; return true; }
            if (n.Contains("vidro") || n.Contains("glass")) { r = 0.3f; g = 0.42f; b = 0.52f; return true; }
            return false;
        }


        static string NormTexName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string n = Path.GetFileNameWithoutExtension(name).ToLower();
            var sb = new System.Text.StringBuilder();
            foreach (char c in n) if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
            return sb.ToString();
        }
        public static TexImg FindTexture(Dictionary<string, TexImg> textures, string name)
        {
            if (textures == null || string.IsNullOrEmpty(name)) return null;
            TexImg img;
            if (textures.TryGetValue(name, out img)) return img;
            string norm = NormTexName(name);
            if (norm.Length == 0) return null;
            string[] suffixes = { "diffuse", "diff", "d", "color", "col", "basecolor", "albedo" };
            TexImg best = null; int bestScore = int.MaxValue;
            foreach (var kv in textures)
            {
                string kn = NormTexName(kv.Key);
                if (kn == norm) return kv.Value;
                int score = int.MaxValue;
                foreach (string suf in suffixes)
                    if (kn == norm + suf || norm == kn + suf) score = Math.Min(score, 10);
                if (score == int.MaxValue && norm.Length >= 5 && kn.Length >= 5)
                {
                    if (kn.EndsWith(norm) || norm.EndsWith(kn)) score = 30 + Math.Abs(kn.Length - norm.Length);
                    else if (kn.Contains(norm) || norm.Contains(kn)) score = 60 + Math.Abs(kn.Length - norm.Length);
                }
                if (score < bestScore) { bestScore = score; best = kv.Value; }
            }
            return bestScore <= 80 ? best : null;
        }
        static bool IsAuxTextureName(string n)
        {
            if (string.IsNullOrEmpty(n)) return true;
            string l = n.ToLower();
            return l.Contains("normal") || l.Contains("spec") || l.Contains("rough") || l.Contains("metal")
                || l.Contains("_ao") || l.Contains("occlusion") || l.Contains("emissive") || l.Contains("height")
                || l.Contains("smallspecmap") || l.Contains("blank_normal") || l.Contains("glassdirt")
                || l.Contains("genericmud") || l.EndsWith("_n") || l.EndsWith("_s") || l.EndsWith("_r");
        }
        static float TexColorVariance(TexImg tex)
        {
            if (tex == null || tex.Rgba == null || tex.W <= 0 || tex.H <= 0) return 0;
            double sr = 0, sg = 0, sb = 0, sr2 = 0, sg2 = 0, sb2 = 0; int n = 0;
            int stepX = Math.Max(1, tex.W / 32), stepY = Math.Max(1, tex.H / 32);
            for (int y = 0; y < tex.H; y += stepY)
                for (int x = 0; x < tex.W; x += stepX)
                {
                    int i = (y * tex.W + x) * 4; if (i + 2 >= tex.Rgba.Length) continue;
                    double r = tex.Rgba[i], g = tex.Rgba[i + 1], b = tex.Rgba[i + 2];
                    sr += r; sg += g; sb += b; sr2 += r * r; sg2 += g * g; sb2 += b * b; n++;
                }
            if (n == 0) return 0;
            double vr = sr2 / n - (sr / n) * (sr / n);
            double vg = sg2 / n - (sg / n) * (sg / n);
            double vb = sb2 / n - (sb / n) * (sb / n);
            return (float)Math.Sqrt(Math.Max(0, vr + vg + vb));
        }
        public static Bitmap ExtractYtdPreview(string ytdPath)
        {
            try
            {
                var ytd = new YtdFile();
                ytd.Load(File.ReadAllBytes(ytdPath));
                if (ytd.TextureDict == null || ytd.TextureDict.Dict == null) return null;
                TexImg best = null; long bestScore = -1;
                foreach (var kv in ytd.TextureDict.Dict)
                {
                    var tx = kv.Value;
                    if (tx == null || string.IsNullOrEmpty(tx.Name)) continue;
                    if (IsAuxTextureName(tx.Name)) continue;
                    var img = DecodeTexture(tx);
                    if (img == null) continue;
                    img.Name = tx.Name;
                    long score = (long)img.W * img.H;
                    string ln = tx.Name.ToLower();
                    if (ln.Contains("diff") || ln.Contains("uppr") || ln.Contains("lowr") || ln.Contains("feet")
                        || ln.Contains("head") || ln.Contains("accs") || ln.Contains("hair")) score *= 2;
                    if (score > bestScore) { bestScore = score; best = img; }
                }
                if (best == null) return null;
                var bmp = new Bitmap(best.W, best.H, PixelFormat.Format32bppArgb);
                var data = bmp.LockBits(new Rectangle(0, 0, best.W, best.H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var bgra = new byte[best.W * best.H * 4];
                for (int i = 0; i < best.W * best.H; i++)
                {
                    bgra[i * 4] = best.Rgba[i * 4 + 2];
                    bgra[i * 4 + 1] = best.Rgba[i * 4 + 1];
                    bgra[i * 4 + 2] = best.Rgba[i * 4];
                    bgra[i * 4 + 3] = best.Rgba[i * 4 + 3];
                }
                Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
                bmp.UnlockBits(data);
                return bmp;
            }
            catch { return null; }
        }

        // ---------- GTA V ----------
        public static Bitmap RenderGtaV(string modelPath, List<string> texturePaths, int width, int height)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var tris = LoadGtaVTris(modelPath, texturePaths);
            var bmp = RenderTris(tris, width, height);
            LastInfo += " totalMs=" + sw.ElapsedMilliseconds;
            return bmp;
        }
        public static List<Tri> LoadGtaVTris(string modelPath, List<string> texturePaths)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var textures = new Dictionary<string, TexImg>(StringComparer.OrdinalIgnoreCase);
            foreach (var tp in texturePaths)
            {
                try
                {
                    string ext = Path.GetExtension(tp).ToLower();
                    if (ext == ".dds" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp")
                    {
                        var img = Generic3D.LoadImageFile(tp);
                        if (img != null)
                        {
                            string key = Path.GetFileNameWithoutExtension(tp);
                            img.Name = key;
                            if (!textures.ContainsKey(key)) textures[key] = img;
                        }
                        continue;
                    }
                    var ytd = new YtdFile();
                    ytd.Load(File.ReadAllBytes(tp));
                    if (ytd.TextureDict == null || ytd.TextureDict.Dict == null) continue;
                    foreach (var kv in ytd.TextureDict.Dict)
                    {
                        var tx = kv.Value;
                        if (tx == null || string.IsNullOrEmpty(tx.Name)) continue;
                        if (textures.ContainsKey(tx.Name)) continue;
                        var img = DecodeTexture(tx);
                        if (img != null) { img.Name = tx.Name; textures[tx.Name] = img; }
                    }
                }
                catch { }
            }
            long texMs = sw.ElapsedMilliseconds;

            var tris = new List<Tri>();
            if (modelPath.EndsWith(".yft", StringComparison.OrdinalIgnoreCase))
            {
                var yft = new YftFile();
                yft.Load(File.ReadAllBytes(modelPath));
                if (yft.Fragment != null)
                {
                    AddDrawable(yft.Fragment.Drawable, textures, tris);
                    if (yft.Fragment.DrawableArray != null && yft.Fragment.DrawableArray.data_items != null)
                        foreach (var d in yft.Fragment.DrawableArray.data_items) AddDrawable(d, textures, tris, 0, 0, 0, false, DrawablePartName(d));
                    AddWheels(yft, textures, tris);
                }
            }
            else if (modelPath.EndsWith(".ydr", StringComparison.OrdinalIgnoreCase))
            {
                var ydr = new YdrFile();
                RpfFile.LoadResourceFile(ydr, File.ReadAllBytes(modelPath), 165);
                AddDrawable(ydr.Drawable, textures, tris);
            }
            long parseMs = sw.ElapsedMilliseconds;
            LastInfo = "tris=" + tris.Count + " tex=" + textures.Count + " " + TexStats(tris) + " texMs=" + texMs + " parseMs=" + parseMs;
            return tris;
        }

        static string DrawablePartName(DrawableBase d)
        {
            try
            {
                foreach (string prop in new[] { "GroupName", "Name" })
                {
                    var pi = d.GetType().GetProperty(prop);
                    if (pi != null)
                    {
                        object v = pi.GetValue(d, null);
                        string n = v == null ? "" : v.ToString().Trim().ToLowerInvariant();
                        if (n.Length > 0 && n != "0") return n;
                    }
                }
            }
            catch { }
            return "bodyshell";
        }
        static void AddDrawable(DrawableBase d, Dictionary<string, TexImg> textures, List<Tri> tris, float ox = 0, float oy = 0, float oz = 0, bool mirrorX = false, string partName = "bodyshell")
        {
            if (d == null || d.DrawableModels == null) return;
            // texturas embebidas
            try
            {
                if (d.ShaderGroup != null && d.ShaderGroup.TextureDictionary != null && d.ShaderGroup.TextureDictionary.Dict != null)
                    foreach (var kv in d.ShaderGroup.TextureDictionary.Dict)
                    {
                        var tx = kv.Value;
                        if (tx != null && !string.IsNullOrEmpty(tx.Name) && !textures.ContainsKey(tx.Name))
                        {
                            var img = DecodeTexture(tx);
                            if (img != null) { img.Name = tx.Name; textures[tx.Name] = img; }
                        }
                    }
            }
            catch { }
            var models = d.DrawableModels.High ?? d.DrawableModels.Med ?? d.DrawableModels.Low ?? d.DrawableModels.VLow;
            if (models == null) return;
            ShaderFX[] shaders = null;
            try { if (d.ShaderGroup != null && d.ShaderGroup.Shaders != null) shaders = d.ShaderGroup.Shaders.data_items; } catch { }
            foreach (var model in models)
            {
                if (model == null || model.Geometries == null) continue;
                for (int gi = 0; gi < model.Geometries.Length; gi++)
                {
                    var geo = model.Geometries[gi];
                    if (geo == null || geo.VertexData == null || geo.IndexBuffer == null) continue;
                    var vd = geo.VertexData;
                    byte[] vb = vd.VertexBytes;
                    ushort[] ib = geo.IndexBuffer.Indices;
                    if (vb == null || ib == null) continue;
                    int stride = vd.VertexStride;
                    int vcount = vd.VertexCount;
                    if (stride <= 0 || vcount <= 0 || vb.Length < stride * vcount) continue;
                    string vtype = vd.VertexType.ToString();
                    int nOff, cOff, uvOff;
                    Layout(vtype, stride, out nOff, out cOff, out uvOff);
                    var verts = new Vert[vcount];
                    for (int i = 0; i < vcount; i++)
                    {
                        int o = i * stride;
                        var v = new Vert();
                        v.X = BitConverter.ToSingle(vb, o);
                        v.Y = BitConverter.ToSingle(vb, o + 4);
                        v.Z = BitConverter.ToSingle(vb, o + 8);
                        if (mirrorX) v.X = -v.X;
                        v.X += ox; v.Y += oy; v.Z += oz;
                        if (nOff >= 0)
                        {
                            v.Nx = BitConverter.ToSingle(vb, o + nOff) * (mirrorX ? -1 : 1);
                            v.Ny = BitConverter.ToSingle(vb, o + nOff + 4);
                            v.Nz = BitConverter.ToSingle(vb, o + nOff + 8);
                        }
                        else { v.Nx = 0; v.Ny = 0; v.Nz = 1; }
                        if (cOff >= 0)
                        {
                            // GTA V: el alfa de vértice es suciedad/AO, NO opacidad. Usarlo como alfa agujerea la carrocería.
                            byte dirt = vb[o + cOff + 3];
                            byte ao = (byte)(208 + 47 * dirt / 255);
                            v.R = ao; v.G = ao; v.B = ao; v.A = 255;
                        }
                        else { v.R = 255; v.G = 255; v.B = 255; v.A = 255; }
                        if (uvOff >= 0) { v.U = BitConverter.ToSingle(vb, o + uvOff); v.V = BitConverter.ToSingle(vb, o + uvOff + 4); }
                        verts[i] = v;
                    }
                    ShaderFX shader = geo.Shader;
                    if (shader == null && shaders != null && model.ShaderMapping != null && gi < model.ShaderMapping.Length)
                    {
                        int si = model.ShaderMapping[gi];
                        if (si >= 0 && si < shaders.Length) shader = shaders[si];
                    }
                    TexImg tex = null;
                    bool transparent = false;
                    bool alphaTest = false;
                    bool doubleSided = false;
                    float opacity = 1f;
                    float spec = 0.25f;
                    float tintR = 1, tintG = 1, tintB = 1;
                    string matName = "";
                    // centro Y de la geometría: luces delanteras vs traseras si falta la textura
                    float geoCy = 0; int geoN = 0;
                    for (int vi2 = 0; vi2 < vcount; vi2 += Math.Max(1, vcount / 64)) { geoCy += verts[vi2].Y; geoN++; }
                    if (geoN > 0) geoCy /= geoN;
                    if (shader != null)
                    {
                        uint sh = shader.Name.Hash;
                        bool isPaint = sh == 4194005809u || sh == 3991427851u || sh == 3760832398u || sh == 3234562258u || sh == 3003508039u || sh == 2709275188u;
                        bool isGlass = sh == 2090390023u || sh == 3381030082u || sh == 3656960447u || sh == 2389075207u;
                        bool isLights = sh == 3843401447u || sh == 260821129u || sh == 1476233142u;
                        bool isTire = sh == 492767694u;
                        // primer parámetro de textura = diffuse en los shaders de vehículo GTA V
                        string diffuseName = null;
                        if (shader.ParametersList != null && shader.ParametersList.Parameters != null)
                        {
                            int bestScore = int.MinValue;
                            foreach (var par in shader.ParametersList.Parameters)
                                if (par.DataType == 0 && par.Data is TextureBase)
                                {
                                    string cand = ((TextureBase)par.Data).Name;
                                    if (string.IsNullOrEmpty(cand)) continue;
                                    string cl = cand.ToLower();
                                    int score = 0;
                                    if (IsAuxTextureName(cl)) score -= 100;
                                    if (cl.Contains("diff") || cl.Contains("body") || cl.Contains("interior")
                                        || cl.Contains("detail") || cl.Contains("paint") || cl.Contains("livery")
                                        || cl.Contains("sign") || cl.Contains("template")) score += 20;
                                    if (FindTexture(textures, cand) != null) score += 50;
                                    if (score > bestScore) { bestScore = score; diffuseName = cand; }
                                }
                        }
                        string dn0 = (diffuseName ?? "").ToLower();
                        matName = (isPaint ? "paint|" : isLights ? "lamp|" : isGlass ? "glass|" : isTire ? "tire|" : "trim|")
                            + (diffuseName ?? "");
                        string dn = dn0;
                        bool diffuseUsable = diffuseName != null && !IsAuxTextureName(dn);
                        if (isGlass)
                        {
                            transparent = true; opacity = 0.38f; spec = 0.85f;
                            tintR = 0.32f; tintG = 0.44f; tintB = 0.54f;
                            if (diffuseUsable) tex = FindTexture(textures, diffuseName);
                        }
                        else if (isPaint)
                        {
                            // pintura: color de carrocería elegido para preview, sombreado suave sin lavar
                            tintR = 0.62f; tintG = 0.66f; tintB = 0.72f; spec = 0.6f;
                            if (diffuseUsable)
                            {
                                var paintTex = FindTexture(textures, diffuseName);
                                if (paintTex != null && (dn.Contains("sign") || dn.Contains("livery")
                                    || TexColorVariance(paintTex) > 38f))
                                {
                                    tex = paintTex; tintR = tintG = tintB = 1f;
                                }
                            }
                        }
                        else if (isLights)
                        {
                            spec = 0.35f; opacity = 0.96f;
                            if (diffuseUsable) tex = FindTexture(textures, diffuseName);
                            if (tex == null)
                            {
                                if (geoCy < -0.4f) { tintR = 0.72f; tintG = 0.1f; tintB = 0.08f; }
                                else { tintR = 0.88f; tintG = 0.9f; tintB = 0.9f; }
                            }
                        }
                        else if (isTire)
                        {
                            spec = 0.06f;
                            if (diffuseUsable) tex = FindTexture(textures, diffuseName);
                            if (tex == null) { tintR = tintG = tintB = 0.1f; }
                        }
                        else
                        {
                            if (diffuseUsable) tex = FindTexture(textures, diffuseName);
                            if (tex == null)
                            {
                                float sr, sg, sb;
                                if (SemanticTint(diffuseName, out sr, out sg, out sb)) { tintR = sr; tintG = sg; tintB = sb; }
                                else if (dn.Contains("doorshut")) { tintR = tintG = tintB = 0.18f; }
                                else if (dn.Contains("detail2") || dn.Contains("int_objects")) { tintR = 0.28f; tintG = 0.28f; tintB = 0.3f; }
                                else { tintR = tintG = tintB = 0.5f; }
                            }
                            if (dn.Contains("glass") || dn.Contains("vidro")) { transparent = true; opacity = 0.45f; }
                            // interior/tapizado se ve desde adentro: doble cara
                            if (dn.Contains("interior") || dn.Contains("painel") || dn.Contains("banco") || dn.Contains("carpete") || dn.Contains("leather") || dn.Contains("couro") || dn.Contains("tapizado"))
                                doubleSided = true;
                        }
                        if (shader.RenderBucket >= 1 && shader.RenderBucket <= 2 && !isLights && !isGlass)
                        {
                            // bucket transparente genérico (calcos/diales): alfa de textura manda
                            alphaTest = true;
                        }
                    }
                    if (tex == null && tintR == 1 && tintG == 1 && tintB == 1) { tintR = tintG = tintB = 0.55f; }
                    for (int i = 0; i + 2 < ib.Length; i += 3)
                    {
                        int a = ib[i], b = ib[i + 1], c = ib[i + 2];
                        if (a >= vcount || b >= vcount || c >= vcount) continue;
                        tris.Add(new Tri { A = verts[a], B = mirrorX ? verts[c] : verts[b], C = mirrorX ? verts[b] : verts[c], Tex = tex, Transparent = transparent, Spec = spec, TintR = tintR, TintG = tintG, TintB = tintB, Opacity = opacity, AlphaTest = alphaTest, DoubleSided = doubleSided, MatName = matName, PartName = string.IsNullOrEmpty(partName) ? "bodyshell" : partName });
                    }
                }
            }
        }

        // Algunos autores ponen casi todo bajo shader de pintura (Bora:
        // 215k tris paint) y vicerpf decima la carroceria 5x. Remapeamos
        // paint cuyo diffuse no es carroceria -> trim, y luces -> lamp,
        // guardando copia; el original no se toca.
        public static int RemapVehicleShaders(string inPath, string outPath)
        {
            int changed = 0;
            try
            {
                var yft = new YftFile();
                yft.Load(File.ReadAllBytes(inPath));
                var drawables = new List<DrawableBase>();
                if (yft.Fragment != null)
                {
                    if (yft.Fragment.Drawable != null) drawables.Add(yft.Fragment.Drawable);
                    if (yft.Fragment.DrawableArray != null && yft.Fragment.DrawableArray.data_items != null)
                        foreach (var d in yft.Fragment.DrawableArray.data_items) if (d != null) drawables.Add(d);
                }
                string[] lampWords = { "light", "farol", "farot", "lanterna", "pioneer", "sinaleira", "pisca" };
                string[] trimWords = { "preto", "black", "negro", "cinza", "gris llanta", "llanta", "interior",
                    "painel", "banco", "carpete", "couro", "leather", "tapizado", "plastic", "plastico",
                    "borracha", "goma", "under", "motor", "toro", "detail", "doorshut", "trim" };
                foreach (var d in drawables)
                {
                    if (d.ShaderGroup == null || d.ShaderGroup.Shaders == null || d.ShaderGroup.Shaders.data_items == null) continue;
                    foreach (var shader in d.ShaderGroup.Shaders.data_items)
                    {
                        if (shader == null) continue;
                        uint sh = shader.Name.Hash;
                        bool isPaint = sh == 4194005809u || sh == 3991427851u || sh == 3760832398u
                            || sh == 3234562258u || sh == 3003508039u || sh == 2709275188u;
                        if (!isPaint) continue;
                        string diffuse = "";
                        if (shader.ParametersList != null && shader.ParametersList.Parameters != null)
                            foreach (var par in shader.ParametersList.Parameters)
                                if (par.DataType == 0 && par.Data is TextureBase)
                                {
                                    string cand = ((TextureBase)par.Data).Name;
                                    if (!string.IsNullOrEmpty(cand) && !IsAuxTextureName(cand.ToLower()))
                                    { diffuse = cand.ToLower(); break; }
                                }
                        if (diffuse.Length == 0) continue;
                        uint target = 0;
                        foreach (var w in lampWords) if (diffuse.Contains(w)) { target = 3843401447u; break; }
                        if (target == 0 && (diffuse == "off" || diffuse.StartsWith("off_") || diffuse.StartsWith("off ")))
                            target = 3843401447u;
                        if (target == 0)
                            foreach (var w in trimWords) if (diffuse.Contains(w)) { target = 714256100u; break; }
                        if (target == 0) continue;
                        if (SetShaderHash(shader, target)) changed++;
                    }
                }
                if (changed == 0) return 0;
                byte[] data = yft.Save();
                if (data == null || data.Length == 0) return 0;
                File.WriteAllBytes(outPath, data);
                return changed;
            }
            catch { return 0; }
        }
        static bool SetShaderHash(ShaderFX shader, uint hash)
        {
            try
            {
                var nameProp = shader.GetType().GetProperty("Name");
                if (nameProp == null) return false;
                object name = nameProp.GetValue(shader, null);
                if (name == null) return false;
                var hashProp = name.GetType().GetProperty("Hash");
                if (hashProp != null && hashProp.CanWrite)
                {
                    hashProp.SetValue(name, hash, null);
                    if (nameProp.CanWrite) nameProp.SetValue(shader, name, null);
                    return shader.Name.Hash == hash;
                }
                var hashField = name.GetType().GetField("Hash");
                if (hashField != null)
                {
                    hashField.SetValue(name, hash);
                    if (nameProp.CanWrite) nameProp.SetValue(shader, name, null);
                    return shader.Name.Hash == hash;
                }
                // MetaHash con constructor uint
                var ctor = name.GetType().GetConstructor(new[] { typeof(uint) });
                if (ctor != null && nameProp.CanWrite)
                {
                    nameProp.SetValue(shader, ctor.Invoke(new object[] { hash }), null);
                    return shader.Name.Hash == hash;
                }
                return false;
            }
            catch { return false; }
        }

        public static string[] YftGroupNames(string modelPath)
        {
            var names = new List<string>();
            try
            {
                var yft = new YftFile();
                yft.Load(File.ReadAllBytes(modelPath));
                var frag = yft.Fragment;
                if (frag != null && frag.PhysicsLODGroup != null && frag.PhysicsLODGroup.PhysicsLOD1 != null
                    && frag.PhysicsLODGroup.PhysicsLOD1.Children != null
                    && frag.PhysicsLODGroup.PhysicsLOD1.Children.data_items != null)
                    foreach (var ch in frag.PhysicsLODGroup.PhysicsLOD1.Children.data_items)
                        if (!string.IsNullOrEmpty(ch.GroupName)) names.Add(ch.GroupName.ToLowerInvariant());
                if (frag != null && frag.Drawable != null && frag.Drawable.Skeleton != null
                    && frag.Drawable.Skeleton.Bones != null && frag.Drawable.Skeleton.Bones.Items != null)
                    foreach (var b in frag.Drawable.Skeleton.Bones.Items)
                        if (!string.IsNullOrEmpty(b.Name)) names.Add(b.Name.ToLowerInvariant());
            }
            catch { }
            return names.ToArray();
        }
        static void AddWheels(YftFile yft, Dictionary<string, TexImg> textures, List<Tri> tris)
        {
            try
            {
                var frag = yft.Fragment;
                if (frag.PhysicsLODGroup == null || frag.PhysicsLODGroup.PhysicsLOD1 == null) return;
                var lod = frag.PhysicsLODGroup.PhysicsLOD1;
                if (lod.Children == null || lod.Children.data_items == null) return;
                // huesos por tag
                var boneByTag = new Dictionary<ushort, Bone>();
                if (frag.Drawable != null && frag.Drawable.Skeleton != null && frag.Drawable.Skeleton.Bones != null && frag.Drawable.Skeleton.Bones.Items != null)
                    foreach (var b in frag.Drawable.Skeleton.Bones.Items) boneByTag[b.Tag] = b;
                // malla de rueda: primer hijo wheel_* con geometría
                FragDrawable wheelMesh = null;
                foreach (var ch in lod.Children.data_items)
                {
                    if (ch.GroupName == null || !ch.GroupName.StartsWith("wheel")) continue;
                    var d = ch.Drawable1;
                    if (d != null && d.DrawableModels != null && d.DrawableModels.High != null && d.DrawableModels.High.Length > 0
                        && d.DrawableModels.High[0].Geometries != null && d.DrawableModels.High[0].Geometries.Length > 0)
                    { wheelMesh = d; break; }
                }
                if (wheelMesh == null) return;
                foreach (var ch in lod.Children.data_items)
                {
                    if (ch.GroupName == null || !ch.GroupName.StartsWith("wheel")) continue;
                    Bone bone;
                    if (!boneByTag.TryGetValue(ch.BoneTag, out bone)) continue;
                    bool right = ch.GroupName.Contains("_r");
                    AddDrawable(wheelMesh, textures, tris, bone.Translation.X, bone.Translation.Y, bone.Translation.Z, right, ch.GroupName.ToLowerInvariant());
                }
            }
            catch { }
        }
        static void Layout(string vtype, int stride, out int nOff, out int cOff, out int uvOff)
        {
            // RAGE GTA V: P=posición 12, B=blend 4, N=normal 12, C=color 4,
            // T=texcoord 8 (el primero es UV0), X=tangente 16, H=half 4.
            nOff = -1; cOff = -1; uvOff = -1;
            int off = 0;
            foreach (char ch in vtype)
            {
                if (ch == 'P') off += 12;
                else if (ch == 'B') off += 4;
                else if (ch == 'N') { nOff = off; off += 12; }
                else if (ch == 'C') { if (cOff < 0) cOff = off; off += 4; }
                else if (ch == 'T') { if (uvOff < 0) uvOff = off; off += 8; }
                else if (ch == 'X') off += 16;
                else if (ch == 'H') off += 4;
            }
            if (off != stride && uvOff >= 0 && uvOff + 8 > stride) uvOff = -1;
        }

        // ---------- Texturas GTA ----------
        public static TexImg DecodeTexture(Texture tx)
        {
            try
            {
                if (tx.Data == null || tx.Data.FullData == null) return null;
                return DecodeRaw(tx.Data.FullData, tx.Width, tx.Height, tx.Format.ToString());
            }
            catch { return null; }
        }
        public static TexImg DecodeRaw(byte[] data, int w, int h, string format)
        {
            if (w <= 0 || h <= 0) return null;
            // elegir mip <=512 para velocidad
            int level = 0;
            while ((w >> (level + 1)) >= 64 && (w >> level) > 1024) level++;
            int offset = 0;
            for (int i = 0; i < level; i++) offset += MipSize(Math.Max(1, w >> i), Math.Max(1, h >> i), format);
            int mw = Math.Max(1, w >> level), mh = Math.Max(1, h >> level);
            var img = new TexImg { W = mw, H = mh, Rgba = new byte[mw * mh * 4] };
            if (format.Contains("DXT1")) DecodeBC(data, offset, mw, mh, img.Rgba, 1);
            else if (format.Contains("DXT3") || format.Contains("BC2")) DecodeBC(data, offset, mw, mh, img.Rgba, 2);
            else if (format.Contains("DXT5") || format.Contains("BC3")) DecodeBC(data, offset, mw, mh, img.Rgba, 3);
            else if (format.Contains("ATI1")) DecodeBC(data, offset, mw, mh, img.Rgba, 4);
            else if (format.Contains("ATI2")) DecodeBC(data, offset, mw, mh, img.Rgba, 5);
            else if (format.Contains("A8R8G8B8") || format.Contains("X8R8G8B8"))
            {
                for (int i = 0; i < mw * mh; i++)
                {
                    int s = offset + i * 4; if (s + 3 >= data.Length) break;
                    img.Rgba[i * 4] = data[s + 2]; img.Rgba[i * 4 + 1] = data[s + 1]; img.Rgba[i * 4 + 2] = data[s];
                    img.Rgba[i * 4 + 3] = format.Contains("X8") ? (byte)255 : data[s + 3];
                }
            }
            else if (format.Contains("A8B8G8R8"))
            {
                int n = Math.Min(img.Rgba.Length, data.Length - offset);
                if (n > 0) Array.Copy(data, offset, img.Rgba, 0, n);
            }
            else if (format.Contains("L8") || format.EndsWith("A8"))
            {
                for (int i = 0; i < mw * mh; i++)
                {
                    int s = offset + i; if (s >= data.Length) break;
                    img.Rgba[i * 4] = img.Rgba[i * 4 + 1] = img.Rgba[i * 4 + 2] = data[s]; img.Rgba[i * 4 + 3] = 255;
                }
            }
            else return null; // BC7 y otros: sin decodificar
            return img;
        }
        static int MipSize(int w, int h, string format)
        {
            if (format.Contains("DXT1") || format.Contains("ATI1")) return Math.Max(1, w / 4) * Math.Max(1, h / 4) * 8;
            if (format.Contains("DXT") || format.Contains("ATI2") || format.Contains("BC7")) return Math.Max(1, w / 4) * Math.Max(1, h / 4) * 16;
            if (format.Contains("8888")) return w * h * 4;
            return w * h;
        }
        static void DecodeBC(byte[] data, int offset, int w, int h, byte[] rgba, int kind)
        {
            int blockSize = (kind == 1 || kind == 4) ? 8 : 16;
            int bw = Math.Max(1, (w + 3) / 4), bh = Math.Max(1, (h + 3) / 4);
            for (int by = 0; by < bh; by++)
                for (int bx = 0; bx < bw; bx++)
                {
                    int bo = offset + (by * bw + bx) * blockSize;
                    if (bo + blockSize > data.Length) return;
                    var alphas = new byte[16];
                    for (int i = 0; i < 16; i++) alphas[i] = 255;
                    int co = bo;
                    if (kind == 2) // DXT3 alpha 4bit
                    {
                        for (int i = 0; i < 16; i++)
                        {
                            byte b = data[bo + i / 2];
                            alphas[i] = (byte)(((i % 2 == 0) ? (b & 15) : (b >> 4)) * 17);
                        }
                        co = bo + 8;
                    }
                    else if (kind == 3 || kind == 5) // DXT5 / BC5 alpha block(s)
                    {
                        DecodeAlphaBlock(data, bo, alphas);
                        co = bo + 8;
                        if (kind == 5)
                        {
                            var g = new byte[16]; DecodeAlphaBlock(data, bo + 8, g);
                            for (int y = 0; y < 4; y++)
                                for (int x = 0; x < 4; x++)
                                {
                                    int px = bx * 4 + x, py = by * 4 + y;
                                    if (px >= w || py >= h) continue;
                                    int idx = (py * w + px) * 4;
                                    rgba[idx] = alphas[y * 4 + x]; rgba[idx + 1] = g[y * 4 + x]; rgba[idx + 2] = 255; rgba[idx + 3] = 255;
                                }
                            continue;
                        }
                    }
                    else if (kind == 4)
                    {
                        DecodeAlphaBlock(data, bo, alphas);
                        for (int y = 0; y < 4; y++)
                            for (int x = 0; x < 4; x++)
                            {
                                int px = bx * 4 + x, py = by * 4 + y;
                                if (px >= w || py >= h) continue;
                                int idx = (py * w + px) * 4;
                                rgba[idx] = rgba[idx + 1] = rgba[idx + 2] = alphas[y * 4 + x]; rgba[idx + 3] = 255;
                            }
                        continue;
                    }
                    ushort c0 = BitConverter.ToUInt16(data, co);
                    ushort c1 = BitConverter.ToUInt16(data, co + 2);
                    uint bits = BitConverter.ToUInt32(data, co + 4);
                    var cols = new byte[4, 4];
                    Unpack565(c0, cols, 0); Unpack565(c1, cols, 1);
                    if (c0 > c1 || kind != 1)
                    {
                        for (int ch = 0; ch < 3; ch++)
                        {
                            cols[2, ch] = (byte)((2 * cols[0, ch] + cols[1, ch]) / 3);
                            cols[3, ch] = (byte)((cols[0, ch] + 2 * cols[1, ch]) / 3);
                        }
                        cols[2, 3] = 255; cols[3, 3] = 255;
                    }
                    else
                    {
                        for (int ch = 0; ch < 3; ch++) cols[2, ch] = (byte)((cols[0, ch] + cols[1, ch]) / 2);
                        cols[2, 3] = 255; cols[3, 3] = 0;
                    }
                    for (int y = 0; y < 4; y++)
                        for (int x = 0; x < 4; x++)
                        {
                            int px = bx * 4 + x, py = by * 4 + y;
                            if (px >= w || py >= h) continue;
                            int sel = (int)((bits >> (2 * (y * 4 + x))) & 3);
                            int idx = (py * w + px) * 4;
                            rgba[idx] = cols[sel, 0]; rgba[idx + 1] = cols[sel, 1]; rgba[idx + 2] = cols[sel, 2];
                            rgba[idx + 3] = kind == 1 ? cols[sel, 3] : alphas[y * 4 + x];
                        }
                }
        }
        static void DecodeAlphaBlock(byte[] data, int bo, byte[] alphas)
        {
            int a0 = data[bo], a1 = data[bo + 1];
            var table = new byte[8];
            table[0] = (byte)a0; table[1] = (byte)a1;
            if (a0 > a1) for (int i = 2; i < 8; i++) table[i] = (byte)(((8 - i) * a0 + (i - 1) * a1) / 7);
            else { for (int i = 2; i < 6; i++) table[i] = (byte)(((6 - i) * a0 + (i - 1) * a1) / 5); table[6] = 0; table[7] = 255; }
            ulong bits = 0;
            for (int i = 0; i < 6; i++) bits |= (ulong)data[bo + 2 + i] << (8 * i);
            for (int i = 0; i < 16; i++) alphas[i] = table[(bits >> (3 * i)) & 7];
        }
        static void Unpack565(ushort c, byte[,] cols, int i)
        {
            int r = (c >> 11) & 31, g = (c >> 5) & 63, b = c & 31;
            cols[i, 0] = (byte)((r << 3) | (r >> 2));
            cols[i, 1] = (byte)((g << 2) | (g >> 4));
            cols[i, 2] = (byte)((b << 3) | (b >> 2));
            cols[i, 3] = 255;
        }

        // ---------- Render ----------
        public static Bitmap RenderTris(List<Tri> tris, int width, int height)
        {
            return RenderTris(tris, width, height, 36.5f, 19f, 1f, false, 0);
        }
        // yaw/pitch en grados. Exterior: órbita alrededor del auto (yaw 0 = frente).
        // Interior: cámara en el asiento del conductor mirando al tablero (yaw 0 = al frente).
        public static Bitmap RenderTris(List<Tri> tris, int width, int height, float yawDeg, float pitchDeg, float zoom, bool interior, int maxTris)
        {
            return RenderTris(tris, width, height, yawDeg, pitchDeg, zoom, interior, maxTris, 0, 0);
        }
        public static Bitmap RenderTris(List<Tri> tris, int width, int height, float yawDeg, float pitchDeg, float zoom, bool interior, int maxTris, float panX, float panY)
        {
            var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            if (tris.Count == 0) return bmp;
            // Bounds robustos: vértices sueltos/collider/LOD no deben achicar el auto.
            int nv = tris.Count * 3;
            var xs = new float[nv]; var ys = new float[nv]; var zs = new float[nv]; int vi2 = 0;
            foreach (var t in tris)
                foreach (var v in new[] { t.A, t.B, t.C })
                { xs[vi2] = v.X; ys[vi2] = v.Y; zs[vi2] = v.Z; vi2++; }
            Array.Sort(xs); Array.Sort(ys); Array.Sort(zs);
            // Centro por mediana + ventana: llantas/nodos lejanos (Assetto) no encuadran.
            float medX = xs[nv / 2], medY = ys[nv / 2], medZ = zs[nv / 2];
            float winX = Math.Max(2.5f, (xs[(int)(nv * 0.85)] - xs[(int)(nv * 0.15)]) * 1.8f);
            float winY = Math.Max(3.5f, (ys[(int)(nv * 0.85)] - ys[(int)(nv * 0.15)]) * 1.8f);
            float winZ = Math.Max(2.0f, (zs[(int)(nv * 0.85)] - zs[(int)(nv * 0.15)]) * 1.8f);
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < nv; i++)
            {
                if (Math.Abs(xs[i] - medX) > winX || Math.Abs(ys[i] - medY) > winY || Math.Abs(zs[i] - medZ) > winZ) continue;
                if (xs[i] < minX) minX = xs[i]; if (xs[i] > maxX) maxX = xs[i];
                if (ys[i] < minY) minY = ys[i]; if (ys[i] > maxY) maxY = ys[i];
                if (zs[i] < minZ) minZ = zs[i]; if (zs[i] > maxZ) maxZ = zs[i];
            }
            if (minX == float.MaxValue) { minX = xs[0]; maxX = xs[nv - 1]; minY = ys[0]; maxY = ys[nv - 1]; minZ = zs[0]; maxZ = zs[nv - 1]; }
            // Si el bounds completo ya es de un auto, usarlo tal cual (centro exacto).
            if (xs[nv - 1] - xs[0] <= 8f && ys[nv - 1] - ys[0] <= 9f && zs[nv - 1] - zs[0] <= 5f)
            { minX = xs[0]; maxX = xs[nv - 1]; minY = ys[0]; maxY = ys[nv - 1]; minZ = zs[0]; maxZ = zs[nv - 1]; }
            float cx = (minX + maxX) / 2, cy = (minY + maxY) / 2, cz = (minZ + maxZ) / 2;
            float sizeX = maxX - minX, sizeY = maxY - minY, sizeZ = maxZ - minZ;
            float radius = 0.5f * (float)Math.Sqrt(sizeX * sizeX + sizeY * sizeY + sizeZ * sizeZ);
            if (radius <= 0) radius = 1;
            if (zoom < 0.05f) zoom = 0.05f; if (zoom > 60f) zoom = 60f;
            float yaw = yawDeg * (float)Math.PI / 180f;
            float pitch = pitchDeg * (float)Math.PI / 180f;
            float camX, camY, camZ;
            float[] fwd;
            float focal;
            if (interior)
            {
                // asiento del conductor (izquierda, frente +Y), ojos a ~70% de la altura
                camX = cx - sizeX * 0.21f;
                camY = cy - sizeY * 0.04f;
                camZ = minZ + sizeZ * 0.70f;
                float cp = (float)Math.Cos(pitch);
                fwd = Norm((float)Math.Sin(yaw) * cp, (float)Math.Cos(yaw) * cp, (float)Math.Sin(pitch));
                focal = height * 0.72f * zoom;
            }
            else
            {
                if (pitchDeg < -12f) pitch = -12f * (float)Math.PI / 180f;
                if (pitchDeg > 78f) pitch = 78f * (float)Math.PI / 180f;
                float cp = (float)Math.Cos(pitch);
                float[] camDir = Norm((float)Math.Sin(yaw) * cp, (float)Math.Cos(yaw) * cp, (float)Math.Sin(pitch));
                float dist = radius * 3.2f;
                camX = cx + camDir[0] * dist; camY = cy + camDir[1] * dist; camZ = cz + camDir[2] * dist;
                fwd = Norm(cx - camX, cy - camY, cz - camZ);
                // Focal FIJA (no depende del ángulo): rotar no hace zoom in/out.
                float distF = radius * 3.2f;
                float desiredPx = Math.Min(width * 0.42f, height * 0.62f);
                focal = desiredPx * distF / radius * zoom;
            }
            float[] right = Norm(Cross(fwd, new float[] { 0, 0, 1 }));
            float[] up = Cross(right, fwd);
            // diezmado para rotar rápido durante el arrastre
            // Sin diezmado: sólido y texturizado siempre, también al arrastrar.
            // Solo se descartan tris totalmente fuera del bounds robusto expandido.
            var draw = new List<Tri>(tris.Count);
            float exX = sizeX * 0.85f + 0.5f, exY = sizeY * 0.85f + 0.5f, exZ = sizeZ * 0.85f + 0.5f;
            foreach (var t in tris)
            {
                bool inside = false;
                foreach (var v in new[] { t.A, t.B, t.C })
                    if (Math.Abs(v.X - cx) <= exX && Math.Abs(v.Y - cy) <= exY && Math.Abs(v.Z - cz) <= exZ) { inside = true; break; }
                if (inside) draw.Add(t);
            }
            if (draw.Count == 0) draw = tris;
            var pixels = new byte[width * height * 4];
            var zbuf = new float[width * height];
            for (int i = 0; i < zbuf.Length; i++) zbuf[i] = float.MaxValue;
            for (int y = 0; y < height; y++)
            {
                float tt = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float dxn = (x - width * 0.5f) / Math.Max(1f, width * 0.55f);
                    float dyn = (y - height * 0.40f) / Math.Max(1f, height * 0.55f);
                    float spot = Math.Max(0f, 1f - (dxn * dxn + dyn * dyn));
                    spot = spot * spot;
                    int r = (int)(24 - 11 * tt + 30 * spot);
                    int g = (int)(22 - 9 * tt + 24 * spot);
                    int b = (int)(20 - 7 * tt + 12 * spot);
                    int idx = (y * width + x) * 4;
                    pixels[idx] = (byte)Math.Min(255, b);
                    pixels[idx + 1] = (byte)Math.Min(255, g);
                    pixels[idx + 2] = (byte)Math.Min(255, r);
                    pixels[idx + 3] = 255;
                }
            }
            if (!interior)
            {
                float padX = sizeX * 0.22f + 0.25f, padY = sizeY * 0.12f + 0.25f;
                var corners = new[]
                {
                    Project(new Vert { X = minX - padX, Y = minY - padY, Z = minZ }, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY),
                    Project(new Vert { X = maxX + padX, Y = minY - padY, Z = minZ }, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY),
                    Project(new Vert { X = minX - padX, Y = maxY + padY, Z = minZ }, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY),
                    Project(new Vert { X = maxX + padX, Y = maxY + padY, Z = minZ }, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY),
                    Project(new Vert { X = cx, Y = cy, Z = minZ }, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY)
                };
                float fx0 = float.MaxValue, fx1 = float.MinValue, fy0 = float.MaxValue, fy1 = float.MinValue;
                foreach (var c in corners)
                {
                    if (c.X < fx0) fx0 = c.X; if (c.X > fx1) fx1 = c.X;
                    if (c.Y < fy0) fy0 = c.Y; if (c.Y > fy1) fy1 = c.Y;
                }
                float floorCx = corners[4].X, floorCy = corners[4].Y + (fy1 - fy0) * 0.10f;
                float floorRx = Math.Max(30f, (fx1 - fx0) * 0.50f);
                float floorRy = Math.Max(10f, (fy1 - fy0) * 0.42f);
                int x0 = Math.Max(0, (int)(floorCx - floorRx - 4));
                int x1 = Math.Min(width - 1, (int)(floorCx + floorRx + 4));
                int y0 = Math.Max(0, (int)(floorCy - floorRy - 4));
                int y1 = Math.Min(height - 1, (int)(floorCy + floorRy + 4));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float ex = (x - floorCx) / floorRx;
                        float ey = (y - floorCy) / floorRy;
                        float d2 = ex * ex + ey * ey;
                        if (d2 > 1f) continue;
                        float edge = (float)Math.Sqrt(d2);
                        float glow = Math.Max(0f, 1f - edge);
                        int pr = (int)(34 + 34 * glow);
                        int pg = (int)(31 + 29 * glow);
                        int pb = (int)(27 + 18 * glow);
                        if (edge > 0.98f) { pr = 128; pg = 100; pb = 48; }
                        else if (edge > 0.90f) { pr = (int)(pr * 0.75 + 70); pg = (int)(pg * 0.75 + 54); pb = (int)(pb * 0.75 + 24); }
                        float sx = (x - floorCx) / (floorRx * 0.72f);
                        float sy = (y - (floorCy + floorRy * 0.08f)) / (floorRy * 0.72f);
                        float sd = sx * sx + sy * sy;
                        if (sd < 1f)
                        {
                            float sh = (1f - sd) * 0.55f;
                            pr = (int)(pr * (1f - sh)); pg = (int)(pg * (1f - sh)); pb = (int)(pb * (1f - sh));
                        }
                        int idx = (y * width + x) * 4;
                        pixels[idx] = (byte)Math.Min(255, pb);
                        pixels[idx + 1] = (byte)Math.Min(255, pg);
                        pixels[idx + 2] = (byte)Math.Min(255, pr);
                        pixels[idx + 3] = 255;
                    }
            }
            float[] light = Norm(-0.45f, -0.55f, 0.9f);
            float[] viewDir = Norm(-fwd[0], -fwd[1], -fwd[2]);
            var opaque = new List<Tri>(); var transp = new List<Tri>();
            foreach (var t in draw)
            {
                if (t.Transparent) { if (!interior) transp.Add(t); } // adentro, sin vidrios que tapen
                else opaque.Add(t);
            }
            transp.Sort((p, q) =>
            {
                float dp = Depth(p, camX, camY, camZ), dq = Depth(q, camX, camY, camZ);
                return dq.CompareTo(dp);
            });
            // bandas horizontales en paralelo: filas disjuntas, sin carreras en zbuf/pixels
            int bands = Math.Min(8, Math.Max(1, Environment.ProcessorCount));
            float ccx = camX, ccy = camY, ccz = camZ, foc = focal;
            Parallel.For(0, bands, band =>
            {
                int y0 = height * band / bands, y1 = height * (band + 1) / bands - 1;
                foreach (var t in opaque) Raster(t, pixels, zbuf, width, height, ccx, ccy, ccz, right, up, fwd, foc, light, viewDir, false, y0, y1, interior, panX, panY);
                foreach (var t in transp) Raster(t, pixels, zbuf, width, height, ccx, ccy, ccz, right, up, fwd, foc, light, viewDir, true, y0, y1, interior, panX, panY);
            });
            var data = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bmp.UnlockBits(data);
            LastInfo += " bbox=" + sizeX.ToString("0.00") + "x" + sizeY.ToString("0.00") + "x" + sizeZ.ToString("0.00")
                + " view=" + (interior ? "interior" : "exterior") + " yaw=" + yawDeg.ToString("0") + " pitch=" + pitchDeg.ToString("0")
                + " zoom=" + zoom.ToString("0.00") + " drawTris=" + draw.Count;
            return bmp;
        }
        // ¿El modelo trae habitáculo? Cuenta geometría opaca no-pintura dentro de la zona de cabina
        // (tablero, volante, asientos, consola). Sin eso, no se promete interior.
        public static int CountInteriorTris(List<Tri> tris)
        {
            if (tris == null || tris.Count == 0) return 0;
            float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
            foreach (var t in tris)
                foreach (var v in new[] { t.A, t.B, t.C })
                {
                    if (v.X < minX) minX = v.X; if (v.X > maxX) maxX = v.X;
                    if (v.Y < minY) minY = v.Y; if (v.Y > maxY) maxY = v.Y;
                    if (v.Z < minZ) minZ = v.Z; if (v.Z > maxZ) maxZ = v.Z;
                }
            float cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
            float sizeX = maxX - minX, sizeY = maxY - minY, sizeZ = maxZ - minZ;
            if (sizeX <= 0 || sizeY <= 0 || sizeZ <= 0) return 0;
            int count = 0;
            foreach (var t in tris)
            {
                if (t.Transparent) continue;
                // pintura de carrocería (tinte fijo del loader GTA V) no cuenta como interior
                if (Math.Abs(t.TintR - 0.62f) < 0.01f && Math.Abs(t.TintG - 0.66f) < 0.01f) continue;
                float mx = (t.A.X + t.B.X + t.C.X) / 3, my = (t.A.Y + t.B.Y + t.C.Y) / 3, mz = (t.A.Z + t.B.Z + t.C.Z) / 3;
                if (Math.Abs(mx - cx) > sizeX * 0.36f) continue;
                if (my < cy - sizeY * 0.08f || my > cy + sizeY * 0.36f) continue;
                if (mz < minZ + sizeZ * 0.28f || mz > minZ + sizeZ * 0.84f) continue;
                count++;
            }
            return count;
        }
        public static bool HasInterior(List<Tri> tris) { return CountInteriorTris(tris) >= 250; }
        static float Depth(Tri t, float cx, float cy, float cz)
        {
            float x = (t.A.X + t.B.X + t.C.X) / 3 - cx, y = (t.A.Y + t.B.Y + t.C.Y) / 3 - cy, z = (t.A.Z + t.B.Z + t.C.Z) / 3 - cz;
            return x * x + y * y + z * z;
        }
        static float[] Norm(float x, float y, float z)
        {
            float l = (float)Math.Sqrt(x * x + y * y + z * z);
            if (l == 0) return new float[] { 0, 0, 1 };
            return new float[] { x / l, y / l, z / l };
        }
        static float[] Norm(float[] v) { return Norm(v[0], v[1], v[2]); }
        static float[] Cross(float[] a, float[] b)
        {
            return new float[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        }
        struct SV { public float X, Y, Z, W, U, V, Nx, Ny, Nz, R, G, B, A; }
        static SV Project(Vert v, float camX, float camY, float camZ, float[] right, float[] up, float[] fwd, float focal, int width, int height, float panX = 0, float panY = 0)
        {
            float dx = v.X - camX, dy = v.Y - camY, dz = v.Z - camZ;
            float cz = dx * fwd[0] + dy * fwd[1] + dz * fwd[2];
            float cx = dx * right[0] + dy * right[1] + dz * right[2];
            float cy = dx * up[0] + dy * up[1] + dz * up[2];
            float inv = cz > 0.01f ? 1f / cz : 0;
            return new SV
            {
                X = width * 0.5f + panX + cx * focal * inv,
                Y = height * 0.52f + panY - cy * focal * inv,
                Z = cz, W = inv,
                U = v.U * inv, V = v.V * inv,
                Nx = v.Nx * inv, Ny = v.Ny * inv, Nz = v.Nz * inv,
                R = v.R * inv, G = v.G * inv, B = v.B * inv, A = v.A * inv
            };
        }
        static void Raster(Tri t, byte[] pixels, float[] zbuf, int width, int height,
            float camX, float camY, float camZ, float[] right, float[] up, float[] fwd, float focal,
            float[] light, float[] viewDir, bool blend, int bandY0, int bandY1, bool interior = false, float panX = 0, float panY = 0)
        {
            if (!interior && !t.DoubleSided)
            {
                float ux = t.B.X - t.A.X, uy = t.B.Y - t.A.Y, uz = t.B.Z - t.A.Z;
                float vx = t.C.X - t.A.X, vy = t.C.Y - t.A.Y, vz = t.C.Z - t.A.Z;
                float fnx = uy * vz - uz * vy, fny = uz * vx - ux * vz, fnz = ux * vy - uy * vx;
                float mx = (t.A.X + t.B.X + t.C.X) / 3 - camX, my = (t.A.Y + t.B.Y + t.C.Y) / 3 - camY, mz = (t.A.Z + t.B.Z + t.C.Z) / 3 - camZ;
                if (fnx * mx + fny * my + fnz * mz > 0) return; // cara trasera: fuera (vidrios sin facetas)
            }
            var a = Project(t.A, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY);
            var b = Project(t.B, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY);
            var c = Project(t.C, camX, camY, camZ, right, up, fwd, focal, width, height, panX, panY);
            if (a.Z <= 0.05f || b.Z <= 0.05f || c.Z <= 0.05f) return;
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (Math.Abs(area) < 0.001f) return;
            int minX = Math.Max(0, (int)Math.Floor(Math.Min(a.X, Math.Min(b.X, c.X))));
            int maxX = Math.Min(width - 1, (int)Math.Ceiling(Math.Max(a.X, Math.Max(b.X, c.X))));
            int minY = Math.Max(bandY0, (int)Math.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y))));
            int maxY = Math.Min(bandY1, (int)Math.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y))));
            float invArea = 1f / area;
            for (int y = minY; y <= maxY; y++)
            {
                float py = y + 0.5f;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float w0 = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) * invArea;
                    float w1 = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) * invArea;
                    float w2 = 1 - w0 - w1;
                    if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                    float invW = w0 * a.W + w1 * b.W + w2 * c.W;
                    if (invW <= 0) continue;
                    float z = 1f / invW;
                    int pi = y * width + x;
                    if (z >= zbuf[pi]) continue;
                    float u = (w0 * a.U + w1 * b.U + w2 * c.U) / invW;
                    float v = (w0 * a.V + w1 * b.V + w2 * c.V) / invW;
                    float nx = (w0 * a.Nx + w1 * b.Nx + w2 * c.Nx) / invW;
                    float ny = (w0 * a.Ny + w1 * b.Ny + w2 * c.Ny) / invW;
                    float nz = (w0 * a.Nz + w1 * b.Nz + w2 * c.Nz) / invW;
                    float nl = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    if (nl > 0) { nx /= nl; ny /= nl; nz /= nl; }
                    float vr = (w0 * a.R + w1 * b.R + w2 * c.R) / invW / 255f;
                    float vg = (w0 * a.G + w1 * b.G + w2 * c.G) / invW / 255f;
                    float vb = (w0 * a.B + w1 * b.B + w2 * c.B) / invW / 255f;
                    float va = (w0 * a.A + w1 * b.A + w2 * c.A) / invW / 255f;
                    float tr = 1, tg = 1, tb = 1, ta = 1;
                    if (t.Tex != null)
                    {
                        // muestreo bilineal con wrap: sin ruido de vecino más cercano
                        float fx = Frac(u) * t.Tex.W - 0.5f, fy = Frac(v) * t.Tex.H - 0.5f;
                        int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
                        float ax = fx - x0, ay = fy - y0;
                        int xa = ((x0 % t.Tex.W) + t.Tex.W) % t.Tex.W, xb = (xa + 1) % t.Tex.W;
                        int ya = ((y0 % t.Tex.H) + t.Tex.H) % t.Tex.H, yb = (ya + 1) % t.Tex.H;
                        int i00 = (ya * t.Tex.W + xa) * 4, i10 = (ya * t.Tex.W + xb) * 4;
                        int i01 = (yb * t.Tex.W + xa) * 4, i11 = (yb * t.Tex.W + xb) * 4;
                        for (int ch = 0; ch < 4; ch++)
                        {
                            float top = t.Tex.Rgba[i00 + ch] * (1 - ax) + t.Tex.Rgba[i10 + ch] * ax;
                            float bot = t.Tex.Rgba[i01 + ch] * (1 - ax) + t.Tex.Rgba[i11 + ch] * ax;
                            float val = (top * (1 - ay) + bot * ay) / 255f;
                            if (ch == 0) tr = val; else if (ch == 1) tg = val; else if (ch == 2) tb = val; else ta = val;
                        }
                    }
                    float alpha = t.Opacity;
                    if (t.AlphaTest && ta < 0.35f) continue;
                    if (blend) alpha = Math.Min(0.88f, Math.Max(0.12f, t.Opacity * (0.7f + 0.3f * ta)));
                    float diff = Math.Max(0, nx * light[0] + ny * light[1] + nz * light[2]);
                    float hemi = 0.5f + 0.5f * nz;
                    float shade = 0.34f + 0.66f * diff + 0.07f * hemi;
                    // especular simple
                    float hx = light[0] + viewDir[0], hy = light[1] + viewDir[1], hz = light[2] + viewDir[2];
                    float hl = (float)Math.Sqrt(hx * hx + hy * hy + hz * hz);
                    float ndh = Math.Max(0, (nx * hx + ny * hy + nz * hz) / hl);
                    float spec = (float)Math.Pow(ndh, 42) * t.Spec * 0.42f;
                    float r = tr * vr * t.TintR * shade + spec;
                    float g = tg * vg * t.TintG * shade + spec;
                    float bl = tb * vb * t.TintB * shade + spec;
                    // grado de color: contraste + saturación para que no se vea lavado
                    float lum = 0.299f * r + 0.587f * g + 0.114f * bl;
                    r = Clamp01((float)Math.Pow(Math.Max(0, lum + (r - lum) * 1.22f), 1.10) * 1.04f);
                    g = Clamp01((float)Math.Pow(Math.Max(0, lum + (g - lum) * 1.22f), 1.10) * 1.04f);
                    bl = Clamp01((float)Math.Pow(Math.Max(0, lum + (bl - lum) * 1.22f), 1.10) * 1.04f);
                    int idx = pi * 4;
                    if (blend)
                    {
                        pixels[idx] = (byte)(bl * 255 * alpha + pixels[idx] * (1 - alpha));
                        pixels[idx + 1] = (byte)(g * 255 * alpha + pixels[idx + 1] * (1 - alpha));
                        pixels[idx + 2] = (byte)(r * 255 * alpha + pixels[idx + 2] * (1 - alpha));
                    }
                    else
                    {
                        zbuf[pi] = z;
                        pixels[idx] = (byte)(bl * 255);
                        pixels[idx + 1] = (byte)(g * 255);
                        pixels[idx + 2] = (byte)(r * 255);
                        pixels[idx + 3] = 255;
                    }
                }
            }
        }
        static float Frac(float v) { float f = v - (float)Math.Floor(v); return f; }
        static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    }
}
