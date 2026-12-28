using System;
using System.IO;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace ClancyModConverter
{
    // Aislado en su propia clase: SharpCompress embebido se carga solo cuando hace falta.
    internal static class ArchiveExtract
    {
        public static bool Extract(string src, string dir)
        {
            using (var archive = ArchiveFactory.Open(src))
            {
                int done = 0;
                foreach (var entry in archive.Entries)
                {
                    Core.CheckCancel();
                    if (entry.IsDirectory) continue;
                    done++;
                    if (done % 8 == 1) Core.ReportStage("Extrayendo el mod… " + done + " archivos");
                    entry.WriteToDirectory(dir, new ExtractionOptions
                    {
                        ExtractFullPath = true,
                        Overwrite = true
                    });
                }
            }
            return Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length > 0;
        }
    }
}
