using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Xml;

namespace ClancyModConverter
{
    internal static class Generic3D
    {
        public static string LastInfo = "";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static List<Tri> Load(string path)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            string ext = Path.GetExtension(path).ToLower();
            List<Tri> tris;
            if (ext == ".obj") tris = LoadObj(path);
            else if (ext == ".glb" || ext == ".gltf") tris = LoadGltf(path);
            else if (ext == ".dae") tris = LoadDae(path);
            else if (ext == ".fbx") tris = LoadFbx(path);
            else if (ext == ".kn5") tris = LoadKn5(path);
            else throw new Exception("Formato 3D no soportado para preview: " + ext);
            LastInfo = "tris=" + tris.Count + " " + Preview3D.TexStats(tris) + " parseMs=" + sw.ElapsedMilliseconds;
            return tris;
        }

        public static TexImg LoadImageFile(string path)
        {
            try
            {
                if (path.EndsWith(".dds", StringComparison.OrdinalIgnoreCase))
                {
                    if (!File.Exists(path))
                    {
                        string found = FindCompanion(path);
                        if (found == null) return null;
                        path = found;
                    }
                    byte[] dds = File.ReadAllBytes(path);
                    if (dds.Length > 128 && dds[0] == 'D' && dds[1] == 'D' && dds[2] == 'S')
                    {
                        int dh = BitConverter.ToInt32(dds, 12), dw = BitConverter.ToInt32(dds, 16);
                        string fourcc = System.Text.Encoding.ASCII.GetString(dds, 84, 4);
                        int header = 128;
                        string format = fourcc;
                        if (fourcc == "DX10" && dds.Length > 148)
                        {
                            header = 148;
                            int dxgi = BitConverter.ToInt32(dds, 128);
                            // DXGI: 71/72 BC1, 74/75 BC2, 77/78 BC3, 80/81 BC4, 83/84 BC5, 98/99 BC7 (sin decodificar), 28 RGBA
                            if (dxgi == 71 || dxgi == 72) format = "DXT1";
                            else if (dxgi == 74 || dxgi == 75) format = "DXT3";
                            else if (dxgi == 77 || dxgi == 78) format = "DXT5";
                            else if (dxgi == 80 || dxgi == 81) format = "ATI1";
                            else if (dxgi == 83 || dxgi == 84) format = "ATI2";
                            else if (dxgi == 28 || dxgi == 29) format = "A8B8G8R8";
                            else format = "BC7";
                        }
                        var data = new byte[Math.Max(0, dds.Length - header)];
                        Array.Copy(dds, header, data, 0, data.Length);
                        TexImg dimg = null;
                        if (format == "DXT1" || format == "DXT3" || format == "DXT5" || format == "ATI1" || format == "ATI2")
                            dimg = Preview3D.DecodeRaw(data, dw, dh, format);
                        else if (format == "A8B8G8R8" && data.Length >= dw * dh * 4)
                            dimg = Preview3D.DecodeRaw(data, dw, dh, "A8B8G8R8");
                        else if (format != "BC7" && data.Length >= dw * dh * 4)
                            dimg = Preview3D.DecodeRaw(data, dw, dh, "A8R8G8B8");
                        if (dimg != null) dimg.Name = Path.GetFileNameWithoutExtension(path);
                        return dimg;
                    }
                    return null;
                }
                if (!File.Exists(path))
                {
                    // BeamNG referencia texturas relativas a la raíz del mod: buscar por nombre cerca del .dae
                    string dir0 = Path.GetDirectoryName(path);
                    string fn = Path.GetFileName(path);
                    for (int up = 0; up < 4 && dir0 != null && Directory.Exists(dir0); up++)
                    {
                        try
                        {
                            var found = Directory.GetFiles(dir0, fn, SearchOption.AllDirectories);
                            if (found.Length > 0) return LoadImageFile(found[0]);
                        }
                        catch { }
                        dir0 = Path.GetDirectoryName(dir0);
                    }
                    return null;
                }
                using (var bmp = new Bitmap(path))
                {
                    int w = bmp.Width, h = bmp.Height;
                    // bajar a 1024 máx para velocidad
                    Bitmap src = bmp;
                    Bitmap scaled = null;
                    if (w > 1024 || h > 1024)
                    {
                        float sc = 1024f / Math.Max(w, h);
                        scaled = new Bitmap(bmp, (int)(w * sc), (int)(h * sc));
                        src = scaled; w = src.Width; h = src.Height;
                    }
                    var img = new TexImg { W = w, H = h, Rgba = new byte[w * h * 4], Name = Path.GetFileNameWithoutExtension(path) };
                    var data = src.LockBits(new Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    var raw = new byte[w * h * 4];
                    System.Runtime.InteropServices.Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                    src.UnlockBits(data);
                    for (int i = 0; i < w * h; i++)
                    {
                        img.Rgba[i * 4] = raw[i * 4 + 2];
                        img.Rgba[i * 4 + 1] = raw[i * 4 + 1];
                        img.Rgba[i * 4 + 2] = raw[i * 4];
                        img.Rgba[i * 4 + 3] = raw[i * 4 + 3];
                    }
                    if (scaled != null) scaled.Dispose();
                    return img;
                }
            }
            catch { return null; }
        }
        static string FindCompanion(string path)
        {
            string dir0 = Path.GetDirectoryName(path);
            string fn = Path.GetFileName(path);
            while (dir0 != null && !Directory.Exists(dir0)) dir0 = Path.GetDirectoryName(dir0);
            for (int up = 0; up < 5 && dir0 != null && Directory.Exists(dir0); up++)
            {
                try
                {
                    var found = Directory.GetFiles(dir0, fn, SearchOption.AllDirectories);
                    if (found.Length > 0) return found[0];
                    // misma textura con otra extensión (.dds/.png/.jpg)
                    string stem = Path.GetFileNameWithoutExtension(fn);
                    foreach (string ext in new[] { ".dds", ".png", ".jpg", ".jpeg" })
                    {
                        found = Directory.GetFiles(dir0, stem + ext, SearchOption.AllDirectories);
                        if (found.Length > 0) return found[0];
                    }
                }
                catch { }
                dir0 = Path.GetDirectoryName(dir0);
            }
            return null;
        }
        static TexImg LoadImageBytes(byte[] bytes, string name)
        {
            bool isDds = bytes != null && bytes.Length > 4 && bytes[0] == 'D' && bytes[1] == 'D' && bytes[2] == 'S' && bytes[3] == ' ';
            string tmp = Path.Combine(Path.GetTempPath(), "focusvi-tex-" + Guid.NewGuid().ToString("N") + (isDds ? ".dds" : ".img"));
            try { File.WriteAllBytes(tmp, bytes); var img = LoadImageFile(tmp); if (img != null) img.Name = name; return img; }
            catch { return null; }
            finally { try { File.Delete(tmp); } catch { } }
        }
        // Y-up (OBJ/glTF/FBX) -> coords tipo GTA (x derecha, y frente, z arriba)
        static Vert YUp(float x, float y, float z, float nx, float ny, float nz, float u, float v)
        {
            return new Vert { X = x, Y = -z, Z = y, Nx = nx, Ny = -nz, Nz = ny, U = u, V = v, R = 255, G = 255, B = 255, A = 255 };
        }
        static float F(string s) { float f; return float.TryParse(s, NumberStyles.Float, Inv, out f) ? f : 0; }


        // ---------- Assetto Corsa .kn5 (autónomo: texturas embebidas, materiales, nodos) ----------
        class Kn5Mat { public string Name="", Shader="", Diffuse=""; public bool AlphaTest, Blend; public float KsDiffuse=1f; }
        static List<Tri> LoadKn5(string path)
        {
            byte[] d = File.ReadAllBytes(path);
            if (d.Length < 14 || Encoding.ASCII.GetString(d, 0, 6) != "sc6969")
                throw new Exception("Este .kn5 no tiene la cabecera estándar de Assetto Corsa (puede estar encriptado por CSP). No se puede previsualizar sin desencriptarlo.");
            int pos = 6;
            Func<uint> U32 = () => { if (pos + 4 > d.Length) throw new Exception("KN5 truncado o encriptado."); uint v = BitConverter.ToUInt32(d, pos); pos += 4; return v; };
            Func<float> F32 = () => { if (pos + 4 > d.Length) throw new Exception("KN5 truncado o encriptado."); float v = BitConverter.ToSingle(d, pos); pos += 4; return v; };
            Func<string> Str = () => {
                int n = (int)U32();
                if (n < 0 || n > 4096 || pos + n > d.Length) throw new Exception("KN5 con nombres inválidos (puede estar encriptado por CSP).");
                string v = Encoding.UTF8.GetString(d, pos, n); pos += n; return v;
            };
            uint version = U32();
            if (version > 5) U32(); // key (integridad DLC)
            if (version > 20) throw new Exception("Versión .kn5 no soportada: " + version);
            // texturas embebidas
            var texBytes = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            uint texCount = U32();
            if (texCount > 2000) throw new Exception("KN5 inválido/encriptado: demasiadas texturas declaradas.");
            for (int i = 0; i < texCount; i++)
            {
                U32(); // state
                string name = Str();
                uint size = U32();
                if (size > d.Length - pos) throw new Exception("KN5 truncado o encriptado en texturas.");
                var data = new byte[size];
                Array.Copy(d, pos, data, 0, (int)size); pos += (int)size;
                texBytes[Path.GetFileName(name)] = data;
            }
            // skin override: skins/<skin>/<textura> pisa la embebida (primera skin alfabética)
            try
            {
                string carDir = Path.GetDirectoryName(path);
                string skinsDir = Path.Combine(carDir, "skins");
                if (Directory.Exists(skinsDir))
                {
                    var skinDirs = Directory.GetDirectories(skinsDir);
                    Array.Sort(skinDirs);
                    if (skinDirs.Length > 0)
                        foreach (var f in Directory.GetFiles(skinDirs[0]))
                        {
                            string fn = Path.GetFileName(f);
                            if (texBytes.ContainsKey(fn)) texBytes[fn] = File.ReadAllBytes(f);
                        }
                }
            }
            catch { }
            var texCache = new Dictionary<string, TexImg>(StringComparer.OrdinalIgnoreCase);
            Func<string, TexImg> GetTex = name =>
            {
                if (string.IsNullOrEmpty(name)) return null;
                string fn = Path.GetFileName(name);
                TexImg img;
                if (texCache.TryGetValue(fn, out img)) return img;
                byte[] data;
                img = texBytes.TryGetValue(fn, out data) ? LoadImageBytes(data, Path.GetFileNameWithoutExtension(fn)) : null;
                texCache[fn] = img;
                return img;
            };
            // materiales
            var mats = new List<Kn5Mat>();
            uint matCount = U32();
            if (matCount > 2000) throw new Exception("KN5 inválido/encriptado: demasiados materiales declarados.");
            for (int i = 0; i < matCount; i++)
            {
                var m = new Kn5Mat { Name = Str(), Shader = Str() };
                if (pos + 6 > d.Length) throw new Exception("KN5 truncado en materiales.");
                m.Blend = d[pos] != 0; m.AlphaTest = d[pos + 1] != 0; pos += 2;
                U32(); // depth mode
                uint propCount = U32();
                if (propCount > 200) throw new Exception("KN5 inválido en propiedades de material.");
                for (int j = 0; j < propCount; j++)
                {
                    string pn = Str();
                    float v1 = F32();
                    pos += 36; // v2+v3+v4
                    if (pn == "ksDiffuse" && v1 > 0.05f && v1 <= 2f) m.KsDiffuse = v1;
                }
                uint resCount = U32();
                if (resCount > 64) throw new Exception("KN5 inválido en recursos de material.");
                for (int j = 0; j < resCount; j++)
                {
                    string rn = Str(); U32(); string tn = Str();
                    if (rn.IndexOf("diffuse", StringComparison.OrdinalIgnoreCase) >= 0 || m.Diffuse == "")
                        if (rn.IndexOf("diffuse", StringComparison.OrdinalIgnoreCase) >= 0) m.Diffuse = tn;
                }
                mats.Add(m);
            }
            var tris = new List<Tri>();
            int nodeBudget = 20000;
            Action<float[]> ReadNode = null;
            ReadNode = parent =>
            {
                if (--nodeBudget < 0) throw new Exception("KN5 con demasiados nodos.");
                uint cls = U32();
                string name = Str();
                uint children = U32();
                if (pos >= d.Length) throw new Exception("KN5 truncado en nodos.");
                bool active = d[pos++] != 0;
                if (cls == 1)
                {
                    var mtx = new float[16];
                    for (int i = 0; i < 16; i++) mtx[i] = F32();
                    float[] world = MulMat(mtx, parent); // row-vector: p * local * parent
                    for (int i = 0; i < children; i++) ReadNode(world);
                }
                else if (cls == 2 || cls == 3)
                {
                    if (pos + 3 > d.Length) throw new Exception("KN5 truncado en mesh.");
                    pos++; // cast shadows
                    bool visible = d[pos++] != 0;
                    bool transparentMesh = d[pos++] != 0;
                    if (cls == 3)
                    {
                        uint bones = U32();
                        if (bones > 512) throw new Exception("KN5 inválido en huesos.");
                        for (int i = 0; i < bones; i++) { Str(); pos += 64; }
                    }
                    uint vCount = U32();
                    int vSize = cls == 3 ? 76 : 44;
                    if (vCount > 2000000 || pos + (long)vCount * vSize > d.Length) throw new Exception("KN5 inválido en vértices.");
                    var verts = new Vert[vCount];
                    for (int i = 0; i < vCount; i++)
                    {
                        int o = pos + i * vSize;
                        float x = BitConverter.ToSingle(d, o), y = BitConverter.ToSingle(d, o + 4), z = BitConverter.ToSingle(d, o + 8);
                        float nx = BitConverter.ToSingle(d, o + 12), ny = BitConverter.ToSingle(d, o + 16), nz = BitConverter.ToSingle(d, o + 20);
                        float u = BitConverter.ToSingle(d, o + 24), v = BitConverter.ToSingle(d, o + 28);
                        float wx, wy, wz, wnx, wny, wnz;
                        Xform(parent, x, y, z, out wx, out wy, out wz);
                        XformDir(parent, nx, ny, nz, out wnx, out wny, out wnz);
                        verts[i] = YUp(wx, wy, wz, wnx, wny, wnz, u, v);
                    }
                    pos += (int)vCount * vSize;
                    uint iCount = U32();
                    if (iCount > 6000000 || pos + (long)iCount * 2 > d.Length) throw new Exception("KN5 inválido en índices.");
                    var idx = new ushort[iCount];
                    for (int i = 0; i < iCount; i++) idx[i] = BitConverter.ToUInt16(d, pos + i * 2);
                    pos += (int)iCount * 2;
                    uint matId = U32();
                    U32(); F32(); F32(); // layer, lod in/out
                    if (cls == 2) { pos += 16; if (pos < d.Length) pos++; } // bounding sphere + renderable
                    if (!active || !visible) return;
                    string lname = name.ToLower();
                    if (lname.StartsWith("ac_") || lname.Contains("collider") || lname.Contains("physics") || lname.Contains("shadow")) return;
                    var mat = matId < mats.Count ? mats[(int)matId] : new Kn5Mat { Name = name };
                    string matKey = (mat.Name + " " + mat.Shader + " " + mat.Diffuse + " " + name).ToLower();
                    bool glass = transparentMesh || matKey.Contains("glass") || matKey.Contains("windshield") || matKey.Contains("window");
                    TexImg tex = null;
                    if (!mat.Diffuse.Equals("null.dds", StringComparison.OrdinalIgnoreCase))
                        tex = GetTex(mat.Diffuse);
                    float tr = 1, tg = 1, tb = 1;
                    if (tex == null)
                    {
                        float sr, sg, sb;
                        if (glass) { tr = 0.16f; tg = 0.26f; tb = 0.36f; }
                        else if (Preview3D.SemanticTint(matKey, out sr, out sg, out sb)) { tr = sr; tg = sg; tb = sb; }
                        else if (matKey.Contains("paint") || matKey.Contains("body") || matKey.Contains("skin")) { tr = 0.62f; tg = 0.66f; tb = 0.72f; }
                        else { tr = tg = tb = 0.55f; }
                    }
                    else
                    {
                        float k = Math.Min(1.15f, Math.Max(0.55f, mat.KsDiffuse));
                        tr = tg = tb = k;
                    }
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        if (idx[i] >= verts.Length || idx[i + 1] >= verts.Length || idx[i + 2] >= verts.Length) continue;
                        tris.Add(new Tri
                        {
                            A = verts[idx[i]], B = verts[idx[i + 1]], C = verts[idx[i + 2]],
                            Tex = tex, TintR = tr, TintG = tg, TintB = tb,
                            Transparent = glass, Opacity = glass ? 0.42f : 1f,
                            AlphaTest = mat.AlphaTest, DoubleSided = glass || matKey.Contains("interior") || matKey.Contains("cockpit"),
                            Spec = glass ? 0.9f : (matKey.Contains("paint") ? 0.65f : 0.3f),
                            MatName = mat.Name, PartName = name
                        });
                    }
                }
                else throw new Exception("KN5 con clase de nodo desconocida (" + cls + "); puede estar encriptado.");
            };
            ReadNode(IdentityMat());
            if (tris.Count == 0) throw new Exception("El .kn5 no trajo geometría visible legible.");
            return tris;
        }
        static float[] IdentityMat() { return new float[] { 1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1 }; }
        // matrices KN5 row-major, traslación en fila 4 (índices 12..14): p' = p * M
        static float[] MulMat(float[] a, float[] b)
        {
            var r = new float[16];
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    float sum = 0;
                    for (int k = 0; k < 4; k++) sum += a[i * 4 + k] * b[k * 4 + j];
                    r[i * 4 + j] = sum;
                }
            return r;
        }
        static void Xform(float[] m, float x, float y, float z, out float ox, out float oy, out float oz)
        {
            ox = x * m[0] + y * m[4] + z * m[8] + m[12];
            oy = x * m[1] + y * m[5] + z * m[9] + m[13];
            oz = x * m[2] + y * m[6] + z * m[10] + m[14];
        }
        static void XformDir(float[] m, float x, float y, float z, out float ox, out float oy, out float oz)
        {
            ox = x * m[0] + y * m[4] + z * m[8];
            oy = x * m[1] + y * m[5] + z * m[9];
            oz = x * m[2] + y * m[6] + z * m[10];
            float len = (float)Math.Sqrt(ox * ox + oy * oy + oz * oz);
            if (len > 0.0001f) { ox /= len; oy /= len; oz /= len; }
        }

        // ---------- OBJ ----------
        static List<Tri> LoadObj(string path)
        {
            var pos = new List<float[]>(); var uv = new List<float[]>(); var nor = new List<float[]>();
            var mats = new Dictionary<string, Tri>(StringComparer.OrdinalIgnoreCase);
            var tris = new List<Tri>();
            Tri curMat = new Tri();
            string dir = Path.GetDirectoryName(path);
            foreach (var rawLine in File.ReadLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                switch (parts[0])
                {
                    case "v": if (parts.Length >= 4) pos.Add(new[] { F(parts[1]), F(parts[2]), F(parts[3]) }); break;
                    case "vt": if (parts.Length >= 3) uv.Add(new[] { F(parts[1]), 1 - F(parts[2]) }); break;
                    case "vn": if (parts.Length >= 4) nor.Add(new[] { F(parts[1]), F(parts[2]), F(parts[3]) }); break;
                    case "mtllib":
                        if (parts.Length >= 2) LoadMtl(Path.Combine(dir, string.Join(" ", parts, 1, parts.Length - 1)), mats);
                        break;
                    case "usemtl":
                        Tri m;
                        curMat = parts.Length >= 2 && mats.TryGetValue(parts[1], out m) ? m : new Tri();
                        if (parts.Length >= 2) curMat.MatName = parts[1];
                        break;
                    case "f":
                        if (parts.Length < 4) break;
                        var verts = new Vert[parts.Length - 1];
                        for (int i = 1; i < parts.Length; i++)
                        {
                            var idx = parts[i].Split('/');
                            int vi = ObjIndex(idx[0], pos.Count);
                            float[] p = vi >= 0 && vi < pos.Count ? pos[vi] : new float[3];
                            float u = 0, v = 0, nx = 0, ny = 1, nz = 0;
                            if (idx.Length > 1 && idx[1].Length > 0) { int ti = ObjIndex(idx[1], uv.Count); if (ti >= 0 && ti < uv.Count) { u = uv[ti][0]; v = uv[ti][1]; } }
                            if (idx.Length > 2 && idx[2].Length > 0) { int ni = ObjIndex(idx[2], nor.Count); if (ni >= 0 && ni < nor.Count) { nx = nor[ni][0]; ny = nor[ni][1]; nz = nor[ni][2]; } }
                            verts[i - 1] = YUp(p[0], p[1], p[2], nx, ny, nz, u, v);
                        }
                        for (int i = 1; i + 1 < verts.Length; i++)
                            tris.Add(new Tri { A = verts[0], B = verts[i], C = verts[i + 1], Tex = curMat.Tex, TintR = curMat.TintR, TintG = curMat.TintG, TintB = curMat.TintB, Transparent = curMat.Transparent, Spec = 0.3f, MatName = curMat.MatName });
                        break;
                }
            }
            ComputeNormalsIfMissing(tris);
            return tris;
        }
        static int ObjIndex(string s, int count)
        {
            int i; if (!int.TryParse(s, out i)) return -1;
            return i > 0 ? i - 1 : count + i;
        }
        static void LoadMtl(string path, Dictionary<string, Tri> mats)
        {
            try
            {
                if (!File.Exists(path)) return;
                string dir = Path.GetDirectoryName(path);
                Tri cur = null;
                foreach (var rawLine in File.ReadLines(path))
                {
                    string line = rawLine.Trim();
                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 0) continue;
                    if (parts[0] == "newmtl" && parts.Length >= 2) { cur = new Tri(); mats[parts[1]] = cur; }
                    else if (cur != null && parts[0] == "Kd" && parts.Length >= 4) { cur.TintR = F(parts[1]); cur.TintG = F(parts[2]); cur.TintB = F(parts[3]); }
                    else if (cur != null && parts[0].ToLower() == "map_kd" && parts.Length >= 2)
                    {
                        string texPath = Path.Combine(dir, parts[parts.Length - 1]);
                        cur.Tex = LoadImageFile(texPath);
                    }
                    else if (cur != null && parts[0] == "d" && parts.Length >= 2) { if (F(parts[1]) < 0.99f) cur.Transparent = true; }
                }
            }
            catch { }
        }

        // ---------- glTF / GLB ----------
        static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
        static List<object> Arr(object o)
        {
            var list = o as List<object>;
            if (list != null) return list;
            var result = new List<object>();
            var enumerable = o as System.Collections.IEnumerable;
            if (enumerable != null && !(o is string))
                foreach (var item in enumerable) result.Add(item);
            return result;
        }
        static Dictionary<string, object> Obj(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        static int Int(object o, int def = 0) { try { return o == null ? def : Convert.ToInt32(o, Inv); } catch { return def; } }
        static double Dbl(object o, double def = 0) { try { return o == null ? def : Convert.ToDouble(o, Inv); } catch { return def; } }

        static List<Tri> LoadGltf(string path)
        {
            byte[] glbBin = null;
            string json;
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length > 12 && bytes[0] == 'g' && bytes[1] == 'l' && bytes[2] == 'T' && bytes[3] == 'F')
            {
                int jsonLen = BitConverter.ToInt32(bytes, 12);
                json = Encoding.UTF8.GetString(bytes, 20, jsonLen);
                int off = 20 + jsonLen;
                if (off + 8 <= bytes.Length)
                {
                    int binLen = BitConverter.ToInt32(bytes, off);
                    glbBin = new byte[binLen];
                    Array.Copy(bytes, off + 8, glbBin, 0, Math.Min(binLen, bytes.Length - off - 8));
                }
            }
            else json = Encoding.UTF8.GetString(bytes);
            var root = Obj(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json));
            string dir = Path.GetDirectoryName(path);
            var buffers = new List<byte[]>();
            foreach (var b in Arr(Get(root, "buffers")))
            {
                var bd = Obj(b);
                string uri = Get(bd, "uri") as string;
                if (uri == null) buffers.Add(glbBin ?? new byte[0]);
                else if (uri.StartsWith("data:")) buffers.Add(Convert.FromBase64String(uri.Substring(uri.IndexOf(',') + 1)));
                else buffers.Add(File.ReadAllBytes(Path.Combine(dir, Uri.UnescapeDataString(uri))));
            }
            var bufferViews = Arr(Get(root, "bufferViews"));
            var accessors = Arr(Get(root, "accessors"));
            Func<int, float[]> readFloats = accIdx =>
            {
                var acc = Obj(accessors[accIdx]);
                int bvIdx = Int(Get(acc, "bufferView"), -1);
                int count = Int(Get(acc, "count"));
                string type = Get(acc, "type") as string ?? "SCALAR";
                int comps = type == "VEC2" ? 2 : type == "VEC3" ? 3 : type == "VEC4" ? 4 : 1;
                int compType = Int(Get(acc, "componentType"));
                var result = new float[count * comps];
                if (bvIdx < 0) return result;
                var bv = Obj(bufferViews[bvIdx]);
                int bufIdx = Int(Get(bv, "buffer"));
                int byteOff = Int(Get(bv, "byteOffset")) + Int(Get(acc, "byteOffset"));
                int stride = Int(Get(bv, "byteStride"), 0);
                int elemSize = compType == 5126 ? 4 : compType == 5123 || compType == 5122 ? 2 : compType == 5125 ? 4 : 1;
                if (stride == 0) stride = elemSize * comps;
                byte[] buf = buffers[bufIdx];
                for (int i = 0; i < count; i++)
                    for (int c = 0; c < comps; c++)
                    {
                        int o = byteOff + i * stride + c * elemSize;
                        if (o + elemSize > buf.Length) continue;
                        if (compType == 5126) result[i * comps + c] = BitConverter.ToSingle(buf, o);
                        else if (compType == 5123) result[i * comps + c] = BitConverter.ToUInt16(buf, o) / 65535f;
                        else if (compType == 5121) result[i * comps + c] = buf[o] / 255f;
                        else if (compType == 5125) result[i * comps + c] = BitConverter.ToUInt32(buf, o);
                        else if (compType == 5122) result[i * comps + c] = BitConverter.ToInt16(buf, o) / 32767f;
                        else if (compType == 5120) result[i * comps + c] = (sbyte)buf[o] / 127f;
                    }
                return result;
            };
            Func<int, int[]> readIndices = accIdx =>
            {
                var acc = Obj(accessors[accIdx]);
                int count = Int(Get(acc, "count"));
                var f = readFloats(accIdx);
                // readFloats normaliza enteros cortos; para índices hay que leer crudo
                int bvIdx = Int(Get(acc, "bufferView"), -1);
                var result = new int[count];
                if (bvIdx < 0) return result;
                var bv = Obj(bufferViews[bvIdx]);
                byte[] buf = buffers[Int(Get(bv, "buffer"))];
                int byteOff = Int(Get(bv, "byteOffset")) + Int(Get(acc, "byteOffset"));
                int compType = Int(Get(acc, "componentType"));
                for (int i = 0; i < count; i++)
                {
                    if (compType == 5125) result[i] = (int)BitConverter.ToUInt32(buf, byteOff + i * 4);
                    else if (compType == 5123) result[i] = BitConverter.ToUInt16(buf, byteOff + i * 2);
                    else result[i] = buf[byteOff + i];
                }
                return result;
            };
            // imágenes / texturas / materiales
            var images = new List<TexImg>();
            foreach (var im in Arr(Get(root, "images")))
            {
                var id = Obj(im);
                string uri = Get(id, "uri") as string;
                TexImg img = null;
                if (uri != null && uri.StartsWith("data:")) img = LoadImageBytes(Convert.FromBase64String(uri.Substring(uri.IndexOf(',') + 1)), "tex" + images.Count);
                else if (uri != null) img = LoadImageFile(Path.Combine(dir, Uri.UnescapeDataString(uri)));
                else
                {
                    int bvIdx = Int(Get(id, "bufferView"), -1);
                    if (bvIdx >= 0)
                    {
                        var bv = Obj(bufferViews[bvIdx]);
                        byte[] buf = buffers[Int(Get(bv, "buffer"))];
                        int off = Int(Get(bv, "byteOffset")), len = Int(Get(bv, "byteLength"));
                        var data = new byte[len]; Array.Copy(buf, off, data, 0, Math.Min(len, buf.Length - off));
                        img = LoadImageBytes(data, "tex" + images.Count);
                    }
                }
                images.Add(img);
            }
            var texImages = new List<TexImg>();
            foreach (var t in Arr(Get(root, "textures")))
            {
                int src = Int(Get(Obj(t), "source"), -1);
                texImages.Add(src >= 0 && src < images.Count ? images[src] : null);
            }
            var materials = new List<Tri>();
            foreach (var mt in Arr(Get(root, "materials")))
            {
                var md = Obj(mt);
                var tri = new Tri { Spec = 0.35f, MatName = (Get(md, "name") as string) ?? "" };
                var pbr = Obj(Get(md, "pbrMetallicRoughness"));
                var factor = Arr(Get(pbr, "baseColorFactor"));
                if (factor.Count >= 3) { tri.TintR = (float)Dbl(factor[0], 1); tri.TintG = (float)Dbl(factor[1], 1); tri.TintB = (float)Dbl(factor[2], 1); }
                var bct = Obj(Get(pbr, "baseColorTexture"));
                if (bct.Count > 0) { int ti = Int(Get(bct, "index"), -1); if (ti >= 0 && ti < texImages.Count) tri.Tex = texImages[ti]; }
                string alpha = Get(md, "alphaMode") as string;
                if (alpha == "BLEND") tri.Transparent = true;
                materials.Add(tri);
            }
            var meshes = Arr(Get(root, "meshes"));
            var nodes = Arr(Get(root, "nodes"));
            var tris = new List<Tri>();
            Action<int, float[]> walk = null;
            walk = (nodeIdx, parentM) =>
            {
                if (nodeIdx < 0 || nodeIdx >= nodes.Count) return;
                var node = Obj(nodes[nodeIdx]);
                float[] m = Multiply(parentM, NodeMatrix(node));
                int meshIdx = Int(Get(node, "mesh"), -1);
                if (meshIdx >= 0 && meshIdx < meshes.Count)
                {
                    foreach (var primObj in Arr(Get(Obj(meshes[meshIdx]), "primitives")))
                    {
                        var prim = Obj(primObj);
                        var attrs = Obj(Get(prim, "attributes"));
                        if (!attrs.ContainsKey("POSITION")) continue;
                        var posArr = readFloats(Int(attrs["POSITION"]));
                        var norArr = attrs.ContainsKey("NORMAL") ? readFloats(Int(attrs["NORMAL"])) : null;
                        var uvArr = attrs.ContainsKey("TEXCOORD_0") ? readFloats(Int(attrs["TEXCOORD_0"])) : null;
                        int vcount = posArr.Length / 3;
                        var verts = new Vert[vcount];
                        for (int i = 0; i < vcount; i++)
                        {
                            float x = posArr[i * 3], y = posArr[i * 3 + 1], z = posArr[i * 3 + 2];
                            float wx = m[0] * x + m[4] * y + m[8] * z + m[12];
                            float wy = m[1] * x + m[5] * y + m[9] * z + m[13];
                            float wz = m[2] * x + m[6] * y + m[10] * z + m[14];
                            float nx = 0, ny = 1, nz = 0;
                            if (norArr != null && i * 3 + 2 < norArr.Length)
                            {
                                float ax = norArr[i * 3], ay = norArr[i * 3 + 1], az = norArr[i * 3 + 2];
                                nx = m[0] * ax + m[4] * ay + m[8] * az;
                                ny = m[1] * ax + m[5] * ay + m[9] * az;
                                nz = m[2] * ax + m[6] * ay + m[10] * az;
                            }
                            float u = uvArr != null && i * 2 + 1 < uvArr.Length ? uvArr[i * 2] : 0;
                            float v = uvArr != null && i * 2 + 1 < uvArr.Length ? uvArr[i * 2 + 1] : 0;
                            verts[i] = YUp(wx, wy, wz, nx, ny, nz, u, v);
                        }
                        int matIdx = Int(Get(prim, "material"), -1);
                        Tri mat = matIdx >= 0 && matIdx < materials.Count ? materials[matIdx] : new Tri();
                        string partName = ((Get(node, "name") as string) ?? "") + " " + ((Get(Obj(meshes[meshIdx]), "name") as string) ?? "");
                        if (prim.ContainsKey("indices"))
                        {
                            var idx = readIndices(Int(prim["indices"]));
                            for (int i = 0; i + 2 < idx.Length; i += 3)
                            {
                                if (idx[i] >= vcount || idx[i + 1] >= vcount || idx[i + 2] >= vcount) continue;
                                tris.Add(new Tri { A = verts[idx[i]], B = verts[idx[i + 1]], C = verts[idx[i + 2]], Tex = mat.Tex, TintR = mat.TintR, TintG = mat.TintG, TintB = mat.TintB, Transparent = mat.Transparent, Spec = mat.Spec, MatName = mat.MatName, PartName = partName });
                            }
                        }
                        else for (int i = 0; i + 2 < vcount; i += 3)
                            tris.Add(new Tri { A = verts[i], B = verts[i + 1], C = verts[i + 2], Tex = mat.Tex, TintR = mat.TintR, TintG = mat.TintG, TintB = mat.TintB, Transparent = mat.Transparent, Spec = mat.Spec, MatName = mat.MatName, PartName = partName });
                    }
                }
                foreach (var child in Arr(Get(node, "children"))) walk(Int(child), m);
            };
            var scenes = Arr(Get(root, "scenes"));
            int sceneIdx = Int(Get(root, "scene"), 0);
            float[] identity = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
            if (scenes.Count > 0)
                foreach (var n in Arr(Get(Obj(scenes[Math.Min(sceneIdx, scenes.Count - 1)]), "nodes"))) walk(Int(n), identity);
            else for (int i = 0; i < nodes.Count; i++) walk(i, identity);
            ComputeNormalsIfMissing(tris);
            return tris;
        }
        static float[] NodeMatrix(Dictionary<string, object> node)
        {
            var matrix = Arr(Get(node, "matrix"));
            if (matrix.Count == 16)
            {
                var m = new float[16];
                for (int i = 0; i < 16; i++) m[i] = (float)Dbl(matrix[i]);
                return m;
            }
            var t = Arr(Get(node, "translation")); var r = Arr(Get(node, "rotation")); var s = Arr(Get(node, "scale"));
            float tx = t.Count > 0 ? (float)Dbl(t[0]) : 0, ty = t.Count > 1 ? (float)Dbl(t[1]) : 0, tz = t.Count > 2 ? (float)Dbl(t[2]) : 0;
            float qx = r.Count > 0 ? (float)Dbl(r[0]) : 0, qy = r.Count > 1 ? (float)Dbl(r[1]) : 0, qz = r.Count > 2 ? (float)Dbl(r[2]) : 0, qw = r.Count > 3 ? (float)Dbl(r[3], 1) : 1;
            float sx = s.Count > 0 ? (float)Dbl(s[0], 1) : 1, sy = s.Count > 1 ? (float)Dbl(s[1], 1) : 1, sz = s.Count > 2 ? (float)Dbl(s[2], 1) : 1;
            float x2 = qx + qx, y2 = qy + qy, z2 = qz + qz;
            float xx = qx * x2, xy = qx * y2, xz = qx * z2, yy = qy * y2, yz = qy * z2, zz = qz * z2, wx = qw * x2, wy = qw * y2, wz = qw * z2;
            return new float[] {
                (1 - (yy + zz)) * sx, (xy + wz) * sx, (xz - wy) * sx, 0,
                (xy - wz) * sy, (1 - (xx + zz)) * sy, (yz + wx) * sy, 0,
                (xz + wy) * sz, (yz - wx) * sz, (1 - (xx + yy)) * sz, 0,
                tx, ty, tz, 1 };
        }
        static float[] Multiply(float[] a, float[] b)
        {
            var m = new float[16];
            for (int col = 0; col < 4; col++)
                for (int row = 0; row < 4; row++)
                {
                    float sum = 0;
                    for (int k = 0; k < 4; k++) sum += a[k * 4 + row] * b[col * 4 + k];
                    m[col * 4 + row] = sum;
                }
            return m;
        }

        // ---------- DAE (Collada, BeamNG) ----------
        static List<Tri> LoadDae(string path)
        {
            var doc = new XmlDocument();
            doc.Load(path);
            string dir = Path.GetDirectoryName(path);
            bool zUp = false;
            foreach (XmlNode n in doc.GetElementsByTagName("up_axis")) if (n.InnerText.Trim() == "Z_UP") zUp = true;
            // imágenes
            var imageFiles = new Dictionary<string, string>();
            foreach (XmlNode img in doc.GetElementsByTagName("image"))
            {
                string id = Attr(img, "id");
                foreach (XmlNode init in img.ChildNodes)
                    if (init.LocalName == "init_from" && id != null)
                        imageFiles[id] = Path.Combine(dir, Uri.UnescapeDataString(init.InnerText.Trim()).Replace('/', '\\'));
            }
            // materiales -> color/textura (aproximado)
            var matById = new Dictionary<string, Tri>();
            foreach (XmlNode mat in doc.GetElementsByTagName("material"))
            {
                string id = Attr(mat, "id"); if (id == null) continue;
                matById[id] = new Tri { Spec = 0.3f };
            }
            // efectos: diffuse color / texture
            var effectTri = new Dictionary<string, Tri>();
            foreach (XmlNode eff in doc.GetElementsByTagName("effect"))
            {
                string id = Attr(eff, "id"); if (id == null) continue;
                var tri = new Tri { Spec = 0.3f };
                var surfaces = new Dictionary<string, string>(); // sampler -> surface -> image
                foreach (XmlNode np in Descendants(eff,"newparam"))
                {
                    string sid = Attr(np, "sid");
                    foreach (XmlNode ch in np.ChildNodes)
                    {
                        if (ch.LocalName == "surface")
                            foreach (XmlNode init in ch.ChildNodes)
                                if (init.LocalName == "init_from") surfaces[sid] = init.InnerText.Trim();
                        if (ch.LocalName == "sampler2D")
                            foreach (XmlNode src in ch.ChildNodes)
                                if (src.LocalName == "source") surfaces[sid] = src.InnerText.Trim();
                    }
                }
                foreach (XmlNode diff in Descendants(eff,"diffuse"))
                {
                    foreach (XmlNode ch in diff.ChildNodes)
                    {
                        if (ch.LocalName == "color")
                        {
                            var p = ch.InnerText.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            if (p.Length >= 3) { tri.TintR = F(p[0]); tri.TintG = F(p[1]); tri.TintB = F(p[2]); }
                        }
                        if (ch.LocalName == "texture")
                        {
                            string texId = Attr(ch, "texture");
                            string imgId = texId;
                            string hop;
                            if (texId != null && surfaces.TryGetValue(texId, out hop)) { imgId = hop; if (surfaces.TryGetValue(hop, out hop)) imgId = hop; }
                            string file;
                            if (imgId != null && imageFiles.TryGetValue(imgId, out file)) tri.Tex = LoadImageFile(file);
                        }
                    }
                }
                effectTri[id] = tri;
            }
            foreach (XmlNode mat in doc.GetElementsByTagName("material"))
            {
                string id = Attr(mat, "id"); if (id == null) continue;
                foreach (XmlNode ie in mat.ChildNodes)
                    if (ie.LocalName == "instance_effect")
                    {
                        string url = (Attr(ie, "url") ?? "").TrimStart('#');
                        Tri t; if (effectTri.TryGetValue(url, out t)) matById[id] = t;
                    }
            }
            // BeamNG moderno: texturas en materials.json / *.materials.json junto al .dae
            try
            {
                var matFiles = new List<string>();
                string scanDir = dir;
                for (int up = 0; up < 3 && scanDir != null && Directory.Exists(scanDir); up++)
                {
                    matFiles.AddRange(Directory.GetFiles(scanDir, "*materials.json", SearchOption.AllDirectories));
                    if (matFiles.Count > 0) break;
                    scanDir = Path.GetDirectoryName(scanDir);
                }
                var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                foreach (string mf in matFiles)
                {
                    try
                    {
                        string json = File.ReadAllText(mf);
                        // BeamNG admite comentarios y comas finales en algunos mods
                        json = System.Text.RegularExpressions.Regex.Replace(json, @",\s*([}\]])", "$1");
                        var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
                        if (root == null) continue;
                        foreach (var kv in root)
                        {
                            var def = Obj(kv.Value);
                            string mapTo = Get(def, "mapTo") as string;
                            var tri = new Tri { Spec = 0.35f, MatName = kv.Key };
                            foreach (var stageObj in Arr(Get(def, "Stages")))
                            {
                                var stage = Obj(stageObj);
                                string diffuse = Get(stage, "diffuseMap") as string;
                                if (!string.IsNullOrEmpty(diffuse))
                                {
                                    string texPath = diffuse.Replace('/', '\\');
                                    if (!Path.IsPathRooted(texPath))
                                    {
                                        // BeamNG referencia desde la raíz del mod (vehicles/<auto>/...):
                                        // probar sufijos cada vez más cortos contra la carpeta del materials.json y sus padres
                                        string[] segs = texPath.Split('\\');
                                        string baseDir = Path.GetDirectoryName(mf);
                                        for (int skip = 0; skip < segs.Length && tri.Tex == null; skip++)
                                        {
                                            string rel = string.Join("\\", segs, skip, segs.Length - skip);
                                            string d2 = baseDir;
                                            for (int up = 0; up < 4 && d2 != null && tri.Tex == null; up++)
                                            {
                                                string cand = Path.Combine(d2, rel);
                                                if (File.Exists(cand)) tri.Tex = LoadImageFile(cand);
                                                if (tri.Tex == null)
                                                    foreach (string altExt in new[] { ".png", ".jpg", ".jpeg", ".dds" })
                                                    {
                                                        string alt = Path.ChangeExtension(cand, altExt);
                                                        if (File.Exists(alt)) { tri.Tex = LoadImageFile(alt); if (tri.Tex != null) break; }
                                                    }
                                                d2 = Path.GetDirectoryName(d2);
                                            }
                                        }
                                        if (tri.Tex == null) tri.Tex = LoadImageFile(Path.Combine(baseDir, Path.GetFileName(texPath)));
                                    }
                                    else tri.Tex = LoadImageFile(texPath);
                                    if (tri.Tex != null) break;
                                }
                                var color = Arr(Get(stage, "diffuseColor"));
                                if (color.Count >= 3)
                                {
                                    tri.TintR = (float)Dbl(color[0], 1);
                                    tri.TintG = (float)Dbl(color[1], 1);
                                    tri.TintB = (float)Dbl(color[2], 1);
                                    if (color.Count >= 4 && Dbl(color[3], 1) < 0.99) { tri.Transparent = true; tri.Opacity = (float)Dbl(color[3], 1); }
                                }
                            }
                            string key = !string.IsNullOrEmpty(mapTo) ? mapTo : kv.Key;
                            Tri existing;
                            if (!matById.TryGetValue(key, out existing) || existing.Tex == null) matById[key] = tri;
                            if (!matById.ContainsKey(kv.Key)) matById[kv.Key] = tri;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            var geomTris = new Dictionary<string, List<Tri>>();
            var geomSyms = new Dictionary<string, List<string>>();
            foreach (XmlNode geom in doc.GetElementsByTagName("geometry"))
            {
                string geomId = Attr(geom, "id") ?? ("geom" + geomTris.Count);
                var tris = new List<Tri>();
                var syms = new List<string>();
                geomTris[geomId] = tris;
                geomSyms[geomId] = syms;
                // fuentes
                var sources = new Dictionary<string, float[]>();
                var strides = new Dictionary<string, int>();
                foreach (XmlNode src in Descendants(geom,"source"))
                {
                    string id = Attr(src, "id"); if (id == null) continue;
                    foreach (XmlNode fa in src.ChildNodes)
                        if (fa.LocalName == "float_array")
                        {
                            var parts = fa.InnerText.Trim().Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                            var arr = new float[parts.Length];
                            for (int i = 0; i < parts.Length; i++) arr[i] = F(parts[i]);
                            sources[id] = arr;
                        }
                    foreach (XmlNode acc in Descendants(src,"accessor"))
                        strides[id] = Int(Attr(acc, "stride"), 3);
                }
                string vertexSource = null;
                foreach (XmlNode verts in Descendants(geom,"vertices"))
                    foreach (XmlNode input in verts.ChildNodes)
                        if (input.LocalName == "input" && Attr(input, "semantic") == "POSITION")
                            vertexSource = (Attr(input, "source") ?? "").TrimStart('#');
                foreach (string primName in new[] { "triangles", "polylist", "polygons" })
                    foreach (XmlNode prim in Descendants(geom,primName))
                    {
                        var inputs = new List<string[]>(); // semantic, source, offset
                        int maxOff = 0;
                        XmlNode pNode = null; XmlNode vcountNode = null;
                        foreach (XmlNode ch in prim.ChildNodes)
                        {
                            if (ch.LocalName == "input")
                            {
                                int off = Int(Attr(ch, "offset"), 0);
                                inputs.Add(new[] { Attr(ch, "semantic") ?? "", (Attr(ch, "source") ?? "").TrimStart('#'), off.ToString() });
                                if (off > maxOff) maxOff = off;
                            }
                            if (ch.LocalName == "p") pNode = ch;
                            if (ch.LocalName == "vcount") vcountNode = ch;
                        }
                        if (pNode == null || inputs.Count == 0) continue;
                        var idxParts = pNode.InnerText.Trim().Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        var idx = new int[idxParts.Length];
                        for (int i = 0; i < idxParts.Length; i++) int.TryParse(idxParts[i], out idx[i]);
                        int stride = maxOff + 1;
                        int vertCount = idx.Length / stride;
                        var verts = new Vert[vertCount];
                        for (int vi = 0; vi < vertCount; vi++)
                        {
                            float px = 0, py = 0, pz = 0, nx = 0, ny = 0, nz = 1, u = 0, v = 0;
                            foreach (var input in inputs)
                            {
                                int off = int.Parse(input[2]);
                                int srcIdx = idx[vi * stride + off];
                                string sem = input[0], srcId = input[1];
                                if (sem == "VERTEX") srcId = vertexSource ?? srcId;
                                float[] arr;
                                if (srcId == null || !sources.TryGetValue(srcId, out arr)) continue;
                                int st = strides.ContainsKey(srcId) ? strides[srcId] : 3;
                                if (sem == "VERTEX" || sem == "POSITION")
                                {
                                    if (srcIdx * st + 2 < arr.Length) { px = arr[srcIdx * st]; py = arr[srcIdx * st + 1]; pz = arr[srcIdx * st + 2]; }
                                }
                                else if (sem == "NORMAL")
                                {
                                    if (srcIdx * st + 2 < arr.Length) { nx = arr[srcIdx * st]; ny = arr[srcIdx * st + 1]; nz = arr[srcIdx * st + 2]; }
                                }
                                else if (sem == "TEXCOORD")
                                {
                                    if (srcIdx * st + 1 < arr.Length) { u = arr[srcIdx * st]; v = 1 - arr[srcIdx * st + 1]; }
                                }
                            }
                            verts[vi] = new Vert { X = px, Y = py, Z = pz, Nx = nx, Ny = ny, Nz = nz, U = u, V = v, R = 255, G = 255, B = 255, A = 255 };
                        }
                        string matName = Attr(prim, "material") ?? "";
                        if (primName == "triangles")
                        {
                            for (int i = 0; i + 2 < vertCount; i += 3)
                            { tris.Add(new Tri { A = verts[i], B = verts[i + 1], C = verts[i + 2], Spec = 0.3f }); syms.Add(matName); }
                        }
                        else if (vcountNode != null)
                        {
                            var vc = vcountNode.InnerText.Trim().Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                            int start = 0;
                            foreach (var c in vc)
                            {
                                int n; if (!int.TryParse(c, out n)) continue;
                                for (int i = 1; i + 1 < n && start + i + 1 < vertCount; i++)
                                { tris.Add(new Tri { A = verts[start], B = verts[start + i], C = verts[start + i + 1], Spec = 0.3f }); syms.Add(matName); }
                                start += n;
                            }
                        }
                    }
            }
            var outTris = new List<Tri>();
            bool anyInstance = false;
            foreach (XmlNode scene in doc.GetElementsByTagName("visual_scene"))
                WalkDaeNode(scene, Identity16(), geomTris, geomSyms, matById, zUp, outTris, ref anyInstance, 0);
            if (!anyInstance)
                foreach (var kv in geomTris)
                    EmitDaeGeom(kv.Key, Identity16(), null, geomTris, geomSyms, matById, zUp, outTris);
            ComputeNormalsIfMissing(outTris);
            return outTris;
        }
        static float[] Identity16()
        {
            return new float[] { 1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1 };
        }
        static float[] Mul16(float[] a, float[] b)
        {
            var m = new float[16];
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                {
                    float sum = 0;
                    for (int k = 0; k < 4; k++) sum += a[r * 4 + k] * b[k * 4 + c];
                    m[r * 4 + c] = sum;
                }
            return m;
        }
        static float[] ParseFloats(string text)
        {
            var parts = (text ?? "").Trim().Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var arr = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) arr[i] = F(parts[i]);
            return arr;
        }
        static void WalkDaeNode(XmlNode node, float[] parent, Dictionary<string, List<Tri>> geomTris,
            Dictionary<string, List<string>> geomSyms, Dictionary<string, Tri> matById, bool zUp,
            List<Tri> outTris, ref bool anyInstance, int depth)
        {
            if (depth > 24) return;
            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.LocalName != "node") continue;
                string name = ((Attr(child, "name") ?? "") + " " + (Attr(child, "id") ?? "")).ToLower();
                if (name.Contains("colmesh") || name.Contains("collision")) continue;
                if (name.Contains("lod") && !name.Contains("lod0") && !name.Contains("lod_0")) continue;
                float[] m = parent;
                foreach (XmlNode t in child.ChildNodes)
                {
                    if (t.LocalName == "matrix")
                    {
                        var v = ParseFloats(t.InnerText);
                        if (v.Length >= 16) m = Mul16(m, v);
                    }
                    else if (t.LocalName == "translate")
                    {
                        var v = ParseFloats(t.InnerText);
                        if (v.Length >= 3) m = Mul16(m, new float[] { 1,0,0,v[0], 0,1,0,v[1], 0,0,1,v[2], 0,0,0,1 });
                    }
                    else if (t.LocalName == "scale")
                    {
                        var v = ParseFloats(t.InnerText);
                        if (v.Length >= 3) m = Mul16(m, new float[] { v[0],0,0,0, 0,v[1],0,0, 0,0,v[2],0, 0,0,0,1 });
                    }
                    else if (t.LocalName == "rotate")
                    {
                        var v = ParseFloats(t.InnerText);
                        if (v.Length >= 4)
                        {
                            float ax = v[0], ay = v[1], az = v[2];
                            float len = (float)Math.Sqrt(ax * ax + ay * ay + az * az);
                            if (len > 0)
                            {
                                ax /= len; ay /= len; az /= len;
                                float ang = v[3] * (float)Math.PI / 180f;
                                float c = (float)Math.Cos(ang), s = (float)Math.Sin(ang), ic = 1 - c;
                                m = Mul16(m, new float[] {
                                    c + ax * ax * ic, ax * ay * ic - az * s, ax * az * ic + ay * s, 0,
                                    ay * ax * ic + az * s, c + ay * ay * ic, ay * az * ic - ax * s, 0,
                                    az * ax * ic - ay * s, az * ay * ic + ax * s, c + az * az * ic, 0,
                                    0, 0, 0, 1 });
                            }
                        }
                    }
                    else if (t.LocalName == "instance_geometry")
                    {
                        string url = (Attr(t, "url") ?? "").TrimStart('#');
                        var bind = new Dictionary<string, string>();
                        foreach (XmlNode im in Descendants(t, "instance_material"))
                        {
                            string sym = Attr(im, "symbol"), target = (Attr(im, "target") ?? "").TrimStart('#');
                            if (sym != null) bind[sym] = target;
                        }
                        if (geomTris.ContainsKey(url))
                        {
                            anyInstance = true;
                            EmitDaeGeom(url, m, bind, geomTris, geomSyms, matById, zUp, outTris);
                        }
                    }
                }
                WalkDaeNode(child, m, geomTris, geomSyms, matById, zUp, outTris, ref anyInstance, depth + 1);
            }
        }
        static void EmitDaeGeom(string geomId, float[] m, Dictionary<string, string> bind,
            Dictionary<string, List<Tri>> geomTris, Dictionary<string, List<string>> geomSyms,
            Dictionary<string, Tri> matById, bool zUp, List<Tri> outTris)
        {
            string gl = geomId.ToLower();
            if (gl.Contains("colmesh") || gl.Contains("collision")) return;
            List<Tri> src; List<string> syms;
            if (!geomTris.TryGetValue(geomId, out src)) return;
            geomSyms.TryGetValue(geomId, out syms);
            for (int i = 0; i < src.Count; i++)
            {
                string sym = (syms != null && i < syms.Count) ? syms[i] : "";
                Tri mat = null;
                string target;
                if (bind != null && bind.TryGetValue(sym, out target)) matById.TryGetValue(target, out mat);
                if (mat == null && sym.Length > 0) matById.TryGetValue(sym, out mat);
                if (mat == null) mat = new Tri { Spec = 0.3f };
                string sl = sym.ToLower();
                bool transp = mat.Transparent || sl.Contains("glass") || sl.Contains("window") || sl.Contains("windshield");
                float tr2 = mat.TintR, tg2 = mat.TintG, tb2 = mat.TintB;
                if (mat.Tex == null && tr2 == 1 && tg2 == 1 && tb2 == 1)
                {
                    float sr, sg, sb;
                    if (Preview3D.SemanticTint(sym, out sr, out sg, out sb)) { tr2 = sr; tg2 = sg; tb2 = sb; }
                    else if (sl.Contains("paint") || sl.Contains("body") || sl.Contains("skin")) { tr2 = 0.62f; tg2 = 0.66f; tb2 = 0.72f; }
                    else if (sl.Contains("tire") || sl.Contains("tyre")) { tr2 = tg2 = tb2 = 0.1f; }
                    else if (sl.Contains("chrome") || sl.Contains("metal") || sl.Contains("wheel") || sl.Contains("rim")) { tr2 = 0.62f; tg2 = 0.65f; tb2 = 0.68f; }
                    else { tr2 = tg2 = tb2 = 0.45f; }
                }
                outTris.Add(new Tri
                {
                    A = XformDaeVert(src[i].A, m, zUp),
                    B = XformDaeVert(src[i].B, m, zUp),
                    C = XformDaeVert(src[i].C, m, zUp),
                    Tex = mat.Tex, TintR = tr2, TintG = tg2, TintB = tb2,
                    Transparent = transp, Spec = mat.Spec,
                    Opacity = transp ? Math.Min(mat.Opacity, 0.45f) : mat.Opacity,
                    DoubleSided = sl.Contains("interior") || sl.Contains("seat"),
                    MatName = sym, PartName = geomId
                });
            }
        }
        static Vert XformDaeVert(Vert v, float[] m, bool zUp)
        {
            float x = m[0] * v.X + m[1] * v.Y + m[2] * v.Z + m[3];
            float y = m[4] * v.X + m[5] * v.Y + m[6] * v.Z + m[7];
            float z = m[8] * v.X + m[9] * v.Y + m[10] * v.Z + m[11];
            float nx = m[0] * v.Nx + m[1] * v.Ny + m[2] * v.Nz;
            float ny = m[4] * v.Nx + m[5] * v.Ny + m[6] * v.Nz;
            float nz = m[8] * v.Nx + m[9] * v.Ny + m[10] * v.Nz;
            if (zUp) return new Vert { X = x, Y = y, Z = z, Nx = nx, Ny = ny, Nz = nz, U = v.U, V = v.V, R = v.R, G = v.G, B = v.B, A = v.A };
            var r = YUp(x, y, z, nx, ny, nz, v.U, v.V);
            r.R = v.R; r.G = v.G; r.B = v.B; r.A = v.A;
            return r;
        }
        static List<XmlNode> Descendants(XmlNode node, string name)
        {
            var list = new List<XmlNode>();
            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.LocalName == name) list.Add(child);
                list.AddRange(Descendants(child, name));
            }
            return list;
        }
        static string Attr(XmlNode n, string name)
        {
            if (n.Attributes == null) return null;
            var a = n.Attributes[name];
            return a != null ? a.Value : null;
        }
        static int Int(string s, int def) { int i; return s != null && int.TryParse(s, out i) ? i : def; }

        // ---------- FBX (ASCII y binario, geometría básica) ----------
        static List<Tri> LoadFbx(string path)
        {
            var bytes = File.ReadAllBytes(path);
            bool binary = bytes.Length > 23 && Encoding.ASCII.GetString(bytes, 0, 21).StartsWith("Kaydara FBX Binary");
            var tris = new List<Tri>();
            if (binary)
            {
                int version = BitConverter.ToInt32(bytes, 23);
                int pos = 27;
                var geometries = new List<Dictionary<string, object>>();
                while (pos < bytes.Length)
                {
                    var node = ReadFbxNode(bytes, ref pos, version);
                    if (node == null) break;
                    CollectFbxGeometry(node, geometries);
                }
                foreach (var g in geometries) AddFbxGeometry(g, tris);
            }
            else
            {
                string text = Encoding.UTF8.GetString(bytes);
                var g = new Dictionary<string, object>();
                g["Vertices"] = ParseFbxAsciiArray(text, "Vertices:");
                g["PolygonVertexIndex"] = ParseFbxAsciiIntArray(text, "PolygonVertexIndex:");
                g["Normals"] = ParseFbxAsciiArray(text, "Normals:");
                g["UV"] = ParseFbxAsciiArray(text, "UV:");
                g["UVIndex"] = ParseFbxAsciiIntArray(text, "UVIndex:");
                AddFbxGeometry(g, tris);
            }
            if (tris.Count == 0) throw new Exception("FBX sin geometría legible (puede ser binario con compresión no soportada).");
            ComputeNormalsIfMissing(tris);
            return tris;
        }
        static double[] ParseFbxAsciiArray(string text, string key)
        {
            int i = text.IndexOf(key, StringComparison.Ordinal);
            if (i < 0) return null;
            int start = text.IndexOf("a:", i, StringComparison.Ordinal);
            if (start < 0) return null;
            start += 2;
            int end = text.IndexOf('\n', start);
            // puede seguir en varias líneas hasta la llave de cierre del bloque
            var sb = new StringBuilder();
            int depth = 0;
            for (int k = start; k < text.Length; k++)
            {
                char c = text[k];
                if (c == '{') depth++;
                if (c == '}') { if (depth == 0) break; depth--; }
                sb.Append(c);
            }
            var parts = sb.ToString().Split(new[] { ',', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var list = new List<double>();
            foreach (var p in parts) { double d; if (double.TryParse(p, NumberStyles.Float, Inv, out d)) list.Add(d); }
            return list.ToArray();
        }
        static int[] ParseFbxAsciiIntArray(string text, string key)
        {
            var d = ParseFbxAsciiArray(text, key);
            if (d == null) return null;
            var r = new int[d.Length];
            for (int i = 0; i < d.Length; i++) r[i] = (int)d[i];
            return r;
        }
        class FbxNode
        {
            public string Name;
            public List<object> Props = new List<object>();
            public List<FbxNode> Children = new List<FbxNode>();
        }
        static FbxNode ReadFbxNode(byte[] b, ref int pos, int version)
        {
            if (pos + 13 > b.Length) return null;
            long endOffset; int numProps; long propListLen;
            if (version >= 7500)
            {
                if (pos + 25 > b.Length) return null;
                endOffset = BitConverter.ToInt64(b, pos); numProps = (int)BitConverter.ToInt64(b, pos + 8); propListLen = BitConverter.ToInt64(b, pos + 16); pos += 24;
            }
            else
            {
                endOffset = BitConverter.ToUInt32(b, pos); numProps = (int)BitConverter.ToUInt32(b, pos + 4); propListLen = BitConverter.ToUInt32(b, pos + 8); pos += 12;
            }
            int nameLen = b[pos++];
            if (endOffset == 0 && numProps == 0 && nameLen == 0) return null;
            string name = Encoding.UTF8.GetString(b, pos, nameLen); pos += nameLen;
            var node = new FbxNode { Name = name };
            for (int i = 0; i < numProps; i++) node.Props.Add(ReadFbxProp(b, ref pos));
            while (pos < endOffset)
            {
                var child = ReadFbxNode(b, ref pos, version);
                if (child == null) break;
                node.Children.Add(child);
            }
            pos = (int)Math.Max(pos, endOffset);
            return node;
        }
        static object ReadFbxProp(byte[] b, ref int pos)
        {
            char type = (char)b[pos++];
            switch (type)
            {
                case 'Y': { short v = BitConverter.ToInt16(b, pos); pos += 2; return (double)v; }
                case 'C': { bool v = b[pos] != 0; pos += 1; return v; }
                case 'I': { int v = BitConverter.ToInt32(b, pos); pos += 4; return (double)v; }
                case 'F': { float v = BitConverter.ToSingle(b, pos); pos += 4; return (double)v; }
                case 'D': { double v = BitConverter.ToDouble(b, pos); pos += 8; return v; }
                case 'L': { long v = BitConverter.ToInt64(b, pos); pos += 8; return (double)v; }
                case 'S': { int len = BitConverter.ToInt32(b, pos); pos += 4; string s = Encoding.UTF8.GetString(b, pos, len); pos += len; return s; }
                case 'R': { int len = BitConverter.ToInt32(b, pos); pos += 4; var data = new byte[len]; Array.Copy(b, pos, data, 0, len); pos += len; return data; }
                case 'f': case 'd': case 'l': case 'i': case 'b':
                    {
                        int len = BitConverter.ToInt32(b, pos);
                        int encoding = BitConverter.ToInt32(b, pos + 4);
                        int compLen = BitConverter.ToInt32(b, pos + 8);
                        pos += 12;
                        byte[] raw;
                        if (encoding == 1)
                        {
                            // zlib: saltar cabecera de 2 bytes y usar DeflateStream
                            using (var ms = new MemoryStream(b, pos + 2, compLen - 2))
                            using (var ds = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionMode.Decompress))
                            using (var outMs = new MemoryStream())
                            {
                                ds.CopyTo(outMs);
                                raw = outMs.ToArray();
                            }
                        }
                        else { raw = new byte[compLen]; Array.Copy(b, pos, raw, 0, compLen); }
                        pos += compLen;
                        if (type == 'i')
                        {
                            var arr = new int[len];
                            for (int i = 0; i < len && i * 4 + 4 <= raw.Length; i++) arr[i] = BitConverter.ToInt32(raw, i * 4);
                            return arr;
                        }
                        var darr = new double[len];
                        for (int i = 0; i < len; i++)
                        {
                            if (type == 'd' && i * 8 + 8 <= raw.Length) darr[i] = BitConverter.ToDouble(raw, i * 8);
                            else if (type == 'f' && i * 4 + 4 <= raw.Length) darr[i] = BitConverter.ToSingle(raw, i * 4);
                            else if (type == 'l' && i * 8 + 8 <= raw.Length) darr[i] = BitConverter.ToInt64(raw, i * 8);
                            else if (type == 'b' && i < raw.Length) darr[i] = raw[i];
                        }
                        return darr;
                    }
                default: throw new Exception("FBX: tipo de propiedad no soportado " + type);
            }
        }
        static void CollectFbxGeometry(FbxNode node, List<Dictionary<string, object>> geometries)
        {
            if (node.Name == "Geometry")
            {
                var g = new Dictionary<string, object>();
                foreach (var ch in node.Children)
                {
                    if (ch.Props.Count > 0) g[ch.Name] = ch.Props[0];
                    if (ch.Name.StartsWith("LayerElementNormal") || ch.Name.StartsWith("LayerElementUV"))
                        foreach (var sub in ch.Children)
                            if (sub.Props.Count > 0) g[sub.Name] = sub.Props[0];
                }
                if (g.ContainsKey("Vertices")) geometries.Add(g);
            }
            foreach (var ch in node.Children) CollectFbxGeometry(ch, geometries);
        }
        static void AddFbxGeometry(Dictionary<string, object> g, List<Tri> tris)
        {
            object vObj, iObj;
            if (!g.TryGetValue("Vertices", out vObj) || !g.TryGetValue("PolygonVertexIndex", out iObj)) return;
            var verts = vObj as double[]; var indices = iObj as int[];
            if (verts == null || indices == null) return;
            var normals = g.ContainsKey("Normals") ? g["Normals"] as double[] : null;
            var uvs = g.ContainsKey("UV") ? g["UV"] as double[] : null;
            var uvIndex = g.ContainsKey("UVIndex") ? g["UVIndex"] as int[] : null;
            // escala: FBX suele venir en cm
            double maxDim = 0;
            for (int i = 0; i < verts.Length; i++) maxDim = Math.Max(maxDim, Math.Abs(verts[i]));
            double scale = maxDim > 50 ? 0.01 : 1;
            var poly = new List<int>();
            var polyCorner = new List<int>();
            for (int i = 0; i < indices.Length; i++)
            {
                int idx = indices[i];
                bool last = idx < 0;
                if (last) idx = -idx - 1;
                poly.Add(idx); polyCorner.Add(i);
                if (last)
                {
                    for (int k = 1; k + 1 < poly.Count; k++)
                    {
                        tris.Add(new Tri
                        {
                            A = FbxVert(verts, normals, uvs, uvIndex, poly[0], polyCorner[0], scale),
                            B = FbxVert(verts, normals, uvs, uvIndex, poly[k], polyCorner[k], scale),
                            C = FbxVert(verts, normals, uvs, uvIndex, poly[k + 1], polyCorner[k + 1], scale),
                            TintR = 0.75f, TintG = 0.78f, TintB = 0.82f, Spec = 0.35f
                        });
                    }
                    poly.Clear(); polyCorner.Clear();
                }
            }
        }
        static Vert FbxVert(double[] verts, double[] normals, double[] uvs, int[] uvIndex, int vi, int corner, double scale)
        {
            float x = vi * 3 + 2 < verts.Length ? (float)(verts[vi * 3] * scale) : 0;
            float y = vi * 3 + 2 < verts.Length ? (float)(verts[vi * 3 + 1] * scale) : 0;
            float z = vi * 3 + 2 < verts.Length ? (float)(verts[vi * 3 + 2] * scale) : 0;
            float nx = 0, ny = 1, nz = 0;
            if (normals != null && corner * 3 + 2 < normals.Length)
            { nx = (float)normals[corner * 3]; ny = (float)normals[corner * 3 + 1]; nz = (float)normals[corner * 3 + 2]; }
            float u = 0, v = 0;
            if (uvs != null)
            {
                int ui = uvIndex != null && corner < uvIndex.Length ? uvIndex[corner] : corner;
                if (ui * 2 + 1 < uvs.Length) { u = (float)uvs[ui * 2]; v = 1 - (float)uvs[ui * 2 + 1]; }
            }
            return YUp(x, y, z, nx, ny, nz, u, v);
        }

        static void ComputeNormalsIfMissing(List<Tri> tris)
        {
            foreach (var t in tris)
            {
                // si las normales son cero o todas iguales hacia arriba con cara inclinada, recalcular por cara
                float ux = t.B.X - t.A.X, uy = t.B.Y - t.A.Y, uz = t.B.Z - t.A.Z;
                float vx = t.C.X - t.A.X, vy = t.C.Y - t.A.Y, vz = t.C.Z - t.A.Z;
                float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                float len = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (len == 0) continue;
                nx /= len; ny /= len; nz /= len;
                bool missing = (t.A.Nx == 0 && t.A.Ny == 0 && t.A.Nz == 0) || (t.A.Nx == 0 && t.A.Ny == -1 && t.A.Nz == 0);
                // YUp convirtió (0,1,0) en (0,0,1): detectar normal por defecto
                if (t.A.Nx == 0 && t.A.Ny == 0 && t.A.Nz == 1 && t.B.Nx == 0 && t.B.Ny == 0 && t.B.Nz == 1) missing = true;
                if (!missing) continue;
                t.A.Nx = nx; t.A.Ny = ny; t.A.Nz = nz;
                t.B.Nx = nx; t.B.Ny = ny; t.B.Nz = nz;
                t.C.Nx = nx; t.C.Ny = ny; t.C.Nz = nz;
            }
        }

        // ---------- Exportar GLB ----------
        struct VertKey : IEquatable<VertKey>
        {
            public int X, Y, Z, Nx, Ny, Nz, U, V;
            public bool Equals(VertKey o) { return X == o.X && Y == o.Y && Z == o.Z && Nx == o.Nx && Ny == o.Ny && Nz == o.Nz && U == o.U && V == o.V; }
            public override bool Equals(object o) { return o is VertKey && Equals((VertKey)o); }
            public override int GetHashCode()
            {
                unchecked { int h = X; h = h * 397 ^ Y; h = h * 397 ^ Z; h = h * 397 ^ U; h = h * 397 ^ V; h = h * 397 ^ Nx; h = h * 397 ^ Ny; h = h * 397 ^ Nz; return h; }
            }
        }
        // Normales rotas de origen (cero, longitud invalida o >60 grados de
        // la cara) se reemplazan por el promedio suavizado de caras vecinas
        // en la misma posicion/material. Las buenas no se tocan.
        static void RepairNormals(List<Tri> tris)
        {
            if (tris == null) return;
            var sums = new Dictionary<string, float[]>();
            Func<Vert, Tri, string> key = (v, t) =>
                Math.Round(v.X * 1000) + "," + Math.Round(v.Y * 1000) + "," + Math.Round(v.Z * 1000)
                + "|" + (t.MatName ?? "");
            foreach (var t in tris)
            {
                float ux = t.B.X - t.A.X, uy = t.B.Y - t.A.Y, uz = t.B.Z - t.A.Z;
                float vx = t.C.X - t.A.X, vy = t.C.Y - t.A.Y, vz = t.C.Z - t.A.Z;
                float fx = uy * vz - uz * vy, fy = uz * vx - ux * vz, fz = ux * vy - uy * vx;
                foreach (var v in new[] { t.A, t.B, t.C })
                {
                    string k = key(v, t); float[] a;
                    if (!sums.TryGetValue(k, out a)) { a = new float[3]; sums[k] = a; }
                    a[0] += fx; a[1] += fy; a[2] += fz;
                }
            }
            foreach (var t in tris)
            {
                float ux = t.B.X - t.A.X, uy = t.B.Y - t.A.Y, uz = t.B.Z - t.A.Z;
                float vx = t.C.X - t.A.X, vy = t.C.Y - t.A.Y, vz = t.C.Z - t.A.Z;
                float fx = uy * vz - uz * vy, fy = uz * vx - ux * vz, fz = ux * vy - uy * vx;
                float fl = (float)Math.Sqrt(fx * fx + fy * fy + fz * fz);
                if (fl == 0) continue;
                fx /= fl; fy /= fl; fz /= fl;
                var verts = new[] { t.A, t.B, t.C };
                for (int i = 0; i < 3; i++)
                {
                    var v = verts[i];
                    float nl = (float)Math.Sqrt(v.Nx * v.Nx + v.Ny * v.Ny + v.Nz * v.Nz);
                    bool bad = nl < 0.5f || nl > 1.5f || float.IsNaN(nl);
                    if (!bad)
                    {
                        float dot = (v.Nx * fx + v.Ny * fy + v.Nz * fz) / nl;
                        bad = dot < 0.5f;
                    }
                    if (!bad) continue;
                    float[] a; string k = key(v, t);
                    float sx = fx, sy = fy, sz = fz;
                    if (sums.TryGetValue(k, out a))
                    {
                        float sl = (float)Math.Sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]);
                        if (sl > 0) { sx = a[0] / sl; sy = a[1] / sl; sz = a[2] / sl; }
                    }
                    var nv = v; nv.Nx = sx; nv.Ny = sy; nv.Nz = sz;
                    if (i == 0) t.A = nv; else if (i == 1) t.B = nv; else t.C = nv;
                }
            }
        }
        static bool IsWheelPart(Tri t)
        {
            string part = (t.PartName ?? "").Trim().ToLowerInvariant();
            if (part.Length == 0 || part.Contains("steering")) return false;
            return part.Contains("wheel") || part.Contains("tyre") || part.Contains("tire") || part.Contains("rim");
        }
        public static void ExportGlb(List<Tri> tris, string outPath, string name)
        {
            RepairNormals(tris);
            // agrupar por parte/material/textura: el conversor de autos necesita
            // nodos y materiales con nombre (wheel, paint, glass, lamp...)
            var groups = new Dictionary<string, List<Tri>>();
            var groupMat = new Dictionary<string, Tri>();
            foreach (var t in tris)
            {
                string wheelQuad = "";
                // Solo una parte real de rueda es rueda. El shader/material
                // tire tambien cubre interior, bajos y carroceria (Bora):
                // clasificarlo como wheel deformaba todo el auto.
                if (IsWheelPart(t))
                {
                    float qx = (t.A.X + t.B.X + t.C.X) / 3f, qy = (t.A.Y + t.B.Y + t.C.Y) / 3f;
                    wheelQuad = "|wheel_" + (qy >= 0 ? "f" : "r") + (qx >= 0 ? "r" : "l");
                }
                string lampQuad = "";
                string matLow = (t.MatName ?? "").ToLowerInvariant();
                if (matLow.Contains("lamp") || matLow.Contains("light") || matLow.Contains("farol")
                    || matLow.Contains("lanterna") || matLow.Contains("sinaleira") || matLow.Contains("pisca"))
                {
                    float cy = (t.A.Y + t.B.Y + t.C.Y) / 3f;
                    lampQuad = cy < -0.4f ? "|lamp_rear" : cy > 0.4f ? "|lamp_front" : "|lamp_mid";
                }
                string key = (t.PartName ?? "") + "|" + (t.MatName ?? "") + wheelQuad + lampQuad + "|"
                    + (t.Tex != null ? (t.Tex.Name ?? "tex") + "@" + t.Tex.GetHashCode() : "notex")
                    + "|" + t.TintR.ToString("0.00", Inv) + "," + t.TintG.ToString("0.00", Inv) + "," + t.TintB.ToString("0.00", Inv)
                    + "|" + (t.Transparent ? "blend" : "opaque");
                List<Tri> list;
                if (!groups.TryGetValue(key, out list)) { list = new List<Tri>(); groups[key] = list; groupMat[key] = t; }
                list.Add(t);
            }
            // Limite del juego: una geometria admite 65000 triangulos y 65000 vertices.
            // Partimos cada grupo grande en trozos de 16000 triangulos (<=48000 vertices
            // sin compartir), sin diezmar: la forma queda completa, en varias partes.
            {
                var chunked = new Dictionary<string, List<Tri>>();
                var chunkedMat = new Dictionary<string, Tri>();
                foreach (var kv0 in groups)
                {
                    int chunks = (kv0.Value.Count + 15999) / 16000;
                    for (int ci = 0; ci < chunks; ci++)
                    {
                        string ck = kv0.Key + "|chunk" + ci + "of" + chunks;
                        chunked[ck] = kv0.Value.GetRange(ci * 16000, Math.Min(16000, kv0.Value.Count - ci * 16000));
                        chunkedMat[ck] = groupMat[kv0.Key];
                    }
                }
                groups = chunked; groupMat = chunkedMat;
            }
            var bin = new MemoryStream();
            var bufferViews = new List<string>();
            var accessors = new List<string>();
            var images = new List<string>();
            var textures = new List<string>();
            var materials = new List<string>();
            var primitives = new List<string>();
            var nodeNames = new List<string>();
            var texIndexByImg = new Dictionary<TexImg, int>();
            Func<byte[], int, int> addView = (data, target) =>
            {
                while (bin.Length % 4 != 0) bin.WriteByte(0);
                long off = bin.Length;
                bin.Write(data, 0, data.Length);
                bufferViews.Add("{\"buffer\":0,\"byteOffset\":" + off + ",\"byteLength\":" + data.Length + (target > 0 ? ",\"target\":" + target : "") + "}");
                return bufferViews.Count - 1;
            };
            foreach (var kv in groups)
            {
                var list = kv.Value;
                var mat = groupMat[kv.Key];
                var vertMap = new Dictionary<VertKey, int>();
                var positions = new List<float>(); var normals = new List<float>(); var uvs = new List<float>();
                var indices = new List<uint>();
                float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue;
                float maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
                foreach (var t in list)
                {
                    var triIdx = new List<uint>();
                    foreach (var v in new[] { t.A, t.B, t.C })
                    {
                        // coords GTA (x der, y frente, z arriba) -> GLB del conversor
                        // (x der, y arriba, z frente). car-split lee el frente en +Z:
                        // con -Z giraba el auto 180 grados (147 dado vuelta en juego).
                        float gx = v.X, gy = v.Z, gz = v.Y;
                        float gnx = v.Nx, gny = v.Nz, gnz = v.Ny;
                        var key = new VertKey
                        {
                            X = (int)Math.Round(gx * 10000), Y = (int)Math.Round(gy * 10000), Z = (int)Math.Round(gz * 10000),
                            Nx = (int)Math.Round(gnx * 1000), Ny = (int)Math.Round(gny * 1000), Nz = (int)Math.Round(gnz * 1000),
                            U = (int)Math.Round(v.U * 10000), V = (int)Math.Round(v.V * 10000)
                        };
                        int idx;
                        if (!vertMap.TryGetValue(key, out idx))
                        {
                            idx = positions.Count / 3;
                            vertMap[key] = idx;
                            positions.Add(gx); positions.Add(gy); positions.Add(gz);
                            float nl = (float)Math.Sqrt(gnx * gnx + gny * gny + gnz * gnz);
                            if (nl == 0) { gny = 1; nl = 1; }
                            normals.Add(gnx / nl); normals.Add(gny / nl); normals.Add(gnz / nl);
                            uvs.Add(v.U); uvs.Add(v.V);
                            if (gx < minX) minX = gx; if (gx > maxX) maxX = gx;
                            if (gy < minY) minY = gy; if (gy > maxY) maxY = gy;
                            if (gz < minZ) minZ = gz; if (gz > maxZ) maxZ = gz;
                        }
                        triIdx.Add((uint)idx);
                    }
                    // la reflexion de ejes invierte el sentido del triangulo
                    indices.Add(triIdx[0]); indices.Add(triIdx[2]); indices.Add(triIdx[1]);
                }
                int posView = addView(FloatBytes(positions), 34962);
                int norView = addView(FloatBytes(normals), 34962);
                int uvView = addView(FloatBytes(uvs), 34962);
                int idxView = addView(UIntBytes(indices), 34963);
                int vcount = positions.Count / 3;
                accessors.Add("{\"bufferView\":" + posView + ",\"componentType\":5126,\"count\":" + vcount + ",\"type\":\"VEC3\",\"min\":[" + F3(minX) + "," + F3(minY) + "," + F3(minZ) + "],\"max\":[" + F3(maxX) + "," + F3(maxY) + "," + F3(maxZ) + "]}");
                int posAcc = accessors.Count - 1;
                accessors.Add("{\"bufferView\":" + norView + ",\"componentType\":5126,\"count\":" + vcount + ",\"type\":\"VEC3\"}");
                int norAcc = accessors.Count - 1;
                accessors.Add("{\"bufferView\":" + uvView + ",\"componentType\":5126,\"count\":" + vcount + ",\"type\":\"VEC2\"}");
                int uvAcc = accessors.Count - 1;
                accessors.Add("{\"bufferView\":" + idxView + ",\"componentType\":5125,\"count\":" + indices.Count + ",\"type\":\"SCALAR\"}");
                int idxAcc = accessors.Count - 1;
                // material
                string texPart = "";
                if (mat.Tex != null)
                {
                    int texIdx;
                    if (!texIndexByImg.TryGetValue(mat.Tex, out texIdx))
                    {
                        byte[] png = TexToPng(mat.Tex);
                        int imgView = addView(png, 0);
                        images.Add("{\"bufferView\":" + imgView + ",\"mimeType\":\"image/png\",\"name\":\"" + JsonEscape(mat.Tex.Name ?? "tex") + "\"}");
                        textures.Add("{\"source\":" + (images.Count - 1) + "}");
                        texIdx = textures.Count - 1;
                        texIndexByImg[mat.Tex] = texIdx;
                    }
                    texPart = ",\"baseColorTexture\":{\"index\":" + texIdx + "}";
                }
                string matName = GlbMatName(mat);
                materials.Add("{\"name\":\"" + JsonEscape(matName) + "\",\"pbrMetallicRoughness\":{\"baseColorFactor\":[" + F3(mat.TintR) + "," + F3(mat.TintG) + "," + F3(mat.TintB) + ",1],\"metallicFactor\":0.1,\"roughnessFactor\":0.6" + texPart + "},\"doubleSided\":true"
                    + (mat.Transparent ? ",\"alphaMode\":\"BLEND\"" : "") + "}");
                string nodeName = GlbNodeName(mat, list);
                int chunkPos = kv.Key.LastIndexOf("|chunk", StringComparison.Ordinal);
                if (chunkPos >= 0)
                {
                    string chunkInfo = kv.Key.Substring(chunkPos + 6);
                    if (!chunkInfo.EndsWith("of1")) nodeName += "_p" + chunkInfo.Split(new string[]{"of"}, StringSplitOptions.None)[0];
                }
                nodeNames.Add(nodeName);
                primitives.Add("{\"attributes\":{\"POSITION\":" + posAcc + ",\"NORMAL\":" + norAcc + ",\"TEXCOORD_0\":" + uvAcc + "},\"indices\":" + idxAcc + ",\"material\":" + (materials.Count - 1) + "}");
            }
            byte[] binBytes = bin.ToArray();
            var json = new StringBuilder();
            json.Append("{\"asset\":{\"version\":\"2.0\",\"generator\":\"Focus VI Mod Loader by FocusFV\"},");
            var nodeIdx = new List<string>(); var nodes = new List<string>(); var meshes = new List<string>();
            for (int i = 0; i < primitives.Count; i++)
            {
                nodeIdx.Add(i.ToString(Inv));
                nodes.Add("{\"mesh\":" + i + ",\"name\":\"" + JsonEscape(nodeNames[i]) + "\"}");
                meshes.Add("{\"name\":\"" + JsonEscape(nodeNames[i]) + "\",\"primitives\":[" + primitives[i] + "]}");
            }
            json.Append("\"scene\":0,\"scenes\":[{\"nodes\":[").Append(string.Join(",", nodeIdx.ToArray())).Append("]}],");
            json.Append("\"nodes\":[").Append(string.Join(",", nodes.ToArray())).Append("],");
            json.Append("\"meshes\":[").Append(string.Join(",", meshes.ToArray())).Append("],");
            json.Append("\"materials\":[").Append(string.Join(",", materials.ToArray())).Append("],");
            if (textures.Count > 0) json.Append("\"textures\":[").Append(string.Join(",", textures.ToArray())).Append("],");
            if (images.Count > 0) json.Append("\"images\":[").Append(string.Join(",", images.ToArray())).Append("],");
            json.Append("\"accessors\":[").Append(string.Join(",", accessors.ToArray())).Append("],");
            json.Append("\"bufferViews\":[").Append(string.Join(",", bufferViews.ToArray())).Append("],");
            json.Append("\"buffers\":[{\"byteLength\":").Append(binBytes.Length).Append("}]}");
            byte[] jsonBytes = Encoding.UTF8.GetBytes(json.ToString());
            int jsonPad = (4 - jsonBytes.Length % 4) % 4;
            int binPad = (4 - binBytes.Length % 4) % 4;
            using (var fs = new FileStream(outPath, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(0x46546C67u); bw.Write(2u);
                bw.Write((uint)(12 + 8 + jsonBytes.Length + jsonPad + 8 + binBytes.Length + binPad));
                bw.Write((uint)(jsonBytes.Length + jsonPad)); bw.Write(0x4E4F534Au);
                bw.Write(jsonBytes);
                for (int i = 0; i < jsonPad; i++) bw.Write((byte)' ');
                bw.Write((uint)(binBytes.Length + binPad)); bw.Write(0x004E4942u);
                bw.Write(binBytes);
                for (int i = 0; i < binPad; i++) bw.Write((byte)0);
            }
        }
        static string GlbMatName(Tri t)
        {
            string n = ((t.MatName ?? "") + " " + (t.PartName ?? "")).ToLowerInvariant();
            if (n.Contains("glass") || n.Contains("vehglass") || n.Contains("windscreen") || n.Contains("window")) return "glass";
            if (n.Contains("paint")) return "paint";
            if (IsWheelPart(t)) return "tire";
            if (n.Contains("tire") || n.Contains("tyre") || n.Contains("wheel") || n.Contains("rim")) return "trim";
            if (n.Contains("light") || n.Contains("lamp")) return "lamp";
            if (n.Contains("chrome")) return "chrome";
            if (n.Contains("interior") || n.Contains("leather") || n.Contains("fabric") || n.Contains("carpet")) return "interior";
            if (!string.IsNullOrEmpty(t.MatName)) return t.MatName;
            if (t.Transparent) return "glass";
            return "plastic";
        }
        static string GlbNodeName(Tri t, List<Tri> list)
        {
            string part = (t.PartName ?? "").Trim();
            string n = (part + " " + (t.MatName ?? "")).ToLowerInvariant();
            if (IsWheelPart(t))
            {
                // nombre de rueda con esquina segun el centro del grupo
                float cx = 0, cy = 0; int c = 0;
                foreach (var x in list) { cx += (x.A.X + x.B.X + x.C.X) / 3f; cy += (x.A.Y + x.B.Y + x.C.Y) / 3f; c++; }
                if (c > 0) { cx /= c; cy /= c; }
                return "wheel_" + (cy >= 0 ? "f" : "r") + (cx >= 0 ? "r" : "l");
            }
            if (n.Contains("lamp") || n.Contains("light") || n.Contains("farol")
                || n.Contains("lanterna") || n.Contains("sinaleira") || n.Contains("pisca"))
            {
                float cy = 0; int c = 0;
                foreach (var x in list) { cy += (x.A.Y + x.B.Y + x.C.Y) / 3f; c++; }
                if (c > 0) cy /= c;
                return cy < -0.4f ? "lamp_rear" : cy > 0.4f ? "lamp_front" : "lamp_mid";
            }
            if (part.Length > 0) return part;
            return GlbMatName(t);
        }
        static string F3(float f) { return f.ToString("0.####", Inv); }
        static string JsonEscape(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""); }
        static byte[] FloatBytes(List<float> list)
        {
            var bytes = new byte[list.Count * 4];
            for (int i = 0; i < list.Count; i++) BitConverter.GetBytes(list[i]).CopyTo(bytes, i * 4);
            return bytes;
        }
        static byte[] UIntBytes(List<uint> list)
        {
            var bytes = new byte[list.Count * 4];
            for (int i = 0; i < list.Count; i++) BitConverter.GetBytes(list[i]).CopyTo(bytes, i * 4);
            return bytes;
        }
        static byte[] TexToPng(TexImg tex)
        {
            using (var bmp = new Bitmap(tex.W, tex.H, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                var data = bmp.LockBits(new Rectangle(0, 0, tex.W, tex.H), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                var raw = new byte[tex.W * tex.H * 4];
                for (int i = 0; i < tex.W * tex.H; i++)
                {
                    raw[i * 4] = tex.Rgba[i * 4 + 2];
                    raw[i * 4 + 1] = tex.Rgba[i * 4 + 1];
                    raw[i * 4 + 2] = tex.Rgba[i * 4];
                    raw[i * 4 + 3] = tex.Rgba[i * 4 + 3];
                }
                System.Runtime.InteropServices.Marshal.Copy(raw, 0, data.Scan0, raw.Length);
                bmp.UnlockBits(data);
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    return ms.ToArray();
                }
            }
        }
    }
}
