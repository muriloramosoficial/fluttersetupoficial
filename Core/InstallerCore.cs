using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace FlutterInstaller.Core
{
    public class InstallerCore
    {
        private readonly TempManager _tempManager;
        private readonly Downloader _downloader;
        private readonly ZipExtractor _extractor;
        private readonly PathManager _pathManager;
        private readonly InstallerRunner _runner;

        public event Action<string>? OnLog;
        public event Action<double>? OnProgress;
        public event Action<string>? OnStatus;
        public Func<string, Task<bool>>? OnRequestConfirmation;

        public InstallerCore()
        {
            _tempManager = new TempManager();
            _downloader = new Downloader();
            _extractor = new ZipExtractor();
            _pathManager = new PathManager();
            _runner = new InstallerRunner();
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                Log("Starting Flutter Setup...");
                
                // 1. Initial Checks
                Log("Checking system requirements...");
                if (_tempManager.IsLocked())
                {
                    throw new Exception("An installation is already running. Please close other instances.");
                }

                _tempManager.CreateTempDirectory();
                _tempManager.CreateLock();

                // 2. Setup OpenJDK (Required for Android Tools)
                string jdkRoot = @"C:\openjdk";
                if (!Directory.Exists(jdkRoot))
                {
                    Status("Downloading OpenJDK 17...");
                    Log("Fetching portable OpenJDK 17 from Microsoft...");
                    string jdkZip = Path.Combine(_tempManager.TempPath, "openjdk.zip");
                    string jdkUrl = "https://aka.ms/download-jdk/microsoft-jdk-17-windows-x64.zip";
                    await _downloader.DownloadFileAsync(jdkUrl, jdkZip, new Progress<double>(p => OnProgress?.Invoke(p)), cancellationToken);

                    Status("Extracting OpenJDK...");
                    string jdkTemp = Path.Combine(_tempManager.TempPath, "jdk_temp");
                    await _extractor.ExtractAsync(jdkZip, jdkTemp, new Progress<double>(p => OnProgress?.Invoke(p)));

                    await Task.Run(() => {
                        string? jdkInner = Directory.GetDirectories(jdkTemp).FirstOrDefault();
                        if (jdkInner != null)
                        {
                            Log($"Installing JDK to {jdkRoot}...");
                            RobustDelete(jdkRoot);
                            Directory.Move(jdkInner, jdkRoot);
                        }
                    });
                }
                
                Log("Setting JAVA_HOME...");
                _pathManager.SetUserEnvironmentVariable("JAVA_HOME", jdkRoot);
                _pathManager.AddToSystemPath(Path.Combine(jdkRoot, "bin"));
                Environment.SetEnvironmentVariable("JAVA_HOME", jdkRoot);

                // 3. Download/Extract Flutter
                string targetFlutter = @"C:\flutter";
                bool shouldInstallFlutter = true;

                if (Directory.Exists(targetFlutter))
                {
                    Log($"Detected existing Flutter folder at {targetFlutter}.");
                    if (OnRequestConfirmation != null)
                    {
                        shouldInstallFlutter = await OnRequestConfirmation("Flutter is already installed. Do you want to DELETE it and perform a fresh installation?");
                    }
                }

                if (shouldInstallFlutter)
                {
                    string flutterZip = Path.Combine(_tempManager.TempPath, "flutter.zip");
                    Status("Downloading Flutter SDK...");
                    Log("Downloading Flutter stable (Windows)...");
                    string flutterUrl = "https://storage.googleapis.com/flutter_infra_release/releases/stable/windows/flutter_windows_3.29.0-stable.zip"; 
                    await _downloader.DownloadFileAsync(flutterUrl, flutterZip, new Progress<double>(p => OnProgress?.Invoke(p)), cancellationToken);

                    Status("Extracting Flutter SDK... (This may take a few minutes)");
                    Log("Unzipping Flutter artifacts...");
                    string flutterTemp = Path.Combine(_tempManager.TempPath, "flutter_temp");
                    await _extractor.ExtractAsync(flutterZip, flutterTemp, new Progress<double>(p => OnProgress?.Invoke(p)));

                    await Task.Run(() => {
                        Log("Deploying Flutter to C:\\flutter...");
                        RobustDelete(targetFlutter);
                        
                        // Handle the 'flutter' nested folder inside the ZIP
                        string sourceFlutter = Path.Combine(flutterTemp, "flutter");
                        if (!Directory.Exists(sourceFlutter))
                        {
                            // If the zip didn't have a nested 'flutter' folder, use the temp root
                            sourceFlutter = flutterTemp;
                        }

                        Directory.Move(sourceFlutter, targetFlutter);
                    });
                    
                    Log("Flutter SDK successfully deployed.");
                }

                // 4. Configure PATH
                string flutterBin = Path.Combine(targetFlutter, "bin");
                if (File.Exists(Path.Combine(flutterBin, "flutter.bat")))
                {
                    if (!_pathManager.IsInPath(flutterBin))
                    {
                        Log("Adding Flutter to system PATH...");
                        _pathManager.AddToSystemPath(flutterBin);
                    }
                }
                else
                {
                    throw new Exception("Flutter installation failed: 'bin/flutter.bat' not found in C:\\flutter. Please contact support.");
                }

                // 5. Android SDK CLI Tools
                string androidSdkRoot = @"C:\android-sdk";
                bool shouldInstallAndroid = true;

                if (Directory.Exists(androidSdkRoot))
                {
                    Log("Android SDK already exists.");
                    if (OnRequestConfirmation != null)
                    {
                        shouldInstallAndroid = await OnRequestConfirmation("Android SDK is already installed. Reinstall it?");
                    }
                }

                if (shouldInstallAndroid)
                {
                    Status("Downloading Android CLI Tools...");
                    string androidZip = Path.Combine(_tempManager.TempPath, "android-sdk.zip");
                    string androidUrl = "https://dl.google.com/android/repository/commandlinetools-win-14742923_latest.zip";
                    await _downloader.DownloadFileAsync(androidUrl, androidZip, new Progress<double>(p => OnProgress?.Invoke(p)), cancellationToken);

                    Status("Setting up Android SDK...");
                    string androidTemp = Path.Combine(_tempManager.TempPath, "android_temp");
                    await _extractor.ExtractAsync(androidZip, androidTemp, new Progress<double>(p => OnProgress?.Invoke(p)));

                    await Task.Run(() => {
                        string finalCmdlinePath = Path.Combine(androidSdkRoot, "cmdline-tools", "latest");
                        RobustDelete(androidSdkRoot);
                        Directory.CreateDirectory(finalCmdlinePath);

                        string sourceCmdline = Path.Combine(androidTemp, "cmdline-tools");
                        if (Directory.Exists(sourceCmdline))
                        {
                            foreach (string dir in Directory.GetDirectories(sourceCmdline))
                                Directory.Move(dir, Path.Combine(finalCmdlinePath, Path.GetFileName(dir)));
                            foreach (string file in Directory.GetFiles(sourceCmdline))
                                File.Move(file, Path.Combine(finalCmdlinePath, Path.GetFileName(file)));
                        }
                    });
                }

                // 6. Final Steps
                Log("Configuring Android environment...");
                _pathManager.SetUserEnvironmentVariable("ANDROID_HOME", androidSdkRoot);
                Environment.SetEnvironmentVariable("ANDROID_HOME", androidSdkRoot);
                _pathManager.AddToSystemPath(Path.Combine(androidSdkRoot, "platform-tools"));

                Status("Accepting Licenses...");
                string sdkManager = Path.Combine(androidSdkRoot, "cmdline-tools", "latest", "bin", "sdkmanager.bat");
                await _runner.RunProcessAsync("cmd.exe", $"/c echo y | \"{sdkManager}\" --sdk_root=\"{androidSdkRoot}\" \"platform-tools\" \"build-tools;34.0.0\" \"platforms;android-34\"", Log);
                
                Log("Finalizing Flutter setup...");
                string flutterBat = Path.Combine(targetFlutter, "bin", "flutter.bat");
                await _runner.RunProcessAsync("cmd.exe", $"/c echo y | \"{flutterBat}\" doctor --android-licenses", Log);

                Log("Running precache...");
                await _runner.RunProcessAsync(flutterBat, "precache", Log);

                Log("Installation complete! Systems ready.");
                Status("Success!");
            }
            catch (Exception ex)
            {
                Log($"CRITICAL ERROR: {ex.Message}");
                Status("Failed");
                throw;
            }
            finally
            {
                _tempManager.Cleanup();
            }
        }

        private void RobustDelete(string path)
        {
            if (!Directory.Exists(path)) return;
            try 
            {
                var directory = new DirectoryInfo(path) { Attributes = FileAttributes.Normal };
                foreach (var info in directory.GetFileSystemInfos("*", SearchOption.AllDirectories))
                {
                    info.Attributes = FileAttributes.Normal;
                }
                directory.Delete(true);
            }
            catch (Exception ex)
            {
                Log($"Warning: Could not fully clean {path}: {ex.Message}");
            }
        }

        private void Log(string message) => OnLog?.Invoke($"[{DateTime.Now:HH:mm:ss}] {message}");
        private void Status(string message) => OnStatus?.Invoke(message);
    }
}
