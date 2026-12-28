using System;using System.Collections.Generic;using System.Diagnostics;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.IO;using System.IO.Compression;using System.Text;using System.Windows.Forms;using System.Reflection;using System.Text.RegularExpressions;using System.Globalization;using System.Runtime.InteropServices;using System.Web.Script.Serialization;using System.Net;using System.Security.Cryptography;
using FocusVI;
namespace ClancyModConverter{
 class ModInfo{public string Source,Game="Desconocido",Model="",Stage="",Preview,DisplayName="",SourceName="",PreviewNote="",ModelFile,ScanRoot="",PreviewKind="",Category="Vehículos",AddonName="",InstallKind="",PackageDir="",PackageName="",InstallNote="",VinylSlotId="rear",VinylPosition="Abajo",ClothingCharacter="Jason",ClothingType="Remera",ClothingDesignPath="",ClothingKey="",ClothingStore="",ClothingTex="",ClothingName="",ClothingSlotName="";public int ClothingSize=0;public int VinylScalePct=100;public List<string>Files=new List<string>();public List<string>TextureFiles=new List<string>();public long Bytes,SourceBytes,AnalyzeMs,ExtractMs;public bool ExtractCacheHit;}
 static class Core{
  public const string AppVersion="1.6.12";
  public const string UpdateRepo="FocusFV/Focus-VI-Mod-Loader";
  public class UpdateInfo{public string Version="",Tag="",AssetName="",DownloadUrl="",Sha256="",Notes="";public long Size=0;}
  static int[] VersionParts(string v){
   var parts=new List<int>();
   foreach(var x in Regex.Split((v??"").Trim().TrimStart('v','V'),"[^0-9]+")){
    int n;if(int.TryParse(x,out n))parts.Add(n);}
   while(parts.Count<3)parts.Add(0);
   return parts.ToArray();}
  static int CompareVersions(string a,string b){
   int[] x=VersionParts(a),y=VersionParts(b);
   for(int i=0;i<Math.Max(x.Length,y.Length);i++){
    int xv=i<x.Length?x[i]:0,yv=i<y.Length?y[i]:0;
    if(xv!=yv)return xv.CompareTo(yv);}
   return 0;}
  // Actualizador: repo publico de GitHub, sin token ni credenciales en el exe.
  // Solo lee el ultimo release; descargar/instalar siempre lo confirma el usuario.
  public static UpdateInfo CheckForUpdate(){
   try{ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;}catch{}
   string url="https://api.github.com/repos/"+UpdateRepo+"/releases/latest";
   string json;
   try{
    using(var wc=new WebClient()){
     wc.Headers[HttpRequestHeader.UserAgent]="FocusVI-Mod-Loader/"+AppVersion;
     wc.Headers[HttpRequestHeader.Accept]="application/vnd.github+json";
     json=wc.DownloadString(url);}}
   catch(WebException ex){
    var resp=ex.Response as HttpWebResponse;
    if(resp!=null&&(int)resp.StatusCode==404)
     throw new Exception("Todavía no hay un release público en GitHub ("+UpdateRepo+"). Cuando se publique el primero, el actualizador lo va a encontrar solo.");
    throw new Exception("No pude consultar GitHub para buscar actualizaciones: "+ex.Message);}
   var ser=new JavaScriptSerializer();ser.MaxJsonLength=int.MaxValue;
   var root=ser.DeserializeObject(json) as Dictionary<string,object>;
   if(root==null)throw new Exception("GitHub respondió algo que no pude leer; no se actualizó nada.");
   string tag="";object tv;if(root.TryGetValue("tag_name",out tv)&&tv!=null)tag=tv.ToString();
   string version=tag.Trim().TrimStart('v','V');
   if(version.Length==0)throw new Exception("El último release de GitHub no trae versión; no se actualizó nada.");
   if(CompareVersions(version,AppVersion)<=0)return null;
   object av;var assets=root.TryGetValue("assets",out av)?av as object[]:null;
   UpdateInfo best=null;int bestScore=-1;
   if(assets!=null)foreach(var ao in assets){
    var a=ao as Dictionary<string,object>;if(a==null)continue;
    string name="",dl="",digest="";long size=0;object v;
    if(a.TryGetValue("name",out v)&&v!=null)name=v.ToString();
    if(a.TryGetValue("browser_download_url",out v)&&v!=null)dl=v.ToString();
    if(a.TryGetValue("digest",out v)&&v!=null)digest=v.ToString();
    if(a.TryGetValue("size",out v)&&v!=null)long.TryParse(v.ToString(),out size);
    string low=name.ToLowerInvariant();int score=-1;
    if(low.EndsWith(".zip")&&low.Contains("focus"))score=4;
    else if(low.EndsWith(".zip"))score=3;
    else if(low.EndsWith(".exe")&&low.Contains("focus"))score=2;
    else if(low.EndsWith(".exe"))score=1;
    if(score>bestScore&&dl.StartsWith("https://",StringComparison.OrdinalIgnoreCase)){
     bestScore=score;
     best=new UpdateInfo{Version=version,Tag=tag,AssetName=name,DownloadUrl=dl,Size=size,
      Sha256=digest.StartsWith("sha256:",StringComparison.OrdinalIgnoreCase)?digest.Substring(7).Trim().ToLowerInvariant():""};}}
   if(best==null)throw new Exception("Hay una versión "+version+" en GitHub, pero el release no trae un .zip/.exe descargable. No se actualizó nada.");
   object bv;if(root.TryGetValue("body",out bv)&&bv!=null)best.Notes=bv.ToString();
   return best;}
  static string Sha256File(string path){
   using(var sha=SHA256.Create())using(var fs=File.OpenRead(path)){
    byte[] h=sha.ComputeHash(fs);var sb=new StringBuilder();
    foreach(byte b in h)sb.Append(b.ToString("x2"));return sb.ToString();}}
  // Descarga, verifica tamano/SHA256 si GitHub lo publica, y deja un ayudante
  // temporal que espera a que esta ventana cierre, reemplaza el exe y reabre.
  // No toca mods, runner ni configuracion.
  public static string DownloadAndApplyUpdate(UpdateInfo info,Action<string>log){
   if(info==null)throw new Exception("No hay actualización para instalar.");
   try{ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;}catch{}
   string updateDir=Path.Combine(AppRoot,"update");
   try{if(Directory.Exists(updateDir))Directory.Delete(updateDir,true);}catch{}
   Directory.CreateDirectory(updateDir);
   string assetPath=Path.Combine(updateDir,Path.GetFileName(info.AssetName));
   ReportProgress("Descargando la actualización "+info.Version+"…",-1);
   if(log!=null)log("Descargando "+info.AssetName+" desde GitHub…");
   using(var wc=new WebClient()){
    wc.Headers[HttpRequestHeader.UserAgent]="FocusVI-Mod-Loader/"+AppVersion;
    wc.DownloadFile(info.DownloadUrl,assetPath);}
   long got=new FileInfo(assetPath).Length;
   if(info.Size>0&&got!=info.Size)throw new Exception("La descarga quedó incompleta ("+got+" de "+info.Size+" bytes); no se actualizó nada.");
   if(info.Sha256.Length==64){
    string sha=Sha256File(assetPath);
    if(!sha.Equals(info.Sha256,StringComparison.OrdinalIgnoreCase))
     throw new Exception("La descarga no coincide con el SHA256 publicado en GitHub; no se actualizó nada.");}
   string newExe=Path.Combine(updateDir,"FocusVI-new.exe");
   if(assetPath.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))File.Copy(assetPath,newExe,true);
   else{
    string extractDir=Path.Combine(updateDir,"extract");Directory.CreateDirectory(extractDir);
    using(var zip=ZipFile.OpenRead(assetPath)){
     foreach(var entry in zip.Entries){
      if(entry.Name.Length==0)continue;
      string dest=Path.GetFullPath(Path.Combine(extractDir,entry.FullName.Replace('/',Path.DirectorySeparatorChar)));
      if(!dest.StartsWith(Path.GetFullPath(extractDir),StringComparison.OrdinalIgnoreCase))continue;
      Directory.CreateDirectory(Path.GetDirectoryName(dest));entry.ExtractToFile(dest,true);}}
    string found=null;long best=-1;
    foreach(var f in Directory.GetFiles(extractDir,"*.exe",SearchOption.AllDirectories)){
     long len=new FileInfo(f).Length;string fn=Path.GetFileName(f).ToLowerInvariant();
     long score=len+(fn.Contains("focus")?1000000000L:0);
     if(score>best){best=score;found=f;}}
    if(found==null)throw new Exception("El paquete de actualización no trae el programa (.exe); no se actualizó nada.");
    File.Copy(found,newExe,true);}
   string current=Assembly.GetExecutingAssembly().Location;
   if(current==null||current.Length==0||!File.Exists(current))
    throw new Exception("No pude ubicar el programa actual para reemplazarlo; no se actualizó nada.");
   string helper=Path.Combine(updateDir,"apply-update.cmd");
   int pid=Process.GetCurrentProcess().Id;
   string cmd="@echo off\r\n"
    +"cd /d %TEMP%\r\n"
    +":wait\r\n"
    +"tasklist /FI \"PID eq "+pid+"\" 2>nul | find \""+pid+"\" >nul\r\n"
    +"if not errorlevel 1 (timeout /t 1 /nobreak >nul & goto wait)\r\n"
    +"copy /Y \""+newExe+"\" \""+current+"\" >nul\r\n"
    +"start \"\" \""+current+"\"\r\n"
    +"timeout /t 2 /nobreak >nul\r\n"
    +"rmdir /S /Q \""+updateDir+"\" >nul 2>nul\r\n";
   File.WriteAllText(helper,cmd,new UTF8Encoding(false));
   Process.Start(new ProcessStartInfo{FileName=helper,UseShellExecute=true,WindowStyle=ProcessWindowStyle.Hidden,CreateNoWindow=true});
   return "Actualización "+info.Version+" descargada y verificada. La ventana se cierra, se reemplaza el programa y se reabre solo. Tus mods y tu configuración no se tocan.";}
  public static string AppRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FocusVIModLoader");
  public static string WorkRoot=Path.Combine(AppRoot,"work");
  public static string CacheDir=Path.Combine(AppRoot,"cache");
  public static string ConfigPath=Path.Combine(AppRoot,"config.txt");
  public static string ConvertedDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),@"FocusVI Mod Loader\convertidos");
  public static string ModsDir=DetectModsDir();
  public static string DetectModsDir(){
   string[] configs={ConfigPath};
   foreach(var cfg in configs){try{if(File.Exists(cfg)){string p=File.ReadAllText(cfg).Trim();if(p.Length>0&&Directory.Exists(p))return p;}}catch{}}
   string profile=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    // Cualquier runner de GTA VI: Clancy, Victory, Vodka o el que sea.
    string[] runnerHints={"clancy","victory","vodka","larp","lmb","bogdy","darner","sixm","gta","vice"};
    foreach(string parent in new[]{"Downloads","Desktop","Documents"}){
     try{string baseDir=Path.Combine(profile,parent);if(!Directory.Exists(baseDir))continue;
      foreach(var d in Directory.GetDirectories(baseDir)){
       string n=Path.GetFileName(d).ToLower();bool hint=false;
       foreach(var h in runnerHints)if(n.Contains(h))hint=true;
       string m=Path.Combine(d,"mods");if(hint&&Directory.Exists(m))return m;}}catch{}}
    // Generico: cualquier carpeta con mods\loose ya armado
    foreach(string parent in new[]{"Downloads","Desktop","Documents"}){
     try{string baseDir=Path.Combine(profile,parent);if(!Directory.Exists(baseDir))continue;
      foreach(var d in Directory.GetDirectories(baseDir)){
       string m=Path.Combine(d,"mods");
       if(Directory.Exists(Path.Combine(m,"loose")))return m;}}catch{}}
    return "";}
  public static string RunnerRoot{get{try{return ModsDir.Length>0?Directory.GetParent(ModsDir).FullName:"";}catch{return ModsDir;}}}
  public static bool RunnerReady{get{return ModsDir.Length>0&&Directory.Exists(ModsDir);}}
  // Nombre legible del runner en uso, desde su carpeta (Clancy-1.8.0 -> Clancy)
  public static string RunnerNameForRoot(string root){
   if(root==null||root.Trim().Length==0)return "tu runner";
   string folder=Path.GetFileName(root.TrimEnd('\\'));
   var hay=new StringBuilder();hay.Append(folder.ToLower());hay.Append(" ");
   try{foreach(var f in Directory.GetFiles(root))hay.Append(Path.GetFileName(f).ToLower()).Append(" ");}catch{}
   try{string bin=Path.Combine(root,"bin");if(Directory.Exists(bin))foreach(var f in Directory.GetFiles(bin))hay.Append(Path.GetFileName(f).ToLower()).Append(" ");}catch{}
   try{string ini=Path.Combine(root,"launcher.ini");if(File.Exists(ini)){string t=File.ReadAllText(ini);if(t.Length>65536)t=t.Substring(0,65536);hay.Append(t.ToLower());}}catch{}
   string low=hay.ToString();
   if(low.Contains("bogdy"))return "VIctory Bogdy";
   if(low.Contains("victory"))return "VIctory";
   if(low.Contains("clancy"))return "Clancy";
   if(low.Contains("vodka"))return "Vodka";
   if(Regex.IsMatch(low,@"(^|[^a-z0-9])lmb([^a-z0-9]|$)"))return "LMB";
   if(low.Contains("darner"))return "Darner";
   if(low.Contains("larp"))return "larp";
   if(low.Contains("sixm"))return "SixM";
   string n=Regex.Replace(folder,@"[-_ ]?v?\d+(\.\d+)+.*$","");
   n=Regex.Replace(n,@"[-_ ](win64|windows|x64|amd64|launcher|runner).*$","",RegexOptions.IgnoreCase);
   n=n.Replace("-"," ").Replace("_"," ").Trim();
   if(n.Length==0)return "tu runner";
   return char.ToUpper(n[0])+n.Substring(1);}
  public static string RunnerName{get{return RunnerReady?RunnerNameForRoot(RunnerRoot):"";}}
  public static bool SuppressWizard=false;
  public static string FirstRunDonePath=Path.Combine(AppRoot,"first-run-done.txt");
  // Trainer instalado en el runner (para spawnear addons). Sin inventar: solo si el archivo está.
  public static string TrainerName{get{
   if(!RunnerReady)return "";
   try{
    foreach(var f in Directory.GetFiles(ModsDir)){
     string n=Path.GetFileName(f).ToLower();
     if(n.StartsWith("menyoo")&&n.EndsWith(".dll"))return "Menyoo";
     if(n.StartsWith("kerosene")&&n.EndsWith(".dll"))return "Kerosene";}
    if(Directory.Exists(Path.Combine(ModsDir,"menyooStuff")))return "Menyoo";
   }catch{}
   return "";}}
  // Loader loose: vicerpf_mods.dll en mods + carpeta mods\loose. Sin tocar levels.rpf.
  public static bool LooseDllPresent{get{return RunnerReady&&File.Exists(Path.Combine(ModsDir,"vicerpf_mods.dll"));}}
  public static bool LooseDirPresent{get{return RunnerReady&&Directory.Exists(Path.Combine(ModsDir,"loose"));}}
  public static bool LooseReady{get{return LooseDllPresent&&LooseDirPresent;}}
  public static string InstallLooseLoader(){
   if(!RunnerReady)return "Primero elegí la carpeta del runner.";
   try{
    Directory.CreateDirectory(Path.Combine(ModsDir,"loose"));
    string dll=Path.Combine(ModsDir,"vicerpf_mods.dll");
    if(!File.Exists(dll)){
     var rs=Assembly.GetExecutingAssembly().GetManifestResourceStream("vicerpf_mods.dll.gz");
     if(rs==null)return "No pude instalar el loader: falta el componente en el programa. No se instaló nada.";
     using(rs)
     using(var gz=new System.IO.Compression.GZipStream(rs,System.IO.Compression.CompressionMode.Decompress))
     using(var fs=new FileStream(dll,FileMode.CreateNew,FileAccess.Write))gz.CopyTo(fs);}
    return "Loader loose listo en "+ModsDir+" (vicerpf_mods.dll + carpeta loose). No se instaló nada.";
   }catch(Exception ex){return "No pude instalar el loader loose: "+ex.Message;}}
  public static string GameDirOverride="";
  public static string MapPointOverride="0,0,50";
  public static string GameDir{get{if(GameDirOverride.Length>0)return GameDirOverride;
   try{
    string ini=Path.Combine(RunnerRoot,"launcher.ini");
    if(File.Exists(ini))foreach(var line in File.ReadAllLines(ini)){
     string t=line.Trim();
     if(t.StartsWith("game_dir")){int eq=t.IndexOf('=');if(eq>0)return t.Substring(eq+1).Trim();}}
   }catch{}
   return "";}}
  public static string Sanitize(string n){var sb=new StringBuilder();foreach(char c in (n??"mod").Trim()){if(char.IsLetterOrDigit(c)||c=='-'||c=='_')sb.Append(char.ToLower(c));else if(c==' ')sb.Append('-');}string s=sb.ToString().Trim('-');return s.Length==0?"mod":s;}
  public static long LastExtractMs;public static bool LastExtractCacheHit;
  public static Action<string> StageHook;public static Func<bool> CancelHook;
  // Progreso visible de conversion/instalacion: etapa + porcentaje (-1 = marquee).
  public static Action<string,int> ProgressHook;public static string CurrentStage="";
  public static void ReportStage(string x){CurrentStage=x;try{if(StageHook!=null)StageHook(x);}catch{}}
  public static void ReportProgress(string stage,int pct){CurrentStage=stage;try{if(StageHook!=null)StageHook(stage);}catch{}try{if(ProgressHook!=null)ProgressHook(stage,pct);}catch{}}
  public static void CheckCancel(){if(CancelHook!=null&&CancelHook())throw new OperationCanceledException("Carga cancelada.");}
  static bool IsUnder(string path,string root){
   try{string p=Path.GetFullPath(path).TrimEnd('\\')+"\\";string r=Path.GetFullPath(root).TrimEnd('\\')+"\\";
    return p.StartsWith(r,StringComparison.OrdinalIgnoreCase);}catch{return false;}}
  static long DeleteOwnTree(string path){
   long freed=0;try{
    if(File.Exists(path)){freed=new FileInfo(path).Length;File.SetAttributes(path,FileAttributes.Normal);File.Delete(path);
     return File.Exists(path)?0:freed;}
    if(!Directory.Exists(path))return 0;
    foreach(var f in Directory.GetFiles(path,"*",SearchOption.AllDirectories)){
     try{freed+=new FileInfo(f).Length;File.SetAttributes(f,FileAttributes.Normal);}catch{}}
    foreach(var d in Directory.GetDirectories(path,"*",SearchOption.AllDirectories)){
     try{File.SetAttributes(d,FileAttributes.Normal);}catch{}}
    try{File.SetAttributes(path,FileAttributes.Normal);}catch{}
    Directory.Delete(path,true);
    return Directory.Exists(path)?0:freed;}catch{return 0;}}
  // Limpieza automatica de temporales PROPIOS: staging, copias .focusvi-new,
  // respaldos de fusion y extracciones viejas. Nunca toca mods instalados,
  // loose, paquetes, saves ni archivos del usuario. Si hay fusion pendiente,
  // conserva exactamente su staging/respaldo para poder reanudar.
  public static long CleanupOwnTemporaries(string keepStage){
   long freed=0;string pendingStage="",pendingBackup="";
   // Ojo: TryGetValue deja el out en null si la clave falta. Sin normalizar,
   // pendingStage.Length explotaba y la limpieza entera se abortaba en
   // silencio cuando NO habia fusion/borrado pendiente (el caso normal).
   try{var j=ReadPendingMerge();string v;
    if(j.TryGetValue("staging",out v)&&v!=null)pendingStage=v;
    if(j.TryGetValue("backup",out v)&&v!=null)pendingBackup=v;}catch{}
   try{var jd=ReadPendingDelete();string v;
    if(pendingStage.Length==0&&jd.TryGetValue("staging",out v)&&v!=null)pendingStage=v;
    if(pendingBackup.Length==0&&jd.TryGetValue("backup",out v)&&v!=null)pendingBackup=v;}catch{}
   try{
    if(Directory.Exists(WorkRoot)){
     foreach(var d in Directory.GetDirectories(WorkRoot)){
      string dn=Path.GetFileName(d);
      if(dn.Equals("_extract",StringComparison.OrdinalIgnoreCase)){
       foreach(var ex in Directory.GetDirectories(d)){
        if(keepStage!=null&&keepStage.Length>0&&IsUnder(keepStage,ex))continue;
        if(pendingStage.Length>0&&IsUnder(pendingStage,ex))continue;
        // Solo extracciones de la app (marcador propio o carpeta hash).
        if(File.Exists(Path.Combine(ex,".focusvi-done"))||Regex.IsMatch(Path.GetFileName(ex),@"-[0-9]+$"))freed+=DeleteOwnTree(ex);}
       continue;}
      if(keepStage!=null&&keepStage.Length>0&&string.Equals(Path.GetFullPath(d),Path.GetFullPath(keepStage),StringComparison.OrdinalIgnoreCase)){
       // Etapa actual: fuera subcarpetas pesadas; quedan INFORME/meta/preview chicos.
       foreach(var sub in Directory.GetDirectories(d)){
        if(pendingStage.Length>0&&IsUnder(pendingStage,sub))continue;
        freed+=DeleteOwnTree(sub);}
       foreach(var f in Directory.GetFiles(d)){
        string fn=Path.GetFileName(f).ToLower();
        if(fn=="informe.txt"||fn=="focusvi-meta.txt"||fn.StartsWith("focusvi-preview."))continue;
        try{if(new FileInfo(f).Length>1048576)freed+=DeleteOwnTree(f);}catch{}}
       continue;}
      if(pendingStage.Length>0&&IsUnder(pendingStage,d))continue;
      freed+=DeleteOwnTree(d);}
     foreach(var f in Directory.GetFiles(WorkRoot,"*.focusvi-new",SearchOption.AllDirectories))freed+=DeleteOwnTree(f);}
   }catch{}
   try{
    if(RunnerReady){
     string backups=Path.Combine(ModsDir,"vicerpf","backups-focusvi");
     if(Directory.Exists(backups))foreach(var d in Directory.GetDirectories(backups)){
      if(pendingBackup.Length>0&&string.Equals(Path.GetFullPath(d),Path.GetFullPath(pendingBackup),StringComparison.OrdinalIgnoreCase))continue;
      if(Regex.IsMatch(Path.GetFileName(d),@"^\d{14}"))freed+=DeleteOwnTree(d);}
     string rpf=Path.Combine(ModsDir,"rpf");
     if(Directory.Exists(rpf))foreach(var f in Directory.GetFiles(rpf,"*.focusvi-new",SearchOption.AllDirectories))freed+=DeleteOwnTree(f);
     foreach(var f in Directory.GetFiles(ModsDir,"mods.json.bak-focusvi-*"))freed+=DeleteOwnTree(f);
     string vic=Path.Combine(ModsDir,"vicerpf");
     if(Directory.Exists(vic))foreach(var f in Directory.GetFiles(vic,"*.bak-focusvi-*"))freed+=DeleteOwnTree(f);}
   }catch{}
   return freed;}
  static string ExtractArchive(string src){
   var sw=Stopwatch.StartNew();LastExtractCacheHit=false;
   string key=src;
   try{var fi=new FileInfo(src);key=src+"|"+fi.Length+"|"+fi.LastWriteTimeUtc.Ticks;}catch{}
   string dir=Path.Combine(WorkRoot,"_extract",Sanitize(Path.GetFileNameWithoutExtension(src))+"-"+Math.Abs(key.GetHashCode()));
   try{
    if(File.Exists(Path.Combine(dir,".focusvi-done"))){LastExtractMs=sw.ElapsedMilliseconds;LastExtractCacheHit=true;return dir;}
    Directory.CreateDirectory(dir);
    bool ok=false;
    if(src.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)||src.EndsWith(".oiv",StringComparison.OrdinalIgnoreCase)){
     try{
      using(var zip=ZipFile.OpenRead(src)){
       int done=0;
       foreach(var entry in zip.Entries){
        CheckCancel();
        if(entry.Name.Length==0)continue;
        string dest=Path.GetFullPath(Path.Combine(dir,entry.FullName.Replace('/',Path.DirectorySeparatorChar)));
        if(!dest.StartsWith(Path.GetFullPath(dir),StringComparison.OrdinalIgnoreCase))continue;
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        entry.ExtractToFile(dest,true);
        done++;if(done%8==1)ReportStage("Extrayendo el mod… "+done+" archivos");
       }}
      ok=true;
     }catch(OperationCanceledException){throw;}
     catch{try{ok=ArchiveExtract.Extract(src,dir);}catch(OperationCanceledException){throw;}catch{}}
    }else{
     // RAR/7z con lector embebido: no depende de WinRAR ni 7-Zip instalados
     try{ok=ArchiveExtract.Extract(src,dir);}catch(OperationCanceledException){throw;}catch{ok=false;}
     if(!ok){
      string unrar=@"C:\Program Files\WinRAR\UnRAR.exe";
      string seven=@"C:\Program Files\7-Zip\7z.exe";
      ProcessStartInfo psi=null;
      if(File.Exists(seven))psi=new ProcessStartInfo(seven,"x -y -o\""+dir+"\" \""+src+"\"");
      else if(File.Exists(unrar))psi=new ProcessStartInfo(unrar,"x -o+ -y \""+src+"\" \""+dir+"\\\"");
      if(psi!=null){psi.UseShellExecute=false;psi.CreateNoWindow=true;psi.RedirectStandardOutput=true;psi.RedirectStandardError=true;
       var pr=Process.Start(psi);pr.StandardOutput.ReadToEnd();pr.StandardError.ReadToEnd();pr.WaitForExit();
       ok=Directory.GetFiles(dir,"*",SearchOption.AllDirectories).Length>0;}
     }
    }
    LastExtractMs=sw.ElapsedMilliseconds;
    if(!ok)return null;
    try{File.WriteAllText(Path.Combine(dir,".focusvi-done"),src);}catch{}
    return dir;
   }catch(OperationCanceledException){LastExtractMs=sw.ElapsedMilliseconds;throw;}
   catch{LastExtractMs=sw.ElapsedMilliseconds;return null;}}
  public static bool IsArchive(string f){return f.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".rar",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".7z",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".oiv",StringComparison.OrdinalIgnoreCase);}
  public static bool IsRealPhotoName(string f){
   string n=f.ToLower();
   foreach(string bad in new[]{"template","livery","paintjob","texture","textura","uvmap","uv_map","icon","logo","badge","emblem","decal"})
    if(n.Contains(bad))return false;
   return n.EndsWith(".jpg")||n.EndsWith(".jpeg")||n.EndsWith(".png")||n.EndsWith(".bmp");}
  static int PreviewScore(string f){
   if(!IsRealPhotoName(f))return -9999;
   string n=f.ToLower();int s=0;
   if(n.EndsWith(".jpg")||n.EndsWith(".jpeg"))s+=40;
   if(n.Contains("preview")||n.Contains("screenshot")||n.Contains("screen")||n.Contains("photo")||n.Contains("foto"))s+=50;
   try{long len=new FileInfo(f).Length;if(len>20000)s+=20;if(len>200000)s+=10;}catch{}
   return s;}
  public static ModInfo Analyze(string src){
   var sw=Stopwatch.StartNew();
   var m=new ModInfo{Source=src};var names=new List<string>();var full=new List<string>();
   m.SourceName=Directory.Exists(src)?new DirectoryInfo(src.TrimEnd('\\')).Name:Path.GetFileName(src);
   if(File.Exists(src))m.SourceBytes=new FileInfo(src).Length;
   string scan=src;
   CheckCancel();
   if(File.Exists(src)&&IsArchive(src)){ReportStage("Extrayendo el mod…");string ex=ExtractArchive(src);if(ex!=null)scan=ex;}
   else if(Directory.Exists(src)){
    var all=Directory.GetFiles(src,"*",SearchOption.AllDirectories);
    bool hasMod=false;string arch=null;
    foreach(var f in all){string l=f.ToLower();
     if(l.EndsWith(".yft")||l.EndsWith(".dff")||l.EndsWith(".wft")||l.EndsWith(".zft")||l.EndsWith(".glb")||l.EndsWith(".kn5")||l.EndsWith(".jbeam")||l.EndsWith(".obj")||l.EndsWith(".dae")||l.EndsWith(".fbx"))hasMod=true;
     if(arch==null&&IsArchive(f))arch=f;}
    if(!hasMod&&arch!=null){string ex=ExtractArchive(arch);if(ex!=null)scan=ex;}}
   m.ExtractMs=LastExtractMs;m.ExtractCacheHit=LastExtractCacheHit;
   CheckCancel();ReportStage("Detectando el juego y buscando el modelo…");
   m.ScanRoot=scan;
   int bestScore=-9999;
   if(Directory.Exists(scan)){
    foreach(var f in Directory.GetFiles(scan,"*",SearchOption.AllDirectories)){
     string rel=f.Substring(scan.Length).TrimStart('\\');
     if(rel==".focusvi-done")continue;
     names.Add(rel);full.Add(f);m.Bytes+=new FileInfo(f).Length;
     string lf=f.ToLower();
     if(lf.EndsWith(".png")||lf.EndsWith(".jpg")||lf.EndsWith(".jpeg")||lf.EndsWith(".bmp")){
      int sc=PreviewScore(f);
      if(sc>bestScore&&sc>-9999){bestScore=sc;m.Preview=f;}
      else if(sc<=-9999&&(lf.Contains("template")||lf.Contains("livery")))m.PreviewNote="Solo trae plantilla de pintura ("+Path.GetFileName(f)+"), no una foto del auto.";}}}
   else if(File.Exists(src)){names.Add(Path.GetFileName(src));full.Add(src);m.Bytes=new FileInfo(src).Length;
    if(IsRealPhotoName(src))m.Preview=src;}
   if(m.SourceBytes==0)m.SourceBytes=m.Bytes;
   m.Files=names;
   Func<string,bool>has=ext=>names.Exists(n=>n.EndsWith(ext,StringComparison.OrdinalIgnoreCase));
   Func<string,bool>hasName=n=>names.Exists(x=>Path.GetFileName(x).Equals(n,StringComparison.OrdinalIgnoreCase));
   bool beam=has(".jbeam")||(has(".dae")&&(hasName("info.json")||names.Exists(n=>n.ToLower().Contains("vehicles\\"))));
   string allLower=string.Join(" ",names.ToArray()).ToLower();
   bool looksClothing=has(".ydd")||has(".ymt")||allLower.Contains("uppr_")||allLower.Contains("lowr_")||allLower.Contains("feet_")||allLower.Contains("head_")||allLower.Contains("accs_")||allLower.Contains("hair_")||allLower.Contains("berd_")||allLower.Contains("task_")||allLower.Contains("teef_");
   if(hasName("vicerpf-mod.json"))m.Game="Paquete GTA VI (vicerpf)";
   else if(has(".ymap")||has(".ytyp"))m.Game="GTA V (mapa .ymap/.ytyp)";
   else if(looksClothing)m.Game="GTA V (ropa/ped .ydd)";
   else if(has(".zft"))m.Game="GTA VI (.zft listo)";
   else if(has(".yft")||has(".ytd")||has(".ydr"))m.Game="GTA V (.yft/.ytd)";
   else if(has(".kn5")||hasName("ui_car.json"))m.Game="Assetto Corsa (.kn5)";
   else if(beam)m.Game="BeamNG.drive (.dae/.jbeam)";
   else if(has(".wft")||has(".wtd"))m.Game="GTA IV (.wft/.wtd)";
   else if(has(".dff")||has(".txd"))m.Game="GTA San Andreas (.dff/.txd)";
   else if(has(".glb")||has(".gltf"))m.Game="Modelo 3D genérico (glTF/GLB)";
   else if(has(".obj"))m.Game="Modelo 3D genérico (.obj)";
   else if(has(".fbx"))m.Game="Modelo 3D genérico (.fbx)";
   else if(has(".dae"))m.Game="Modelo 3D genérico (.dae)";
   else if(has(".blend"))m.Game="Blender (.blend, solo detección)";
   // modelo para preview 3D / conversión (preferir base sin _hi: más rápido, misma forma)
   string[] prefExts=looksClothing?new[]{".ydr",".glb",".gltf",".obj",".dae",".fbx"}:new[]{".yft",".ydr",".kn5",".wft",".dff",".glb",".gltf",".obj",".dae",".fbx"};
   foreach(string ext in prefExts){
    string best=null;long bestLen=-1;
    foreach(var f in full){
     if(!f.EndsWith(ext,StringComparison.OrdinalIgnoreCase))continue;
     string fn=Path.GetFileNameWithoutExtension(f);
     if(ext==".yft"&&fn.EndsWith("_hi",StringComparison.OrdinalIgnoreCase)){if(best==null)best=f;continue;}
     long len=0;try{len=new FileInfo(f).Length;}catch{}
     if(ext==".kn5"){
      string lf2=fn.ToLower();
      if(lf2.Contains("collider")||lf2.Contains("_lod")||lf2=="lod"||lf2.Contains("physics"))continue;
      if(len>bestLen){bestLen=len;best=f;}}
     else if(ext==".dae"||ext==".wft"||ext==".dff"){if(len>bestLen){bestLen=len;best=f;}}
     else{best=f;break;}}
    if(best!=null){m.ModelFile=best;break;}}
   if(m.ModelFile!=null&&(m.ModelFile.EndsWith(".dff",StringComparison.OrdinalIgnoreCase)||m.ModelFile.EndsWith(".wft",StringComparison.OrdinalIgnoreCase))){
    string modelDir2=Path.GetDirectoryName(m.ModelFile);
    string texExt=m.ModelFile.EndsWith(".dff",StringComparison.OrdinalIgnoreCase)?".txd":".wtd";
    foreach(var f in full)
     if(f.EndsWith(texExt,StringComparison.OrdinalIgnoreCase))
      m.TextureFiles.Add(f);
    m.TextureFiles.Sort((a,b)=>Path.GetDirectoryName(b).Equals(modelDir2,StringComparison.OrdinalIgnoreCase).CompareTo(Path.GetDirectoryName(a).Equals(modelDir2,StringComparison.OrdinalIgnoreCase)));}
   if(looksClothing){foreach(var f in full)if(f.EndsWith(".ytd",StringComparison.OrdinalIgnoreCase))m.TextureFiles.Add(f);}
   if(m.ModelFile!=null&&(m.ModelFile.EndsWith(".yft",StringComparison.OrdinalIgnoreCase)||m.ModelFile.EndsWith(".ydr",StringComparison.OrdinalIgnoreCase))){
    string baseName=Path.GetFileNameWithoutExtension(m.ModelFile).Replace("_hi","");
    string modelDir=Path.GetDirectoryName(m.ModelFile);
    foreach(var f in full){
     string lf4=f.ToLower();
     if(lf4.EndsWith(".ytd")||lf4.EndsWith(".dds")||lf4.EndsWith(".png")||lf4.EndsWith(".jpg")||lf4.EndsWith(".jpeg"))
      m.TextureFiles.Add(f);}
    m.TextureFiles.Sort((a,b)=>{
     bool aBase=Path.GetFileNameWithoutExtension(a).Equals(baseName,StringComparison.OrdinalIgnoreCase);
     bool bBase=Path.GetFileNameWithoutExtension(b).Equals(baseName,StringComparison.OrdinalIgnoreCase);
     int c=bBase.CompareTo(aBase);
     if(c!=0)return c;
     bool aDir=Path.GetDirectoryName(a)==modelDir;
     bool bDir=Path.GetDirectoryName(b)==modelDir;
     return bDir.CompareTo(aDir);});}
   if(m.ModelFile!=null&&m.ModelFile.EndsWith(".dae",StringComparison.OrdinalIgnoreCase)){
    foreach(var f in full){
     string lf3=f.ToLower();
     if(lf3.EndsWith(".dds")||lf3.EndsWith("materials.json")||lf3.EndsWith(".materials.json"))m.TextureFiles.Add(f);}}
   if(m.ModelFile!=null&&m.ModelFile.EndsWith(".kn5",StringComparison.OrdinalIgnoreCase)){
    m.TextureFiles.Add(m.ModelFile+" (texturas embebidas)");}
   // nombre del modelo (desde el archivo elegido: nunca "collider")
   if(m.ModelFile!=null)m.Model=Path.GetFileNameWithoutExtension(m.ModelFile);if(m.Model.EndsWith("_hi",StringComparison.OrdinalIgnoreCase))m.Model=m.Model.Substring(0,m.Model.Length-3);
   if(m.Model.ToLower().Contains("collider")||m.Model.ToLower().Contains("_lod"))m.Model="";
   foreach(var n in names){if(m.Model!="")break;string f=Path.GetFileNameWithoutExtension(n);
    string ln=n.ToLower();
    if(ln.EndsWith(".yft")||ln.EndsWith(".dff")||ln.EndsWith(".wft")||ln.EndsWith(".glb")||ln.EndsWith(".gltf")||ln.EndsWith(".obj")||ln.EndsWith(".dae")||ln.EndsWith(".fbx")||ln.EndsWith(".kn5")){
     if(!f.EndsWith("_hi",StringComparison.OrdinalIgnoreCase)){m.Model=f;break;}
     if(m.Model=="")m.Model=f.Replace("_hi","");}}
   if(m.Model=="")m.Model=Sanitize(Path.GetFileNameWithoutExtension(src.TrimEnd('\\')));
   m.DisplayName=PrettyName(m);
   // nombre real desde metadatos Assetto/BeamNG si están
   foreach(var f in full){
    string fn=Path.GetFileName(f).ToLower();
    if(fn=="ui_car.json"||fn=="info.json"){
     try{string txt=File.ReadAllText(f);
      var match=Regex.Match(txt,"\"(?:name|Name)\"\\s*:\\s*\"([^\"]+)\"");
      if(match.Success&&match.Groups[1].Value.Trim().Length>0)m.DisplayName=match.Groups[1].Value.Trim();
     }catch{}
     break;}}
   // Categoría e instalación honesta por estructura real del mod.
   string manifestPath=null;
   foreach(var f in full)if(Path.GetFileName(f).Equals("vicerpf-mod.json",StringComparison.OrdinalIgnoreCase)){manifestPath=f;break;}
   string manifestText="";
   if(manifestPath!=null)try{manifestText=File.ReadAllText(manifestPath).ToLower();}catch{}
   bool layout=false;
   foreach(var n in names){string ln=n.ToLower().Replace('/','\\');
    if(ln.Contains(".rpf\\")||ln.Contains(".ttpf\\")||ln.Contains("data\\ttdb")||ln.Contains("ttdb_vehicles"))layout=true;}
   if(manifestPath!=null){
    if(manifestText.Contains("decorations")||manifestText.Contains("/peds/")||manifestText.Contains("clothing"))m.Category="Ropa";
    else if(manifestText.Contains("ttdb")||manifestText.Contains("sticker")||manifestText.Contains("vinyl"))m.Category="Vinilos";
    else if(manifestText.Contains("vehicles"))m.Category="Vehículos";
    else if(manifestText.Contains("zmap")||manifestText.Contains("levels/")||manifestText.Contains("map"))m.Category="Mapas";
    else m.Category="Otros";
   }else if(has(".ymap")||has(".ybn")||has(".ynv")||has(".ytyp")||has(".mlo"))m.Category="Mapas";
   else if(looksClothing)m.Category="Ropa";
   else if(m.ModelFile==null&&(allLower.Contains("ttdb")||allLower.Contains("sticker")||allLower.Contains("vinyl")||allLower.Contains("vinilo")||allLower.Contains("decal")||allLower.Contains("livery")))m.Category="Vinilos";
   else if(m.ModelFile!=null||has(".zft"))m.Category="Vehículos";
   else m.Category="Otros";
   if(manifestPath!=null){
    m.InstallKind="package";m.PackageDir=Path.GetDirectoryName(manifestPath);
    try{var nm=Regex.Match(File.ReadAllText(manifestPath),"\"name\"\\s*:\\s*\"([^\"]+)\"");
     if(nm.Success)m.PackageName=nm.Groups[1].Value;}catch{}
   }else if(layout){m.InstallKind="layout";m.PackageDir=scan;}
   else if(m.Category=="Ropa"&&(has(".ydd")||has(".oiv")||has(".rpf")))m.InstallKind="ped";
   else if(m.Category=="Mapas"&&(has(".ymap")||has(".ytyp")))m.InstallKind="map";
   else if(m.Category=="Vinilos")m.InstallKind="vinyl-loose";
   else if(m.Category=="Vehículos")m.InstallKind="vehicle";
   else m.InstallKind="none";
   if(m.Category=="Ropa"&&m.InstallKind!="ped"&&m.InstallKind!="package"&&m.InstallKind!="layout")
    m.InstallNote="Una textura de ropa suelta sin estructura de ped (.ydd/.yft/.ytd o paquete) no alcanza para instalarla como addon honesto.";
   // Vinilo suelto (PNG/JPG con transparencia o no): la app sola genera el
   // paquete ttdb/vicerpf addon sobre un slot real de stickers del juego.
   bool singleImage=File.Exists(src)&&(src.EndsWith(".png",StringComparison.OrdinalIgnoreCase)||src.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)||src.EndsWith(".jpeg",StringComparison.OrdinalIgnoreCase));
   bool onlyImages=names.Count>0&&m.ModelFile==null&&manifestPath==null;
   if(onlyImages)foreach(var n in names){string ln=n.ToLower();if(!(ln.EndsWith(".png")||ln.EndsWith(".jpg")||ln.EndsWith(".jpeg")||ln.EndsWith(".bmp"))){onlyImages=false;break;}}
   if(singleImage||onlyImages){
    m.Category="Vinilos";m.InstallKind="vinyl-addon";m.Game="Vinilo suelto (imagen)";m.InstallNote="";
    string cleanV=Regex.Replace(Path.GetFileNameWithoutExtension(m.SourceName),"^[0-9]+_","");
    cleanV=cleanV.Replace("_"," ").Replace("-"," ").Trim();
    if(cleanV.Length>0)m.DisplayName=char.ToUpper(cleanV[0])+cleanV.Substring(1);}
   else if(m.Category=="Vinilos"&&m.InstallKind=="vinyl-loose"){
    // Vinilo con estructura parcial pero sin paquete: tambien se genera solo
    // si trae una imagen usable; si no, se informa honesto.
    bool hasImg=false;foreach(var f in full){string lf=f.ToLower();if(lf.EndsWith(".png")||lf.EndsWith(".jpg")||lf.EndsWith(".jpeg"))hasImg=true;}
    if(hasImg){m.InstallKind="vinyl-addon";m.InstallNote="";}
    else m.InstallNote="Un vinilo suelto sin paquete ni slot ttdb destino no se puede instalar honesto: no se sabe sobre qué textura va.";}
   if(m.Category!="Vehículos"){
    string generic=m.Model.ToLower();
    if(generic=="uppr"||generic=="lowr"||generic=="ymap"||generic=="sticker"||generic.Length==0){
     string clean=Regex.Replace(Path.GetFileNameWithoutExtension(m.SourceName),"^[0-9]+_","");
     clean=clean.Replace("_"," ").Replace("-"," ").Trim();
     if(clean.Length>0)m.DisplayName=char.ToUpper(clean[0])+clean.Substring(1);}}
   // Preview honesta por categoría.
   if(m.Category=="Vinilos"){
    string bestImg=null;long bestLen=-1;
    foreach(var f in full){string lf=f.ToLower();
     if(lf.EndsWith(".png")||lf.EndsWith(".jpg")||lf.EndsWith(".jpeg")){
      long len=0;try{len=new FileInfo(f).Length;}catch{}
      if(len>bestLen){bestLen=len;bestImg=f;}}}
    if(bestImg!=null){m.Preview=bestImg;m.PreviewNote="Sticker real del vinilo: "+Path.GetFileName(bestImg);}}
   if(m.Preview==null&&m.Category=="Ropa"&&m.TextureFiles.Count>0){
    try{
     Directory.CreateDirectory(CacheDir);
     string cacheP=Path.Combine(CacheDir,"ropa-"+Math.Abs((m.TextureFiles[0]+"|"+new FileInfo(m.TextureFiles[0]).Length).GetHashCode())+".png");
     if(File.Exists(cacheP)){m.Preview=cacheP;m.PreviewNote="Textura real de la prenda: "+Path.GetFileName(m.TextureFiles[0]);}
     else{var bmp=Preview3D.ExtractYtdPreview(m.TextureFiles[0]);
      if(bmp!=null){bmp.Save(cacheP,System.Drawing.Imaging.ImageFormat.Png);bmp.Dispose();
       m.Preview=cacheP;m.PreviewNote="Textura real de la prenda: "+Path.GetFileName(m.TextureFiles[0]);}}}catch{}}
   m.AddonName=AddonNameFor(m);
   string savedAddon=SavedAddonName(m);
   if(savedAddon.Length>0)m.AddonName=savedAddon;
   m.PreviewKind=m.ModelFile!=null?"3d":(m.Preview!=null?"foto":"");
   m.AnalyzeMs=sw.ElapsedMilliseconds;
   return m;}

  static readonly string[] VanillaNames={"issi2","felon","premier","blista","blista2","flash","tailgater2","sultan","akane","stanier","bandito","greta","adder","zentorno","elegy","jester","kuruma","sultanrs","banshee","infernus","comet","feltzer","oracle","schafter","buffalo","dominator","gauntlet","vigero","phoenix","ruiner","futo","ae86","s15","r34","supra"};
  // Todo addon: nunca reemplaza un vehículo del juego; si el nombre es vanilla o ya existe, se renombra
  public static string AddonNameFor(ModInfo m){
   string baseName=Sanitize(m.Model);
   bool vanilla=false;
   foreach(var v in VanillaNames)if(baseName==v)vanilla=true;
   string name=vanilla?"focusvi_"+baseName:baseName;
   if(RunnerReady){
    string looseRoot=Path.Combine(ModsDir,"loose");
    string candidate=name;int i=2;
    while(Directory.Exists(Path.Combine(looseRoot,candidate))||Directory.Exists(Path.Combine(looseRoot,candidate+".disabled"))){
     // si es el mismo mod reinstalando, se reutiliza su carpeta addon
     string metaPath=Path.Combine(looseRoot,candidate,"focusvi-meta.txt");
     bool same=false;
     try{if(File.Exists(metaPath)&&File.ReadAllText(metaPath).Contains("source="+m.Source))same=true;}catch{}
     if(same)break;
     candidate=name+"_"+i;i++;}
    name=candidate;}
   return name;}
  // Nombre addon elegido por el usuario: es el nombre para buscarlo en el trainer.
  // Se valida/sanitiza aca (la app sola, sin paso externo) y se guarda por mod
  // en AppRoot\addon-names.txt para reusarlo la proxima vez.
  public static string AddonNamesPath{get{return Path.Combine(AppRoot,"addon-names.txt");}}
  public static string SavedAddonName(ModInfo m){
   try{
    if(m==null||!File.Exists(AddonNamesPath))return "";
    foreach(var line in File.ReadAllLines(AddonNamesPath)){
     int sep=line.LastIndexOf('|');if(sep<=0)continue;
     if(line.Substring(0,sep)==m.Source){
      string err;string ok=ValidateAddonName(line.Substring(sep+1),m,out err,true);
      if(ok!=null)return ok;}}
   }catch{}
   return "";}
  public static void SaveAddonName(ModInfo m,string name){
   try{
    if(m==null||name==null||name.Length==0)return;
    Directory.CreateDirectory(AppRoot);
    var lines=new List<string>();
    if(File.Exists(AddonNamesPath))foreach(var line in File.ReadAllLines(AddonNamesPath)){
     int sep=line.LastIndexOf('|');
     if(sep>0&&line.Substring(0,sep)==m.Source)continue;
     if(line.Trim().Length>0)lines.Add(line);}
    lines.Add(m.Source+"|"+name);
    File.WriteAllLines(AddonNamesPath,lines.ToArray(),new UTF8Encoding(false));
   }catch{}}
  // Limite real del juego/vicerpf: vehiculo 1-15 y ped 1-24, solo
  // a-z, 0-9 y _. La app no bloquea al tipear: normaliza mayusculas,
  // acentos, espacios, guiones y simbolos, y muestra como queda.
  public static int AddonNameMax(ModInfo m){
   return m!=null&&(m.InstallKind=="ped"||m.InstallKind=="clothing-design")?24:15;}
  public static string NormalizeAddonName(string raw){
   string decomposed=(raw??"").Trim().Normalize(NormalizationForm.FormD);
   var sb=new StringBuilder();
   foreach(char c in decomposed){
    if(CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark)continue;
    char l=char.ToLowerInvariant(c);
    if((l>='a'&&l<='z')||(l>='0'&&l<='9'))sb.Append(l);
    else sb.Append('_');}
   string n=sb.ToString();
   while(n.Contains("__"))n=n.Replace("__","_");
   return n.Trim('_');}
  public static string ValidateAddonName(string raw,ModInfo m,out string error){
   return ValidateAddonName(raw,m,out error,false,false);}
  public static string ValidateAddonName(string raw,ModInfo m,out string error,bool allowInstalledSame){
   return ValidateAddonName(raw,m,out error,allowInstalledSame,false);}
  public static string ValidateAddonName(string raw,ModInfo m,out string error,bool allowInstalledSame,bool allowExisting){
   error="";
   string n=NormalizeAddonName(raw);
   int max=AddonNameMax(m);
   if(n.Length==0){error="Escribi un nombre con letras o numeros para buscarlo en el trainer.";return null;}
   if(n.Length>max){error="En el trainer quedaria '"+n+"' ("+n.Length+"/"+max+"). Acortalo: el juego acepta hasta "+max+" caracteres a-z, 0-9 y _.";return null;}
   foreach(var v in VanillaNames)if(n==v){
    error="Ese nombre ya es de un auto del juego. Proba con focusvi_"+n+" u otro.";return null;}
   foreach(var dn in DonorCars)if(n==dn){
    error="Ese nombre ya es de un vehiculo del juego. Elegi otro.";return null;}
   if(RunnerReady){
    string looseRoot=Path.Combine(ModsDir,"loose");
    foreach(string cand in new[]{n,n+".disabled"}){
     string dir=Path.Combine(looseRoot,cand);
     if(Directory.Exists(dir)){
      bool same=false;
      try{string metaPath=Path.Combine(dir,"focusvi-meta.txt");
       if(m!=null&&File.Exists(metaPath)&&File.ReadAllText(metaPath).Contains("source="+m.Source))same=true;}catch{}
      if(!same&&!allowInstalledSame&&!allowExisting){
       error="Ya hay un addon instalado con ese nombre. Elegi otro.";return null;}
      if(!same&&allowInstalledSame&&!allowExisting)return null;}}}
   return n;}
  public static string TargetInstallName(ModInfo m,bool replace,string donor){
   if(m==null)return "";
   if(replace)return "reemplazo_"+Sanitize(donor).Replace('-','_');
   if(m.InstallKind=="package"||m.InstallKind=="layout")
    return m.PackageName!=null&&m.PackageName.Length>0?m.PackageName:SafeName(m.DisplayName,24);
   if(m.InstallKind=="map"){
    string mapName=SafeName(m.DisplayName.Length>0?m.DisplayName:m.Model,24);
    if(!mapName.StartsWith("focusvi_")&&mapName.Length<=18)mapName="focusvi_"+mapName;
    return mapName;}
   if(m.InstallKind=="vinyl-addon")
    return "focusvi-vinyl-"+SafeName(m.DisplayName,24).Replace('_','-');
   if(m.InstallKind=="ped")
    return SafeName(m.AddonName!=null&&m.AddonName.Length>0?m.AddonName:m.DisplayName,24);
   return NormalizeAddonName(m.AddonName);}
  static string MetaText(string dir,string key){
   try{string f=Path.Combine(dir,"focusvi-meta.txt");if(!File.Exists(f))return null;
    foreach(var line in File.ReadAllLines(f))if(line.StartsWith(key+"="))return line.Substring(key.Length+1);}catch{}
   return null;}
  // Ya instalado: mismo nombre destino o mismo archivo de origen en meta.
  // Sirve para pedir confirmacion antes de reinstalar, sin bloquear el nombre.
  public static bool InstalledMatch(ModInfo m,bool replace,string donor,out string installedName,out string display,out string detail){
   installedName="";display=m!=null?m.DisplayName:"";detail="";
   if(m==null||!RunnerReady)return false;
   string candidate=TargetInstallName(m,replace,donor);
   string[] roots=new[]{Path.Combine(ModsDir,"loose"),Path.Combine(ModsDir,"vicerpf","focusvi-meta")};
   for(int ri=0;ri<roots.Length;ri++){
    string root=roots[ri];if(!Directory.Exists(root))continue;
    string[] dirs;try{dirs=Directory.GetDirectories(root);}catch{continue;}
    foreach(string dir in dirs){
     bool disabled=dir.EndsWith(".disabled",StringComparison.OrdinalIgnoreCase);
     string baseName=Path.GetFileName(disabled?dir.Substring(0,dir.Length-9):dir);
     string metaAddon=MetaText(dir,"addon");
     string metaSource=MetaText(dir,"source");
     bool sameSource=metaSource!=null&&m.Source!=null&&string.Equals(metaSource,m.Source,StringComparison.OrdinalIgnoreCase);
     bool sameName=candidate.Length>0&&(string.Equals(baseName,candidate,StringComparison.OrdinalIgnoreCase)||
      (metaAddon!=null&&string.Equals(metaAddon,candidate,StringComparison.OrdinalIgnoreCase)));
     if(sameSource||sameName){
      installedName=metaAddon!=null&&metaAddon.Length>0?metaAddon:baseName;
      string metaName=MetaText(dir,"name");if(metaName!=null&&metaName.Length>0)display=metaName;
      detail=disabled?"Desactivado":(ri==0?"Activo":"En el juego");
      return true;}}}
   try{
    string reg=Path.Combine(ModsDir,"vicerpf","mods.json");
    if(candidate.Length>0&&File.Exists(reg)){
     foreach(Match mm in Regex.Matches(File.ReadAllText(reg),"\"name\"\\s*:\\s*\"([^\"]+)\"")){
      if(string.Equals(mm.Groups[1].Value,candidate,StringComparison.OrdinalIgnoreCase)){
       installedName=candidate;detail="En el juego";return true;}}}}catch{}
   try{
    string pkgRoot=Path.Combine(ModsDir,"vicerpf","packages");
    if(candidate.Length>0&&(Directory.Exists(Path.Combine(pkgRoot,candidate))||
     Directory.Exists(Path.Combine(pkgRoot,candidate+".disabled")))){
     installedName=candidate;detail="En el juego";return true;}}catch{}
   return false;}
  public static string PreviewCachePath(ModInfo m){
   string key=m.Source;
   try{
    if(File.Exists(m.Source)){var fi=new FileInfo(m.Source);key=m.Source+"|"+fi.Length+"|"+fi.LastWriteTimeUtc.Ticks;}
    else if(m.ModelFile!=null&&File.Exists(m.ModelFile)){var fi=new FileInfo(m.ModelFile);key=m.ModelFile+"|"+fi.Length+"|"+fi.LastWriteTimeUtc.Ticks;}
   }catch{}
   return Path.Combine(CacheDir,Sanitize(m.Model)+"-"+Math.Abs((key+"|render-v10-cam").GetHashCode())+".png");}
  // Preview 3D autónoma con caché. Devuelve null si no se puede renderizar.
  public static Bitmap GetPreview3D(ModInfo m,out long ms,out bool cacheHit,out string info){
   ms=0;cacheHit=false;info="";
   if(m==null||m.ModelFile==null)return null;
   var sw=Stopwatch.StartNew();
   try{
    Directory.CreateDirectory(CacheDir);
    string cache=PreviewCachePath(m);
    if(File.Exists(cache)){
     using(var fs=new FileStream(cache,FileMode.Open,FileAccess.Read)){
      var msCopy=new MemoryStream();fs.CopyTo(msCopy);msCopy.Position=0;
      var bmp=new Bitmap(msCopy);
      ms=sw.ElapsedMilliseconds;cacheHit=true;info="cache";
      return bmp;}}
    List<Tri> tris=LoadTris(m);
    if(tris==null||tris.Count==0)return null;
    var rendered=Preview3D.RenderTris(tris,880,600);
    info=Preview3D.LastInfo+" "+Generic3D.LastInfo;
    try{rendered.Save(cache,System.Drawing.Imaging.ImageFormat.Png);}catch{}
    ms=sw.ElapsedMilliseconds;
    return rendered;
   }catch(Exception ex){info="error: "+ex.Message;ms=sw.ElapsedMilliseconds;return null;}}
  public static List<Tri> LoadTris(ModInfo m){
   if(m.ModelFile==null)return null;
   CheckCancel();ReportStage("Leyendo el modelo y aplicando texturas…");
   string ext=Path.GetExtension(m.ModelFile).ToLower();
   if(ext==".yft"||ext==".ydr")return Preview3D.LoadGtaVTris(m.ModelFile,m.TextureFiles);
   if(ext==".dff")return Legacy3D.LoadDff(m.ModelFile,m.TextureFiles);
   if(ext==".wft")return Legacy3D.LoadWft(m.ModelFile,m.TextureFiles);
   return Generic3D.Load(m.ModelFile);}
  public static bool CanConvertToGlb(ModInfo m){
   return m!=null&&m.ModelFile!=null&&m.Category=="Vehículos";}
  public static string ActionText(ModInfo m){return ActionText(m,false);}
  public static string ActionText(ModInfo m,bool replace){
   if(m==null)return "Convertir e instalar";
   if(m.InstallKind=="package"||m.InstallKind=="layout")return "Instalar paquete";
   if(m.Category=="Ropa")return (m.InstallKind=="ped"||m.InstallKind=="clothing-design")?"Instalar ropa":"Informar (falta estructura)";
   if(m.Category=="Mapas")return m.InstallKind=="map"?"Instalar mapa (addon)":"Informar (falta estructura)";
   if(m.Category=="Vinilos")return (m.InstallKind=="vinyl-addon"||m.InstallKind=="package"||m.InstallKind=="layout")?"Instalar vinilo":"Informar (falta estructura)";
   if(m.Game.StartsWith("GTA VI"))return replace?"Reemplazar en el runner":"Instalar en el runner";
   if(m.ModelFile!=null)return replace?"Convertir e instalar (reemplazo)":"Convertir e instalar (addon)";
   return "Informar (sin modelo convertible)";}
  public static string[] ClothingTypes=new[]{"Remera","Buzo","Camisa","Short","Pantalón","Pollera","Vestido","Top"};
  // Slots probados en juego (Central): solo Jason remera/short por ahora.
  // El resto se puede diseñar/previsualizar, pero no se promete instalación
  // hasta tener donante probado; la app lo dice claro en vez de fingir addon.
  public static bool ClothingSlot(string character,string type,out string store,out string tex,out int size){
   store="";tex="";size=0;
   string c=(character??"").ToLower(),t=(type??"").ToLower();
   if(c.StartsWith("jason")&&t=="remera"){store="decorations_1_3.ttpf";tex="806ff4e0c21692f5";size=2048;return true;}
   if(c.StartsWith("jason")&&t=="short"){store="decorations_2_3.ttpf";tex="560808eec48c99ea";size=1024;return true;}
   return false;}
  public static string ClothingUnsupported(string character,string type){
   return "Todavía no hay una prenda probada para "+character+" · "+type+" en el juego. Hoy se instala diseño propio en Jason · Remera y Jason · Short; el resto queda como plantilla/preview hasta tener slot real. No se instaló nada.";}
  public static bool ExtractClothingTemplate(string character,string type,string dest,Action<string>log){
   string store,tex;int size;
   if(!ClothingSlot(character,type,out store,out tex,out size))return false;
   if(GameDir.Length==0||!Directory.Exists(GameDir))return false;
   string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
   string tmp=Path.Combine(Path.GetTempPath(),"focusvi-clothing-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(tmp);
   try{
    string entry=Path.Combine(GameDir,"data","ttdb","peds",store,tex);
    string output;int code=RunTool(vicerpf,"convert "+Q(entry)+" -o "+Q(tmp),null,log??(x=>{}),300000,out output);
    if(code!=0)return false;
    string png=Path.Combine(tmp,"data","ttdb","peds",store,tex+".png");
    if(!File.Exists(png))return false;
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    File.Copy(png,dest,true);return true;
   }catch{return false;}
   finally{try{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}catch{}}}
  static string InstallClothingDesign(ModInfo m,Action<string>log,StringBuilder rep,out string installedName){
   string store,tex;int size;
   bool slotOk=m.ClothingKey!=null&&m.ClothingKey.Length>0
    ?ClothingSlotForKey(m.ClothingKey,out store,out tex,out size)
    :ClothingSlot(m.ClothingCharacter,m.ClothingType,out store,out tex,out size);
   if(!slotOk)
    throw new Exception(m.ClothingName!=null&&m.ClothingName.Length>0
     ?"Elegiste "+m.ClothingName+": su plantilla y preview son reales, pero todavía no hay slot de instalación probado para esa prenda en el juego. Hoy se instala diseño propio en las remeras y shorts de Jason del catálogo. No se instaló nada."
     :ClothingUnsupported(m.ClothingCharacter,m.ClothingType));
   string design=m.ClothingDesignPath;
   if(design==null||design.Length==0||!File.Exists(design))
    throw new Exception("Primero importá tu diseño PNG. Exportá la plantilla, editala con IA o a mano y volvé a importarla.");
   string stamp=DateTime.Now.ToString("yyyyMMddHHmmssfff");
   string autoDir=Path.Combine(m.Stage,"clothing-"+stamp);Directory.CreateDirectory(autoDir);
   string pkgName="focusvi-ropa-"+SafeName(m.AddonName!=null&&m.AddonName.Length>0?m.AddonName:m.DisplayName,24).Replace('_','-');
   string pkg=Path.Combine(autoDir,pkgName);
   string texDir=Path.Combine(pkg,"data","ttdb","peds",store);
   Directory.CreateDirectory(texDir);
   ReportProgress("Preparando tu prenda…",-1);
   using(var fs=new FileStream(design,FileMode.Open,FileAccess.Read))
   using(var src=new Bitmap(fs)){
    if(src.Width==size&&src.Height==size){
     src.Save(Path.Combine(texDir,tex+".png"),ImageFormat.Png);
    }else{
     // Diseño suelto: se centra/recorta al tamaño real de la prenda.
     using(var canvas=new Bitmap(size,size,PixelFormat.Format32bppArgb))
     using(var g=Graphics.FromImage(canvas)){
      g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
      double scale=Math.Max((double)size/src.Width,(double)size/src.Height);
      int w=(int)Math.Round(src.Width*scale),h=(int)Math.Round(src.Height*scale);
      g.DrawImage(src,new Rectangle((size-w)/2,(size-h)/2,w,h));
      canvas.Save(Path.Combine(texDir,tex+".png"),ImageFormat.Png);}}}
   string rel="data/ttdb/peds/"+store+"/"+tex+".png";
   string manifest="{\"name\":\""+JsonEsc(pkgName)+"\",\"version\":\"1.0\",\"author\":\"FocusFV\",\"description\":\""+
    JsonEsc("Ropa "+m.ClothingCharacter+" "+m.ClothingType+" - "+m.DisplayName+" (Focus VI Mod Loader)")+
    "\",\"build\":\"1.0.2.1\",\"files\":[\""+rel+"\"]}";
   File.WriteAllText(Path.Combine(pkg,"vicerpf-mod.json"),manifest,new UTF8Encoding(false));
   rep.AppendLine("Ropa: "+m.ClothingCharacter+" "+m.ClothingType+" slot "+store+"/"+tex+" "+size+"x"+size);
   string name;InstallPackageDir(m,pkg,log,rep,out name);
   installedName=name.Length>0?name:pkgName;
   try{
    string installedDir=Path.Combine(ModsDir,"vicerpf","packages",installedName);
    if(Directory.Exists(installedDir))
     File.WriteAllText(Path.Combine(installedDir,"focusvi-meta.txt"),
      "category=Ropa\r\nname="+m.DisplayName+"\r\nmode=diseno\r\ncharacter="+m.ClothingCharacter+"\r\ntype="+m.ClothingType+"\r\nclothingkey="+m.ClothingKey+"\r\nclothingname="+m.ClothingName+"\r\nsource="+m.ClothingDesignPath+"\r\n",
      new UTF8Encoding(false));
   }catch{}
   return installedName;}
  static RectangleF ClothingZone(string type,int w,int h){
   string t=(type??"Remera").ToLower();
   if(t.Contains("short"))return new RectangleF(w*0.28f,h*0.52f,w*0.44f,h*0.28f);
   if(t.Contains("pantal"))return new RectangleF(w*0.30f,h*0.50f,w*0.40f,h*0.46f);
   if(t.Contains("pollera"))return new RectangleF(w*0.24f,h*0.50f,w*0.52f,h*0.34f);
   if(t.Contains("vestido"))return new RectangleF(w*0.26f,h*0.20f,w*0.48f,h*0.68f);
   if(t.Contains("top"))return new RectangleF(w*0.30f,h*0.22f,w*0.40f,h*0.28f);
   return new RectangleF(w*0.22f,h*0.18f,w*0.56f,h*0.42f);}
  static GraphicsPath ClothingPath(string type,RectangleF r){
   var path=new GraphicsPath();string t=(type??"Remera").ToLower();
   if(t.Contains("pollera")||t.Contains("vestido")){
    path.AddPolygon(new[]{new PointF(r.Left+r.Width*0.28f,r.Top),new PointF(r.Right-r.Width*0.28f,r.Top),
     new PointF(r.Right,r.Bottom),new PointF(r.Left,r.Bottom)});}
   else if(t.Contains("short")||t.Contains("pantal")){
    float leg=t.Contains("short")?r.Height*0.72f:r.Height;
    path.AddPolygon(new[]{new PointF(r.Left,r.Top),new PointF(r.Right,r.Top),new PointF(r.Right,r.Top+leg),
     new PointF(r.Left+r.Width*0.56f,r.Top+leg),new PointF(r.Left+r.Width*0.50f,r.Top+r.Height*0.42f),
     new PointF(r.Left+r.Width*0.44f,r.Top+leg),new PointF(r.Left,r.Top+leg)});}
   else{
    path.AddPolygon(new[]{new PointF(r.Left+r.Width*0.30f,r.Top),new PointF(r.Right-r.Width*0.30f,r.Top),
     new PointF(r.Right,r.Top+r.Height*0.30f),new PointF(r.Right-r.Width*0.16f,r.Top+r.Height*0.42f),
     new PointF(r.Right-r.Width*0.16f,r.Bottom),new PointF(r.Left+r.Width*0.16f,r.Bottom),
     new PointF(r.Left+r.Width*0.16f,r.Top+r.Height*0.42f),new PointF(r.Left,r.Top+r.Height*0.30f)});}
   path.CloseFigure();return path;}
  // Catalogo real de prendas de Jason/Lucia: drawables +hi de
  // metapeds_player.rpf. Cada prenda tiene modelo y UV propios: la
  // plantilla es su mapa UV real y la preview renderiza su modelo con
  // el diseno aplicado por UV (nada de silueta generica).
  public class ClothingItem{
   public string Entry="",Character="",TypeKey="",TypeLabel="",Display="",Variant="";}
  public static string ClothingTypeLabel(string k){
   switch((k??"").ToLower()){
    case "tshirtcrewneck":return "Remera";
    case "tshirtcrop":return "Remera crop";
    case "tshirthenley":return "Remera henley";
    case "tshirtsports":return "Remera deportiva";
    case "sweatshirtcrewneck":return "Buzo";
    case "hoodiezip":return "Buzo con cierre";
    case "shirtcrop":return "Camisa crop";
    case "shirtdress":return "Vestido camisero";
    case "shirtcasual":return "Camisa";
    case "jacketdenim":return "Campera de jean";
    case "jackettrack":return "Campera deportiva";
    case "jacketbomber":return "Campera bomber";
    case "jacketbiker":return "Campera biker";
    case "jacketcoaching":return "Campera coaching";
    case "jacketfield":return "Campera de campo";
    case "jacketharrington":return "Campera Harrington";
    case "jacketblazer":return "Blazer";
    case "pantsjeans":return "Jean";
    case "pantscargo":return "Pantalón cargo";
    case "pantsleggings":return "Calza";
    case "pantswork":return "Pantalón de trabajo";
    case "shortschinos":return "Short chino";
    case "shortsswim":return "Short de baño";
    case "shortssports":return "Short deportivo";
    case "basebottomssports":return "Calza deportiva";
    case "basetopssports":return "Top deportivo";
    case "brabustier":return "Top bustier";
    case "brabikini":return "Top bikini";
    case "dresscocktail":return "Vestido de cóctel";
    case "hatcapcasual":return "Gorra";
    case "bootschelsea":return "Botas Chelsea";
    case "bootsankle":return "Botines";
    case "bootslogger":return "Botas logger";
    case "shoesloafers":return "Mocasines";
    case "shoescourts":return "Zapatillas";
    default:
     string s=(k??"").Replace("_"," ").Trim();
     return s.Length>0?char.ToUpper(s[0])+s.Substring(1):"Prenda";}}
  static ClothingItem ParseClothingEntry(string entry){
   string e=(entry??"").Trim();
   if(!e.StartsWith("player_story000_")||!e.EndsWith("+hi.zdd"))return null;
   string body=e.Substring(0,e.Length-7);
   string[] parts=body.Split('_');
   if(parts.Length<6)return null;
   string who=parts[2],type=parts[3];
   if(type=="head"||type=="hair"||type=="beard"||type=="eyes"||type=="mr1"||type=="fr1"||type=="watchdress"||type=="shadeswrap")return null;
   var it=new ClothingItem{Entry=e,TypeKey=type,TypeLabel=ClothingTypeLabel(type),
    Character=who=="00"?"Lucía":"Jason"};
   string num=parts.Length>5?parts[5]:"";
   string fit=parts.Length>6?parts[6]:"";
   it.Variant=(num+" "+fit).Trim();
   it.Display=it.Character+" · "+it.TypeLabel+(num.Length>0?" "+num:"")+(fit.Length>0?" · "+fit:"");
   return it;}
  public static List<ClothingItem> ClothingCatalog(Action<string>log){
   string cache=Path.Combine(AppRoot,"clothing-catalog.txt");
   var entries=new List<string>();
   try{
    if(GameDir.Length>0&&Directory.Exists(GameDir)){
     string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
     string archive=Path.Combine(GameDir,"packs.rpf","packs","base","models","metapeds_player.rpf");
     string output;int code=RunTool(vicerpf,"ls "+Q(archive),null,log??(x=>{}),300000,out output);
     if(code==0&&output!=null)
      foreach(string line in output.Split('\n')){
       string t=line.Trim();
       int i=t.IndexOf("player_story000_");
       if(i>=0)entries.Add(t.Substring(i).Trim());}
     if(entries.Count>0){Directory.CreateDirectory(AppRoot);
      File.WriteAllLines(cache,entries.ToArray(),new UTF8Encoding(false));}}
   }catch{}
   if(entries.Count==0)try{if(File.Exists(cache))entries.AddRange(File.ReadAllLines(cache));}catch{}
   // Preferir variante full; cull solo si no hay full de la misma prenda.
   var byBase=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   foreach(string e in entries){
    if(ParseClothingEntry(e)==null)continue;
    string baseKey=Regex.Replace(e,"_(cull(_[0-9]+)?|full)\\+hi\\.zdd$","+hi.zdd");
    string cur;
    if(!byBase.TryGetValue(baseKey,out cur)||e.Contains("_full+hi"))byBase[baseKey]=e;}
   var list=new List<ClothingItem>();
   foreach(var kv in byBase){var it=ParseClothingEntry(kv.Value);if(it!=null)list.Add(it);}
   list.Sort((a,b)=>{
    int c=string.Compare(a.Character,b.Character,StringComparison.Ordinal);
    if(c!=0)return c;
    c=string.Compare(a.TypeLabel,b.TypeLabel,StringComparison.Ordinal);
    return c!=0?c:string.Compare(a.Entry,b.Entry,StringComparison.Ordinal);});
   return list;}
  static string ClothingGlb(string entry,Action<string>log){
   string dir=Path.Combine(AppRoot,"clothing-cache");Directory.CreateDirectory(dir);
   string safe=entry.Replace("+hi.zdd","").Replace("/","_").Replace("\\","_");
   string glb=Path.Combine(dir,safe+".glb");
   if(File.Exists(glb)&&new FileInfo(glb).Length>1000)return glb;
   if(GameDir.Length==0||!Directory.Exists(GameDir))return null;
   string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
   string tmp=Path.Combine(Path.GetTempPath(),"focusvi-garment-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(tmp);
   try{
    string src=Path.Combine(GameDir,"packs.rpf","packs","base","models","metapeds_player.rpf",entry);
    string output;int code=RunTool(vicerpf,"convert "+Q(src)+" -o "+Q(tmp),null,log??(x=>{}),300000,out output);
    if(code!=0)return null;
    string found=null;
    foreach(string f in Directory.GetFiles(tmp,"*.glb",SearchOption.AllDirectories)){found=f;break;}
    if(found==null)return null;
    File.Copy(found,glb,true);return glb;
   }catch{return null;}
   finally{try{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}catch{}}}
  static TexImg DesignTex(string designPath){
   if(designPath==null||!File.Exists(designPath))return null;
   try{
    using(var fs=new FileStream(designPath,FileMode.Open,FileAccess.Read))
    using(var src=new Bitmap(fs)){
     int w=Math.Min(1024,src.Width),h=Math.Min(1024,src.Height);
     if(src.Width>1024||src.Height>1024){double s=Math.Min(1024.0/src.Width,1024.0/src.Height);
      w=Math.Max(1,(int)(src.Width*s));h=Math.Max(1,(int)(src.Height*s));}
     using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
      using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);
       g.InterpolationMode=InterpolationMode.HighQualityBicubic;
       g.DrawImage(src,new Rectangle(0,0,w,h));}
      var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
      try{var rgba=new byte[w*h*4];
       for(int y=0;y<h;y++)for(int x=0;x<w;x++){
        int si=y*data.Stride+x*4,di=(y*w+x)*4;
        rgba[di]=System.Runtime.InteropServices.Marshal.ReadByte(data.Scan0,si+2);
        rgba[di+1]=System.Runtime.InteropServices.Marshal.ReadByte(data.Scan0,si+1);
        rgba[di+2]=System.Runtime.InteropServices.Marshal.ReadByte(data.Scan0,si);
        rgba[di+3]=255;}
       return new TexImg{Name="diseno",W=w,H=h,Rgba=rgba};}
      finally{bmp.UnlockBits(data);}}}
   }catch{return null;}}
  public static Bitmap ClothingGarmentPreview(string entry,string designPath,int w,int h){
   string glb=ClothingGlb(entry,x=>{});
   if(glb==null)return null;
   var tris=Generic3D.Load(glb);
   if(tris==null||tris.Count==0)return null;
   var tex=DesignTex(designPath);
   if(tex!=null)foreach(var t in tris){t.Tex=tex;t.TintR=t.TintG=t.TintB=1f;t.Transparent=false;t.Opacity=1f;}
   else foreach(var t in tris){t.Tex=null;t.TintR=0.92f;t.TintG=0.90f;t.TintB=0.86f;}
   return Preview3D.RenderTris(tris,w,h,180f,8f,1f,false,0);}
  public static Bitmap ClothingGarmentThumb(string entry){
   string dir=Path.Combine(AppRoot,"clothing-thumbs");Directory.CreateDirectory(dir);
   string png=Path.Combine(dir,entry.Replace("+hi.zdd","")+".png");
   try{if(File.Exists(png))using(var fs=new FileStream(png,FileMode.Open,FileAccess.Read))
     return new Bitmap(fs);}catch{}
   var bmp=ClothingGarmentPreview(entry,null,220,150);
   if(bmp!=null)try{bmp.Save(png,ImageFormat.Png);}catch{}
   return bmp;}
  public static bool ClothingUvTemplate(string entry,string display,string dest){
   string glb=ClothingGlb(entry,x=>{});
   if(glb==null)return false;
   var tris=Generic3D.Load(glb);
   if(tris==null||tris.Count==0)return false;
   const int S=2048;
   using(var bmp=new Bitmap(S,S,PixelFormat.Format32bppArgb))
   using(var g=Graphics.FromImage(bmp)){
    g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(245,243,238));
    using(var pen=new Pen(Color.FromArgb(215,210,200),1))
     for(int i=0;i<=S;i+=128){g.DrawLine(pen,i,0,i,S);g.DrawLine(pen,0,i,S,i);}
    using(var fill=new SolidBrush(Color.FromArgb(255,255,255)))
    using(var edge=new Pen(Color.FromArgb(60,54,44),2)){
     foreach(var t in tris){
      var pts=new[]{
       new PointF(t.A.U*S,(1f-t.A.V)*S),
       new PointF(t.B.U*S,(1f-t.B.V)*S),
       new PointF(t.C.U*S,(1f-t.C.V)*S)};
      bool ok=true;foreach(var p in pts)if(p.X<-S||p.X>2*S||p.Y<-S||p.Y>2*S)ok=false;
      if(!ok)continue;
      g.FillPolygon(fill,pts);g.DrawPolygon(edge,pts);}}
    using(var f=new Font("Segoe UI",44,FontStyle.Bold))
     TextRenderer.DrawText(g,display??"Prenda",f,new Rectangle(60,36,S-120,80),Color.FromArgb(35,32,28),TextFormatFlags.HorizontalCenter);
    using(var f=new Font("Segoe UI",34,FontStyle.Regular))
     TextRenderer.DrawText(g,"Plantilla UV real de esta prenda · editá dentro de las islas · no cambies el tamaño",f,new Rectangle(60,S-110,S-120,64),Color.FromArgb(90,84,74),TextFormatFlags.HorizontalCenter);
    string destDir=Path.GetDirectoryName(dest);
    if(destDir!=null&&destDir.Length>0)Directory.CreateDirectory(destDir);
    bmp.Save(dest,ImageFormat.Png);}
   return true;}
  public static bool ClothingSlotForKey(string entry,out string store,out string tex,out int size){
   store="";tex="";size=0;
   string e=(entry??"").ToLower();
   if(e.Contains("player_story000_01_tshirtcrewneck")){store="decorations_1_3.ttpf";tex="806ff4e0c21692f5";size=2048;return true;}
   if(e.Contains("player_story000_01_shorts")){store="decorations_2_3.ttpf";tex="560808eec48c99ea";size=1024;return true;}
   return false;}
  public static Bitmap ClothingTemplate(string character,string type){
   var bmp=new Bitmap(2048,2048);using(var g=Graphics.FromImage(bmp)){
    g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(245,243,238));
    using(var pen=new Pen(Color.FromArgb(210,205,195),2))
     for(int i=0;i<=2048;i+=128){g.DrawLine(pen,i,0,i,2048);g.DrawLine(pen,0,i,2048,i);}
    var zone=ClothingZone(type,2048,2048);
    using(var path=ClothingPath(type,zone)){
     using(var b=new SolidBrush(Color.White))g.FillPath(b,path);
     using(var pen=new Pen(Color.FromArgb(35,32,28),10))g.DrawPath(pen,path);}
    using(var f=new Font("Segoe UI",54,FontStyle.Bold))
     TextRenderer.DrawText(g,(character??"Jason")+" · "+(type??"Remera"),f,new Rectangle(80,60,1888,90),Color.FromArgb(35,32,28),TextFormatFlags.HorizontalCenter);
    using(var f=new Font("Segoe UI",38,FontStyle.Regular))
     TextRenderer.DrawText(g,"Editá dentro de la prenda · frente centrado · no cambies el tamaño",f,new Rectangle(80,1850,1888,70),Color.FromArgb(90,84,74),TextFormatFlags.HorizontalCenter);
    using(var pen=new Pen(Color.FromArgb(201,162,75),6))g.DrawRectangle(pen,zone.X,zone.Y,zone.Width,zone.Height);}
   return bmp;}
  public static Bitmap ClothingPreview(string character,string type,string designPath){
   var bmp=new Bitmap(880,600);using(var g=Graphics.FromImage(bmp)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var b=new LinearGradientBrush(new Rectangle(0,0,880,600),Color.FromArgb(42,36,24),Color.FromArgb(12,11,14),LinearGradientMode.Vertical))g.FillRectangle(b,0,0,880,600);
    using(var b=new SolidBrush(Color.FromArgb(70,58,36)))g.FillEllipse(b,190,500,500,58);
    bool lucia=(character??"").ToLower().Contains("luc");
    Color skin=lucia?Color.FromArgb(198,150,118):Color.FromArgb(214,170,140);
    using(var b=new SolidBrush(skin)){
     g.FillEllipse(b,398,42,84,104);
     g.FillRectangle(b,424,132,32,42);
     g.FillPolygon(b,new[]{new PointF(372,170),new PointF(508,170),new PointF(492,360),new PointF(388,360)});
     g.FillPolygon(b,new[]{new PointF(388,350),new PointF(492,350),new PointF(500,540),new PointF(452,540),new PointF(440,410),new PointF(428,540),new PointF(380,540)});
     g.FillPolygon(b,new[]{new PointF(372,178),new PointF(318,210),new PointF(292,372),new PointF(330,384),new PointF(368,270)});
     g.FillPolygon(b,new[]{new PointF(508,178),new PointF(562,210),new PointF(588,372),new PointF(550,384),new PointF(512,270)});}
    using(var b=new SolidBrush(lucia?Color.FromArgb(74,48,34):Color.FromArgb(54,42,32))){
     if(lucia)g.FillEllipse(b,386,28,108,150);else g.FillEllipse(b,398,34,84,58);}
    var zone=ClothingZone(type,880,600);
    // Ajuste a la silueta: la zona de plantilla se mapea al torso/piernas.
    string t=(type??"Remera").ToLower();
    if(t.Contains("short")||t.Contains("pollera"))zone=new RectangleF(366,330,148,128);
    else if(t.Contains("pantal"))zone=new RectangleF(374,330,132,212);
    else if(t.Contains("vestido"))zone=new RectangleF(356,164,168,286);
    else if(t.Contains("top"))zone=new RectangleF(382,168,116,112);
    else zone=new RectangleF(344,162,192,202);
    using(var path=ClothingPath(type,zone)){
     using(var b=new SolidBrush(Color.FromArgb(238,236,230)))g.FillPath(b,path);
     if(designPath!=null&&File.Exists(designPath)){
      try{using(var fs=new FileStream(designPath,FileMode.Open,FileAccess.Read))
       using(var img=Image.FromStream(fs)){
        var old=g.Clip;g.SetClip(path);
        // Si es plantilla 2048, recorta la zona de prenda; si es diseño suelto, lo centra.
        RectangleF src=img.Width>=1024&&Math.Abs(img.Width-img.Height)<8
         ?ClothingZone(type,img.Width,img.Height):new RectangleF(0,0,img.Width,img.Height);
        g.DrawImage(img,zone,src,GraphicsUnit.Pixel);g.Clip=old;}}catch{}}
     using(var pen=new Pen(Color.FromArgb(226,196,116),3))g.DrawPath(pen,path);}
    using(var f=new Font("Segoe UI",17,FontStyle.Bold))
     TextRenderer.DrawText(g,(character??"Jason")+" · "+(type??"Remera"),f,new Rectangle(40,18,800,34),Color.FromArgb(246,242,233),TextFormatFlags.HorizontalCenter);
    using(var f=new Font("Segoe UI",11,FontStyle.Regular))
     TextRenderer.DrawText(g,"Vista previa orientativa sobre silueta, no es captura del juego",f,new Rectangle(40,556,800,28),Color.FromArgb(190,180,160),TextFormatFlags.HorizontalCenter);}
   return bmp;}
  public static string PrettyName(ModInfo m){
   string s=(m.Model+" "+m.SourceName).ToLower();
   if(s.Contains("cronos"))return "Fiat Cronos";
   if(s.Contains("corsa"))return "Chevrolet Corsa 1998";
   if(s.Contains("focus"))return "Ford Focus";
   if(s.Contains("147"))return "Fiat 147";
   string n=m.Model.Replace("-"," ").Replace("_"," ").Trim();
   if(n.Length==0)return "Mod sin nombre";
   return char.ToUpper(n[0])+n.Substring(1);}
  public static string DonorHint(ModInfo m){string s=(m.Model+" "+m.Source).ToLower();
   if(s.Contains("corsa"))return "blista2 / akane (hatch chico ~3,7-4,0 m)";
   if(s.Contains("focus"))return "tailgater2 (ejes 2,616 m)";
   if(s.Contains("147")||s.Contains("uno"))return "akane / bandito (chico)";
   if(s.Contains("felon"))return "sultan / tailgater2 (sedán)";
   return "elegí por tamaño: chico akane, sedán tailgater2/sultan, grande stanier";}
  public static string SuggestedDonor(ModInfo m){
   string hint=DonorHint(m).ToLower();
   foreach(string dn in new[]{"akane","blista2","tailgater2","sultan","greta","stanier","bandito"})if(hint.StartsWith(dn))return dn;
   return "tailgater2";}
  // Catalogo de donantes GTA VI: 230 vehiculos terrestres con nombre
  // (sin barcos, aviones, helicopteros, trenes ni remolques).
  // Generado por gen_catalog.py desde vehicle.json; no editar a mano.
  // Formato de cada fila: "id|Nombre visible|tipo".
  static readonly string[] DonorRows = new string[]
  {
      "airbus|Airport Bus|bus",
      "airtug|Airtug|special",
      "akane|Akane|compact",
      "aleutian|Aleutian|suv",
      "allander|Allander|offroad",
      "alvinov1|Alvino V1|special",
      "ambulance|Ambulance|special",
      "ambulance2|Ambulance|special",
      "animus|Animus|sedan",
      "aphid|Aphid|special",
      "arcturus|'93 Arcturus|classic",
      "asterope2|Asterope GZ|sedan",
      "astron|Astron|sport",
      "avarus|Avarus|moto",
      "baller2|Baller|suv",
      "baller8|Baller ST-D|suv",
      "bandito|'77 Bandito|offroad",
      "banshee|Banshee|sport",
      "benson|'97 Benson|truck",
      "bfinjection4|'73 Injection|offroad",
      "biff|Biff|truck",
      "bison|Bison|pickup",
      "bison1800|Bison 1800|pickup",
      "bison3800|Bison 3800|pickup",
      "bison4|'95 Bison|pickup",
      "bison900|'95 Bison 900|pickup",
      "blast|Blast|offroad",
      "blazer4|Street Blazer|offroad",
      "blista2|'85 Blista|compact",
      "bmx|BMX|special",
      "bobcatxl|'84 Bobcat XL|pickup",
      "bogan|Bogan|sedan",
      "boxville|Boxville|van",
      "brigade|Brigade|special",
      "buccaneer|'65 Buccaneer|muscle",
      "buffalo|'07 Buffalo|sedan",
      "buffalo6|'19 Buffalo|sedan",
      "bulldozer|Bulldozer|special",
      "burrito|'98 Burrito|van",
      "bus2|Bus|bus",
      "caddy|Caddy|special",
      "caddy2|'82 Caddy|special",
      "caracara4x4|Caracara 4x4|pickup",
      "carbonizzare|Carbonizzare|sport",
      "carbonrs|Carbon RS|moto",
      "cavalcade3|Cavalcade XL|suv",
      "chavosxs|Chavos XS|compact",
      "cheetah2|'95 Cheetah|classic",
      "chino|'65 Chino|muscle",
      "cliffhanger|'72 Cliffhanger|moto",
      "coach|Dashound|bus",
      "comet7|Comet S2|sport",
      "cometretro|'88 Comet|sport",
      "contender|Contender|offroad",
      "coquette|Coquette|sport",
      "coquette2|'64 Coquette|classic",
      "coquette4|Coquette D10|sport",
      "crane|CR5013|special",
      "crawler|'82 Crawler|offroad",
      "cruiser|Cruiser|special",
      "crusher|Crusher|special",
      "cypher|Cypher|sport",
      "declasse500|'55 Bobcat 500|truck",
      "devanity|'59 Devanity|classic",
      "deviant|'72 Deviant|muscle",
      "digger|B3000 Excavator|special",
      "dominator|Dominator|muscle",
      "dominator7|Dominator ASP|muscle",
      "dominator9|Dominator GT|muscle",
      "dominatorbuggy|'67 Dominator Buggy|offroad",
      "dominatorclassic|'65 Dominator|muscle",
      "dorado|Dorado '00|classic",
      "double|'03 Double-T|moto",
      "drafter|8F Drafter|sport",
      "dubsta|Dubsta|suv",
      "dump|Dump|truck",
      "eboost|FAN-E|special",
      "elegy|'90 Elegy|sport",
      "emerus|Emerus|super",
      "emperor|'85 Emperor|sedan",
      "enduro|'72 Enduro|moto",
      "erode|Erode|special",
      "esskey|Esskey|moto",
      "fcr|FCR 1000|moto",
      "feroci|'98 Feroci|sedan",
      "firetruk2|Pumper|truck",
      "forklift|Lifta|special",
      "fr36|FR36|sport",
      "furia|Furia|super",
      "furrowtc2350|Furrow TC 2350|special",
      "futo|'85 Futo|compact",
      "ganado|'70 Ganado|truck",
      "gauntlet4|Gauntlet Hellfire|muscle",
      "gauntlet5|'69 Gauntlet Custom|muscle",
      "golfcarthotrod|'32 Golfer|special",
      "granger|Granger|suv",
      "granger3600lx|Granger 3600LX|suv",
      "gresleyxt|Gresley XT|suv",
      "greta|Greta|sedan",
      "grouse|'92 Grouse|sedan",
      "growler|Growler|sport",
      "guardiantx2|Guardian TX2|truck",
      "hauler|Hauler|truck",
      "hellion|'95 Hellion|offroad",
      "hermes|'50 Hermes|classic",
      "hustler|'32 Hustler|classic",
      "impaler5|'95 Impaler SZ|sedan",
      "impaler6|'80 Impaler|sedan",
      "infernus2|'96 Infernus|classic",
      "intruder|Intruder|sedan",
      "iota|Iota|truck",
      "italirsx|Itali RSX|super",
      "journey|'78 Journey|classic",
      "jubilee|Jubilee|suv",
      "jugular|Jugular|sedan",
      "kamacho|Kamacho|offroad",
      "landstalker2|Landstalker XL|suv",
      "lasso|'90 Lasso|classic",
      "lectro|Lectro|moto",
      "lombike|Lombike|special",
      "lowline|Lowline|sedan",
      "mambagt|'64 Mamba GT|classic",
      "manana|'77 Manana|muscle",
      "manchez|Manchez|moto",
      "marshall|'20 Marshall|offroad",
      "mb210|MB2-10|truck",
      "meritlx|'20 Impaler|sedan",
      "mesa|Mesa|offroad",
      "minivan|Sojourn|van",
      "mobilityscooter|Boomazoom|special",
      "montagne|Montagne|suv",
      "montagnepu|Montagne Pickup|pickup",
      "montagnexl|Montagne XL|suv",
      "moocher|'83 Moocher|classic",
      "muckspreader|Mucker|special",
      "mule|Mule|truck",
      "neon|Neon|sport",
      "nightblade2|Nightblade|moto",
      "nimbe|Nimbe|moto",
      "outlaw|Outlaw|offroad",
      "packer|Packer|truck",
      "paragon|Paragon|sport",
      "parkland|'71 Parkland|sedan",
      "patriot3|'92 Patriot|offroad",
      "penumbra|Penumbra|sport",
      "penumbraff|'97 Penumbra FF|sport",
      "phantom3|'81 Phantom Custom|truck",
      "phoenix|'77 Phoenix|muscle",
      "picador|'72 Picador|truck",
      "pmp700|PMP 700|sedan",
      "primo|Primo|sedan",
      "pulsebike|Pulsebike|moto",
      "ragno|Ragno|moto",
      "raiden|Raiden|sedan",
      "rancher|'86 Rancher|pickup",
      "rebel|'84 Rebel|pickup",
      "reblagts|Rebla GTS|sport",
      "reclaimer|Reclaimer|pickup",
      "reclaimerclassic|'70 Reclaimer|truck",
      "rentalbus|Rental Bus|bus",
      "rhino|Rhino Tank|special",
      "riata|Riata|pickup",
      "riataclassic|'70 Riata|classic",
      "riot|Police Riot|truck",
      "ripley|Ripley|special",
      "rubble|Rubble|truck",
      "ruiner|'82 Ruiner|muscle",
      "rumpo|Rumpo|van",
      "sanchez|Sanchez|moto",
      "sandking_4dr|Sandking XL|offroad",
      "sandkingxt|Sandking XT|offroad",
      "schafter3|Schafter V12|sport",
      "schafters|Schafter S|sedan",
      "schutzen|Schutzen|sport",
      "scorcher|Scorcher|special",
      "sentinelclassic2|'85 Sentinel|classic",
      "sfb1000|SFB 1000|moto",
      "shifter|Shifter|van",
      "shuttle|Shuttle|bus",
      "slamvan|'56 Slamvan|muscle",
      "sovereign107|Sovereign 107|moto",
      "speedo|Speedo|van",
      "sprayer|Sprayer|special",
      "spreader|Spreader|special",
      "spritz|Spritz|compact",
      "stallion|'68 Stallion|muscle",
      "stanier|'98 Stanier|sedan",
      "stanier55|'55 Stanier|classic",
      "stanierg2|Stanier G2|sedan",
      "stockade|'99 Stockade|truck",
      "sugoi|Sugoi|sedan",
      "sultan|Sultan|sport",
      "sungrazer|'61 Sungrazer|classic",
      "swamp|Swamp Blaster|offroad",
      "taco|Taco Van|van",
      "tailgater2|Tailgater S|sedan",
      "telehandler|TH42 Telehandler|special",
      "tempesta|Tempesta|super",
      "thrax|Thrax|super",
      "tiptruck|Tipper|truck",
      "toros|Toros|suv",
      "towtruck|'80 Yankee|truck",
      "tractor2|'99 Fieldmaster|special",
      "transgressor|'67 Transgressor|muscle",
      "tribike|Aerobike|special",
      "trotter|'95 Trotter|classic",
      "tulip|'72 Tulip|muscle",
      "tulip2|'78 Tulip M-100|muscle",
      "vamos|'74 Vamos|muscle",
      "vectre|Vectre|sport",
      "verus|Verus|offroad",
      "vigero3|Vigero ZX|muscle",
      "vitello|Vitello|super",
      "vivanite|Vivanite|compact",
      "voyager|Voyager|van",
      "vstr|V-STR|sedan",
      "walton|'81 Walton|pickup",
      "wastelander|Wastelander|offroad",
      "willard|Transient|sedan",
      "windsor2|Windsor Drop|sport",
      "woodland|'85 Woodland|sedan",
      "wymankitcar|Kit Car|special",
      "xls|XLS|suv",
      "yosemite|'67 Yosemite|classic",
      "yosemite1500|Yosemite 1500|pickup",
      "youga2|'74 Youga|classic",
      "yougaxl|'79 Youga XL|classic",
      "zion2|APOC|sport",
      "zombieb|Zombie Bobber|moto",
      "zorrusso|Zorrusso|super",
  };

  private static Dictionary<string, string[]> donorMapCache;

  private static Dictionary<string, string[]> DonorMap
  {
      get
      {
          if (donorMapCache == null) donorMapCache = BuildDonorMap();
          return donorMapCache;
      }
  }

  private static Dictionary<string, string[]> BuildDonorMap()
  {
      Dictionary<string, string[]> map =
          new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
      for (int i = 0; i < DonorRows.Length; i++)
      {
          string[] parts = DonorRows[i].Split('|');
          if (parts.Length < 3) continue;
          map[parts[0]] = new string[] { parts[1], parts[2] };
      }
      return map;
  }

  private static string[] donorCarsCache;

  // Ids de donantes en el orden de DonorRows.
  public static string[] DonorCars
  {
      get
      {
          if (donorCarsCache == null)
          {
              string[] cars = new string[DonorRows.Length];
              for (int i = 0; i < DonorRows.Length; i++)
              {
                  string row = DonorRows[i];
                  int cut = row.IndexOf('|');
                  if (cut > 0) cars[i] = row.Substring(0, cut);
                  else cars[i] = row;
              }
              donorCarsCache = cars;
          }
          return donorCarsCache;
      }
  }

  // Nombre visible del donante, o el id capitalizado si no esta catalogado.
  public static string DonorName(string id)
  {
      if (id == null || id.Length == 0) return "";
      string[] entry;
      if (DonorMap.TryGetValue(id, out entry)) return entry[0];
      return char.ToUpperInvariant(id[0]) + id.Substring(1);
  }

  // Tipo del donante, o "special" si no esta catalogado.
  public static string DonorType(string id)
  {
      if (id == null || id.Length == 0) return "special";
      string[] entry;
      if (DonorMap.TryGetValue(id, out entry)) return entry[1];
      return "special";
  }

  public static string DonorTypeLabel(string type)
  {
      if (type == null) return "Especiales";
      switch (type.ToLowerInvariant())
      {
          case "compact": return "Compactos";
          case "sedan": return "Sedanes";
          case "suv": return "SUV";
          case "pickup": return "Camionetas";
          case "offroad": return "Todoterreno";
          case "sport": return "Deportivos";
          case "super": return "Superdeportivos";
          case "muscle": return "Muscle";
          case "classic": return "Clásicos";
          case "moto": return "Motos";
          case "van": return "Vans";
          case "truck": return "Camiones";
          case "bus": return "Buses";
          default: return "Especiales";
      }
  }

  // Tipo de donantes viejos (GTA V) que no estan en el catalogo GTA VI.
  // Devuelve null si el id no es un donante viejo conocido.
  private static string OldDonorType(string id)
  {
      if (id == null) return null;
      switch (id.ToLowerInvariant())
      {
          case "issi2": return "compact";
          case "premier": return "sedan";
          case "felon": return "sedan";
          case "oracle": return "sedan";
          case "schafter": return "sedan";
          case "buffalo": return "muscle";
          case "kuruma": return "sedan";
          case "gauntlet": return "muscle";
          case "vigero": return "muscle";
          case "comet": return "sport";
          case "infernus": return "super";
          case "jester": return "sport";
          case "feltzer": return "sport";
          case "adder": return "super";
          case "zentorno": return "super";
          default: return null;
      }
  }

  // Clase visible, p. ej. "Sedanes · GTA VI".
  public static string DonorClass(string id)
  {
      if (id != null && DonorMap.ContainsKey(id))
          return DonorTypeLabel(DonorType(id)) + " · GTA VI";
      string oldType = OldDonorType(id);
      if (oldType != null) return DonorTypeLabel(oldType) + " · GTA VI";
      return "Especiales · GTA VI";
  }

  // Forma gruesa para sugerencias: "compact", "sedan", "suv" o "sport".
  public static string DonorShape(string id)
  {
      string type;
      if (id != null && DonorMap.ContainsKey(id)) type = DonorType(id);
      else
      {
          type = OldDonorType(id);
          if (type == null) type = "special";
      }
      switch (type)
      {
          case "compact": return "compact";
          case "sedan":
          case "classic":
          case "muscle": return "sedan";
          case "suv":
          case "pickup":
          case "offroad":
          case "van":
          case "truck":
          case "bus": return "suv";
          default: return "sport";
      }
  }
  public static string DonorReason(ModInfo m,string donor){
   if(m==null)return "Se sugiere por tamaño y tipo de carrocería.";
   string s=(m.Model+" "+m.Source).ToLower();
   if(s.Contains("corsa"))return "Hatch chico: donante compacto de tamaño parecido.";
   if(s.Contains("cronos")||s.Contains("felon"))return "Sedán mediano: donante sedán de ejes parecidos.";
   if(s.Contains("focus"))return "Hatch mediano: ejes y carrocería parecidos.";
   return "Elegido por tamaño y tipo de carrocería; podés cambiarlo.";}
  // Instalación loose embebida: convierte .zft VCS a RSC8 streamed.
  public static string InstallLoose(ModInfo m,string name,Action<string>log,out long ms){string x;return InstallLoose(m,name,log,out ms,out x,false,"");}
  public static string InstallLoose(ModInfo m,string name,Action<string>log,out long ms,out string installedName){return InstallLoose(m,name,log,out ms,out installedName,false,"");}
  public static string InstallLoose(ModInfo m,string name,Action<string>log,out long ms,out string installedName,bool replace,string replaceTarget){
   installedName=name;
   var sw=Stopwatch.StartNew();ms=0;
   if(!RunnerReady)return "Primero elegí la carpeta del runner con «Cambiar ruta». No se instaló nada.";
   var zfts=new List<string>();
   string scan=m.ScanRoot!=null&&m.ScanRoot.Length>0?m.ScanRoot:m.Source;
   if(Directory.Exists(scan))zfts.AddRange(Directory.GetFiles(scan,"*.zft",SearchOption.AllDirectories));
   else if(File.Exists(m.Source)&&m.Source.EndsWith(".zft",StringComparison.OrdinalIgnoreCase))zfts.Add(m.Source);
   if(zfts.Count==0)return "No se encontraron archivos .zft para instalar.";
   // addon: si la carpeta ya existe para otro mod, no se pisa; se crea nombre_2, _3...
   string looseRoot2=Path.Combine(ModsDir,"loose");
   string candidate=name;int suffix=2;
   while(Directory.Exists(Path.Combine(looseRoot2,candidate))||Directory.Exists(Path.Combine(looseRoot2,candidate+".disabled"))){
    string metaPath=Path.Combine(looseRoot2,candidate,"focusvi-meta.txt");
    bool same=false;
    try{if(File.Exists(metaPath)&&File.ReadAllText(metaPath).Contains("source="+m.Source))same=true;}catch{}
    if(same)break;
    candidate=name+"_"+suffix;suffix++;}
   name=candidate;installedName=name;
   string streamDir=Path.Combine(ModsDir,"loose",name,"stream");
   Directory.CreateDirectory(streamDir);
   int installed=0,skipped=0,errors=0;long totalBytes=0;
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var f in zfts){
    string fn=Path.GetFileName(f);
    if(replace&&replaceTarget.Length>0){
     string bname=Path.GetFileNameWithoutExtension(fn);
     if(bname.Equals(m.Model,StringComparison.OrdinalIgnoreCase))fn=replaceTarget+".zft";
     else if(bname.StartsWith(m.Model+"_",StringComparison.OrdinalIgnoreCase)||bname.StartsWith(m.Model+"-",StringComparison.OrdinalIgnoreCase))
      fn=replaceTarget+bname.Substring(m.Model.Length)+".zft";
     else if(zfts.Count==1)fn=replaceTarget+".zft";}
    if(!seen.Add(fn)){skipped++;continue;}
    try{
     byte[] data=File.ReadAllBytes(f);
     byte[] outData=ConvertZftToLoose(data);
     File.WriteAllBytes(Path.Combine(streamDir,fn),outData);
     installed++;totalBytes+=outData.Length;
    }catch{errors++;}}
   ms=sw.ElapsedMilliseconds;
   log("Loose: "+installed+" instalados, "+skipped+" salteados, "+errors+" errores, "+(totalBytes/1048576.0).ToString("0.0")+" MB en "+(ms/1000.0).ToString("0.00")+" s");
   if(installed==0)return "No se pudo instalar ningún .zft ("+errors+" errores).";
   if(replace)return "INSTALADO loose como REEMPLAZO de "+replaceTarget+" en "+(ms/1000.0).ToString("0.00")+" s ("+installed+" archivos).\r\n\r\nQué sigue: reiniciá el runner. No necesita trainer: el "+replaceTarget+" aparece en el tráfico viéndose como este mod. Desactivándolo en Mods instalados vuelve el original.";
   return "INSTALADO loose como addon "+name+" (no reemplaza ningún vehículo) en "+(ms/1000.0).ToString("0.00")+" s ("+installed+" archivos).\r\n\r\nQué sigue: reiniciá el runner y spawnealo con tu trainer (Menyoo o Kerosene) por nombre o hash: "+name+". El addon no aparece en el tráfico ni crea una pestaña propia en el trainer todavía."+(TrainerName.Length>0?" Trainer detectado en tu runner: "+TrainerName+".":" Ojo: no detecté trainer en tu runner, así que todavía no lo vas a poder spawnear.");}
  static byte[] ConvertZftToLoose(byte[] data){
   if(data.Length>=4&&data[0]=='R'&&data[1]=='S'&&data[2]=='C'&&data[3]=='8')return data;
   // vicerpf gta5 body: encabezado VRES de 16 bytes con virt/phys; el loader loose quiere RSC8
   if(data.Length>16&&data[0]=='V'&&data[1]=='R'&&data[2]=='E'&&data[3]=='S'){
    long virt=BitConverter.ToUInt32(data,8);
    long phys=BitConverter.ToUInt32(data,12);
    var outData=new byte[data.Length];
    Array.Copy(data,outData,data.Length);
    outData[0]=(byte)'R';outData[1]=(byte)'S';outData[2]=(byte)'C';outData[3]=(byte)'8';
    BitConverter.GetBytes(0x1F62u).CopyTo(outData,4);
    BitConverter.GetBytes((uint)(virt+6)).CopyTo(outData,8);
    BitConverter.GetBytes((uint)(phys+2)).CopyTo(outData,12);
    return outData;}
   if(data.Length>32){
    string trailer=Encoding.ASCII.GetString(data,data.Length-32,32);
    string trailer16=Encoding.ASCII.GetString(data,data.Length-16,8);
    if(trailer.Contains("VCSVIRT")||trailer16.StartsWith("VCSVIRT")){
     long virt=BitConverter.ToInt64(data,data.Length-8);
     int payload=(trailer.Contains("VCSLIKE")||trailer.Contains("VCSDEP"))?data.Length-32:data.Length-16;
     long phys=payload-virt;
     var outData=new byte[16+payload];
     outData[0]=(byte)'R';outData[1]=(byte)'S';outData[2]=(byte)'C';outData[3]=(byte)'8';
     BitConverter.GetBytes(0x1F62u).CopyTo(outData,4);
     BitConverter.GetBytes((uint)(virt+6)).CopyTo(outData,8);
     BitConverter.GetBytes((uint)(phys+2)).CopyTo(outData,12);
     Array.Copy(data,0,outData,16,payload);
     return outData;}}
   return data;}

  static string Q(string s){s=(s??"").Trim();return "\""+(s??"").Replace("\"","\\\"")+"\"";}
  static string JsonEsc(string s){return (s??"").Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","\\r").Replace("\n","\\n");}
  static string SafeAddonName(string n){return SafeName(n,15);}
  static string SafeName(string n,int max){var sb=new StringBuilder();foreach(char c in (n??"").ToLower()){if((c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='_')sb.Append(c);else if(c=='-'||c==' ')sb.Append('_');}string s=sb.ToString().Trim('_');if(s.Length==0)s="focusvi_mod";if(s[0]>='0'&&s[0]<='9')s="f"+s;if(s.Length>max)s=s.Substring(0,max).TrimEnd('_');return s;}
  static string ToolPath(string resource,string fileName){
   string dir=Path.Combine(AppRoot,"tools");Directory.CreateDirectory(dir);
   string path=Path.Combine(dir,fileName);
   if(File.Exists(path)&&new FileInfo(path).Length>0)return path;
   var rs=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
   if(rs==null)throw new Exception("Falta el conversor embebido "+resource+" en el programa.");
   using(rs)using(var gz=new GZipStream(rs,CompressionMode.Decompress))using(var fs=new FileStream(path,FileMode.Create,FileAccess.Write))gz.CopyTo(fs);
   return path;}
  static int RunTool(string exe,string args,string workDir,Action<string>log,int timeoutMs,out string output){
   var sb=new StringBuilder();object gate=new object();
   var psi=new ProcessStartInfo{FileName=exe,Arguments=args,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
   if(workDir!=null&&workDir.Length>0&&Directory.Exists(workDir))psi.WorkingDirectory=workDir;
   using(var p=new Process{StartInfo=psi}){
    DataReceivedEventHandler h=(s,e)=>{if(e.Data==null)return;lock(gate)sb.AppendLine(e.Data);try{log(e.Data);}catch{}};
    p.OutputDataReceived+=h;p.ErrorDataReceived+=h;
    p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
    var toolSw=Stopwatch.StartNew();long lastBeat=0;
    while(!p.WaitForExit(1000)){
     if(toolSw.ElapsedMilliseconds>timeoutMs){try{p.Kill();}catch{}output=sb.ToString();throw new Exception("La herramienta tardó demasiado y se cortó: "+Path.GetFileName(exe)+" "+args);}
     if(toolSw.ElapsedMilliseconds-lastBeat>=15000){lastBeat=toolSw.ElapsedMilliseconds;
      string beat=(CurrentStage.Length>0?CurrentStage:"Trabajando")+" — sigue en curso ("+(toolSw.ElapsedMilliseconds/1000)+" s en esta etapa). No cierres la ventana.";
      try{if(StageHook!=null)StageHook(beat);}catch{}try{if(ProgressHook!=null)ProgressHook(beat,-1);}catch{}}}
    p.WaitForExit();output=sb.ToString();return p.ExitCode;}}
  static string Tail(string s,int n){if(s==null)return "";s=s.Trim();return s.Length<=n?s:s.Substring(s.Length-n);}
  static void RequireToolOk(int code,string what,string output){if(code!=0)throw new Exception(what+" falló (código "+code+"): "+Tail(output,1200));}
  static string InstallGeneratedLoose(ModInfo m,List<KeyValuePair<string,string>> files,string folder,Action<string>log){
   string looseRoot=Path.Combine(ModsDir,"loose");Directory.CreateDirectory(looseRoot);
   string candidate=folder;int suffix=2;
   while(Directory.Exists(Path.Combine(looseRoot,candidate))||Directory.Exists(Path.Combine(looseRoot,candidate+".disabled"))){
    string metaPath=Path.Combine(looseRoot,candidate,"focusvi-meta.txt");bool same=false;
    try{if(File.Exists(metaPath)&&File.ReadAllText(metaPath).Contains("source="+m.Source))same=true;}catch{}
    if(same)break;candidate=folder+"_"+suffix;suffix++;}
   string streamDir=Path.Combine(looseRoot,candidate,"stream");Directory.CreateDirectory(streamDir);
   long bytes=0;foreach(var kv in files){byte[] data=ConvertZftToLoose(File.ReadAllBytes(kv.Key));File.WriteAllBytes(Path.Combine(streamDir,kv.Value),data);bytes+=data.Length;}
   log("Loose instalado: "+files.Count+" .zft, "+(bytes/1048576.0).ToString("0.0")+" MB en mods\\loose\\"+candidate+"\\stream");
   return candidate;}

   static Dictionary<string,object> ReadJsonDict(string path){
    if(!File.Exists(path))return null;
    string t=File.ReadAllText(path,Encoding.UTF8).TrimStart('\uFEFF');
    if(t.Trim().Length==0)return null;
    var ser=new JavaScriptSerializer();ser.MaxJsonLength=int.MaxValue;
    return ser.DeserializeObject(t) as Dictionary<string,object>;}
   static void WriteJsonDict(string path,Dictionary<string,object> d){
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    var ser=new JavaScriptSerializer();ser.MaxJsonLength=int.MaxValue;
    // Escritura atomica: si se corta a mitad, queda el registro viejo o el nuevo, nunca uno truncado.
    string tmp=path+".focusvi-new";
    File.WriteAllText(tmp,ser.Serialize(d),new UTF8Encoding(false));
    if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
   static List<object> JsonList(Dictionary<string,object> d,string key){
    object v;if(d==null||!d.TryGetValue(key,out v)||v==null)return new List<object>();
    var arr=v as object[];if(arr!=null)return new List<object>(arr);
    var list=v as List<object>;if(list!=null)return list;
    return new List<object>();}
   static string JsonStr(Dictionary<string,object> d,string key){
    object v;if(d==null||!d.TryGetValue(key,out v)||v==null)return "";
    return v.ToString();}
   static void CopyDir(string src,string dst){
    Directory.CreateDirectory(dst);
    foreach(var f in Directory.GetFiles(src))File.Copy(f,Path.Combine(dst,Path.GetFileName(f)),true);
    foreach(var d in Directory.GetDirectories(src))CopyDir(d,Path.Combine(dst,Path.GetFileName(d)));}
   static void BackupInto(string src,string backupRoot,string rel){
    if(File.Exists(src)){string dst=Path.Combine(backupRoot,rel);Directory.CreateDirectory(Path.GetDirectoryName(dst));File.Copy(src,dst,true);}
    else if(Directory.Exists(src))CopyDir(src,Path.Combine(backupRoot,rel));}
   // Addons ya instalados por Focus VI (data/packs/stream + meta propia): se siembran en el
   // staging para que la reconstruccion aislada los conserve. Los mods legados cuyos archivos
   // ya viven dentro de los .rpf del juego (mods legados en levels/data/ttdb) NO se siembran:
   // vicerpf 0.16 no puede releer algunas geometrias viejas (position axis order) y aborta todo,
   // pero tampoco hace falta reconstruirlos porque el juego ya los trae en sus archivos.
   static bool IsFocusViAddonEntry(Dictionary<string,object> mod,string addon){
    string name=JsonStr(mod,"name");
    if(name.Length==0||name.Equals(addon,StringComparison.OrdinalIgnoreCase))return false;
    var files=JsonList(mod,"files");if(files.Count==0)return false;
    if(File.Exists(Path.Combine(ModsDir,"vicerpf","focusvi-meta",name,"focusvi-meta.txt")))return true;
    foreach(var fo in files){string f=(fo??"").ToString().Replace('\\','/');
     if(!(f.StartsWith("data.rpf/")||f.StartsWith("packs.rpf/")||f.StartsWith("stream/")))return false;}
    return File.Exists(Path.Combine(ModsDir,"loose",name,"focusvi-meta.txt"));}
   static string SeedAddonStaging(string staging,string addon,Action<string>log){
    string vicerpfDir=Path.Combine(staging,"vicerpf");
    Directory.CreateDirectory(Path.Combine(vicerpfDir,"packages"));
    Directory.CreateDirectory(Path.Combine(staging,"loose"));
    Directory.CreateDirectory(Path.Combine(staging,"rpf"));
    string loaderDll=Path.Combine(ModsDir,"vicerpf_mods.dll");
    if(File.Exists(loaderDll))File.Copy(loaderDll,Path.Combine(staging,"vicerpf_mods.dll"),true);
    var real=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    if(real==null)return "";
    var kept=new List<object>();var keptNames=new List<string>();
    foreach(var mo in JsonList(real,"mods")){
     var mod=mo as Dictionary<string,object>;if(mod==null)continue;
     if(!IsFocusViAddonEntry(mod,addon))continue;
     string name=JsonStr(mod,"name");
     string pkg=Path.Combine(ModsDir,"vicerpf","packages",name);
     if(!Directory.Exists(pkg))continue;
     CopyDir(pkg,Path.Combine(vicerpfDir,"packages",name));
     kept.Add(mod);keptNames.Add(name);}
    var stage=new Dictionary<string,object>(real);
    stage["mods"]=kept.ToArray();stage["deployed"]=new object[0];
    stage["entries"]=new object[0];stage["undo"]=new object[0];stage["live"]=null;
    if(stage.ContainsKey("left"))stage["left"]=new object[0];
    if(stage.ContainsKey("moved"))stage["moved"]=new object[0];
    if(stage.ContainsKey("live_wrote"))stage["live_wrote"]=new object[0];
    stage["packing"]=null;stage["swap"]=null;
    WriteJsonDict(Path.Combine(vicerpfDir,"mods.json"),stage);
    var realLoose=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","loose.json"));
    if(realLoose!=null){
     var stageLoose=new Dictionary<string,object>();
     foreach(var n in keptNames){object v;if(realLoose.TryGetValue(n,out v))stageLoose[n]=v;}
     if(stageLoose.Count>0)WriteJsonDict(Path.Combine(vicerpfDir,"loose.json"),stageLoose);}
    if(keptNames.Count>0)log("Staging: conservo addons Focus VI ya instalados: "+string.Join(", ",keptNames.ToArray()));
    return string.Join(", ",keptNames.ToArray());}
   // ---- Fusion staging -> runner real (1.6.2) ----
   // Causa de un fallo de fusion: se copiaban primero los .rpf reconstruidos
   // (data+packs, varios GB, minutos sin ninguna senal visible) y recien al final
   // copiaba loose/package y registraba el addon en mods.json. Al cortarse el
   // proceso durante la copia grande, el runner quedaba con los .rpf nuevos pero
   // sin registro ni loose: el mod no aparecia en Mods instalados y el INFORME
   // nunca se actualizaba. Ahora: journal reanudable antes de copiar, .rpf a
   // temporal con porcentaje y swap por renombre (el viejo va al respaldo sin
   // copiar GB), loose/package/meta/preview, registro atomico y VERIFICACION de
   // deteccion antes de declarar exito. Si algo falla o se cierra la ventana, el
   // journal queda y la fusion se reanuda sola al reabrir.
   public static string PendingMergePath{get{return ModsDir.Length>0?Path.Combine(ModsDir,"vicerpf","focusvi-pending-merge.txt"):"";}}
   public static bool HasPendingMerge{get{try{return PendingMergePath.Length>0&&File.Exists(PendingMergePath);}catch{return false;}}}
   static Dictionary<string,string> ReadPendingMerge(){
    var d=new Dictionary<string,string>();
    try{if(HasPendingMerge)foreach(var line in File.ReadAllLines(PendingMergePath)){
     int eq=line.IndexOf('=');if(eq>0)d[line.Substring(0,eq).Trim()]=line.Substring(eq+1).Trim();}}catch{}
    return d;}
   public static string PendingMergeAddon{get{string v;return ReadPendingMerge().TryGetValue("addon",out v)?v:"";}}
   public static string PendingDeletePath{get{return ModsDir.Length>0?Path.Combine(ModsDir,"vicerpf","focusvi-pending-delete.txt"):"";}}
   public static bool HasPendingDelete{get{try{return PendingDeletePath.Length>0&&File.Exists(PendingDeletePath);}catch{return false;}}}
   static Dictionary<string,string> ReadPendingDelete(){
    var d=new Dictionary<string,string>();
    try{if(HasPendingDelete)foreach(var line in File.ReadAllLines(PendingDeletePath)){
     int eq=line.IndexOf('=');if(eq>0)d[line.Substring(0,eq).Trim()]=line.Substring(eq+1).Trim();}}catch{}
    return d;}
   public static string ResumePendingMerge(Action<string>log){
    var j=ReadPendingMerge();string staging,addon,backup,category;
    if(!j.TryGetValue("staging",out staging)||!j.TryGetValue("addon",out addon)||staging.Length==0||addon.Length==0)
     throw new Exception("Hay una fusion pendiente pero su registro esta incompleto; no toco nada.");
    if(!Directory.Exists(staging))
     throw new Exception("La fusion pendiente de "+addon+" no se puede reanudar: ya no esta la etapa "+staging+". No se afirma que este instalado.");
    j.TryGetValue("backup",out backup);j.TryGetValue("category",out category);
    var rep=new StringBuilder();
    log("Reanudando la instalacion interrumpida de "+addon+" desde su etapa, sin reconstruir nada…");
    MergeAddonStaging(staging,addon,log,rep,backup??"",category??"");
    try{CleanupOwnTemporaries("");}catch{}
    return "INSTALADO (fusion reanudada y verificada): "+addon+" ya esta registrado y detectable en Mods instalados.\r\n\r\nQue sigue: reinicia el runner y spawnealo con tu trainer"+(TrainerName.Length>0?" ("+TrainerName+")":"")+" por nombre o hash: "+addon+".\r\n"+rep.ToString();}
   static void CopyFileProgress(string src,string dst,string stage,Action<string>log,long doneBefore,long totalBytes,ref int lastPct){
    Directory.CreateDirectory(Path.GetDirectoryName(dst));
    long len=new FileInfo(src).Length;long copied=0;
    using(var inp=new FileStream(src,FileMode.Open,FileAccess.Read,FileShare.Read,1048576))
    using(var outp=new FileStream(dst,FileMode.Create,FileAccess.Write,FileShare.None,1048576)){
     byte[] buf=new byte[4194304];int n;
     while((n=inp.Read(buf,0,buf.Length))>0){
      outp.Write(buf,0,n);copied+=n;
      if(totalBytes>0){int pct=(int)Math.Min(100,(doneBefore+copied)*100/totalBytes);
       if(pct!=lastPct){lastPct=pct;
        ReportProgress(stage+" — "+pct+"% ("+((doneBefore+copied)/1073741824.0).ToString("0.00")+"/"+(totalBytes/1073741824.0).ToString("0.00")+" GB)",pct);
        if(pct%10==0)log(stage+": "+pct+"%");}}}
     outp.Flush(true);}
    try{File.SetLastWriteTime(dst,File.GetLastWriteTime(src));}catch{}
    if(new FileInfo(dst).Length!=len)throw new Exception("La copia de "+Path.GetFileName(src)+" quedo incompleta ("+new FileInfo(dst).Length+" de "+len+" bytes); no se da por instalada.");}
   static List<string> VerifyMerged(string staging,string addon,HashSet<string> preRealNames){
    var problems=new List<string>();
    var stageReg=ReadJsonDict(Path.Combine(staging,"vicerpf","mods.json"));
    var realReg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    if(realReg==null)problems.Add("no se pudo leer vicerpf\\mods.json real");
    var realNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var realFiles=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
    if(realReg!=null)foreach(var mo in JsonList(realReg,"mods")){
     var mod=mo as Dictionary<string,object>;if(mod==null)continue;
     string nm=JsonStr(mod,"name");realNames.Add(nm);realFiles[nm]=JsonList(mod,"files").Count;}
    var stageNames=new List<string>();
    if(stageReg!=null)foreach(var mo in JsonList(stageReg,"mods")){
     var mod=mo as Dictionary<string,object>;if(mod!=null)stageNames.Add(JsonStr(mod,"name"));}
    bool addonInStage=false;foreach(var sn in stageNames)if(sn.Equals(addon,StringComparison.OrdinalIgnoreCase))addonInStage=true;
    if(addonInStage){
     if(!realNames.Contains(addon))problems.Add("el registro real no contiene el addon "+addon);
     else{int fc;if(!realFiles.TryGetValue(addon,out fc)||fc==0)problems.Add("el registro de "+addon+" no lista archivos");}}
    else{
     bool anyNew=false;foreach(var sn in stageNames)if(!preRealNames.Contains(sn)&&realNames.Contains(sn))anyNew=true;
     if(stageNames.Count>0&&!anyNew)problems.Add("ningun mod nuevo de la etapa quedo en el registro real");}
    // deployed: todo lo que la etapa despliega tiene que estar en el real.
    var realDeployed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    if(realReg!=null)foreach(var d in JsonList(realReg,"deployed"))realDeployed.Add((d??"").ToString());
    if(stageReg!=null)foreach(var d in JsonList(stageReg,"deployed")){
     string ds=(d??"").ToString();if(ds.Length>0&&!realDeployed.Contains(ds))problems.Add("deployed no incluye "+ds);}
    // .rpf reconstruidos: tamano exacto contra la etapa.
    string stageRpf=Path.Combine(staging,"rpf");
    if(Directory.Exists(stageRpf))foreach(var f in Directory.GetFiles(stageRpf,"*",SearchOption.AllDirectories)){
     string rel=f.Substring(stageRpf.Length).TrimStart('\\');
     string dest=Path.Combine(ModsDir,"rpf",rel);
     if(!File.Exists(dest))problems.Add("falta mods\\rpf\\"+rel);
     else if(new FileInfo(dest).Length!=new FileInfo(f).Length)problems.Add("mods\\rpf\\"+rel+" tiene otro tamano que la etapa");}
    // loose del addon: cada archivo de la etapa, mismo tamano en el real.
    string stageLoose=Path.Combine(staging,"loose",addon);
    if(Directory.Exists(stageLoose)){
     string realLoose=Path.Combine(ModsDir,"loose",addon);
     if(!Directory.Exists(Path.Combine(realLoose,"stream")))problems.Add("falta mods\\loose\\"+addon+"\\stream");
     foreach(var f in Directory.GetFiles(stageLoose,"*",SearchOption.AllDirectories)){
      string rel=f.Substring(stageLoose.Length).TrimStart('\\');
      string dest=Path.Combine(realLoose,rel);
      if(!File.Exists(dest))problems.Add("falta mods\\loose\\"+addon+"\\"+rel);
      else if(new FileInfo(dest).Length!=new FileInfo(f).Length)problems.Add("mods\\loose\\"+addon+"\\"+rel+" tiene otro tamano que la etapa");}}
    string stagePkg=Path.Combine(staging,"vicerpf","packages",addon);
    if(Directory.Exists(stagePkg)&&!File.Exists(Path.Combine(ModsDir,"vicerpf","packages",addon,"vicerpf-mod.json")))
     problems.Add("falta el paquete vicerpf\\packages\\"+addon);
    var stageLooseJson=ReadJsonDict(Path.Combine(staging,"vicerpf","loose.json"));
    if(stageLooseJson!=null&&stageLooseJson.ContainsKey(addon)){
     var realLooseJson=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","loose.json"));
     if(realLooseJson==null||!realLooseJson.ContainsKey(addon))problems.Add("vicerpf\\loose.json real no contiene "+addon);}
    return problems;}
   // Verificacion de deteccion para la ruta directa (sin staging): registro y/o loose.
   static void VerifyRegistered(string name,bool requireLoose,Action<string>log,StringBuilder rep){
    ReportProgress("Revisando que "+name+" quedó bien…",-1);
    var reg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    bool inReg=false;
    if(reg!=null)foreach(var mo in JsonList(reg,"mods")){
     var mod=mo as Dictionary<string,object>;
     if(mod!=null&&JsonStr(mod,"name").Equals(name,StringComparison.OrdinalIgnoreCase)&&JsonList(mod,"files").Count>0)inReg=true;}
    bool loose=Directory.Exists(Path.Combine(ModsDir,"loose",name,"stream"));
    bool pkg=Directory.Exists(Path.Combine(ModsDir,"vicerpf","packages",name));
    rep.AppendLine("Verificacion "+name+": registro="+inReg+" loose="+loose+" paquete="+pkg);
    if(requireLoose&&!(inReg&&loose))
     throw new Exception("vicerpf termino pero la verificacion fallo: "+name+" registro="+inReg+" loose="+loose+". No lo doy por instalado; revisa Mods instalados y el INFORME.txt.");
    if(!requireLoose&&!(inReg||loose||pkg))
     throw new Exception("vicerpf termino pero la verificacion fallo: "+name+" no aparece en el registro, loose ni paquetes. No lo doy por instalado; revisa Mods instalados y el INFORME.txt.");
    log("Verificado: "+name+" esta registrado y detectable.");}
   static void MergeAddonStaging(string staging,string addon,Action<string>log,StringBuilder rep){
    MergeAddonStaging(staging,addon,log,rep,"","");}
   static void MergeAddonStaging(string staging,string addon,Action<string>log,StringBuilder rep,string backupOverride,string category){
    bool resume=backupOverride!=null&&backupOverride.Length>0&&Directory.Exists(backupOverride);
    string stamp=DateTime.Now.ToString("yyyyMMddHHmmss");
    string backupRoot=resume?backupOverride:Path.Combine(ModsDir,"vicerpf","backups-focusvi",stamp);
    Directory.CreateDirectory(backupRoot);
    // Nombres preexistentes: para verificar que lo nuevo de la etapa entro sin perder lo legado.
    var preRealNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var preReg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    if(preReg!=null)foreach(var mo in JsonList(preReg,"mods")){
     var mod=mo as Dictionary<string,object>;if(mod!=null)preRealNames.Add(JsonStr(mod,"name"));}
    // Journal ANTES de copiar: si se cierra/corta, al reabrir se reanuda solo.
    try{Directory.CreateDirectory(Path.GetDirectoryName(PendingMergePath));
     File.WriteAllText(PendingMergePath,
      "staging="+staging+"\r\naddon="+addon+"\r\nbackup="+backupRoot+"\r\ncategory="+(category??"")+"\r\nstarted="+DateTime.Now.ToString("s")+"\r\n",
      new UTF8Encoding(false));}catch(Exception ex){rep.AppendLine("Aviso journal: "+ex.Message);}
    ReportProgress("Preparando "+addon+" para "+RunnerName+"…",-1);
    // Respaldo previo de lo chico (no se borra nada). Los .rpf viejos se respaldan
    // por renombre en el swap, sin copiar varios GB. En reanudacion no se pisa el
    // respaldo original del registro.
    if(!resume||!File.Exists(Path.Combine(backupRoot,"vicerpf","mods.json"))){
     BackupInto(Path.Combine(ModsDir,"vicerpf","mods.json"),backupRoot,@"vicerpf\mods.json");
     BackupInto(Path.Combine(ModsDir,"vicerpf","loose.json"),backupRoot,@"vicerpf\loose.json");}
    BackupInto(Path.Combine(ModsDir,"loose",addon),backupRoot,Path.Combine("loose",addon));
    BackupInto(Path.Combine(ModsDir,"vicerpf","packages",addon),backupRoot,Path.Combine(@"vicerpf\packages",addon));
    // 1) .rpf reconstruidos a temporal con porcentaje, verificados por tamano.
    string stageRpf=Path.Combine(staging,"rpf");
    var rpfFiles=new List<string>();long rpfTotal=0;
    if(Directory.Exists(stageRpf))foreach(var f in Directory.GetFiles(stageRpf,"*",SearchOption.AllDirectories)){
     rpfFiles.Add(f);rpfTotal+=new FileInfo(f).Length;}
    var swaps=new List<KeyValuePair<string,string>>();
    long doneBytes=0;int lastPct=-1;
    foreach(var f in rpfFiles){
     string rel=f.Substring(stageRpf.Length).TrimStart('\\');
     string dest=Path.Combine(ModsDir,"rpf",rel);
     string tmp=dest+".focusvi-new";
     string stage="Guardando en "+RunnerName;
     ReportProgress(stage+" — 0%",0);
     CopyFileProgress(f,tmp,stage,log,doneBytes,rpfTotal,ref lastPct);
     doneBytes+=new FileInfo(f).Length;
     swaps.Add(new KeyValuePair<string,string>(tmp,dest));}
    // 2) Swap por renombre: el .rpf anterior va entero al respaldo (reversible).
    ReportProgress("Dejando "+addon+" listo en "+RunnerName+"…",-1);
    foreach(var kv in swaps){
     string dest=kv.Value;string rel=dest.Substring(Path.Combine(ModsDir,"rpf").Length).TrimStart('\\');
     if(File.Exists(dest)){
      string bak=Path.Combine(backupRoot,"rpf",rel);
      Directory.CreateDirectory(Path.GetDirectoryName(bak));
      if(File.Exists(bak))bak=bak+"."+DateTime.Now.ToString("yyyyMMddHHmmssfff");
      try{File.Move(dest,bak);}
      catch{int lp=-1;CopyFileProgress(dest,bak,"Respaldando "+rel,log,0,new FileInfo(dest).Length,ref lp);File.Delete(dest);}}
     Directory.CreateDirectory(Path.GetDirectoryName(dest));
     File.Move(kv.Key,dest);}
    // 3) Loose + paquete del addon, y cualquier otro nuevo de la etapa.
    ReportProgress("Guardando "+addon+" en "+RunnerName+"…",-1);
    string stageLoose=Path.Combine(staging,"loose",addon);
    if(Directory.Exists(stageLoose))CopyDir(stageLoose,Path.Combine(ModsDir,"loose",addon));
    string stagePkg=Path.Combine(staging,"vicerpf","packages",addon);
    if(Directory.Exists(stagePkg))CopyDir(stagePkg,Path.Combine(ModsDir,"vicerpf","packages",addon));
    string stagePkgs=Path.Combine(staging,"vicerpf","packages");
    if(Directory.Exists(stagePkgs))foreach(var d in Directory.GetDirectories(stagePkgs)){
     string dn=Path.GetFileName(d);
     string dest=Path.Combine(ModsDir,"vicerpf","packages",dn);
     if(!Directory.Exists(dest)){BackupInto(dest,backupRoot,Path.Combine(@"vicerpf\packages",dn));CopyDir(d,dest);}}
    string stageLooseRoot=Path.Combine(staging,"loose");
    if(Directory.Exists(stageLooseRoot))foreach(var d in Directory.GetDirectories(stageLooseRoot)){
     string dn=Path.GetFileName(d);
     string dest=Path.Combine(ModsDir,"loose",dn);
     if(!Directory.Exists(dest))CopyDir(d,dest);}
    // 4) Meta + preview: a loose y al marcador vicerpf (deteccion y miniatura).
    try{
     string workDir=Path.GetFullPath(Path.Combine(staging,"..",".."));
     string metaSrc=Path.Combine(workDir,"focusvi-meta.txt");
     string meta=null;
     if(File.Exists(metaSrc))meta=File.ReadAllText(metaSrc);
     else if(category!=null&&category.Length>0)
      meta="name="+addon+"\r\ncategory="+category+"\r\naddon="+addon+"\r\nmode=addon\r\ninstalledat="+DateTime.Now.ToString("o")+"\r\n";
     string previewSrc=null;
     foreach(var pf in new[]{"focusvi-preview.png","focusvi-preview.jpg","focusvi-preview.jpeg"}){
      string cand=Path.Combine(workDir,pf);if(File.Exists(cand)){previewSrc=cand;break;}}
     var metaDirs=new List<string>();
     if(Directory.Exists(Path.Combine(ModsDir,"loose",addon)))metaDirs.Add(Path.Combine(ModsDir,"loose",addon));
     metaDirs.Add(Path.Combine(ModsDir,"vicerpf","focusvi-meta",addon));
     foreach(var md in metaDirs){
      Directory.CreateDirectory(md);
      if(meta!=null)File.WriteAllText(Path.Combine(md,"focusvi-meta.txt"),meta,Encoding.UTF8);
      if(previewSrc!=null)File.Copy(previewSrc,Path.Combine(md,"focusvi-preview"+Path.GetExtension(previewSrc).ToLower()),true);}
    }catch(Exception ex){rep.AppendLine("Aviso meta/preview: "+ex.Message);}
    // 5) Registro: legado intacto, se agrega/reemplaza solo lo nuevo de la etapa.
    ReportProgress("Anotando "+addon+" en "+RunnerName+"…",-1);
    var stageReg=ReadJsonDict(Path.Combine(staging,"vicerpf","mods.json"));
    var realReg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    if(realReg==null)realReg=new Dictionary<string,object>();
    var stageEntries=new List<Dictionary<string,object>>();
    if(stageReg!=null)foreach(var mo in JsonList(stageReg,"mods")){
     var mod=mo as Dictionary<string,object>;if(mod!=null)stageEntries.Add(mod);}
    if(stageEntries.Count>0){
     var mods=new List<object>();
     foreach(var mo in JsonList(realReg,"mods")){
      var mod=mo as Dictionary<string,object>;
      if(mod!=null&&JsonStr(mod,"name").Equals(addon,StringComparison.OrdinalIgnoreCase))continue;
      mods.Add(mo);}
     foreach(var se in stageEntries){
      string sn=JsonStr(se,"name");
      if(sn.Equals(addon,StringComparison.OrdinalIgnoreCase)||!preRealNames.Contains(sn))mods.Add(se);}
     realReg["mods"]=mods.ToArray();}
    var deployed=new List<object>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach(var d in JsonList(realReg,"deployed")){string ds=(d??"").ToString();if(ds.Length>0&&seen.Add(ds))deployed.Add(ds);}
    if(stageReg!=null)foreach(var d in JsonList(stageReg,"deployed")){string ds=(d??"").ToString();if(ds.Length>0&&seen.Add(ds))deployed.Add(ds);}
    realReg["deployed"]=deployed.ToArray();
    if(!realReg.ContainsKey("built_for")&&stageReg!=null&&stageReg.ContainsKey("built_for"))realReg["built_for"]=stageReg["built_for"];
    if(!realReg.ContainsKey("types")&&stageReg!=null&&stageReg.ContainsKey("types"))realReg["types"]=stageReg["types"];
    WriteJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"),realReg);
    var stageLooseJson=ReadJsonDict(Path.Combine(staging,"vicerpf","loose.json"));
    if(stageLooseJson!=null&&stageLooseJson.Count>0){
     var realLooseJson=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","loose.json"));
     if(realLooseJson==null)realLooseJson=new Dictionary<string,object>();
     foreach(var kv in stageLooseJson)realLooseJson[kv.Key]=kv.Value;
     WriteJsonDict(Path.Combine(ModsDir,"vicerpf","loose.json"),realLooseJson);}
    // 6) Verificacion de deteccion ANTES de declarar exito.
    ReportProgress("Revisando que "+addon+" quedó bien…",-1);
    var problems=VerifyMerged(staging,addon,preRealNames);
    if(problems.Count>0)
     throw new Exception("La fusion copio los archivos pero la verificacion fallo: "+string.Join("; ",problems.ToArray())+". No lo doy por instalado. Queda registrado para reanudar al reabrir la app; respaldo previo en "+backupRoot);
    // Exito verificado: el journal se archiva en el respaldo (no se borra).
    try{if(File.Exists(PendingMergePath)){
     string done=Path.Combine(backupRoot,"focusvi-pending-merge.done.txt");
     if(File.Exists(done))done=done+"."+DateTime.Now.ToString("yyyyMMddHHmmssfff");
     File.Move(PendingMergePath,done);}}catch{}
    ReportProgress("Verificado: "+addon+" esta registrado y detectable en Mods instalados.",100);
    log("Addon fusionado y verificado sin reconstruir los mods legados.");
    rep.AppendLine("Fusion aislada OK y verificada (registro+loose+paquete+deployed).");
    // Temporales propios fuera apenas verifica: respaldo de fusion y staging.
    try{long freed=DeleteOwnTree(backupRoot)+DeleteOwnTree(staging);
     rep.AppendLine("Temporales propios limpiados: "+(freed/1048576.0).ToString("0.0")+" MB.");}catch{}}
  static void InstallAddonAutomatic(ModInfo m,string donor,string addon,List<KeyValuePair<string,string>> files,string autoDir,Action<string>log,StringBuilder rep){
   string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
   string modDir=Path.Combine(autoDir,"addon-mod");string emptyMods=Path.Combine(autoDir,"empty-mods");Directory.CreateDirectory(emptyMods);
   string output;ReportProgress("Registrando addon "+addon+" sobre donante "+donor+"…",-1);log("Registrando addon "+addon+" sobre donante "+donor+"…");
   int code=RunTool(vicerpf,"car copy --game "+Q(GameDir)+" --out "+Q(modDir)+" --mods "+Q(emptyMods)+" --shown "+Q(m.DisplayName.Length>0?m.DisplayName:addon)+" "+Q(donor)+" "+Q(addon),null,log,600000,out output);
   rep.AppendLine("car copy: "+Tail(output,2000));RequireToolOk(code,"Registro del addon",output);
   string streamDir=Path.Combine(modDir,"stream");Directory.CreateDirectory(streamDir);
   foreach(var kv in files)File.WriteAllBytes(Path.Combine(streamDir,kv.Value),ConvertZftToLoose(File.ReadAllBytes(kv.Key)));
   try{string reg=Path.Combine(ModsDir,"vicerpf","mods.json");if(File.Exists(reg)){byte[] b=File.ReadAllBytes(reg);if(b.Length>3&&b[0]==0xEF&&b[1]==0xBB&&b[2]==0xBF){string bak=reg+".bak-focusvi-"+DateTime.Now.ToString("yyyyMMddHHmmss");File.Copy(reg,bak,false);byte[] nb=new byte[b.Length-3];Array.Copy(b,3,nb,0,nb.Length);File.WriteAllBytes(reg,nb);log("Registro vicerpf: saqué el BOM que vicerpf 0.16 no lee; respaldo en "+bak);rep.AppendLine("BOM mods.json corregido, respaldo "+bak);}}}catch(Exception ex){rep.AppendLine("Aviso BOM: "+ex.Message);}
   ReportProgress("Instalando "+addon+" en "+RunnerName+"…",-1);
   log("Instalando addon en el runner: puede tardar minutos y reconstruir varios GB en mods\\rpf (sin paso manual)…");
   code=RunTool(vicerpf,"mod install --mods "+Q(ModsDir)+" "+Q(GameDir)+" "+Q(modDir),null,log,1800000,out output);
    rep.AppendLine("mod install: "+Tail(output,3000));
    if(code!=0&&(output.Contains("position axis order")||output.Contains("does not read as one"))){
     // vicerpf 0.16 aborta al releer geometrias legadas ya instaladas en los .rpf del juego
     // Esos mods ya viven en los archivos del juego: se instala
     // el addon aislado desde esos mismos archivos y se fusiona solo lo nuevo, sin tocarlos.
     ReportProgress("Cuidando tus mods instalados…",-1);
     log("vicerpf no puede releer un mod legado ya instalado; instalo el addon aislado y fusiono solo lo nuevo, sin tocar tus mods instalados…");
     rep.AppendLine("Fallback aislado por geometria legada no legible para vicerpf 0.16.");
     string staging=Path.Combine(autoDir,"staging-mods");
     SeedAddonStaging(staging,addon,log);
     string stageOutput;
     int stageCode=RunTool(vicerpf,"mod install --mods "+Q(staging)+" "+Q(GameDir)+" "+Q(modDir),null,log,1800000,out stageOutput);
     rep.AppendLine("mod install (staging): "+Tail(stageOutput,3000));
     if(stageCode!=0)throw new Exception("Instalación del addon falló (código "+code+") y también la ruta aislada (código "+stageCode+"): "+Tail(stageOutput,1200));
     MergeAddonStaging(staging,addon,log,rep,"","Vehículos");
    }else{RequireToolOk(code,"Instalación del addon",output);VerifyRegistered(addon,true,log,rep);}
   string looseStream=Path.Combine(ModsDir,"loose",addon,"stream");
   if(!Directory.Exists(looseStream))throw new Exception("vicerpf instaló el registro pero no apareció mods\\loose\\"+addon+"\\stream; revisá Mods instalados antes de probar en el juego.");}

  static void FixModsJsonBom(Action<string>log,StringBuilder rep){
   try{string reg=Path.Combine(ModsDir,"vicerpf","mods.json");
    if(File.Exists(reg)){byte[] b=File.ReadAllBytes(reg);
     if(b.Length>3&&b[0]==0xEF&&b[1]==0xBB&&b[2]==0xBF){
      string bak=reg+".bak-focusvi-"+DateTime.Now.ToString("yyyyMMddHHmmss");
      File.Copy(reg,bak,false);byte[] nb=new byte[b.Length-3];
      Array.Copy(b,3,nb,0,nb.Length);File.WriteAllBytes(reg,nb);
      log("Registro vicerpf: saqué el BOM que vicerpf 0.16 no lee; respaldo en "+bak);
      rep.AppendLine("BOM mods.json corregido, respaldo "+bak);}}}catch(Exception ex){rep.AppendLine("Aviso BOM: "+ex.Message);}}
  static string ManifestName(string packageDir){
   try{string mf=Path.Combine(packageDir,"vicerpf-mod.json");
    if(File.Exists(mf)){var nm=Regex.Match(File.ReadAllText(mf),"\"name\"\\s*:\\s*\"([^\"]+)\"");
     if(nm.Success)return nm.Groups[1].Value;}}catch{}
   return "";}
  static string FindLayoutRoot(string root){
   if(root==null||!Directory.Exists(root))return root;
   string best=null;int bestDepth=999;
   var stack=new Stack<KeyValuePair<string,int>>();
   stack.Push(new KeyValuePair<string,int>(root,0));
   int visited=0;
   while(stack.Count>0&&visited<800){
    var cur=stack.Pop();visited++;string dir=cur.Key;int depth=cur.Value;
    bool layout=false;
    try{foreach(var sub in Directory.GetDirectories(dir)){
      string sn=Path.GetFileName(sub).ToLower();
      if(sn.EndsWith(".rpf")||sn.EndsWith(".ttpf")||sn=="data"||sn=="stream")layout=true;}}catch{}
    if(layout&&depth<bestDepth){best=dir;bestDepth=depth;}
    if(depth>=3)continue;
    try{foreach(var sub in Directory.GetDirectories(dir))
      stack.Push(new KeyValuePair<string,int>(sub,depth+1));}catch{}}
   return best??root;}
  // ===== Vinilos autonomos (1.6.4) =====
  // Slots reales de stickers del juego (grupo "stickers" de common_vehicle):
  // luneta trasera, parabrisas delantero, ventanillas laterales y sunstrip.
  // Cada template clona un part/layout/sticker donante real de ese slot y la
  // app genera sola el paquete: textura nueva en ttdb_vehicles_loose_*_1.ttpf
  // (el store lo decide hash&1) + common_vehicle.zmt.patch.json que agrega
  // sticker, layout y part nuevos y suma el part a la lista generica del
  // slot. Sin nombres personales: solo hashes genericos del juego.
  public class VinylSlotInfo{public string Id,Label,List;public int CanvasW,CanvasH;public string DefXml,LayXml,PartXml;}
  public static readonly VinylSlotInfo[] VinylSlots=new VinylSlotInfo[]{
   new VinylSlotInfo{Id="rear",Label="Luneta trasera",List="0xFB96584D",CanvasW=1024,CanvasH=256,
    DefXml="<Item type=\"_0xED9CF5DF\"><name>{DEF}</name><_0x3950A760 hex=\"1\">{TEXREV}</_0x3950A760><_0xAA79DF8A hex=\"1\">31c455e1a94fadff</_0xAA79DF8A><_0xB35F9888 hex=\"1\">0000000000000000</_0xB35F9888><_0x9DBBD803>4281479730</_0x9DBBD803><_0x9B5DCD73>0</_0x9B5DCD73><_0xB5752AE0>0</_0xB5752AE0><_0x9E679616>0</_0x9E679616><_0x9A8A7565>1</_0x9A8A7565><_0x27CF98D0>0</_0x27CF98D0><_0x9E3BA458>1</_0x9E3BA458><_0xFEB2332A>1</_0xFEB2332A><_0xC30B87F0>0</_0xC30B87F0><_0xB5317599>1</_0xB5317599><_0xA0261F91>0</_0xA0261F91><_0x8DE4F2EC>2</_0x8DE4F2EC><_0x718A6BBB>3</_0x718A6BBB><_0xC2C2DD36>true</_0xC2C2DD36><_0xEC4371EB>true</_0xEC4371EB><_0x92DD759A>false</_0x92DD759A><_0x54EC9205>false</_0x54EC9205><_0x6486DFB5>0</_0x6486DFB5><_0xF491C702>0</_0xF491C702><_0x9630D3F2>0</_0x9630D3F2><_0xD1D691E1>0</_0xD1D691E1><_0xF64255A6>0</_0xF64255A6><_0xA86B0450>0</_0xA86B0450></Item>",
    LayXml="<Item type=\"_0x86CDF3DF\"><name>{LAY}</name><_0xB13F2C2F>0x81E2E108</_0xB13F2C2F><layout>0x54DB98DE</layout><sticker>{DEF}</sticker><_0x1903684E>0x976A1E79</_0x1903684E><_0x9887498B>0x00000000</_0x9887498B><_0xA9EFF306>0</_0xA9EFF306><_0xB407FDAA>true</_0xB407FDAA><_0x303E50EE>false</_0x303E50EE><_0x59D230C8>false</_0x59D230C8><_0xE7D9C738>false</_0xE7D9C738><_0x5D166796>false</_0x5D166796></Item>",
    PartXml="<Item type=\"_0x0CAEF606\"><name>{PART}</name><slot>0x574AC2CD</slot><_0x73B59518>0xEB53D30C</_0x73B59518><_0x756CB465>0x00000000</_0x756CB465><_0x7A5C560D>0x00000000</_0x7A5C560D><elements n=\"0\" /><_0x61E1E572 n=\"7\"><Item>0x2352681F</Item><Item>0xC17F3876</Item><Item>0xAEF6C6D9</Item><Item>0x756FF715</Item><Item>0x66C01908</Item><Item>0x5FE2933E</Item><Item>{LAY}</Item></_0x61E1E572><_0x5F648F4F hex=\"1\">4000000000020000</_0x5F648F4F></Item>"},
   new VinylSlotInfo{Id="front",Label="Parabrisas delantero",List="0xBBAF185C",CanvasW=512,CanvasH=64,
    DefXml="<Item type=\"_0xED9CF5DF\"><name>{DEF}</name><_0x3950A760 hex=\"1\">{TEXREV}</_0x3950A760><_0xAA79DF8A hex=\"1\">31c455e1a94fadff</_0xAA79DF8A><_0xB35F9888 hex=\"1\">0000000000000000</_0xB35F9888><_0x9DBBD803>4289374893</_0x9DBBD803><_0x9B5DCD73>4290690750</_0x9B5DCD73><_0xB5752AE0>4290690750</_0xB5752AE0><_0x9E679616>4290690750</_0x9E679616><_0x9A8A7565>1</_0x9A8A7565><_0x27CF98D0>0</_0x27CF98D0><_0x9E3BA458>1</_0x9E3BA458><_0xFEB2332A>1</_0xFEB2332A><_0xC30B87F0>0</_0xC30B87F0><_0xB5317599>0</_0xB5317599><_0xA0261F91>0</_0xA0261F91><_0x8DE4F2EC>3</_0x8DE4F2EC><_0x718A6BBB>2</_0x718A6BBB><_0xC2C2DD36>true</_0xC2C2DD36><_0xEC4371EB>true</_0xEC4371EB><_0x92DD759A>false</_0x92DD759A><_0x54EC9205>true</_0x54EC9205><_0x6486DFB5>0</_0x6486DFB5><_0xF491C702>0</_0xF491C702><_0x9630D3F2>0</_0x9630D3F2><_0xD1D691E1>0</_0xD1D691E1><_0xF64255A6>0</_0xF64255A6><_0xA86B0450>0</_0xA86B0450></Item>",
    LayXml="<Item type=\"_0x86CDF3DF\"><name>{LAY}</name><_0xB13F2C2F>0xD7A2CCF7</_0xB13F2C2F><layout>0xD7A2CCF7</layout><sticker>{DEF}</sticker><_0x1903684E>0x94E18E5B</_0x1903684E><_0x9887498B>0x00000000</_0x9887498B><_0xA9EFF306>0</_0xA9EFF306><_0xB407FDAA>true</_0xB407FDAA><_0x303E50EE>false</_0x303E50EE><_0x59D230C8>false</_0x59D230C8><_0xE7D9C738>false</_0xE7D9C738><_0x5D166796>false</_0x5D166796></Item>",
    PartXml="<Item type=\"_0x0CAEF606\"><name>{PART}</name><slot>0xAE6293FD</slot><_0x73B59518>0x00000000</_0x73B59518><_0x756CB465>0x00000000</_0x756CB465><_0x7A5C560D>0x00000000</_0x7A5C560D><elements n=\"0\" /><_0x61E1E572 n=\"1\"><Item>{LAY}</Item></_0x61E1E572><_0x5F648F4F hex=\"1\">0000000000000000</_0x5F648F4F></Item>"},
   new VinylSlotInfo{Id="side",Label="Ventanillas laterales",List="0x40EE6953",CanvasW=256,CanvasH=128,
    DefXml="<Item type=\"_0xED9CF5DF\"><name>{DEF}</name><_0x3950A760 hex=\"1\">{TEXREV}</_0x3950A760><_0xAA79DF8A hex=\"1\">31c455e1a94fadff</_0xAA79DF8A><_0xB35F9888 hex=\"1\">0000000000000000</_0xB35F9888><_0x9DBBD803>4292468965</_0x9DBBD803><_0x9B5DCD73>4291348680</_0x9B5DCD73><_0xB5752AE0>0</_0xB5752AE0><_0x9E679616>0</_0x9E679616><_0x9A8A7565>1</_0x9A8A7565><_0x27CF98D0>0</_0x27CF98D0><_0x9E3BA458>1</_0x9E3BA458><_0xFEB2332A>1</_0xFEB2332A><_0xC30B87F0>0</_0xC30B87F0><_0xB5317599>1</_0xB5317599><_0xA0261F91>0</_0xA0261F91><_0x8DE4F2EC>1</_0x8DE4F2EC><_0x718A6BBB>1</_0x718A6BBB><_0xC2C2DD36>true</_0xC2C2DD36><_0xEC4371EB>true</_0xEC4371EB><_0x92DD759A>false</_0x92DD759A><_0x54EC9205>true</_0x54EC9205><_0x6486DFB5>0</_0x6486DFB5><_0xF491C702>0</_0xF491C702><_0x9630D3F2>0</_0x9630D3F2><_0xD1D691E1>0</_0xD1D691E1><_0xF64255A6>0</_0xF64255A6><_0xA86B0450>0</_0xA86B0450></Item>",
    LayXml="<Item type=\"_0x86CDF3DF\"><name>{LAY}</name><_0xB13F2C2F>0xB4DDD6C0</_0xB13F2C2F><layout>0xF8571F35</layout><sticker>{DEF}</sticker><_0x1903684E>0x092C517D</_0x1903684E><_0x9887498B>0x00000000</_0x9887498B><_0xA9EFF306>0</_0xA9EFF306><_0xB407FDAA>true</_0xB407FDAA><_0x303E50EE>false</_0x303E50EE><_0x59D230C8>false</_0x59D230C8><_0xE7D9C738>false</_0xE7D9C738><_0x5D166796>false</_0x5D166796></Item>",
    PartXml="<Item type=\"_0x0CAEF606\"><name>{PART}</name><slot>0xB341236F</slot><_0x73B59518>0x00000000</_0x73B59518><_0x756CB465>0x00000000</_0x756CB465><_0x7A5C560D>0x00000000</_0x7A5C560D><elements n=\"0\" /><_0x61E1E572 n=\"1\"><Item>{LAY}</Item></_0x61E1E572><_0x5F648F4F hex=\"1\">0000000000000000</_0x5F648F4F></Item>"},
   new VinylSlotInfo{Id="sunstrip",Label="Sunstrip (franja superior)",List="0x6332B7B3",CanvasW=1024,CanvasH=128,
    DefXml="<Item type=\"_0xED9CF5DF\"><name>{DEF}</name><_0x3950A760 hex=\"1\">{TEXREV}</_0x3950A760><_0xAA79DF8A hex=\"1\">31c455e1a94fadff</_0xAA79DF8A><_0xB35F9888 hex=\"1\">0000000000000000</_0xB35F9888><_0x9DBBD803>4288354144</_0x9DBBD803><_0x9B5DCD73>4284362530</_0x9B5DCD73><_0xB5752AE0>4288354144</_0xB5752AE0><_0x9E679616>0</_0x9E679616><_0x9A8A7565>1</_0x9A8A7565><_0x27CF98D0>0</_0x27CF98D0><_0x9E3BA458>1</_0x9E3BA458><_0xFEB2332A>1</_0xFEB2332A><_0xC30B87F0>0</_0xC30B87F0><_0xB5317599>1</_0xB5317599><_0xA0261F91>0</_0xA0261F91><_0x8DE4F2EC>3</_0x8DE4F2EC><_0x718A6BBB>2</_0x718A6BBB><_0xC2C2DD36>true</_0xC2C2DD36><_0xEC4371EB>true</_0xEC4371EB><_0x92DD759A>false</_0x92DD759A><_0x54EC9205>true</_0x54EC9205><_0x6486DFB5>0</_0x6486DFB5><_0xF491C702>0</_0xF491C702><_0x9630D3F2>0</_0x9630D3F2><_0xD1D691E1>0</_0xD1D691E1><_0xF64255A6>0</_0xF64255A6><_0xA86B0450>0</_0xA86B0450></Item>",
    LayXml="<Item type=\"_0x86CDF3DF\"><name>{LAY}</name><_0xB13F2C2F>0xAD473873</_0xB13F2C2F><layout>0xAD473873</layout><sticker>{DEF}</sticker><_0x1903684E>0x94E18E5B</_0x1903684E><_0x9887498B>0x00000000</_0x9887498B><_0xA9EFF306>0</_0xA9EFF306><_0xB407FDAA>true</_0xB407FDAA><_0x303E50EE>false</_0x303E50EE><_0x59D230C8>false</_0x59D230C8><_0xE7D9C738>false</_0xE7D9C738><_0x5D166796>false</_0x5D166796></Item>",
    PartXml="<Item type=\"_0x0CAEF606\"><name>{PART}</name><slot>0x6AE72F96</slot><_0x73B59518>0x620D14E8</_0x73B59518><_0x756CB465>0x00000000</_0x756CB465><_0x7A5C560D>0x00000000</_0x7A5C560D><elements n=\"0\" /><_0x61E1E572 n=\"1\"><Item>{LAY}</Item></_0x61E1E572><_0x5F648F4F hex=\"1\">8000000000000000</_0x5F648F4F></Item>"}
  };
  public static VinylSlotInfo VinylSlotById(string id){
   foreach(var v in VinylSlots)if(v.Id==id)return v;return VinylSlots[0];}
  static string ReverseHexBytes(string h){
   var sb=new StringBuilder();for(int i=h.Length-2;i>=0;i-=2)sb.Append(h.Substring(i,2));return sb.ToString();}
  static string HexOf(byte[] b,int off,int len){
   var sb=new StringBuilder();for(int i=0;i<len;i++)sb.Append(b[off+i].ToString("x2"));return sb.ToString();}
  // Compone el PNG del vinilo sobre el lienzo real del slot: recorta el
  // transparente, escala segun el porcentaje elegido y lo ubica segun la
  // posicion elegida dentro del lienzo (eso es posicion/tamano reales: el
  // layout del slot es fijo, el arte dentro del lienzo manda).
  public static Bitmap ComposeVinylCanvas(string imgPath,VinylSlotInfo slot,string position,int scalePct){
   using(var fs=new FileStream(imgPath,FileMode.Open,FileAccess.Read))
   using(var src=new Bitmap(fs)){
    int minX=src.Width,minY=src.Height,maxX=-1,maxY=-1;
    int step=Math.Max(1,Math.Max(src.Width,src.Height)/1024);
    for(int y=0;y<src.Height;y+=step)for(int x=0;x<src.Width;x+=step){
     if(src.GetPixel(x,y).A>10){if(x<minX)minX=x;if(y<minY)minY=y;if(x>maxX)maxX=x;if(y>maxY)maxY=y;}}
    if(maxX<0){minX=0;minY=0;maxX=src.Width-1;maxY=src.Height-1;}
    var crop=new Rectangle(minX,minY,Math.Max(1,maxX-minX+1),Math.Max(1,maxY-minY+1));
    double baseFit=Math.Min(slot.CanvasW*0.62/crop.Width,slot.CanvasH*0.62/crop.Height);
    double fit=baseFit*Math.Max(25,Math.Min(200,scalePct))/100.0;
    int w=Math.Max(1,Math.Min(slot.CanvasW,(int)Math.Round(crop.Width*fit)));
    int h=Math.Max(1,Math.Min(slot.CanvasH,(int)Math.Round(crop.Height*fit)));
    int marginX=Math.Max(2,slot.CanvasW/64),marginY=Math.Max(2,slot.CanvasH/32);
    int px=(slot.CanvasW-w)/2,py=(slot.CanvasH-h)/2;
    string pos=(position??"Centro");
    if(pos=="Abajo")py=slot.CanvasH-h-marginY;
    else if(pos=="Arriba")py=marginY;
    else if(pos=="Izquierda")px=marginX;
    else if(pos=="Derecha")px=slot.CanvasW-w-marginX;
    else if(pos=="Esquina inferior"){px=slot.CanvasW-w-marginX;py=slot.CanvasH-h-marginY;}
    var canvas=new Bitmap(slot.CanvasW,slot.CanvasH,PixelFormat.Format32bppArgb);
    using(var g=Graphics.FromImage(canvas)){
     g.Clear(Color.Transparent);
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(src,new Rectangle(px,py,w,h),crop,GraphicsUnit.Pixel);}
    return canvas;}}
  public static string VinylSourceImage(ModInfo m){
   if(m.Preview!=null&&File.Exists(m.Preview))return m.Preview;
   string scan=m.ScanRoot!=null&&m.ScanRoot.Length>0?m.ScanRoot:m.Source;
   if(File.Exists(scan))return scan;
   if(Directory.Exists(scan)){
    string best=null;long bestLen=-1;
    foreach(var f in Directory.GetFiles(scan,"*",SearchOption.AllDirectories)){
     string lf=f.ToLower();
     if(lf.EndsWith(".png")||lf.EndsWith(".jpg")||lf.EndsWith(".jpeg")){
      long len=new FileInfo(f).Length;if(len>bestLen){bestLen=len;best=f;}}}
    return best;}
   return null;}
  // Genera el paquete vicerpf del vinilo suelto, sin paso manual ni externo.
  public static string GenerateVinylPackage(ModInfo m,string outRoot,Action<string>log,StringBuilder rep,out string pkgName){
   string img=VinylSourceImage(m);
   if(img==null||!File.Exists(img))throw new Exception("No encontre una imagen PNG/JPG usable para el vinilo.");
   var slot=VinylSlotById(m.VinylSlotId);
   string display=(m.DisplayName!=null&&m.DisplayName.Trim().Length>0)?m.DisplayName.Trim():"Vinilo";
   pkgName="focusvi-vinyl-"+SafeName(display,24).Replace('_','-');
   string pkg=Path.Combine(outRoot,pkgName);
   Directory.CreateDirectory(pkg);
   ReportProgress("Generando el paquete del vinilo para "+slot.Label+"…",-1);
   log("Generando paquete de vinilo: slot "+slot.Label+" ("+slot.CanvasW+"x"+slot.CanvasH+"), posicion "+m.VinylPosition+", escala "+m.VinylScalePct+"%.");
   byte[] seed;
   using(var sha=System.Security.Cryptography.SHA256.Create()){
    byte[] imgBytes=File.ReadAllBytes(img);
    byte[] meta=Encoding.UTF8.GetBytes(pkgName+"|"+slot.Id+"|"+m.VinylPosition+"|"+m.VinylScalePct+"|");
    byte[] all=new byte[meta.Length+imgBytes.Length];
    Array.Copy(meta,all,meta.Length);Array.Copy(imgBytes,0,all,meta.Length,imgBytes.Length);
    seed=sha.ComputeHash(all);}
   string tex=HexOf(seed,0,8);
   string newDef="0x"+HexOf(seed,8,4).ToUpper();
   string newLay="0x"+HexOf(seed,12,4).ToUpper();
   string newPart="0x"+HexOf(seed,16,4).ToUpper();
   int lastNibble=int.Parse(tex.Substring(15,1),System.Globalization.NumberStyles.HexNumber);
   string store=(lastNibble%2==0)?"ttdb_vehicles_loose_0_1.ttpf":"ttdb_vehicles_loose_1_1.ttpf";
   string texRel="data/ttdb/vehicles/"+store+"/"+tex+".png";
   string texDir=Path.Combine(pkg,"data","ttdb","vehicles",store);
   Directory.CreateDirectory(texDir);
   using(var canvas=ComposeVinylCanvas(img,slot,m.VinylPosition,m.VinylScalePct))
    canvas.Save(Path.Combine(texDir,tex+".png"),ImageFormat.Png);
   string patchRel="packs.rpf/packs/base/data/vehicles/vehicle_metadata.rpf/common_vehicle.zmt.patch.json";
   string patchDir=Path.Combine(pkg,"packs.rpf","packs","base","data","vehicles","vehicle_metadata.rpf");
   Directory.CreateDirectory(patchDir);
   Func<string,string> fill=t=>t.Replace("{DEF}",newDef).Replace("{LAY}",newLay).Replace("{PART}",newPart).Replace("{TEXREV}",ReverseHexBytes(tex));
   var patch=new StringBuilder();
   patch.Append("{\"patches\":[");
   patch.Append("{\"add\":\"").Append(JsonEsc(fill(slot.DefXml))).Append("\",\"xpath\":\"/*/_0xB411FA7E\"},");
   patch.Append("{\"add\":\"").Append(JsonEsc(fill(slot.LayXml))).Append("\",\"xpath\":\"/*/_0xB411FA7E\"},");
   patch.Append("{\"add\":\"").Append(JsonEsc(fill(slot.PartXml))).Append("\",\"xpath\":\"/*/_0xB411FA7E\"},");
   patch.Append("{\"add\":\"<Item>").Append(newPart).Append("</Item>\",\"xpath\":\"/*/_0xB411FA7E/Item[name='").Append(slot.List).Append("']/_0xBF340AAB\"}");
   patch.Append("]}");
   File.WriteAllText(Path.Combine(patchDir,"common_vehicle.zmt.patch.json"),patch.ToString(),new UTF8Encoding(false));
   string manifest="{\"name\":\""+JsonEsc(pkgName)+"\",\"version\":\"1.0\",\"author\":\"FocusFV\",\"description\":\""+
    JsonEsc("Vinyl sticker addon ("+slot.Label+") generated by Focus VI Mod Loader")+
    "\",\"build\":\"1.0.2.1\",\"files\":[\""+texRel+"\",\""+patchRel+"\"]}";
   File.WriteAllText(Path.Combine(pkg,"vicerpf-mod.json"),manifest,new UTF8Encoding(false));
   rep.AppendLine("Paquete vinilo generado: "+pkg);
   rep.AppendLine("Slot: "+slot.Label+" lista "+slot.List+" textura "+tex+" en "+store);
   rep.AppendLine("Posicion "+m.VinylPosition+" escala "+m.VinylScalePct+"% lienzo "+slot.CanvasW+"x"+slot.CanvasH);
   return pkg;}
  static string InstallVinylAddon(ModInfo m,Action<string>log,StringBuilder rep,out string installedName){
   string stamp=DateTime.Now.ToString("yyyyMMddHHmmssfff");
   string autoDir=Path.Combine(m.Stage,"vinyl-"+stamp);Directory.CreateDirectory(autoDir);
   string pkgName;string pkg=GenerateVinylPackage(m,autoDir,log,rep,out pkgName);
   string name;InstallPackageDir(m,pkg,log,rep,out name);
   installedName=name.Length>0?name:pkgName;
   return installedName;}
  // ===== Registro en Menyoo (names.json) =====
  // Menyoo lista los vehiculos/peds por hash name64 en menyooStuff/names.json;
  // un addon instalado pero no registrado no aparece en la busqueda (Rescan
  // lo cuenta pero no lo muestra). La app registra cada addon que instala y
  // repara los ya instalados que falten, con respaldo .bak del archivo.
  public static string MenyooNamesPath{get{return RunnerReady?Path.Combine(ModsDir,"menyooStuff","names.json"):"";}}
  static string Name64Hash(string model,Action<string>log){
   try{
    string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
    string output;int code=RunTool(vicerpf,"hash name64 "+Q(model.ToLower()),null,x=>{},60000,out output);
    if(code!=0)return null;
    var mm=Regex.Match(output,"0x[0-9A-Fa-f]{16}");
    return mm.Success?mm.Value.ToLower():null;
   }catch{return null;}}
  public static string RegisterMenyoo(string kind,string model,string display,Action<string>log){
   try{
    if(model==null||model.Length==0||!RunnerReady)return "";
    string path=MenyooNamesPath;
    if(!File.Exists(path))return "";
    string hash=Name64Hash(model,log);
    if(hash==null)return "";
    string text=File.ReadAllText(path,Encoding.UTF8);
    if(text.IndexOf("\""+hash+"\"",StringComparison.OrdinalIgnoreCase)>=0){
     RememberMenyoo(model,hash);return hash;}
    string section=kind=="ped"?"\"peds\"":"\"vehicles\"";
    int idx=text.IndexOf(section,StringComparison.Ordinal);
    if(idx<0)return "";
    int brace=text.IndexOf('{',idx);
    if(brace<0)return "";
    string nl=text.Contains("\r\n")?"\r\n":"\n";
    string entry=kind=="ped"
     ?nl+"    \""+hash+"\": {\"model\": \""+JsonEsc(model)+"\", \"name\": \""+JsonEsc(display)+"\", \"category\": \"npc\"},"
     :nl+"    \""+hash+"\": \""+JsonEsc(display)+"\",";
    string bak=path+".bak-focusvi-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");if(File.Exists(bak))bak=bak+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
    File.Copy(path,bak,false);
    string updated=text.Substring(0,brace+1)+entry+text.Substring(brace+1);
    // Validar que el JSON sigue parseando antes de escribir.
    var ser=new JavaScriptSerializer();ser.MaxJsonLength=int.MaxValue;
    if(!(ser.DeserializeObject(updated) is Dictionary<string,object>))return "";
    string tmp=path+".focusvi-new";
    File.WriteAllText(tmp,updated,new UTF8Encoding(false));
    File.Replace(tmp,path,null);
    RememberMenyoo(model,hash);
    if(log!=null)log("Registrado en Menyoo (names.json): "+model+" "+hash+" — respaldo en "+bak);
    return hash;
   }catch(Exception ex){if(log!=null)log("Aviso Menyoo: no pude registrar "+model+": "+ex.Message);return "";}}
  static string MenyooCachePath{get{return Path.Combine(AppRoot,"menyoo-registered.txt");}}
  static void RememberMenyoo(string model,string hash){
   try{
    Directory.CreateDirectory(AppRoot);
    string line=model.ToLower()+"|"+hash;
    if(File.Exists(MenyooCachePath)&&File.ReadAllText(MenyooCachePath).Contains(line))return;
    File.AppendAllText(MenyooCachePath,line+"\r\n",new UTF8Encoding(false));
   }catch{}}
  static bool MenyooRemembered(string model){
   try{return File.Exists(MenyooCachePath)&&File.ReadAllText(MenyooCachePath).Contains(model.ToLower()+"|");}
   catch{return false;}}
  // Repara addons ya instalados por la app que Menyoo no conoce todavia.
  static bool MenyooAlreadyHas(string model,Action<string>log){
   try{
    string hash=Name64Hash(model,log);if(hash==null)return false;
    string text=File.ReadAllText(MenyooNamesPath,Encoding.UTF8);
    if(text.IndexOf("\""+hash+"\"",StringComparison.OrdinalIgnoreCase)>=0){
     RememberMenyoo(model,hash);return true;}}catch{}
   return false;}
  static int RegisterMenyooIfMissing(string kind,string model,string display,Action<string>log){
   if(model==null||model.Trim().Length==0)return 0;
   model=model.Trim().ToLowerInvariant();
   if(!Regex.IsMatch(model,"^[a-z0-9_]{2,24}$"))return 0;
   if(MenyooRemembered(model)||MenyooAlreadyHas(model,log))return 0;
   if(display==null||display.Trim().Length==0)display=model;
   return RegisterMenyoo(kind,model,display,log).Length>0?1:0;}
  static string PrettifyManifestName(string name){
   string n=Regex.Replace(name??"","[-_]+"," ").Trim();
   if(n.Length==0)return name??"";
   var words=n.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
   for(int i=0;i<words.Length;i++)
    if(words[i].Length>1&&!Regex.IsMatch(words[i],"^[0-9]+$"))
     words[i]=char.ToUpperInvariant(words[i][0])+words[i].Substring(1);
   return string.Join(" ",words);}
  static int RepairMenyooFromMetaRoot(string root,Action<string>log){
   int done=0;
   if(root==null||!Directory.Exists(root))return 0;
   foreach(var dir in Directory.GetDirectories(root)){
    string folder=Path.GetFileName(dir);
    if(folder.EndsWith(".disabled"))continue;
    string meta=Path.Combine(dir,"focusvi-meta.txt");
    if(!File.Exists(meta))continue;
    string cat="",disp=folder,mode="",addon=folder;
    foreach(var line in File.ReadAllLines(meta)){
     if(line.StartsWith("category="))cat=line.Substring(9);
     else if(line.StartsWith("name="))disp=line.Substring(5);
     else if(line.StartsWith("mode="))mode=line.Substring(5);
     else if(line.StartsWith("addon="))addon=line.Substring(6);}
    if(mode=="reemplazo")continue;
    if(addon==null||addon.Trim().Length==0)addon=folder;
    if(cat=="Vehículos")done+=RegisterMenyooIfMissing("vehicle",addon,disp,log);
    else if(cat=="Ropa")done+=RegisterMenyooIfMissing("ped",addon,disp,log);}
   return done;}
  static int RepairMenyooFromRegistry(Action<string>log){
   int done=0;
   try{
    var reg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    if(reg==null)return 0;
    foreach(var mo in JsonList(reg,"mods")){
     var mod=mo as Dictionary<string,object>;if(mod==null)continue;
     foreach(var co in JsonList(mod,"cars")){
      var car=co as Dictionary<string,object>;if(car==null)continue;
      string model=JsonStr(car,"name");string shown=JsonStr(car,"shown");
      done+=RegisterMenyooIfMissing("vehicle",model,shown.Length>0?shown:PrettifyManifestName(model),log);}}
   }catch{}
   return done;}
  // Manifiestos externos (ej. Fiat Uno instalado directo en levels/packs por
  // fuera de Focus VI): derivar el modelo desde cars, vehicle_metadata o el
  // .zft, y registrarlo en Menyoo. Ropa/vinilos sin auto no se registran.
  static int RepairMenyooFromManifests(Action<string>log){
   int done=0;
   var roots=new List<string>();
   if(ModsDir.Length>0)roots.Add(ModsDir);
   try{roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));}catch{}
   foreach(string root in roots){
    if(!Directory.Exists(root))continue;
    var stack=new Stack<KeyValuePair<string,int>>();
    stack.Push(new KeyValuePair<string,int>(root,0));
    int visited=0;
    while(stack.Count>0&&visited<4000){
     var cur=stack.Pop();visited++;string dir=cur.Key;int depth=cur.Value;
     string mf=Path.Combine(dir,"vicerpf-mod.json");
     if(File.Exists(mf)){
      try{
       // Paquetes del registro ya se cubren por registry/meta; aca van los externos.
       string packagesRoot=Path.Combine(ModsDir,"vicerpf","packages");
       bool inPackages=dir.StartsWith(packagesRoot,StringComparison.OrdinalIgnoreCase);
       if(!inPackages){
        var man=ReadJsonDict(mf);
        if(man!=null){
         string manName=JsonStr(man,"name");
         var files=new List<string>();
         foreach(var fo in JsonList(man,"files"))files.Add((fo??"").ToString().Replace('\\','/'));
         bool clothingOrVinyl=false;
         foreach(var f in files){
          string lf=f.ToLowerInvariant();
          if(lf.Contains("decorations_")||lf.Contains("/ttdb/peds/")||lf.Contains("stickers"))clothingOrVinyl=true;}
         var models=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
         foreach(var co in JsonList(man,"cars")){
          var car=co as Dictionary<string,object>;if(car==null)continue;
          string model=JsonStr(car,"name").ToLowerInvariant();
          string shown=JsonStr(car,"shown");
          if(model.Length>0)models[model]=shown.Length>0?shown:PrettifyManifestName(manName);}
         if(models.Count==0&&!clothingOrVinyl){
          foreach(var f in files){
           string lf=f.ToLowerInvariant();
           var vm=Regex.Match(lf,"vehicle_metadata\\.rpf/([a-z0-9_]{2,24})/");
           if(vm.Success)models[vm.Groups[1].Value]=PrettifyManifestName(manName);
           if(lf.EndsWith(".zft")){
            string bn=Path.GetFileNameWithoutExtension(lf);
            if(bn.EndsWith("_mid"))bn=bn.Substring(0,bn.Length-4);else if(bn.EndsWith("_hi"))bn=bn.Substring(0,bn.Length-3);
            if(bn.Length>=2&&bn!="vehicle"&&bn!="car"&&bn!="preview"&&!bn.Contains("wheel"))
             models[bn]=PrettifyManifestName(manName);}}}
         foreach(var kv in models)
          done+=RegisterMenyooIfMissing("vehicle",kv.Key,kv.Value,log);}}
      }catch{}}
     if(depth>=3)continue;
     try{foreach(var sub in Directory.GetDirectories(dir)){
       string sn=Path.GetFileName(sub).ToLowerInvariant();
       if(sn=="node_modules"||sn==".git"||sn=="cache"||sn=="menyoostuff"||sn=="carswap")continue;
       if(sn.StartsWith("test-")||sn.StartsWith("test_")||sn.Contains("-test")||sn.Contains("_test")||sn=="tests"||sn=="test")continue;
       stack.Push(new KeyValuePair<string,int>(sub,depth+1));}}catch{}}}
   return done;}
  // Repara addons ya instalados que Menyoo no conoce todavia: loose, marcador,
  // registro vicerpf y manifiestos externos.
  public static int RepairMenyooRegistrations(Action<string>log){
   int done=0;
   try{
    if(!RunnerReady||!File.Exists(MenyooNamesPath))return 0;
    done+=RepairMenyooFromMetaRoot(Path.Combine(ModsDir,"loose"),log);
    done+=RepairMenyooFromMetaRoot(Path.Combine(ModsDir,"vicerpf","focusvi-meta"),log);
    done+=RepairMenyooFromRegistry(log);
    done+=RepairMenyooFromManifests(log);
   }catch{}
   return done;}
  static bool IsDirectChild(string path,string parent){
   try{if(path==null||parent==null||path.Length==0||parent.Length==0)return false;
    string p=Path.GetFullPath(path).TrimEnd('\\');
    string q=Path.GetFullPath(parent).TrimEnd('\\');
    return string.Equals(Path.GetDirectoryName(p),q,StringComparison.OrdinalIgnoreCase);}catch{return false;}}
  public static bool RegistryHas(string name){
   try{string reg=Path.Combine(ModsDir,"vicerpf","mods.json");if(!File.Exists(reg))return false;
    string json=File.ReadAllText(reg);int at=json.IndexOf("\"mods\"");if(at<0)return false;
    foreach(Match mm in Regex.Matches(json.Substring(at),"\"name\"\\s*:\\s*\"([^\"]+)\""))
     if(string.Equals(mm.Groups[1].Value,name,StringComparison.OrdinalIgnoreCase))return true;}catch{}
   return false;}
  public static void RemoveMenyoo(string model,Action<string>log){
   try{
    if(model==null||model.Length==0||!RunnerReady||!File.Exists(MenyooNamesPath))return;
    string hash=Name64Hash(model,log);if(hash==null)return;
    string text=File.ReadAllText(MenyooNamesPath,Encoding.UTF8);
    if(text.IndexOf("\""+hash+"\"",StringComparison.OrdinalIgnoreCase)<0)return;
    string updated=Regex.Replace(text,"(?m)^[ \\t]*\""+Regex.Escape(hash)+"\"\\s*:\\s*(?:\\{[^\\r\\n]*\\}|\"[^\"]*\")\\s*,?\\r?\\n?","");
    var ser=new JavaScriptSerializer();ser.MaxJsonLength=int.MaxValue;
    if(!(ser.DeserializeObject(updated) is Dictionary<string,object>))return;
    string bak=MenyooNamesPath+".bak-focusvi-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");if(File.Exists(bak))bak=bak+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
    File.Copy(MenyooNamesPath,bak,false);
    string tmp=MenyooNamesPath+".focusvi-new";
    File.WriteAllText(tmp,updated,new UTF8Encoding(false));File.Replace(tmp,MenyooNamesPath,null);
    try{if(File.Exists(MenyooCachePath)){
      var keep=new List<string>();foreach(var line in File.ReadAllLines(MenyooCachePath))
       if(!line.StartsWith(model.ToLower()+"|"))keep.Add(line);
      File.WriteAllLines(MenyooCachePath,keep.ToArray(),new UTF8Encoding(false));}}catch{}
    if(log!=null)log("Quitado de Menyoo: "+model+" "+hash);
   }catch(Exception ex){if(log!=null)log("Aviso Menyoo al borrar: "+ex.Message);}}
  static HashSet<string> RegistryNames(){
   var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   try{var reg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    if(reg!=null)foreach(var mo in JsonList(reg,"mods")){
     var mod=mo as Dictionary<string,object>;
     if(mod!=null)names.Add(JsonStr(mod,"name"));}}catch{}
   return names;}
  static bool RegistryArchiveUsedByOthers(string archive,string excludeName){
   try{var reg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
    if(reg==null)return false;
    foreach(var mo in JsonList(reg,"mods")){
     var mod=mo as Dictionary<string,object>;if(mod==null)continue;
     if(JsonStr(mod,"name").Equals(excludeName,StringComparison.OrdinalIgnoreCase))continue;
     foreach(var fo in JsonList(mod,"files")){
      string f=(fo??"").ToString().Replace('\\','/');
      if(f.StartsWith(archive+"/",StringComparison.OrdinalIgnoreCase))return true;}}
   }catch{return true;}
   return false;}
  // Fusion de borrado aislado: staging ya reconstruido SIN el mod a borrar.
  // Reemplaza solo los .rpf reconstruidos, quita solo ese registro y verifica
  // que los demas siguen. Respaldo/journal temporales hasta verificar.
  public static string MergeDeleteStaging(string staging,string name,Action<string>log,string backupOverride){
   bool resume=backupOverride!=null&&backupOverride.Length>0&&Directory.Exists(backupOverride);
   string stamp=DateTime.Now.ToString("yyyyMMddHHmmss");
   string backupRoot=resume?backupOverride:Path.Combine(ModsDir,"vicerpf","backups-focusvi",stamp+"-delete-"+SafeName(name,24));
   Directory.CreateDirectory(backupRoot);
   var preNames=RegistryNames();
   try{Directory.CreateDirectory(Path.GetDirectoryName(PendingDeletePath));
    File.WriteAllText(PendingDeletePath,
     "staging="+staging+"\r\nname="+name+"\r\nbackup="+backupRoot+"\r\nstarted="+DateTime.Now.ToString("s")+"\r\n",
     new UTF8Encoding(false));}catch{}
   if(!resume||!File.Exists(Path.Combine(backupRoot,"vicerpf","mods.json"))){
    BackupInto(Path.Combine(ModsDir,"vicerpf","mods.json"),backupRoot,@"vicerpf\mods.json");
    BackupInto(Path.Combine(ModsDir,"vicerpf","loose.json"),backupRoot,@"vicerpf\loose.json");}
   BackupInto(Path.Combine(ModsDir,"loose",name),backupRoot,Path.Combine("loose",name));
   BackupInto(Path.Combine(ModsDir,"vicerpf","packages",name),backupRoot,Path.Combine(@"vicerpf\packages",name));
   BackupInto(Path.Combine(ModsDir,"vicerpf","focusvi-meta",name),backupRoot,Path.Combine(@"vicerpf\focusvi-meta",name));
   var stageReg=ReadJsonDict(Path.Combine(staging,"vicerpf","mods.json"));
   var stageNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   if(stageReg!=null)foreach(var mo in JsonList(stageReg,"mods")){
    var mod=mo as Dictionary<string,object>;if(mod!=null)stageNames.Add(JsonStr(mod,"name"));}
   string stageRpf=Path.Combine(staging,"rpf");
   var rpfFiles=new List<string>();long rpfTotal=0;
   if(Directory.Exists(stageRpf))foreach(var f in Directory.GetFiles(stageRpf,"*",SearchOption.AllDirectories)){
    rpfFiles.Add(f);rpfTotal+=new FileInfo(f).Length;}
   if(rpfFiles.Count==0&&stageNames.Count>0)
    throw new Exception("La reconstrucción aislada no generó archivos para conservar los demás mods; no borré "+name+" ni toqué el runner.");
   ReportProgress("Guardando el borrado en "+RunnerName+"…",-1);
   var swaps=new List<KeyValuePair<string,string>>();
   long doneBytes=0;int lastPct=-1;
   foreach(var f in rpfFiles){
    string rel=f.Substring(stageRpf.Length).TrimStart('\\');
    string dest=Path.Combine(ModsDir,"rpf",rel);
    string tmp=dest+".focusvi-new";
    CopyFileProgress(f,tmp,"Guardando en "+RunnerName,log,doneBytes,rpfTotal,ref lastPct);
    doneBytes+=new FileInfo(f).Length;
    swaps.Add(new KeyValuePair<string,string>(tmp,dest));}
   foreach(var kv in swaps){
    string dest=kv.Value;string rel=dest.Substring(Path.Combine(ModsDir,"rpf").Length).TrimStart('\\');
    if(File.Exists(dest)){
     string bak=Path.Combine(backupRoot,"rpf",rel);
     Directory.CreateDirectory(Path.GetDirectoryName(bak));
     if(File.Exists(bak))bak=bak+"."+DateTime.Now.ToString("yyyyMMddHHmmssfff");
     try{File.Move(dest,bak);}
     catch{int lp=-1;CopyFileProgress(dest,bak,"Respaldando "+rel,log,0,new FileInfo(dest).Length,ref lp);File.Delete(dest);}}
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    File.Move(kv.Key,dest);}
   // Si ya no queda ningun mod Focus VI y nadie mas usa data/packs, esos
   // overlay reconstruidos salen tambien (al respaldo temporal, verificados).
   var removedArchives=new List<string>();
   if(stageNames.Count==0){
    foreach(string archive in new[]{"data.rpf","packs.rpf"}){
     string dest=Path.Combine(ModsDir,"rpf",archive);
     bool inStaging=false;
     foreach(var f in rpfFiles)if(Path.GetFileName(f).Equals(archive,StringComparison.OrdinalIgnoreCase))inStaging=true;
     if(!inStaging&&File.Exists(dest)&&!RegistryArchiveUsedByOthers(archive,name)){
      string bak=Path.Combine(backupRoot,"rpf",archive);
      Directory.CreateDirectory(Path.GetDirectoryName(bak));
      if(File.Exists(bak))bak=bak+"."+DateTime.Now.ToString("yyyyMMddHHmmssfff");
      File.Move(dest,bak);removedArchives.Add(archive);}}}
   // Registro: sale solo el borrado; legado y demas quedan intactos.
   var realReg=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"));
   if(realReg==null)throw new Exception("No pude leer el registro para completar el borrado; queda respaldo temporal en "+backupRoot);
   var mods=new List<object>();
   foreach(var mo in JsonList(realReg,"mods")){
    var mod=mo as Dictionary<string,object>;
    if(mod!=null&&JsonStr(mod,"name").Equals(name,StringComparison.OrdinalIgnoreCase))continue;
    mods.Add(mo);}
   realReg["mods"]=mods.ToArray();
   var deployed=new List<object>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var d in JsonList(realReg,"deployed")){
    string ds=(d??"").ToString();
    if(removedArchives.Contains(ds))continue;
    if(ds.Length>0&&seen.Add(ds))deployed.Add(ds);}
   if(stageReg!=null)foreach(var d in JsonList(stageReg,"deployed")){
    string ds=(d??"").ToString();if(ds.Length>0&&seen.Add(ds))deployed.Add(ds);}
   realReg["deployed"]=deployed.ToArray();
   WriteJsonDict(Path.Combine(ModsDir,"vicerpf","mods.json"),realReg);
   var realLoose=ReadJsonDict(Path.Combine(ModsDir,"vicerpf","loose.json"));
   if(realLoose!=null&&realLoose.ContainsKey(name)){
    realLoose.Remove(name);
    WriteJsonDict(Path.Combine(ModsDir,"vicerpf","loose.json"),realLoose);}
   // Verificacion antes de limpiar paquete/loose/marcador.
   var problems=new List<string>();
   if(RegistryHas(name))problems.Add(name+" sigue en el registro");
   var postNames=RegistryNames();
   foreach(var pre in preNames)
    if(!pre.Equals(name,StringComparison.OrdinalIgnoreCase)&&!postNames.Contains(pre))
     problems.Add("se perdió el registro de "+pre);
   foreach(var f in rpfFiles){
    string rel=f.Substring(stageRpf.Length).TrimStart('\\');
    string dest=Path.Combine(ModsDir,"rpf",rel);
    if(!File.Exists(dest))problems.Add("falta mods\\rpf\\"+rel);
    else if(new FileInfo(dest).Length!=new FileInfo(f).Length)problems.Add("mods\\rpf\\"+rel+" quedó con otro tamaño");}
   if(problems.Count>0)
    throw new Exception("El borrado aislado copió archivos pero la verificación falló: "+string.Join("; ",problems.ToArray())+". Queda registrado para reanudar; respaldo temporal en "+backupRoot);
   string pkg=Path.Combine(ModsDir,"vicerpf","packages",name);
   try{if(Directory.Exists(pkg)&&IsDirectChild(pkg,Path.Combine(ModsDir,"vicerpf","packages")))Directory.Delete(pkg,true);}catch{}
   try{if(File.Exists(PendingDeletePath))File.Delete(PendingDeletePath);}catch{}
   long freed=0;
   try{freed=DeleteOwnTree(backupRoot)+DeleteOwnTree(staging);}catch{}
   if(log!=null)log("Borrado aislado verificado: "+name+" fuera, los demás mods siguen registrados. Temporales propios limpiados: "+(freed/1048576.0).ToString("0.0")+" MB.");
   return "ruta aislada verificada";}
  static string DeleteInstalledModFallback(string name,Action<string>log,string originalOutput){
   string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
   string staging=Path.Combine(WorkRoot,"delete-"+SafeName(name,24)+"-staging");
   try{if(Directory.Exists(staging))DeleteOwnTree(staging);}catch{}
   Directory.CreateDirectory(staging);
   ReportProgress("Cuidando tus mods instalados…",-1);
   if(log!=null)log("vicerpf no puede releer una geometría legada al desinstalar; reconstruyo aislado sin "+name+" y fusiono solo ese borrado, sin tocar tus otros mods…");
   SeedAddonStaging(staging,name,log);
   string output;int code=RunTool(vicerpf,"mod redeploy --mods "+Q(staging)+" "+Q(GameDir),null,log,1800000,out output);
   if(code!=0){
    try{DeleteOwnTree(staging);}catch{}
    throw new Exception("Desinstalar "+name+" falló por la geometría legada y también la reconstrucción aislada (código "+code+"): "+Tail(output,1200)+". No afirmo que haya quedado borrado.");}
   return MergeDeleteStaging(staging,name,log,"");}
  public static string ResumePendingDelete(Action<string>log){
   var j=ReadPendingDelete();string staging,name,backup;
   if(!j.TryGetValue("staging",out staging)||!j.TryGetValue("name",out name)||staging.Length==0||name.Length==0)
    throw new Exception("Hay un borrado pendiente pero su registro está incompleto; no toco nada.");
   if(!Directory.Exists(staging))
    throw new Exception("El borrado pendiente de "+name+" no se puede reanudar: ya no está la etapa "+staging+".");
   j.TryGetValue("backup",out backup);
   MergeDeleteStaging(staging,name,log,backup??"");
   try{string loose=Path.Combine(ModsDir,"loose",name);
    if(Directory.Exists(loose)&&IsDirectChild(loose,Path.Combine(ModsDir,"loose")))Directory.Delete(loose,true);
    string marker=Path.Combine(ModsDir,"vicerpf","focusvi-meta",name);
    if(Directory.Exists(marker)&&IsDirectChild(marker,Path.Combine(ModsDir,"vicerpf","focusvi-meta")))Directory.Delete(marker,true);}catch{}
   RemoveMenyoo(name,log);
   try{CleanupOwnTemporaries("");}catch{}
   return "BORRADO (reanudado y verificado) "+name+" de "+RunnerName+". Qué sigue: reiniciá "+RunnerName+".";}
  // Borra una instalacion completa: registro vicerpf por uninstall (reconstruye
  // los archivos del juego), loose suelto a mano, paquete huerfano aclarado.
  // Nunca borra el archivo de origen del usuario ni un manifiesto externo.
  public static string DeleteInstalledMod(string name,string category,bool hasRegistry,string looseDir,string packageDir,string markerDir,Action<string>log){
   if(!RunnerReady)throw new Exception("Primero elegí la carpeta del runner.");
   if(HasPendingMerge)throw new Exception("Hay una instalación interrumpida para reanudar; completala antes de borrar.");
   if(HasPendingDelete)throw new Exception("Hay un borrado interrumpido para reanudar; completalo antes de borrar otro.");
   if(name==null||name.Trim().Length==0||name.Contains("\\")||name.Contains("/"))throw new Exception("Nombre de mod inválido.");
   ReportProgress("Guardando todo en su lugar…",-1);
   if(hasRegistry){
    if(GameDir.Length==0||!Directory.Exists(GameDir))throw new Exception("No encontré la carpeta del juego en launcher.ini; no borré nada.");
    string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
    string output;int code=RunTool(vicerpf,"mod uninstall --mods "+Q(ModsDir)+" "+Q(GameDir)+" "+Q(name),null,log,1800000,out output);
    if(code!=0&&(output.Contains("position axis order")||output.Contains("does not read as one")))
     DeleteInstalledModFallback(name,log,output);
    else RequireToolOk(code,"Desinstalar "+name,output);
    if(RegistryHas(name))throw new Exception("El desinstalador terminó pero "+name+" sigue en el registro; no limpié nada más.");
   }else if(looseDir!=null&&looseDir.Length>0&&Directory.Exists(looseDir)){
    if(!IsDirectChild(looseDir,Path.Combine(ModsDir,"loose")))throw new Exception("Ruta loose insegura; no borré nada.");
    Directory.Delete(looseDir,true);
   }else if(packageDir!=null&&packageDir.Length>0&&Directory.Exists(packageDir)){
    if(!IsDirectChild(packageDir,Path.Combine(ModsDir,"vicerpf","packages")))throw new Exception("Ruta de paquete insegura; no borré nada.");
    Directory.Delete(packageDir,true);
    return "BORRADO el paquete guardado "+name+". No estaba registrado en el juego, así que no había nada que desinstalar de los archivos del juego. Tu archivo de origen no se tocó.";
   }else throw new Exception("No encontré componentes borrables de "+name+"; no se tocó nada.");
   // Limpieza posterior solo tras exito verificado.
   try{string loose=Path.Combine(ModsDir,"loose",name);
    if(Directory.Exists(loose)&&IsDirectChild(loose,Path.Combine(ModsDir,"loose")))Directory.Delete(loose,true);
    if(Directory.Exists(loose+".disabled")&&IsDirectChild(loose+".disabled",Path.Combine(ModsDir,"loose")))Directory.Delete(loose+".disabled",true);}catch{}
   try{if(markerDir!=null&&markerDir.Length>0&&Directory.Exists(markerDir)&&
     IsDirectChild(markerDir,Path.Combine(ModsDir,"vicerpf","focusvi-meta")))Directory.Delete(markerDir,true);}catch{}
   RemoveMenyoo(name,log);
   try{CleanupOwnTemporaries("");}catch{}
   return "BORRADO "+name+" de "+RunnerName+". Se quitaron su registro, su paquete y su carpeta loose si los tenía. Tu archivo de origen no se borró, así que podés reinstalarlo cuando quieras.\r\n\r\nQué sigue: reiniciá "+RunnerName+" para que el juego lo deje de cargar.";}
  // Reinstala desde el paquete ya guardado en el runner (upgrade en el lugar).
  public static string ReinstallPackage(string name,string category,string display,Action<string>log){
   string pkg=Path.Combine(ModsDir,"vicerpf","packages",name);
   if(!Directory.Exists(pkg)||!File.Exists(Path.Combine(pkg,"vicerpf-mod.json")))
    throw new Exception("No hay paquete guardado para reinstalar "+name+".");
   var m=new ModInfo{Source=pkg,Game="Paquete GTA VI",Category=category,DisplayName=display,AddonName=name,
    InstallKind="package",PackageDir=pkg,PackageName=name,Stage=Path.Combine(WorkRoot,"reinstall-"+SafeName(name,24))};
   Directory.CreateDirectory(m.Stage);
   var rep=new StringBuilder();string installed;
   InstallPackageDir(m,pkg,log,rep,out installed);
   try{
    string stampLine="installedat="+DateTime.Now.ToString("o");
    foreach(string md in new[]{Path.Combine(ModsDir,"loose",name),Path.Combine(ModsDir,"vicerpf","focusvi-meta",name)}){
     if(md.Contains("focusvi-meta"))Directory.CreateDirectory(md);
     if(!Directory.Exists(md))continue;
     string metaPath=Path.Combine(md,"focusvi-meta.txt");
     var lines=new List<string>();
     if(File.Exists(metaPath))foreach(var line in File.ReadAllLines(metaPath))
      if(!line.StartsWith("installedat="))lines.Add(line);
     if(lines.Count==0){lines.Add("name="+display);lines.Add("category="+category);lines.Add("addon="+name);lines.Add("mode=addon");}
     lines.Add(stampLine);
     File.WriteAllLines(metaPath,lines.ToArray(),new UTF8Encoding(false));}
   }catch{}
   if(category=="Vehículos")RegisterMenyoo("vehicle",name,display,log);
   else if(category=="Ropa")RegisterMenyoo("ped",name,display,log);
   try{CleanupOwnTemporaries(m.Stage);}catch{}
   return "INSTALADO de nuevo "+display+" ("+name+") desde su paquete guardado.\r\n\r\nQué sigue: reiniciá "+RunnerName+".";}
  static string InstallPackageDir(ModInfo m,string packageDir,Action<string>log,StringBuilder rep,out string installedName){
   if(!RunnerReady)throw new Exception("Primero elegí la carpeta del runner con «Cambiar ruta».");
   if(GameDir.Length==0||!Directory.Exists(GameDir))throw new Exception("No encontré la carpeta del juego GTA VI en launcher.ini del runner.");
   string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
   string stamp=DateTime.Now.ToString("yyyyMMddHHmmssfff");
   string autoDir=Path.Combine(m.Stage,"package-"+stamp);Directory.CreateDirectory(autoDir);
   string pkg=packageDir;
   if(!File.Exists(Path.Combine(pkg,"vicerpf-mod.json"))){
    string layout=FindLayoutRoot(packageDir);
    pkg=Path.Combine(autoDir,"package-layout");Directory.CreateDirectory(pkg);
    foreach(var f in Directory.GetFiles(layout,"*",SearchOption.AllDirectories)){
     string rel=f.Substring(layout.Length).TrimStart('\\');
     if(rel==".focusvi-done")continue;
     string dest=Path.Combine(pkg,rel);Directory.CreateDirectory(Path.GetDirectoryName(dest));
     File.Copy(f,dest,true);}
    string initName=SafeName(m.DisplayName.Length>0?m.DisplayName:m.Model,24);
    string initOut;log("Generando manifiesto del paquete "+initName+"…");
    int initCode=RunTool(vicerpf,"mod init --name "+Q(initName)+" --author FocusFV --description "+Q(m.Category+" instalado con Focus VI Mod Loader")+" --game "+Q(GameDir)+" "+Q(pkg),null,log,600000,out initOut);
    rep.AppendLine("mod init: "+Tail(initOut,2000));RequireToolOk(initCode,"Manifiesto del paquete",initOut);}
   installedName=ManifestName(pkg);
   if(installedName.Length==0)installedName=SafeName(m.DisplayName,24);
   string checkOut;log("Chequeando el paquete "+installedName+"…");
   int checkCode=RunTool(vicerpf,"mod check --mods "+Q(ModsDir)+" "+Q(GameDir)+" "+Q(pkg),null,log,600000,out checkOut);
   rep.AppendLine("mod check ("+checkCode+"): "+Tail(checkOut,3000));
   FixModsJsonBom(log,rep);
   ReportProgress("Instalando paquete "+installedName+" en el runner (puede tardar minutos;). No cierres la ventana.",-1);
   log("Instalando paquete "+installedName+" en el runner (puede tardar minutos;)…");
   string output;int code=RunTool(vicerpf,"mod install --mods "+Q(ModsDir)+" "+Q(GameDir)+" "+Q(pkg),null,log,1800000,out output);
   rep.AppendLine("mod install: "+Tail(output,3000));
   if(code!=0&&(output.Contains("position axis order")||output.Contains("does not read as one"))){
    log("vicerpf no puede releer un mod legado ya instalado; instalo el paquete aislado y fusiono solo lo nuevo, sin tocar tus mods instalados…");
    rep.AppendLine("Fallback aislado por geometria legada no legible para vicerpf 0.16.");
    string staging=Path.Combine(autoDir,"staging-mods");
    SeedAddonStaging(staging,installedName,log);
    string stageOutput;
    int stageCode=RunTool(vicerpf,"mod install --mods "+Q(staging)+" "+Q(GameDir)+" "+Q(pkg),null,log,1800000,out stageOutput);
    rep.AppendLine("mod install (staging): "+Tail(stageOutput,3000));
    if(stageCode!=0)throw new Exception("Instalación del paquete falló (código "+code+") y también la ruta aislada (código "+stageCode+"): "+Tail(stageOutput,1200));
    MergeAddonStaging(staging,installedName,log,rep,"",m.Category);
   }else{RequireToolOk(code,"Instalación del paquete",output);VerifyRegistered(installedName,false,log,rep);}
   return installedName;}
  static string InstallPedAddon(ModInfo m,Action<string>log,StringBuilder rep,out string installedName){
   if(!RunnerReady)throw new Exception("Primero elegí la carpeta del runner con «Cambiar ruta».");
   if(GameDir.Length==0||!Directory.Exists(GameDir))throw new Exception("No encontré la carpeta del juego GTA VI en launcher.ini del runner.");
   string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
   string pedName=m.AddonName!=null&&m.AddonName.Length>0?SafeName(m.AddonName,24):SafeName(m.DisplayName.Length>0?m.DisplayName:m.Model,24);
   if((m.AddonName==null||m.AddonName.Length==0)&&!pedName.StartsWith("focusvi_")&&pedName.Length<=18)pedName="focusvi_"+pedName;
   installedName=pedName;
   string stamp=DateTime.Now.ToString("yyyyMMddHHmmssfff");
   string autoDir=Path.Combine(m.Stage,"ped-"+stamp);Directory.CreateDirectory(autoDir);
   string pedDir=Path.Combine(autoDir,"ped-out");
   string input=m.Source;
   string scan=m.ScanRoot!=null&&m.ScanRoot.Length>0?m.ScanRoot:m.Source;
   if(!(File.Exists(input)&&(input.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)||input.EndsWith(".oiv",StringComparison.OrdinalIgnoreCase)))){
    input=scan;
    if(Directory.Exists(scan)){
     string ydd=null;long best=-1;
     foreach(var f in Directory.GetFiles(scan,"*.ydd",SearchOption.AllDirectories)){
      long len=0;try{len=new FileInfo(f).Length;}catch{}
      if(len>best){best=len;ydd=f;}}
     if(ydd!=null){
      string baseNoExt=Path.Combine(Path.GetDirectoryName(ydd),Path.GetFileNameWithoutExtension(ydd));
      if(File.Exists(baseNoExt+".yft")||File.Exists(baseNoExt+".ytd"))input=ydd;}}}
   log("Convirtiendo ropa/ped GTA V a ped addon "+pedName+"…");
   string output;
   int code=RunTool(vicerpf,"gta5 addon-ped --game "+Q(GameDir)+" --out "+Q(pedDir)+" --name "+Q(pedName)+" "+Q(input),null,log,1200000,out output);
   rep.AppendLine("gta5 addon-ped: "+Tail(output,4000));
   RequireToolOk(code,"Conversión de ropa/ped GTA V",output);
   FixModsJsonBom(log,rep);
   ReportProgress("Instalando "+pedName+" en "+RunnerName+"…",-1);
   log("Instalando el ped addon en el runner…");
   code=RunTool(vicerpf,"ped install --mods "+Q(ModsDir)+" "+Q(GameDir)+" "+Q(pedDir),null,log,1800000,out output);
   rep.AppendLine("ped install: "+Tail(output,3000));
   if(code!=0&&(output.Contains("position axis order")||output.Contains("does not read as one"))){
    log("vicerpf no puede releer un mod legado; instalo el ped aislado y fusiono solo lo nuevo…");
    string staging=Path.Combine(autoDir,"staging-mods");
    SeedAddonStaging(staging,pedName,log);
    string stageOutput;
    int stageCode=RunTool(vicerpf,"ped install --mods "+Q(staging)+" "+Q(GameDir)+" "+Q(pedDir),null,log,1800000,out stageOutput);
    rep.AppendLine("ped install (staging): "+Tail(stageOutput,3000));
    if(stageCode!=0)throw new Exception("Instalación del ped falló (código "+code+") y también la ruta aislada (código "+stageCode+"): "+Tail(stageOutput,1200));
    MergeAddonStaging(staging,pedName,log,rep,"","Ropa");
   }else{RequireToolOk(code,"Instalación del ped addon",output);VerifyRegistered(pedName,false,log,rep);}
   return pedName;}
  static string InstallMapAddon(ModInfo m,Action<string>log,StringBuilder rep,out string installedName){
   if(!RunnerReady)throw new Exception("Primero elegí la carpeta del runner con «Cambiar ruta».");
   if(GameDir.Length==0||!Directory.Exists(GameDir))throw new Exception("No encontré la carpeta del juego GTA VI en launcher.ini del runner.");
   string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
   string mapName=SafeName(m.DisplayName.Length>0?m.DisplayName:m.Model,24);
   if(!mapName.StartsWith("focusvi_")&&mapName.Length<=18)mapName="focusvi_"+mapName;
   installedName=mapName;
   string stamp=DateTime.Now.ToString("yyyyMMddHHmmssfff");
   string autoDir=Path.Combine(m.Stage,"map-"+stamp);Directory.CreateDirectory(autoDir);
   string mapOut=Path.Combine(autoDir,"map-pack");
   string scan=m.ScanRoot!=null&&m.ScanRoot.Length>0?m.ScanRoot:m.Source;
   string point=MapPointOverride!=null&&MapPointOverride.Trim().Length>0?MapPointOverride.Trim():"0,0,50";
   log("Convirtiendo mapa GTA V a lugar addon "+mapName+" en "+point+"…");
   string output;
   int code=RunTool(vicerpf,"gta5 addon-map --game "+Q(GameDir)+" --name "+Q(mapName)+" --at "+Q(point)+" --out "+Q(mapOut)+" "+Q(scan),null,log,1800000,out output);
   rep.AppendLine("gta5 addon-map: "+Tail(output,4000));
   RequireToolOk(code,"Conversión del mapa GTA V",output);
   string pkg=mapOut;
   if(!File.Exists(Path.Combine(pkg,"vicerpf-mod.json"))){
    foreach(var f in Directory.GetFiles(mapOut,"vicerpf-mod.json",SearchOption.AllDirectories)){pkg=Path.GetDirectoryName(f);break;}}
   string pkgName;InstallPackageDir(m,pkg,log,rep,out pkgName);
   installedName=pkgName.Length>0?pkgName:mapName;
   return installedName;}

  // 1.6.5: el esqueleto y la metadata tienen que ser del MISMO auto.
  // vicerpf solo convierte carrocerias GTA V sobre banshee/zion2/feroci/
  // boxville/double; registrar el addon copiando otro auto mezclaba puertas,
  // vidrios y ruedas de dos autos. Aca se elige el esqueleto compatible por
  // puertas traseras / tipo, y ese mismo auto es la base del addon.
  static string SkeletonDonorFor(ModInfo m,string donor){
   string d=(donor??"").ToLowerInvariant();
   if(d=="banshee"||d=="zion2"||d=="feroci"||d=="boxville"||d=="double")return d;
   string type=DonorType(d);
   if(type=="moto")return "double";
   if(type=="van"||type=="truck"||type=="bus")return "boxville";
   try{
    foreach(string g in Preview3D.YftGroupNames(m.ModelFile)){
     if(g.Contains("door_dside_r")||g.Contains("door_pside_r")||g.Contains("door_lr")||g.Contains("door_rr")||g.Contains("door_rear"))return "feroci";
    }
   }catch{}
   if(type=="sedan"||type=="suv")return "feroci";
   return "banshee";}
  static bool IsDonorVisibleBone(string raw){
   string n=(raw??"").Trim().ToLowerInvariant();
   if(n.Length==0)return false;
   // Mecanica que tiene que quedar: ruedas, suspension, colision y raiz.
   if(n=="chassis"||n.StartsWith("wheel_")||n.StartsWith("wheel")&&n.Contains("hub"))return false;
   string[] keep={"sus_","suspension","shock","strut","hub_","brakedisc","caliper","driveshaft",
    "anti_roll","camber","spacer_wheel","link_","steer_parent","steer_mover","fuel_tank","collision","col_"};
   foreach(var k in keep)if(n.StartsWith(k)||n.Contains(k))return false;
   string[] exact={"bodyshell","bonnet","boot","grill","aerial","interior","windscreen","windscreen_r",
    "chassis_lowlod","chassis_dummy","body_storage","cargo_volume","splitter","spoiler_1","mod_spoiler_attach",
    "exhaust","fuel_cap","radiator","radiator_mesh","engine","engineblock","engine_mesh","dashglow","dials",
    "screenglow","radio","steeringwheel","steeringcolumn","shifter_head","handbrake","brake","gas","mirror",
    "trans_ext_bonnet","trans_ext_left","trans_ext_right","slipstream_l","slipstream_r"};
   foreach(var e in exact)if(n==e)return true;
   string[] prefixes={"bumper_","door_","doorcard_","handle_","window_","wing_","archliner_",
    "headlight","taillight","brakelight","indicator_","foglight","drlight","reversinglight","platelight","plate_",
    "mirror_","mirrorglass","seat_","sunvisor_","sunroof","roof","spoiler","wiper_","exhaust_pipe","engine_fan",
    "deform_skinbone","trans_ext_","bonnet_","boot_","bootlight","interiorlight","neon_","mod_plaque","mod_towing","overheat",
    "exhaust_","engine_belt","subframe","mod_attach","brake_mover","gas_mover","handbrake_mover","radiator_"};
   foreach(var pre in prefixes)if(n.StartsWith(pre))return true;
   return false;}
  static string[] DonorVisibleBones(string donorGlb){
   var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   string[] fallback={"bodyshell","bonnet","boot","bumper_f","bumper_r",
    "door_dside_f","door_dside_r","door_pside_f","door_pside_r","windscreen","windscreen_r","interior",
    "wing_lf","wing_rf","grill","archliner_lf","archliner_rf","aerial","chassis_lowlod","chassis_dummy",
    "body_storage","cargo_volume","headlightcase_lf","headlightcase_rf","headlight_l","headlight_r",
    "taillight_l","taillight_r","indicator_lf","indicator_rf","indicator_lr","indicator_rr",
    "reversinglight_l","reversinglight_r","brakelight_l","brakelight_r","mirror","mirror_l","mirror_r",
    "window_lf","window_rf","window_lr","window_rr","plate_f","plate_r","splitter","spoiler_1",
    "sunroof_f","wiper_arm_l","wiper_arm_r","exhaust","fuel_cap","radiator","dials","dashglow","screenglow"};
   foreach(var b in fallback)set.Add(b);
   try{
    if(donorGlb!=null&&File.Exists(donorGlb)){
     byte[] bytes=File.ReadAllBytes(donorGlb);string json="";
     if(bytes.Length>20&&bytes[0]==0x67&&bytes[1]==0x6C&&bytes[2]==0x54&&bytes[3]==0x46){
      int jsonLen=BitConverter.ToInt32(bytes,12);
      if(jsonLen>0&&20+jsonLen<=bytes.Length)json=Encoding.UTF8.GetString(bytes,20,jsonLen);}
     else json=File.ReadAllText(donorGlb,Encoding.UTF8);
     foreach(Match mm in Regex.Matches(json,"\\\"name\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"")){
      string name=mm.Groups[1].Value;
      if(IsDonorVisibleBone(name))set.Add(name);}}
   }catch{}
   var list=new List<string>(set);list.Sort(StringComparer.OrdinalIgnoreCase);
   return list.ToArray();}
  static void ValidateCarSplitFit(string output,StringBuilder rep){
   try{
    var scales=new List<double[]>();
    foreach(Match mm in Regex.Matches(output??"","\"scale\"\\s*:\\s*\\[\\s*([0-9.eE+-]+)\\s*,\\s*([0-9.eE+-]+)\\s*,\\s*([0-9.eE+-]+)\\s*\\]")){
     double x,y,z;
     if(double.TryParse(mm.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out x)
      &&double.TryParse(mm.Groups[2].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out y)
      &&double.TryParse(mm.Groups[3].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out z))
      scales.Add(new[]{x,y,z});}
    foreach(var sc in scales){
     double mn=Math.Min(sc[0],Math.Min(sc[1],sc[2]));
     double mx=Math.Max(sc[0],Math.Max(sc[1],sc[2]));
     rep.AppendLine("car-split scale: "+sc[0].ToString("0.###",CultureInfo.InvariantCulture)+", "
      +sc[1].ToString("0.###",CultureInfo.InvariantCulture)+", "+sc[2].ToString("0.###",CultureInfo.InvariantCulture));
     if(mn<=0||mx/mn>1.35||mn<0.5||mx>1.9)
      throw new Exception("El ajuste al donante deformaba el auto (escala "
       +sc[0].ToString("0.00",CultureInfo.InvariantCulture)+" x "
       +sc[1].ToString("0.00",CultureInfo.InvariantCulture)+" x "
       +sc[2].ToString("0.00",CultureInfo.InvariantCulture)
       +"). No lo instalé aplastado ni estirado; revisá el modelo/origen.");}
    string low=(output??"").ToLowerInvariant();
    if(low.Contains("scaled unevenly")||low.Contains("escalado desparejo"))
     throw new Exception("El ajuste al donante escalaba los ejes desparejos y deformaba el auto. No lo instalé así.");
   }catch(Exception ex){
    if(ex.Message!=null&&(ex.Message.Contains("deformaba")||ex.Message.Contains("desparejos")))throw;
    rep.AppendLine("Aviso validacion car-split: "+ex.Message);}}
  static string ConvertAutomatic(ModInfo m,string donor,bool replace,string name,Action<string>log,StringBuilder rep,out string installedName){
   var sw=Stopwatch.StartNew();
   if(!RunnerReady)throw new Exception("Primero elegí la carpeta del runner con «Cambiar ruta».");
   if(GameDir.Length==0||!Directory.Exists(GameDir))throw new Exception("No encontré la carpeta del juego GTA VI en launcher.ini del runner; sin eso no puedo usar el donante "+donor+".");
   donor=Sanitize(donor).Replace("-","_");
   string target=replace?donor:SafeAddonName(name);
   installedName=replace?"reemplazo_"+donor:target;
   string stamp=DateTime.Now.ToString("yyyyMMddHHmmssfff");
   string autoDir=Path.Combine(m.Stage,"auto-"+stamp);Directory.CreateDirectory(autoDir);
   var files=new List<KeyValuePair<string,string>>();
   bool gta5=m.ModelFile.EndsWith(".yft",StringComparison.OrdinalIgnoreCase);
   bool gta5Generic=gta5&&!replace;
   bool useGeneric=!gta5||gta5Generic;
   string skeleton=gta5?SkeletonDonorFor(m,donor):donor;
   // Ruta nativa anterior (luces sin textura propia): queda como referencia,
   // el addon GTA V ahora va por cuerpo generico + gta5 addon --body.
   if(false&&gta5&&!replace){
    // Addon GTA V nativo: vicerpf arma el paquete completo (carroceria +
    // metadata del MISMO esqueleto). Nada de body + car copy de otro auto.
    string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
    string inputDir=Path.Combine(autoDir,"gta5-input");Directory.CreateDirectory(inputDir);
    string baseNoExt=Path.Combine(Path.GetDirectoryName(m.ModelFile),Path.GetFileNameWithoutExtension(m.ModelFile));
    foreach(string suf in new[]{".yft","_hi.yft",".ytd"}){
     string src=baseNoExt+suf;
     if(File.Exists(src))File.Copy(src,Path.Combine(inputDir,Path.GetFileName(src)),true);}
    // todos los .ytd junto al modelo (luces/detalles pueden venir aparte)
    try{foreach(var f in Directory.GetFiles(Path.GetDirectoryName(m.ModelFile),"*.ytd")){
     string dest=Path.Combine(inputDir,Path.GetFileName(f));
     if(!File.Exists(dest))File.Copy(f,dest,false);}}catch{}
    // remapeo de shaders: paint abusado -> trim/lamp, para que vicerpf
    // no decime la carroceria (caso Bora 215k tris de "paint")
    try{foreach(var f in Directory.GetFiles(inputDir,"*.yft")){
     string tmp=f+".remap";
     int changed=Preview3D.RemapVehicleShaders(f,tmp);
     if(changed>0&&File.Exists(tmp)){File.Copy(tmp,f,true);log("Materiales corregidos: "+changed+" shaders de pintura reclasificados (trim/luces).");rep.AppendLine("Shaders remapeados en "+Path.GetFileName(f)+": "+changed);}
     try{if(File.Exists(tmp))File.Delete(tmp);}catch{}}}catch{}
    // metas del mod (vehicles/handling/carcols...) si vinieron en el paquete
    try{
     if(m.ScanRoot!=null&&Directory.Exists(m.ScanRoot)){
      foreach(var f in Directory.GetFiles(m.ScanRoot,"*.meta",SearchOption.AllDirectories)){
       string dest=Path.Combine(inputDir,Path.GetFileName(f));
       if(!File.Exists(dest))File.Copy(f,dest,false);}}
    }catch{}
    string pkgDir=Path.Combine(autoDir,"gta5-addon-pkg");
    ReportProgress("Convirtiendo GTA V como addon sobre esqueleto "+skeleton+" (puertas/vidrios del mismo auto)…",-1);
    log("Convirtiendo GTA V como addon sobre esqueleto "+skeleton+"…");
    string output;int code=RunTool(vicerpf,"gta5 addon --to "+Q(skeleton)+" --name "+Q(target)+" --shown "+Q(m.DisplayName.Length>0?m.DisplayName:target)+" --game "+Q(GameDir)+" --out "+Q(pkgDir)+" "+Q(inputDir),null,log,900000,out output);
    rep.AppendLine("gta5 addon ("+skeleton+"): "+Tail(output,6000));
    RequireToolOk(code,"Conversion GTA V addon",output);
    string lookWrong="";
    foreach(var line in output.Split(new[]{'\r','\n'}))
     if(line.ToLower().Contains("will look wrong")||line.ToLower().Contains("don't fit")||line.ToLower().Contains("doesn't fit"))
      lookWrong+="\r\n- "+line.Trim();
    string installedPkg;InstallPackageDir(m,pkgDir,log,rep,out installedPkg);
    installedName=installedPkg.Length>0?installedPkg:target;
    string secsA=(sw.ElapsedMilliseconds/1000.0).ToString("0.00");
    return "CONVERTIDO E INSTALADO como addon "+installedName+" en "+secsA+" s (esqueleto "+skeleton+")."
     +"\r\n\r\nQue sigue: reinicia el runner y spawnealo con tu trainer (Menyoo o Kerosene) por nombre o hash: "+installedName+"."
     +(TrainerName.Length>0?" Trainer detectado en tu runner: "+TrainerName+".":" Ojo: no detecte trainer en tu runner, asi que todavia no lo vas a poder spawnear.")
     +"\r\n\r\nOjo honesto: la carroceria es del mod; ruedas, colision, manejo, sonido y acabados salen del "+skeleton+". La pintura queda de un solo color, las luces no conservan su textura propia y faltan insignias/diales/liveries; las puertas abren sobre las bisagras del "+skeleton+", asi que pueden quedar unos cm corridas."+(lookWrong.Length>0?"\r\nAvisos del conversor:"+lookWrong:"");
   }
   if(gta5&&replace){
    // Reemplazo GTA V: body sobre el esqueleto compatible, instalado loose
    // sobre ese mismo auto (no sobre un tercero).
    string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
    string bodyDir=Path.Combine(autoDir,"body");Directory.CreateDirectory(bodyDir);
    string hi="";string baseNoExt=Path.Combine(Path.GetDirectoryName(m.ModelFile),Path.GetFileNameWithoutExtension(m.ModelFile));
    if(File.Exists(baseNoExt+"_hi.yft"))hi=baseNoExt+"_hi.yft";
    target=skeleton;installedName="reemplazo_"+skeleton;
    ReportProgress("Convirtiendo carroceria GTA V a .zft sobre esqueleto "+skeleton+"…",-1);
    log("Convirtiendo carroceria GTA V a .zft sobre esqueleto "+skeleton+"…");
    string bodyModel=m.ModelFile;
    try{string remapped=Path.Combine(autoDir,Path.GetFileName(m.ModelFile));
     if(Preview3D.RemapVehicleShaders(m.ModelFile,remapped)>0&&File.Exists(remapped))bodyModel=remapped;
     if(hi.Length>0){string remappedHi=Path.Combine(autoDir,Path.GetFileName(hi));
      if(Preview3D.RemapVehicleShaders(hi,remappedHi)>0&&File.Exists(remappedHi))hi=remappedHi;}}catch{}
    string args="gta5 body --game "+Q(GameDir)+" --donor "+Q(skeleton)+" --out "+Q(bodyDir)+" --name "+Q(target)+(hi.Length>0?" --hi "+Q(hi):"")+" "+Q(bodyModel);
    string output;int code=RunTool(vicerpf,args,null,log,900000,out output);
    rep.AppendLine("gta5 body ("+skeleton+"): "+Tail(output,6000));
    RequireToolOk(code,"Conversion GTA V",output);
    foreach(string suf in new[]{"","_mid","_hi"}){string f=Path.Combine(bodyDir,target+suf+".zft");if(File.Exists(f))files.Add(new KeyValuePair<string,string>(f,target+suf+".zft"));}
    if(files.Count==0)throw new Exception("vicerpf no genero archivos .zft para "+target+".");
   }
   if(useGeneric){
    Directory.CreateDirectory(ConvertedDir);
    string glb=Path.Combine(ConvertedDir,(replace?donor+"_reemplazo":target)+".glb");
    var gsw=Stopwatch.StartNew();
    if(m.ModelFile.EndsWith(".glb",StringComparison.OrdinalIgnoreCase))File.Copy(m.ModelFile,glb,true);
    else{log("Leyendo el modelo…");var tris=LoadTris(m);if(tris==null||tris.Count==0)throw new Exception("El modelo no trae geometría legible.");log("Preparando "+tris.Count+" triángulos…");Generic3D.ExportGlb(tris,glb,target);}
    log("Modelo intermedio listo en "+(gsw.ElapsedMilliseconds/1000.0).ToString("0.00")+" s; sigo solo hasta .zft…");
    rep.AppendLine("GLB intermedio: "+glb);
    string vicerpf=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
    string genericDonor=gta5?skeleton:donor;
    string output;int code=RunTool(vicerpf,"find "+Q(GameDir)+" "+Q(genericDonor+".zft"),null,log,600000,out output);
    RequireToolOk(code,"Búsqueda del donante",output);
    string entry="";foreach(var line in output.Split(new[]{'\r','\n'})){string t=line.Trim();if(t.EndsWith("/"+genericDonor+".zft",StringComparison.OrdinalIgnoreCase)){entry=t;break;}}
    if(entry.Length==0)throw new Exception("No encontré el donante "+genericDonor+".zft en los archivos del juego.");
    rep.AppendLine("Donante entry: "+entry);
    string donorGlbDir=Path.Combine(autoDir,"donor-glb");Directory.CreateDirectory(donorGlbDir);
    code=RunTool(vicerpf,"convert -o "+Q(donorGlbDir)+" "+Q(entry),GameDir,log,600000,out output);
    rep.AppendLine("donor convert: "+Tail(output,1000));RequireToolOk(code,"Conversión del donante",output);
    string donorGlb="";foreach(var f in Directory.GetFiles(donorGlbDir,"*.glb",SearchOption.AllDirectories)){donorGlb=f;break;}
    if(donorGlb.Length==0)throw new Exception("No se generó el GLB del donante "+donor+".");
    string core=ToolPath("gta6ts-core.exe.gz","gta6ts-core-0.1.0.exe");
    string splitDir=Path.Combine(autoDir,"split");Directory.CreateDirectory(splitDir);
    log("Separando carrocería/materiales sobre el donante "+(gta5?skeleton:donor)+"…");
    code=RunTool(core,"car-split --fit uniform --game "+Q(GameDir)+" --entry "+Q(entry)+" --donor-glb "+Q(donorGlb)+" --out "+Q(splitDir)+" "+Q(glb),null,log,600000,out output);
    rep.AppendLine("car-split: "+Tail(output,4000));RequireToolOk(code,"Separación del modelo",output);
    ValidateCarSplitFit(output,rep);
    var parts=Directory.GetFiles(splitDir,"*.glb",SearchOption.TopDirectoryOnly);
    if(parts.Length==0)throw new Exception("El conversor no separó ninguna parte del modelo.");
    string entryHi=entry.Substring(0,entry.Length-4)+"_hi.zft";
    string entryMid=entry.Substring(0,entry.Length-4)+"_mid.zft";
    var plan=new StringBuilder();
    plan.Append("{\"models\":[{\"entries\":[\"").Append(JsonEsc(entryHi)).Append("\",\"").Append(JsonEsc(entryMid)).Append("\",\"").Append(JsonEsc(entry)).Append("\"],\"edits\":[{\"bones\":[");
    string[] donorBones=DonorVisibleBones(donorGlb);
    rep.AppendLine("Huesos visibles del donante a quitar ("+donorBones.Length+"): "+string.Join(", ",donorBones));
    for(int bi=0;bi<donorBones.Length;bi++){if(bi>0)plan.Append(",");plan.Append("\"").Append(donorBones[bi]).Append("\"");}
    plan.Append("],\"remove\":true,\"add\":[");
    bool firstPart=true;
    for(int i=0;i<parts.Length;i++){
     string bn=Path.GetFileNameWithoutExtension(parts[i]).ToLower();
     // Ruedas del modelo fuera: quedan las del donante en su sitio; si entran
     // a bodyshell se ven ruedas dobles/corridas.
     if(bn.Contains("wheel")||bn.Contains("tire")||bn.Contains("tyre")||bn.StartsWith("rim")){rep.AppendLine("Parte de rueda del modelo omitida (quedan las del donante): "+bn);continue;}
     string look="#07,09,0a";
     if(bn=="paint"||bn.StartsWith("paint-")||bn.StartsWith("paint_")||bn.StartsWith("paint|"))look="#00";
     else if(bn.Contains("lamp_rear")||bn.Contains("taillight")||bn.Contains("farotrasero")||bn.Contains("lanterna")||bn.Contains("sinaleira")||bn.Contains("brakelight"))look="lamp:red";
     else if(bn.Contains("indicator")||bn.Contains("pisca"))look="lamp:amb";
     else if(bn.Contains("lamp")||bn.Contains("lightsemissive")||bn.Contains("farot")||bn.Contains("headlight"))look="lamp:clear";
     else if(bn.Contains("glass")||bn.Contains("vehglass")||bn.Contains("vidro")||bn.Contains("windscreen")||bn.Contains("window"))look="windscreen";
     else if(bn.Contains("chrome")||bn.Contains("cromo"))look="chrome";
     else if(bn.Contains("metal"))look="metal";
     if(!firstPart)plan.Append(",");firstPart=false;
     plan.Append("{\"from\":\"").Append(JsonEsc(parts[i])).Append("\",\"fromBones\":[],\"matrix\":[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1],\"look\":\"").Append(look).Append("\",\"bone\":\"bodyshell\",\"whole\":true}");}
    plan.Append("]}]}]}");
    string planPath=Path.Combine(autoDir,"plan.json");File.WriteAllText(planPath,plan.ToString(),new UTF8Encoding(false));
    string buildDir=Path.Combine(autoDir,"build");Directory.CreateDirectory(buildDir);
    log("Generando .zft (hi/mid/far)…");
    code=RunTool(core,"part-build --game "+Q(GameDir)+" --plan "+Q(planPath)+" --out "+Q(buildDir),null,log,600000,out output);
    rep.AppendLine("part-build: "+Tail(output,4000));RequireToolOk(code,"Generación .zft",output);
    foreach(var f in Directory.GetFiles(buildDir,"*.zft",SearchOption.AllDirectories)){
     string bn=Path.GetFileNameWithoutExtension(f);string dest=null;
     string gd=gta5?skeleton:donor;
     if(bn.Equals(gd,StringComparison.OrdinalIgnoreCase))dest=target+".zft";
     else if(bn.Equals(gd+"_mid",StringComparison.OrdinalIgnoreCase))dest=target+"_mid.zft";
     else if(bn.Equals(gd+"_hi",StringComparison.OrdinalIgnoreCase))dest=target+"_hi.zft";
     if(dest!=null)files.Add(new KeyValuePair<string,string>(f,dest));}
    if(files.Count==0)throw new Exception("El conversor no generó .zft del donante "+(gta5?skeleton:donor)+".");}
   if(gta5Generic){
    // Cuerpo propio con luces traseras rojas (lamp:red) y delanteras claras:
    // el conversor nativo dejaba todas las luces en un spot claro del donante.
    string vicerpf2=ToolPath("vicerpf.exe.gz","vicerpf-0.16.0.exe");
    string bodyDir2=Path.Combine(autoDir,"gta5-body");Directory.CreateDirectory(bodyDir2);
    foreach(var kv in files){
     string suf2=kv.Value.EndsWith("_hi.zft")?"_hi":kv.Value.EndsWith("_mid.zft")?"_mid":"";
     File.WriteAllBytes(Path.Combine(bodyDir2,target+suf2+".zft"),ConvertZftToLoose(File.ReadAllBytes(kv.Key)));}
    string inputDir2=Path.Combine(autoDir,"gta5-input");Directory.CreateDirectory(inputDir2);
    string baseNoExt2=Path.Combine(Path.GetDirectoryName(m.ModelFile),Path.GetFileNameWithoutExtension(m.ModelFile));
    foreach(string suf in new[]{".yft","_hi.yft",".ytd"}){
     string src2=baseNoExt2+suf;
     if(File.Exists(src2))File.Copy(src2,Path.Combine(inputDir2,Path.GetFileName(src2)),true);}
    try{foreach(var f in Directory.GetFiles(Path.GetDirectoryName(m.ModelFile),"*.ytd")){
     string dest2=Path.Combine(inputDir2,Path.GetFileName(f));
     if(!File.Exists(dest2))File.Copy(f,dest2,false);}}catch{}
    try{
     if(m.ScanRoot!=null&&Directory.Exists(m.ScanRoot)){
      foreach(var f in Directory.GetFiles(m.ScanRoot,"*.meta",SearchOption.AllDirectories)){
       string dest2=Path.Combine(inputDir2,Path.GetFileName(f));
       if(!File.Exists(dest2))File.Copy(f,dest2,false);}}
    }catch{}
    string pkgDir2=Path.Combine(autoDir,"gta5-addon-pkg");
    ReportProgress("Armando el addon GTA V sobre esqueleto "+skeleton+" con luces propias…",-1);
    log("Armando el addon GTA V sobre esqueleto "+skeleton+"…");
    string output2;int code2=RunTool(vicerpf2,"gta5 addon --to "+Q(skeleton)+" --body "+Q(bodyDir2)+" --name "+Q(target)+" --shown "+Q(m.DisplayName.Length>0?m.DisplayName:target)+" --game "+Q(GameDir)+" --out "+Q(pkgDir2)+" "+Q(inputDir2),null,log,900000,out output2);
    rep.AppendLine("gta5 addon --body ("+skeleton+"): "+Tail(output2,6000));
    RequireToolOk(code2,"Conversion GTA V addon",output2);
    string installedPkg2;InstallPackageDir(m,pkgDir2,log,rep,out installedPkg2);
    installedName=installedPkg2.Length>0?installedPkg2:target;
    string secsB=(sw.ElapsedMilliseconds/1000.0).ToString("0.00");
    return "CONVERTIDO E INSTALADO como addon "+installedName+" en "+secsB+" s (esqueleto "+skeleton+")."
     +"\r\n\r\nQue sigue: reinicia el runner y spawnealo con tu trainer (Menyoo o Kerosene) por nombre o hash: "+installedName+"."
     +(TrainerName.Length>0?" Trainer detectado en tu runner: "+TrainerName+".":" Ojo: no detecte trainer en tu runner, asi que todavia no lo vas a poder spawnear.")
     +"\r\n\r\nOjo honesto: la carroceria es del mod con luces traseras rojas y delanteras claras; ruedas, colision, manejo, sonido y acabados salen del "+skeleton+". La pintura queda de un solo color y faltan insignias/diales/liveries; las puertas abren sobre las bisagras del "+skeleton+", asi que pueden quedar unos cm corridas.";}
   rep.AppendLine("Archivos .zft generados: "+files.Count);
   foreach(var kv in files)rep.AppendLine(" - "+kv.Value+" ("+(new FileInfo(kv.Key).Length/1048576.0).ToString("0.0")+" MB)");
   if(replace)installedName=InstallGeneratedLoose(m,files,installedName,log);
   else InstallAddonAutomatic(m,donor,target,files,autoDir,log,rep);
   string secs=(sw.ElapsedMilliseconds/1000.0).ToString("0.00");
   string caveat=gta5?"\r\n\r\nOjo honesto: la carroceria es del mod sobre el esqueleto "+skeleton+"; ruedas, colision, manejo, sonido y acabados salen de ese auto, la pintura queda de un solo color y faltan insignias/diales.":"\r\n\r\nOjo honesto: la carrocería va sobre el esqueleto del donante "+donor+"; ruedas, colisión, manejo, sonido y acabados salen del donante, y las texturas propias pueden no transferirse completas.";
   if(replace)return "CONVERTIDO E INSTALADO loose como REEMPLAZO de "+target+" en "+secs+" s ("+files.Count+" .zft).\r\n\r\nQué sigue: reiniciá el runner. No necesita trainer: el "+target+" aparece en el tráfico viéndose como este mod. Desactivándolo en Mods instalados vuelve el original."+caveat;
   return "CONVERTIDO E INSTALADO como addon "+target+" en "+secs+" s ("+files.Count+" .zft).\r\n\r\nQué sigue: reiniciá el runner y spawnealo con tu trainer (Menyoo o Kerosene) por nombre o hash: "+target+". El addon no aparece en el tráfico ni crea una pestaña propia en el trainer todavía."+(TrainerName.Length>0?" Trainer detectado en tu runner: "+TrainerName+".":" Ojo: no detecté trainer en tu runner, así que todavía no lo vas a poder spawnear.")+caveat;}

  public static string Convert(ModInfo m,string donor,Action<string>log){return Convert(m,donor,log,false);}
  public static string Convert(ModInfo m,string donor,Action<string>log,bool replace){
   var totalSw=Stopwatch.StartNew();
   string addonName=m.AddonName!=null&&m.AddonName.Length>0?m.AddonName:AddonNameFor(m);
   if(!replace)SaveAddonName(m,addonName);
   string name=replace?"reemplazo_"+donor:addonName;
   m.Stage=Path.Combine(WorkRoot,name);Directory.CreateDirectory(m.Stage);
   var rep=new StringBuilder();
   rep.AppendLine("Mod: "+name);rep.AppendLine("Origen: "+m.Source);
   rep.AppendLine("Juego detectado: "+m.Game);
   rep.AppendLine("Categoría: "+m.Category);
   rep.AppendLine(replace?"Modo: REEMPLAZO de "+donor+" (el auto del juego se ve como este mod; se puede desactivar)":"Modo: addon ("+name+"), no reemplaza el modelo original "+m.Model);
   rep.AppendLine((replace?"Auto a reemplazar: ":"Donante sugerido/elegido: ")+donor);
   rep.AppendLine("Archivos: "+m.Files.Count+" ("+(m.Bytes/1048576.0).ToString("0.0")+" MB)");
   foreach(var f in m.Files)rep.AppendLine(" - "+f);
   // INFORME desde el arranque: si se corta a mitad, no queda el informe viejo
   // de un intento anterior como si fuera el resultado de este.
   try{File.WriteAllText(Path.Combine(m.Stage,"INFORME.txt"),
    rep.ToString()+"\r\nEstado: EN CURSO desde "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+". Todavia no se afirma que este instalado.\r\n",Encoding.UTF8);}catch{}
   ReportProgress("Trabajando en "+name+"…",-1);
   string result;
   if(m.InstallKind=="package"||m.InstallKind=="layout"){
    try{
     string installedName;InstallPackageDir(m,m.PackageDir,log,rep,out installedName);name=installedName;
     result="INSTALADO paquete "+installedName+" de "+m.Category+" en el runner (sin paso manual).\r\n\r\nQué sigue: reiniciá el runner. "
      +(m.Category=="Ropa"?"Buscá la prenda/ped en el trainer o el armario según cómo lo exponga el juego; no se promete una pestaña propia."
       :m.Category=="Mapas"?"El lugar nuevo queda donde lo puso el paquete; si no lo ves, revisá Mods instalados y el INFORME.txt."
       :m.Category=="Vinilos"?"El vinilo va sobre cualquier auto: elegilo en el taller/trainer según el slot que trae el paquete."
       :"Revisá Mods instalados para verlo en su categoría.");
    }catch(Exception ex){
     result="No se pudo instalar el paquete automáticamente: "+ex.Message+"\r\n\r\nNo afirmo que haya quedado instalado; revisá Mods instalados y el INFORME.txt de la etapa. No se instaló nada.";
     rep.AppendLine("Error de paquete: "+ex);}
   }else if(m.Category=="Ropa"&&m.InstallKind=="clothing-design"){
    try{
     string installedName;InstallClothingDesign(m,log,rep,out installedName);name=installedName;
     result="INSTALADO tu diseño "+m.DisplayName+" en "+m.ClothingCharacter+" · "+m.ClothingType+".\r\n\r\nQué sigue: reiniciá "+RunnerName+" y ponete esa prenda desde el armario. Reemplaza la prenda lisa de ese slot; tus otros mods no se tocaron.";
    }catch(Exception ex){
     result="No se pudo instalar tu diseño: "+ex.Message;
     rep.AppendLine("Error de diseño de ropa: "+ex);}
   }else if(m.Category=="Ropa"&&m.InstallKind=="ped"){
    try{
     string installedName;InstallPedAddon(m,log,rep,out installedName);name=installedName;
     result="INSTALADO ropa/ped como addon "+installedName+" (sin paso manual).\r\n\r\nQué sigue: reiniciá el runner y spawneá/elegí el ped "+installedName+" con tu trainer"
      +(TrainerName.Length>0?" ("+TrainerName+")":" (no detecté trainer en tu runner)")+" por nombre/hash. Las prendas con variantes toman la de número más bajo de cada tipo; no se promete una pestaña propia en el armario.";
    }catch(Exception ex){
     result="No se pudo convertir/instalar la ropa automáticamente: "+ex.Message+"\r\n\r\nNo afirmo que haya quedado instalada; revisá Mods instalados y el INFORME.txt de la etapa. No se instaló nada.";
     rep.AppendLine("Error de ropa: "+ex);}
   }else if(m.Category=="Mapas"&&m.InstallKind=="map"){
    try{
     string installedName;InstallMapAddon(m,log,rep,out installedName);name=installedName;
     result="INSTALADO mapa como lugar addon "+installedName+" en el punto "+MapPointOverride+" (sin paso manual).\r\n\r\nQué sigue: reiniciá el runner y andá a ese punto del mapa. Si queda flotando o enterrado, reinstalalo confirmando otro punto: el punto inicial es solo un punto de partida.";
    }catch(Exception ex){
     result="No se pudo convertir/instalar el mapa automáticamente: "+ex.Message+"\r\n\r\nNo afirmo que haya quedado instalado; revisá Mods instalados y el INFORME.txt de la etapa. No se instaló nada.";
     rep.AppendLine("Error de mapa: "+ex);}
   }else if(m.Category=="Vinilos"&&m.InstallKind=="vinyl-addon"){
    try{
     string installedName;InstallVinylAddon(m,log,rep,out installedName);name=installedName;
     var slot=VinylSlotById(m.VinylSlotId);
     result="INSTALADO vinilo "+installedName+" en "+slot.Label+" (sin paso manual).\r\n\r\nQué sigue: reiniciá el runner y elegí el sticker en el taller/trainer, en el slot "+slot.Label+". Va sobre cualquier auto que tenga ese slot; la posición y el tamaño son los que elegiste ("+m.VinylPosition+", "+m.VinylScalePct+"%).";
    }catch(Exception ex){
     result="No se pudo generar/instalar el vinilo automáticamente: "+ex.Message+"\r\n\r\nNo afirmo que haya quedado instalado; revisá Mods instalados y el INFORME.txt de la etapa. No se instaló nada.";
     rep.AppendLine("Error de vinilo: "+ex);}
   }else if(m.Category=="Ropa"||m.Category=="Mapas"||m.Category=="Vinilos"){
    rep.AppendLine(m.Category+": "+m.InstallNote+" No se instaló nada.");
    result=m.DisplayName+" es de "+m.Category+". "+(m.InstallNote.Length>0?m.InstallNote:"No trae la estructura necesaria para instalarlo honesto.")+" No se instaló nada.";
   }else if(m.Game.StartsWith("GTA VI")){
    long ms;string installedName;result=InstallLoose(m,name,log,out ms,out installedName,replace,donor);name=installedName;
    rep.AppendLine("Instalación loose: "+ms+" ms");
   }else if(CanConvertToGlb(m)){
    try{
     string installedName;result=ConvertAutomatic(m,donor,replace,name,log,rep,out installedName);name=installedName;
    }catch(Exception ex){
     result="No se pudo convertir/instalar automáticamente: "+ex.Message+"\r\n\r\nNo afirmo que haya quedado instalado; revisá Mods instalados y el INFORME.txt de la etapa. No se instaló nada.";
     rep.AppendLine("Error de conversión automática: "+ex);}
   }else if(m.Game.StartsWith("Assetto")){
    rep.AppendLine("Assetto Corsa .kn5: se lee directo (geometría, materiales y texturas embebidas) y se convierte a GLB. Si el .kn5 viene encriptado por CSP, no se puede leer sin desencriptarlo.");
    result=m.DisplayName+" detectado como Assetto Corsa, pero no se encontró un .kn5 legible (puede estar encriptado por CSP). No se instaló nada.";
   }else if(m.Game.StartsWith("BeamNG")){
    rep.AppendLine("BeamNG: detectado por .jbeam/estructura, pero sin .dae legible en el archivo. Si el mod trae el .dae del auto, arrastralo y se convierte a GLB.");
    result=m.DisplayName+" detectado como BeamNG, sin modelo .dae legible para convertir. No se instaló nada.";
   }else if(m.Game.StartsWith("GTA San")){
    rep.AppendLine("GTA San Andreas .dff: detectado, pero el modelo no trajo geometría legible (puede ser .dff nativo de consola).");
    result=m.DisplayName+" detectado como GTA San Andreas, sin geometría legible en el .dff. No se instaló nada.";
   }else if(m.Game.StartsWith("GTA IV")){
    rep.AppendLine("GTA IV .wft: detectado, pero no se pudo extraer geometría legible del recurso.");
    result="Mod GTA IV detectado, sin geometría legible en el .wft. No se instaló nada.";
   }else if(m.Game.StartsWith("Blender")){
    result="Archivo .blend detectado. Exportalo a .glb/.obj/.fbx desde Blender y convertí ese archivo acá.";
   }else result="Formato no reconocido. Informe en la etapa.";
   // Registro en Menyoo: sin esto el addon no aparece en la busqueda del
   // trainer aunque este instalado (names.json por hash name64).
   try{
    if(result!=null&&result.Contains("INSTALADO")&&!result.StartsWith("No se pudo")&&!replace){
     if(m.Category=="Vehículos")RegisterMenyoo("vehicle",name,m.DisplayName,log);
     else if(m.Category=="Ropa")RegisterMenyoo("ped",name,m.DisplayName,log);}
   }catch{}
   rep.AppendLine();rep.AppendLine("Resultado: "+result);
   rep.AppendLine("Tiempo total: "+totalSw.ElapsedMilliseconds+" ms");
   try{File.WriteAllText(Path.Combine(m.Stage,"INFORME.txt"),rep.ToString(),Encoding.UTF8);}catch{}
   try{
    string meta="name="+m.DisplayName+"\r\ngame="+m.Game+"\r\ncategory="+m.Category+"\r\naddon="+name+"\r\nmode="+(replace?"reemplazo":"addon")+"\r\nreplaces="+(replace?donor:"")+"\r\nmodel="+m.Model+"\r\nsource="+m.Source+"\r\nbytes="+m.Bytes+"\r\ndonor="+donor+"\r\n"
     +(m.Category=="Vinilos"?"vinylslot="+m.VinylSlotId+"\r\nvinylpos="+m.VinylPosition+"\r\nvinylscale="+m.VinylScalePct+"\r\n":"")
     +"installedat="+DateTime.Now.ToString("o")+"\r\ninstallkind="+m.InstallKind+"\r\nclothingcharacter="+m.ClothingCharacter+"\r\nclothingtype="+m.ClothingType+"\r\nclothingdesign="+m.ClothingDesignPath+"\r\nclothingkey="+m.ClothingKey+"\r\nclothingstore="+m.ClothingStore+"\r\nclothingtex="+m.ClothingTex+"\r\nclothingsize="+m.ClothingSize+"\r\nmappoint="+MapPointOverride+"\r\npackagename="+m.PackageName+"\r\n";
    File.WriteAllText(Path.Combine(m.Stage,"focusvi-meta.txt"),meta,Encoding.UTF8);
    string previewSrc=null;
    string cache=PreviewCachePath(m);
    if(File.Exists(cache))previewSrc=cache;
    else if(m.ModelFile!=null){try{long tms;bool thit;string tinfo;var tb=GetPreview3D(m,out tms,out thit,out tinfo);if(tb!=null){tb.Dispose();if(File.Exists(cache))previewSrc=cache;}}catch{}}
    if(previewSrc==null&&m.Preview!=null&&File.Exists(m.Preview))previewSrc=m.Preview;
    if(previewSrc!=null)File.Copy(previewSrc,Path.Combine(m.Stage,"focusvi-preview"+Path.GetExtension(previewSrc).ToLower()),true);
     if(RunnerReady&&result!=null&&result.Contains("INSTALADO")&&!result.StartsWith("No se pudo")){
     // Meta+preview en loose Y en el marcador vicerpf: deteccion y miniatura
     // robustas. (Antes el marcador solo se creaba si el resultado empezaba
     // con INSTALADO, y el addon de vehiculo dice CONVERTIDO E INSTALADO.)
     string loose=Path.Combine(ModsDir,"loose",name);
     var metaDirs=new List<string>();
     if(Directory.Exists(loose))metaDirs.Add(loose);
     metaDirs.Add(Path.Combine(ModsDir,"vicerpf","focusvi-meta",name));
     foreach(var md in metaDirs){
      Directory.CreateDirectory(md);
      File.WriteAllText(Path.Combine(md,"focusvi-meta.txt"),meta,Encoding.UTF8);
      if(previewSrc!=null)File.Copy(previewSrc,Path.Combine(md,"focusvi-preview"+Path.GetExtension(previewSrc).ToLower()),true);}}
   }catch{}
   try{long freed=CleanupOwnTemporaries(m.Stage);
    if(freed>0)rep.AppendLine("Temporales propios limpiados: "+(freed/1048576.0).ToString("0.0")+" MB.");
    try{File.WriteAllText(Path.Combine(m.Stage,"INFORME.txt"),rep.ToString(),Encoding.UTF8);}catch{}}catch{}
   log(result);return result;}
 }
 class GoldProgressBar:Panel{
  public int Pct=-1; // -1 = marquee animado
  public GoldProgressBar(){DoubleBuffered=true;BackColor=Color.FromArgb(20,18,14);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var track=new Rectangle(0,0,Width-1,Height-1);
   using(var path=RoundedPanel.Round(track,Height/2)){
    using(var b=new SolidBrush(Color.FromArgb(34,30,22)))g.FillPath(b,path);
    var old=g.Clip;g.SetClip(path);
    if(Pct>=0){
     int w=(int)((Width-2)*Math.Max(0,Math.Min(100,Pct))/100.0);
     if(w>0)using(var b=new LinearGradientBrush(new Rectangle(0,0,Math.Max(2,w),Height),
       Color.FromArgb(240,214,146),Color.FromArgb(176,134,58),LinearGradientMode.Vertical))
      g.FillRectangle(b,1,1,w,Height-2);}
    else{
     int bw=Width/4;int span=Width+bw;
     int x=(int)(((Environment.TickCount%1800)+1800)%1800/1800.0*span)-bw;
     using(var b=new LinearGradientBrush(new Rectangle(x,0,bw,Height),
       Color.FromArgb(0,216,184,102),Color.FromArgb(216,184,102),LinearGradientMode.Horizontal))
      g.FillRectangle(b,x,1,bw,Height-2);}
    g.Clip=old;
    using(var pen=new Pen(Color.FromArgb(122,96,42),1f))g.DrawPath(pen,path);}
   base.OnPaint(e);}}
 // Scrollbar propia oscura y fina: la nativa de Windows es clara, ancha y
 // desentona con toda la UI. Se oculta la nativa del FlowLayoutPanel y se
 // dibuja un thumb dorado fino encima del borde derecho, arrastrable, con
 // click en el track para paginar y rueda del mouse sobre las tarjetas.
 class ThinScrollBar:Control,IMessageFilter{
  FlowLayoutPanel flow;bool dragging=false;bool hover=false;int dragOffset=0;
  [DllImport("user32.dll")]static extern bool ShowScrollBar(IntPtr hWnd,int wBar,bool bShow);
  ThinScrollBar(FlowLayoutPanel f){
   flow=f;DoubleBuffered=true;Width=12;Cursor=Cursors.Hand;
   SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;}
  public static void Attach(FlowLayoutPanel flow){
   if(flow==null||flow.Parent==null)return;
   try{flow.HorizontalScroll.Enabled=false;flow.HorizontalScroll.Visible=false;
    flow.VerticalScroll.Visible=false;}catch{}
   var bar=new ThinScrollBar(flow);
   flow.Parent.Controls.Add(bar);
   bar.Place();bar.BringToFront();
   flow.Resize+=(s,e)=>{bar.Place();bar.Invalidate();};
   flow.LocationChanged+=(s,e)=>bar.Place();
   flow.Scroll+=(s,e)=>bar.Invalidate();
   flow.Layout+=(s,e)=>{bar.HideNative();bar.Place();bar.Invalidate();};
   flow.ControlAdded+=(s,e)=>bar.Invalidate();
   flow.ControlRemoved+=(s,e)=>bar.Invalidate();
   Application.AddMessageFilter(bar);}
  // La rueda en WinForms va al control con foco, no al que esta bajo el
  // cursor: sin esto, sobre las tarjetas no scrolleaba. Se intercepta
  // WM_MOUSEWHEEL y se scrollea el panel que esta bajo el cursor.
  public bool PreFilterMessage(ref Message m){
   if(m.Msg!=0x020A)return false;
   if(flow==null||!flow.IsHandleCreated||MaxScroll()<=0)return false;
   for(Control c=flow;c!=null;c=c.Parent)if(!c.Visible)return false;
   Rectangle r=flow.RectangleToScreen(flow.ClientRectangle);
   if(!r.Contains(Cursor.Position))return false;
   int delta=(short)((m.WParam.ToInt64()>>16)&0xffff);
   ScrollBy(-delta/2);
   return true;}
  void HideNative(){
   try{if(flow!=null&&flow.IsHandleCreated){
    ShowScrollBar(flow.Handle,0,false);ShowScrollBar(flow.Handle,1,false);}}catch{}}
  void Place(){
   if(flow==null||flow.Parent==null)return;
   var r=new Rectangle(flow.Right-12,flow.Top+4,12,Math.Max(0,flow.Height-8));
   if(Bounds!=r)Bounds=r;
   BringToFront();HideNative();}
  int ContentH(){return flow.DisplayRectangle.Height;}
  int ViewH(){return flow.ClientSize.Height;}
  int MaxScroll(){return Math.Max(0,ContentH()-ViewH());}
  int ScrollY(){return -flow.AutoScrollPosition.Y;}
  void SetScrollY(int y){
   y=Math.Max(0,Math.Min(MaxScroll(),y));
   flow.AutoScrollPosition=new Point(0,y);Invalidate();}
  void ScrollBy(int dy){if(MaxScroll()>0)SetScrollY(ScrollY()+dy);}
  Rectangle ThumbRect(){
   int max=MaxScroll();if(max<=0||Height<=0)return Rectangle.Empty;
   int thumbH=Math.Max(36,Height*ViewH()/Math.Max(1,ContentH()));
   if(thumbH>Height)thumbH=Height;
   int thumbY=(Height-thumbH)*ScrollY()/Math.Max(1,max);
   return new Rectangle(Width-8,thumbY,5,thumbH);}
  protected override void OnPaint(PaintEventArgs e){
   var thumb=ThumbRect();if(thumb.IsEmpty)return;
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=RoundedPanel.Round(new Rectangle(Width-8,0,5,Height),2))
    using(var b=new SolidBrush(Color.FromArgb(30,28,33)))g.FillPath(b,path);
   Color col=(dragging||hover)?Color.FromArgb(201,162,75):Color.FromArgb(122,96,42);
   using(var path=RoundedPanel.Round(thumb,2))
    using(var b=new SolidBrush(col))g.FillPath(b,path);}
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){
   var thumb=ThumbRect();
   if(thumb.Contains(e.Location)){dragging=true;dragOffset=e.Y-thumb.Y;Capture=true;Invalidate();}
   else if(!thumb.IsEmpty)SetScrollY(ScrollY()+(e.Y<thumb.Y?-ViewH():ViewH()));
   base.OnMouseDown(e);}
  protected override void OnMouseMove(MouseEventArgs e){
   if(dragging){
    int thumbH=ThumbRect().Height;int range=Math.Max(1,Height-thumbH);
    int y=Math.Max(0,Math.Min(range,e.Y-dragOffset));
    SetScrollY(y*MaxScroll()/range);}
   base.OnMouseMove(e);}
  protected override void OnMouseUp(MouseEventArgs e){
   dragging=false;Capture=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnMouseWheel(MouseEventArgs e){
   ScrollBy(-e.Delta/2);base.OnMouseWheel(e);}}

 class RoundedPanel:Panel{
  public Color FillColor=Color.FromArgb(16,16,19);
  public Color BorderColor=Color.FromArgb(74,60,30);
  public int Radius=16;public bool Dashed=false;public float BorderWidth=1.2f;
  public RoundedPanel(){DoubleBuffered=true;}
  public static GraphicsPath Round(Rectangle r,int rad){
   int d=Math.Max(2,rad*2);var p=new GraphicsPath();
   p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
   p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
  static Color Blend(Color c,int amt){return Color.FromArgb(Math.Max(0,Math.Min(255,c.R+amt)),Math.Max(0,Math.Min(255,c.G+amt)),Math.Max(0,Math.Min(255,c.B+amt)));}
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   var r=new Rectangle(1,1,Width-3,Height-3);
   using(var shadow=Round(new Rectangle(2,4,Width-4,Height-4),Radius))
    using(var sb=new SolidBrush(Color.FromArgb(55,0,0,0)))e.Graphics.FillPath(sb,shadow);
   using(var path=Round(r,Radius)){
    using(var b=new LinearGradientBrush(r,Blend(FillColor,7),Blend(FillColor,-4),LinearGradientMode.Vertical))e.Graphics.FillPath(b,path);
    var gloss=new Rectangle(r.X+2,r.Y+2,r.Width-4,Math.Max(8,Math.Min(26,r.Height/4)));
    using(var gp=Round(gloss,Math.Max(4,Radius-2)))
     using(var gb=new LinearGradientBrush(gloss,Color.FromArgb(15,255,246,222),Color.FromArgb(0,255,246,222),LinearGradientMode.Vertical))
      e.Graphics.FillPath(gb,gp);
    using(var pen=new Pen(BorderColor,BorderWidth)){
     if(Dashed){pen.DashStyle=DashStyle.Dash;pen.DashPattern=new float[]{7,5};}
     e.Graphics.DrawPath(pen,path);}
    using(var hi=new Pen(Color.FromArgb(58,255,238,190),1f))
     e.Graphics.DrawArc(hi,r.X+1,r.Y+1,Math.Max(4,(Radius-1)*2),Math.Max(4,(Radius-1)*2),180,90);}
   base.OnPaint(e);}
 }

 class PremiumDragPanel:Panel{
  public bool Hot=false;public bool Hover=false;
  static readonly Stopwatch Clock=Stopwatch.StartNew();
  public PremiumDragPanel(){DoubleBuffered=true;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);}
  protected override void OnPaintBackground(PaintEventArgs e){
   // Fondo nativo del formulario para que las esquinas redondeadas no muestren caja.
   using(var b=new SolidBrush(Color.FromArgb(10,10,12)))e.Graphics.FillRectangle(b,ClientRectangle);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   float k=Math.Max(0.5f,Math.Min(Width/840f,Height/220f));
   double t=Clock.Elapsed.TotalMilliseconds;
   double pulse=(Math.Sin(t/3400.0*Math.PI*2.0-Math.PI/2)+1)/2; // respiracion suave ~3,4 s
   float energy=Hot?1f:(Hover?0.55f:0.30f);
   var r=new Rectangle(1,1,Width-3,Height-3);int rad=(int)(20*k);
   // sombra suave
   using(var sh=RoundedPanel.Round(new Rectangle(3,(int)(5*k),Width-6,Height-6),rad))
    using(var sb=new SolidBrush(Color.FromArgb(70,0,0,0)))g.FillPath(sb,sh);
   using(var path=RoundedPanel.Round(r,rad)){
    // cristal oscuro: degradé vertical + tinte cálido arriba
    using(var b=new LinearGradientBrush(r,Color.FromArgb(26,24,21),Color.FromArgb(12,12,15),LinearGradientMode.Vertical))g.FillPath(b,path);
    var oldClip=g.Clip;g.SetClip(path);
    // resplandor radial cálido detrás del emblema, respirando
    float cx=86*k,cy=72*k;
    for(int i=6;i>=1;i--){
     float rr=(150f*i/6f)*(0.92f+0.10f*(float)pulse)*k;
     int a=(int)((Hot?26:15)*energy*(7-i)/6.0);
     using(var b=new SolidBrush(Color.FromArgb(a,216,184,102)))
      g.FillEllipse(b,cx-rr,cy-rr*0.72f,rr*2,rr*1.44f);}
    // segundo resplandor tenue a la derecha para dar profundidad
    for(int i=5;i>=1;i--){
     float rr=190f*i/5f*k;int a=(int)(7*energy*(6-i)/5.0);
     using(var b=new SolidBrush(Color.FromArgb(a,190,150,80)))
      g.FillEllipse(b,Width-120*k-rr,-70*k-rr*0.6f,rr*2,rr*1.2f);}
    // brillo que barre el cristal, lento y sutil (efecto premium)
    double sweep=((t%7000)/7000.0); // 7 s por pasada
    float sx=(float)(-260+sweep*(Width+520));
    using(var sheen=new GraphicsPath()){
     sheen.AddPolygon(new PointF[]{new PointF(sx,Height),new PointF(sx+150*k,0),new PointF(sx+300*k,0),new PointF(sx+150*k,Height)});
     using(var b=new LinearGradientBrush(new RectangleF(sx,0,300*k,Height),
       Color.FromArgb(0,255,240,205),Color.FromArgb((int)(13+16*energy),255,240,205),LinearGradientMode.Horizontal))
      g.FillPath(b,sheen);}
    // grano de luz superior (borde de cristal)
    var gloss=new Rectangle(r.X+2,r.Y+2,r.Width-4,(int)(54*k));
    using(var gb=new LinearGradientBrush(gloss,Color.FromArgb(20,255,246,222),Color.FromArgb(0,255,246,222),LinearGradientMode.Vertical))
     g.FillRectangle(gb,gloss);
    g.Clip=oldClip;
    // filete dorado fino, más vivo al arrastrar encima
    int ba=Hot?235:(Hover?170:118);
    using(var pen=new Pen(Color.FromArgb(ba,201,162,75),Hot?1.8f*k:1.1f*k))g.DrawPath(pen,path);
    // filete interior apenas visible: doble línea de joyería
    var r2=new Rectangle((int)(7*k),(int)(7*k),Width-(int)(14*k),Height-(int)(14*k));
    using(var p2=RoundedPanel.Round(r2,Math.Max(4,rad-(int)(6*k))))
     using(var pen=new Pen(Color.FromArgb(Hot?70:34,216,184,102),1f))g.DrawPath(pen,p2);
    // esquinas acentuadas
    float cl=26*k;float inset=1.5f*k;
    using(var pen=new Pen(Color.FromArgb(Hot?255:205,226,196,116),2.2f*k)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
     g.DrawArc(pen,inset,inset,rad*2,rad*2,180,55);
     g.DrawArc(pen,Width-rad*2-inset,inset,rad*2,rad*2,270,55);
     g.DrawArc(pen,inset,Height-rad*2-inset,rad*2,rad*2,90,55);
     g.DrawArc(pen,Width-rad*2-inset,Height-rad*2-inset,rad*2,rad*2,0,55);}
   }
   // --- Emblema: doble anillo fino con flecha de descarga elegante ---
   float ex=86*k,ey=72*k,er=(float)((40+3.2*pulse)*k);
   using(var pen=new Pen(Color.FromArgb(Hot?235:150,216,184,102),1.4f*k))g.DrawEllipse(pen,ex-er,ey-er,er*2,er*2);
   float er2=er-7*k;
   using(var pen=new Pen(Color.FromArgb(Hot?120:62,216,184,102),1f))g.DrawEllipse(pen,ex-er2,ey-er2,er2*2,er2*2);
   // arco de luz girando muy lento sobre el anillo
   float start=(float)((t/90.0)%360);
   using(var pen=new Pen(Color.FromArgb(Hot?255:215,240,214,150),2.4f*k)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
    g.DrawArc(pen,ex-er,ey-er,er*2,er*2,start,64);}
   // flecha fina hacia una bandeja
   using(var pen=new Pen(Color.FromArgb(242,226,184),2.6f*k)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
    g.DrawLine(pen,ex,ey-19*k,ex,ey+9*k);
    g.DrawLine(pen,ex-10*k,ey-1*k,ex,ey+9*k);
    g.DrawLine(pen,ex+10*k,ey-1*k,ex,ey+9*k);}
   using(var pen=new Pen(Color.FromArgb(201,162,75),2.2f*k)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
    g.DrawLine(pen,ex-17*k,ey+19*k,ex+17*k,ey+19*k);}
   // --- Tipografía editorial fina ---
   float tx=158*k;
   using(var f=new Font("Segoe UI",9.5f*k,FontStyle.Bold))
    TextRenderer.DrawText(g,I18n.T("N U E V O   M O D"),f,new Rectangle((int)tx,(int)(24*k),(int)(520*k),(int)(22*k)),
     Color.FromArgb(201,162,75),TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
   Font titleFont=null;
   try{titleFont=new Font("Segoe UI Light",30f*k,FontStyle.Regular);}catch{titleFont=new Font("Segoe UI",30f*k,FontStyle.Regular);}
   using(titleFont)
    TextRenderer.DrawText(g,I18n.T(Hot?"Soltá para cargarlo":"Arrastrá tu mod acá"),titleFont,
     new Rectangle((int)(tx-2*k),(int)(44*k),(int)(620*k),(int)(52*k)),
     Color.FromArgb(246,242,233),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
   using(var f=new Font("Segoe UI",11.5f*k,FontStyle.Regular))
    TextRenderer.DrawText(g,I18n.T("Soltá el archivo o la carpeta — el juego se detecta solo."),f,
     new Rectangle((int)tx,(int)(96*k),(int)(600*k),(int)(26*k)),
     Color.FromArgb(175,167,151),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
   // línea divisoria fina sobre la fila de isologos
   using(var pen=new Pen(Color.FromArgb(46,216,184,102),1f))
    g.DrawLine(pen,24*k,140*k,Width-24*k,140*k);
   base.OnPaint(e);}}
 class PhotoPanel:Control{
  public Image Photo;public string Caption="";public string EmptyTitle="Sin vista previa todavía";
  public bool Loading=false;public string LoadStage="";public string LoadFile="";public int LoadAngle=0;public long LoadElapsedMs=0;
  public string EmptyText="Cuando elijas un mod, acá se genera la vista previa 3D desde el archivo.";
  public PhotoPanel(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   var r=new Rectangle(0,0,Width,Height);
   using(var b=new LinearGradientBrush(r,Color.FromArgb(24,22,19),Color.FromArgb(11,11,13),LinearGradientMode.Vertical))g.FillRectangle(b,r);
   TextRenderer.DrawText(g,I18n.T("VISTA PREVIA"),new Font("Segoe UI",9,FontStyle.Bold),new Rectangle(18,14,180,22),Color.FromArgb(201,162,75),TextFormatFlags.Left);
   if(Loading){
    int cx=Width/2,cy=Height/2-64;
    using(var pen=new Pen(Color.FromArgb(52,46,32),7f))g.DrawEllipse(pen,cx-34,cy-34,68,68);
    using(var pen=new Pen(Color.FromArgb(216,184,102),7f)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
     g.DrawArc(pen,cx-34,cy-34,68,68,LoadAngle,110);}
    TextRenderer.DrawText(g,I18n.T("Cargando mod"),new Font("Segoe UI",16,FontStyle.Bold),new Rectangle(16,cy+52,Width-32,32),
     Color.FromArgb(242,238,230),TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
    TextRenderer.DrawText(g,LoadFile,new Font("Segoe UI",10),new Rectangle(16,cy+86,Width-32,24),
     Color.FromArgb(165,158,144),TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
    TextRenderer.DrawText(g,I18n.T(LoadStage)+"  ·  "+(LoadElapsedMs/1000.0).ToString("0.0")+" s",new Font("Segoe UI",11),
     new Rectangle(16,cy+112,Width-32,26),Color.FromArgb(226,196,116),TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
    int bw=Math.Min(300,Width-64),bx=(Width-bw)/2,by=cy+148;
    using(var b=new SolidBrush(Color.FromArgb(38,34,26)))g.FillRectangle(b,bx,by,bw,6);
    int seg=90;int sx=bx+((LoadAngle*3)%(bw+seg))-seg;
    int x1=Math.Max(bx,sx),x2=Math.Min(bx+bw,sx+seg);
    if(x2>x1)using(var b=new SolidBrush(Color.FromArgb(216,184,102)))g.FillRectangle(b,x1,by,x2-x1,6);
    TextRenderer.DrawText(g,I18n.T("Tocá acá para cancelar la carga"),new Font("Segoe UI",9),new Rectangle(16,by+16,Width-32,22),
     Color.FromArgb(165,158,144),TextFormatFlags.HorizontalCenter);
    using(var p2=new Pen(Color.FromArgb(58,48,26),1))g.DrawLine(p2,Width-1,0,Width-1,Height);
    return;
   }
   if(Photo!=null){
    var area=new Rectangle(0,44,Width,Height-88);
    float scale=Math.Min((float)area.Width/Photo.Width,(float)area.Height/Photo.Height);
    int w=Math.Max(1,(int)(Photo.Width*scale)),h=Math.Max(1,(int)(Photo.Height*scale));
    g.DrawImage(Photo,area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h);
    if(Caption.Length>0)TextRenderer.DrawText(g,I18n.T(Caption),new Font("Segoe UI",9,FontStyle.Regular),new Rectangle(18,Height-36,Width-36,24),Color.FromArgb(165,158,144),TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
   }else{
    TextRenderer.DrawText(g,I18n.T(EmptyTitle),new Font("Segoe UI",16,FontStyle.Bold),new Rectangle(28,Height/2-52,Width-56,34),Color.FromArgb(242,238,230),TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak);
    TextRenderer.DrawText(g,I18n.T(EmptyText),new Font("Segoe UI",11,FontStyle.Regular),new Rectangle(42,Height/2-8,Width-84,64),Color.FromArgb(165,158,144),TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak);
   }
   using(var p=new Pen(Color.FromArgb(58,48,26),1))g.DrawLine(p,Width-1,0,Width-1,Height);
  }}
 class ChipPanel:Control{
  public string Caption="";public bool Active=false;public bool Breathing=false;public Image Logo=null;
  static readonly Stopwatch BreathClock=Stopwatch.StartNew();
  public ChipPanel(){DoubleBuffered=true;SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;}
  // Respiracion natural: seno suave de ~3,4 s, fase por reloj de alta resolucion.
  double BreathPulse(){
   if(!Breathing)return 0.5;
   double t=BreathClock.Elapsed.TotalMilliseconds/3400.0*Math.PI*2.0;
   return (Math.Sin(t-Math.PI/2)+1)/2;}
  void DrawLogo(Graphics g,RectangleF dest,ImageAttributes ia){
   // Transform continua: escala sub-pixel suave aunque DrawImage pida Rectangle entero.
   var state=g.Save();
   g.TranslateTransform(dest.X+dest.Width/2,dest.Y+dest.Height/2);
   g.ScaleTransform(dest.Width/Logo.Width,dest.Height/Logo.Height);
   var local=new Rectangle(-Logo.Width/2,-Logo.Height/2,Logo.Width,Logo.Height);
   if(ia!=null)g.DrawImage(Logo,local,0,0,Logo.Width,Logo.Height,GraphicsUnit.Pixel,ia);
   else g.DrawImage(Logo,local);
   g.Restore(state);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   var r=new Rectangle(2,2,Width-5,Height-5);
   double pulse=BreathPulse();
   using(var p=RoundedPanel.Round(r,12)){
    Color top,bot;
    if(Logo!=null){
     // Sin borde dorado: solo un halo de fondo muy suave que respira con el logo activo.
     int glowA=Active?(Breathing?(int)Math.Round(18+34*pulse):30):0;
     top=Color.FromArgb(glowA,216,184,102);bot=Color.FromArgb(glowA/2,216,184,102);}
    else{top=Active?Color.FromArgb(216,184,102):Color.FromArgb(20,19,23);bot=Active?Color.FromArgb(166,128,48):Color.FromArgb(13,13,16);}
    using(var b=new LinearGradientBrush(r,top,bot,LinearGradientMode.Vertical))g.FillPath(b,p);
    if(Logo==null)using(var pen=new Pen(Active?Color.FromArgb(240,208,128):Color.FromArgb(62,54,38),Active?1.8f:1f))g.DrawPath(pen,p);}
   if(Logo!=null){
    // Escala continua (sin saltos de pixel entero): el logo crece y afloja apenas.
    float pad=Breathing?(float)(5.2-3.0*pulse):3f;
    var area=new RectangleF(pad,pad,Width-pad*2,Height-pad*2);
    float scale=Math.Min(area.Width/Logo.Width,area.Height/Logo.Height);
    float w=Math.Max(1f,Logo.Width*scale),h=Math.Max(1f,Logo.Height*scale);
    var dest=new RectangleF(area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h);
    if(Active){
     if(Breathing){
      // Brillo/alpha continuos: entra y sale sin escalones.
      float bright=(float)(0.92+0.16*pulse),alpha=(float)(0.90+0.10*pulse);
      var cm=new ColorMatrix(new float[][]{
       new float[]{bright,0,0,0,0},new float[]{0,bright,0,0,0},
       new float[]{0,0,bright,0,0},new float[]{0,0,0,alpha,0},new float[]{0,0,0,0,1}});
      using(var ia=new ImageAttributes()){ia.SetColorMatrix(cm);
       DrawLogo(g,dest,ia);}
     }else DrawLogo(g,dest,null);}
    else{
     // oscurecido + desaturado: el que no está en curso se apaga
     var cm=new ColorMatrix(new float[][]{
      new float[]{0.34f,0.20f,0.20f,0,0},new float[]{0.20f,0.42f,0.20f,0,0},
      new float[]{0.20f,0.20f,0.34f,0,0},new float[]{0,0,0,0.58f,0},new float[]{0,0,0,0,1}});
     using(var ia=new ImageAttributes()){ia.SetColorMatrix(cm);
      DrawLogo(g,dest,ia);}}
   }else TextRenderer.DrawText(g,I18n.T(Caption),new Font("Segoe UI",10,FontStyle.Bold),r,Active?Color.Black:Color.FromArgb(201,162,75),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}}
 class CloudIcon:Control{
  public CloudIcon(){DoubleBuffered=true;SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   int cx=Width/2,cy=Height/2;
   using(var pen=new Pen(Color.FromArgb(216,184,102),3.2f)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
    g.DrawArc(pen,cx-54,cy-6,50,42,90,180);
    g.DrawArc(pen,cx-29,cy-34,58,56,180,180);
    g.DrawArc(pen,cx+5,cy-8,48,44,270,180);
    g.DrawLine(pen,cx-29,cy+36,cx+29,cy+36);
    g.DrawLine(pen,cx,cy+44,cx,cy);
    g.DrawLine(pen,cx-13,cy+13,cx,cy-2);
    g.DrawLine(pen,cx+13,cy+13,cx,cy-2);}}}

 class LoadingOverlay:Control{
  public string Stage="Cargando…";public string FileName="";public int Angle=0;public long ElapsedMs=0;
  public LoadingOverlay(){DoubleBuffered=true;Visible=false;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var b=new SolidBrush(Color.FromArgb(13,13,16)))g.FillRectangle(b,ClientRectangle);
   using(var pen=new Pen(Color.FromArgb(58,48,26),1))g.DrawRectangle(pen,0,0,Width-1,Height-1);
   int cx=Width/2,cy=Height/2-52;
   // circulito de carga dorado
   using(var pen=new Pen(Color.FromArgb(52,46,32),7f))g.DrawEllipse(pen,cx-34,cy-34,68,68);
   using(var pen=new Pen(Color.FromArgb(216,184,102),7f)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
    g.DrawArc(pen,cx-34,cy-34,68,68,Angle,110);}
   using(var f=new Font("Segoe UI",15,FontStyle.Bold))
    TextRenderer.DrawText(g,I18n.T("Cargando mod"),f,new Rectangle(16,cy+52,Width-32,30),Color.FromArgb(242,238,230),
     TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
   using(var f=new Font("Segoe UI",10.5f))
    TextRenderer.DrawText(g,FileName,f,new Rectangle(16,cy+84,Width-32,24),Color.FromArgb(165,158,144),
     TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
   using(var f=new Font("Segoe UI",11))
    TextRenderer.DrawText(g,Stage+"  ·  "+(ElapsedMs/1000.0).ToString("0.0")+" s",f,new Rectangle(16,cy+110,Width-32,26),
     Color.FromArgb(226,196,116),TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
   // barra indeterminada
   int bw=Math.Min(300,Width-64),bx=(Width-bw)/2,by=cy+146;
   using(var b=new SolidBrush(Color.FromArgb(38,34,26)))g.FillRectangle(b,bx,by,bw,6);
   int seg=90;int sx=bx+((Angle*3)%(bw+seg))-seg;
   int x1=Math.Max(bx,sx),x2=Math.Min(bx+bw,sx+seg);
   if(x2>x1)using(var b=new SolidBrush(Color.FromArgb(216,184,102)))g.FillRectangle(b,x1,by,x2-x1,6);
  }}
 class ToggleSwitch:Control{
  public bool On=true;
  public ToggleSwitch(){DoubleBuffered=true;Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var r=new Rectangle(1,1,Width-3,Height-3);int rad=(Height-3)/2;
   using(var p=new GraphicsPath()){int d=rad*2;p.AddArc(r.X,r.Y,d,d,90,180);p.AddArc(r.Right-d,r.Y,d,d,270,180);p.CloseFigure();
    using(var b=new LinearGradientBrush(r,On?Color.FromArgb(216,184,102):Color.FromArgb(52,50,56),On?Color.FromArgb(166,128,48):Color.FromArgb(32,31,36),LinearGradientMode.Vertical))g.FillPath(b,p);
    using(var pen=new Pen(On?Color.FromArgb(226,196,116):Color.FromArgb(84,80,70),1f))g.DrawPath(pen,p);}
   int k=Height-10;int kx=On?Width-k-5:5;
   using(var b=new SolidBrush(On?Color.FromArgb(248,245,238):Color.FromArgb(150,144,132)))g.FillEllipse(b,kx,5,k,k);}}
 class AlphaImage:Control{
  Image img=null;
  // Animador propio a 60 fps: ImageAnimator respeta el delay del GIF (60 ms = ~16 fps)
  // y se veia a tirones. Aca un timer de 16 ms repinta solo si el logo esta visible y
  // mezcla (crossfade) el frame actual con el siguiente segun el tiempo real, asi el
  // loop conserva su duracion original pero se mueve suave a 60 fps.
  static List<Bitmap> sharedFrames=null;
  static int[] sharedDelays=null;
  static long sharedTotalMs=0;
  static string sharedKey="";
  static Stopwatch sharedClock=null;
  List<Bitmap> frames=null;
  int[] delays=null;
  long totalMs=0;
  System.Windows.Forms.Timer animTimer=null;
  public Image Img{get{return img;}set{
   img=value;frames=null;delays=null;totalMs=0;
   if(img!=null)try{LoadFrames(img);}catch{frames=null;delays=null;totalMs=0;}
   if(frames!=null&&frames.Count>1&&totalMs>0){
    if(sharedClock==null)sharedClock=Stopwatch.StartNew();
    if(animTimer==null){animTimer=new System.Windows.Forms.Timer{Interval=16};
     animTimer.Tick+=(s2,e2)=>{if(IsShown())Invalidate();};}
    animTimer.Start();
   }else if(animTimer!=null)animTimer.Stop();
   Invalidate();}}
  bool IsShown(){
   if(!IsHandleCreated||IsDisposed)return false;
   for(Control c=this;c!=null;c=c.Parent)if(!c.Visible)return false;
   return true;}
  void LoadFrames(Image image){
   if(!ImageAnimator.CanAnimate(image))return;
   var dim=new FrameDimension(image.FrameDimensionsList[0]);
   int count=image.GetFrameCount(dim);
   if(count<=1)return;
   string key=image.Width+"x"+image.Height+"x"+count;
   if(sharedFrames!=null&&sharedKey==key){frames=sharedFrames;delays=sharedDelays;totalMs=sharedTotalMs;return;}
   int[] ds=new int[count];
   try{
    var prop=image.GetPropertyItem(0x5100);
    for(int i=0;i<count;i++){
     int cs=(i*4+3<prop.Value.Length)?BitConverter.ToInt32(prop.Value,i*4):3;
     ds[i]=Math.Max(10,cs*10);}
   }catch{for(int i=0;i<count;i++)ds[i]=33;}
   var list=new List<Bitmap>();long total=0;
   for(int i=0;i<count;i++){
    image.SelectActiveFrame(dim,i);
    list.Add(new Bitmap(image));
    total+=ds[i];}
   sharedFrames=list;sharedDelays=ds;sharedTotalMs=total;sharedKey=key;
   frames=list;delays=ds;totalMs=total;}
  protected override void OnHandleDestroyed(EventArgs e){
   if(animTimer!=null)animTimer.Stop();
   base.OnHandleDestroyed(e);}
  public bool Glow=false;public float Trim=0f;
  public AlphaImage(){DoubleBuffered=true;SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;}
  protected override void OnPaintBackground(PaintEventArgs e){
   // Fondo nativo del padre (sidebar/panel), sin caja visible.
   if(Parent is RoundedPanel){Color fill=((RoundedPanel)Parent).FillColor;int ph2=Math.Max(1,Parent.Height);
    Func<float,Color> at2=t=>{int amt=(int)Math.Round(7-11*Math.Max(0f,Math.Min(1f,t)));
     return Color.FromArgb(Math.Max(0,Math.Min(255,fill.R+amt)),Math.Max(0,Math.Min(255,fill.G+amt)),Math.Max(0,Math.Min(255,fill.B+amt)));};
    using(var b=new LinearGradientBrush(new Rectangle(0,0,Math.Max(1,Width),Math.Max(1,Height)),at2((float)Top/ph2),at2((float)(Top+Height)/ph2),LinearGradientMode.Vertical))
     e.Graphics.FillRectangle(b,ClientRectangle);return;}
   if(Parent is Panel){using(var b=new SolidBrush(Parent.BackColor))e.Graphics.FillRectangle(b,ClientRectangle);return;}
   int ph=Parent!=null?Math.Max(1,Parent.Height):900;
   Func<int,Color> at=y=>{
    float t=Math.Max(0f,Math.Min(1f,(float)y/ph));
    return Color.FromArgb(
     (int)(13+(8-13)*t),(int)(13+(8-13)*t),(int)(17+(11-17)*t));};
   using(var b=new LinearGradientBrush(new Rectangle(0,0,Math.Max(1,Width),Math.Max(1,Height)),at(Top),at(Top+Height),LinearGradientMode.Vertical))
    e.Graphics.FillRectangle(b,ClientRectangle);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   g.InterpolationMode=(frames!=null)?InterpolationMode.HighQualityBilinear:InterpolationMode.HighQualityBicubic;
   if(Glow){
    // halo dorado muy suave, sin caja ni borde
    for(int i=5;i>=1;i--){
     int a=7+(5-i)*5;
     using(var b=new SolidBrush(Color.FromArgb(a,216,184,102)))
      g.FillEllipse(b,Width/2f-(Width/2f)*i/5f,Height/2f-(Height/2f)*i/5f,Width*(float)i/5f,Height*(float)i/5f);}}
   if(Img==null)return;
   float ix=Img.Width*Trim,iy=Img.Height*Trim;
   float iw=Img.Width-ix*2,ih=Img.Height-iy*2;
   float scale=Math.Min(Width/iw,Height/ih);
   float w=iw*scale,h=ih*scale;
   var dest=new RectangleF((Width-w)/2f,(Height-h)/2f,w,h);
   var src=new RectangleF(ix,iy,iw,ih);
   if(frames!=null&&frames.Count>1&&totalMs>0&&sharedClock!=null){
    long t=sharedClock.ElapsedMilliseconds%totalMs;
    int idx=0;long acc=0;
    while(idx<frames.Count-1&&t>=acc+delays[idx]){acc+=delays[idx];idx++;}
    float frac=(delays[idx]>0)?(t-acc)/(float)delays[idx]:0f;
    if(frac<0f)frac=0f;if(frac>1f)frac=1f;
    g.DrawImage(frames[idx],dest,src,GraphicsUnit.Pixel);
    if(frac>0.01f){
     int next=(idx+1)%frames.Count;
     using(var ia=new ImageAttributes()){
      var cm=new ColorMatrix();cm.Matrix33=frac;
      ia.SetColorMatrix(cm,ColorMatrixFlag.Default,ColorAdjustType.Bitmap);
      g.DrawImage(frames[next],Rectangle.Round(dest),src.X,src.Y,src.Width,src.Height,GraphicsUnit.Pixel,ia);}}
    return;}
   g.DrawImage(Img,dest,src,GraphicsUnit.Pixel);}}

 // Miniatura REAL del auto donante: foto de las tarjetas de Menyoo instaladas en el runner
 // (mods\menyooStuff\Cards\vehicles). Sin siluetas inventadas: si no hay foto local, se dice.
 static class CarThumb{
  static Dictionary<string,string> alias=new Dictionary<string,string>{
   {"akane","akane"},{"blista2","85_blista"},{"tailgater2","s_tailgater"},{"sultan","sultan"},
   {"greta","greta"},{"stanier","g2_stanier"},{"schafter","schafter_v12"},{"buffalo","19_buffalo"},
   {"bandito","77_bandito"},{"dominator","dominator"},{"gauntlet","gauntlet_hellfire"},
   {"vigero","twinstripe_vigero"},{"phoenix","77_phoenix"},{"ruiner","82_ruiner"},{"futo","85_futo"},
   {"elegy","90_elegy"},{"banshee","banshee"},{"infernus","96_infernus"},{"comet","comet_s2"}};
  static Dictionary<string,Image> cache=new Dictionary<string,Image>();
  static Dictionary<string,string> keyCache=new Dictionary<string,string>();
  static Dictionary<string,string> index=null;static string cardsDir=null;
  static Dictionary<string,string> tokenSetMap=null;
  static void LoadIndex(){
   if(index!=null)return;index=new Dictionary<string,string>();
   var candidates=new List<string>();
   try{if(Core.ModsDir.Length>0)candidates.Add(Path.Combine(Core.ModsDir,@"menyooStuff\Cards\vehicles"));}catch{}
   try{
    string profile=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    foreach(string parent in new[]{"Downloads","Desktop","Documents"}){
     string baseDir=Path.Combine(profile,parent);if(!Directory.Exists(baseDir))continue;
     foreach(var d in Directory.GetDirectories(baseDir)){
      string c=Path.Combine(d,@"mods\menyooStuff\Cards\vehicles");
      if(File.Exists(Path.Combine(c,"index.txt")))candidates.Add(c);}}}catch{}
   foreach(string dir in candidates){
    string idx=Path.Combine(dir,"index.txt");if(!File.Exists(idx))continue;
    try{foreach(string line in File.ReadAllLines(idx)){
      int eq=line.IndexOf('=');if(eq>0)index[line.Substring(0,eq).Trim().ToLower()]=line.Substring(eq+1).Trim();}
     cardsDir=dir;break;}catch{}}
   tokenSetMap=new Dictionary<string,string>();
   foreach(var kv in index){
    string key=TokenSetKey(Tokens(kv.Key));
    string existing;
    if(!tokenSetMap.TryGetValue(key,out existing)||KeyScore(kv.Key)<KeyScore(existing))
     tokenSetMap[key]=kv.Key;}}
  static List<string> Tokens(string text){
   var list=new List<string>();
   if(text==null)return list;
   string t=text.ToLower().Replace("'","").Replace("-"," ").Replace("_"," ");
   foreach(var part in Regex.Split(t,"[^a-z0-9]+"))if(part.Length>0)list.Add(part);
   return list;}
  static string TokenSetKey(List<string> tokens){
   var copy=new List<string>(tokens);copy.Sort();return string.Join(" ",copy.ToArray());}
  static int KeyScore(string key){
   int score=Tokens(key).Count*10+key.Length;
   if(key.Contains("police")||key.Contains("pursuit")||key.Contains("booty")||key.Contains("stolen")||key.Contains("bottcher"))score+=100;
   return score;}
  static void Permute(List<string> tokens,int start,List<string> output){
   if(output.Count>40)return;
   if(start>=tokens.Count){output.Add(string.Join("_",tokens.ToArray()));return;}
   for(int i=start;i<tokens.Count;i++){
    string tmp=tokens[start];tokens[start]=tokens[i];tokens[i]=tmp;
    Permute(tokens,start+1,output);
    tmp=tokens[start];tokens[start]=tokens[i];tokens[i]=tmp;}}
  public static string FindKey(string donor){
   if(donor==null||donor.Length==0)return null;
   string cached;
   if(keyCache.TryGetValue(donor,out cached))return cached;
   string result=null;
   try{
    LoadIndex();
    if(cardsDir!=null&&index.Count>0){
     var candidates=new List<string>();
     string aliasKey;
     if(alias.TryGetValue(donor,out aliasKey))candidates.Add(aliasKey);
     candidates.Add(donor.ToLower());
     var nameTokens=Tokens(Core.DonorName(donor));
     if(nameTokens.Count>0&&nameTokens.Count<=4){
      var perms=new List<string>();Permute(new List<string>(nameTokens),0,perms);
      foreach(var pm in perms)candidates.Add(pm);}
     if(nameTokens.Count>1&&nameTokens[0].Length==2&&char.IsDigit(nameTokens[0][0])){
      var noYear=nameTokens.GetRange(1,nameTokens.Count-1);
      if(noYear.Count<=4){var perms=new List<string>();Permute(new List<string>(noYear),0,perms);
       foreach(var pm in perms)candidates.Add(pm);}}
     foreach(var cand in candidates)if(index.ContainsKey(cand)){result=cand;break;}
     if(result==null){
      string hit;
      if(tokenSetMap.TryGetValue(TokenSetKey(nameTokens),out hit))result=hit;
      else if(nameTokens.Count>1&&nameTokens[0].Length==2&&char.IsDigit(nameTokens[0][0])&&
       tokenSetMap.TryGetValue(TokenSetKey(nameTokens.GetRange(1,nameTokens.Count-1)),out hit))result=hit;}
     if(result==null){
      string best=null;int bestScore=int.MaxValue;
      foreach(var kv in index){
       if(Tokens(kv.Key).Contains(donor.ToLower())){
        int score=KeyScore(kv.Key);
        if(score<bestScore){bestScore=score;best=kv.Key;}}}
      result=best;}
     if(result==null){
      var core=new List<string>();
      foreach(var t in nameTokens)if(!(t.Length==2&&char.IsDigit(t[0])))core.Add(t);
      string best=null;int bestScore=int.MaxValue;
      if(core.Count>0)foreach(var kv in index){
       var kt=Tokens(kv.Key);bool all=true;
       foreach(var t in core)if(!kt.Contains(t))all=false;
       if(all){int score=KeyScore(kv.Key);
        if(score<bestScore){bestScore=score;best=kv.Key;}}}
      result=best;}
     if(result==null){
      string baseId=Regex.Replace(donor.ToLower(),"[0-9]+$","");
      if(baseId.Length>0&&baseId!=donor.ToLower()){
       if(index.ContainsKey(baseId))result=baseId;
       else{
        string best=null;int bestScore=int.MaxValue;
        foreach(var kv in index)if(Tokens(kv.Key).Contains(baseId)){
         int score=KeyScore(kv.Key);
         if(score<bestScore){bestScore=score;best=kv.Key;}}
        result=best;}}}}
   }catch{result=null;}
   keyCache[donor]=result;
   return result;}
  public static Image Photo(string donor){
   if(cache.ContainsKey(donor))return cache[donor];
   Image img=null;
   try{
    string key=FindKey(donor);string file;
    if(key!=null&&index.TryGetValue(key,out file)){
     string path=Path.Combine(cardsDir,file);
     if(File.Exists(path)){
      using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read)){
       var ms=new MemoryStream();fs.CopyTo(ms);ms.Position=0;img=Image.FromStream(ms);}}}}catch{img=null;}
   cache[donor]=img;return img;}
  public static bool HasPhoto(string donor){return FindKey(donor)!=null;}
  public static void Draw(Graphics g,Rectangle r,string donor,bool dim){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   using(var b=new LinearGradientBrush(r,Color.FromArgb(26,24,21),Color.FromArgb(12,12,15),LinearGradientMode.Vertical))
    g.FillRectangle(b,r);
   Image img=Photo(donor);
   if(img!=null){
    float srcW=img.Width,srcH=img.Width*(float)r.Height/r.Width;
    float srcY=img.Height*0.083f;
    if(srcY+srcH>img.Height*0.44f)srcY=Math.Max(0,img.Height*0.44f-srcH);
    g.DrawImage(img,r,new RectangleF(0,srcY,srcW,srcH),GraphicsUnit.Pixel);
    if(dim)using(var b=new SolidBrush(Color.FromArgb(120,10,10,12)))g.FillRectangle(b,r);
    return;}
   string name=Core.DonorName(donor);
   float fs=Math.Max(9f,r.Height*0.20f);
   TextRenderer.DrawText(g,name,new Font("Segoe UI",fs,FontStyle.Bold),r,
    Color.FromArgb(dim?110:190,216,184,102),
    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
   if(r.Height>=70)TextRenderer.DrawText(g,I18n.T("sin foto local del auto"),new Font("Segoe UI",8.5f),
    new Rectangle(r.X,r.Bottom-24,r.Width,18),Color.FromArgb(140,132,116),
    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}}
 class CarCard:Control{
  public string Donor="";public bool Selected=false;public bool Suggested=false;bool hover=false;
  public CarCard(){DoubleBuffered=true;Cursor=Cursors.Hand;Width=238;Height=168;Margin=new Padding(0,0,12,12);
   MouseEnter+=(s,e)=>{hover=true;Invalidate();};MouseLeave+=(s,e)=>{hover=false;Invalidate();};}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var r=new Rectangle(1,1,Width-3,Height-3);
   using(var path=RoundedPanel.Round(r,14)){
    using(var b=new LinearGradientBrush(r,hover||Selected?Color.FromArgb(34,31,24):Color.FromArgb(22,21,25),Color.FromArgb(14,14,17),LinearGradientMode.Vertical))g.FillPath(b,path);
    using(var pen=new Pen(Selected?Color.FromArgb(226,196,116):hover?Color.FromArgb(160,130,70):Color.FromArgb(58,48,26),Selected?2f:1.1f))g.DrawPath(pen,path);}
   var thumb=new Rectangle(12,12,Width-24,96);
   using(var path=RoundedPanel.Round(thumb,10)){var old=g.Clip;g.SetClip(path);CarThumb.Draw(g,thumb,Donor,false);g.Clip=old;
    using(var pen=new Pen(Color.FromArgb(70,216,184,102),1f))g.DrawPath(pen,path);}
   string name=Core.DonorName(Donor);
   TextRenderer.DrawText(g,name,new Font("Segoe UI",13,FontStyle.Bold),new Rectangle(14,116,Width-28,26),
    Color.FromArgb(242,238,230),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
   TextRenderer.DrawText(g,I18n.T(Core.DonorTypeLabel(Core.DonorType(Donor)))+"  ·  "+Donor,new Font("Segoe UI",9.5f),new Rectangle(14,140,Width-28,20),
    Color.FromArgb(165,158,144),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
   if(Suggested){
    var pill=new Rectangle(Width-96,18,82,22);
    using(var path=RoundedPanel.Round(pill,11)){
     using(var b=new SolidBrush(Color.FromArgb(216,184,102)))g.FillPath(b,path);
     TextRenderer.DrawText(g,I18n.T("SUGERIDO"),new Font("Segoe UI",8,FontStyle.Bold),pill,Color.FromArgb(18,14,6),
      TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}}
   if(Selected)TextRenderer.DrawText(g,"✓",new Font("Segoe UI",16,FontStyle.Bold),new Rectangle(Width-40,112,28,28),
    Color.FromArgb(226,196,116),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}}
 static class WindowChrome{
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int val,int size);
  // Icono real de la app (logo.ico embebido en el exe) + barra de titulo oscura nativa.
  public static void Apply(Form f){
   try{var ico=Icon.ExtractAssociatedIcon(Application.ExecutablePath);if(ico!=null)f.Icon=ico;}catch{}
   f.HandleCreated+=(s,e)=>Darken(f);
   if(f.IsHandleCreated)Darken(f);}
  static void Darken(Form f){
   try{
    int dark=1;
    if(DwmSetWindowAttribute(f.Handle,20,ref dark,4)!=0)DwmSetWindowAttribute(f.Handle,19,ref dark,4);
    int caption=0x0C0A0A;DwmSetWindowAttribute(f.Handle,35,ref caption,4);
    int text=0xE6EEF2;DwmSetWindowAttribute(f.Handle,36,ref text,4);
    int border=0x26303A;DwmSetWindowAttribute(f.Handle,34,ref border,4);
   }catch{}}}
 class VinylSlotForm:Form{
  public string Chosen=null;
  public VinylSlotForm(string current){
   Text=I18n.T("Slot del vinilo");ClientSize=new Size(560,430);
   BackColor=Color.FromArgb(13,13,16);ForeColor=Color.FromArgb(242,238,230);
   FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
   StartPosition=FormStartPosition.CenterParent;
   var title=new Label{Text=I18n.T("¿Dónde va el vinilo?"),Left=24,Top=18,Width=512,Height=34,
    Font=new Font("Segoe UI",16,FontStyle.Bold),ForeColor=Color.FromArgb(242,238,230)};
   Controls.Add(title);
   var sub=new Label{Text=I18n.T("Slots reales de stickers del juego. El vinilo va sobre cualquier auto que tenga ese slot."),
    Left=24,Top=54,Width=512,Height=40,Font=new Font("Segoe UI",10.5f),ForeColor=Color.FromArgb(165,158,144)};
   Controls.Add(sub);
   int y=104;
   foreach(var slot in Core.VinylSlots){
    var sl=slot;
    var b=new Button{Text="",Left=24,Top=y,Width=512,Height=66,BackColor=Color.FromArgb(20,19,23),
     ForeColor=Color.FromArgb(242,238,230),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
    b.FlatAppearance.BorderColor=sl.Id==current?Color.FromArgb(216,184,102):Color.FromArgb(62,54,38);
    b.FlatAppearance.BorderSize=sl.Id==current?2:1;
    b.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
     TextRenderer.DrawText(g,I18n.T(sl.Label),new Font("Segoe UI",13,FontStyle.Bold),
      new Rectangle(18,8,b.Width-36,28),sl.Id==current?Color.FromArgb(226,196,116):Color.FromArgb(242,238,230),
      TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
     TextRenderer.DrawText(g,I18n.T("Lienzo")+" "+sl.CanvasW+"×"+sl.CanvasH+" · "+I18n.T("slot genérico, cualquier auto"),
      new Font("Segoe UI",10),new Rectangle(18,38,b.Width-36,22),Color.FromArgb(165,158,144),
      TextFormatFlags.Left|TextFormatFlags.VerticalCenter);};
    b.Click+=(s2,e2)=>{Chosen=sl.Id;DialogResult=DialogResult.OK;Close();};
    Controls.Add(b);y+=76;}
  }}
 class DonorPickerForm:Form{
  public string Chosen=null;
  FlowLayoutPanel flow;TextBox search;string current,suggested;bool replace;
  string filterType="all";Label countLbl;
  List<ChipPanel> filterChips=new List<ChipPanel>();
  public DonorPickerForm(string currentDonor,string suggestedDonor,bool replaceMode){
   current=currentDonor;suggested=suggestedDonor;replace=replaceMode;
   Text=I18n.T(replace?"Elegí el auto a reemplazar":"Elegí el donante");
   ClientSize=new Size(980,760);MinimumSize=new Size(760,560);
   BackColor=Color.FromArgb(10,10,12);ForeColor=Color.FromArgb(242,238,230);
   Font=new Font("Segoe UI",11);StartPosition=FormStartPosition.CenterParent;DoubleBuffered=true;WindowChrome.Apply(this);
   var eyebrow=new Label{Text=replace?"R E E M P L A Z O":"D O N A N T E",Left=32,Top=24,Width=400,Height=22,
    ForeColor=Color.FromArgb(201,162,75),Font=new Font("Segoe UI",9,FontStyle.Bold),BackColor=Color.Transparent};
   Controls.Add(eyebrow);
   var title=new Label{Text=replace?"¿Qué auto del juego querés reemplazar?":"¿Qué auto hace de donante?",Left=30,Top=48,Width=720,Height=42,
    ForeColor=Color.FromArgb(246,242,233),BackColor=Color.Transparent};
   try{title.Font=new Font("Segoe UI Light",22,FontStyle.Regular);}catch{title.Font=new Font("Segoe UI",22);}
   Controls.Add(title);
   var sub=new Label{Text=replace?"Se verá en lugar del auto elegido; desactivándolo vuelve el original. Fotos de Menyoo de tu runner."
    :"El donante aporta tamaño y comportamiento; addon sin tocar el original. Fotos de Menyoo de tu runner.",
    Left=32,Top=94,Width=860,Height=26,ForeColor=Color.FromArgb(165,158,144),Font=new Font("Segoe UI",10.5f),BackColor=Color.Transparent};
   Controls.Add(sub);
   search=new TextBox{Left=32,Top=126,Width=420,Height=34,BackColor=Color.FromArgb(20,19,23),
    ForeColor=Color.FromArgb(242,238,230),BorderStyle=BorderStyle.FixedSingle,Font=new Font("Segoe UI",11)};
   Controls.Add(search);
   var searchLbl=new Label{Text="Buscar auto…",Left=466,Top=130,Width=200,Height=26,
    ForeColor=Color.FromArgb(130,122,106),Font=new Font("Segoe UI",10),BackColor=Color.Transparent};
   Controls.Add(searchLbl);
   countLbl=new Label{Text="",Left=660,Top=130,Width=288,Height=26,
    ForeColor=Color.FromArgb(201,162,75),Font=new Font("Segoe UI",10,FontStyle.Bold),BackColor=Color.Transparent};
   countLbl.TextAlign=ContentAlignment.MiddleRight;Controls.Add(countLbl);
   string[][] filters={
    new[]{"all","Todos"},new[]{"compact","Compactos"},new[]{"sedan","Sedanes"},new[]{"suv","SUV"},
    new[]{"pickup","Camionetas"},new[]{"offroad","Todoterreno"},new[]{"sport","Deportivos"},
    new[]{"super","Superdeportivos"},new[]{"muscle","Muscle"},new[]{"classic","Clásicos"},
    new[]{"moto","Motos"},new[]{"van","Vans"},new[]{"truck","Camiones"},new[]{"bus","Buses"},
    new[]{"special","Especiales"}};
   int fx=32,fy=170;
   foreach(var flt in filters){
    int w=flt[1].Length>11?132:flt[1].Length>8?112:flt[1].Length>5?96:76;
    if(fx+w>948){fx=32;fy+=44;}
    var chip=new ChipPanel{Caption=flt[1],Left=fx,Top=fy,Width=w,Height=36,Cursor=Cursors.Hand};
    chip.Active=flt[0]=="all";
    string capType=flt[0];
    chip.Click+=(s2,e2)=>{filterType=capType;
     foreach(var c2 in filterChips){c2.Active=c2==chip;c2.Invalidate();}
     Fill();};
    Controls.Add(chip);filterChips.Add(chip);fx+=w+8;}
   int flowTop=fy+52;
   flow=new FlowLayoutPanel{Left=28,Top=flowTop,Width=924,Height=760-flowTop-24,BackColor=Color.FromArgb(10,10,12),
    AutoScroll=true,FlowDirection=FlowDirection.LeftToRight,WrapContents=true};
   Controls.Add(flow);ThinScrollBar.Attach(flow);
   search.TextChanged+=(s,e)=>Fill();
   Resize+=(s,e)=>{flow.Width=ClientSize.Width-64;flow.Height=ClientSize.Height-flow.Top-24;sub.Width=ClientSize.Width-64;};
   Fill();
   I18n.Apply(this);}
  void Fill(){
   flow.SuspendLayout();
   flow.Controls.Clear();
   string f=search.Text.Trim().ToLower();
   var ordered=new List<string>();
   if(f.Length==0&&filterType=="all"){
    if(suggested!=null&&suggested.Length>0)ordered.Add(suggested);
    if(current!=null&&current.Length>0&&current!=suggested)ordered.Add(current);}
   foreach(string dn in Core.DonorCars)if(!ordered.Contains(dn))ordered.Add(dn);
   int shown=0,withPhoto=0;
   foreach(string dn in ordered){
    if(filterType!="all"&&Core.DonorType(dn)!=filterType)continue;
    string hay=(dn+" "+Core.DonorName(dn)+" "+Core.DonorTypeLabel(Core.DonorType(dn))).ToLower();
    if(f.Length>0&&hay.IndexOf(f)<0)continue;
    shown++;if(CarThumb.HasPhoto(dn))withPhoto++;
    var card=new CarCard{Donor=dn,Selected=dn==current,Suggested=dn==suggested};
    string cap=dn;
    card.Click+=(s,e)=>{Chosen=cap;DialogResult=DialogResult.OK;Close();};
    flow.Controls.Add(card);}
   if(countLbl!=null)countLbl.Text=shown+" "+I18n.T("vehículos")+" · "+withPhoto+" "+I18n.T("con foto Menyoo");
   if(flow.Controls.Count==0){
    var empty=new Label{Text="Ningún auto coincide con la búsqueda.",Left=8,Top=16,Width=700,Height=30,
     ForeColor=Color.FromArgb(165,158,144),Font=new Font("Segoe UI",11),BackColor=Color.Transparent};
    flow.Controls.Add(empty);
    I18n.Apply(flow);}
   flow.ResumeLayout();}}
 class ClothingCard:Control{
  public Core.ClothingItem Item;public bool Selected;public Bitmap Thumb;
  public ClothingCard(){Width=216;Height=196;DoubleBuffered=true;Cursor=Cursors.Hand;
   BackColor=Color.FromArgb(18,17,21);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var r=new Rectangle(1,1,Width-3,Height-3);
   using(var b=new SolidBrush(Selected?Color.FromArgb(38,32,20):Color.FromArgb(18,17,21)))
    g.FillRectangle(b,r);
   using(var p=new Pen(Selected?Color.FromArgb(226,196,116):Color.FromArgb(74,62,38),Selected?2:1))
    g.DrawRectangle(p,r);
   if(Thumb!=null)g.DrawImage(Thumb,new Rectangle(8,8,Width-16,128));
   else using(var f=new Font("Segoe UI",10,FontStyle.Regular))
    TextRenderer.DrawText(g,"Generando foto real…",f,new Rectangle(8,58,Width-16,30),
     Color.FromArgb(165,158,144),TextFormatFlags.HorizontalCenter);
   if(Item!=null){
    using(var f=new Font("Segoe UI",10.5f,FontStyle.Bold))
     TextRenderer.DrawText(g,Item.Character+" · "+Item.TypeLabel,f,new Rectangle(10,142,Width-20,24),
      Color.FromArgb(246,242,233),TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
    using(var f=new Font("Segoe UI",9,FontStyle.Regular))
     TextRenderer.DrawText(g,Item.Variant,f,new Rectangle(10,166,Width-20,20),
      Color.FromArgb(165,158,144),TextFormatFlags.Left|TextFormatFlags.EndEllipsis);}}}
 class ClothingPickerForm:Form{
  public Core.ClothingItem Chosen;
  TextBox search;FlowLayoutPanel flow;Label countLbl;
  List<Core.ClothingItem> all=new List<Core.ClothingItem>();
  string filterChar="Todos",filterType="Todas";
  List<ChipPanel> charChips=new List<ChipPanel>(),typeChips=new List<ChipPanel>();
  Panel typeRow;bool closed=false;
  public ClothingPickerForm(string currentEntry){
   Text="Elegí prenda";Width=980;Height=780;MinimumSize=new Size(860,620);
   BackColor=Color.FromArgb(10,10,12);ForeColor=Color.FromArgb(242,238,230);
   Font=new Font("Segoe UI",11);StartPosition=FormStartPosition.CenterParent;DoubleBuffered=true;WindowChrome.Apply(this);
   var eyebrow=new Label{Text="C A T Á L O G O   D E   R O P A",Left=32,Top=24,Width=500,Height=22,
    ForeColor=Color.FromArgb(201,162,75),Font=new Font("Segoe UI",9,FontStyle.Bold),BackColor=Color.Transparent};
   Controls.Add(eyebrow);
   var title=new Label{Text="Elegí una prenda del juego",Left=30,Top=48,Width=760,Height=42,
    ForeColor=Color.FromArgb(246,242,233),BackColor=Color.Transparent};
   try{title.Font=new Font("Segoe UI Light",22,FontStyle.Regular);}catch{title.Font=new Font("Segoe UI",22);}
   Controls.Add(title);
   var sub=new Label{Text="Toda la ropa de Jason y Lucía, con foto real de cada prenda. Cada una tiene su plantilla propia.",
    Left=32,Top=94,Width=900,Height=26,ForeColor=Color.FromArgb(165,158,144),Font=new Font("Segoe UI",10.5f),BackColor=Color.Transparent};
   Controls.Add(sub);
   search=new TextBox{Left=32,Top=126,Width=420,Height=34,BackColor=Color.FromArgb(20,19,23),
    ForeColor=Color.FromArgb(242,238,230),BorderStyle=BorderStyle.FixedSingle,Font=new Font("Segoe UI",11)};
   Controls.Add(search);
   var searchLbl=new Label{Text="Buscar prenda…",Left=466,Top=130,Width=200,Height=26,
    ForeColor=Color.FromArgb(130,122,106),Font=new Font("Segoe UI",10),BackColor=Color.Transparent};
   Controls.Add(searchLbl);
   countLbl=new Label{Text="Leyendo el catálogo del juego…",Left=620,Top=130,Width=328,Height=26,
    ForeColor=Color.FromArgb(201,162,75),Font=new Font("Segoe UI",10,FontStyle.Bold),BackColor=Color.Transparent};
   countLbl.TextAlign=ContentAlignment.MiddleRight;Controls.Add(countLbl);
   int fx=32;
   foreach(string ch in new[]{"Todos","Jason","Lucía"}){
    var chip=new ChipPanel{Caption=ch,Left=fx,Top=170,Width=104,Height=36,Cursor=Cursors.Hand};
    chip.Active=ch=="Todos";string cap=ch;
    chip.Click+=(s,e)=>{filterChar=cap;foreach(var c in charChips){c.Active=c==chip;c.Invalidate();}Fill(currentEntry);};
    Controls.Add(chip);charChips.Add(chip);fx+=112;}
   typeRow=new Panel{Left=32,Top=214,Width=916,Height=88,BackColor=Color.FromArgb(10,10,12)};
   Controls.Add(typeRow);
   flow=new FlowLayoutPanel{Left=28,Top=310,Width=924,Height=436,BackColor=Color.FromArgb(10,10,12),
    AutoScroll=true,FlowDirection=FlowDirection.LeftToRight,WrapContents=true};
   Controls.Add(flow);ThinScrollBar.Attach(flow);
   search.TextChanged+=(s,e)=>Fill(currentEntry);
   Resize+=(s,e)=>{flow.Width=ClientSize.Width-64;flow.Height=ClientSize.Height-flow.Top-24;sub.Width=ClientSize.Width-64;typeRow.Width=ClientSize.Width-64;};
   FormClosed+=(s,e)=>closed=true;
   I18n.Apply(this);
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    var list=Core.ClothingCatalog(x=>{});
    try{BeginInvoke((Action)(()=>{
     if(closed)return;all=list;BuildTypeChips(currentEntry);Fill(currentEntry);}));}catch{}});}
  void BuildTypeChips(string currentEntry){
   typeRow.Controls.Clear();typeChips.Clear();
   var types=new List<string>();types.Add("Todas");
   foreach(var it in all)if(!types.Contains(it.TypeLabel))types.Add(it.TypeLabel);
   int fx=0,fy=0;
   foreach(string tp in types){
    int w=Math.Max(76,Math.Min(168,tp.Length*8+28));
    if(fx+w>typeRow.Width){fx=0;fy+=44;}
    if(fy>44)break;
    var chip=new ChipPanel{Caption=tp,Left=fx,Top=fy,Width=w,Height=36,Cursor=Cursors.Hand};
    chip.Active=tp=="Todas";string cap=tp;
    chip.Click+=(s,e)=>{filterType=cap;foreach(var c in typeChips){c.Active=c==chip;c.Invalidate();}Fill(currentEntry);};
    typeRow.Controls.Add(chip);typeChips.Add(chip);fx+=w+8;}
   I18n.Apply(typeRow);}
  void Fill(string currentEntry){
   if(flow==null)return;
   flow.SuspendLayout();flow.Controls.Clear();
   string f=search.Text.Trim().ToLower();
   int shown=0;var cards=new List<ClothingCard>();
   foreach(var it in all){
    if(filterChar!="Todos"&&it.Character!=filterChar)continue;
    if(filterType!="Todas"&&it.TypeLabel!=filterType)continue;
    string hay=(it.Display+" "+it.Entry).ToLower();
    if(f.Length>0&&hay.IndexOf(f)<0)continue;
    shown++;
    var card=new ClothingCard{Item=it,Selected=it.Entry==currentEntry};
    var cap=it;
    card.Click+=(s,e)=>{Chosen=cap;DialogResult=DialogResult.OK;Close();};
    flow.Controls.Add(card);cards.Add(card);}
   countLbl.Text=all.Count==0?"Leyendo el catálogo del juego…":shown+" prendas · "+all.Count+" en el juego";
   if(all.Count>0&&shown==0){
    var empty=new Label{Text="Ninguna prenda coincide con la búsqueda.",Left=8,Top=16,Width=700,Height=30,
     ForeColor=Color.FromArgb(165,158,144),Font=new Font("Segoe UI",11),BackColor=Color.Transparent};
    flow.Controls.Add(empty);I18n.Apply(flow);}
   flow.ResumeLayout();
   // Fotos reales en segundo plano, de a una, con cache en disco.
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    foreach(var card in cards){
     if(closed)return;
     Bitmap bmp=null;try{bmp=Core.ClothingGarmentThumb(card.Item.Entry);}catch{}
     if(bmp==null)continue;
     try{BeginInvoke((Action)(()=>{if(!closed){card.Thumb=bmp;card.Invalidate();}}));}
     catch{break;}}});}}
 class MainForm:Form{
  Label status,modelLabel,fileLabel,factsLabel,formatBadge,donorName,donorClass,donorReason,routeLabel,installedCount,trainerLabel,looseLabel,modeHint;
  PhotoPanel photo;
  string donorTextVal="";Button big;ModInfo cur;
  Button extBtn,intBtn;
  List<Tri> curTris;bool interiorMode=false,hasInterior=false;int interiorTris=0;
  float yaw=36.5f,pitch=19f,zoom=1f,intYaw=0f,intPitch=-6f,intZoom=1f;
  float panX=0,panY=0,intPanX=0,intPanY=0;bool panning=false,expanded=false;
  PremiumDragPanel dragPanel;RoundedPanel prevPanel,rightPanel,donorBox,helpPanel,aboutPanel;Button clearBtn,expandBtn;Label donorArrow,donorLabel;
  Panel sidebar;Button navHome,navInstalled,navHelp,navAbout;Label navCount;string currentView="home";int installedTotal=0;
  bool replaceMode=false;bool homeEmpty=true;Button modeAddonBtn,modeReplaceBtn;Label modeLabel,installedSummary;
  Panel wizardOverlay;Label wizardStatus;bool wizardForced=false;Button wizardRunnerBtn,wizardLooseBtn,wizardStartBtn;
  Panel langOverlay;FlagButton sideFlag;Label sideLangLabel;bool langFirstRun=false;
  System.Windows.Forms.Timer i18nTimer;
  bool dragging=false,rendering=false,pendingRender=false,pendingFast=false;Point lastMouse;int renderSeq=0;
  Dictionary<string,Bitmap> angleCache=new Dictionary<string,Bitmap>();
  FlowLayoutPanel installedFlow;TextBox searchBox;TextBox addonNameBox;Label addonNameLabel,addonNameHint;RoundedPanel addonNamePanel;
  string installedCategory="Todos";List<ChipPanel> catChips=new List<ChipPanel>();
  string installedDateFilter="Todas";string installedDateSort="Recientes";
  List<ChipPanel> dateChips=new List<ChipPanel>();List<ChipPanel> sortChips=new List<ChipPanel>();
  Button updateBtn;Label updateStatus;Core.UpdateInfo pendingUpdate=null;bool updateBusy=false;
  LoadingOverlay loading;Button cancelLoadBtn;System.Windows.Forms.Timer loadTimer;
  // Progreso de conversion/instalacion (1.6.2): barrita + etapa + tiempo.
  Panel progressPanel;Label progressStage,progressTime;GoldProgressBar progressBar;
  Panel typePanel;Label typeHint;List<Button> typeBtns=new List<Button>();string selectedType="vehiculo";
  Panel vinylPanel;Button vinylPosBtn,vinylMinusBtn,vinylPlusBtn;Label vinylScaleLabel;
  Panel clothingPanel;Button clothingCharBtn,clothingTypeBtn,clothingExportBtn,clothingImportBtn;Label clothingHint;
  string progressCategory="",progressName="",progressBucket="prepare";int progressPhraseIdx=0;long progressPhraseAt=0;
  System.Windows.Forms.Timer progressTimer;Stopwatch progressSw=new Stopwatch();
  bool converting=false;bool resumeChecked=false;
  int loadSeq=0;bool loadBusy=false;string pendingLoad=null;Stopwatch loadSw=new Stopwatch();
  public string StatusText{get{return status.Text;}}
  public string CurrentName{get{return cur!=null?cur.DisplayName:"";}}
  List<ChipPanel> chips=new List<ChipPanel>();
  List<MemoryStream> streams=new List<MemoryStream>();
  class DesignBox{public Control C;public Rectangle R;public float FontSize;public FontStyle Style;public string Family="Segoe UI";}
  List<DesignBox> design=new List<DesignBox>();bool designCaptured=false;
  Color bg=Color.FromArgb(10,10,12),card=Color.FromArgb(16,16,19),card2=Color.FromArgb(20,19,23);
  Color gold=Color.FromArgb(201,162,75),goldLight=Color.FromArgb(226,196,116),goldDark=Color.FromArgb(122,96,42),txt=Color.FromArgb(242,238,230),mut=Color.FromArgb(165,158,144);
  Label L(string text,int x,int y,int w,int h,float size,Color color,FontStyle style,Control parent){
   var l=new Label{Text=text,Left=x,Top=y,Width=w,Height=h,ForeColor=color,BackColor=Color.Transparent,
    Font=new Font("Segoe UI",size,style),TextAlign=ContentAlignment.MiddleLeft};
   parent.Controls.Add(l);return l;}
  Image Embedded(string name){
   try{var rs=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    if(rs==null)return null;var ms=new MemoryStream();rs.CopyTo(ms);ms.Position=0;streams.Add(ms);return Image.FromStream(ms);}catch{return null;}}
  Image LoadImageFile(string path){
   try{using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read)){var ms=new MemoryStream();fs.CopyTo(ms);ms.Position=0;streams.Add(ms);return Image.FromStream(ms);}}catch{return null;}}
  public MainForm(){
   Text="Focus VI Mod Loader";ClientSize=new Size(1320,900);MinimumSize=new Size(1336,939);
   BackColor=bg;ForeColor=txt;Font=new Font("Segoe UI",11);AllowDrop=true;DoubleBuffered=true;
   StartPosition=FormStartPosition.CenterScreen;WindowChrome.Apply(this);

   // Sidebar elegante: logo grande, navegación, runner y firma. Sin título en la home.
   sidebar=new Panel{Left=0,Top=0,Width=248,Height=900,BackColor=Color.FromArgb(13,13,17)};
   sidebar.Paint+=(s,e)=>{using(var pen=new Pen(Color.FromArgb(58,48,26),1))e.Graphics.DrawLine(pen,247,0,247,900);};
   Controls.Add(sidebar);
   var hLogo=new AlphaImage{Left=14,Top=14,Width=220,Height=146,Glow=true,Trim=0.075f};
   hLogo.Img=Embedded("logo-anim.gif")??Embedded("logo.png")??Embedded("logo.gif");hLogo.AccessibleName="Focus VI Mod Loader";sidebar.Controls.Add(hLogo);
   var sideLine=new Panel{Left=24,Top=174,Width=200,Height=1,BackColor=Color.FromArgb(58,48,26)};sidebar.Controls.Add(sideLine);
   navHome=MakeNav("Inicio",196,"home");
   navInstalled=MakeNav("Mods instalados",256,"installed");
   navHelp=MakeNav("Ayuda",316,"help");
   navAbout=MakeNav("Acerca de",376,"about");
   navCount=L("0",188,267,34,30,11,gold,FontStyle.Bold,sidebar);
   navCount.TextAlign=ContentAlignment.MiddleCenter;navCount.Cursor=Cursors.Hand;
   navCount.Click+=(s,e)=>ShowView("installed");navCount.Visible=false;
   var langLine=new Panel{Left=24,Top=448,Width=200,Height=1,BackColor=Color.FromArgb(58,48,26)};sidebar.Controls.Add(langLine);
   sideFlag=new FlagButton{Left=82,Top=466,Width=84,Height=54,LangCode=I18n.Lang,Selected=true};
   sideFlag.AccessibleName="Idioma";sidebar.Controls.Add(sideFlag);
   sideFlag.Click+=(s,e)=>ShowLanguagePicker(false);
   sideLangLabel=L("Idioma",24,526,200,22,10,mut,FontStyle.Bold,sidebar);
   sideLangLabel.TextAlign=ContentAlignment.MiddleCenter;sideLangLabel.Cursor=Cursors.Hand;
   sideLangLabel.Click+=(s,e)=>ShowLanguagePicker(false);
   var runLine=new Panel{Left=24,Top=604,Width=200,Height=1,BackColor=Color.FromArgb(58,48,26)};sidebar.Controls.Add(runLine);
   var runEyebrow=L("R U N N E R   E N   U S O",24,622,200,22,8.5f,gold,FontStyle.Bold,sidebar);
   runEyebrow.TextAlign=ContentAlignment.MiddleCenter;
   routeLabel=L("",24,646,200,30,13,txt,FontStyle.Bold,sidebar);
   routeLabel.AutoEllipsis=true;routeLabel.TextAlign=ContentAlignment.MiddleCenter;
   var change=new Button{Text="Cambiar ruta",Left=44,Top=686,Width=160,Height=40,BackColor=card,ForeColor=gold,
    Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   change.FlatAppearance.BorderColor=goldDark;change.FlatAppearance.BorderSize=1;sidebar.Controls.Add(change);
   change.Click+=(s,e)=>ChangeRoute();
   trainerLabel=L("",24,734,200,20,9.5f,mut,FontStyle.Regular,sidebar);
   trainerLabel.TextAlign=ContentAlignment.MiddleCenter;
   looseLabel=L("",24,756,200,20,9.5f,mut,FontStyle.Regular,sidebar);
   looseLabel.TextAlign=ContentAlignment.MiddleCenter;
   UpdateRouteLabel();

   // Drag & drop
   dragPanel=new PremiumDragPanel{Left=272,Top=306,Width=1024,Height=228,BackColor=bg,AllowDrop=true,Cursor=Cursors.Hand};
   Controls.Add(dragPanel);var drag=dragPanel;
   var choose=new Button{Text="Elegir archivo",Left=838,Top=58,Width=158,Height=42,BackColor=Color.FromArgb(20,19,23),ForeColor=goldLight,
    Font=new Font("Segoe UI",11,FontStyle.Regular),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   choose.FlatAppearance.BorderSize=0;drag.Controls.Add(choose);
   bool chooseHover=false;
   choose.MouseEnter+=(s,e)=>{chooseHover=true;choose.Invalidate();drag.Hover=true;drag.Invalidate();};
   choose.MouseLeave+=(s,e)=>{chooseHover=false;choose.Invalidate();};
   choose.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    var r=new Rectangle(1,1,choose.Width-3,choose.Height-3);
    using(var path=RoundedPanel.Round(r,(choose.Height-3)/2)){
     using(var b=new LinearGradientBrush(r,chooseHover?Color.FromArgb(52,44,26):Color.FromArgb(30,27,20),
       chooseHover?Color.FromArgb(36,30,18):Color.FromArgb(20,19,23),LinearGradientMode.Vertical))g.FillPath(b,path);
     using(var p=new Pen(chooseHover?goldLight:goldDark,1.2f))g.DrawPath(p,path);}
    TextRenderer.DrawText(g,choose.Text,choose.Font,r,chooseHover?Color.FromArgb(246,230,190):goldLight,
     TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
   choose.Click+=(s,e)=>ChooseFile();
   drag.Click+=(s,e)=>ChooseFile();
   drag.MouseEnter+=(s,e)=>{drag.Hover=true;drag.Invalidate();};
   drag.MouseLeave+=(s,e)=>{drag.Hover=false;drag.Invalidate();};
   var dragTimer=new System.Windows.Forms.Timer{Interval=16};
   dragTimer.Tick+=(s2,e2)=>{if(drag.Visible)drag.Invalidate();};dragTimer.Start();
   string[] chipNames={"GTA San Andreas","GTA IV","GTA V","GTA VI","Modelos 3D","Assetto Corsa","BeamNG"};
   string[] chipLogos={"logo-sa.png","logo-iv.png","logo-v.png","logo-vi.png","logo-3d.png","logo-assetto.png","logo-beamng.png"};
   int chipW=60;int chipX=24;
   for(int i=0;i<chipNames.Length;i++){
    var chip=new ChipPanel{Caption=chipNames[i],Logo=Embedded(chipLogos[i]),Left=chipX,Top=150,Width=chipW,Height=chipW};
    chip.AccessibleName=chipNames[i];
    drag.Controls.Add(chip);chips.Add(chip);chipX+=chipW+8;}
   HighlightChip("");var chipTimer=new System.Windows.Forms.Timer{Interval=16};chipTimer.Tick+=(s2,e2)=>{foreach(var c in chips)if(c.Breathing)c.Invalidate();};chipTimer.Start();
   // Selector inicial en la home: que queres meter. Visible al abrir;
   // si arrastras un archivo sin elegir, se detecta y salta a su tipo.
   typePanel=new Panel{Left=272,Top=24,Width=1024,Height=258,BackColor=bg};
   Controls.Add(typePanel);
   L("¿Qué querés meter?",0,0,700,40,24,txt,FontStyle.Bold,typePanel);
   L("Elegí el tipo o arrastrá el archivo: se detecta solo y abre su interfaz.",2,44,900,24,11.5f,mut,FontStyle.Regular,typePanel);
   string[] typeIds={"vehiculo","ropa","mapa","vinilo","paquete"};
   string[] typeTitles={"Vehículo","Ropa","Mapa","Vinilo","Paquete"};
   string[] typeSubs={"Addon o reemplazo","Ped addon","Lugar addon","PNG suelto","Con manifiesto"};
   for(int i=0;i<typeIds.Length;i++){
    string tid=typeIds[i];string ttl=typeTitles[i];string tsub=typeSubs[i];
    var tb=new Button{Text="",AccessibleName=tid,Left=i*208,Top=82,Width=192,Height=118,BackColor=bg,ForeColor=txt,
     Font=new Font("Segoe UI",15,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
    tb.FlatAppearance.BorderSize=0;tb.FlatAppearance.MouseOverBackColor=bg;tb.FlatAppearance.MouseDownBackColor=bg;
    bool thover=false;
    tb.MouseEnter+=(s2,e2)=>{thover=true;tb.Invalidate();};
    tb.MouseLeave+=(s2,e2)=>{thover=false;tb.Invalidate();};
    tb.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
     bool active=selectedType==tid;
     var r=new Rectangle(1,1,tb.Width-3,tb.Height-3);
     using(var path=RoundedPanel.Round(r,16)){
      using(var b=new LinearGradientBrush(r,active?Color.FromArgb(58,47,26):thover?Color.FromArgb(34,31,24):Color.FromArgb(22,21,25),
        active?Color.FromArgb(36,29,17):Color.FromArgb(14,14,17),LinearGradientMode.Vertical))g.FillPath(b,path);
      using(var pen=new Pen(active?goldLight:thover?goldDark:Color.FromArgb(58,48,26),active?2f:1.1f))g.DrawPath(pen,path);}
     TextRenderer.DrawText(g,I18n.T(ttl),new Font("Segoe UI",16,FontStyle.Bold),new Rectangle(16,14,tb.Width-32,32),
      active?goldLight:txt,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
     TextRenderer.DrawText(g,I18n.T(tsub),new Font("Segoe UI",10.5f,FontStyle.Regular),new Rectangle(16,52,tb.Width-32,52),
      mut,TextFormatFlags.Left|TextFormatFlags.Top|TextFormatFlags.WordBreak);
     if(active)TextRenderer.DrawText(g,"✓",new Font("Segoe UI",15,FontStyle.Bold),new Rectangle(tb.Width-42,10,30,30),
      goldLight,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
    tb.Click+=(s2,e2)=>SelectType(tid,true);
    typePanel.Controls.Add(tb);typeBtns.Add(tb);}
   typeHint=L("",2,212,1020,28,11.5f,gold,FontStyle.Regular,typePanel);typeHint.AutoEllipsis=true;

   // Mod elegido: foto real a la izquierda, datos a la derecha
   prevPanel=new RoundedPanel{Left=272,Top=268,Width=1024,Height=484,FillColor=card,BorderColor=Color.FromArgb(58,48,26),Radius=16,BackColor=bg};
   Controls.Add(prevPanel);var prev=prevPanel;
   photo=new PhotoPanel{Left=10,Top=10,Width=560,Height=464,BackColor=card,Cursor=Cursors.SizeAll};
   prev.Controls.Add(photo);
   loading=new LoadingOverlay{Left=10,Top=10,Width=560,Height=464};
   prev.Controls.Add(loading);
   cancelLoadBtn=new Button{Text="Cancelar carga",Left=210,Top=402,Width=140,Height=34,BackColor=card2,ForeColor=gold,
    Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Visible=false};
   cancelLoadBtn.FlatAppearance.BorderColor=goldDark;cancelLoadBtn.FlatAppearance.BorderSize=1;
   prev.Controls.Add(cancelLoadBtn);
   cancelLoadBtn.Click+=(s2,e2)=>CancelLoad();
   loadTimer=new System.Windows.Forms.Timer{Interval=50};
   loadTimer.Tick+=(s2,e2)=>{photo.LoadAngle=(photo.LoadAngle+14)%360;photo.LoadElapsedMs=loadSw.ElapsedMilliseconds;photo.Invalidate();};
   extBtn=new Button{Text="Exterior",Left=372,Top=8,Width=84,Height=30,BackColor=Color.FromArgb(216,184,102),ForeColor=Color.Black,
    Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Enabled=false};
   extBtn.FlatAppearance.BorderColor=goldDark;extBtn.FlatAppearance.BorderSize=1;photo.Controls.Add(extBtn);
   intBtn=new Button{Text="Interior",Left=462,Top=8,Width=84,Height=30,BackColor=card2,ForeColor=gold,
    Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Enabled=false};
   intBtn.FlatAppearance.BorderColor=goldDark;intBtn.FlatAppearance.BorderSize=1;photo.Controls.Add(intBtn);
   expandBtn=new Button{Text="Agrandar",Left=8,Top=36,Width=98,Height=30,BackColor=card2,ForeColor=gold,Enabled=false,
    Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   expandBtn.FlatAppearance.BorderColor=goldDark;expandBtn.FlatAppearance.BorderSize=1;photo.Controls.Add(expandBtn);
   expandBtn.Click+=(s2,e2)=>ToggleExpand();
   extBtn.Click+=(s2,e2)=>SetInterior(false);
   intBtn.Click+=(s2,e2)=>SetInterior(true);
   loading.BringToFront();cancelLoadBtn.BringToFront();
   photo.MouseDown+=(s2,e2)=>{if(photo.Loading){CancelLoad();return;}if(curTris==null)return;
    if(e2.Button==MouseButtons.Left){dragging=true;panning=false;lastMouse=e2.Location;photo.Focus();}
    else if(e2.Button==MouseButtons.Middle||e2.Button==MouseButtons.Right){dragging=true;panning=true;lastMouse=e2.Location;photo.Focus();}};
   photo.MouseMove+=(s2,e2)=>{
    if(!dragging||curTris==null)return;
    float mdx=e2.X-lastMouse.X,mdy=e2.Y-lastMouse.Y;lastMouse=e2.Location;
    if(panning){float k=(expanded?1280f:880f)/Math.Max(1,photo.Width);
     if(interiorMode){intPanX+=mdx*k;intPanY+=mdy*k;}else{panX+=mdx*k;panY+=mdy*k;}
     RenderView(true);return;}
    if(interiorMode){intYaw+=mdx*0.35f;intPitch-=mdy*0.25f;
     if(intYaw>150)intYaw=150;if(intYaw<-150)intYaw=-150;
     if(intPitch>55)intPitch=55;if(intPitch<-55)intPitch=-55;}
    else{yaw+=mdx*0.45f;pitch+=mdy*0.3f;
     if(pitch>78)pitch=78;if(pitch<-12)pitch=-12;}
    RenderView(true);};
   photo.MouseUp+=(s2,e2)=>{if(dragging){dragging=false;panning=false;RenderView(false);}};
   photo.MouseEnter+=(s2,e2)=>photo.Focus();
   photo.MouseWheel+=(s2,e2)=>{
    if(curTris==null)return;
    float f=e2.Delta>0?1.18f:0.847f;
    if(interiorMode){intZoom*=f;if(intZoom>60f)intZoom=60f;if(intZoom<0.05f)intZoom=0.05f;}
    else{zoom*=f;if(zoom>60f)zoom=60f;if(zoom<0.05f)zoom=0.05f;}
    RenderView(true);};
   photo.DoubleClick+=(s2,e2)=>{
    if(curTris==null)return;
    if(interiorMode){intYaw=0;intPitch=-6;intZoom=1;intPanX=0;intPanY=0;}
    else{yaw=36.5f;pitch=19;zoom=1;panX=0;panY=0;}
    RenderView(false);};
   int dx=594;
   modelLabel=L("Elegí un mod para empezar",dx,28,400,42,20,txt,FontStyle.Bold,prev);modelLabel.AutoEllipsis=true;
   fileLabel=L("El nombre y los datos aparecen acá.",dx,74,400,24,10,mut,FontStyle.Regular,prev);fileLabel.AutoEllipsis=true;
   var sep=new Panel{Left=dx,Top=110,Width=400,Height=1,BackColor=Color.FromArgb(58,48,26)};prev.Controls.Add(sep);
   L("Formato detectado",dx,126,200,24,11,mut,FontStyle.Regular,prev);
   var badgeP=new RoundedPanel{Left=dx,Top=154,Width=360,Height=40,FillColor=Color.FromArgb(30,25,15),BorderColor=goldDark,Radius=10,BackColor=card};
   prev.Controls.Add(badgeP);
   formatBadge=L("—",14,6,302,26,12,gold,FontStyle.Bold,badgeP);formatBadge.AutoEllipsis=true;
   factsLabel=L("",dx,200,400,38,11,txt,FontStyle.Regular,prev);
   factsLabel.TextAlign=ContentAlignment.TopLeft;
   modeLabel=L("Modo de instalacion",dx,240,280,22,11,mut,FontStyle.Regular,prev);
   modeAddonBtn=MakeModeButton("Addon · auto nuevo",dx,262,196,false);
   modeReplaceBtn=MakeModeButton("Reemplazar auto",dx+204,262,196,true);
   modeHint=L("",dx,302,400,18,9,mut,FontStyle.Regular,prev);modeHint.AutoEllipsis=true;
   addonNameLabel=L("Nombre en el trainer",dx,322,210,20,11,mut,FontStyle.Regular,prev);
   addonNameHint=L("1-15: a-z, 0-9, _",dx+190,322,210,20,9,mut,FontStyle.Regular,prev);
   addonNameHint.TextAlign=ContentAlignment.MiddleRight;addonNameHint.AutoEllipsis=true;
   addonNamePanel=new RoundedPanel{Left=dx,Top=342,Width=400,Height=36,FillColor=card2,BorderColor=goldDark,Radius=10,BackColor=card};
   prev.Controls.Add(addonNamePanel);
   addonNameBox=new TextBox{Left=14,Top=7,Width=372,Height=24,BackColor=card2,ForeColor=txt,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",12,FontStyle.Bold),MaxLength=48};
   addonNameBox.AccessibleDescription="__notranslate__";
   addonNamePanel.Controls.Add(addonNameBox);
   addonNameBox.TextChanged+=(s2,e2)=>{
    if(cur==null)return;
    if(cur.Category=="Vinilos"&&cur.InstallKind=="vinyl-addon"){
     cur.DisplayName=addonNameBox.Text.Trim();return;}
    string err;string ok=Core.ValidateAddonName(addonNameBox.Text,cur,out err,false,true);
    if(ok==null){
     addonNameHint.Text=err.Contains("quedaria")?"Muy largo: m\u00e1ximo "+Core.AddonNameMax(cur)+" (a-z, 0-9, _)":err;
     addonNameHint.ForeColor=Color.FromArgb(220,150,120);return;}
    cur.AddonName=ok;
    string instName,instDisplay,instDetail;
    if(Core.InstalledMatch(cur,false,donorTextVal,out instName,out instDisplay,out instDetail)){
     addonNameHint.Text="Ya instalado \u00b7 pide confirmaci\u00f3n";
     addonNameHint.ForeColor=Color.FromArgb(226,196,116);}
    else if(addonNameBox.Text.Trim()!=ok){
     addonNameHint.Text="Queda: "+ok+" ("+ok.Length+"/"+Core.AddonNameMax(cur)+")";
     addonNameHint.ForeColor=Color.FromArgb(140,200,140);}
    else{
     addonNameHint.Text="Se busca as\u00ed en el trainer ("+ok.Length+"/"+Core.AddonNameMax(cur)+")";
     addonNameHint.ForeColor=Color.FromArgb(140,200,140);}
    RefreshFacts();};
   donorLabel=L("Donante (toca para elegir)",dx,382,300,22,11,mut,FontStyle.Regular,prev);
   donorBox=new RoundedPanel{Left=dx,Top=404,Width=400,Height=58,FillColor=card2,BorderColor=goldDark,Radius=12,BackColor=card,Cursor=Cursors.Hand};
   prev.Controls.Add(donorBox);
   donorName=L("\u2014",126,5,220,26,13,txt,FontStyle.Bold,donorBox);
   donorClass=L("Se sugiere al cargar un mod",126,30,220,20,10,mut,FontStyle.Regular,donorBox);
   donorBox.Paint+=(s2,e2)=>{
    float dk=donorBox.Width/400f;
    var tr=new Rectangle((int)(8*dk),(int)(7*dk),(int)(104*dk),(int)(44*dk));
    using(var path=RoundedPanel.Round(tr,8)){var old=e2.Graphics.Clip;e2.Graphics.SetClip(path);
     if(cur!=null&&cur.Category!="Vehículos"){
      using(var b=new LinearGradientBrush(tr,Color.FromArgb(44,37,22),Color.FromArgb(18,16,13),LinearGradientMode.Vertical))
       e2.Graphics.FillRectangle(b,tr);
      string glyph=cur.Category=="Ropa"?"Ropa":cur.Category=="Mapas"?"Mapa":cur.Category=="Vinilos"?"Vinilo":"Pack";
      TextRenderer.DrawText(e2.Graphics,I18n.T(glyph),new Font("Segoe UI",11,FontStyle.Bold),tr,
       Color.FromArgb(226,196,116),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
     else if(donorTextVal.Length>0)CarThumb.Draw(e2.Graphics,tr,donorTextVal,cur==null);
     else using(var b=new SolidBrush(Color.FromArgb(16,15,18)))e2.Graphics.FillRectangle(b,tr);
     e2.Graphics.Clip=old;
     using(var pen=new Pen(Color.FromArgb(70,216,184,102),1f))e2.Graphics.DrawPath(pen,path);}};
   donorArrow=L("v",356,14,30,30,13,gold,FontStyle.Bold,donorBox);donorArrow.TextAlign=ContentAlignment.MiddleCenter;
   donorBox.Click+=(s2,e2)=>{
    if(cur==null)return;
    if(cur.Category=="Vinilos"&&cur.InstallKind=="vinyl-addon")OpenVinylSlotPicker();
    else if(cur.Category=="Mapas"){
     using(var mp=new MapPointForm(Core.MapPointOverride)){
      if(mp.ShowDialog(this)==DialogResult.OK){Core.MapPointOverride=mp.PointText;SetMode(replaceMode);}}}
    else OpenDonorPicker();};
   donorName.Click+=(s2,e2)=>OpenDonorPicker();
   donorClass.Click+=(s2,e2)=>OpenDonorPicker();
   donorArrow.Click+=(s2,e2)=>OpenDonorPicker();
   donorReason=L("",dx,464,400,20,10,mut,FontStyle.Regular,prev);
   donorReason.TextAlign=ContentAlignment.TopLeft;
   // Controles propios del vinilo: posicion dentro del lienzo + escala.
   vinylPanel=new Panel{Left=dx,Top=238,Width=400,Height=80,BackColor=card,Visible=false};
   prev.Controls.Add(vinylPanel);
   L("Posición en el lienzo",0,0,200,20,11,mut,FontStyle.Regular,vinylPanel);
   L("Tamaño",252,0,148,20,11,mut,FontStyle.Regular,vinylPanel);
   vinylPosBtn=new Button{Text="Abajo",Left=0,Top=24,Width=196,Height=38,BackColor=card2,ForeColor=goldLight,
    Font=new Font("Segoe UI",11,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   vinylPosBtn.FlatAppearance.BorderColor=goldDark;vinylPosBtn.FlatAppearance.BorderSize=1;vinylPanel.Controls.Add(vinylPosBtn);
   vinylPosBtn.Click+=(s2,e2)=>CycleVinylPosition();
   vinylMinusBtn=new Button{Text="−",Left=252,Top=24,Width=42,Height=38,BackColor=card2,ForeColor=goldLight,
    Font=new Font("Segoe UI",14,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   vinylMinusBtn.FlatAppearance.BorderColor=goldDark;vinylPanel.Controls.Add(vinylMinusBtn);
   vinylMinusBtn.Click+=(s2,e2)=>SetVinylScale((cur!=null?cur.VinylScalePct:100)-10);
   vinylScaleLabel=L("100%",298,24,58,38,12,txt,FontStyle.Bold,vinylPanel);
   vinylScaleLabel.TextAlign=ContentAlignment.MiddleCenter;vinylScaleLabel.AccessibleDescription="__notranslate__";
   vinylPlusBtn=new Button{Text="+",Left=358,Top=24,Width=42,Height=38,BackColor=card2,ForeColor=goldLight,
    Font=new Font("Segoe UI",14,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   vinylPlusBtn.FlatAppearance.BorderColor=goldDark;vinylPanel.Controls.Add(vinylPlusBtn);
   vinylPlusBtn.Click+=(s2,e2)=>SetVinylScale((cur!=null?cur.VinylScalePct:100)+10);

   // Diseñador de ropa: personaje, tipo, plantilla PNG e importacion.
   clothingPanel=new Panel{Left=dx,Top=238,Width=400,Height=80,BackColor=card,Visible=false};
   prev.Controls.Add(clothingPanel);
   clothingCharBtn=new Button{Text="Elegí prenda",Left=0,Top=0,Width=120,Height=36,BackColor=card2,ForeColor=goldLight,Font=new Font("Segoe UI",11,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   clothingTypeBtn=new Button{Text="Catálogo",Left=128,Top=0,Width=76,Height=36,BackColor=card2,ForeColor=goldLight,Font=new Font("Segoe UI",11,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   clothingExportBtn=new Button{Text="Plantilla",Left=212,Top=0,Width=84,Height=36,BackColor=card2,ForeColor=txt,Font=new Font("Segoe UI",9,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   clothingImportBtn=new Button{Text="Importar",Left=312,Top=0,Width=88,Height=36,BackColor=card2,ForeColor=txt,Font=new Font("Segoe UI",9,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   foreach(var cb in new[]{clothingCharBtn,clothingTypeBtn,clothingExportBtn,clothingImportBtn}){
    cb.FlatAppearance.BorderColor=goldDark;cb.FlatAppearance.BorderSize=1;clothingPanel.Controls.Add(cb);}
   clothingHint=L("Exportá la plantilla, editala con IA o a mano y volvé a importarla.",0,44,400,32,9.5f,mut,FontStyle.Regular,clothingPanel);
   clothingHint.AutoEllipsis=true;
   clothingCharBtn.Click+=(s2,e2)=>PickClothingGarment();
   clothingTypeBtn.Click+=(s2,e2)=>PickClothingGarment();
   clothingExportBtn.Click+=(s2,e2)=>ExportClothingTemplate();
   clothingImportBtn.Click+=(s2,e2)=>ImportClothingDesign();
   // Acciones: botón dorado premium (emblema, subtítulo según la acción, brillo que barre)
   // y Limpiar en cristal fantasma, a juego con el bloque de arrastre y la sidebar.
   big=new Button{Text="Convertir e instalar",Left=272,Top=768,Width=876,Height=60,BackColor=bg,ForeColor=Color.Black,
    Font=new Font("Segoe UI",16,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   big.FlatAppearance.BorderSize=0;big.FlatAppearance.MouseOverBackColor=bg;big.FlatAppearance.MouseDownBackColor=bg;
   Controls.Add(big);
   bool bigHover=false,bigDown=false;
   big.MouseEnter+=(s,e)=>{bigHover=true;big.Invalidate();};
   big.MouseLeave+=(s,e)=>{bigHover=false;bigDown=false;big.Invalidate();};
   big.MouseDown+=(s,e)=>{bigDown=true;big.Invalidate();};
   big.MouseUp+=(s,e)=>{bigDown=false;big.Invalidate();};
   var bigTimer=new System.Windows.Forms.Timer{Interval=16};
   bigTimer.Tick+=(s2,e2)=>{if(big.Visible&&big.Enabled)big.Invalidate();};bigTimer.Start();
   big.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
    float k=Math.Max(0.6f,big.Height/60f);bool en=big.Enabled;
    var r=new Rectangle(1,1,big.Width-3,big.Height-3);int rad=(int)(16*k);
    // sombra suave bajo el botón
    using(var sh=RoundedPanel.Round(new Rectangle(3,(int)(5*k),big.Width-6,big.Height-6),rad))
     using(var sb=new SolidBrush(Color.FromArgb(80,0,0,0)))g.FillPath(sb,sh);
    using(var path=RoundedPanel.Round(r,rad)){
     // dorado con cuerpo: luz arriba, riqueza en el medio, profundidad abajo
     using(var b=new LinearGradientBrush(r,Color.Black,Color.Black,LinearGradientMode.Vertical)){
      var blend=new ColorBlend(4);
      if(en){blend.Colors=new Color[]{bigHover?Color.FromArgb(248,226,168):Color.FromArgb(240,214,146),
        bigHover?Color.FromArgb(228,194,110):Color.FromArgb(216,184,102),
        Color.FromArgb(190,150,70),bigDown?Color.FromArgb(140,104,40):Color.FromArgb(156,118,46)};}
      else{blend.Colors=new Color[]{Color.FromArgb(42,40,44),Color.FromArgb(36,34,38),
        Color.FromArgb(28,27,31),Color.FromArgb(23,22,26)};}
      blend.Positions=new float[]{0f,0.42f,0.78f,1f};b.InterpolationColors=blend;g.FillPath(b,path);}
     var oldClip=g.Clip;g.SetClip(path);
     // brillo que barre el dorado, lento y sutil, como en el bloque de arrastre
     if(en){double sweep=(((Environment.TickCount%7000)+7000)%7000)/7000.0;
      float sx=(float)(-320+sweep*(big.Width+640));
      using(var sheen=new GraphicsPath()){
       sheen.AddPolygon(new PointF[]{new PointF(sx,big.Height),new PointF(sx+170*k,0),
        new PointF(sx+340*k,0),new PointF(sx+170*k,big.Height)});
       using(var b=new LinearGradientBrush(new RectangleF(sx,0,340*k,big.Height),
         Color.FromArgb(0,255,246,220),Color.FromArgb(bigHover?64:40,255,246,220),LinearGradientMode.Horizontal))
        g.FillPath(b,sheen);}}
     // cristal: luz superior que se apaga hacia el medio
     var gloss=new Rectangle(r.X+2,r.Y+2,r.Width-4,(int)(30*k));
     using(var gb=new LinearGradientBrush(gloss,Color.FromArgb(en?52:14,255,250,232),
       Color.FromArgb(0,255,250,232),LinearGradientMode.Vertical))g.FillRectangle(gb,gloss);
     g.Clip=oldClip;
     // filete exterior + filete interior de joyería
     using(var p=new Pen(en?Color.FromArgb(246,226,170):Color.FromArgb(62,54,38),1.2f))g.DrawPath(p,path);
     var r2=new Rectangle((int)(6*k),(int)(6*k),big.Width-(int)(12*k),big.Height-(int)(12*k));
     using(var p2=RoundedPanel.Round(r2,Math.Max(4,rad-(int)(5*k))))
      using(var pen=new Pen(Color.FromArgb(en?86:30,90,66,22),1f))g.DrawPath(pen,p2);}
    // emblema: doble anillo con flecha hacia la bandeja, en tinta oscura sobre el dorado
    float ex=44*k,ey=big.Height/2f,er=19*k;
    Color ink=en?Color.FromArgb(46,34,12):Color.FromArgb(120,112,96);
    Color inkSoft=Color.FromArgb(en?150:70,70,52,18);
    using(var pen=new Pen(inkSoft,1.3f*k))g.DrawEllipse(pen,ex-er,ey-er,er*2,er*2);
    float er2=er-5*k;
    using(var pen=new Pen(Color.FromArgb(en?80:40,70,52,18),1f))g.DrawEllipse(pen,ex-er2,ey-er2,er2*2,er2*2);
    using(var pen=new Pen(ink,2.4f*k)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
     g.DrawLine(pen,ex,ey-10*k,ex,ey+5*k);
     g.DrawLine(pen,ex-6*k,ey-1*k,ex,ey+5*k);
     g.DrawLine(pen,ex+6*k,ey-1*k,ex,ey+5*k);
     g.DrawLine(pen,ex-9*k,ey+11*k,ex+9*k,ey+11*k);}
    // título + subtítulo honesto según la acción que va a hacer
    string sub="Addon o reemplazo · vos elegís antes de convertir";
    if(cur!=null){
     string act=Core.ActionText(cur,replaceMode);
     if(act.Contains("(reemplazo)"))sub="La app convierte a .zft e instala loose reemplazando el auto elegido";
     else if(act.Contains("(addon)")&&cur.Category=="Vehículos")sub="La app convierte a .zft, registra el addon y lo instala sin paso manual";
     else if(act.StartsWith("Reemplazar"))sub="Instalación loose · desactivándolo vuelve el auto original";
     else if(act.StartsWith("Instalar en"))sub="Instalación loose en segundos ·";
     else if(act.StartsWith("Instalar ropa"))sub="Tu diseño queda listo en el juego";
     else if(act.StartsWith("Instalar mapa"))sub="Lugar addon · confirmás el punto antes de convertir";
     else if(act.StartsWith("Instalar vinilo"))sub="Sticker addon en el slot elegido ·";
     else if(act.StartsWith("Instalar paquete"))sub="Paquete GTA VI ·";
     else if(act.StartsWith("Informar"))sub="Todavía no se instala: se genera el informe, sin humo";}
    sub=I18n.T(sub);
    int tx=(int)(80*k);
    using(var tf=new Font("Segoe UI",16f*k,FontStyle.Bold))
     TextRenderer.DrawText(g,I18n.T(big.Text),tf,new Rectangle(tx,(int)(5*k),big.Width-tx-(int)(86*k),(int)(30*k)),
      en?Color.FromArgb(26,19,7):Color.FromArgb(120,112,96),
      TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
    using(var sf=new Font("Segoe UI",9.5f*k,FontStyle.Regular))
     TextRenderer.DrawText(g,sub,sf,new Rectangle(tx+1,(int)(34*k),big.Width-tx-(int)(86*k),(int)(20*k)),
      en?Color.FromArgb(84,62,24):Color.FromArgb(96,90,78),
      TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
    // chevron en anillo a la derecha: invita a avanzar
    float cx2=big.Width-42*k;
    using(var pen=new Pen(inkSoft,1.3f*k))g.DrawEllipse(pen,cx2-er,ey-er,er*2,er*2);
    using(var pen=new Pen(ink,2.4f*k)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
     g.DrawLine(pen,cx2-4*k,ey-8*k,cx2+5*k,ey);
     g.DrawLine(pen,cx2+5*k,ey,cx2-4*k,ey+8*k);}};
   clearBtn=new Button{Text="Limpiar",Left=1164,Top=768,Width=132,Height=60,BackColor=bg,ForeColor=mut,Enabled=false,
    Font=new Font("Segoe UI",12,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};var clear=clearBtn;
   clear.FlatAppearance.BorderSize=0;clear.FlatAppearance.MouseOverBackColor=bg;clear.FlatAppearance.MouseDownBackColor=bg;
   Controls.Add(clearBtn);
   bool clearHover=false,clearDown=false;
   clear.MouseEnter+=(s,e)=>{clearHover=true;clear.Invalidate();};
   clear.MouseLeave+=(s,e)=>{clearHover=false;clearDown=false;clear.Invalidate();};
   clear.MouseDown+=(s,e)=>{clearDown=true;clear.Invalidate();};
   clear.MouseUp+=(s,e)=>{clearDown=false;clear.Invalidate();};
   clear.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
    float k=Math.Max(0.6f,clear.Height/60f);bool en=clear.Enabled;
    var r=new Rectangle(1,1,clear.Width-3,clear.Height-3);int rad=(int)(16*k);
    using(var sh=RoundedPanel.Round(new Rectangle(3,(int)(5*k),clear.Width-6,clear.Height-6),rad))
     using(var sb=new SolidBrush(Color.FromArgb(70,0,0,0)))g.FillPath(sb,sh);
    using(var path=RoundedPanel.Round(r,rad)){
     // cristal fantasma: oscuro, cálido al pasar el mouse
     using(var b=new LinearGradientBrush(r,
       !en?Color.FromArgb(19,18,21):clearHover?Color.FromArgb(46,40,28):Color.FromArgb(28,26,30),
       !en?Color.FromArgb(14,13,16):clearDown?Color.FromArgb(24,21,16):Color.FromArgb(17,16,19),
       LinearGradientMode.Vertical))g.FillPath(b,path);
     var oldClip=g.Clip;g.SetClip(path);
     var gloss=new Rectangle(r.X+2,r.Y+2,r.Width-4,(int)(26*k));
     using(var gb=new LinearGradientBrush(gloss,Color.FromArgb(en?22:8,255,246,222),
       Color.FromArgb(0,255,246,222),LinearGradientMode.Vertical))g.FillRectangle(gb,gloss);
     g.Clip=oldClip;
     using(var p=new Pen(!en?Color.FromArgb(48,42,30):clearHover?goldLight:Color.FromArgb(96,78,42),1.2f))g.DrawPath(p,path);
     var r2=new Rectangle((int)(6*k),(int)(6*k),clear.Width-(int)(12*k),clear.Height-(int)(12*k));
     using(var p2=RoundedPanel.Round(r2,Math.Max(4,rad-(int)(5*k))))
      using(var pen=new Pen(Color.FromArgb(en?40:18,216,184,102),1f))g.DrawPath(pen,p2);}
    // × en anillo fino + texto
    float ex=34*k,ey=clear.Height/2f,er=13*k;
    Color xc=!en?Color.FromArgb(96,90,78):clearHover?goldLight:gold;
    using(var pen=new Pen(Color.FromArgb(en?150:70,201,162,75),1.2f*k))g.DrawEllipse(pen,ex-er,ey-er,er*2,er*2);
    using(var pen=new Pen(xc,2f*k)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;
     g.DrawLine(pen,ex-4.5f*k,ey-4.5f*k,ex+4.5f*k,ey+4.5f*k);
     g.DrawLine(pen,ex+4.5f*k,ey-4.5f*k,ex-4.5f*k,ey+4.5f*k);}
    using(var tf=new Font("Segoe UI",12f*k,FontStyle.Bold))
     TextRenderer.DrawText(g,clear.Text,tf,new Rectangle((int)(54*k),0,clear.Width-(int)(60*k),clear.Height),
      !en?Color.FromArgb(96,90,78):clearHover?Color.FromArgb(246,230,190):mut,
      TextFormatFlags.Left|TextFormatFlags.VerticalCenter);};
   clear.Click+=(s,e)=>ClearMod();

   // Mods instalados
   rightPanel=new RoundedPanel{Left=272,Top=24,Width=1024,Height=804,FillColor=card,BorderColor=Color.FromArgb(58,48,26),Radius=16,BackColor=bg,Visible=false};
   Controls.Add(rightPanel);var right=rightPanel;
   L("B I B L I O T E C A",34,24,320,22,9,gold,FontStyle.Bold,right);
   var instTitle=L("Mods instalados",32,46,420,48,27,txt,FontStyle.Regular,right);
   try{instTitle.Font=new Font("Segoe UI Light",27,FontStyle.Regular);}catch{}
   installedSummary=L("Activá, desactivá o revisá cada mod de tu runner.",34,98,640,26,11,mut,FontStyle.Regular,right);
   var countPill=new RoundedPanel{Left=852,Top=34,Width=140,Height=42,FillColor=Color.FromArgb(30,25,15),BorderColor=goldDark,Radius=21,BackColor=card};
   right.Controls.Add(countPill);
   installedCount=L("0 mods",8,6,124,30,13,gold,FontStyle.Bold,countPill);installedCount.TextAlign=ContentAlignment.MiddleCenter;
   var searchPill=new RoundedPanel{Left=32,Top=134,Width=560,Height=42,FillColor=card2,BorderColor=Color.FromArgb(58,48,26),Radius=21,BackColor=card};
   right.Controls.Add(searchPill);
   L("⌕",18,7,30,28,15,gold,FontStyle.Bold,searchPill);
   searchBox=new TextBox{Left=52,Top=10,Width=486,Height=24,BackColor=Color.FromArgb(23,22,26),ForeColor=txt,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",11.5f)};
   searchPill.Controls.Add(searchBox);
   var searchHint=L("Buscar por nombre…",700,142,292,26,10.5f,mut,FontStyle.Regular,right);
   searchHint.TextAlign=ContentAlignment.MiddleRight;
   searchBox.TextChanged+=(s,e)=>RefreshInstalled();
   string[] catNames={"Todos","Vehículos","Ropa","Mapas","Vinilos","Otros"};
   int catX=32;
   foreach(string cn in catNames){
    var chip=new ChipPanel{Caption=cn,Left=catX,Top=190,Width=cn=="Vehículos"?118:cn=="Todos"?88:cn=="Vinilos"?92:82,Height=38};
    chip.Cursor=Cursors.Hand;chip.Active=cn=="Todos";
    string cap=cn;
    chip.Click+=(s2,e2)=>{installedCategory=cap;foreach(var c2 in catChips){c2.Active=c2==chip;c2.Invalidate();}RefreshInstalled();};
    right.Controls.Add(chip);catChips.Add(chip);catX+=chip.Width+8;}
   var catOn=new Button{Text="Activar categoría",Left=640,Top=190,Width=170,Height=38,BackColor=card2,ForeColor=gold,
    Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   catOn.FlatAppearance.BorderColor=goldDark;catOn.FlatAppearance.BorderSize=1;right.Controls.Add(catOn);
   catOn.Click+=(s2,e2)=>SetCategoryEnabled(true);
   var catOff=new Button{Text="Desactivar categoría",Left=818,Top=190,Width=174,Height=38,BackColor=card2,ForeColor=mut,
    Font=new Font("Segoe UI",10,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   catOff.FlatAppearance.BorderColor=Color.FromArgb(58,48,26);catOff.FlatAppearance.BorderSize=1;right.Controls.Add(catOff);
   catOff.Click+=(s2,e2)=>SetCategoryEnabled(false);
   L("Fecha",32,240,54,24,10,gold,FontStyle.Bold,right);
   string[] dateNames={"Todas","Hoy","Esta semana","Este mes"};
   int dateX=88;
   foreach(string dn in dateNames){
    var chip=new ChipPanel{Caption=dn,Left=dateX,Top=236,Width=dn=="Esta semana"?118:dn=="Este mes"?96:78,Height=34};
    chip.Cursor=Cursors.Hand;chip.Active=dn=="Todas";string cap=dn;
    chip.Click+=(s2,e2)=>{installedDateFilter=cap;foreach(var c2 in dateChips){c2.Active=c2==chip;c2.Invalidate();}RefreshInstalled();};
    right.Controls.Add(chip);dateChips.Add(chip);dateX+=chip.Width+8;}
   string[] sortNames={"Recientes","Antiguos"};
   int sortX=640;
   foreach(string sn in sortNames){
    var chip=new ChipPanel{Caption=sn,Left=sortX,Top=236,Width=112,Height=34};
    chip.Cursor=Cursors.Hand;chip.Active=sn=="Recientes";string cap=sn;
    chip.Click+=(s2,e2)=>{installedDateSort=cap;foreach(var c2 in sortChips){c2.Active=c2==chip;c2.Invalidate();}RefreshInstalled();};
    right.Controls.Add(chip);sortChips.Add(chip);sortX+=chip.Width+8;}
   var instLine=new Panel{Left=32,Top=284,Width=960,Height=1,BackColor=Color.FromArgb(58,48,26)};right.Controls.Add(instLine);
   installedFlow=new FlowLayoutPanel{Left=32,Top=300,Width=976,Height=480,BackColor=card,AutoScroll=true,FlowDirection=FlowDirection.LeftToRight,WrapContents=true};
   right.Controls.Add(installedFlow);ThinScrollBar.Attach(installedFlow);

   // Ayuda: guía en tarjetas premium, a juego con Biblioteca y el bloque de arrastre
   helpPanel=new RoundedPanel{Left=272,Top=24,Width=1024,Height=804,FillColor=card,BorderColor=Color.FromArgb(58,48,26),Radius=16,BackColor=bg,Visible=false};
   Controls.Add(helpPanel);
   helpPanel.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    // resplandor cálido suave detrás del encabezado, como el fondo de Inicio
    for(int i=6;i>=1;i--){float rr=300f*i/6f;int a=9*(7-i)/6;
     using(var b=new SolidBrush(Color.FromArgb(a,216,184,102)))
      g.FillEllipse(b,512-rr,-190-rr*0.55f,rr*2,rr*1.1f);}};
   L("G U \u00cd A",34,24,320,22,9,gold,FontStyle.Bold,helpPanel);
   var helpTitle=L("Ayuda",32,46,420,48,27,txt,FontStyle.Regular,helpPanel);
   try{helpTitle.Font=new Font("Segoe UI Light",27,FontStyle.Regular);}catch{}
   L("Cómo se usa, en cuatro pasos — sin vueltas y sin humo.",34,98,640,26,11,mut,FontStyle.Regular,helpPanel);
   var stepsPill=new RoundedPanel{Left=836,Top=34,Width=140,Height=42,FillColor=Color.FromArgb(30,25,15),BorderColor=goldDark,Radius=14,BackColor=card};
   helpPanel.Controls.Add(stepsPill);
   var stepsCount=L("4 pasos",8,6,124,30,13,gold,FontStyle.Bold,stepsPill);stepsCount.TextAlign=ContentAlignment.MiddleCenter;
   string[] stepNum={"01","02","03","04"};
   string[] stepEye={"I N I C I O","V I S T A   P R E V I A","I N S T A L A C I \u00d3 N","B I B L I O T E C A"};
   string[] stepTitle={"Arrastrá tu mod","Mirá la vista previa","Elegí cómo entra","Controlá tu biblioteca"};
   string[] stepBody={
    "En Inicio elegí qué querés meter — Vehículo, Ropa, Mapa, Vinilo o Paquete — o soltá el archivo directo: el tipo, el juego y la categoría se detectan solos y salta a su interfaz. San Andreas, IV, V, VI, Assetto Corsa, BeamNG o modelos 3D.",
    "Vehículos: preview 3D desde el archivo, con texturas; arrastrá para rotar, rueda para zoom casi infinito, ruedita para mover la cámara, doble clic resetea y Exterior/Interior muestra el habitáculo si existe. Ropa: catálogo completo de Jason y Lucía con foto real de cada prenda, plantilla propia de cada una y preview del modelo real con tu diseño aplicado. Vinilo: el sticker grande, sin auto. Mapa: foto del mod o su modelo principal, aclarado como tal.",
    "Vehículo addon: auto nuevo, sin tráfico, spawn con trainer por nombre/hash (queda registrado en Menyoo). Reemplazo: sin trainer, aparece en el tráfico. Ropa: diseño propio o ped addon; exportás plantilla, la editás con IA o a mano, la importás y se instala sola. Mapa: lugar addon en el punto que confirmás. Vinilo PNG suelto: elegís slot real (luneta, parabrisas, laterales o sunstrip), posición y tamaño, y el paquete se genera e instala solo. Paquete GTA VI: se instala con su manifiesto.",
    "En Mods instalados filtrás por Vehículos, Ropa, Mapas, Vinilos u Otros, por fecha de instalación (hoy, esta semana, este mes; recientes o antiguos), buscás por nombre y activás/desactivás cada mod loose o toda la categoría. Los que están dentro de los archivos del juego se muestran sin interruptor: desde acá no se pueden desactivar. Los temporales propios se borran solos al terminar o fallar."};
   for(int i=0;i<4;i++){
    int cx2=32+(i%2)*488,cy2=140+(i/2)*212;
    var stepCard=new RoundedPanel{Left=cx2,Top=cy2,Width=472,Height=196,FillColor=card2,
     BorderColor=Color.FromArgb(58,48,26),Radius=16,BackColor=card};
    helpPanel.Controls.Add(stepCard);
    string num=stepNum[i];
    stepCard.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
     // n\u00famero de paso en doble anillo dorado, como el emblema de arrastre
     float ex=44,ey=44,er=24;
     using(var pen=new Pen(Color.FromArgb(170,216,184,102),1.4f))g.DrawEllipse(pen,ex-er,ey-er,er*2,er*2);
     float er2=er-6;
     using(var pen=new Pen(Color.FromArgb(70,216,184,102),1f))g.DrawEllipse(pen,ex-er2,ey-er2,er2*2,er2*2);
     using(var nf=new Font("Segoe UI",13,FontStyle.Bold))
      TextRenderer.DrawText(g,num,nf,new Rectangle((int)(ex-er),(int)(ey-er),(int)(er*2),(int)(er*2)),
       goldLight,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
};
    var eye=L(stepEye[i],84,24,360,20,8.5f,gold,FontStyle.Bold,stepCard);
    eye.TextAlign=ContentAlignment.MiddleLeft;
    var st=L(stepTitle[i],82,44,368,32,16,txt,FontStyle.Regular,stepCard);
    try{st.Font=new Font("Segoe UI Light",16,FontStyle.Regular);}catch{}
    var sb2=L(stepBody[i],28,98,416,88,11.5f,mut,FontStyle.Regular,stepCard);
    sb2.TextAlign=ContentAlignment.TopLeft;}
   // Paneles inferiores: runner y l\u00edmites honestos
   string[] noteEye={"R U N N E R   E N   U S O","S I N   H U M O"};
   string[] noteTitle={"Para cualquier runner","Lo que hace \u2014 y lo que no"};
   string[] noteBody={
    "Clancy, VIctory, Vodka, LMB o el que uses: la app detecta su nombre y lo muestra en pantalla. La primera vez elegís idioma con la banderita y el programa te guía: si no detecta el runner lo elegís a mano, chequea el loader loose y, con tu permiso, lo instala antes de usar (sin paso manual). La banderita de la sidebar cambia el idioma cuando quieras; ahí también ves runner, trainer y loader.",
    "Convierte e instala solo, sin Vice City Studio manual. Honesto: el diseño de ropa usa la prenda elegida del catálogo; instalación probada hoy en remeras y shorts de Jason, el resto diseña con plantilla real; el vinilo solo va en slots de vidrio (luneta, parabrisas, laterales, sunstrip), no en carrocería ni capó; un mapa GTA V necesita confirmar el punto; Assetto .kn5 encriptado por CSP no se lee; algunos GTA V muy pesados superan el límite de geometría. Si algo falla, el informe dice qué pasó."};
   string[] noteGlyph={"\u25ce","\u25c7"};
   for(int i=0;i<2;i++){
    int cx2=32+i*488;
    var noteCard=new RoundedPanel{Left=cx2,Top=564,Width=472,Height=196,FillColor=Color.FromArgb(19,17,15),
     BorderColor=goldDark,Radius=16,BackColor=card};
    helpPanel.Controls.Add(noteCard);
    string glyph=noteGlyph[i];
    noteCard.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
     float ex=44,ey=44,er=24;
     using(var pen=new Pen(Color.FromArgb(170,216,184,102),1.4f))g.DrawEllipse(pen,ex-er,ey-er,er*2,er*2);
     float er2=er-6;
     using(var pen=new Pen(Color.FromArgb(70,216,184,102),1f))g.DrawEllipse(pen,ex-er2,ey-er2,er2*2,er2*2);
     using(var gf=new Font("Segoe UI",15,FontStyle.Regular))
      TextRenderer.DrawText(g,glyph,gf,new Rectangle((int)(ex-er),(int)(ey-er-1),(int)(er*2),(int)(er*2)),
       goldLight,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
};
    L(noteEye[i],84,24,360,20,8.5f,gold,FontStyle.Bold,noteCard);
    var nt=L(noteTitle[i],82,44,368,32,16,txt,FontStyle.Regular,noteCard);
    try{nt.Font=new Font("Segoe UI Light",16,FontStyle.Regular);}catch{}
    var nb=L(noteBody[i],28,98,416,88,11.5f,mut,FontStyle.Regular,noteCard);
    nb.TextAlign=ContentAlignment.TopLeft;}

   // Acerca de
   aboutPanel=new RoundedPanel{Left=272,Top=24,Width=1024,Height=804,FillColor=card,BorderColor=Color.FromArgb(58,48,26),Radius=16,BackColor=bg,Visible=false};
   Controls.Add(aboutPanel);
   var aboutLogo=new AlphaImage{Left=362,Top=54,Width=300,Height=200,Glow=true,Trim=0.075f};
   aboutLogo.Img=Embedded("logo-anim.gif")??Embedded("logo.png")??Embedded("logo.gif");aboutPanel.Controls.Add(aboutLogo);
   var aboutTitle=L("Focus VI Mod Loader",212,278,600,46,26,txt,FontStyle.Regular,aboutPanel);
   aboutTitle.TextAlign=ContentAlignment.MiddleCenter;
   try{aboutTitle.Font=new Font("Segoe UI Light",26,FontStyle.Regular);}catch{}
   var aboutVer=L("Versión "+Core.AppVersion+"  ·  para cualquier runner de GTA VI",212,332,600,28,12,mut,FontStyle.Regular,aboutPanel);aboutVer.AccessibleDescription="__notranslate__";
   aboutVer.TextAlign=ContentAlignment.MiddleCenter;
   var aboutText=L("Vehículos, ropa, mapas y vinilos de GTA, Assetto Corsa, BeamNG y modelos 3D, con vista previa real desde el archivo. Addon o reemplazo: vos elegís.\r\nUn solo .exe autónomo: no hay que instalar nada más.",
    212,386,600,64,12.5f,txt,FontStyle.Regular,aboutPanel);
   aboutText.TextAlign=ContentAlignment.TopCenter;
   var aboutSig=new AlphaImage{Left=332,Top=486,Width=360,Height=62};
   aboutSig.Img=Embedded("signature.png");aboutSig.AccessibleName="Developed by FocusFV";aboutPanel.Controls.Add(aboutSig);
   var aboutCredits=L("Lector GTA V: CodeWalker.Core (dexyfex)  ·  SharpCompress y SharpDX (MIT)",212,566,600,26,10,mut,FontStyle.Regular,aboutPanel);
   aboutCredits.TextAlign=ContentAlignment.MiddleCenter;
   updateBtn=new Button{Text="Buscar actualizaciones",Left=362,Top=606,Width=300,Height=44,BackColor=card2,ForeColor=goldLight,
    Font=new Font("Segoe UI",11,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   updateBtn.FlatAppearance.BorderColor=goldDark;updateBtn.FlatAppearance.BorderSize=1;aboutPanel.Controls.Add(updateBtn);
   updateBtn.Click+=(s2,e2)=>UpdateButtonClick();
   updateStatus=L("Actualizaciones desde GitHub, sin cuenta ni token. Nada se instala sin tu clic.",212,660,600,28,10.5f,mut,FontStyle.Regular,aboutPanel);
   updateStatus.TextAlign=ContentAlignment.MiddleCenter;

   // Footer del área principal: estado. La firma vive abajo de la sidebar.
   var footLine=new Panel{Left=272,Top=840,Width=1024,Height=1,BackColor=Color.FromArgb(58,48,26)};Controls.Add(footLine);
   status=L("Listo para convertir",272,850,1024,32,11,mut,FontStyle.Regular,this);status.AutoEllipsis=true;
   // Panel de progreso: tapa el boton de accion mientras convierte/instala.
   progressPanel=new Panel{Left=272,Top=762,Width=1024,Height=72,BackColor=Color.FromArgb(20,18,14),Visible=false};
   progressPanel.Paint+=(s2,e2)=>{using(var pen=new Pen(goldDark,1.2f))e2.Graphics.DrawRectangle(pen,0,0,progressPanel.Width-1,progressPanel.Height-1);};
   Controls.Add(progressPanel);
   progressStage=L("Trabajando…",18,8,760,28,12.5f,goldLight,FontStyle.Bold,progressPanel);
   progressStage.AutoEllipsis=true;progressStage.AccessibleDescription="__notranslate__";
   progressTime=L("0:00",786,8,220,28,11.5f,txt,FontStyle.Bold,progressPanel);
   progressTime.TextAlign=ContentAlignment.MiddleRight;progressTime.AccessibleDescription="__notranslate__";
   progressBar=new GoldProgressBar{Left=18,Top=42,Width=988,Height=16,Pct=-1};
   progressPanel.Controls.Add(progressBar);
   progressTimer=new System.Windows.Forms.Timer{Interval=250};
   progressTimer.Tick+=(s2,e2)=>{if(progressTime!=null){long sec=progressSw.ElapsedMilliseconds/1000;
    progressTime.Text=(sec/60)+":"+((sec%60).ToString("00"))+" · "+Core.RunnerName;}
    if(converting&&progressSw.ElapsedMilliseconds-progressPhraseAt>=3200){
     progressPhraseAt=progressSw.ElapsedMilliseconds;progressPhraseIdx++;RefreshFriendlyProgress();}
    if(progressBar!=null&&progressBar.Pct<0)progressBar.Invalidate();};
   var sigLine=new Panel{Left=24,Top=806,Width=200,Height=1,BackColor=Color.FromArgb(58,48,26)};sidebar.Controls.Add(sigLine);
   var sig=new AlphaImage{Left=14,Top=820,Width=220,Height=52};
   sig.Img=Embedded("signature.png");sig.AccessibleName="Developed by FocusFV";sidebar.Controls.Add(sig);

   DragEnter+=OnDragEnter;DragDrop+=OnDragDrop;
   AttachDrop(drag);AttachDrop(prev);
   big.Click+=(s,e)=>ConvertClick();
   try{Core.CleanupOwnTemporaries("");}catch{}
   RefreshInstalled();UpdateSelectionState();ShowView("home");SetHomeLayout(true);SelectType(selectedType,false);
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    try{int fixedM=Core.RepairMenyooRegistrations(x=>{});
     if(fixedM>0&&IsHandleCreated)BeginInvoke(new Action(()=>{
      status.Text="Addons registrados en Menyoo: "+fixedM+". Ya aparecen en la búsqueda del trainer (Ctrl+F7 o reiniciá el runner).";}));}
    catch{}});
   CaptureDesign(this);
   designCaptured=true;
   Resize+=(s,e)=>ApplyScale();
   ApplyScale();
   I18n.Apply(this);
   i18nTimer=new System.Windows.Forms.Timer{Interval=350};
   i18nTimer.Tick+=(s2,e2)=>{if(I18n.Lang!="es")I18n.Apply(this);};
   i18nTimer.Start();
   FormClosing+=(s2,e2)=>{
    if(converting){
     var ans=MessageBox.Show("Hay una conversion/instalacion en curso.\r\n\r\nSi cerras ahora, la fusion queda registrada y se reanuda sola al reabrir la app, pero lo seguro es esperar a que termine.\r\n\r\n¿Cerrar igual?",
      "Focus VI Mod Loader",MessageBoxButtons.YesNo,MessageBoxIcon.Warning);
     if(ans!=DialogResult.Yes)e2.Cancel=true;}};
   Shown+=(s2,e2)=>{CheckPendingResume();CheckUpdatesSilent();};
   if(!Core.SuppressWizard&&!I18n.SuppressPicker&&!I18n.Chosen)
    ShowLanguagePicker(true);
   else if(!Core.SuppressWizard&&(!File.Exists(Core.FirstRunDonePath)||!Core.RunnerReady||!Core.LooseReady))
    ShowWizard(false);}
  // Asistente de primera vez: bloqueante y elegante. Runner manual si no detecta,
  // chequeo de loader loose e instalación con permiso antes de usar. Sin tocar levels.rpf.

  void CheckUpdatesSilent(){
   if(Core.SuppressWizard||updateBusy)return;
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    try{
     var info=Core.CheckForUpdate();
     if(info!=null&&IsHandleCreated)BeginInvoke(new Action(()=>{
      pendingUpdate=info;
      if(updateBtn!=null)updateBtn.Text="Instalar actualización "+info.Version;
      if(updateStatus!=null)updateStatus.Text="Hay una versión nueva: "+info.Version+". Tocá el botón para descargarla e instalarla.";
      status.Text="Hay una actualización de Focus VI Mod Loader: "+info.Version+" (en Acerca de).";}));
    }catch{}});}
  void UpdateButtonClick(){
   if(updateBusy)return;
   if(pendingUpdate!=null){
    updateBusy=true;updateBtn.Enabled=false;
    updateStatus.Text="Descargando la actualización "+pendingUpdate.Version+"… no cierres la ventana.";
    var info=pendingUpdate;
    System.Threading.ThreadPool.QueueUserWorkItem(_=>{
     string msg;bool ok=false;
     try{msg=Core.DownloadAndApplyUpdate(info,x=>{});ok=true;}
     catch(Exception ex){msg="No se pudo actualizar: "+ex.Message;}
     if(IsHandleCreated)BeginInvoke(new Action(()=>{
      updateBusy=false;
      if(ok){status.Text=msg;updateStatus.Text=msg;Application.Exit();}
      else{updateBtn.Enabled=true;updateStatus.Text=msg;status.Text=msg;}}));});
    return;}
   updateBusy=true;updateBtn.Enabled=false;
   updateStatus.Text="Buscando actualizaciones en GitHub…";
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    Core.UpdateInfo info=null;string err=null;
    try{info=Core.CheckForUpdate();}catch(Exception ex){err=ex.Message;}
    if(IsHandleCreated)BeginInvoke(new Action(()=>{
     updateBusy=false;updateBtn.Enabled=true;
     if(err!=null){updateStatus.Text=err;status.Text=err;}
     else if(info==null){updateStatus.Text="Ya tenés la última versión ("+Core.AppVersion+").";status.Text=updateStatus.Text;}
     else{pendingUpdate=info;updateBtn.Text="Instalar actualización "+info.Version;
      updateStatus.Text="Hay una versión nueva: "+info.Version+". Tocá el botón otra vez para descargarla e instalarla.";
      status.Text="Hay una actualización de Focus VI Mod Loader: "+info.Version+".";}}));});}
  void SetMainControlsVisible(bool visible){
   foreach(var c in new Control[]{sidebar,dragPanel,typePanel,prevPanel,big,clearBtn,rightPanel,helpPanel,aboutPanel,status})
    if(c!=null)c.Visible=visible;
   if(visible){ShowView(currentView);SetHomeLayout(homeEmpty);}}
  public void ShowLanguagePicker(bool firstRun){
   langFirstRun=firstRun;
   SetMainControlsVisible(false);
   if(langOverlay!=null){langOverlay.Visible=true;langOverlay.BringToFront();RefreshLanguagePicker();return;}
   langOverlay=new Panel{Left=0,Top=0,Width=1320,Height=900,BackColor=Color.FromArgb(8,8,10)};
   langOverlay.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var b=new LinearGradientBrush(new Rectangle(0,0,langOverlay.Width,langOverlay.Height),
      Color.FromArgb(18,16,14),Color.FromArgb(8,8,10),LinearGradientMode.Vertical))
     g.FillRectangle(b,langOverlay.ClientRectangle);
    for(int i=6;i>=1;i--){float rr=420f*i/6f;int a=12*(7-i)/6;
     using(var b=new SolidBrush(Color.FromArgb(a,216,184,102)))
      g.FillEllipse(b,langOverlay.Width/2-rr,120-rr*0.55f,rr*2,rr*1.1f);}};
   Controls.Add(langOverlay);langOverlay.BringToFront();
   var cardL=new RoundedPanel{Left=210,Top=120,Width=900,Height=620,FillColor=card,BorderColor=goldDark,Radius=20,BackColor=Color.FromArgb(10,10,12)};
   langOverlay.Controls.Add(cardL);
   var lLogo=new AlphaImage{Left=360,Top=24,Width=180,Height=110,Glow=true,Trim=0.075f};
   lLogo.Img=Embedded("logo-anim.gif")??Embedded("logo.png")??Embedded("logo.gif");cardL.Controls.Add(lLogo);
   L("P R I M E R A   V E Z",40,142,820,20,9,gold,FontStyle.Bold,cardL).TextAlign=ContentAlignment.MiddleCenter;
   var lTitle=L("Elegí tu idioma",40,164,820,46,27,txt,FontStyle.Regular,cardL);
   lTitle.TextAlign=ContentAlignment.MiddleCenter;
   try{lTitle.Font=new Font("Segoe UI Light",27,FontStyle.Regular);}catch{}
   var lSub=L("Podés cambiarlo cuando quieras desde la banderita de la barra lateral.",90,216,720,28,11.5f,mut,FontStyle.Regular,cardL);
   lSub.TextAlign=ContentAlignment.MiddleCenter;
   string[][] langs={new[]{"es","Español"},new[]{"en","English"},new[]{"pt","Português"},new[]{"fr","Français"},new[]{"zh","中文"}};
   int lx=55;
   foreach(var lg in langs){
    string code=lg[0];
    var flag=new FlagButton{Left=lx,Top=286,Width=140,Height=92,LangCode=code,Selected=code==I18n.Lang};
    flag.AccessibleName=lg[1];cardL.Controls.Add(flag);
    var nameL=L(lg[1],lx-8,388,156,30,13,txt,FontStyle.Bold,cardL);
    nameL.TextAlign=ContentAlignment.MiddleCenter;nameL.AccessibleDescription="__notranslate__";
    flag.Click+=(s2,e2)=>ChooseLanguage(code);
    nameL.Cursor=Cursors.Hand;nameL.Click+=(s2,e2)=>ChooseLanguage(code);
    lx+=158;}
   var closeBtn=WizardButton("Cerrar",340,500,220,false,cardL);
   closeBtn.Click+=(s2,e2)=>{if(!langFirstRun){langOverlay.Visible=false;SetMainControlsVisible(true);}};
   closeBtn.Visible=!firstRun;
   langOverlay.Tag=closeBtn;
   if(designCaptured){design.Add(new DesignBox{C=langOverlay,R=langOverlay.Bounds,FontSize=langOverlay.Font.Size,Style=langOverlay.Font.Style,Family=langOverlay.Font.FontFamily.Name});
    CaptureDesign(langOverlay);ApplyScale();}
   I18n.Apply(langOverlay);
   RefreshLanguagePicker();}
  void RefreshLanguagePicker(){
   if(langOverlay==null)return;
   var closeBtn=langOverlay.Tag as Button;
   if(closeBtn!=null)closeBtn.Visible=!langFirstRun;
   foreach(Control c in langOverlay.Controls)RefreshFlags(c);
   if(langOverlay.Visible)langOverlay.BringToFront();}
  void RefreshFlags(Control root){
   var f=root as FlagButton;
   if(f!=null){f.Selected=f.LangCode==I18n.Lang;f.Invalidate();}
   foreach(Control c in root.Controls)RefreshFlags(c);}
  void ChooseLanguage(string code){
   I18n.Set(code,true);
   if(sideFlag!=null){sideFlag.LangCode=code;sideFlag.Selected=true;sideFlag.Invalidate();}
   bool wasFirst=langFirstRun;langFirstRun=false;
   if(langOverlay!=null)langOverlay.Visible=false;
   SetMainControlsVisible(true);
   I18n.Apply(this);
   UpdateRouteLabel();RefreshInstalled();
   if(cur!=null){SetMode(replaceMode);if(donorTextVal.Length>0&&cur.Category=="Vehículos")SetDonor(donorTextVal);}
   if(wizardOverlay!=null&&wizardOverlay.Visible)RefreshWizard();
   status.Text=I18n.T("Listo para convertir");
   if(wasFirst&&!Core.SuppressWizard&&(!File.Exists(Core.FirstRunDonePath)||!Core.RunnerReady||!Core.LooseReady))
    ShowWizard(false);}
  public void ShowWizard(bool forced){
   wizardForced=forced;
   if(wizardOverlay!=null){wizardOverlay.Visible=true;wizardOverlay.BringToFront();RefreshWizard();return;}
   wizardOverlay=new Panel{Left=0,Top=0,Width=1320,Height=900,BackColor=Color.FromArgb(8,8,10)};
   wizardOverlay.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var b=new LinearGradientBrush(new Rectangle(0,0,wizardOverlay.Width,wizardOverlay.Height),
      Color.FromArgb(18,16,14),Color.FromArgb(8,8,10),LinearGradientMode.Vertical))
     g.FillRectangle(b,wizardOverlay.ClientRectangle);
    for(int i=6;i>=1;i--){float rr=420f*i/6f;int a=12*(7-i)/6;
     using(var b=new SolidBrush(Color.FromArgb(a,216,184,102)))
      g.FillEllipse(b,wizardOverlay.Width/2-rr,120-rr*0.55f,rr*2,rr*1.1f);}};
   Controls.Add(wizardOverlay);wizardOverlay.BringToFront();
   var cardW=new RoundedPanel{Left=310,Top=110,Width=700,Height=660,FillColor=card,BorderColor=goldDark,Radius=20,BackColor=Color.FromArgb(10,10,12)};
   wizardOverlay.Controls.Add(cardW);
   var wLogo=new AlphaImage{Left=260,Top=22,Width=180,Height=110,Glow=true,Trim=0.075f};
   wLogo.Img=Embedded("logo-anim.gif")??Embedded("logo.png")??Embedded("logo.gif");cardW.Controls.Add(wLogo);
   L("P R I M E R A   V E Z",40,140,620,20,9,gold,FontStyle.Bold,cardW).TextAlign=ContentAlignment.MiddleCenter;
   var wTitle=L("Dejemos todo listo",40,162,620,44,26,txt,FontStyle.Regular,cardW);
   wTitle.TextAlign=ContentAlignment.MiddleCenter;
   try{wTitle.Font=new Font("Segoe UI Light",26,FontStyle.Regular);}catch{}
   var wSub=L("Tres chequeos y a jugar. Nada se instala sin tu permiso y tus archivos originales quedan cuidados.",
    70,212,560,26,11,mut,FontStyle.Regular,cardW);
   wSub.TextAlign=ContentAlignment.MiddleCenter;
   wizardStatus=L("",60,252,580,190,12,txt,FontStyle.Regular,cardW);
   wizardStatus.TextAlign=ContentAlignment.TopLeft;
   var wNote=L("Addon: se spawnea con trainer (Menyoo/Kerosene) por nombre/hash, no va al tráfico.\r\nReemplazo: no necesita trainer, aparece en el tráfico.",
    60,452,580,48,10.5f,mut,FontStyle.Regular,cardW);
   wNote.TextAlign=ContentAlignment.TopCenter;
   var btnRunner=wizardRunnerBtn=WizardButton("Elegir runner…",Core.LooseReady?215:60,520,270,false,cardW);
   btnRunner.Click+=(s2,e2)=>{ChangeRoute();RefreshWizard();};
   var btnLoose=wizardLooseBtn=WizardButton("Instalar loader loose",370,520,270,false,cardW);btnLoose.Visible=!Core.LooseReady;
   btnLoose.Click+=(s2,e2)=>{
    if(!Core.RunnerReady){wizardStatus.Text="Primero elegí la carpeta del runner.";return;}
    string r=Core.InstallLooseLoader();
    UpdateRouteLabel();RefreshInstalled();RefreshWizard();
    status.Text=r;};
   var btnStart=wizardStartBtn=WizardButton("Empezar",190,584,320,true,cardW);
   btnStart.Click+=(s2,e2)=>{
    if(!Core.RunnerReady||!Core.LooseReady){RefreshWizard();return;}
    try{Directory.CreateDirectory(Core.AppRoot);File.WriteAllText(Core.FirstRunDonePath,DateTime.Now.ToString("s"));}catch{}
    wizardOverlay.Visible=false;
    sidebar.Visible=true;status.Visible=true;ShowView(currentView);SetHomeLayout(homeEmpty);
    status.Text="Listo: runner "+Core.RunnerName+(Core.TrainerName.Length>0?" · trainer "+Core.TrainerName:" · sin trainer")+" · loader loose listo. Arrastrá tu primer mod.";};
   foreach(var c in new Control[]{sidebar,dragPanel,prevPanel,big,clearBtn,rightPanel,helpPanel,aboutPanel,status})
    if(c!=null)c.Visible=false;
   if(designCaptured){design.Add(new DesignBox{C=wizardOverlay,R=wizardOverlay.Bounds,FontSize=wizardOverlay.Font.Size,Style=wizardOverlay.Font.Style,Family=wizardOverlay.Font.FontFamily.Name});
    CaptureDesign(wizardOverlay);ApplyScale();}
   RefreshWizard();}
  Button WizardButton(string text,int x,int y,int w,bool primary,Control parent){
   var b=new Button{Text=text,Left=x,Top=y,Width=w,Height=48,BackColor=card,ForeColor=primary?Color.Black:goldLight,
    Font=new Font("Segoe UI",12,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   b.FlatAppearance.BorderSize=0;
   bool hover=false;
   b.MouseEnter+=(s2,e2)=>{hover=true;b.Invalidate();};
   b.MouseLeave+=(s2,e2)=>{hover=false;b.Invalidate();};
   b.Paint+=(s2,e2)=>{var g=e2.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    var r=new Rectangle(1,1,b.Width-3,b.Height-3);
    using(var path=RoundedPanel.Round(r,14)){
     using(var br=new LinearGradientBrush(r,
       primary?(hover?goldLight:Color.FromArgb(216,184,102)):(hover?Color.FromArgb(46,40,28):Color.FromArgb(28,26,30)),
       primary?Color.FromArgb(158,120,44):Color.FromArgb(17,16,19),LinearGradientMode.Vertical))g.FillPath(br,path);
     using(var pen=new Pen(primary?goldLight:goldDark,1.2f))g.DrawPath(pen,path);}
    TextRenderer.DrawText(g,b.Text,b.Font,r,primary?Color.FromArgb(26,19,7):goldLight,
     TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
   parent.Controls.Add(b);return b;}
  void RefreshWizard(){
   if(wizardStatus==null)return;
   bool looseOk=Core.LooseReady;
   if(wizardLooseBtn!=null)wizardLooseBtn.Visible=!looseOk;
   if(wizardRunnerBtn!=null)wizardRunnerBtn.Left=looseOk?215:60;
   if(wizardStartBtn!=null)wizardStartBtn.Left=190;
   foreach(var d in design){
    if(d.C==wizardRunnerBtn)d.R=new Rectangle(looseOk?215:60,520,270,48);
    if(d.C==wizardLooseBtn)d.R=new Rectangle(370,520,270,48);
    if(d.C==wizardStartBtn)d.R=new Rectangle(190,584,320,48);}
   ApplyScale();
   string tr=Core.TrainerName;
   wizardStatus.Text=
    (Core.RunnerReady?"✓  Runner detectado: "+Core.RunnerName+"\r\n     "+Core.RunnerRoot
      :"✗  Runner: no lo detecté. Tocá «Elegir runner…» y seleccioná su carpeta\r\n     (Clancy, Victory, Vodka o el que uses; la que contiene mods).")
    +"\r\n\r\n"
    +(Core.LooseReady?"✓  Loader loose listo (vicerpf_mods.dll + carpeta loose)."
      :Core.RunnerReady?"✗  Loader loose: falta "+(!Core.LooseDllPresent&&!Core.LooseDirPresent?"vicerpf_mods.dll y la carpeta loose":!Core.LooseDllPresent?"vicerpf_mods.dll":"la carpeta loose")
       +".\r\n     Tocá «Instalar loader loose»: se copia a mods y se crea mods\\loose.\r\n     Sin esto no se pueden instalar mods loose. tus archivos originales quedan cuidados."
      :"•  Loader loose: se chequea después de elegir el runner.")
    +"\r\n\r\n"
    +(tr.Length>0?"✓  Trainer detectado: "+tr+" (para spawnear addons por nombre/hash)."
      :"•  Trainer: no detecté Menyoo ni Kerosene. El reemplazo anda igual;\r\n     el addon lo necesita para spawnear.");
   UpdateRouteLabel();I18n.Apply(wizardOverlay);
   if(wizardOverlay!=null&&wizardOverlay.Visible)wizardOverlay.BringToFront();}
  Button MakeNav(string text,int y,string view){
   var b=new Button{Text="",AccessibleName=text,Left=16,Top=y,Width=216,Height=52,BackColor=Color.FromArgb(13,13,17),
    ForeColor=mut,Font=new Font("Segoe UI",12.5f,FontStyle.Regular),FlatStyle=FlatStyle.Flat,
    Cursor=Cursors.Hand,TextAlign=ContentAlignment.MiddleLeft,Tag=view};
   b.FlatAppearance.BorderSize=0;
   bool hover=false;
   b.MouseEnter+=(s,e)=>{hover=true;b.Invalidate();};
   b.MouseLeave+=(s,e)=>{hover=false;b.Invalidate();};
   b.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    bool active=currentView==view;
    var r=new Rectangle(1,1,b.Width-3,b.Height-3);
    if(active||hover){
     using(var path=RoundedPanel.Round(r,12))
      using(var br=new LinearGradientBrush(r,active?Color.FromArgb(44,37,22):Color.FromArgb(26,25,29),
        active?Color.FromArgb(30,25,16):Color.FromArgb(19,18,22),LinearGradientMode.Vertical))
       g.FillPath(br,path);}
    if(active)using(var br=new SolidBrush(gold))g.FillRectangle(br,1,14,3,b.Height-28);
    TextRenderer.DrawText(g,"   "+I18n.T(text),b.Font,new Rectangle(14,0,b.Width-20,b.Height),
     active?goldLight:(hover?txt:mut),TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
    if(view=="installed")using(var cf=new Font("Segoe UI",11,FontStyle.Bold))
     TextRenderer.DrawText(g,installedTotal.ToString(),cf,new Rectangle(b.Width-52,0,38,b.Height),gold,
      TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
   b.Click+=(s,e)=>ShowView(view);
   sidebar.Controls.Add(b);return b;}
  void SetHomeLayout(bool empty){
   homeEmpty=empty;
   if(dragPanel!=null)dragPanel.Top=empty?306:24;
   foreach(var d in design)if(d.C==dragPanel)d.R=new Rectangle(272,empty?306:24,1024,228);
   bool home=currentView=="home";
   if(typePanel!=null)typePanel.Visible=home&&empty&&!expanded;
   if(prevPanel!=null)prevPanel.Visible=home&&!empty;
   if(big!=null)big.Visible=home&&!empty&&!expanded;
   if(clearBtn!=null)clearBtn.Visible=home&&!empty&&!expanded;
   if(designCaptured)ApplyScale();}
  public void ShowView(string view){
   currentView=view;
   bool home=view=="home";
   if(typePanel!=null)typePanel.Visible=home&&homeEmpty&&!expanded;
   if(dragPanel!=null)dragPanel.Visible=home&&!expanded;
   if(prevPanel!=null)prevPanel.Visible=home&&!homeEmpty;
   if(big!=null)big.Visible=home&&!homeEmpty&&!expanded;
   if(clearBtn!=null)clearBtn.Visible=home&&!homeEmpty&&!expanded;
   if(rightPanel!=null)rightPanel.Visible=view=="installed";
   if(helpPanel!=null)helpPanel.Visible=view=="help";
   if(aboutPanel!=null)aboutPanel.Visible=view=="about";
   foreach(var b in new[]{navHome,navInstalled,navHelp,navAbout})if(b!=null)b.Invalidate();
   if(navCount!=null)navCount.BackColor=view=="installed"?Color.FromArgb(37,31,19):Color.FromArgb(13,13,17);
   if(view=="installed")RefreshInstalled();}
  void CaptureDesign(Control parent){
   foreach(Control c in parent.Controls){
    design.Add(new DesignBox{C=c,R=c.Bounds,FontSize=c.Font.Size,Style=c.Font.Style,Family=c.Font.FontFamily.Name});
    CaptureDesign(c);}}
  void ApplyScale(){
   if(!designCaptured||expanded)return;
   float scale=Math.Min(ClientSize.Width/1320f,ClientSize.Height/900f);
   if(scale<=0)return;
   int ox=(int)((ClientSize.Width-1320*scale)/2);
   int oy=(int)((ClientSize.Height-900*scale)/2);
   SuspendLayout();
   foreach(var d in design){
    // solo controles de primer nivel se mueven con offset; los hijos escalan dentro de su padre
    bool top=d.C.Parent==this;
    int x=(int)(d.R.X*scale)+(top?ox:0);
    int y=(int)(d.R.Y*scale)+(top?oy:0);
    int w=Math.Max(1,(int)(d.R.Width*scale));
    int h=Math.Max(1,(int)(d.R.Height*scale));
    d.C.Bounds=new Rectangle(x,y,w,h);
    try{d.C.Font=new Font(d.Family,Math.Max(6f,d.FontSize*scale),d.Style);}catch{try{d.C.Font=new Font("Segoe UI",Math.Max(6f,d.FontSize*scale),d.Style);}catch{}}
   }
   ResumeLayout();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var r=ClientRectangle;
   using(var b=new LinearGradientBrush(r,Color.FromArgb(17,16,20),Color.FromArgb(7,7,10),LinearGradientMode.Vertical))
    g.FillRectangle(b,r);
   // resplandor cálido radial suave detrás del área principal (fondo nativo, minimalista)
   float cx=r.Width*0.62f,cy=r.Height*0.46f;
   float rad=Math.Max(r.Width,r.Height)*0.58f;
   using(var path=new GraphicsPath()){
    path.AddEllipse(cx-rad,cy-rad*0.62f,rad*2,rad*1.24f);
    using(var pgb=new PathGradientBrush(path)){
     pgb.CenterPoint=new PointF(cx,cy);
     pgb.CenterColor=Color.FromArgb(30,216,184,102);
     pgb.SurroundColors=new[]{Color.FromArgb(0,216,184,102)};
     g.FillPath(pgb,path);}}
   // segundo halo frío arriba a la derecha, apenas perceptible
   float rad2=r.Width*0.40f;
   using(var path=new GraphicsPath()){
    path.AddEllipse(r.Width-rad2*0.75f,-rad2*0.85f,rad2*2,rad2*1.5f);
    using(var pgb=new PathGradientBrush(path)){
     pgb.CenterPoint=new PointF(r.Width-rad2*0.1f,-rad2*0.2f);
     pgb.CenterColor=Color.FromArgb(14,120,130,170);
     pgb.SurroundColors=new[]{Color.FromArgb(0,120,130,170)};
     g.FillPath(pgb,path);}}
   // viñeta suave en los bordes
   using(var b=new LinearGradientBrush(new Rectangle(0,r.Height-140,r.Width,140),
     Color.FromArgb(0,0,0,0),Color.FromArgb(90,0,0,0),LinearGradientMode.Vertical))
    g.FillRectangle(b,0,r.Height-140,r.Width,140);
   base.OnPaint(e);}
  void UpdateRouteLabel(){
   routeLabel.Text=Core.RunnerReady?Core.RunnerName:"Sin runner elegido";
   routeLabel.ForeColor=Core.RunnerReady?txt:mut;
   if(trainerLabel!=null){
    string tr=Core.TrainerName;
    trainerLabel.Text=!Core.RunnerReady?"":tr.Length>0?"Trainer: "+tr:"Sin trainer detectado";
    trainerLabel.ForeColor=tr.Length>0?gold:Color.FromArgb(220,170,110);}
   if(looseLabel!=null){
    looseLabel.Text=!Core.RunnerReady?"":Core.LooseReady?"Loader loose: listo":"Loader loose: falta";
    looseLabel.ForeColor=Core.LooseReady?Color.FromArgb(170,220,160):Color.FromArgb(220,170,110);}}
  void ChangeRoute(){
   using(var d=new RunnerPickerForm()){
    if(d.ShowDialog(this)!=DialogResult.OK||d.ChosenModsDir==null)return;
    Core.ModsDir=d.ChosenModsDir;
    try{Directory.CreateDirectory(Path.GetDirectoryName(Core.ConfigPath));File.WriteAllText(Core.ConfigPath,d.ChosenModsDir);}catch{}
    UpdateRouteLabel();
    status.Text="Runner en uso: "+Core.RunnerName+"  ·  "+Core.RunnerRoot;
    RefreshInstalled();}}
  void AttachDrop(Control c){
   c.AllowDrop=true;c.DragEnter+=OnDragEnter;c.DragDrop+=OnDragDrop;
   c.DragLeave+=(s,e)=>{if(dragPanel!=null){dragPanel.Hot=false;dragPanel.Invalidate();}};
   foreach(Control child in c.Controls)AttachDrop(child);}
  void OnDragEnter(object s,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effect=DragDropEffects.Copy;if(dragPanel!=null){dragPanel.Hot=true;dragPanel.Invalidate();}}}
  void OnDragDrop(object s,DragEventArgs e){
   if(dragPanel!=null){dragPanel.Hot=false;dragPanel.Invalidate();}
   var files=(string[])e.Data.GetData(DataFormats.FileDrop);
   if(files!=null&&files.Length>0)LoadMod(files[0]);}
  void ChooseFile(){
   string filter=
    selectedType=="vinilo"?"Vinilos (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|Todos los archivos|*.*":
    selectedType=="ropa"?"Ropa o diseño (*.png;*.jpg;*.jpeg;*.zip;*.rar;*.7z;*.oiv;*.ydd)|*.png;*.jpg;*.jpeg;*.zip;*.rar;*.7z;*.oiv;*.ydd|Todos los archivos|*.*":
    selectedType=="mapa"?"Mapas (*.zip;*.rar;*.7z;*.ymap;*.ytyp;*.ydr)|*.zip;*.rar;*.7z;*.ymap;*.ytyp;*.ydr|Todos los archivos|*.*":
    selectedType=="paquete"?"Paquetes (*.zip;*.rar;*.7z;vicerpf-mod.json)|*.zip;*.rar;*.7z;vicerpf-mod.json|Todos los archivos|*.*":
    "Mods y modelos (*.zip;*.rar;*.7z;*.oiv;*.zft;*.yft;*.dff;*.wft;*.obj;*.fbx;*.glb;*.gltf;*.dae;*.kn5;*.jbeam;*.ydd;*.ymap;*.ytyp;*.png;*.jpg)|*.zip;*.rar;*.7z;*.oiv;*.zft;*.yft;*.dff;*.wft;*.obj;*.fbx;*.glb;*.gltf;*.dae;*.kn5;*.jbeam;*.ydd;*.ymap;*.ytyp;*.png;*.jpg|Todos los archivos|*.*";
   using(var d=new OpenFileDialog{Filter=filter,Title=I18n.T("Elegí el mod")})
    if(d.ShowDialog()==DialogResult.OK)LoadMod(d.FileName);}
  void HighlightChip(string game){
   // Sin mod cargado no se ilumina ninguno; VI solo cuando el mod ya es .zft de GTA VI
   int idx=game.StartsWith("GTA San")?0:game.StartsWith("GTA IV")?1:game.StartsWith("GTA V (")?2:
    (game.StartsWith("GTA VI")||game.StartsWith("Paquete GTA VI"))?3:game.StartsWith("Modelo 3D")?4:game.StartsWith("Assetto")?5:game.StartsWith("BeamNG")?6:-1;
   for(int i=0;i<chips.Count;i++){chips[i].Active=idx<0||i==idx;chips[i].Breathing=i==idx;chips[i].Invalidate();}}
  Button MakeModeButton(string text,int x,int y,int w,bool replace){
   var b=new Button{Text="",AccessibleName=text,Left=x,Top=y,Width=w,Height=38,BackColor=card,
    ForeColor=mut,Font=new Font("Segoe UI",10.5f,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   b.FlatAppearance.BorderSize=0;
   bool hover=false;
   b.MouseEnter+=(s,e)=>{hover=true;b.Invalidate();};
   b.MouseLeave+=(s,e)=>{hover=false;b.Invalidate();};
   b.Paint+=(s,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    bool active=replaceMode==replace&&cur!=null;
    var r=new Rectangle(1,1,b.Width-3,b.Height-3);
    using(var path=RoundedPanel.Round(r,11)){
     using(var br=new LinearGradientBrush(r,active?Color.FromArgb(216,184,102):hover&&cur!=null?Color.FromArgb(34,31,24):Color.FromArgb(20,19,23),
       active?Color.FromArgb(158,120,44):Color.FromArgb(14,14,17),LinearGradientMode.Vertical))g.FillPath(br,path);
     using(var pen=new Pen(active?goldLight:cur!=null?goldDark:Color.FromArgb(62,54,38),1.1f))g.DrawPath(pen,path);}
    TextRenderer.DrawText(g,I18n.T(b.AccessibleName!=null&&b.AccessibleName.Length>0?b.AccessibleName:text),b.Font,r,active?Color.FromArgb(18,14,6):cur!=null?(hover?txt:mut):Color.FromArgb(105,98,84),
     TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
   b.Click+=(s,e)=>{if(cur!=null)SetMode(replace,true);};
   prevPanel.Controls.Add(b);return b;}
  static string TypeHintFor(string t){
   if(t=="ropa")return "Ropa: diseñá para Jason o Lucía con plantilla PNG, o arrastrá un ped (ydd/zip).";
   if(t=="mapa")return "Mapa: arrastrá el lugar (ymap/zip) y confirmás el punto en el mapa.";
   if(t=="vinilo")return "Vinilo: arrastrá un PNG suelto; elegís slot, posición y tamaño, y se genera e instala solo.";
   if(t=="paquete")return "Paquete: arrastrá el paquete GTA VI (zip o carpeta con vicerpf-mod.json).";
   return "Vehículo: arrastrá el auto; elegís addon o reemplazo, donante y nombre en el trainer.";}
  void SelectType(string t,bool announce){
   selectedType=t;
   foreach(var b in typeBtns)b.Invalidate();
   if(typeHint!=null)typeHint.Text=TypeHintFor(t);
   if(announce&&t=="ropa"&&cur==null){EnsureClothingDesign();return;}
   if(announce&&cur==null)status.Text=TypeHintFor(t);}
  void EnsureClothingDesign(){
   if(cur!=null&&cur.Category=="Ropa"){
    if(cur.InstallKind!="ped"&&cur.InstallKind!="package"&&cur.InstallKind!="layout")cur.InstallKind="clothing-design";
    return;}
   cur=new ModInfo{Source="",Game="Diseñador de ropa",Model="mi_diseno",DisplayName="Mi diseño",
    SourceName="Plantilla",Category="Ropa",InstallKind="clothing-design",AddonName="mi_diseno",
    ClothingCharacter="Jason",ClothingType="Remera",
    ClothingKey="player_story000_01_tshirtcrewneck_mr1_001_slim_cc_un_short_full+hi.zdd",
    ClothingName="Jason · Remera 001 · slim"};
   cur.Files.Add("diseño PNG");
   SetHomeLayout(false);ShowView("home");
   modelLabel.Text=cur.DisplayName;modelLabel.AccessibleDescription="__notranslate__";
   fileLabel.Text="Elegí una prenda del catálogo, exportá su plantilla e importá tu diseño.";
   formatBadge.Text=cur.Game;HighlightChip("");
   if(addonNameBox!=null)addonNameBox.Text=cur.AddonName;
   SetMode(false);big.Text=Core.ActionText(cur,false);big.Invalidate();UpdateSelectionState();
   RefreshClothingDesign();}
  int clothingPreviewToken=0;
  void PickClothingGarment(){
   EnsureClothingDesign();
   using(var picker=new ClothingPickerForm(cur.ClothingKey)){
    if(picker.ShowDialog(this)!=DialogResult.OK||picker.Chosen==null)return;
    cur.ClothingKey=picker.Chosen.Entry;
    cur.ClothingName=picker.Chosen.Display;
    cur.ClothingCharacter=picker.Chosen.Character;
    cur.ClothingType=picker.Chosen.TypeLabel;
    RefreshClothingDesign();}}
  void RefreshClothingDesign(){
   if(cur==null||cur.Category!="Ropa")return;
   if(clothingCharBtn!=null)clothingCharBtn.Text="Elegí prenda";
   if(clothingTypeBtn!=null)clothingTypeBtn.Text="Catálogo";
   if(clothingHint!=null)clothingHint.Text=cur.ClothingDesignPath!=null&&cur.ClothingDesignPath.Length>0
    ?"Diseño listo: "+Path.GetFileName(cur.ClothingDesignPath)
    :"Exportá la plantilla de esta prenda, editala con IA o a mano y volvé a importarla.";
   if(donorLabel!=null)donorLabel.Text="Prenda del juego";
   donorName.Text=cur.ClothingName!=null&&cur.ClothingName.Length>0?cur.ClothingName:cur.ClothingCharacter+" · "+cur.ClothingType;
   donorName.AccessibleDescription="__notranslate__";
   donorClass.Text="Diseño propio";
   string _store,_tex;int _size;
   bool slotOk=cur.ClothingKey!=null&&cur.ClothingKey.Length>0
    ?Core.ClothingSlotForKey(cur.ClothingKey,out _store,out _tex,out _size)
    :Core.ClothingSlot(cur.ClothingCharacter,cur.ClothingType,out _store,out _tex,out _size);
   donorReason.Text=slotOk
    ?"Foto y plantilla reales de esta prenda. Tu diseño se instala sobre ella."
    :"Foto y plantilla reales de esta prenda. Instalación probada hoy: remeras y shorts de Jason.";
   if(donorBox!=null)donorBox.Invalidate();
   int token=++clothingPreviewToken;
   string entry=cur.ClothingKey,design=cur.ClothingDesignPath;
   string caption="Prenda real del juego: "+donorName.Text;
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    Bitmap bmp=null;
    try{
     if(entry!=null&&entry.Length>0)bmp=Core.ClothingGarmentPreview(entry,design,880,600);
     if(bmp==null)bmp=Core.ClothingPreview(cur.ClothingCharacter,cur.ClothingType,design);
    }catch{}
    if(bmp==null)return;
    try{BeginInvoke((Action)(()=>{
     if(token!=clothingPreviewToken||cur==null||cur.Category!="Ropa"){bmp.Dispose();return;}
     if(photo.Photo!=null)photo.Photo.Dispose();photo.Photo=bmp;
     photo.Caption=caption;photo.EmptyTitle="";photo.EmptyText="";photo.Invalidate();}));}
    catch{bmp.Dispose();}});
   RefreshFacts();}
  void ExportClothingTemplate(){
   EnsureClothingDesign();
   using(var d=new SaveFileDialog()){
    d.Title=I18n.T("Guardar plantilla PNG");d.Filter="PNG (*.png)|*.png";
    d.FileName=Core.Sanitize(cur.ClothingName!=null&&cur.ClothingName.Length>0?cur.ClothingName:cur.ClothingCharacter+"-"+cur.ClothingType)+"-plantilla.png";
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    try{
     string _st,_tx;int _sz;
     bool slotOk=cur.ClothingKey!=null&&cur.ClothingKey.Length>0&&Core.ClothingSlotForKey(cur.ClothingKey,out _st,out _tx,out _sz);
     bool real=slotOk&&Core.ExtractClothingTemplate(cur.ClothingCharacter,cur.ClothingType,d.FileName,x=>{});
     if(!real&&cur.ClothingKey!=null&&cur.ClothingKey.Length>0)
      real=Core.ClothingUvTemplate(cur.ClothingKey,cur.ClothingName,d.FileName);
     if(!real){using(var bmp=Core.ClothingTemplate(cur.ClothingCharacter,cur.ClothingType))
      bmp.Save(d.FileName,System.Drawing.Imaging.ImageFormat.Png);}
     status.Text=(real?"Plantilla real de esta prenda guardada: ":"Plantilla orientativa guardada: ")+d.FileName+". Editala con IA o a mano, sin cambiar el tamaño, y tocá Importar.";}
    catch(Exception ex){status.Text="No pude guardar la plantilla: "+ex.Message;}}}
  void ImportClothingDesign(){
   EnsureClothingDesign();
   using(var d=new OpenFileDialog()){
    d.Title=I18n.T("Importar");d.Filter="Imágenes (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|Todos los archivos|*.*";
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    cur.ClothingDesignPath=d.FileName;cur.Source=d.FileName;cur.Preview=d.FileName;
    string clean=Path.GetFileNameWithoutExtension(d.FileName).Replace("_"," ").Replace("-"," ").Trim();
    if(clean.Length>0&&!clean.ToLower().Contains("plantilla"))cur.DisplayName=char.ToUpper(clean[0])+clean.Substring(1);
    cur.AddonName=Core.NormalizeAddonName(cur.DisplayName);if(cur.AddonName.Length>24)cur.AddonName=cur.AddonName.Substring(0,24).TrimEnd('_');
    modelLabel.Text=cur.DisplayName;fileLabel.Text=Path.GetFileName(d.FileName);
    if(addonNameBox!=null)addonNameBox.Text=cur.AddonName;
    big.Text=Core.ActionText(cur,false);big.Invalidate();UpdateSelectionState();RefreshClothingDesign();
    status.Text="Diseño importado. Revisá la preview y tocá Instalar ropa.";}}
  public void SelectTypeForTest(string t){SelectType(t,true);}
  static string TypeForMod(ModInfo m){
   if(m==null)return "vehiculo";
   if(m.InstallKind=="package"||m.InstallKind=="layout")return m.Category=="Vinilos"?"vinilo":"paquete";
   if(m.Category=="Ropa")return "ropa";
   if(m.Category=="Mapas")return "mapa";
   if(m.Category=="Vinilos")return "vinilo";
   return "vehiculo";}
  void CycleVinylPosition(){
   string[] pos={"Centro","Abajo","Arriba","Izquierda","Derecha","Esquina inferior"};
   string curPos=cur!=null?cur.VinylPosition:"Abajo";
   int i=Array.IndexOf(pos,curPos);string next=pos[(i+1)%pos.Length];
   if(cur!=null)cur.VinylPosition=next;
   vinylPosBtn.Text=next;}
  void SetVinylScale(int pct){
   pct=Math.Max(25,Math.Min(200,pct));
   if(cur!=null)cur.VinylScalePct=pct;
   vinylScaleLabel.Text=pct+"%";}
  void RefreshVinylBox(){
   if(cur==null)return;
   var slot=Core.VinylSlotById(cur.VinylSlotId);
   donorLabel.Text="Slot del vinilo (tocá para elegir)";
   donorName.Text=slot.Label;donorName.AccessibleDescription="";
   donorClass.Text=I18n.T("Lienzo")+" "+slot.CanvasW+"×"+slot.CanvasH+" · "+I18n.T("slot genérico, cualquier auto");
   donorReason.Text="Slots reales: luneta, parabrisas, laterales y sunstrip. Sin carrocería ni capó.";
   vinylPosBtn.Text=cur.VinylPosition;
   vinylScaleLabel.Text=cur.VinylScalePct+"%";}
  void OpenVinylSlotPicker(){
   if(cur==null)return;
   using(var f=new VinylSlotForm(cur.VinylSlotId)){
    if(f.ShowDialog(this)==DialogResult.OK&&f.Chosen!=null){
     cur.VinylSlotId=f.Chosen;
     if(cur.VinylSlotId=="rear"&&cur.VinylPosition=="Centro")cur.VinylPosition="Abajo";
     RefreshVinylBox();if(donorBox!=null)donorBox.Invalidate();}}}
  void SetMode(bool replace){SetMode(replace,false);}
  void SetMode(bool replace,bool announce){
   bool vehicle=cur==null||cur.Category=="Vehículos";
   if(!vehicle)replace=false;
   replaceMode=replace;
   if(modeAddonBtn!=null){
    modeAddonBtn.AccessibleName=vehicle?"Addon · auto nuevo":"Addon";
    modeAddonBtn.Enabled=cur!=null;modeAddonBtn.Invalidate();}
   if(modeReplaceBtn!=null){
    modeReplaceBtn.AccessibleName="Reemplazar auto";
    modeReplaceBtn.Enabled=vehicle&&cur!=null;modeReplaceBtn.Invalidate();}
   if(donorLabel!=null)donorLabel.Text=!vehicle
    ?(cur.Category=="Ropa"?"Ropa / ped addon":cur.Category=="Mapas"?"Mapa addon":cur.Category=="Vinilos"?"Vinilo":"Paquete")
    :(replace?"Auto a reemplazar (tocá para elegir)":"Donante (tocá para elegir)");
   if(addonNameBox!=null){
    bool nameEditable=cur!=null&&!replace&&(vehicle||cur.InstallKind=="ped"||cur.InstallKind=="clothing-design");
    addonNameBox.Enabled=nameEditable;
    addonNameBox.ForeColor=nameEditable?txt:Color.FromArgb(105,98,84);
    addonNameBox.BackColor=nameEditable?card2:Color.FromArgb(13,13,16);
    if(addonNamePanel!=null){addonNamePanel.FillColor=nameEditable?card2:Color.FromArgb(13,13,16);addonNamePanel.BorderColor=nameEditable?goldDark:Color.FromArgb(62,54,38);addonNamePanel.Invalidate();}
    if(addonNameLabel!=null){addonNameLabel.Text=replace?"Nombre en el trainer: no hace falta (reemplazo)":"Nombre en el trainer";addonNameLabel.ForeColor=nameEditable?mut:Color.FromArgb(105,98,84);}
    addonNameBox.MaxLength=48;if(nameEditable&&addonNameBox.Text!=cur.AddonName)addonNameBox.Text=cur.AddonName;if(addonNameHint!=null&&replace)addonNameHint.Text="No hace falta en reemplazo";}
   if(modeHint!=null)modeHint.Text=!vehicle
    ?(cur.InstallNote.Length>0?cur.InstallNote:cur.Category+" · "+Core.ActionText(cur,false)+".")
    :(replace?"Sin trainer: aparece en el tráfico."
     :"Sin tráfico: spawn con trainer"+(Core.TrainerName.Length>0?" ("+Core.TrainerName+")":" (no detectado)")+" por nombre/hash.");
   if(cur!=null){
    big.Text=Core.ActionText(cur,replaceMode);big.Invalidate();RefreshFacts();
    if(!vehicle){
     donorName.Text=cur.DisplayName;donorName.AccessibleDescription="__notranslate__";
     donorClass.Text=cur.Category+" · "+cur.Game;
     donorReason.Text=cur.InstallNote.Length>0?cur.InstallNote
      :(cur.Category=="Ropa"?"Se instala como ped addon con nombre propio; no reemplaza a nadie."
       :cur.Category=="Mapas"?"Se instala como lugar nuevo; al convertir confirmás el punto."
       :cur.Category=="Vinilos"?"Se instala como paquete; el vinilo va sobre cualquier auto."
       :"Se instala como paquete GTA VI en su categoría.");
     if(donorBox!=null)donorBox.Invalidate();}
    if(announce)status.Text="Modo "+(replaceMode?"reemplazo de "+donorTextVal:"addon (auto nuevo)")+". Tocá "+Core.ActionText(cur,replaceMode)+".";
    if(vehicle&&donorTextVal.Length>0)donorReason.Text=replace
     ?"El "+Core.DonorName(donorTextVal)+" del juego se verá como este mod. Desactivándolo en Mods instalados vuelve el original."
     :Core.DonorReason(cur,donorTextVal);}
   // Interfaz propia por tipo (selector de la home / deteccion al arrastrar)
   bool isVinyl=cur!=null&&cur.Category=="Vinilos"&&cur.InstallKind=="vinyl-addon";
   bool isClothing=cur!=null&&cur.Category=="Ropa"&&cur.InstallKind=="clothing-design";
   if(vinylPanel!=null)vinylPanel.Visible=isVinyl&&!expanded;
   if(clothingPanel!=null)clothingPanel.Visible=isClothing&&!expanded;
   if(modeLabel!=null)modeLabel.Visible=!isVinyl&&!isClothing;
   if(modeAddonBtn!=null)modeAddonBtn.Visible=!isVinyl&&!isClothing;
   if(modeReplaceBtn!=null)modeReplaceBtn.Visible=!isVinyl&&!isClothing;
   if(modeHint!=null)modeHint.Visible=!isVinyl&&!isClothing;
   if(isClothing)RefreshClothingDesign();
   if(cur!=null&&isVinyl){
    if(addonNameLabel!=null){addonNameLabel.Text="Nombre del vinilo (editable)";addonNameLabel.ForeColor=mut;}
    if(addonNameBox!=null){addonNameBox.MaxLength=40;addonNameBox.Enabled=true;
     addonNameBox.ForeColor=txt;addonNameBox.BackColor=card2;
     if(addonNameBox.Text!=cur.DisplayName)addonNameBox.Text=cur.DisplayName;}
    if(addonNameHint!=null)addonNameHint.Text="Se instala como sticker addon en el slot elegido.";
    RefreshVinylBox();}
   else if(cur!=null){
    if(addonNameBox!=null)addonNameBox.MaxLength=48;
    if(cur.Category=="Mapas"){
     if(donorLabel!=null)donorLabel.Text="Punto del mapa (tocá para cambiar)";
     donorName.Text="Punto "+Core.MapPointOverride;donorName.AccessibleDescription="__notranslate__";
     donorClass.Text="Se confirma al instalar si no lo tocás";}
    else if(cur.Category=="Ropa"){
     if(donorLabel!=null)donorLabel.Text="Ped destino";
     donorClass.Text="Ped addon nuevo";}
    else if(cur.InstallKind=="package"||cur.InstallKind=="layout"){
     if(donorLabel!=null)donorLabel.Text="Paquete GTA VI";
     donorName.Text=cur.PackageName.Length>0?cur.PackageName:cur.DisplayName;
     donorName.AccessibleDescription="__notranslate__";
     donorClass.Text="Manifiesto vicerpf-mod.json";}}}
  void RefreshFacts(){
   if(cur==null){factsLabel.Text="";return;}
   string modeLine=cur.Category=="Vehículos"
    ?(replaceMode?"Reemplaza: "+Core.DonorName(donorTextVal):"Addon: "+cur.AddonName)
    :cur.Category+" · "+Core.ActionText(cur,false);
   factsLabel.Text="Modelo interno: "+cur.Model+"  ·  "+cur.Category+"\r\n"
    +modeLine+"  ·  "+cur.Files.Count+" archivos  ·  "+(cur.SourceBytes/1048576.0).ToString("0.0")+" MB";}
  public void SetModeForTest(bool replace){SetMode(replace,true);}
  public string DonorForTest{get{return donorTextVal;}}
  public void OpenDonorPicker(){
   if(cur==null||cur.Category!="Vehículos")return;
   using(var picker=new DonorPickerForm(donorTextVal,Core.SuggestedDonor(cur),replaceMode)){
    if(picker.ShowDialog(this)==DialogResult.OK&&picker.Chosen!=null)SetDonor(picker.Chosen);}}
  void SetDonor(string donor){
   donorTextVal=donor;
   donorName.Text=Core.DonorName(donor);donorName.AccessibleDescription="__notranslate__";
   donorClass.Text=Core.DonorClass(donor);
   donorReason.Text=replaceMode
    ?"El "+Core.DonorName(donor)+" del juego se verá como este mod. Desactivándolo en Mods instalados vuelve el original."
    :Core.DonorReason(cur,donor);
   if(donorBox!=null)donorBox.Invalidate();
   RefreshFacts();}
  void UpdateViewButtons(){
   bool has=curTris!=null;Color dim=Color.FromArgb(105,98,84);
   extBtn.Enabled=has;intBtn.Enabled=has;
   extBtn.BackColor=has&&!interiorMode?Color.FromArgb(216,184,102):card2;
   extBtn.ForeColor=!has?dim:(has&&!interiorMode?Color.Black:gold);
   extBtn.Cursor=has?Cursors.Hand:Cursors.Default;
   extBtn.FlatAppearance.BorderColor=has?goldDark:Color.FromArgb(62,54,38);
   intBtn.BackColor=has&&interiorMode?Color.FromArgb(216,184,102):card2;
   intBtn.ForeColor=!has?dim:(has&&interiorMode?Color.Black:gold);
   intBtn.Cursor=has?Cursors.Hand:Cursors.Default;
   intBtn.FlatAppearance.BorderColor=has?goldDark:Color.FromArgb(62,54,38);
   if(expandBtn!=null){bool can=cur!=null;expandBtn.Enabled=can;
    expandBtn.ForeColor=can?gold:dim;expandBtn.BackColor=card2;
    expandBtn.Cursor=can?Cursors.Hand:Cursors.Default;
    expandBtn.FlatAppearance.BorderColor=can?goldDark:Color.FromArgb(62,54,38);}}
  void UpdateSelectionState(){
   bool has=cur!=null;Color dim=Color.FromArgb(105,98,84);
   if(big!=null){big.Enabled=has;big.Cursor=has?Cursors.Hand:Cursors.Default;big.Invalidate();}
   if(clearBtn!=null){clearBtn.Enabled=has;
    clearBtn.Cursor=has?Cursors.Hand:Cursors.Default;clearBtn.Invalidate();}
   if(donorBox!=null){donorBox.Enabled=has;donorBox.FillColor=has?card2:Color.FromArgb(13,13,16);
    donorBox.BorderColor=has?goldDark:Color.FromArgb(62,54,38);
    donorBox.Cursor=has?Cursors.Hand:Cursors.Default;donorBox.Invalidate();}
   if(donorLabel!=null)donorLabel.ForeColor=has?mut:dim;
   if(donorName!=null)donorName.ForeColor=has?txt:dim;
   if(donorClass!=null)donorClass.ForeColor=has?mut:dim;
   if(donorArrow!=null)donorArrow.ForeColor=has?gold:dim;
   if(donorReason!=null)donorReason.ForeColor=has?mut:dim;
   if(modeLabel!=null)modeLabel.ForeColor=has?mut:dim;
   if(addonNameBox!=null)addonNameBox.Enabled=has&&!replaceMode;
   if(addonNameLabel!=null)addonNameLabel.ForeColor=has?mut:dim;
   if(addonNameHint!=null)addonNameHint.ForeColor=has?mut:dim;
   if(modeAddonBtn!=null){modeAddonBtn.Enabled=has;modeAddonBtn.Cursor=has?Cursors.Hand:Cursors.Default;modeAddonBtn.Invalidate();}
   if(modeReplaceBtn!=null){modeReplaceBtn.Enabled=has;modeReplaceBtn.Cursor=has?Cursors.Hand:Cursors.Default;modeReplaceBtn.Invalidate();}
   if(!has){donorTextVal="";
    if(donorName!=null)donorName.Text="\u2014";
    if(donorClass!=null)donorClass.Text="Se sugiere al cargar un mod";
    if(donorReason!=null)donorReason.Text="";}
   UpdateViewButtons();}
  public void ToggleExpand(){
   expanded=!expanded;
   expandBtn.Text=expanded?"Achicar":"Agrandar";
   dragPanel.Visible=!expanded&&currentView=="home";big.Visible=!expanded&&currentView=="home";clearBtn.Visible=!expanded&&currentView=="home";
   foreach(Control c in prevPanel.Controls){
    if(c==photo||c==loading||c==extBtn||c==intBtn||c==expandBtn||c==cancelLoadBtn)continue;
    c.Visible=!expanded;}
   if(expanded){
    prevPanel.Bounds=new Rectangle(272,24,1024,804);
    photo.Bounds=new Rectangle(10,10,1004,784);loading.Bounds=photo.Bounds;
    extBtn.Location=new Point(816,8);intBtn.Location=new Point(906,8);
    expandBtn.Location=new Point(8,36);cancelLoadBtn.Location=new Point(432,722);
   }else{
    prevPanel.Bounds=new Rectangle(272,268,1024,484);
    photo.Bounds=new Rectangle(10,10,560,464);loading.Bounds=photo.Bounds;
    extBtn.Location=new Point(372,8);intBtn.Location=new Point(462,8);
    expandBtn.Location=new Point(8,36);cancelLoadBtn.Location=new Point(210,402);
   }
   prevPanel.BringToFront();extBtn.BringToFront();intBtn.BringToFront();expandBtn.BringToFront();photo.Invalidate();
   if(curTris!=null)RenderView(false);}
  void SetInterior(bool interior){
   if(curTris==null)return;
   if(interior&&!hasInterior){
    status.Text="Este modelo no trae interior: no hay tablero ni volante en el archivo.";
    photo.Caption="Sin interior en el modelo · arrastrá para rotar el exterior";
    photo.Invalidate();return;}
   if(interiorMode==interior)return;
   interiorMode=interior;UpdateViewButtons();RenderView(false);}
  string ViewCaption(long ms){
   return (interiorMode?"Interior · arrastrá para mirar · rueda zoom · doble clic resetea"
     :"Rotar · rueda zoom · ruedita cámara")+" · "+ms+" ms";}
  void RenderView(bool fast){
   if(curTris==null)return;
   if(rendering){pendingRender=true;pendingFast=fast;return;}
   float y=interiorMode?intYaw:yaw,pt=interiorMode?intPitch:pitch,zm=interiorMode?intZoom:zoom;
   float px=interiorMode?intPanX:panX,py=interiorMode?intPanY:panY;
   bool inter=interiorMode;bool exp=expanded;
   string key=(inter?"in":"out")+"|"+Math.Round(y*2)+"|"+Math.Round(pt*2)+"|"+zm.ToString("0.000")+"|"+Math.Round(px)+"|"+Math.Round(py)+"|"+(exp?"x":"n")+"|"+(fast?"f":"h");
   Bitmap cached;
   if(angleCache.TryGetValue(key,out cached)){
    photo.Photo=cached;photo.Caption=ViewCaption(0);photo.EmptyTitle="";photo.EmptyText="";photo.Invalidate();return;}
   rendering=true;int seq=++renderSeq;
   var tris=curTris;
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    var sw=Stopwatch.StartNew();Bitmap bmp=null;
    try{int rw=exp?(fast?960:1280):(fast?720:880);int rh=exp?(fast?655:873):(fast?491:600);
     bmp=Preview3D.RenderTris(tris,rw,rh,y,pt,zm,inter,0,px,py);}catch{}
    long ms=sw.ElapsedMilliseconds;
    BeginInvoke((Action)(()=>{
     rendering=false;
     if(bmp!=null&&seq==renderSeq&&tris==curTris){
      if(angleCache.Count>48){foreach(var kv in angleCache)if(kv.Value!=photo.Photo)kv.Value.Dispose();angleCache.Clear();}
      angleCache[key]=bmp;
      photo.Photo=bmp;photo.Caption=ViewCaption(ms);photo.EmptyTitle="";photo.EmptyText="";photo.Invalidate();}
     else if(bmp!=null)bmp.Dispose();
     if(pendingRender){pendingRender=false;RenderView(pendingFast);}
    }));});}
  public void SetViewForTest(float y,float pt,bool interior){
   if(interior){intYaw=y;intPitch=pt;}else{yaw=y;pitch=pt;}
   interiorMode=interior&&hasInterior;UpdateViewButtons();RenderView(false);
   var sw=Stopwatch.StartNew();
   while(rendering&&sw.ElapsedMilliseconds<30000){Application.DoEvents();System.Threading.Thread.Sleep(30);}}
  public bool LoadDone=true;
  void ShowLoading(string path,string stage){
   photo.LoadFile=Directory.Exists(path)?new DirectoryInfo(path.TrimEnd('\\')).Name:Path.GetFileName(path);
   photo.LoadStage=stage;photo.LoadAngle=0;photo.LoadElapsedMs=0;photo.Loading=true;photo.Invalidate();
   cancelLoadBtn.Visible=true;cancelLoadBtn.BringToFront();
   loadSw.Restart();loadTimer.Start();
   big.Enabled=false;extBtn.Enabled=false;intBtn.Enabled=false;if(expandBtn!=null)expandBtn.Enabled=false;if(clearBtn!=null)clearBtn.Enabled=false;if(donorBox!=null)donorBox.Enabled=false;if(modeAddonBtn!=null)modeAddonBtn.Enabled=false;if(modeReplaceBtn!=null)modeReplaceBtn.Enabled=false;
   status.Text=stage+" "+photo.LoadFile;}
  void HideLoading(){
   loadTimer.Stop();photo.Loading=false;photo.Invalidate();cancelLoadBtn.Visible=false;
   UpdateSelectionState();}
  void CancelLoad(){
   loadSeq++;pendingLoad=null;LoadDone=true;
   HideLoading();
   if(cur==null)SetHomeLayout(true);
   status.Text="Carga cancelada. Elegí otro mod cuando quieras.";}
  public void LoadMod(string path){
   SetHomeLayout(false);
   ShowView("home");
   // cola de un solo análisis: si hay uno en curso, se cancela y queda solo el último pedido
   int seq=++loadSeq;
   LoadDone=false;
   ShowLoading(path,loadBusy?"Cancelando la carga anterior…":"Leyendo el mod…");
   if(loadBusy){pendingLoad=path;return;}
   StartLoad(path,seq);}
  void StartLoad(string path,int seq){
   loadBusy=true;LoadDone=false;
   ShowLoading(path,"Leyendo el mod…");
   Core.StageHook=x=>{
    if(seq!=loadSeq)return;
    try{BeginInvoke((Action)(()=>{
     if(seq!=loadSeq)return;
     photo.LoadStage=x;status.Text=x;photo.Invalidate();}));}catch{}};
   Core.CancelHook=()=>seq!=loadSeq;
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    ModInfo mod=null;Bitmap preview3d=null;long previewMs=0;bool cacheHit=false;string info="";string error=null;
    List<Tri> tris=null;bool hasInt=false;int intTris=0;bool cancelled=false;
    try{
     mod=Core.Analyze(path);
     Core.CheckCancel();
     if(mod.ModelFile!=null){
      Core.ReportStage("Leyendo el modelo y aplicando texturas…");
      var psw=Stopwatch.StartNew();
      try{tris=Core.LoadTris(mod);}catch(OperationCanceledException){throw;}catch(Exception ex){tris=null;error=ex.Message;}
      Core.CheckCancel();
      if(tris!=null&&tris.Count>0){
       Core.ReportStage("Generando la vista previa 3D…");
       intTris=Preview3D.CountInteriorTris(tris);hasInt=intTris>=250;
       preview3d=Preview3D.RenderTris(tris,880,600,36.5f,19f,1f,false,0);
       previewMs=psw.ElapsedMilliseconds;info="tris="+tris.Count+" interiorTris="+intTris+" "+Legacy3D.LastInfo;
       error=null;
      }else if(error==null)preview3d=Core.GetPreview3D(mod,out previewMs,out cacheHit,out info);
     }
    }catch(OperationCanceledException){cancelled=true;}
    catch(Exception ex){error=ex.Message;}
    try{BeginInvoke((Action)(()=>{
     loadBusy=false;
     if(seq!=loadSeq||cancelled){
      if(preview3d!=null)preview3d.Dispose();
      if(pendingLoad!=null){string next=pendingLoad;pendingLoad=null;StartLoad(next,loadSeq);}
      return;}
     LoadDone=true;
     HideLoading();
     if(mod==null){UpdateSelectionState();if(cur==null)SetHomeLayout(true);status.Text="Error: "+(error??"no se pudo leer");return;}
     cur=mod;
     if(selectedType=="ropa"&&cur.InstallKind=="vinyl-addon"){
      cur.Category="Ropa";cur.InstallKind="clothing-design";cur.Game="Diseñador de ropa";
      cur.ClothingDesignPath=cur.Source;cur.ClothingCharacter="Jason";cur.ClothingType="Remera";
      cur.AddonName=Core.NormalizeAddonName(cur.DisplayName);if(cur.AddonName.Length>24)cur.AddonName=cur.AddonName.Substring(0,24).TrimEnd('_');}
     SelectType(TypeForMod(cur),false);
     modelLabel.Text=cur.DisplayName;modelLabel.AccessibleDescription="__notranslate__";
     fileLabel.Text=cur.SourceName;fileLabel.AccessibleDescription="__notranslate__";
     formatBadge.Text=cur.Game;
     HighlightChip(cur.Game);
     if(addonNameBox!=null)addonNameBox.Text=cur.AddonName;
     SetDonor(Core.SuggestedDonor(cur));
     SetMode(replaceMode);
     big.Text=Core.ActionText(cur,replaceMode);big.Invalidate();UpdateSelectionState();
     curTris=(tris!=null&&tris.Count>0)?tris:null;
     hasInterior=hasInt;interiorTris=intTris;interiorMode=false;
     yaw=36.5f;pitch=19f;zoom=1f;intYaw=0f;intPitch=-6f;intZoom=1f;panX=0;panY=0;intPanX=0;intPanY=0;
     foreach(var kv in angleCache)kv.Value.Dispose();angleCache.Clear();
     if(preview3d!=null&&curTris!=null)angleCache["out|73|38|1.000|0|0|n|h"]=preview3d;
     UpdateViewButtons();
     if(cur.Category=="Ropa"&&cur.InstallKind=="clothing-design"){
      RefreshClothingDesign();
     }else if(preview3d!=null){
      photo.Photo=preview3d;
      photo.Caption=cur.Category=="Mapas"?"Modelo principal del mapa (no es el mapa completo) · "+ViewCaption(previewMs):curTris!=null?ViewCaption(previewMs):"Vista previa 3D del archivo · "+(cacheHit?"caché "+previewMs+" ms":(previewMs/1000.0).ToString("0.00")+" s");
      photo.EmptyTitle="";photo.EmptyText="";
     }else{
      Image img=cur.Preview!=null?LoadImageFile(cur.Preview):null;
      if(img!=null){
       photo.Photo=img;photo.Caption=cur.PreviewNote.Length>0?cur.PreviewNote:"Foto real del mod: "+Path.GetFileName(cur.Preview);
       photo.EmptyTitle="";photo.EmptyText="";
      }else{
       photo.Photo=null;photo.Caption="";
       photo.EmptyTitle="Sin vista previa 3D";
       photo.EmptyText=(error!=null&&error.Length>0)?error:(cur.PreviewNote.Length>0?cur.PreviewNote:"Este formato todavía no tiene preview 3D y el archivo no incluye foto.");
      }}
     photo.Invalidate();
     status.Text="Mod detectado en "+cur.AnalyzeMs+" ms"+(cur.ExtractMs>0?" (extracción "+(cur.ExtractCacheHit?"desde caché":cur.ExtractMs+" ms")+")":"")+". Revisá el modo y tocá "+Core.ActionText(cur,replaceMode)+".";
    }));}catch{loadBusy=false;}
   });}
  void ClearMod(){
   loadSeq++;pendingLoad=null;LoadDone=true;HideLoading();
   cur=null;curTris=null;hasInterior=false;interiorMode=false;UpdateViewButtons();
   foreach(var kv in angleCache)kv.Value.Dispose();angleCache.Clear();modelLabel.Text="Elegí un mod para empezar";fileLabel.Text="El nombre y los datos aparecen acá.";
   formatBadge.Text="—";factsLabel.Text="";HighlightChip("");
   photo.Photo=null;photo.Caption="";photo.EmptyTitle="Sin vista previa todavía";
   photo.EmptyText="Cuando elijas un mod, acá se genera la vista previa 3D desde el archivo.";photo.Invalidate();
   if(addonNameBox!=null)addonNameBox.Text="";
   big.Text="Convertir e instalar";big.Invalidate();
   UpdateSelectionState();
   SetHomeLayout(true);
   status.Text="Listo para convertir";}
  string[] FriendlyPhrases(){
   string cat=progressCategory??"";
   if(cat=="Ropa"){
    if(progressBucket=="verify")return new[]{"Revisando las costuras…","Mirando cómo queda puesto…","Último vistazo al espejo…","Buscando hilos sueltos…","Probando los botones…","Revisando el cierre…","Mirando el estampado…","Ajustando el cuello…","Sacudiendo las arrugas…","Dando el visto bueno…"};
    if(progressBucket=="install")return new[]{"Planchando la prenda…","Colgándola en el armario…","Acomodando el perchero…","Guardándola con cuidado…","Poniéndola en la percha…","Doblándola prolijo…","Etiquetando la prenda…","Llevándola al probador…","Acomodando el cajón…","Dejándola lista para salir…"};
    if(progressBucket=="convert")return new[]{"Cortando la tela…","Cosiendo los bordes…","Probando el calce…","Marcando con tiza…","Ajustando las mangas…","Cosiendo el dobladillo…","Estampando el diseño…","Alineando el dibujo…","Rematando las costuras…","Probando en el maniquí…"};
    return new[]{"Buscando la prenda…","Eligiendo la tela…","Preparando el probador…","Sacando la cinta métrica…","Mirando los colores…","Abriendo el armario…","Buscando las tijeras…","Enhebrando la aguja…","Revisando el talle…","Sacudiendo el polvo…"};}
   if(cat=="Vinilos"){
    if(progressBucket=="verify")return new[]{"Mirando si quedó derecho…","Revisando las burbujas…","Último vistazo al vidrio…","Revisando las esquinas…","Mirando de lejos…","Buscando arrugas…","Pasando la mano…","Revisando el brillo…","Mirando el ángulo…","Dando el visto bueno…"};
    if(progressBucket=="install")return new[]{"Acomodando el vinilo…","Pegándolo despacito…","Pasando la espátula…","Sacando las burbujas…","Pegando las esquinas…","Alisando la superficie…","Retirando la cinta…","Presionando los bordes…","Limpiando el excedente…","Dejándolo secar…"};
    if(progressBucket=="convert")return new[]{"Recortando el vinilo…","Preparando el adhesivo…","Midiendo el vidrio…","Alineando el diseño…","Recortando los bordes…","Quitando el papel…","Estirando sin arrugas…","Marcando el centro…","Preparando la plantilla…","Revisando el tamaño…"};
    return new[]{"Buscando el vinilo…","Limpiando el vidrio…","Preparando la espátula…","Midiendo el lugar…","Sacando el polvo…","Eligiendo la esquina…","Buscando la cinta…","Mirando el reflejo…","Preparando el rociador…","Desenrollando el vinilo…"};}
   if(cat=="Mapas"){
    if(progressBucket=="verify")return new[]{"Recorriendo el lugar…","Revisando el camino…","Mirando el horizonte…","Probando las puertas…","Revisando las luces…","Mirando desde arriba…","Buscando rincones…","Probando la entrada…","Revisando el jardín…","Dando el visto bueno…"};
    if(progressBucket=="install")return new[]{"Levantando las paredes…","Plantando los árboles…","Pintando las calles…","Encendiendo las luces…","Colocando los muebles…","Abriendo las puertas…","Pavimentando la entrada…","Colgando los carteles…","Regando el jardín…","Barriendo la vereda…"};
    if(progressBucket=="convert")return new[]{"Dibujando el plano…","Marcando el terreno…","Midiendo la esquina…","Levantando los cimientos…","Trazando las calles…","Ubicando las puertas…","Acomodando las ventanas…","Plantando los postes…","Dibujando los senderos…","Nivelando el suelo…"};
    return new[]{"Buscando el lugar…","Abriendo el mapa…","Preparando el terreno…","Marcando la esquina…","Mirando el barrio…","Buscando la entrada…","Midiendo el lote…","Sacando la brújula…","Revisando el plano…","Eligiendo el punto…"};}
   if(cat=="Vehículos"){
    if(progressBucket=="verify")return new[]{"Revisando que arranque…","Mirando las ruedas…","Último vistazo al garage…","Probando las luces…","Escuchando el motor…","Revisando los espejos…","Probando la bocina…","Mirando la pintura…","Dando una vuelta manzana…","Dando el visto bueno…"};
    if(progressBucket=="install")return new[]{"Guardándolo en el garage…","Buscando las llaves…","Acomodando el espejo…","Dejándolo listo para salir…","Estacionando despacito…","Cerrando las puertas…","Guardando las herramientas…","Anotándolo en la lista…","Poniéndole la patente…","Dejando el tanque lleno…"};
    if(progressBucket=="convert")return new[]{"Lustrando la carrocería…","Ajustando las puertas…","Inflando las ruedas…","Puliendo los faros…","Alineando el paragolpes…","Ajustando los espejos…","Pintando los detalles…","Atornillando las llantas…","Probando la suspensión…","Limpiando los vidrios…"};
    return new[]{"Preparando el garage…","Buscando las herramientas…","Abriendo el portón…","Sacando el gato…","Mirando el capó…","Buscando las llaves…","Revisando las ruedas…","Abriendo la caja de herramientas…","Poniendo música en el taller…","Sirviendo un mate…"};}
   if(progressBucket=="verify")return new[]{"Revisando que quedó bien…","Último vistazo…","Casi listo…","Probando que funcione…","Mirando los detalles…","Buscando fallas…","Ajustando lo último…","Revisando la lista…","Sacando una foto…","Dando el visto bueno…"};
   if(progressBucket=="install")return new[]{"Guardándolo en su lugar…","Acomodando todo…","Dejándolo listo…","Cerrando la caja…","Etiquetando todo…","Guardando las herramientas…","Anotándolo en la lista…","Acomodando el estante…","Limpiando la mesa…","Dejándolo a mano…"};
   if(progressBucket=="convert")return new[]{"Preparando todo…","Dándole forma…","Ajustando los detalles…","Armando las piezas…","Encajando todo…","Puliendo los bordes…","Atornillando con cuidado…","Probando el encastre…","Ordenando las piezas…","Dando los últimos toques…"};
   return new[]{"Preparando todo…","Buscando lo necesario…","Empezando con calma…","Ordenando la mesa…","Leyendo las instrucciones…","Buscando las herramientas…","Haciendo lugar…","Revisando la lista…","Preparando un café…","Abriendo la caja…"};}
  void RefreshFriendlyProgress(){
   if(!converting)return;
   var phrases=FriendlyPhrases();
   string phrase=I18n.T(phrases[(Math.Abs(progressPhraseIdx)*3+1)%phrases.Length]);
   string runner=Core.RunnerName.Length>0?Core.RunnerName:"tu runner";
   string text=phrase+" "+I18n.T("Instalando en")+" "+runner+" · "+I18n.T("No cierres la ventana");
   if(progressStage!=null){progressStage.Text=text;progressStage.AccessibleDescription="__notranslate__";}}
  void ShowProgress(string stage){
   converting=true;
   progressCategory=cur!=null?cur.Category:"";
   progressName=cur!=null?cur.DisplayName:"";
   progressBucket="prepare";progressPhraseIdx=0;progressPhraseAt=0;
   // Una sola barrita: el panel de progreso reemplaza boton, limpiar y estado.
   if(big!=null){big.Enabled=false;big.Visible=false;}
   if(clearBtn!=null){clearBtn.Enabled=false;clearBtn.Visible=false;}
   if(status!=null)status.Visible=false;
   if(progressPanel!=null){progressPanel.Visible=true;progressPanel.BringToFront();}
   if(progressBar!=null){progressBar.Pct=-1;progressBar.Invalidate();}
   progressSw.Restart();if(progressTimer!=null)progressTimer.Start();
   RefreshFriendlyProgress();}
  void UpdateProgress(string stage,int pct){
   if(!converting)return;
   string low=(stage??"").ToLower();
   string bucket=progressBucket;
   if(low.Contains("verific")||low.Contains("revisando que")||low.Contains("detectable"))bucket="verify";
   else if(low.Contains("instal")||low.Contains("copiando")||low.Contains("guardando")||low.Contains("fusion")||low.Contains("activando")||low.Contains("registr")||low.Contains("anotando"))bucket="install";
   else if(low.Contains("convert")||low.Contains("generando")||low.Contains("leyendo")||low.Contains("preparando el paquete")||low.Contains("carrocer"))bucket="convert";
   else if(low.Contains("trabajando")||low.Contains("preparando")||low.Contains("cuidando"))bucket="prepare";
   if(bucket!=progressBucket){progressBucket=bucket;progressPhraseIdx=0;progressPhraseAt=progressSw.ElapsedMilliseconds;}
   if(progressBar!=null){progressBar.Pct=pct;progressBar.Invalidate();}
   RefreshFriendlyProgress();}
  void HideProgress(){
   converting=false;
   if(progressTimer!=null)progressTimer.Stop();
   if(progressPanel!=null)progressPanel.Visible=false;
   if(big!=null)big.Visible=true;
   if(clearBtn!=null)clearBtn.Visible=true;
   if(status!=null)status.Visible=true;
   if(cur!=null)big.Text=Core.ActionText(cur,replaceMode);
   UpdateSelectionState();}
  public ReinstallConfirmForm CreateReinstallForTest(){
   return new ReinstallConfirmForm(
    cur!=null?cur.DisplayName:"Chevrolet Corsa 1998",
    cur!=null&&cur.AddonName.Length>0?cur.AddonName:"chevrolet_corsa",
    "Activo",false);}
  public InstallResultForm CreateSuccessForTest(){
   RefreshInstalled();
   return new InstallResultForm(true,"Nombre en el trainer",
    cur!=null&&cur.AddonName.Length>0?cur.AddonName:"chevrolet_corsa","4:09 min",
    "Reiniciá el runner y spawnealo con tu trainer por este nombre.",
    "CONVERTIDO E INSTALADO como addon chevrolet_corsa en 52.01 s (3 .zft).",
    installedTotal>0?installedTotal:8);}
  public ClothingPickerForm CreateClothingPickerForTest(){
   EnsureClothingDesign();return new ClothingPickerForm(cur.ClothingKey);}
  public DeleteConfirmForm CreateDeleteForTest(){
   return new DeleteConfirmForm("Chevrolet Corsa","chevrolet_corsa",
    "Se desinstala del runner y se reconstruyen los archivos del juego. Tu archivo de origen no se borra.");}
  public void ShowProgressForTest(){
   ShowProgress("Guardando en "+Core.RunnerName+"…");
   UpdateProgress("Guardando en "+Core.RunnerName+"…",42);
   progressSw.Restart();
   if(progressTime!=null)progressTime.Text="1:37 transcurridos";}
  void FinishWithBanner(string r){
   long elapsedMs=progressSw.ElapsedMilliseconds;
   HideProgress();
   bool ok=r!=null&&(r.Contains("INSTALADO")||r.StartsWith("BORRADO"))&&!r.StartsWith("No se pudo")&&!r.StartsWith("Error");
   // Refresco inmediato del contador y la lista ANTES del modal.
   RefreshInstalled();
   status.Text=r!=null&&r.StartsWith("BORRADO")?"Borrado. Ya no aparece en Mods instalados ("+installedTotal+").":ok?"Instalado y verificado. Ya aparece en Mods instalados ("+installedTotal+").":"No se instalo. Revisa el cartel y Mods instalados.";
   string name=InstalledNameFromResult(r);
   if(name.Length==0&&cur!=null)name=replaceMode?donorTextVal:cur.AddonName;
   if(name.Length==0&&cur!=null)name=cur.DisplayName;
   string nameLabel=(r!=null&&r.Contains("REEMPLAZO de"))?"Auto reemplazado":
    (r!=null&&(r.Contains("paquete ")||r.Contains("mapa como lugar")||r.Contains("INSTALADO vinilo")))?"Nombre instalado":"Nombre en el trainer";
   string next=NextStepFromResult(r,name);
   string detail=r==null?"":r.Trim();
   detail=Regex.Replace(detail,@"\s*\([^)]*(\.rpf|\.zft|vicerpf|INFORME|staging|respaldo)[^)]*\)","",RegexOptions.IgnoreCase);
   detail=Regex.Replace(detail,@"(?i)\b(levels|packs|data|audio)\.rpf\b","tus archivos");
   detail=detail.Replace("el runner",Core.RunnerName).Replace("tu runner",Core.RunnerName);
   using(var modal=new InstallResultForm(ok,nameLabel,name,FormatElapsed(elapsedMs),next,detail,installedTotal)){
    if(modal.ShowDialog(this)==DialogResult.Yes)ShowView("installed");}}
  static string InstalledNameFromResult(string r){
   if(r==null)return "";
   string[] pats={
    @"como addon ([A-Za-z0-9_.-]+)",
    @"REEMPLAZO de ([A-Za-z0-9_.-]+)",
    @"INSTALADO paquete ([A-Za-z0-9_.-]+) de",
    @"INSTALADO vinilo ([A-Za-z0-9_.-]+) en",
    @"mapa como lugar addon ([A-Za-z0-9_.-]+)",
    @"fusion reanudada y verificada\): ([A-Za-z0-9_.-]+)",@"BORRADO (?:el paquete guardado )?([A-Za-z0-9_.-]+)"};
   foreach(string p in pats){
    var m=Regex.Match(r,p);
    if(m.Success)return m.Groups[1].Value;}
   return "";}
  static string NextStepFromResult(string r,string name){
   if(r!=null&&r.StartsWith("BORRADO"))
    return "Reiniciá "+Core.RunnerName+" para que el juego lo deje de cargar. Tu archivo de origen sigue donde estaba.";
   if(r!=null&&r.Contains("REEMPLAZO de"))
    return "Reiniciá "+Core.RunnerName+". No necesita trainer: aparece en el tráfico viéndose como este mod.";
   if(r!=null&&r.Contains("mapa como lugar"))
    return "Reiniciá "+Core.RunnerName+" y andá al punto del mapa que confirmaste.";
   if(r!=null&&r.Contains("ropa/ped como addon"))
    return "Reiniciá "+Core.RunnerName+" y elegí la ropa con tu trainer por este nombre.";
   if(r!=null&&r.Contains("INSTALADO vinilo"))
    return "Reiniciá "+Core.RunnerName+" y elegí el sticker en el taller/trainer, en su slot.";
   if(r!=null&&r.Contains("INSTALADO paquete"))
    return "Reiniciá "+Core.RunnerName+" para verlo en el juego.";
   return "Reiniciá "+Core.RunnerName+" y spawnealo con tu trainer por este nombre.";}
  static string FormatElapsed(long ms){
   long sec=Math.Max(0,ms/1000);
   if(sec<60)return sec+" s";
   long min=sec/60;long rem=sec%60;
   if(min<60)return min+":"+(rem<10?"0":"")+rem+" min";
   long hr=min/60;long rmin=min%60;
   return hr+":"+(rmin<10?"0":"")+rmin+":"+(rem<10?"0":"")+rem+" h";}
  void CheckPendingResume(){
   if(resumeChecked)return;resumeChecked=true;
   if(Core.SuppressWizard||converting)return;
   if(!Core.RunnerReady||!Core.HasPendingMerge)return;
   string addon=Core.PendingMergeAddon;
   ShowProgress("Reanudando la instalacion interrumpida de "+addon+"…");
   Core.ProgressHook=(stage,pct)=>{try{BeginInvoke((Action)(()=>UpdateProgress(stage,pct)));}catch{}};
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    string r;
    try{r=Core.ResumePendingMerge(x=>{try{BeginInvoke((Action)(()=>UpdateProgress(x,-1)));}catch{}});}
    catch(Exception ex){r="No se pudo reanudar la instalacion de "+addon+": "+ex.Message+"\r\n\r\nNo afirmo que haya quedado instalado; revisa Mods instalados.";}
    BeginInvoke((Action)(()=>FinishWithBanner(r)));});}
  void ConvertClick(){
   if(converting){status.Text="Ya hay una instalacion en curso. Espera a que termine.";return;}
   if(loadBusy||!LoadDone){status.Text="Esperá a que termine la carga (o cancelala) antes de convertir.";return;}
   if(cur!=null&&cur.Category=="Vinilos"&&cur.InstallKind=="vinyl-addon"){
    string vn=addonNameBox!=null?addonNameBox.Text.Trim():"";
    if(vn.Length>0){cur.DisplayName=vn;modelLabel.Text=vn;}}
   if(cur!=null&&!replaceMode&&(cur.Category.StartsWith("Veh")||cur.InstallKind=="ped")){
    string nameErr;string okName=Core.ValidateAddonName(addonNameBox!=null?addonNameBox.Text:cur.AddonName,cur,out nameErr,false,true);
    if(okName==null){status.Text=nameErr;if(addonNameHint!=null){addonNameHint.Text=nameErr;addonNameHint.ForeColor=Color.FromArgb(220,150,120);}if(addonNameBox!=null){addonNameBox.Focus();addonNameBox.SelectAll();}return;}
    cur.AddonName=okName;RefreshFacts();}
   if(cur==null){status.Text="Primero arrastrá un mod.";return;}
   if(cur.InstallKind=="clothing-design"&&(cur.ClothingDesignPath==null||cur.ClothingDesignPath.Length==0||!File.Exists(cur.ClothingDesignPath))){
    status.Text="Primero importá tu diseño PNG. Si todavía no lo tenés, exportá la plantilla y editala con IA o a mano.";
    return;}
   if(cur.Category=="Mapas"&&cur.InstallKind=="map"){
    using(var mp=new MapPointForm(Core.MapPointOverride)){
     if(mp.ShowDialog(this)!=DialogResult.OK)return;
     Core.MapPointOverride=mp.PointText;}}
   if((cur.Game.StartsWith("GTA VI")||cur.Game.StartsWith("Paquete")||cur.InstallKind=="package"||cur.InstallKind=="layout"||cur.InstallKind=="ped"||cur.InstallKind=="map")&&!Core.RunnerReady){
    status.Text="Elegí primero la carpeta del runner.";
    ChangeRoute();
    if(!Core.RunnerReady)return;}
   string donorText=donorTextVal;var mod=cur;bool replace=replaceMode;
   string instName,instDisplay,instDetail;
   if(Core.InstalledMatch(mod,replace,donorText,out instName,out instDisplay,out instDetail)){
    using(var confirm=new ReinstallConfirmForm(mod.DisplayName,instName,instDetail,replace)){
     if(confirm.ShowDialog(this)!=DialogResult.OK){
      status.Text="Instalaci\u00f3n cancelada: no se toc\u00f3 el mod ya instalado.";
      return;}}}
   if(!replace&&(mod.Category.StartsWith("Veh")||mod.InstallKind=="ped"||mod.InstallKind=="clothing-design"))
    Core.SaveAddonName(mod,mod.AddonName);
   ShowProgress("Trabajando en "+mod.DisplayName+"…");
   Core.ProgressHook=(stage,pct)=>{try{BeginInvoke((Action)(()=>UpdateProgress(stage,pct)));}catch{}};
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    string r;
    try{r=Core.Convert(mod,donorText,x=>{
      // Logs tecnicos solo al informe: la pantalla muestra frases amenas.
      try{BeginInvoke((Action)(()=>RefreshFriendlyProgress()));}catch{}},replace);}
    catch(Exception ex){r="Error: "+ex.Message;}
    BeginInvoke((Action)(()=>FinishWithBanner(r)));});}
  string MetaValue(string dir,string key){
   try{string f=Path.Combine(dir,"focusvi-meta.txt");if(!File.Exists(f))return null;
    foreach(var line in File.ReadAllLines(f))if(line.StartsWith(key+"="))return line.Substring(key.Length+1);}catch{}
   return null;}
  string FindThumb(string dir){
   try{
    foreach(var f in Directory.GetFiles(dir,"focusvi-preview.*"))return f;
    string best=null;int bs=-9999;
    foreach(var f in Directory.GetFiles(dir,"*",SearchOption.AllDirectories)){
     if(Core.IsRealPhotoName(f)){
      int sc=f.ToLower().EndsWith(".jpg")?40:0;
      if(sc>bs){bs=sc;best=f;}}}
    return best;}catch{return null;}}
  public class InstalledEntry{
   public string Name="",Display="",Cat="Vehículos",ModeText="",Detail="",StatusText="",Dir="",ThumbPath=null;
   public string LooseDir="",MarkerDir="",PackageDir="",ManifestDir="",Source="",Donor="",Mode="",Replaces="";
   public bool HasLoose=false,HasRegistry=false,HasPackage=false,HasManifest=false,Disabled=false;
   public int Kind=0; // 0 loose activo, 1 loose desactivado, 2 en el juego, 3 paquete detectado
   public long Bytes=0;public int Files=0;public DateTime? InstalledAt=null;}

  // Miniatura generada para mods instalados sin foto: render 3D desde el modelo
  // si existe (ej. Fiat Uno .glb/.yft junto al manifiesto); si es ropa/sticker,
  // compone la textura real del paquete (frente de la prenda, o sticker grande
  // centrado sobre fondo oscuro, sin auto: el vinilo va sobre cualquier auto).
  // usable, devuelve null y la tarjeta usa el placeholder honesto.
  List<string> ThumbCandidates(InstalledEntry en){
   var files=new List<string>();
   try{if(en.ThumbPath!=null&&File.Exists(en.ThumbPath))files.Add(en.ThumbPath);}catch{}
   try{
    if(en.Dir!=null&&Directory.Exists(en.Dir)){
     var stack=new Stack<KeyValuePair<string,int>>();
     stack.Push(new KeyValuePair<string,int>(en.Dir,0));
     int visited=0;
     while(stack.Count>0&&visited<2500){
      var cur=stack.Pop();visited++;
      string dir=cur.Key;int depth=cur.Value;
      try{foreach(var f in Directory.GetFiles(dir))files.Add(f);}catch{}
      if(depth>=6)continue;
      try{foreach(var sub in Directory.GetDirectories(dir)){
        string sn=Path.GetFileName(sub).ToLower();
        if(sn.StartsWith("rollback")||sn=="node_modules"||sn==".git"||sn=="cache")continue;
        stack.Push(new KeyValuePair<string,int>(sub,depth+1));}}catch{}}}
    // Carpeta madre, solo primer nivel: ahi suelen vivir el modelo fuente
    // (fiat-uno.glb) o una preview, sin escanear rollbacks gigantes.
    try{
     string parent=en.Dir!=null?Path.GetDirectoryName(en.Dir.TrimEnd('\\')):null;
     if(parent!=null&&Directory.Exists(parent))
      foreach(var f in Directory.GetFiles(parent))if(!files.Contains(f))files.Add(f);
    }catch{}
   }catch{}
   return files;}
  Bitmap LoadBitmapFile(string path){
   try{using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read)){
     var ms=new MemoryStream();fs.CopyTo(ms);ms.Position=0;return new Bitmap(ms);}}catch{return null;}}
  bool LooksLikeNormalMap(Bitmap bmp){
   try{
    long r=0,g=0,b=0;int n=0;
    for(int y=0;y<24;y++)for(int x=0;x<24;x++){
     var c=bmp.GetPixel((int)((x+0.5)*bmp.Width/24),(int)((y+0.5)*bmp.Height/24));
     r+=c.R;g+=c.G;b+=c.B;n++;}
    r/=n;g/=n;b/=n;
    return b>175&&r>85&&r<175&&g>85&&g<175&&(b-r)>55;
   }catch{return false;}}
  Bitmap ThumbCanvas(){
   var bmp=new Bitmap(880,600);
   using(var gr=Graphics.FromImage(bmp)){
    using(var br=new LinearGradientBrush(new Rectangle(0,0,880,600),Color.FromArgb(24,22,26),Color.FromArgb(10,10,12),45f))
     gr.FillRectangle(br,0,0,880,600);}
   return bmp;}
  void DrawContain(Graphics gr,Image img,Rectangle box){
   if(img==null)return;
   float scale=Math.Min((float)box.Width/img.Width,(float)box.Height/img.Height);
   int w=Math.Max(1,(int)(img.Width*scale)),h=Math.Max(1,(int)(img.Height*scale));
   gr.InterpolationMode=InterpolationMode.HighQualityBicubic;
   gr.DrawImage(img,box.X+(box.Width-w)/2,box.Y+(box.Height-h)/2,w,h);}
  Bitmap StickerArt(string path){
   var src=LoadBitmapFile(path);if(src==null)return null;
   try{
    bool alphaVaried=false;
    for(int y=0;y<16&&!alphaVaried;y++)for(int x=0;x<16;x++)
     if(src.GetPixel((int)((x+0.5)*src.Width/16),(int)((y+0.5)*src.Height/16)).A<245)alphaVaried=true;
    Bitmap art=src;
    if(!alphaVaried){
     // Mascara blanco/color sobre negro: luminancia -> alfa.
     art=new Bitmap(src.Width,src.Height);
     for(int y=0;y<src.Height;y++)for(int x=0;x<src.Width;x++){
      var c=src.GetPixel(x,y);int a=Math.Max(c.R,Math.Max(c.G,c.B));
      art.SetPixel(x,y,Color.FromArgb(a,c.R,c.G,c.B));}
     src.Dispose();}
    // Recortar al contenido real (alfa) para que se vea grande.
    int minX=art.Width,minY=art.Height,maxX=-1,maxY=-1;
    for(int y=0;y<art.Height;y+=2)for(int x=0;x<art.Width;x+=2)
     if(art.GetPixel(x,y).A>24){if(x<minX)minX=x;if(y<minY)minY=y;if(x>maxX)maxX=x;if(y>maxY)maxY=y;}
    if(maxX>minX&&maxY>minY&&(minX>4||minY>4||maxX<art.Width-5||maxY<art.Height-5)){
     var crop=art.Clone(new Rectangle(minX,minY,maxX-minX+1,maxY-minY+1),art.PixelFormat);
     art.Dispose();return crop;}
    return art;
   }catch{try{src.Dispose();}catch{}return null;}}
  string BaseVehiclePreview(InstalledEntry en){
   try{
    string loose=Core.ModsDir.Length>0?Path.Combine(Core.ModsDir,"loose"):"";
    if(loose.Length==0||!Directory.Exists(loose))return null;
    string first=null;
    foreach(var d in Directory.GetDirectories(loose)){
     foreach(var f in Directory.GetFiles(d,"focusvi-preview.*")){
      if(first==null)first=f;
      string dn=Path.GetFileName(d).ToLower();
      string enLow=(en.Name+" "+en.Display).ToLower();
      if(enLow.Contains(dn.Split('-')[0])||dn.Contains("focus"))return f;}}
    return first;
   }catch{return null;}}

  // Renders de vehículos instalados unificados: mismo blanco/gris, misma
  // cámara frente-cenital (yaw frente+36,5°, pitch 19°, 880×600, mismo fondo)
  // que la preview del Focus, sea cual sea el color/orientación del modelo.
  Bitmap NormalizeVehicleBitmap(Bitmap src){
   if(src==null)return null;
   var bmp=new Bitmap(src.Width,src.Height);
   for(int y=0;y<src.Height;y++)for(int x=0;x<src.Width;x++){
    var c=src.GetPixel(x,y);
    int mx=Math.Max(c.R,Math.Max(c.G,c.B));
    int mn=Math.Min(c.R,Math.Min(c.G,c.B));
    // Gris por canal máximo: la pintura de cualquier color queda gris claro
    // con su sombreado; neumáticos/vidrios/fondo oscuros quedan oscuros.
    int g=mx;
    if(mx-mn>28)g=(int)Math.Round(255*Math.Pow(mx/255.0,0.82));
    if(g<0)g=0;if(g>255)g=255;
    bmp.SetPixel(x,y,Color.FromArgb(c.A,g,g,Math.Min(255,g+4)));}
   return bmp;}
  TexImg GrayTex(TexImg tex,Dictionary<TexImg,TexImg> cache){
   if(tex==null)return null;
   TexImg hit;if(cache.TryGetValue(tex,out hit))return hit;
   var rgba=new byte[tex.Rgba.Length];
   for(int i=0;i+3<tex.Rgba.Length;i+=4){
    int mx=Math.Max(tex.Rgba[i],Math.Max(tex.Rgba[i+1],tex.Rgba[i+2]));
    int mn=Math.Min(tex.Rgba[i],Math.Min(tex.Rgba[i+1],tex.Rgba[i+2]));
    int g=mx;if(mx-mn>28)g=(int)Math.Round(255*Math.Pow(mx/255.0,0.82));
    if(g>255)g=255;
    rgba[i]=(byte)g;rgba[i+1]=(byte)g;rgba[i+2]=(byte)Math.Min(255,g+4);rgba[i+3]=tex.Rgba[i+3];}
   var gray=new TexImg{Name=tex.Name,W=tex.W,H=tex.H,Rgba=rgba};
   cache[tex]=gray;return gray;}
  bool IsPaintTri(Tri t){
   string m=(t.MatName??"").ToLower();
   if(m.Contains("paint")||m.Contains("carpaint")||m.Contains("primary")||m.Contains("bodywork")||m.Contains("skin"))return true;
   // Pintura sin nombre claro: tinte saturado que no sea luz/vidrio/interior/etc.
   string all=m+" "+(t.PartName??"").ToLower();
   foreach(var bad in new[]{"light","glass","window","windshield","tire","tyre","rim","wheel","interior","plastic","chrome","seat","dash","panel","carpet","leather","engine","motor"})
    if(all.Contains(bad))return false;
   float mx=Math.Max(t.TintR,Math.Max(t.TintG,t.TintB));
   float mn=Math.Min(t.TintR,Math.Min(t.TintG,t.TintB));
   return !t.Transparent&&mx-mn>0.18f&&mx>0.15f;}
  float VehicleFrontYaw(List<Tri> tris){
   float minX=float.MaxValue,maxX=float.MinValue,minY=float.MaxValue,maxY=float.MinValue,minZ=float.MaxValue,maxZ=float.MinValue;
   foreach(var t in tris)foreach(var v in new[]{t.A,t.B,t.C}){
    if(v.X<minX)minX=v.X;if(v.X>maxX)maxX=v.X;
    if(v.Y<minY)minY=v.Y;if(v.Y>maxY)maxY=v.Y;
    if(v.Z<minZ)minZ=v.Z;if(v.Z>maxZ)maxZ=v.Z;}
   float sizeX=maxX-minX,sizeY=maxY-minY,sizeZ=maxZ-minZ;
   bool axisY=sizeY>=sizeX;
   float length=axisY?sizeY:sizeX;if(length<=0)return 36.5f;
   Func<Tri,float> coord=t=>axisY?(t.A.Y+t.B.Y+t.C.Y)/3f:(t.A.X+t.B.X+t.C.X)/3f;
   string[] frontKeys={"headlight","headlamp","farol","optica","hood","bonnet","front","wheellf","wheelrf","wheel_lf","wheel_rf","wheel_fl","wheel_fr","doorlf","doorr f","door_lf","door_rf","bumper_f","f_bumper"};
   string[] rearKeys={"taillight","tail_light","brakelight","lanterna","trunk","boot","rear","wheellr","wheelrr","wheel_lr","wheel_rr","wheel_rl","wheel_rr","exhaust","reversing","platelight","bumper_r","r_bumper"};
   double fSum=0,rSum=0;int fN=0,rN=0;
   foreach(var t in tris){
    string all=((t.MatName??"")+" "+(t.PartName??"")).ToLower().Replace(" ","");
    bool isF=false,isR=false;
    foreach(var k in frontKeys)if(all.Contains(k.Replace(" ","")))isF=true;
    foreach(var k in rearKeys)if(all.Contains(k.Replace(" ","")))isR=true;
    if(isF&&!isR){fSum+=coord(t);fN++;}
    else if(isR&&!isF){rSum+=coord(t);rN++;}}
   float frontSign=0;
   if(fN>0&&rN>0&&Math.Abs(fSum/fN-rSum/rN)>length*0.15f)
    frontSign=fSum/fN>rSum/rN?1f:-1f;
   if(frontSign==0){
    // Sin nombres útiles: el techo/cabina deja más hueco hacia el frente
    // (capó) que hacia atrás (baúl/portón) en casi todo auto.
    float zTop=minZ+sizeZ*0.70f;
    float topMin=float.MaxValue,topMax=float.MinValue;int topN=0;
    foreach(var t in tris){
     float cz=(t.A.Z+t.B.Z+t.C.Z)/3f;if(cz<zTop)continue;
     float c=coord(t);topN++;
     if(c<topMin)topMin=c;if(c>topMax)topMax=c;}
    float bodyMin=axisY?minY:minX,bodyMax=axisY?maxY:maxX;
    if(topN>20){
     float gapMin=topMin-bodyMin,gapMax=bodyMax-topMax;
     if(Math.Abs(gapMax-gapMin)>length*0.08f)frontSign=gapMax>gapMin?1f:-1f;}}
   if(frontSign==0)frontSign=1f;
   float fx=axisY?0:frontSign,fy=axisY?frontSign:0;
   float phi=(float)(Math.Atan2(fx,fy)*180/Math.PI);
   return phi+36.5f;}

  void SmoothPaintNormals(List<Tri> tris){
   // Normales facetadas/ruidosas en algunos modelos (frente del Uno):
   // promediar por posición entre triángulos de pintura para un render liso.
   var acc=new Dictionary<string,float[]>();
   Func<Vert,string> key=v=>Math.Round(v.X*200)+","+Math.Round(v.Y*200)+","+Math.Round(v.Z*200);
   foreach(var t in tris){
    if(!IsPaintTri(t))continue;
    float ux=t.B.X-t.A.X,uy=t.B.Y-t.A.Y,uz=t.B.Z-t.A.Z;
    float vx=t.C.X-t.A.X,vy=t.C.Y-t.A.Y,vz=t.C.Z-t.A.Z;
    float nx=uy*vz-uz*vy,ny=uz*vx-ux*vz,nz=ux*vy-uy*vx;
    foreach(var v in new[]{t.A,t.B,t.C}){
     string k=key(v);float[] a;
     if(!acc.TryGetValue(k,out a)){a=new float[3];acc[k]=a;}
     a[0]+=nx;a[1]+=ny;a[2]+=nz;}}
   foreach(var t in tris){
    if(!IsPaintTri(t))continue;
    var vs=new[]{t.A,t.B,t.C};
    for(int i=0;i<3;i++){
     float[] a;if(!acc.TryGetValue(key(vs[i]),out a))continue;
     float len=(float)Math.Sqrt(a[0]*a[0]+a[1]*a[1]+a[2]*a[2]);if(len<=0)continue;
     float nx=a[0]/len,ny=a[1]/len,nz=a[2]/len;
     if(nx*vs[i].Nx+ny*vs[i].Ny+nz*vs[i].Nz<0){nx=-nx;ny=-ny;nz=-nz;}
     vs[i].Nx=nx;vs[i].Ny=ny;vs[i].Nz=nz;}
    t.A=vs[0];t.B=vs[1];t.C=vs[2];}}

  List<Tri> DedupeTris(List<Tri> tris){
   // Algunos modelos traen la misma geometría duplicada (capó/llantas del
   // Uno): coplanares, hacen z-fighting y el render sale con ruido.
   var seen=new HashSet<string>();var outTris=new List<Tri>(tris.Count);
   foreach(var t in tris){
    var pts=new List<string>();
    foreach(var v in new[]{t.A,t.B,t.C})
     pts.Add(Math.Round(v.X*1000)+","+Math.Round(v.Y*1000)+","+Math.Round(v.Z*1000));
    pts.Sort();
    string k=string.Join(";",pts.ToArray())+(t.Transparent?"|t":"|o");
    if(seen.Add(k))outTris.Add(t);}
   return outTris;}
  Bitmap RenderUniformVehicleThumb(ModInfo mi){
   try{
    var tris=Core.LoadTris(mi);
    if(tris==null||tris.Count==0)return null;
    var grayCache=new Dictionary<TexImg,TexImg>();
    foreach(var t in tris){
     string mn=(t.MatName??"").ToLower();
     if(IsPaintTri(t)){
      // Pintura limpia blanco/gris, sin textura: algunas traen ruido/dirt
      // como diffuse y el render unificado debe verse liso como el Focus.
      t.TintR=0.80f;t.TintG=0.82f;t.TintB=0.85f;t.Tex=null;
      t.Spec=0.25f;}
     else if(mn.Contains("headlight")||mn.Contains("headlamp")||mn.Contains("farol")){
      t.TintR=0.85f;t.TintG=0.87f;t.TintB=0.90f;t.Tex=null;}}
    tris=DedupeTris(tris);
    float yaw=VehicleFrontYaw(tris);
    // Supersample 2x + reducción: bordes y especular suaves, sin ruido.
    using(var rendered=Preview3D.RenderTris(tris,1760,1200,yaw,19f,1f,false,0))
    using(var norm=NormalizeVehicleBitmap(rendered)){
     var bmp=new Bitmap(880,600);
     using(var gr=Graphics.FromImage(bmp)){
      gr.InterpolationMode=InterpolationMode.HighQualityBicubic;
      gr.DrawImage(norm,0,0,880,600);}
     return bmp;}
   }catch{return null;}}
  string GenerateInstalledThumb(InstalledEntry en){
   try{
    var candidates=ThumbCandidates(en);
    if(candidates.Count==0)return null;
    long stamp=0;int relevant=0;
    foreach(var f in candidates){
     string lf=f.ToLower();
     if(lf.EndsWith(".glb")||lf.EndsWith(".gltf")||lf.EndsWith(".obj")||lf.EndsWith(".dae")||lf.EndsWith(".fbx")||lf.EndsWith(".kn5")||lf.EndsWith(".yft")||lf.EndsWith(".ydr")||lf.EndsWith(".wft")||lf.EndsWith(".dff")||lf.EndsWith(".png")||lf.EndsWith(".jpg")||lf.EndsWith(".jpeg")){
      relevant++;try{var fi=new FileInfo(f);stamp+=fi.Length+fi.LastWriteTimeUtc.Ticks%1000000007;}catch{}}}
    if(relevant==0)return null;
    string thumbDir=Path.Combine(Core.AppRoot,"installed-thumbs");
    Directory.CreateDirectory(thumbDir);
    string thumbVer=en.Cat=="Vehículos"?"thumb-v8-uniform-front-dedupe":"thumb-v3-vinyl";
    string cache=Path.Combine(thumbDir,Core.Sanitize(en.Name)+"-"+Math.Abs((en.Dir+"|"+en.Name+"|"+relevant+"|"+stamp+"|"+thumbVer).GetHashCode())+".png");
    if(File.Exists(cache))return cache;
    // 1) Render 3D desde el modelo del mod instalado.
    string[] modelExts={".glb",".gltf",".obj",".dae",".fbx",".kn5",".yft",".ydr",".wft",".dff"};
    string bestModel=null;int bestModelScore=-9999;
    foreach(var f in candidates){
     string lf=f.ToLower();string fn=Path.GetFileNameWithoutExtension(lf);
     if(fn.Contains("collider")||fn.Contains("_lod")||fn.EndsWith("_hi"))continue;
     int extScore=-1;
     for(int i=0;i<modelExts.Length;i++)if(lf.EndsWith(modelExts[i]))extScore=(modelExts.Length-i)*100;
     if(extScore<0)continue;
     int sc=extScore;
     try{sc+=(int)Math.Min(60,new FileInfo(f).Length/200000);}catch{}
     if(sc>bestModelScore){bestModelScore=sc;bestModel=f;}}
    if(bestModel!=null){
     var mi=new ModInfo{Source=bestModel,Model=Core.Sanitize(en.Name),DisplayName=en.Display,ModelFile=bestModel,Category=en.Cat};
     string modelDir=Path.GetDirectoryName(bestModel);
     foreach(var f in candidates){
      string lf=f.ToLower();
      if(Path.GetDirectoryName(f)==modelDir&&(lf.EndsWith(".ytd")||lf.EndsWith(".txd")||lf.EndsWith(".wtd")||lf.EndsWith(".dds")))
       mi.TextureFiles.Add(f);}
     Bitmap rendered=null;
     if(en.Cat=="Vehículos")rendered=RenderUniformVehicleThumb(mi);
     if(rendered==null){long ms;bool hit;string info;rendered=Core.GetPreview3D(mi,out ms,out hit,out info);
      if(rendered!=null&&en.Cat=="Vehículos"){var norm=NormalizeVehicleBitmap(rendered);rendered.Dispose();rendered=norm;}}
     if(rendered!=null){try{rendered.Save(cache,ImageFormat.Png);}catch{}rendered.Dispose();if(File.Exists(cache))return cache;}}
    // 1b) Vehículo sin modelo legible (loose .zft): normalizar su preview
    // existente al mismo blanco/gris para que todas las tarjetas coincidan.
    if(en.Cat=="Vehículos"&&en.ThumbPath!=null&&File.Exists(en.ThumbPath)){
     using(var src=LoadBitmapFile(en.ThumbPath))
     if(src!=null)using(var norm=NormalizeVehicleBitmap(src)){
      try{norm.Save(cache,ImageFormat.Png);}catch{}
      if(File.Exists(cache))return cache;}}
    // 2) Textura real del paquete: ropa o sticker.
    string bestImg=null;int bestImgScore=-9999;
    foreach(var f in candidates){
     string lf=f.ToLower();
     if(!(lf.EndsWith(".png")||lf.EndsWith(".jpg")||lf.EndsWith(".jpeg")))continue;
     if(lf.Contains("focusvi-preview")||lf.Contains("logo")||lf.Contains("icon"))continue;
     int sc=0;
     if(lf.Contains("\\data\\ttdb\\"))sc+=140;
     if(lf.Contains("preview")||lf.Contains("screenshot")||lf.Contains("photo")||lf.Contains("foto"))sc+=90;
     if(lf.Contains("vcs-sources"))sc-=90;
     try{sc+=(int)Math.Min(80,new FileInfo(f).Length/60000);}catch{}
     if(sc>bestImgScore){bestImgScore=sc;bestImg=f;}}
    if(bestImg==null)return null;
    // Elegir la mejor que no sea normal map (probar en orden de puntaje).
    var imgCandidates=new List<string>();
    foreach(var f in candidates){
     string lf=f.ToLower();
     if((lf.EndsWith(".png")||lf.EndsWith(".jpg")||lf.EndsWith(".jpeg"))&&!lf.Contains("focusvi-preview")&&!lf.Contains("logo")&&!lf.Contains("icon"))imgCandidates.Add(f);}
    imgCandidates.Sort((a,b)=>{
     Func<string,int> score=x=>{string lx=x.ToLower();int s2=0;
      if(lx.Contains("\\data\\ttdb\\"))s2+=140;
      if(lx.Contains("preview")||lx.Contains("screenshot"))s2+=90;
      if(lx.Contains("vcs-sources"))s2-=90;
      try{s2+=(int)Math.Min(80,new FileInfo(x).Length/60000);}catch{}return s2;};
     return score(b).CompareTo(score(a));});
    Bitmap chosen=null;string chosenPath=null;
    foreach(var f in imgCandidates){
     var bmp=LoadBitmapFile(f);if(bmp==null)continue;
     if(LooksLikeNormalMap(bmp)){bmp.Dispose();continue;}
     chosen=bmp;chosenPath=f;break;}
    if(chosen==null)return null;
    using(var canvas=ThumbCanvas())
    using(var gr=Graphics.FromImage(canvas)){
     gr.SmoothingMode=SmoothingMode.AntiAlias;
     string chosenLow=chosenPath.ToLower();
     bool isSticker=en.Cat!="Ropa"&&(chosenLow.Contains("\\data\\ttdb\\")||chosenLow.Contains("sticker")||chosenLow.Contains("vinyl"));
     if(en.Cat=="Ropa"&&chosen.Width>=512&&Math.Abs(chosen.Width-chosen.Height)<chosen.Width/4){
      // UV de prenda: frente en el panel inferior izquierdo.
      var front=new Rectangle((int)(chosen.Width*0.01),(int)(chosen.Height*0.375),(int)(chosen.Width*0.48),(int)(chosen.Height*0.59));
      using(var crop=chosen.Clone(front,chosen.PixelFormat))
       DrawContain(gr,crop,new Rectangle(190,25,500,550));
     }else if(isSticker){
      // Vinilo/sticker: va sobre cualquier auto, sin auto en la preview.
      // Solo el arte real del sticker, grande y centrado sobre fondo oscuro.
      var art=StickerArt(chosenPath);
      if(art!=null){DrawContain(gr,art,new Rectangle(40,30,800,540));art.Dispose();}
      else DrawContain(gr,chosen,new Rectangle(40,30,800,540));
     }else{
      DrawContain(gr,chosen,new Rectangle(35,35,810,530));}
     if(en.Cat=="Vehículos"){using(var norm=NormalizeVehicleBitmap(canvas))norm.Save(cache,ImageFormat.Png);}
     else canvas.Save(cache,ImageFormat.Png);}
    chosen.Dispose();
    return File.Exists(cache)?cache:null;
   }catch{return null;}}
  static string PrettifyName(string n){
   string[] parts=(n??"").Replace("_","-").Split(new char[]{'-'},StringSplitOptions.RemoveEmptyEntries);
   for(int i=0;i<parts.Length;i++){
    string w=parts[i];
    bool digit=false;foreach(char c in w)if(char.IsDigit(c))digit=true;
    parts[i]=digit?w.ToUpper():char.ToUpper(w[0])+w.Substring(1);}
   string r=string.Join(" ",parts);
   return r.Length>0?r:n;}
  static string CategoryFromFiles(List<string> files){
   foreach(var f in files){string l=f.ToLower().Replace('\\','/');
    if(l.Contains("decorations")||l.Contains("/peds/")||l.Contains("clothing")||l.EndsWith(".ydd")||l.EndsWith(".ymt"))return "Ropa";}
   bool hasModel=false;
   foreach(var f in files){string l=f.ToLower();
    if(l.EndsWith(".zft")||l.EndsWith(".yft")||l.EndsWith(".ydr")||l.EndsWith(".glb")||l.EndsWith(".dff")||l.EndsWith(".wft")||l.EndsWith(".kn5"))hasModel=true;}
   if(!hasModel)foreach(var f in files){string l=f.ToLower();
    if(l.Contains("ttdb")||l.Contains("sticker")||l.Contains("vinyl")||l.Contains("vinilo")||l.Contains("decal")||l.Contains("livery"))return "Vinilos";}
   foreach(var f in files){string l=f.ToLower().Replace('\\','/');
    if(l.Contains("zmap")||l.EndsWith(".ymap")||l.EndsWith(".ytyp"))return "Mapas";}
   foreach(var f in files){string l=f.ToLower();
    if(l.Contains("vehicles")||l.EndsWith(".zft"))return "Vehículos";}
   foreach(var f in files){string l=f.ToLower().Replace('\\','/');
    if(l.Contains("/maps/")||l.Contains("levels/"))return "Mapas";}
   foreach(var f in files){string l=f.ToLower();
    if(l.Contains("map"))return "Mapas";}
   return "Otros";}
  static bool IsTestPathOrName(string path,string name){
   string n=(name??"").ToLower();
   if(n.Contains("test"))return true;
   if(path==null)return false;
   foreach(var seg in path.ToLower().Split(new char[]{'\\','/'},StringSplitOptions.RemoveEmptyEntries))
    if(seg.StartsWith("test-")||seg.StartsWith("test_")||seg.Contains("-test")||seg.Contains("_test")||seg=="tests"||seg=="test")return true;
   return false;}
  static List<string> JsonFiles(string json,int from){
   var list=new List<string>();
   int fi=json.IndexOf("\"files\"",from);if(fi<0)return list;
   int a=json.IndexOf('[',fi),b=json.IndexOf(']',a);if(a<0||b<0)return list;
   foreach(Match m in Regex.Matches(json.Substring(a,b-a),"\"([^\"]+)\""))list.Add(m.Groups[1].Value);
   return list;}
  static string ArchivesOf(List<string> files){
   var seen=new List<string>();
   foreach(var f in files){string top=f.Split('/')[0];
    if(top.EndsWith(".rpf")&&!seen.Contains(top))seen.Add(top);foreach(var seg in f.Split('/'))if(seg.EndsWith(".ttpf")&&!seen.Contains(seg))seen.Add(seg);}
   if(seen.Count==0)return "";
   return seen[0]+(seen.Count>1?" +"+(seen.Count-1):"");}
  static List<InstalledEntry> manifestCache=null;static DateTime manifestCacheAt=DateTime.MinValue;
  List<InstalledEntry> ScanManifests(HashSet<string> known){
   // Manifiestos vicerpf-mod.json: paquetes en el runner y, con límite, en Documentos.
   // Es evidencia de un paquete instalado fuera de Focus VI; se muestra como tal, sin interruptor.
   if(manifestCache!=null&&(DateTime.Now-manifestCacheAt).TotalSeconds<60)return manifestCache;
   var result=new List<InstalledEntry>();
   var roots=new List<string>();
   try{if(Core.ModsDir.Length>0)roots.Add(Core.ModsDir);}catch{}
   try{roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));}catch{}
   foreach(string root in roots){
    if(!Directory.Exists(root))continue;
    var stack=new Stack<KeyValuePair<string,int>>();
    stack.Push(new KeyValuePair<string,int>(root,0));
    int visited=0;
    while(stack.Count>0&&visited<4000){
     var cur2=stack.Pop();visited++;
     string dir=cur2.Key;int depth=cur2.Value;
     string mf=Path.Combine(dir,"vicerpf-mod.json");
     if(File.Exists(mf)){
      try{
       string json=File.ReadAllText(mf);
       var nm=Regex.Match(json,"\"name\"\\s*:\\s*\"([^\"]+)\"");
       if(nm.Success){
        string name=nm.Groups[1].Value;
        string key=Regex.Replace(name.ToLower(),"[^a-z0-9]","");
        var files=JsonFiles(json,0);
        bool targetsGame=false;
        foreach(var f in files){string lf=f.ToLower();if(lf.StartsWith("levels.rpf/")||lf.StartsWith("packs.rpf/")||lf.StartsWith("data.rpf/")||lf.StartsWith("data/")||lf.StartsWith("pack/")||lf.Contains(".rpf/")||lf.Contains(".ttpf/"))targetsGame=true;}
        if(targetsGame&&!known.Contains(key)&&!IsTestPathOrName(dir,name)){
         known.Add(key);
         string arch=ArchivesOf(files);
         result.Add(new InstalledEntry{Name=name,Display=PrettifyName(name),Cat=CategoryFromFiles(files),InstalledAt=PathInstalledAt(mf),
          ModeText="Fuera de Focus VI",Kind=3,Dir=dir,Files=files.Count,
          Detail=files.Count+" archivos"+(arch.Length>0?"  ·  "+arch:"")+"  ·  según su manifiesto",
          StatusText="En el juego"});}}
      }catch{}}
     if(depth>=3)continue;
     try{foreach(var sub in Directory.GetDirectories(dir)){
       string sn=Path.GetFileName(sub).ToLower();
       if(sn=="node_modules"||sn==".git"||sn=="cache"||sn=="menyooStuff".ToLower()||sn=="carswap")continue;
       if(sn.StartsWith("test-")||sn.StartsWith("test_")||sn.Contains("-test")||sn.Contains("_test")||sn=="tests"||sn=="test")continue;
       stack.Push(new KeyValuePair<string,int>(sub,depth+1));}}catch{}}}
   manifestCache=result;manifestCacheAt=DateTime.Now;
   return result;}
  DateTime? MetaInstalledAt(string dir){
   try{string v=MetaValue(dir,"installedat");
    DateTime dt;if(v!=null&&DateTime.TryParse(v,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out dt))return dt;}catch{}
   return null;}
  DateTime? PathInstalledAt(string path){
   try{
    if(path==null||path.Length==0)return null;
    if(File.Exists(path))return File.GetLastWriteTime(path);
    if(Directory.Exists(path)){
     string meta=Path.Combine(path,"focusvi-meta.txt");
     if(File.Exists(meta))return File.GetLastWriteTime(meta);
     string man=Path.Combine(path,"vicerpf-mod.json");
     if(File.Exists(man))return File.GetLastWriteTime(man);
     return Directory.GetLastWriteTime(path);}}catch{}
   return null;}
  DateTime? LatestDate(params DateTime?[] dates){
   DateTime? best=null;
   foreach(var d in dates)if(d.HasValue&&(!best.HasValue||d.Value>best.Value))best=d;
   return best;}
  public List<InstalledEntry> CollectInstalledForTest(){return CollectInstalled();}
  List<InstalledEntry> CollectInstalled(){
   var list=new List<InstalledEntry>();
   var known=new HashSet<string>();
   // 1) Loose: con o sin meta de Focus VI. Estos sí tienen interruptor.
   string root=Core.ModsDir.Length>0?Path.Combine(Core.ModsDir,"loose"):"";
   string[] dirs=root.Length>0&&Directory.Exists(root)?Directory.GetDirectories(root):new string[0];
   foreach(var d in dirs){
    bool disabled=d.EndsWith(".disabled");
    string name=Path.GetFileName(disabled?d.Substring(0,d.Length-9):d);
    known.Add(Regex.Replace(name.ToLower(),"[^a-z0-9]",""));
    var files=new List<string>();long bytes=0;
    try{foreach(var f in Directory.GetFiles(d,"*",SearchOption.AllDirectories)){files.Add(f);bytes+=new FileInfo(f).Length;}}catch{}
    string display=MetaValue(d,"name")??PrettifyName(name);
    string cat=CategoryFromFiles(files)=="Vinilos"?"Vinilos":(MetaValue(d,"category")??CategoryFromFiles(files));
    string modeMeta=MetaValue(d,"mode")??(name.StartsWith("reemplazo_")?"reemplazo":"addon");
    string replacesMeta=MetaValue(d,"replaces")??(name.StartsWith("reemplazo_")?name.Substring(10):"");
    string gameMeta=MetaValue(d,"game")??"";
    int gp=gameMeta.IndexOf('(');if(gp>0)gameMeta=gameMeta.Substring(0,gp).Trim();
    DateTime? looseDate=MetaInstalledAt(d);
    if(!looseDate.HasValue){
     foreach(var f in files){try{DateTime wt=File.GetLastWriteTime(f);if(!looseDate.HasValue||wt>looseDate.Value)looseDate=wt;}catch{}}}
    list.Add(new InstalledEntry{Name=name,Display=display,Cat=cat,Dir=d,Bytes=bytes,Files=files.Count,InstalledAt=looseDate,
     Kind=disabled?1:0,ThumbPath=FindThumb(d),
     ModeText=(modeMeta=="reemplazo"&&replacesMeta.Length>0?"Reemplaza "+replacesMeta:"Addon")+" · loose"+(gameMeta.Length>0?" · "+gameMeta:""),
     Detail=(bytes/1048576.0).ToString("0.0")+" MB  ·  "+files.Count+" archivos  ·  "+name,
     StatusText=disabled?"Desactivado":"Activo"});}
   // 2) Registro vicerpf: mods desplegados dentro de los archivos del juego. Sin interruptor.
   try{
    string reg=Core.ModsDir.Length>0?Path.Combine(Core.ModsDir,"vicerpf","mods.json"):"";
    if(reg.Length>0&&File.Exists(reg)){
     string json=File.ReadAllText(reg);
     int modsAt=json.IndexOf("\"mods\"");
     if(modsAt>=0){
      string tail=json.Substring(modsAt);
      foreach(string block in Regex.Split(tail,"\"author\"")){
       var nm=Regex.Match(block,"\"name\"\\s*:\\s*\"([^\"]+)\"");
       if(!nm.Success)continue;
       string name=nm.Groups[1].Value;
       var files=JsonFiles(block,0);
       if(files.Count==0)continue;
       if(IsTestPathOrName(null,name))continue;
       bool exactLoose=false;
       foreach(var e in list)if(e.Kind<=1&&e.Name.Equals(name,StringComparison.OrdinalIgnoreCase))exactLoose=true;
       known.Add(Regex.Replace(name.ToLower(),"[^a-z0-9]",""));
       if(exactLoose)continue;
       string arch=ArchivesOf(files);
       string marker=Path.Combine(Core.ModsDir,"vicerpf","focusvi-meta",name);
       string markerCat=Directory.Exists(marker)?MetaValue(marker,"category"):null;
       string markerName=Directory.Exists(marker)?MetaValue(marker,"name"):null;
       string thumb=Directory.Exists(marker)?FindThumb(marker):null;
       if(thumb==null)foreach(var e in list)if(e.ThumbPath!=null&&name.ToLower().Contains(e.Name.Replace("-","").ToLower().Substring(0,Math.Min(5,e.Name.Length))))thumb=e.ThumbPath;
       DateTime? regDate=LatestDate(MetaInstalledAt(marker),
        PathInstalledAt(marker),
        PathInstalledAt(Path.Combine(Core.ModsDir,"vicerpf","packages",name,"vicerpf-mod.json")));
       list.Add(new InstalledEntry{Name=name,Display=markerName??PrettifyName(name),Cat=markerCat??CategoryFromFiles(files),InstalledAt=regDate,
        Dir=Directory.Exists(marker)?marker:Path.Combine(Core.ModsDir,"vicerpf","packages",name),Files=files.Count,Kind=2,ThumbPath=thumb,
        ModeText="En los archivos del juego",
        Detail=files.Count+" archivos"+(arch.Length>0?"  \u00b7  "+arch:""),
        StatusText="En el juego"});}}}
   }catch{}
   // 3) Manifiestos fuera del registro (ej. fiatuno instalado directo en levels/packs).
   try{foreach(var e in ScanManifests(known)){
     string k=Regex.Replace(e.Name.ToLower(),"[^a-z0-9]","");
     bool dup=false;foreach(var x in list)if(Regex.Replace(x.Name.ToLower(),"[^a-z0-9]","")==k)dup=true;
     if(!dup&&!IsTestPathOrName(e.Dir,e.Name))list.Add(e);}}catch{}
   // Fusion de componentes: un addon puede ser loose + registro + paquete a
   // la vez. La tarjeta debe saberlo para borrar/reinstalar completo.
   foreach(var e in list){
    string looseActive=Path.Combine(Core.ModsDir,"loose",e.Name);
    string looseDisabled=looseActive+".disabled";
    e.LooseDir=Directory.Exists(looseActive)?looseActive:Directory.Exists(looseDisabled)?looseDisabled:(e.Kind<=1?e.Dir:"");
    e.HasLoose=e.LooseDir.Length>0&&Directory.Exists(e.LooseDir);
    e.Disabled=e.HasLoose&&e.LooseDir.EndsWith(".disabled");
    e.MarkerDir=Path.Combine(Core.ModsDir,"vicerpf","focusvi-meta",e.Name);
    if(!Directory.Exists(e.MarkerDir))e.MarkerDir="";
    e.PackageDir=Path.Combine(Core.ModsDir,"vicerpf","packages",e.Name);
    e.HasPackage=Directory.Exists(e.PackageDir)&&File.Exists(Path.Combine(e.PackageDir,"vicerpf-mod.json"));
    if(!e.HasPackage)e.PackageDir="";
    e.HasRegistry=Core.RegistryHas(e.Name);
    e.HasManifest=e.Kind==3;
    if(e.HasManifest)e.ManifestDir=e.Dir;
    foreach(string md in new[]{e.LooseDir,e.MarkerDir,e.PackageDir}){
     if(md==null||md.Length==0||!Directory.Exists(md))continue;
     if(e.Source.Length==0)e.Source=MetaValue(md,"source")??"";
     if(e.Donor.Length==0)e.Donor=MetaValue(md,"donor")??"";
     if(e.Mode.Length==0)e.Mode=MetaValue(md,"mode")??"";
     if(e.Replaces.Length==0)e.Replaces=MetaValue(md,"replaces")??"";}
    if(!e.InstalledAt.HasValue)
     e.InstalledAt=LatestDate(MetaInstalledAt(e.LooseDir),MetaInstalledAt(e.MarkerDir),
      PathInstalledAt(e.MarkerDir),
      e.PackageDir.Length>0?PathInstalledAt(Path.Combine(e.PackageDir,"vicerpf-mod.json")):null,
      e.ManifestDir.Length>0?PathInstalledAt(Path.Combine(e.ManifestDir,"vicerpf-mod.json")):null,
      PathInstalledAt(e.Dir));
    if(e.HasRegistry&&e.Kind<=1){
     // El estado ya dice "en el juego"; repetirlo en el modo cortaba el texto.
     e.StatusText=e.Disabled?"Desactivado · en el juego":"Activo · en el juego";}}
   // Nombres personalizados por el usuario (Cambiar nombre en la tarjeta).
   var nameOverrides=LoadInstalledNames();
   foreach(var e in list){string ov;if(nameOverrides.TryGetValue(e.Name,out ov)&&ov.Length>0)e.Display=ov;}
   // Miniatura generada (render/textura real) para los que no traen foto.
   foreach(var e in list)if(e.ThumbPath==null||e.Cat=="Vehículos"){
    try{string gen=GenerateInstalledThumb(e);if(gen!=null)e.ThumbPath=gen;}catch{}}
   return list;}
  Dictionary<string,string> LoadInstalledNames(){
   var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   try{string f=Path.Combine(Core.AppRoot,"installed-names.txt");
    if(File.Exists(f))foreach(var line in File.ReadAllLines(f)){
     int eq=line.IndexOf('=');if(eq>0)map[line.Substring(0,eq).Trim()]=line.Substring(eq+1).Trim();}}catch{}
   return map;}
  void RenameInstalled(InstalledEntry entry){
   if(entry==null)return;
   using(var form=new RenameModForm(entry.Display,entry.Name)){
    if(form.ShowDialog(this)!=DialogResult.OK)return;
    string newName=(form.NewName??"").Trim();
    if(newName.Length==0||newName==entry.Display)return;
    try{
     var map=LoadInstalledNames();map[entry.Name]=newName;
     Directory.CreateDirectory(Core.AppRoot);
     var lines=new List<string>();
     foreach(var kv in map)lines.Add(kv.Key+"="+kv.Value);
     File.WriteAllLines(Path.Combine(Core.AppRoot,"installed-names.txt"),lines.ToArray(),Encoding.UTF8);
     status.Text=I18n.T("Nombre cambiado a ")+newName;
    }catch(Exception ex){status.Text=I18n.T("No se pudo cambiar el nombre: ")+ex.Message;return;}
    RefreshInstalled();}}
  void RefreshInstalled(){
   if(installedFlow==null)return;
   installedFlow.Controls.Clear();
   var entries=CollectInstalled();
   installedCount.Text=entries.Count+(entries.Count==1?" mod":" mods");installedTotal=entries.Count;if(navInstalled!=null)navInstalled.Invalidate();
   int activeCount=0,disabledCount=0,inGameCount=0;
   foreach(var e in entries){if(e.Kind==1)disabledCount++;else activeCount++;if(e.Kind>=2)inGameCount++;}
   if(installedSummary!=null)installedSummary.Text=entries.Count==0?"Todavía no hay mods instalados en este runner."
    :activeCount+" activo"+(activeCount==1?"":"s")+"  ·  "+disabledCount+" desactivado"+(disabledCount==1?"":"s")
     +(inGameCount>0?"  ·  "+inGameCount+" en el juego sin interruptor":"")+"  ·  "+Core.RunnerName;
   string filter=searchBox!=null?searchBox.Text.Trim().ToLower():"";
   entries.Sort((a,b)=>{
    DateTime av=a.InstalledAt.HasValue?a.InstalledAt.Value:DateTime.MinValue;
    DateTime bv=b.InstalledAt.HasValue?b.InstalledAt.Value:DateTime.MinValue;
    int cmp=installedDateSort=="Antiguos"?av.CompareTo(bv):bv.CompareTo(av);
    return cmp!=0?cmp:string.Compare(a.Display,b.Display,StringComparison.OrdinalIgnoreCase);});
   DateTime today=DateTime.Today;
   int shown=0;
   foreach(var en in entries){
    if(installedCategory!="Todos"&&en.Cat!=installedCategory)continue;
    if(installedDateFilter!="Todas"){
     if(!en.InstalledAt.HasValue)continue;
     DateTime d=en.InstalledAt.Value.Date;
     if(installedDateFilter=="Hoy"&&d!=today)continue;
     if(installedDateFilter=="Esta semana"&&d<today.AddDays(-6))continue;
     if(installedDateFilter=="Este mes"&&d<new DateTime(today.Year,today.Month,1))continue;}
    if(filter.Length>0&&en.Display.ToLower().IndexOf(filter)<0&&en.Name.ToLower().IndexOf(filter)<0)continue;
    shown++;
    bool disabled=en.Kind==1;
    Image thumbImg=en.ThumbPath!=null?LoadImageFile(en.ThumbPath):null;
    // Tarjeta mas alta y miniatura mas angosta: antes el nombre se cortaba
    // ("Chevrolet Corsa 19...") y el estado se pisaba con los botones
    // ("Activo · en e... einstalar"). Ahora cada texto tiene su renglon y
    // los botones van en una fila propia abajo.
    var cardP=new RoundedPanel{Width=472,Height=176,FillColor=disabled?Color.FromArgb(17,16,19):card2,BorderColor=disabled?Color.FromArgb(48,44,38):goldDark,Radius=16,BackColor=card,Margin=new Padding(0,0,14,14)};
    installedFlow.Controls.Add(cardP);
    int tx=152;
    if(thumbImg==null)thumbImg=Embedded("logo.png");
    if(thumbImg!=null){
     var thumbFrame=new RoundedPanel{Left=12,Top=12,Width=128,Height=152,FillColor=Color.FromArgb(14,14,17),BorderColor=Color.FromArgb(70,58,32),Radius=12,BackColor=card2};
     cardP.Controls.Add(thumbFrame);
     var thumb=new PictureBox{Left=4,Top=4,Width=120,Height=144,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(14,14,17),Image=thumbImg};
     thumbFrame.Controls.Add(thumb);tx=152;}
    var nameL=L(en.Display,tx,14,472-tx-72,28,13.5f,disabled?mut:txt,FontStyle.Bold,cardP);nameL.AutoEllipsis=true;
    nameL.AccessibleDescription="__notranslate__";
    var modeL=L(en.Cat+"  ·  "+en.ModeText,tx,44,472-tx-44,22,10f,gold,FontStyle.Bold,cardP);modeL.AutoEllipsis=true;
    var detL=L(en.Detail,tx,68,472-tx-44,22,10f,mut,FontStyle.Regular,cardP);detL.AutoEllipsis=true;
    Color dotColor=en.Kind==1?Color.FromArgb(110,100,84):en.Kind>=2?Color.FromArgb(226,196,116):Color.FromArgb(140,210,130);
    L("●",tx,90,16,22,10,dotColor,FontStyle.Bold,cardP);
    var stL=L(en.StatusText,tx+16,90,472-tx-40,22,10.5f,disabled?mut:en.Kind>=2?goldLight:Color.FromArgb(170,220,160),FontStyle.Bold,cardP);
    stL.AutoEllipsis=true;
    string dateText=en.InstalledAt.HasValue
     ?"Instalado "+en.InstalledAt.Value.ToString("dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture)
     :"Fecha de instalación desconocida";
    var dateL=L(dateText,tx,112,472-tx-44,20,10f,mut,FontStyle.Regular,cardP);dateL.AutoEllipsis=true;
    string dir=en.Dir;var entry=en;
    var openBtn=new Button{Text="Abrir carpeta",Left=tx,Top=136,Width=100,Height=30,BackColor=card,ForeColor=gold,
     Font=new Font("Segoe UI",8.5f,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
    openBtn.FlatAppearance.BorderColor=goldDark;openBtn.FlatAppearance.BorderSize=1;cardP.Controls.Add(openBtn);
    openBtn.Click+=(s,e)=>{try{if(Directory.Exists(dir))Process.Start(dir);else status.Text="La carpeta ya no está: "+dir;}catch{}};
    var reinstallBtn=new Button{Text="Reinstalar",Left=tx+106,Top=136,Width=96,Height=30,BackColor=card,ForeColor=goldLight,
     Font=new Font("Segoe UI",8.5f,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
    reinstallBtn.FlatAppearance.BorderColor=goldDark;reinstallBtn.FlatAppearance.BorderSize=1;cardP.Controls.Add(reinstallBtn);
    reinstallBtn.Click+=(s,e)=>ReinstallInstalled(entry);
    var deleteBtn=new Button{Text="Borrar",Left=tx+208,Top=136,Width=84,Height=30,BackColor=card,ForeColor=Color.FromArgb(230,140,130),
     Font=new Font("Segoe UI",8.5f,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
    deleteBtn.FlatAppearance.BorderColor=Color.FromArgb(120,62,54);deleteBtn.FlatAppearance.BorderSize=1;cardP.Controls.Add(deleteBtn);
    deleteBtn.Click+=(s,e)=>DeleteInstalled(entry);
    if(en.Kind<=1){
     var toggle=new ToggleSwitch{On=!disabled,Left=406,Top=14,Width=52,Height=28,BackColor=card2};
     cardP.Controls.Add(toggle);
     toggle.Click+=(s,e)=>ToggleInstalled(dir);}
    else{
     var lockL=L("🔒",414,16,44,24,12,gold,FontStyle.Regular,cardP);
     lockL.TextAlign=ContentAlignment.MiddleCenter;}
    var menuBtn=new Button{Text="...",Left=436,Top=58,Width=28,Height=30,BackColor=card2,ForeColor=mut,
     Font=new Font("Segoe UI",12,FontStyle.Bold),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
    menuBtn.FlatAppearance.BorderSize=0;cardP.Controls.Add(menuBtn);
    var menu=new ContextMenuStrip{BackColor=card,ForeColor=txt,Font=new Font("Segoe UI",12),ShowImageMargin=false};
    if(en.Kind<=1){
     var itToggle=new ToolStripMenuItem(I18n.T(disabled?"Activar":"Desactivar")){BackColor=card,ForeColor=txt};
     itToggle.Click+=(s,e)=>ToggleInstalled(dir);menu.Items.Add(itToggle);}
    else{
     var itInfo=new ToolStripMenuItem(I18n.T("Está en los archivos del juego: no se desactiva desde acá")){BackColor=card,ForeColor=mut,Enabled=false};
     menu.Items.Add(itInfo);}
    var itRename=new ToolStripMenuItem(I18n.T("Cambiar nombre…")){BackColor=card,ForeColor=txt};
    itRename.Click+=(s,e)=>RenameInstalled(entry);menu.Items.Add(itRename);
    var itOpen=new ToolStripMenuItem(I18n.T("Abrir carpeta")){BackColor=card,ForeColor=txt};
    itOpen.Click+=(s,e)=>{try{Process.Start(dir);}catch{}};menu.Items.Add(itOpen);
    var itRe=new ToolStripMenuItem(I18n.T("Reinstalar…")){BackColor=card,ForeColor=txt};
    itRe.Click+=(s,e)=>ReinstallInstalled(entry);menu.Items.Add(itRe);
    var itDel=new ToolStripMenuItem(I18n.T("Borrar…")){BackColor=card,ForeColor=Color.FromArgb(230,140,130)};
    itDel.Click+=(s,e)=>DeleteInstalled(entry);menu.Items.Add(itDel);
    menuBtn.Click+=(s,e)=>menu.Show(menuBtn,0,menuBtn.Height);}
   if(shown==0){
    var emptyP=new RoundedPanel{Width=958,Height=220,FillColor=card2,BorderColor=Color.FromArgb(58,48,26),Radius=18,BackColor=card,Margin=new Padding(0,24,0,0)};
    installedFlow.Controls.Add(emptyP);
    var emptyTitle=L("Nada por acá todavía",32,44,894,40,19,txt,FontStyle.Regular,emptyP);
    try{emptyTitle.Font=new Font("Segoe UI Light",19,FontStyle.Regular);}catch{}
    emptyTitle.TextAlign=ContentAlignment.MiddleCenter;
    var empty=L(!Core.RunnerReady?"Elegí la carpeta del runner para ver los mods instalados.":entries.Count==0?"Arrastrá tu primer mod en Inicio y va a aparecer acá, con su miniatura y su interruptor.":installedCategory!="Todos"?"Sin mods de "+installedCategory+" instalados en este runner. Arrastrá uno en Inicio y va a aparecer acá.":"Ningún mod coincide con el filtro.",32,96,894,64,12,mut,FontStyle.Regular,emptyP);
    empty.TextAlign=ContentAlignment.TopCenter;}
   I18n.Apply(installedFlow);}
  void SetCategoryEnabled(bool enable){
   string root=Core.ModsDir.Length>0?Path.Combine(Core.ModsDir,"loose"):"";
   if(root.Length==0||!Directory.Exists(root)){status.Text="Elegí la carpeta del runner primero.";return;}
   int changed=0;
   foreach(var d in Directory.GetDirectories(root)){
    bool disabled=d.EndsWith(".disabled");
    if(enable==!disabled)continue;
    string cat=MetaValue(d,"category")??"Vehículos";try{var fl=new List<string>(Directory.GetFiles(d,"*",SearchOption.AllDirectories));if(CategoryFromFiles(fl)=="Vinilos")cat="Vinilos";}catch{}
    if(installedCategory!="Todos"&&cat!=installedCategory)continue;
    string nd=enable?d.Substring(0,d.Length-9):d+".disabled";
    try{Directory.Move(d,nd);changed++;}catch{}}
   status.Text=(changed==0?"Nada para "+(enable?"activar":"desactivar")+" en "+installedCategory+"."
    :(enable?"Activados ":"Desactivados ")+changed+" mod(s) loose de "+installedCategory+".")
    +" Los que están en los archivos del juego no se desactivan desde acá.";
   RefreshInstalled();}
  void ToggleInstalled(string d){
   try{
    if(!Directory.Exists(d))return;
    string nd=d.EndsWith(".disabled")?d.Substring(0,d.Length-9):d+".disabled";
    Directory.Move(d,nd);
    status.Text=(nd.EndsWith(".disabled")?"Desactivado: ":"Activado: ")+Path.GetFileName(nd.Replace(".disabled",""));
   }catch(Exception ex){status.Text="No pude cambiar el interruptor: "+ex.Message;}
   RefreshInstalled();}
  bool InstalledBusy(){
   if(converting||loadBusy){status.Text="Esperá a que termine lo que está en curso.";return true;}
   if(Core.HasPendingMerge){status.Text="Hay una instalación interrumpida para reanudar; completala primero.";return true;}
   if(Core.HasPendingDelete){status.Text="Hay un borrado interrumpido para reanudar; completalo primero.";return true;}
   return false;}
  void DeleteInstalled(InstalledEntry en){
   if(en==null||InstalledBusy())return;
   if(en.HasManifest&&!en.HasRegistry&&!en.HasLoose&&!en.HasPackage){
    status.Text="Este mod se instaló fuera de Focus VI: borrar su carpeta solo borraría el origen, no lo desinstalaría del juego. Podés reinstalarlo desde acá y ahí queda registrado.";
    return;}
   string what=en.HasRegistry?"Se quita del juego y se reconstruyen tus archivos sin este mod. Los demás mods quedan como están."
    :en.HasLoose?"Se borra su carpeta instalada. Si era un reemplazo, vuelve el original al reiniciar."
    :"Se borra solo el paquete guardado; no estaba registrado en el juego.";
   using(var confirm=new DeleteConfirmForm(en.Display,en.Name,what+" Tu archivo de origen no se borra. Cerrá el juego antes de seguir."))
    if(confirm.ShowDialog(this)!=DialogResult.OK){status.Text="Borrado cancelado: no se tocó nada.";return;}
   converting=true;
   ShowProgress("Borrando "+en.Display+"…");
   Core.ProgressHook=(stage,pct)=>{try{BeginInvoke((Action)(()=>UpdateProgress(stage,pct)));}catch{}};
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    string r;
    try{r=Core.DeleteInstalledMod(en.Name,en.Cat,en.HasRegistry,en.LooseDir,en.PackageDir,en.MarkerDir,
      x=>{try{BeginInvoke((Action)(()=>RefreshFriendlyProgress()));}catch{}});}
    catch(Exception ex){r="Error: no se pudo borrar "+en.Display+": "+ex.Message+"\r\n\r\nNo afirmo que haya quedado borrado; revisá Mods instalados.";}
    BeginInvoke((Action)(()=>{converting=false;FinishWithBanner(r);}));});}
  void ReinstallInstalled(InstalledEntry en){
   if(en==null||InstalledBusy())return;
   bool hasSource=en.Source!=null&&en.Source.Length>0&&(File.Exists(en.Source)||Directory.Exists(en.Source));
   bool hasManifest=en.ManifestDir!=null&&en.ManifestDir.Length>0&&Directory.Exists(en.ManifestDir);
   if(!hasSource&&!en.HasPackage&&!hasManifest){
    status.Text="No tengo el origen ni el paquete guardado de "+en.Display+" para reinstalarlo. Arrastrá el archivo en Inicio y lo reinstalamos desde ahí.";
    return;}
   using(var confirm=new ReinstallConfirmForm(en.Display,en.Name,en.StatusText,en.Mode=="reemplazo"))
    if(confirm.ShowDialog(this)!=DialogResult.OK){status.Text="Reinstalación cancelada: no se tocó nada.";return;}
   converting=true;
   ShowProgress("Reinstalando "+en.Display+"…");
   Core.ProgressHook=(stage,pct)=>{try{BeginInvoke((Action)(()=>UpdateProgress(stage,pct)));}catch{}};
   System.Threading.ThreadPool.QueueUserWorkItem(_=>{
    string r;
    try{
     if(hasSource||hasManifest){
      string src=hasSource?en.Source:en.ManifestDir;
      // Si estaba desactivado, reactivar la carpeta para no crear un duplicado _2.
      try{if(en.Disabled&&en.LooseDir.Length>0&&Directory.Exists(en.LooseDir)){
        string active=en.LooseDir.Substring(0,en.LooseDir.Length-9);
        if(!Directory.Exists(active))Directory.Move(en.LooseDir,active);}}catch{}
      var mod=Core.Analyze(src);
      mod.DisplayName=en.Display;mod.AddonName=en.Name;
      if(en.Cat.Length>0)mod.Category=en.Cat;
      bool replace=en.Mode=="reemplazo";
      string donor=en.Donor.Length>0?en.Donor:(en.Replaces.Length>0?en.Replaces:Core.SuggestedDonor(mod));
      r=Core.Convert(mod,donor,x=>{try{BeginInvoke((Action)(()=>RefreshFriendlyProgress()));}catch{}},replace);
     }else{
      r=Core.ReinstallPackage(en.Name,en.Cat,en.Display,
       x=>{try{BeginInvoke((Action)(()=>RefreshFriendlyProgress()));}catch{}});}}
    catch(Exception ex){r="Error: no se pudo reinstalar "+en.Display+": "+ex.Message;}
    BeginInvoke((Action)(()=>{converting=false;FinishWithBanner(r);}));});}
 }
 static class Program{
  static void RegisterEmbeddedDlls(){
   AppDomain.CurrentDomain.AssemblyResolve+=(sender,args)=>{
    try{
     string name=new AssemblyName(args.Name).Name+".dll";
     var asm=Assembly.GetExecutingAssembly();
     var gz=asm.GetManifestResourceStream(name+".gz");
     if(gz!=null){
      using(gz)
      using(var ds=new System.IO.Compression.GZipStream(gz,System.IO.Compression.CompressionMode.Decompress))
      using(var ms=new MemoryStream()){
       ds.CopyTo(ms);
       return Assembly.Load(ms.ToArray());}}
     var stream=asm.GetManifestResourceStream(name);
     if(stream==null)return null;
     using(stream){
      var bytes=new byte[stream.Length];
      int read=0;while(read<bytes.Length){int n=stream.Read(bytes,read,bytes.Length-read);if(n<=0)break;read+=n;}
      return Assembly.Load(bytes);}}
    catch{return null;}};}
  [STAThread]static void Main(string[]args){
   if(args.Length>0&&!(args[0]=="--screenshot"))Core.SuppressWizard=true;
   foreach(var a in args)if(a.StartsWith("--lang=")){I18n.SuppressPicker=true;I18n.Set(a.Substring(7),false);}
   if(args.Length>=1&&args[0]=="--donors"){
    if(args.Length>=2)Core.ModsDir=args[1].Trim();
    var byType=new Dictionary<string,int>();int withPhoto=0;var noPhoto=new List<string>();
    foreach(string dn in Core.DonorCars){
     string t=Core.DonorType(dn);int c;byType.TryGetValue(t,out c);byType[t]=c+1;
     if(CarThumb.HasPhoto(dn))withPhoto++;else noPhoto.Add(dn+" ("+Core.DonorName(dn)+")");}
    Console.WriteLine("DONANTES="+Core.DonorCars.Length+" CON_FOTO="+withPhoto+" SIN_FOTO="+noPhoto.Count);
    foreach(var kv in byType)Console.WriteLine("TIPO "+kv.Key+"="+kv.Value);
    Console.WriteLine("SIN_FOTO_LISTA="+(noPhoto.Count==0?"ninguno":string.Join(", ",noPhoto.ToArray())));
    return;}
   RegisterEmbeddedDlls();
   if(args.Length>=1&&args[0]=="--licenses"){
    Console.WriteLine("Focus VI Mod Loader by FocusFV");
    Console.WriteLine("Lector GTA V: CodeWalker.Core (dexyfex) - https://github.com/dexyfex/CodeWalker");
    Console.WriteLine("Archivos comprimidos: SharpCompress (MIT)");
    Console.WriteLine("SharpDX / SharpDX.Mathematics (MIT)");
    Console.WriteLine("Runtime: .NET Framework 4.8, incluido en Windows 10/11. No requiere Blender ni WinRAR/7-Zip.");
    return;}
   if(args.Length>=2&&args[0]=="--analyze"){
    var sw=Stopwatch.StartNew();
    var m=Core.Analyze(args[1]);
    Console.WriteLine("MODELO="+m.Model);Console.WriteLine("NOMBRE="+m.DisplayName);
    Console.WriteLine("JUEGO="+m.Game);Console.WriteLine("CATEGORIA="+m.Category);Console.WriteLine("INSTALACION="+m.InstallKind);Console.WriteLine("ACCION="+Core.ActionText(m));Console.WriteLine("NOTA_INSTALACION="+(m.InstallNote.Length>0?m.InstallNote:"-"));Console.WriteLine("ADDON="+m.AddonName);Console.WriteLine("ARCHIVOS="+m.Files.Count);
    Console.WriteLine("MB="+(m.SourceBytes/1048576.0).ToString("0.0"));
    Console.WriteLine("DONANTE="+Core.SuggestedDonor(m)+" ("+Core.DonorHint(m)+")");
    Console.WriteLine("MODELO_3D="+(m.ModelFile??"ninguno"));
    Console.WriteLine("TEXTURAS="+(m.TextureFiles.Count==0?"ninguna":string.Join(", ",m.TextureFiles.ConvertAll(f=>Path.GetFileName(f)).ToArray())));
    Console.WriteLine("FOTO="+(m.Preview??"ninguna"));
    Console.WriteLine("NOTA_FOTO="+(m.PreviewNote.Length>0?m.PreviewNote:"-"));
    Console.WriteLine("EXTRACCION_MS="+m.ExtractMs+(m.ExtractCacheHit?" (cache)":""));
    Console.WriteLine("ANALISIS_MS="+m.AnalyzeMs);
    if(m.ModelFile!=null){
     long ms;bool hit;string info;
     var bmp=Core.GetPreview3D(m,out ms,out hit,out info);
     Console.WriteLine("PREVIEW3D="+(bmp!=null?"ok":"fallo")+" ms="+ms+" cache="+hit+" "+info);
     if(bmp!=null)bmp.Dispose();
     // segunda vez: tiene que salir de caché
     bmp=Core.GetPreview3D(m,out ms,out hit,out info);
     Console.WriteLine("PREVIEW3D_2="+(bmp!=null?"ok":"fallo")+" ms="+ms+" cache="+hit);
     if(bmp!=null)bmp.Dispose();}
    foreach(var f in m.Files)Console.WriteLine(" - "+f);
    if(args.Length>=3&&args[2]=="--convert"){Console.WriteLine(Core.Convert(m,Core.SuggestedDonor(m),Console.WriteLine));}
    Console.WriteLine("TOTAL_MS="+sw.ElapsedMilliseconds);
    return;}
   if(args.Length>=3&&args[0]=="--preview"){
    var m=Core.Analyze(args[1]);
    long ms;bool hit;string info;
    var bmp=Core.GetPreview3D(m,out ms,out hit,out info);
    if(bmp==null){Console.WriteLine("PREVIEW_FALLO "+info);return;}
    bmp.Save(args[2],System.Drawing.Imaging.ImageFormat.Png);
    Console.WriteLine("PREVIEW_OK ms="+ms+" cache="+hit+" "+info);
    return;}
   if(args.Length>=3&&args[0]=="--vinyl-package-test"){
    // --vinyl-package-test <png> <outDir> [slot] [posicion] [escala] [nombre]
    var vm=Core.Analyze(args[1]);
    if(args.Length>=4)vm.VinylSlotId=args[3];
    if(args.Length>=5)vm.VinylPosition=args[4];
    if(args.Length>=6)vm.VinylScalePct=int.Parse(args[5]);
    if(args.Length>=7)vm.DisplayName=args[6];
    Directory.CreateDirectory(args[2]);
    var vrep=new StringBuilder();string vpkgName;
    string vpkg=Core.GenerateVinylPackage(vm,args[2],Console.WriteLine,vrep,out vpkgName);
    Console.WriteLine("VINILO_PAQUETE="+vpkg);Console.WriteLine("VINILO_NOMBRE="+vpkgName);
    Console.WriteLine(vrep.ToString());return;}
   if(args.Length>=2&&args[0]=="--menyoo-repair"){
    Core.ModsDir=args[1].Trim();
    int fixedM=Core.RepairMenyooRegistrations(Console.WriteLine);
    Console.WriteLine("MENYOO_REPARADOS="+fixedM+" names="+Core.MenyooNamesPath);return;}
   if(args.Length>=3&&args[0]=="--convert-test"){
    Core.ModsDir=args[2].Trim();Directory.CreateDirectory(Core.ModsDir);
    string donorArg=args.Length>=4?args[3]:"";bool replaceArg=args.Length>=5&&args[4]=="replace";
    if(args.Length>=6)Core.GameDirOverride=args[5].Trim();
    var m=Core.Analyze(args[1]);
    if(args.Length>=7&&args[6].Length>0){
     string nameErr;string okName=Core.ValidateAddonName(args[6],m,out nameErr);
     if(okName==null){Console.WriteLine("NOMBRE_ADDON_INVALIDO="+nameErr);return;}
     m.AddonName=okName;Core.SaveAddonName(m,okName);
     Console.WriteLine("NOMBRE_ADDON="+okName);}
    if(donorArg.Length==0)donorArg=Core.SuggestedDonor(m);
    Console.WriteLine("MODELO="+m.Model+" JUEGO="+m.Game+" DONANTE="+donorArg+" MODO="+(replaceArg?"replace":"addon")+" MODS="+Core.ModsDir+" GAME="+Core.GameDir);
    try{Console.WriteLine(Core.Convert(m,donorArg,Console.WriteLine,replaceArg));}catch(Exception ex){Console.WriteLine("CONVERT_FALLO "+ex);Environment.ExitCode=1;}
    return;}
   if(args.Length>=3&&args[0]=="--install-test"){
    // instala loose en una carpeta mods indicada (para medir tiempos sin tocar la real)
    Core.ModsDir=args[2].Trim();
    var m=Core.Analyze(args[1]);
    long ms;string r=Core.InstallLoose(m,Core.Sanitize(m.Model),Console.WriteLine,out ms);
    Console.WriteLine(r);Console.WriteLine("INSTALACION_MS="+ms);
    return;}
   if(args.Length>=7&&args[0]=="--preview-view"){
    // --preview-view <mod> <salida.png> <yaw> <pitch> <zoom> <interior 0/1>
    var m=Core.Analyze(args[1]);
    var tris=Core.LoadTris(m);
    if(tris==null||tris.Count==0){Console.WriteLine("PREVIEW_FALLO sin tris");return;}
    int intTris=Preview3D.CountInteriorTris(tris);
    float vy=float.Parse(args[3],System.Globalization.CultureInfo.InvariantCulture);
    float vp=float.Parse(args[4],System.Globalization.CultureInfo.InvariantCulture);
    float vz=float.Parse(args[5],System.Globalization.CultureInfo.InvariantCulture);
    bool inter=args[6]=="1";
    var sw2=Stopwatch.StartNew();
    var bmp=Preview3D.RenderTris(tris,880,600,vy,vp,vz,inter,0);
    long fullMs=sw2.ElapsedMilliseconds;
    bmp.Save(args[2],System.Drawing.Imaging.ImageFormat.Png);
    sw2.Restart();
    var fast=Preview3D.RenderTris(tris,440,300,vy+10,vp,vz,inter,inter?220000:150000);
    long fastMs=sw2.ElapsedMilliseconds;fast.Dispose();
    Console.WriteLine("PREVIEW_OK tris="+tris.Count+" interiorTris="+intTris+" hasInterior="+(intTris>=250)
     +" view="+(inter?"interior":"exterior")+" yaw="+vy+" pitch="+vp+" zoom="+vz
     +" fullMs="+fullMs+" fastMs="+fastMs+" "+Preview3D.LastInfo);
    return;}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length>=5&&args[0]=="--load-test"){
    // --load-test <modPesado> <mod2> <shotCargando.png> <shotFinal.png>
    var form2=new MainForm();form2.Show();Application.DoEvents();
    form2.LoadMod(args[1]);
    var w1=Stopwatch.StartNew();
    while(w1.ElapsedMilliseconds<350){Application.DoEvents();System.Threading.Thread.Sleep(20);}
    form2.LoadMod(args[2]); // cancela el anterior, cola de uno
    Application.DoEvents();System.Threading.Thread.Sleep(250);Application.DoEvents();
    form2.Refresh();Application.DoEvents();
    using(var bmp=new Bitmap(form2.ClientSize.Width,form2.ClientSize.Height)){
     form2.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
     bmp.Save(args[3],System.Drawing.Imaging.ImageFormat.Png);}
    Console.WriteLine("CARGANDO status="+form2.StatusText);
    var w2=Stopwatch.StartNew();
    while(!form2.LoadDone&&w2.ElapsedMilliseconds<90000){Application.DoEvents();System.Threading.Thread.Sleep(50);}
    Application.DoEvents();System.Threading.Thread.Sleep(400);Application.DoEvents();
    using(var bmp=new Bitmap(form2.ClientSize.Width,form2.ClientSize.Height)){
     form2.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
     bmp.Save(args[4],System.Drawing.Imaging.ImageFormat.Png);}
    Console.WriteLine("FINAL done="+form2.LoadDone+" mod="+form2.CurrentName+" status="+form2.StatusText+" ms="+w2.ElapsedMilliseconds);
    form2.Close();return;}
   if(args.Length>=1&&args[0]=="--resume-merge"){
    if(args.Length>=2)Core.ModsDir=args[1].Trim();
    Core.SuppressWizard=true;
    if(!Core.HasPendingMerge){Console.WriteLine("SIN_PENDIENTE mods="+Core.ModsDir);return;}
    Console.WriteLine("PENDIENTE addon="+Core.PendingMergeAddon+" mods="+Core.ModsDir);
    try{Console.WriteLine(Core.ResumePendingMerge(Console.WriteLine));}
    catch(Exception ex){Console.WriteLine("REANUDACION_FALLO "+ex.Message);Environment.ExitCode=1;}
    return;}
   if(args.Length>=1&&args[0]=="--check-update"){
    try{var info=Core.CheckForUpdate();
     Console.WriteLine(info==null?"SIN_ACTUALIZACION version="+Core.AppVersion
      :"ACTUALIZACION version="+info.Version+" asset="+info.AssetName+" size="+info.Size+" url="+info.DownloadUrl);}
    catch(Exception ex){Console.WriteLine("ACTUALIZACION_FALLO "+ex.Message);Environment.ExitCode=1;}
    return;}
   if(args.Length>=1&&args[0]=="--cleanup-temporaries"){
    if(args.Length>=2)Core.ModsDir=args[1].Trim();
    Core.SuppressWizard=true;
    long freed=Core.CleanupOwnTemporaries("");
    Console.WriteLine("TEMPORALES_LIMPIADOS_MB="+(freed/1048576.0).ToString("0.0"));
    try{
     if(Directory.Exists(Core.WorkRoot))foreach(var d in Directory.GetDirectories(Core.WorkRoot)){
      long bytes=0;int files=0;
      foreach(var f in Directory.GetFiles(d,"*",SearchOption.AllDirectories)){files++;try{bytes+=new FileInfo(f).Length;}catch{}}
      Console.WriteLine("WORK_QUEDA="+Path.GetFileName(d)+" archivos="+files+" bytes="+bytes);}
    }catch(Exception ex){Console.WriteLine("WORK_CHECK_FALLO "+ex.Message);Environment.ExitCode=1;}
    return;}
   if(args.Length>=1&&args[0]=="--resume-delete"){
    if(args.Length>=2)Core.ModsDir=args[1].Trim();
    Core.SuppressWizard=true;
    if(!Core.HasPendingDelete){Console.WriteLine("SIN_BORRADO_PENDIENTE mods="+Core.ModsDir);return;}
    try{Console.WriteLine(Core.ResumePendingDelete(Console.WriteLine));}
    catch(Exception ex){Console.WriteLine("BORRADO_REANUDACION_FALLO "+ex.Message);Environment.ExitCode=1;}
    return;}
   if(args.Length>=1&&args[0]=="--installed"){
    if(args.Length>=2)Core.ModsDir=args[1].Trim();
    Core.SuppressWizard=true;var f2=new MainForm();
    foreach(var e in f2.CollectInstalledForTest())Console.WriteLine(e.Kind+"|"+e.Name+"|"+e.Display+"|"+e.Cat+"|"+e.ModeText+"|"+e.Detail+"|"+e.StatusText+"|instalado="+(e.InstalledAt.HasValue?e.InstalledAt.Value.ToString("o"):"desconocida")+"|thumb="+(e.ThumbPath??"ninguna"));
    Console.WriteLine("runner="+Core.RunnerName+" trainer="+Core.TrainerName+" loose="+Core.LooseReady);
    f2.Close();return;}
   if(args.Length>=3&&args[0]=="--remap-test"){int n=Preview3D.RemapVehicleShaders(args[1],args[2]);Console.WriteLine("REMAP="+n);return;}
   if(args.Length>=3&&args[0]=="--glb-test"){var gm=Core.Analyze(args[1]);var tris=Core.LoadTris(gm);Console.WriteLine("TRIS="+(tris==null?0:tris.Count)+" "+Preview3D.LastInfo);Generic3D.ExportGlb(tris,args[2],"test");Console.WriteLine("GLB="+args[2]+" "+new FileInfo(args[2]).Length);return;}
   if(args.Length>=2&&args[0]=="--runner-name"){Console.WriteLine("RUNNER="+Core.RunnerNameForRoot(args[1]));return;}
   if(args.Length>=4&&args[0]=="--clothing-template"){
    using(var bmp=Core.ClothingTemplate(args[1],args[2]))bmp.Save(args[3],System.Drawing.Imaging.ImageFormat.Png);
    Console.WriteLine("PLANTILLA="+args[3]);return;}
   if(args.Length>=4&&args[0]=="--merge-delete-test"){
    Core.ModsDir=args[1].Trim();Core.SuppressWizard=true;
    try{Console.WriteLine(Core.MergeDeleteStaging(args[2].Trim(),args[3].Trim(),Console.WriteLine,""));}
    catch(Exception ex){Console.WriteLine("MERGE_DELETE_FALLO "+ex.Message);Environment.ExitCode=1;}
    return;}
   if(args.Length>=4&&args[0]=="--organizer-test"){
    Core.ModsDir=args[1].Trim();Core.SuppressWizard=true;
    try{
     if(args[3]=="delete")
      Console.WriteLine(Core.DeleteInstalledMod(args[2],"Vehículos",Core.RegistryHas(args[2]),
       Path.Combine(Core.ModsDir,"loose",args[2]),
       Path.Combine(Core.ModsDir,"vicerpf","packages",args[2]),
       Path.Combine(Core.ModsDir,"vicerpf","focusvi-meta",args[2]),Console.WriteLine));
     else Console.WriteLine(Core.ReinstallPackage(args[2],"Vehículos",args[2],Console.WriteLine));
    }catch(Exception ex){Console.WriteLine("ORGANIZER_FALLO "+ex.Message);Environment.ExitCode=1;}
    return;}
   if(args.Length>=1&&args[0]=="--clothing-catalog"){
    var cat=Core.ClothingCatalog(Console.WriteLine);
    Console.WriteLine("PRENDAS="+cat.Count);
    foreach(var it in cat)Console.WriteLine(it.Character+"|"+it.TypeLabel+"|"+it.Display+"|"+it.Entry);
    return;}
   if(args.Length>=4&&args[0]=="--clothing-preview"){
    using(var bmp=Core.ClothingGarmentPreview(args[1],args[2]=="-"?null:args[2],880,600)){
     if(bmp==null){Console.WriteLine("SIN_PREVIEW");Environment.ExitCode=1;return;}
     bmp.Save(args[3],System.Drawing.Imaging.ImageFormat.Png);}
    Console.WriteLine("PREVIEW="+args[3]);return;}
   if(args.Length>=4&&args[0]=="--clothing-uv"){
    bool ok=Core.ClothingUvTemplate(args[1],args[2],args[3]);
    Console.WriteLine(ok?"PLANTILLA_UV="+args[3]:"SIN_PLANTILLA");
    if(!ok)Environment.ExitCode=1;return;}
   if(args.Length>=2&&args[0]=="--validate-addon"){
    var vm=new ModInfo{DisplayName="Test",Model="test",Category="Veh\u00edculos",InstallKind=args.Length>=3&&args[2]=="ped"?"ped":"vehicle"};
    string verr;string vok=Core.ValidateAddonName(args[1],vm,out verr,false,true);
    Console.WriteLine("MAX="+Core.AddonNameMax(vm));
    Console.WriteLine("NORMALIZADO="+Core.NormalizeAddonName(args[1]));
    Console.WriteLine(vok!=null?"OK="+vok:"ERROR="+verr);
    return;}
   if(args.Length>=2&&args[0]=="--screenshot"){
    bool wizardShot=false,langShot=false;foreach(var a in args){if(a=="@wizard")wizardShot=true;if(a=="@lang")langShot=true;}
    Core.SuppressWizard=!wizardShot&&!langShot;
    if(langShot)I18n.SuppressPicker=true;
    var form=new MainForm();
    if(langShot)form.ShowLanguagePicker(true);
    if(wizardShot)form.ShowWizard(true);
    bool pickerShot=false,replaceShot=false,progressShot=false,successShot=false,reinstallShot=false,clothingShot=false,deleteShot=false;
    foreach(var a in args){if(a=="picker")pickerShot=true;if(a=="replace")replaceShot=true;if(a=="progress")progressShot=true;if(a=="success")successShot=true;if(a=="reinstall")reinstallShot=true;if(a=="clothingpicker")clothingShot=true;if(a=="delete")deleteShot=true;}
    foreach(var a in args)if(a.StartsWith("type:"))form.SelectTypeForTest(a.Substring(5));
    if(args.Length>=3&&args[2].StartsWith("@")&&args[2]!="@wizard"&&args[2]!="@lang")form.ShowView(args[2].Substring(1));
    else if(args.Length>=3&&!args[2].StartsWith("@")&&!args[2].StartsWith("type:")&&args[2]!="success"&&args[2]!="reinstall"&&args[2]!="progress"&&args[2]!="picker"&&args[2]!="replace")form.LoadMod(args[2]);
    form.Show();
    var waitSw=Stopwatch.StartNew();
    while(!form.LoadDone&&waitSw.ElapsedMilliseconds<60000){Application.DoEvents();System.Threading.Thread.Sleep(50);}
    if(args.Length>=7&&args[6]=="expand")form.ToggleExpand();
    if(args.Length>=6){
     float vy=float.Parse(args[3],System.Globalization.CultureInfo.InvariantCulture);
     float vp=float.Parse(args[4],System.Globalization.CultureInfo.InvariantCulture);
     form.SetViewForTest(vy,vp,args[5]=="1");}
    if(replaceShot)form.SetModeForTest(true);
    if(progressShot)form.ShowProgressForTest();
    Application.DoEvents();System.Threading.Thread.Sleep(400);Application.DoEvents();
    if(clothingShot||deleteShot){
     using(Form modal=clothingShot?(Form)form.CreateClothingPickerForTest():(Form)form.CreateDeleteForTest()){
      modal.Show();
      var wait2=Stopwatch.StartNew();
      while(wait2.ElapsedMilliseconds<(clothingShot?45000:800)){Application.DoEvents();System.Threading.Thread.Sleep(100);}
      Application.DoEvents();System.Threading.Thread.Sleep(600);Application.DoEvents();
      using(var bmp=new Bitmap(modal.ClientSize.Width,modal.ClientSize.Height)){
       modal.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
       bmp.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}
      modal.Close();}
     form.Close();return;}
    if(reinstallShot){
     using(var modal=form.CreateReinstallForTest()){
      modal.Show();Application.DoEvents();System.Threading.Thread.Sleep(500);Application.DoEvents();
      using(var bmp=new Bitmap(modal.ClientSize.Width,modal.ClientSize.Height)){
       modal.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
       bmp.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}
      modal.Close();}
     form.Close();return;}
    if(successShot){
     using(var modal=form.CreateSuccessForTest()){
      modal.Show();Application.DoEvents();System.Threading.Thread.Sleep(500);Application.DoEvents();
      using(var bmp=new Bitmap(modal.ClientSize.Width,modal.ClientSize.Height)){
       modal.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
       bmp.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}
      modal.Close();}
     form.Close();return;}
    if(pickerShot){
     using(var picker=new DonorPickerForm(form.DonorForTest.Length>0?form.DonorForTest:"tailgater2","tailgater2",replaceShot)){
      picker.Show();Application.DoEvents();System.Threading.Thread.Sleep(500);Application.DoEvents();
      using(var bmp=new Bitmap(picker.ClientSize.Width,picker.ClientSize.Height)){
       picker.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
       bmp.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}
      picker.Close();}
     form.Close();return;}
    using(var bmp=new Bitmap(form.ClientSize.Width,form.ClientSize.Height)){
     form.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
     bmp.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}
    form.Close();return;}
   Application.Run(new MainForm());}}
}