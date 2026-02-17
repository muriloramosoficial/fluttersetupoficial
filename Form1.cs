using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FlutterInstaller.Core;
using System.IO;
using System.Linq;

namespace fluttersetup
{
    public partial class Form1 : Form
    {
        private readonly InstallerCore _core;
        private CancellationTokenSource? _cts;

        public Form1()
        {
            InitializeComponent();
            _core = new InstallerCore();
            
            // Wire up core events
            _core.OnLog += AppendLog;
            _core.OnProgress += UpdateProgress;
            _core.OnStatus += UpdateStatus;
            _core.OnRequestConfirmation = RequestConfirmation;
            
            // Force final white/blue styles programmatically
            this.BackColor = Color.White;

            // Disable button initially with clear messaging
            btnInstall.Enabled = false;
            btnInstall.BackColor = Color.FromArgb(206, 212, 218);
            btnInstall.ForeColor = Color.FromArgb(73, 80, 87);
            btnInstall.Text = "Click sponsor ad to enable →";

            this.Load += Form1_Load;
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            try 
            {
                // Load Official Logo (Horizontal Lockup)
                picLogo.Image = LoadEmbeddedResourceImage("flutter_logo_lockup.png") 
                             ?? LoadEmbeddedResourceImage("flutter_logo_official.png") 
                             ?? LoadEmbeddedResourceImage("flutter_logo.png");

                // Fallback to file system if resource loading failed
                if (picLogo.Image == null)
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string pathLockup = Path.Combine(baseDir, "flutter_logo_lockup.png");
                    if (File.Exists(pathLockup)) picLogo.Image = Image.FromFile(pathLockup);
                }

                // Apply rounded corners to button
                ApplyRoundedRegion(btnInstall, 30);

                // Initialize WebView2 for Ads
                await webViewAds.EnsureCoreWebView2Async();
                
                // Listen for clicks from the WebView
                webViewAds.WebMessageReceived += (s, args) => {
                    string message = args.TryGetWebMessageAsString();
                    if (message == "ad_clicked") {
                        EnableInstallButton();
                    }
                };

                // Example Ad Content with clean light style
                string adContent = $@"
                    <html>
                    <body style='background-color: #f5f7f9; color: #0175C2; font-family: sans-serif; display: flex; flex-direction: column; align-items: center; justify-content: center; height: 100vh; margin: 0; cursor: pointer;' onclick='window.chrome.webview.postMessage(""ad_clicked"")'>
                        <h2 style='text-align: center; color: #02569B;'>Sponsors</h2>
                        <div style='border: 1px solid #0175C2; padding: 20px; text-align: center; border-radius: 12px; background: white; box-shadow: 0 4px 6px rgba(0,0,0,0.05);'>
                            <p style='color: #444;'>Click here to unlock the installer</p>
                            <a href='https://evadav.com' style='color: white; background: #0175C2; padding: 8px 16px; text-decoration: none; border-radius: 6px; display: inline-block; font-weight: bold;' onclick='event.stopPropagation(); window.chrome.webview.postMessage(""ad_clicked"")'>Visit EvaDav</a>
                        </div>
                        <p style='font-size: 11px; margin-top: 25px; color: #888;'>Flutter Setup</p>
                    </body>
                    </html>";
                
                webViewAds.NavigateToString(adContent);
            }
            catch (Exception ex)
            {
                AppendLog("Warning: WebView2 could not be initialized. " + ex.Message);
                // Fail-safe: if WebView fails, enable button to not block user
                EnableInstallButton();
            }
        }

        private void EnableInstallButton()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(EnableInstallButton));
                return;
            }

            // Only proceed if the button is not already enabled for installation
            if (btnInstall.Enabled && btnInstall.Text == "INSTALL") return;

            btnInstall.Enabled = true;
            btnInstall.BackColor = Color.FromArgb(1, 117, 194);
            btnInstall.ForeColor = Color.White;
            btnInstall.Text = "INSTALL";
            ApplyRoundedRegion(btnInstall, 30);
            AppendLog("Sponsor requirement met. Ready to install.");
        }

        private async void btnInstall_Click(object sender, EventArgs e)
        {
            if (btnInstall.Text == "CANCEL")
            {
                _cts?.Cancel();
                btnInstall.Enabled = false;
                return;
            }

            try
            {
                btnInstall.Text = "CANCEL";
                btnInstall.BackColor = Color.IndianRed;
                txtLogs.Clear();
                progressBar.Value = 0;

                _cts = new CancellationTokenSource();
                await _core.RunAsync(_cts.Token);

                btnInstall.Text = "COMPLETED";
                btnInstall.Enabled = false;
                btnInstall.BackColor = Color.FromArgb(40, 167, 69);
                btnInstall.ForeColor = Color.White;
                
                MessageBox.Show("Flutter SDK and Android SDK installed successfully!\n\nPlease restart your terminal to use Flutter commands.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred during installation: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnInstall.Text = "TRY AGAIN";
                btnInstall.BackColor = Color.FromArgb(1, 117, 194);
                btnInstall.ForeColor = Color.White;
                btnInstall.Enabled = true;
            }
        }

        private void AppendLog(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(AppendLog), message);
                return;
            }
            
            txtLogs.AppendText(message + Environment.NewLine);
            txtLogs.SelectionStart = txtLogs.Text.Length;
            txtLogs.ScrollToCaret();
        }

        private void UpdateProgress(double progress)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<double>(UpdateProgress), progress);
                return;
            }

            progressBar.Value = (int)Math.Clamp(progress, 0, 100);
        }

        private void UpdateStatus(string status)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(UpdateStatus), status);
                return;
            }

            lblStatus.Text = status;
        }

        private async Task<bool> RequestConfirmation(string message)
        {
            if (InvokeRequired)
            {
                return await (Task<bool>)Invoke(new Func<Task<bool>>(() => RequestConfirmation(message)));
            }

            var result = MessageBox.Show(message, "Flutter Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            return result == DialogResult.Yes;
        }

        private void ApplyRoundedRegion(Control control, int radius)
        {
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(control.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(control.Width - radius, control.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, control.Height - radius, radius, radius, 90, 90);
            path.CloseAllFigures();
            control.Region = new Region(path);
        }

        private Image? LoadEmbeddedResourceImage(string filename)
        {
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                // Namespaces in .NET are usually the project name, but let's try finding it
                string resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith(filename, StringComparison.InvariantCultureIgnoreCase)) ?? "";

                if (string.IsNullOrEmpty(resourceName)) return null;

                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null) return null;
                    return Image.FromStream(stream);
                }
            }
            catch { return null; }
        }
    }
}
