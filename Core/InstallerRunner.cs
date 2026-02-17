using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace FlutterInstaller.Core
{
    public class InstallerRunner
    {
        public async Task<int> RunProcessAsync(string fileName, string arguments, Action<string>? onOutput = null)
        {
            var tcs = new TaskCompletionSource<int>();
            
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };

            process.OutputDataReceived += (sender, e) => { if (e.Data != null) onOutput?.Invoke(e.Data); };
            process.ErrorDataReceived += (sender, e) => { if (e.Data != null) onOutput?.Invoke(e.Data); };
            process.Exited += (sender, e) => tcs.SetResult(process.ExitCode);

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            return await tcs.Task;
        }

        public async Task RunAndroidStudioInstallerAsync(string installerPath)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = installerPath,
                UseShellExecute = true, // Use shell execute for installer to handle UAC if needed
                Verb = "runas"
            };

            using var process = Process.Start(startInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
    }
}
