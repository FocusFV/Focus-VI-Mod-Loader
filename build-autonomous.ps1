$ErrorActionPreference='Continue'
$base="$env:USERPROFILE\Documents\ZX3-GTA6\mod-converter"
$vendor="$base\vendor"
$embed="$base\vendor-embed"
New-Item -ItemType Directory -Force $embed | Out-Null
$dlls=@{
 "CodeWalker.Core.dll"="$vendor\codewalker.core-1.0.3\lib\netstandard2.0\CodeWalker.Core.dll"
 "SharpDX.dll"="$vendor\sharpdx-4.2.0\lib\net45\SharpDX.dll"
 "SharpDX.Mathematics.dll"="$vendor\sharpdx.mathematics-4.2.0\lib\net45\SharpDX.Mathematics.dll"
 "SharpCompress.dll"="$vendor\sharpcompress-0.37.2\lib\net462\SharpCompress.dll"
 "Microsoft.Bcl.AsyncInterfaces.dll"="$vendor\microsoft.bcl.asyncinterfaces-8.0.0\lib\net462\Microsoft.Bcl.AsyncInterfaces.dll"
 "System.Memory.dll"="$vendor\system.memory-4.5.5\lib\net461\System.Memory.dll"
 "System.Text.Encoding.CodePages.dll"="$vendor\system.text.encoding.codepages-8.0.0\lib\net462\System.Text.Encoding.CodePages.dll"
 "ZstdSharp.dll"="$vendor\zstdsharp.port-0.8.0\lib\net462\ZstdSharp.dll"
 "System.Buffers.dll"="$vendor\system.buffers-4.5.1\lib\net461\System.Buffers.dll"
 "System.Runtime.CompilerServices.Unsafe.dll"="$vendor\system.runtime.compilerservices.unsafe-6.0.0\lib\net461\System.Runtime.CompilerServices.Unsafe.dll"
 "System.Numerics.Vectors.dll"="$vendor\system.numerics.vectors-4.5.0\lib\net46\System.Numerics.Vectors.dll"
 "System.Threading.Tasks.Extensions.dll"="$vendor\system.threading.tasks.extensions-4.5.4\lib\net461\System.Threading.Tasks.Extensions.dll"
}
foreach($name in $dlls.Keys){
  $src=$dlls[$name];$dst="$embed\$name.gz"
  $in=[IO.File]::OpenRead($src);$out=[IO.File]::Create($dst)
  $gz=New-Object IO.Compression.GZipStream($out,[IO.Compression.CompressionMode]::Compress)
  $in.CopyTo($gz);$gz.Close();$out.Close();$in.Close()
  Write-Output ("embed "+$name+" "+(Get-Item $src).Length+" -> "+(Get-Item $dst).Length)
}
$csc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$refs=@(
 "/reference:System.Windows.Forms.dll","/reference:System.Drawing.dll",
 "/reference:System.IO.Compression.dll","/reference:System.IO.Compression.FileSystem.dll",
 "/reference:System.Web.Extensions.dll","/reference:System.Xml.dll",
 "/reference:C:\Windows\Microsoft.NET\Framework64\v4.0.30319\netstandard.dll",
 "/reference:$($dlls['CodeWalker.Core.dll'])","/reference:$($dlls['SharpDX.dll'])",
 "/reference:$($dlls['SharpDX.Mathematics.dll'])","/reference:$($dlls['SharpCompress.dll'])")
$resources=@("/resource:$base\logo-anim.gif,logo-anim.gif","/resource:$base\logo.gif,logo.gif","/resource:$base\logo.png,logo.png","/resource:$base\signature.png,signature.png","/resource:$base\logo-sa.png,logo-sa.png","/resource:$base\logo-iv.png,logo-iv.png","/resource:$base\logo-v.png,logo-v.png","/resource:$base\logo-vi.png,logo-vi.png","/resource:$base\logo-3d.png,logo-3d.png","/resource:$base\logo-assetto.png,logo-assetto.png","/resource:$base\logo-beamng.png,logo-beamng.png")
$loaderSrc="$base\vicerpf_mods.dll"
if(Test-Path $loaderSrc){
  $in=[IO.File]::OpenRead($loaderSrc);$out=[IO.File]::Create("$embed\vicerpf_mods.dll.gz")
  $gz=New-Object IO.Compression.GZipStream($out,[IO.Compression.CompressionMode]::Compress)
  $in.CopyTo($gz);$gz.Close();$out.Close();$in.Close()
  Write-Output ("embed vicerpf_mods.dll "+(Get-Item $loaderSrc).Length+" -> "+(Get-Item "$embed\vicerpf_mods.dll.gz").Length)
}foreach($name in $dlls.Keys){$resources+="/resource:$embed\$name.gz,$name.gz"}
if(Test-Path "$embed\vicerpf_mods.dll.gz"){$resources+="/resource:$embed\vicerpf_mods.dll.gz,vicerpf_mods.dll.gz"}
if(Test-Path "$embed\vicerpf.exe.gz"){$resources+="/resource:$embed\vicerpf.exe.gz,vicerpf.exe.gz"}
if(Test-Path "$embed\gta6ts-core.exe.gz"){$resources+="/resource:$embed\gta6ts-core.exe.gz,gta6ts-core.exe.gz"}
& $csc /nologo /target:winexe /optimize+ "/out:$base\FocusVI-autonomous.exe" "/win32icon:$base\logo.ico" $refs $resources `
 "$base\ClancyModConverter.cs" "$base\Preview3D.cs" "$base\Generic3D.cs" "$base\ArchiveExtract.cs" "$base\Legacy3D.cs" "$base\FocusViExtra.cs"
Write-Output "CSC=$LASTEXITCODE"
if(Test-Path "$base\FocusVI-autonomous.exe"){Get-Item "$base\FocusVI-autonomous.exe" | Select-Object Name,Length,LastWriteTime | Format-List}


