using System;
using System.IO;

namespace FlutterInstaller.Core
{
    public class TempManager
    {
        private readonly string _tempPath;
        private readonly string _lockFile;

        public TempManager()
        {
            _tempPath = Path.Combine(Path.GetTempPath(), "FlutterInstaller");
            _lockFile = Path.Combine(_tempPath, "install.lock");
        }

        public string TempPath => _tempPath;

        public bool IsLocked()
        {
            return File.Exists(_lockFile);
        }

        public void CreateTempDirectory()
        {
            if (!Directory.Exists(_tempPath))
            {
                Directory.CreateDirectory(_tempPath);
            }
        }

        public void CreateLock()
        {
            File.WriteAllText(_lockFile, DateTime.Now.ToString());
        }

        public void RemoveLock()
        {
            if (File.Exists(_lockFile))
            {
                File.Delete(_lockFile);
            }
        }

        public void Cleanup()
        {
            try
            {
                RemoveLock();
                if (Directory.Exists(_tempPath))
                {
                    Directory.Delete(_tempPath, true);
                }
            }
            catch (Exception ex)
            {
                // Log cleanup failure but don't crash
                Console.WriteLine($"Cleanup error: {ex.Message}");
            }
        }
    }
}
