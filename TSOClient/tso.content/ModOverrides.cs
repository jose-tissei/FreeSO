using System;
using System.IO;
using System.Linq;
using FSO.Files.Formats.IFF;

namespace FSO.Content
{
    /// <summary>
    /// Mod hook: a loose file in Overrides (next to the mod Objects folder) replaces or extends the game's IFF of the
    /// same name, chunk by chunk (same type and id). Nothing in the install changes.
    /// </summary>
    public static class ModOverrides
    {
        public static void Merge(IffFile target, string fileName)
        {
            if (string.IsNullOrEmpty(Content.ModObjectsDir)) return;
            var path = Path.GetFullPath(Path.Combine(Content.ModObjectsDir, "..", "Overrides", fileName));
            if (!File.Exists(path)) return;
            try
            {
                var over = new IffFile();
                using (var stream = File.OpenRead(path)) over.Read(stream);
                foreach (var chunk in over.SilentListAll())
                {
                    // SilentListAll: do not parse the whole game file just to look for a clash
                    var old = target.SilentListAll().FirstOrDefault(c => c.GetType() == chunk.GetType() && c.ChunkID == chunk.ChunkID);
                    if (old != null) target.RemoveChunk(old);
                    target.AddChunk(chunk);
                }
            }
            catch (Exception ex) { File.WriteAllText(path + ".error.txt", ex.ToString()); }
        }
    }
}
