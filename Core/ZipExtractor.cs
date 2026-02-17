using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

namespace FlutterInstaller.Core
{
    public class ZipExtractor
    {
        public Task ExtractAsync(string zipPath, string targetPath, IProgress<double>? progress = null)
        {
            return Task.Run(() =>
            {
                if (Directory.Exists(targetPath))
                {
                    DeleteDirectory(targetPath);
                }

                Directory.CreateDirectory(targetPath);

                using ZipArchive archive = ZipFile.OpenRead(zipPath);
                int totalEntries = archive.Entries.Count;
                int currentEntry = 0;

                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string fullPath = Path.GetFullPath(Path.Combine(targetPath, entry.FullName));
                    
                    // Simple path traversal protection
                    if (!fullPath.StartsWith(Path.GetFullPath(targetPath), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(fullPath);
                    }
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                        entry.ExtractToFile(fullPath, overwrite: true);
                    }

                    currentEntry++;
                    progress?.Report((double)currentEntry / totalEntries * 100);
                }
            });
        }

        private void DeleteDirectory(string path)
        {
            var directory = new DirectoryInfo(path) { Attributes = FileAttributes.Normal };

            foreach (var info in directory.GetFileSystemInfos("*", SearchOption.AllDirectories))
            {
                info.Attributes = FileAttributes.Normal;
            }

            directory.Delete(true);
        }
    }
}
