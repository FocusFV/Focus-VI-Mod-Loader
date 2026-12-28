using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ClancyModConverter
{
    // Lectores autónomos GTA San Andreas (.dff/.txd RenderWare) y GTA IV (.wft/.wtd RAGE).
    // Sin Blender ni dependencias externas: parseo binario propio.
    internal static class Legacy3D
    {
        public static string LastInfo = "";

        // ================= GTA SA: DFF =================
        class RwSection { public uint Type; public int Start; public int Size; public int End { get { return Start + Size; } } }
        class DffMaterial { public byte R = 255, G = 255, B = 255, A = 255; public string TexName; }
        class DffGeometry
        {
            public Vert[] Verts;
            public int[][] Tris; // a,b,c,material
            public List<DffMaterial> Materials = new List<DffMaterial>();
        }
        class DffFrame
        {
            public float[] Rot = new float[9]; public float X, Y, Z; public int Parent = -1; public string Name = "";
            public float[] World; // 3x4 row-major: [r00 r01 r02 tx, r10...]
        }

        static uint U32(byte[] d, int o) { return BitConverter.ToUInt32(d, o); }
        static int I32(byte[] d, int o) { return BitConverter.ToInt32(d, o); }
        static ushort U16(byte[] d, int o) { return BitConverter.ToUInt16(d, o); }
        static float F32(byte[] d, int o) { return BitConverter.ToSingle(d, o); }

        static List<RwSection> Children(byte[] d, int start, int end)
        {
            var list = new List<RwSection>();
            int pos = start;
            while (pos + 12 <= end && pos + 12 <= d.Length)
            {
                uint type = U32(d, pos);
                int size = I32(d, pos + 4);
                if (size < 0 || pos + 12 + size > d.Length + 12) break;
                list.Add(new RwSection { Type = type, Start = pos + 12, Size = Math.Min(size, Math.Max(0, end - (pos + 12))) });
                pos += 12 + size;
            }
            return list;
        }

        public static List<Tri> LoadDff(string path, List<string> texturePaths)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            byte[] d = File.ReadAllBytes(path);
            var textures = new Dictionary<string, TexImg>(StringComparer.OrdinalIgnoreCase);
            if (texturePaths != null)
                foreach (var tp in texturePaths)
                {
                    try { foreach (var kv in LoadTxd(tp)) if (!textures.ContainsKey(kv.Key)) textures[kv.Key] = kv.Value; }
                    catch { }
                }
            var frames = new List<DffFrame>();
            var geometries = new List<DffGeometry>();
            var atomics = new List<int[]>(); // frame, geometry
            // recorrer todo el árbol buscando FrameList / Geometry / Atomic
            WalkDff(d, 0, d.Length, frames, geometries, atomics, 0);
            // matrices mundo de frames
            foreach (var f in frames) f.World = FrameWorld(f, frames, 0);
            var tris = new List<Tri>();
            var usedGeom = new HashSet<int>();
            foreach (var at in atomics)
            {
                int fi = at[0], gi = at[1];
                if (gi < 0 || gi >= geometries.Count) continue;
                usedGeom.Add(gi);
                string fname = (fi >= 0 && fi < frames.Count) ? frames[fi].Name.ToLower() : "";
                if (fname.Contains("_dam") || fname.Contains("_vlo") || fname.Contains("collision")) continue;
                float[] m = (fi >= 0 && fi < frames.Count) ? frames[fi].World : null;
                AddDffGeometry(geometries[gi], m, textures, tris);
            }
            // SA instancia la rueda en los 4 dummies wheel_*_dummy desde una sola geometría "wheel"
            int wheelGeom = -1;
            foreach (var at in atomics)
                if (at[0] >= 0 && at[0] < frames.Count && frames[at[0]].Name.Equals("wheel", StringComparison.OrdinalIgnoreCase))
                    wheelGeom = at[1];
            if (wheelGeom >= 0 && wheelGeom < geometries.Count)
            {
                for (int fi = 0; fi < frames.Count; fi++)
                {
                    string fn = frames[fi].Name.ToLower();
                    if (fn.StartsWith("wheel_") && fn.EndsWith("_dummy"))
                        AddDffGeometry(geometries[wheelGeom], frames[fi].World, textures, tris, fn.Contains("_l"));
                }
            }
            if (tris.Count == 0)
                for (int gi = 0; gi < geometries.Count; gi++)
                    if (!usedGeom.Contains(gi)) AddDffGeometry(geometries[gi], null, textures, tris);
            LastInfo = "dff tris=" + tris.Count + " geoms=" + geometries.Count + " frames=" + frames.Count
                + " atomics=" + atomics.Count + " tex=" + textures.Count + " " + Preview3D.TexStats(tris) + " parseMs=" + sw.ElapsedMilliseconds;
            return tris;
        }

        static void WalkDff(byte[] d, int start, int end, List<DffFrame> frames, List<DffGeometry> geometries, List<int[]> atomics, int depth)
        {
            if (depth > 12) return;
            foreach (var sec in Children(d, start, end))
            {
                switch (sec.Type)
                {
                    case 0x0E: // FrameList
                        ParseFrameList(d, sec, frames);
                        break;
                    case 0x0F: // Geometry
                        var g = ParseGeometry(d, sec);
                        if (g != null) geometries.Add(g);
                        break;
                    case 0x14: // Atomic
                        foreach (var ch in Children(d, sec.Start, sec.End))
                            if (ch.Type == 0x01 && ch.Size >= 8)
                                atomics.Add(new[] { I32(d, ch.Start), I32(d, ch.Start + 4) });
                        break;
                    case 0x10: // Clump
                    case 0x1A: // GeometryList
                    case 0x03: // Extension (puede contener atomics en algunos mods)
                        WalkDff(d, sec.Start, sec.End, frames, geometries, atomics, depth + 1);
                        break;
                }
            }
        }

        static void ParseFrameList(byte[] d, RwSection sec, List<DffFrame> frames)
        {
            int baseIndex = frames.Count;
            int extIndex = 0;
            foreach (var ch in Children(d, sec.Start, sec.End))
            {
                if (ch.Type == 0x01)
                {
                    int n = I32(d, ch.Start);
                    int pos = ch.Start + 4;
                    for (int i = 0; i < n && pos + 56 <= ch.End; i++, pos += 56)
                    {
                        var f = new DffFrame();
                        for (int k = 0; k < 9; k++) f.Rot[k] = F32(d, pos + k * 4);
                        f.X = F32(d, pos + 36); f.Y = F32(d, pos + 40); f.Z = F32(d, pos + 44);
                        int parent = I32(d, pos + 48);
                        f.Parent = parent >= 0 ? baseIndex + parent : -1;
                        frames.Add(f);
                    }
                }
                else if (ch.Type == 0x03)
                {
                    // una extensión por frame, en orden: nombre de nodo (0x0253F2FE) si está
                    int idx = baseIndex + extIndex;
                    foreach (var sub in Children(d, ch.Start, ch.End))
                        if (sub.Type == 0x0253F2FE && idx < frames.Count)
                            frames[idx].Name = Encoding.ASCII.GetString(d, sub.Start, Math.Min(sub.Size, 64)).TrimEnd('\0', ' ', '\r', '\n');
                    extIndex++;
                }
            }
        }

        static float[] FrameWorld(DffFrame f, List<DffFrame> frames, int depth)
        {
            // RenderWare: rotación column-major en archivo (right, up, at)
            float[] local = new float[12];
            local[0] = f.Rot[0]; local[1] = f.Rot[3]; local[2] = f.Rot[6]; local[3] = f.X;
            local[4] = f.Rot[1]; local[5] = f.Rot[4]; local[6] = f.Rot[7]; local[7] = f.Y;
            local[8] = f.Rot[2]; local[9] = f.Rot[5]; local[10] = f.Rot[8]; local[11] = f.Z;
            if (f.Parent < 0 || f.Parent >= frames.Count || depth > 16) return local;
            float[] parent = FrameWorld(frames[f.Parent], frames, depth + 1);
            return Multiply34(parent, local);
        }
        static float[] Multiply34(float[] a, float[] b)
        {
            var m = new float[12];
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                    m[r * 4 + c] = a[r * 4] * b[c] + a[r * 4 + 1] * b[4 + c] + a[r * 4 + 2] * b[8 + c];
                m[r * 4 + 3] = a[r * 4] * b[3] + a[r * 4 + 1] * b[7] + a[r * 4 + 2] * b[11] + a[r * 4 + 3];
            }
            return m;
        }

        static DffGeometry ParseGeometry(byte[] d, RwSection sec)
        {
            var g = new DffGeometry();
            foreach (var ch in Children(d, sec.Start, sec.End))
            {
                if (ch.Type == 0x01)
                {
                    int pos = ch.Start;
                    uint flags = U32(d, pos); pos += 4;
                    int numTris = I32(d, pos); pos += 4;
                    int numVerts = I32(d, pos); pos += 4;
                    int numMorph = I32(d, pos); pos += 4;
                    if (numVerts <= 0 || numVerts > 2000000 || numTris < 0 || numTris > 2000000) return null;
                    bool native = (flags & 0x01000000) != 0;
                    if (native) return null; // datos nativos de consola: no soportado, honesto
                    var verts = new Vert[numVerts];
                    for (int i = 0; i < numVerts; i++) verts[i] = new Vert { R = 255, G = 255, B = 255, A = 255, Nz = 1 };
                    if ((flags & 0x08) != 0) // prelit: colores de vértice
                    {
                        for (int i = 0; i < numVerts && pos + 4 <= ch.End; i++, pos += 4)
                        { verts[i].R = d[pos]; verts[i].G = d[pos + 1]; verts[i].B = d[pos + 2]; verts[i].A = d[pos + 3]; }
                    }
                    int uvSets = 0;
                    if ((flags & 0x80) != 0) uvSets = (int)((flags >> 16) & 0xFF);
                    else if ((flags & 0x04) != 0) uvSets = 1;
                    for (int set = 0; set < uvSets; set++)
                        for (int i = 0; i < numVerts && pos + 8 <= ch.End; i++, pos += 8)
                            if (set == 0) { verts[i].U = F32(d, pos); verts[i].V = F32(d, pos + 4); }
                    var tris = new List<int[]>();
                    for (int i = 0; i < numTris && pos + 8 <= ch.End; i++, pos += 8)
                    {
                        int v2 = U16(d, pos), v1 = U16(d, pos + 2), mat = U16(d, pos + 4), v3 = U16(d, pos + 6);
                        tris.Add(new[] { v1, v2, v3, mat });
                    }
                    for (int mt = 0; mt < numMorph && pos + 24 <= ch.End; mt++)
                    {
                        pos += 16; // bounding sphere
                        int hasVerts = I32(d, pos); pos += 4;
                        int hasNormals = I32(d, pos); pos += 4;
                        if (hasVerts != 0)
                        {
                            for (int i = 0; i < numVerts && pos + 12 <= ch.End; i++, pos += 12)
                                if (mt == 0) { verts[i].X = F32(d, pos); verts[i].Y = F32(d, pos + 4); verts[i].Z = F32(d, pos + 8); }
                        }
                        if (hasNormals != 0)
                        {
                            for (int i = 0; i < numVerts && pos + 12 <= ch.End; i++, pos += 12)
                                if (mt == 0) { verts[i].Nx = F32(d, pos); verts[i].Ny = F32(d, pos + 4); verts[i].Nz = F32(d, pos + 8); }
                        }
                    }
                    g.Verts = verts;
                    g.Tris = tris.ToArray();
                }
                else if (ch.Type == 0x08) // MaterialList
                {
                    foreach (var matSec in Children(d, ch.Start, ch.End))
                    {
                        if (matSec.Type != 0x07) continue;
                        var mat = new DffMaterial();
                        foreach (var mch in Children(d, matSec.Start, matSec.End))
                        {
                            if (mch.Type == 0x01 && mch.Size >= 12)
                            {
                                // flags u32, color RGBA, unused u32, textured u32, surface props
                                mat.R = d[mch.Start + 4]; mat.G = d[mch.Start + 5]; mat.B = d[mch.Start + 6]; mat.A = d[mch.Start + 7];
                            }
                            else if (mch.Type == 0x06) // Texture
                            {
                                bool first = true;
                                foreach (var tch in Children(d, mch.Start, mch.End))
                                    if (tch.Type == 0x02 && first)
                                    {
                                        mat.TexName = Encoding.ASCII.GetString(d, tch.Start, Math.Min(tch.Size, 64)).Split('\0')[0].Trim();
                                        first = false;
                                    }
                            }
                        }
                        g.Materials.Add(mat);
                    }
                }
            }
            return g.Verts != null && g.Tris != null ? g : null;
        }

        static void AddDffGeometry(DffGeometry g, float[] m, Dictionary<string, TexImg> textures, List<Tri> tris, bool mirrorX = false)
        {
            foreach (var t in g.Tris)
            {
                if (t[0] >= g.Verts.Length || t[1] >= g.Verts.Length || t[2] >= g.Verts.Length) continue;
                DffMaterial mat = (t[3] >= 0 && t[3] < g.Materials.Count) ? g.Materials[t[3]] : null;
                TexImg tex = null;
                string texName = mat != null ? (mat.TexName ?? "") : "";
                if (texName.Length > 0) tex = Preview3D.FindTexture(textures, texName);
                if (tex == null && texName.Length > 0) tex = GenericSaTexture(texName);
                float tr = mat != null ? mat.R / 255f : 1, tg = mat != null ? mat.G / 255f : 1, tb = mat != null ? mat.B / 255f : 1;
                bool transp = mat != null && mat.A < 200;
                float opacity = mat != null ? mat.A / 255f : 1f;
                string tn = texName.ToLower();
                // marcadores de pintura SA: no son el color literal
                if (mat != null && mat.R == 60 && mat.G == 255 && mat.B == 0) { tr = 0.06f; tg = 0.42f; tb = 0.17f; }
                else if (mat != null && mat.R == 255 && mat.G == 0 && mat.B == 175) { tr = 0.72f; tg = 0.08f; tb = 0.24f; }
                else if (mat != null && mat.R == 0 && mat.G == 255 && mat.B == 200 && !tn.Contains("light")) { tr = 0.1f; tg = 0.34f; tb = 0.55f; }
                else if (mat != null && mat.R == 185 && mat.G == 255 && mat.B == 0 && !tn.Contains("light")) { tr = 0.85f; tg = 0.62f; tb = 0.1f; }
                if (tn.Contains("light"))
                {
                    // vehiclelights: el marcador indica función, no pintar verde/cian literal
                    if (mat != null && mat.R == 255 && mat.G == 175) { tr = 0.95f; tg = 0.55f; tb = 0.1f; }
                    else if (mat != null && mat.G == 255 && mat.B == 200) { tr = 0.9f; tg = 0.92f; tb = 0.92f; }
                    else { tr = tg = tb = 1f; }
                }
                if (tn == "siyah" || tn.Contains("glass") || tn.Contains("vidro")) { transp = true; opacity = Math.Min(opacity, 0.55f); }
                bool doubleSided = tn.Contains("interior") || tn.Contains("seat") || tn.Contains("dash");
                var va = g.Verts[t[0]]; var vb = g.Verts[mirrorX ? t[2] : t[1]]; var vc = g.Verts[mirrorX ? t[1] : t[2]];
                if (mirrorX) { va.X = -va.X; vb.X = -vb.X; vc.X = -vc.X; va.Nx = -va.Nx; vb.Nx = -vb.Nx; vc.Nx = -vc.Nx; }
                va = SoftPrelit(va); vb = SoftPrelit(vb); vc = SoftPrelit(vc);
                tris.Add(new Tri
                {
                    A = Transform(va, m),
                    B = Transform(vb, m),
                    C = Transform(vc, m),
                    Tex = tex, TintR = tr, TintG = tg, TintB = tb,
                    Transparent = transp, Spec = 0.35f, Opacity = opacity,
                    DoubleSided = doubleSided, MatName = texName
                });
            }
        }
        static Vert SoftPrelit(Vert v)
        {
            // prelit SA es luz/AO horneada: modular suave, no oscurecer la textura hasta perderla
            float avg = (v.R + v.G + v.B) / 765f;
            byte ao = (byte)(175 + 80 * avg);
            v.R = ao; v.G = ao; v.B = ao; v.A = 255;
            return v;
        }
        static readonly Dictionary<string, TexImg> genericSaCache = new Dictionary<string, TexImg>(StringComparer.OrdinalIgnoreCase);
        // Texturas genéricas del juego que el .txd del mod no trae (vehiclegeneric, vehiclelights, tyres, plate).
        // Se sintetiza una textura plausible para que el material se vea texturizado y no plano.
        static TexImg GenericSaTexture(string name)
        {
            string n = (name ?? "").ToLower();
            TexImg cached;
            if (genericSaCache.TryGetValue(n, out cached)) return cached;
            TexImg img = null;
            if (n.Contains("vehiclelights") || n.Contains("lights128"))
            {
                img = new TexImg { Name = name, W = 256, H = 256, Rgba = new byte[256 * 256 * 4] };
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        int i = (y * 256 + x) * 4;
                        bool left = x < 128, top = y < 128;
                        int lx = x % 128, ly = y % 128;
                        float d = (float)Math.Sqrt((lx - 64) * (lx - 64) + (ly - 64) * (ly - 64));
                        float ring = 0.75f + 0.25f * (float)Math.Sin(d * 0.55f);
                        byte r, g, b;
                        if (top && left) { r = (byte)(225 * ring); g = (byte)(232 * ring); b = (byte)(235 * ring); }
                        else if (top) { r = (byte)(190 * ring); g = (byte)(28 * ring); b = (byte)(24 * ring); }
                        else if (left) { r = (byte)(235 * ring); g = (byte)(140 * ring); b = (byte)(30 * ring); }
                        else { r = (byte)(210 * ring); g = (byte)(215 * ring); b = (byte)(218 * ring); }
                        if ((x % 16) == 0 || (y % 16) == 0) { r = (byte)(r * 0.72f); g = (byte)(g * 0.72f); b = (byte)(b * 0.72f); }
                        img.Rgba[i] = r; img.Rgba[i + 1] = g; img.Rgba[i + 2] = b; img.Rgba[i + 3] = 255;
                    }
            }
            else if (n.Contains("tyre") || n.Contains("tire") || n.Contains("wheel"))
            {
                img = new TexImg { Name = name, W = 256, H = 256, Rgba = new byte[256 * 256 * 4] };
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        int i = (y * 256 + x) * 4;
                        float d = (float)Math.Sqrt((x - 128) * (x - 128) + (y - 128) * (y - 128));
                        byte v;
                        if (d > 118) v = 22;
                        else if (d > 96) v = (byte)(34 + ((x + y) % 9 == 0 ? 18 : 0));
                        else if (d > 58) v = 28;
                        else v = (byte)(120 + 40 * Math.Sin(Math.Atan2(y - 128, x - 128) * 5));
                        img.Rgba[i] = v; img.Rgba[i + 1] = v; img.Rgba[i + 2] = (byte)Math.Min(255, v + 4); img.Rgba[i + 3] = 255;
                    }
            }
            else if (n.Contains("carpback") || n.Contains("plate") || n.Contains("patente"))
            {
                img = new TexImg { Name = name, W = 256, H = 128, Rgba = new byte[256 * 128 * 4] };
                for (int y = 0; y < 128; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        int i = (y * 256 + x) * 4;
                        bool bar = y > 42 && y < 88 && (x % 34) > 6 && (x % 34) < 24;
                        img.Rgba[i] = bar ? (byte)28 : (byte)238;
                        img.Rgba[i + 1] = bar ? (byte)34 : (byte)240;
                        img.Rgba[i + 2] = bar ? (byte)90 : (byte)242;
                        img.Rgba[i + 3] = 255;
                    }
            }
            else if (n.Contains("vehiclegeneric") || n.Contains("generic") || n.Contains("grunge") || n.Contains("detail"))
            {
                img = new TexImg { Name = name, W = 256, H = 256, Rgba = new byte[256 * 256 * 4] };
                var rnd = new Random(12345);
                var noise = new byte[256 * 256];
                for (int i = 0; i < noise.Length; i++) noise[i] = (byte)rnd.Next(196, 236);
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        int i = (y * 256 + x) * 4;
                        int v = noise[y * 256 + x];
                        if ((x % 64) == 0 || (y % 64) == 0) v = v * 3 / 4;
                        img.Rgba[i] = (byte)v; img.Rgba[i + 1] = (byte)v; img.Rgba[i + 2] = (byte)Math.Min(255, v + 6); img.Rgba[i + 3] = 255;
                    }
            }
            if (img != null) genericSaCache[n] = img;
            return img;
        }
        static Vert Transform(Vert v, float[] m)
        {
            if (m == null) return v;
            var r = v;
            r.X = m[0] * v.X + m[1] * v.Y + m[2] * v.Z + m[3];
            r.Y = m[4] * v.X + m[5] * v.Y + m[6] * v.Z + m[7];
            r.Z = m[8] * v.X + m[9] * v.Y + m[10] * v.Z + m[11];
            r.Nx = m[0] * v.Nx + m[1] * v.Ny + m[2] * v.Nz;
            r.Ny = m[4] * v.Nx + m[5] * v.Ny + m[6] * v.Nz;
            r.Nz = m[8] * v.Nx + m[9] * v.Ny + m[10] * v.Nz;
            return r;
        }

        // ================= GTA SA: TXD =================
        public static Dictionary<string, TexImg> LoadTxd(string path)
        {
            var result = new Dictionary<string, TexImg>(StringComparer.OrdinalIgnoreCase);
            byte[] d = File.ReadAllBytes(path);
            WalkTxd(d, 0, d.Length, result, 0);
            return result;
        }
        static void WalkTxd(byte[] d, int start, int end, Dictionary<string, TexImg> result, int depth)
        {
            if (depth > 8) return;
            foreach (var sec in Children(d, start, end))
            {
                if (sec.Type == 0x15) // Texture Native
                {
                    foreach (var ch in Children(d, sec.Start, sec.End))
                        if (ch.Type == 0x01) ParseTextureNative(d, ch, result);
                }
                else WalkTxd(d, sec.Start, sec.End, result, depth + 1);
            }
        }
        static void ParseTextureNative(byte[] d, RwSection sec, Dictionary<string, TexImg> result)
        {
            int pos = sec.Start;
            if (pos + 92 > sec.End) return;
            pos += 4; // platform
            pos += 4; // filter/addressing
            string name = Encoding.ASCII.GetString(d, pos, 32).Split('\0')[0].Trim(); pos += 32;
            pos += 32; // mask name
            uint rasterFormat = U32(d, pos); pos += 4;
            string fourcc = Encoding.ASCII.GetString(d, pos, 4); pos += 4; // DXT1/DXT3/DXT5 o formato numérico
            int w = U16(d, pos); pos += 2;
            int h = U16(d, pos); pos += 2;
            int depth = d[pos]; pos += 1;
            pos += 1; // numLevels
            pos += 1; // raster type
            pos += 1; // compresión/alpha
            if (w <= 0 || h <= 0 || w > 4096 || h > 4096 || name.Length == 0) return;
            // paleta si aplica
            if ((rasterFormat & 0x2000) != 0) pos += 256 * 4; // PAL8
            else if ((rasterFormat & 0x4000) != 0) pos += 16 * 4; // PAL4
            if (pos + 4 > sec.End) return;
            int dataSize = I32(d, pos); pos += 4;
            if (dataSize <= 0 || pos + dataSize > d.Length) return;
            var data = new byte[dataSize];
            Array.Copy(d, pos, data, 0, dataSize);
            TexImg img = null;
            if (fourcc == "DXT1" || fourcc == "DXT3" || fourcc == "DXT5")
                img = Preview3D.DecodeRaw(data, w, h, fourcc);
            // inferir formato por tamaño (robusto entre variantes de TXD)
            else if (dataSize >= w * h / 2 && dataSize < w * h) img = Preview3D.DecodeRaw(data, w, h, "DXT1");
            else if (dataSize >= w * h && dataSize < w * h * 2)
            {
                // DXT3/DXT5 o 16bpp: el flag de compresión de RenderWare es 0x0800 en SA
                img = Preview3D.DecodeRaw(data, w, h, (rasterFormat & 0x0800) != 0 || depth >= 24 ? "DXT5" : "DXT3");
                if (img == null) img = Preview3D.DecodeRaw(data, w, h, "DXT3");
            }
            else if (dataSize >= w * h * 4) img = Preview3D.DecodeRaw(data, w, h, "A8R8G8B8");
            else if (dataSize >= w * h * 3)
            {
                img = new TexImg { W = w, H = h, Rgba = new byte[w * h * 4] };
                for (int i = 0; i < w * h; i++)
                {
                    img.Rgba[i * 4] = data[i * 3 + 2]; img.Rgba[i * 4 + 1] = data[i * 3 + 1];
                    img.Rgba[i * 4 + 2] = data[i * 3]; img.Rgba[i * 4 + 3] = 255;
                }
            }
            if (img != null) { img.Name = name; result[name] = img; }
        }

        // ================= GTA IV: WFT/WTD (RAGE RSC5) =================
        // Recurso RAGE de GTA IV: header RSC5 + zlib, punteros 0x50000000 (system) / 0x60000000 (graphics).
        // Se extrae la geometría escaneando estructuras de drawable/model/geometry conocidas de 32 bits.
        public static List<Tri> LoadWft(string path, List<string> texturePaths)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            byte[] raw = File.ReadAllBytes(path);
            byte[] sys, gfx;
            if (!DecompressRsc(raw, out sys, out gfx))
                throw new Exception("No se pudo descomprimir el recurso GTA IV (.wft) " + LastInfo);
            var textures = new Dictionary<string, TexImg>(StringComparer.OrdinalIgnoreCase);
            if (texturePaths != null)
                foreach (var tp in texturePaths)
                {
                    try { foreach (var kv in LoadWtd(tp)) if (!textures.ContainsKey(kv.Key)) textures[kv.Key] = kv.Value; }
                    catch { }
                }
            // shaders del drawable principal: objetos con nombre base (+60) y .sps (+64), en orden de archivo
            var shaderNames = new List<string>();
            for (int o = 0; o + 72 <= sys.Length; o += 4)
            {
                string baseName = ReadCString(sys, SysOff(I32(sys, o + 60)), 64);
                string sps = ReadCString(sys, SysOff(I32(sys, o + 64)), 64);
                if (baseName == null || sps == null) continue;
                if (!sps.EndsWith(".sps", StringComparison.OrdinalIgnoreCase)) continue;
                if (sps.Equals("gta_default.sps", StringComparison.OrdinalIgnoreCase)) continue;
                shaderNames.Add(sps);
            }
            // geometría -> shader: arrays de punteros a objetos geometría (0x50) + mapping u16 cercano
            var geomShader = new Dictionary<int, string>();
            for (int arr = 0; arr + 16 <= sys.Length; arr += 4)
            {
                int count = 0;
                while (arr + (count + 1) * 4 <= sys.Length && IsGeometryObject(sys, SysOff(I32(sys, arr + count * 4)))) count++;
                if (count < 4) continue;
                int arrEnd = arr + count * 4;
                for (int mapOff = arrEnd; mapOff <= arrEnd + 0x80 && mapOff + count * 2 <= sys.Length; mapOff += 4)
                {
                    bool ok = true; int distinct = 0; var seenIdx = new HashSet<int>();
                    for (int i = 0; i < count; i++)
                    {
                        int idx = U16(sys, mapOff + i * 2);
                        if (idx >= Math.Max(64, shaderNames.Count + 8)) { ok = false; break; }
                        if (seenIdx.Add(idx)) distinct++;
                    }
                    if (!ok || distinct < 3) continue;
                    for (int i = 0; i < count; i++)
                    {
                        int go = SysOff(I32(sys, arr + i * 4));
                        int idx = U16(sys, mapOff + i * 2);
                        if (!geomShader.ContainsKey(go) && idx < shaderNames.Count)
                            geomShader[go] = shaderNames[idx];
                    }
                    break;
                }
                arr = arrEnd - 4;
            }
            var tris = new List<Tri>();
            var seenGeom = new HashSet<string>();
            int mapped = 0;
            if (geomShader.Count > 0)
            {
                foreach (var kv in geomShader)
                {
                    int go = kv.Key;
                    int vbOff = SysOff(I32(sys, go + 12));
                    int ibOff = SysOff(I32(sys, go + 28));
                    if (vbOff < 0 || vbOff + 20 > sys.Length || ibOff < 0 || ibOff + 12 > sys.Length) continue;
                    int vertCount = I32(sys, vbOff + 4);
                    int dataPtr = I32(sys, vbOff + 8);
                    int stride = I32(sys, vbOff + 12);
                    int indexCount = I32(sys, ibOff + 4);
                    int indexPtr = I32(sys, ibOff + 8);
                    string key = dataPtr + "|" + indexPtr + "|" + vertCount + "|" + indexCount;
                    if (seenGeom.Contains(key)) continue;
                    var geomTris = ParseRageBuffers(sys, gfx, vertCount, stride, GfxOff(dataPtr), indexCount, GfxOff(indexPtr), kv.Value, textures);
                    if (geomTris != null && geomTris.Count >= 4)
                    {
                        seenGeom.Add(key);
                        mapped++;
                        tris.AddRange(geomTris);
                    }
                }
            }
            {
                // Union: el mapeo heuristico deja fuera geometrias reales
                // (vehglass, leather, toro_carbu en el 147); el escaneo las
                // suma con dedupe por buffer, sin duplicar las mapeadas.
                for (int off = 0; off + 0x50 <= sys.Length; off += 4)
                {
                    int vertCount = I32(sys, off + 4);
                    int dataPtr = I32(sys, off + 8);
                    int stride = I32(sys, off + 12);
                    int declPtr = I32(sys, off + 16);
                    if (vertCount < 8 || vertCount > 100000) continue;
                    if (stride < 16 || stride > 96 || stride % 4 != 0) continue;
                    if (dataPtr < 0x60000000 || dataPtr >= 0x60000000 + gfx.Length) continue;
                    if (!IsSysPtr(declPtr, sys)) continue;
                    int ibOff = off + 0x40;
                    int indexCount = I32(sys, ibOff + 4);
                    int indexPtr = I32(sys, ibOff + 8);
                    if (indexCount < 12 || indexCount > 300000 || indexCount % 3 != 0) continue;
                    if (indexPtr < 0x60000000 || indexPtr >= 0x60000000 + gfx.Length) continue;
                    string key = dataPtr + "|" + indexPtr + "|" + vertCount + "|" + indexCount;
                    if (seenGeom.Contains(key)) continue;
                    var geomTris = ParseRageBuffers(sys, gfx, vertCount, stride, GfxOff(dataPtr), indexCount, GfxOff(indexPtr), null, textures);
                    if (geomTris != null && geomTris.Count >= 4)
                    {
                        seenGeom.Add(key);
                        tris.AddRange(geomTris);
                    }
                }
                ComputeFaceNormals(tris);
            }
            LastInfo = "wft tris=" + tris.Count + " geoms=" + seenGeom.Count + " mapped=" + mapped
                + " shaders=" + shaderNames.Count + " tex=" + textures.Count + " " + Preview3D.TexStats(tris)
                + " sys=" + sys.Length + " gfx=" + gfx.Length + " parseMs=" + sw.ElapsedMilliseconds;
            return tris;
        }
        static bool IsGeometryObject(byte[] sys, int go)
        {
            if (go < 0 || go + 0x50 > sys.Length) return false;
            int vbOff = SysOff(I32(sys, go + 12));
            int ibOff = SysOff(I32(sys, go + 28));
            if (vbOff < 0 || vbOff + 20 > sys.Length || ibOff < 0 || ibOff + 12 > sys.Length) return false;
            int vertCount = I32(sys, vbOff + 4);
            int dataPtr = I32(sys, vbOff + 8);
            int stride = I32(sys, vbOff + 12);
            int indexCount = I32(sys, ibOff + 4);
            int indexPtr = I32(sys, ibOff + 8);
            return vertCount >= 3 && vertCount <= 100000 && stride >= 32 && stride <= 96 && stride % 4 == 0
                && dataPtr >= 0x60000000 && indexPtr >= 0x60000000
                && indexCount >= 3 && indexCount <= 300000 && indexCount % 3 == 0;
        }
        static void RageMaterial(string shaderSps, Dictionary<string, TexImg> textures, float geoCy,
            out TexImg tex, out float tr, out float tg, out float tb, out bool transp, out float opacity, out float spec, out string matName)
        {
            tex = null; tr = 0.62f; tg = 0.65f; tb = 0.69f; transp = false; opacity = 1f; spec = 0.35f; matName = shaderSps ?? "";
            if (string.IsNullOrEmpty(shaderSps)) return;
            string n = shaderSps.ToLower();
            if (n.StartsWith("gta_vehicle_")) n = n.Substring("gta_vehicle_".Length);
            if (n.EndsWith(".sps")) n = n.Substring(0, n.Length - 4);
            matName = n;
            if (n.Contains("vehglass") || n.Contains("glass"))
            {
                matName = "glass|" + n;
                transp = true; opacity = 0.38f; spec = 0.85f; tr = 0.32f; tg = 0.44f; tb = 0.54f;
                return;
            }
            if (n.StartsWith("paint"))
            {
                matName = "paint|" + n;
                tr = 0.62f; tg = 0.66f; tb = 0.72f; spec = 0.6f;
                return;
            }
            if (n.Contains("lightsemissive") || n.Contains("light"))
            {
                matName = "lamp|" + n;
                textures.TryGetValue("vehiclelights128", out tex);
                if (tex == null)
                {
                    if (geoCy < -0.4f) { tr = 0.72f; tg = 0.1f; tb = 0.08f; }
                    else { tr = 0.88f; tg = 0.9f; tb = 0.9f; }
                }
                else { tr = tg = tb = 1f; }
                spec = 0.35f;
                return;
            }
            // el nombre del shader custom suele ser el nombre de la textura en el .wtd
            tex = Preview3D.FindTexture(textures, n); if (tex != null) { tr = tg = tb = 1f; return; }
            float sr, sg, sb;
            if (Preview3D.SemanticTint(n, out sr, out sg, out sb)) { tr = sr; tg = sg; tb = sb; return; }
            if (n.Contains("interior")) { tr = 0.2f; tg = 0.2f; tb = 0.21f; return; }
            if (n.Contains("tire") || n.Contains("tyre")) { matName = "tire|" + n; tr = tg = tb = 0.1f; spec = 0.06f; return; }
        }

        static List<Tri> ParseRageBuffers(byte[] sys, byte[] gfx, int vertCount, int stride, int dataOff, int indexCount, int indexOff,
            string shaderSps, Dictionary<string, TexImg> textures)
        {
            try
            {
                if (vertCount < 3 || vertCount > 100000 || stride < 32 || stride > 96) return null;
                if (dataOff < 0 || dataOff + (long)vertCount * stride > gfx.Length) return null;
                if (indexOff < 0 || indexOff + (long)indexCount * 2 > gfx.Length) return null;
                var verts = new Vert[vertCount];
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                float sumY = 0;
                for (int i = 0; i < vertCount; i++)
                {
                    int o = dataOff + i * stride;
                    var v = new Vert { R = 255, G = 255, B = 255, A = 255 };
                    v.X = F32(gfx, o); v.Y = F32(gfx, o + 4); v.Z = F32(gfx, o + 8);
                    if (float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z)) return null;
                    if (Math.Abs(v.X) > 30 || Math.Abs(v.Y) > 30 || Math.Abs(v.Z) > 30) return null;
                    // layout RAGE IV real: pos12 + blend8 + normal12 @20
                    // + color4 @32 + uv0 @36. (Antes se leia @16/@32: la
                    // normal salia perpendicular y la UV de bytes de color.)
                    if (stride >= 36)
                    {
                        v.Nx = F32(gfx, o + 20); v.Ny = F32(gfx, o + 24); v.Nz = F32(gfx, o + 28);
                        float nl = (float)Math.Sqrt(v.Nx * v.Nx + v.Ny * v.Ny + v.Nz * v.Nz);
                        if (nl < 0.1f || nl > 10f) { v.Nx = 0; v.Ny = 0; v.Nz = 1; }
                        else { v.Nx /= nl; v.Ny /= nl; v.Nz /= nl; }
                        byte ao = (byte)(190 + 65 * gfx[o + 35] / 255);
                        v.R = ao; v.G = ao; v.B = ao;
                    }
                    if (stride >= 44)
                    {
                        float u = F32(gfx, o + 36), vv = F32(gfx, o + 40);
                        if (!float.IsNaN(u) && !float.IsNaN(vv) && Math.Abs(u) < 1000 && Math.Abs(vv) < 1000) { v.U = u; v.V = vv; }
                    }
                    verts[i] = v;
                    sumY += v.Y;
                    if (v.X < minX) minX = v.X; if (v.X > maxX) maxX = v.X;
                    if (v.Y < minY) minY = v.Y; if (v.Y > maxY) maxY = v.Y;
                    if (v.Z < minZ) minZ = v.Z; if (v.Z > maxZ) maxZ = v.Z;
                }
                float sx = maxX - minX, sy = maxY - minY, sz = maxZ - minZ;
                if (sx > 25 || sy > 25 || sz > 25) return null;
                if (sx < 0.01f && sy < 0.01f && sz < 0.01f) return null;
                TexImg tex; float tr, tg, tb, opacity, spec; bool transp; string matName;
                RageMaterial(shaderSps, textures, vertCount > 0 ? sumY / vertCount : 0,
                    out tex, out tr, out tg, out tb, out transp, out opacity, out spec, out matName);
                bool doubleSided = matName.Contains("interior") || matName.Contains("tapizado") || matName.Contains("leather");
                var tris = new List<Tri>();
                int bad = 0;
                for (int i = 0; i + 2 < indexCount; i += 3)
                {
                    int a = U16(gfx, indexOff + i * 2), b = U16(gfx, indexOff + (i + 1) * 2), c = U16(gfx, indexOff + (i + 2) * 2);
                    if (a >= vertCount || b >= vertCount || c >= vertCount) { bad++; continue; }
                    if (a == b || b == c || a == c) continue;
                    tris.Add(new Tri
                    {
                        A = verts[a], B = verts[b], C = verts[c], Tex = tex,
                        Spec = spec, TintR = tr, TintG = tg, TintB = tb,
                        Transparent = transp, Opacity = opacity, DoubleSided = doubleSided, MatName = matName
                    });
                }
                if (bad > indexCount / 6) return null;
                return tris.Count >= 4 ? tris : null;
            }
            catch { return null; }
        }
        static void ComputeFaceNormals(List<Tri> tris)
        {
            for (int i = 0; i < tris.Count; i++)
            {
                var t = tris[i];
                float ux = t.B.X - t.A.X, uy = t.B.Y - t.A.Y, uz = t.B.Z - t.A.Z;
                float vx = t.C.X - t.A.X, vy = t.C.Y - t.A.Y, vz = t.C.Z - t.A.Z;
                float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                float l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (l > 0) { nx /= l; ny /= l; nz /= l; }
                var a = t.A; var b = t.B; var c = t.C;
                a.Nx = b.Nx = c.Nx = nx; a.Ny = b.Ny = c.Ny = ny; a.Nz = b.Nz = c.Nz = nz;
                t.A = a; t.B = b; t.C = c;
            }
        }

        static bool IsSysPtr(int p, byte[] sys)
        {
            int o = p - 0x50000000;
            return o >= 0 && o < sys.Length;
        }
        static int SysOff(int p) { return p - 0x50000000; }
        static int GfxOff(int p) { return p - 0x60000000; }

        public static Dictionary<string, TexImg> LoadWtd(string path)
        {
            var result = new Dictionary<string, TexImg>(StringComparer.OrdinalIgnoreCase);
            byte[] raw = File.ReadAllBytes(path);
            byte[] sys, gfx;
            if (!DecompressRsc(raw, out sys, out gfx)) return result;
            // Objeto textura RAGE IV (0x50 bytes): data* graphics en -28 respecto del puntero al nombre,
            // nombre "pack:/nombre.dds", ancho/alto u16 en +8, fourcc DXT en +12.
            for (int off = 0; off + 32 <= sys.Length; off += 4)
            {
                int namePtr = I32(sys, off);
                if (!IsSysPtr(namePtr, sys)) continue;
                string full = ReadCString(sys, SysOff(namePtr), 96);
                if (full == null) continue;
                string name = full;
                int slash = name.LastIndexOf('/');
                if (slash >= 0) name = name.Substring(slash + 1);
                if (name.EndsWith(".dds", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4);
                if (name.Length < 2 || name.Length > 64 || result.ContainsKey(name)) continue;
                bool okName = true;
                foreach (char ch in name) if (!char.IsLetterOrDigit(ch) && ch != '_' && ch != '-' && ch != ' ') { okName = false; break; }
                if (!okName) continue;
                if (off < 28) continue;
                int dataPtr = I32(sys, off - 28);
                if (dataPtr < 0x60000000 || dataPtr >= 0x60000000 + gfx.Length) continue;
                int w = U16(sys, off + 8), h = U16(sys, off + 10);
                if (!IsPow2(w) || !IsPow2(h) || w < 4 || w > 4096 || h < 4 || h > 4096) continue;
                string fourcc = Encoding.ASCII.GetString(sys, off + 12, 4);
                string format = null;
                if (fourcc == "DXT1" || fourcc == "DXT3" || fourcc == "DXT5") format = fourcc;
                else if (fourcc == "ATI1") format = "ATI1";
                else if (fourcc == "ATI2") format = "ATI2";
                int dataOff = GfxOff(dataPtr);
                int avail = gfx.Length - dataOff;
                TexImg img = null;
                if (format != null)
                {
                    int need = format == "DXT1" || format == "ATI1" ? w * h / 2 : w * h;
                    if (avail >= need) img = Preview3D.DecodeRaw(Slice(gfx, dataOff, Math.Min(avail, need * 2)), w, h, format);
                }
                else if (avail >= w * h * 4) img = Preview3D.DecodeRaw(Slice(gfx, dataOff, w * h * 4), w, h, "A8R8G8B8");
                if (img != null) { img.Name = name; result[name] = img; }
            }
            return result;
        }
        static bool IsPow2(int v) { return v > 0 && (v & (v - 1)) == 0; }
        static byte[] Slice(byte[] d, int off, int len)
        {
            var r = new byte[len]; Array.Copy(d, off, r, 0, len); return r;
        }
        static string ReadCString(byte[] d, int off, int max)
        {
            if (off < 0 || off >= d.Length) return null;
            int end = off;
            while (end < d.Length && end - off < max && d[end] != 0) end++;
            if (end == off || end >= d.Length || d[end] != 0) return null;
            return Encoding.ASCII.GetString(d, off, end - off);
        }

        static bool DecompressRsc(byte[] raw, out byte[] sys, out byte[] gfx)
        {
            sys = null; gfx = null;
            try
            {
                if (raw.Length < 16) return false;
                uint magic = U32(raw, 0);
                if (magic != 0x05435352) return false; // "RSC\x05"
                uint flags = U32(raw, 8);
                int sysSize = (int)((flags & 0x7FF) << (int)(((flags >> 11) & 0xF) + 8));
                int gfxSize = (int)(((flags >> 15) & 0x7FF) << (int)(((flags >> 26) & 0xF) + 8));
                if (sysSize <= 0 || gfxSize < 0 || sysSize > 64 * 1024 * 1024 || gfxSize > 256 * 1024 * 1024) return false;
                // zlib stream tras el header de 12 bytes (algunos recursos traen padding)
                byte[] decompressed = null;
                for (int header = 12; header <= 16 && decompressed == null; header += 4)
                {
                    try
                    {
                        using (var outMs = new MemoryStream())
                        {
                            try
                            {
                                using (var zlib = new System.IO.Compression.DeflateStream(
                                    new MemoryStream(raw, header + 2, raw.Length - header - 2),
                                    System.IO.Compression.CompressionMode.Decompress))
                                {
                                    zlib.CopyTo(outMs);
                                }
                            }
                            catch { /* el adler32 final del zlib puede hacer fallar el cierre; los datos ya salieron */ }
                            LastInfo = "deflate header=" + header + " out=" + outMs.Length + " sysSize=" + sysSize;
                            if (outMs.Length >= sysSize) decompressed = outMs.ToArray();
                        }
                    }
                    catch { }
                }
                if (decompressed == null) { LastInfo = "rsc sysSize=" + sysSize + " gfxSize=" + gfxSize + " raw=" + raw.Length; return false; }
                sys = new byte[sysSize];
                Array.Copy(decompressed, 0, sys, 0, Math.Min(sysSize, decompressed.Length));
                int gfxAvail = Math.Max(0, decompressed.Length - sysSize);
                gfx = new byte[Math.Max(gfxSize, gfxAvail)];
                Array.Copy(decompressed, sysSize, gfx, 0, Math.Min(gfx.Length, gfxAvail));
                return true;
            }
            catch { return false; }
        }
    }
}
