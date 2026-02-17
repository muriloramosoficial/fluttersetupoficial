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
                
                // 1. Detect clicks that open new windows (Standard for Ads)
                webViewAds.CoreWebView2.NewWindowRequested += (s, args) => {
                    EnableInstallButton();
                };

                // 2. Listen for clicks via postMessage (Fallback)
                webViewAds.WebMessageReceived += (s, args) => {
                    string message = args.TryGetWebMessageAsString();
                    if (message == "ad_clicked") {
                        EnableInstallButton();
                    }
                };

                // Real Ad Content (A-Ads)
                string adContent = $@"
                    <html>
                    <body style='background-color: #f5f7f9; margin: 0; display: flex; align-items: center; justify-content: center; height: 100vh; overflow: hidden;'>
                        <div id='ad-container' style='width: 300px; height: 600px; position: relative;'>
                            <!-- Transparent overlay to catch initial clicks if the iframe doesn't -->
                            <div id='click-overlay' style='position: absolute; top: 0; left: 0; width: 100%; height: 100%; z-index: 100000; cursor: pointer;'></div>
                            
                            <iframe id='ad-frame' data-aa='2427753' src='https://ad.a-ads.com/2427753/?size=300x600'
                                    style='border:0; padding:0; width:300px; height:600px; overflow:hidden; display: block;'></iframe>
                        </div>
                        
                        <script>
                            const overlay = document.getElementById('click-overlay');
                            const container = document.getElementById('ad-container');

                            // Click on overlay triggers unlock and hides itself to allow ad interaction
                            overlay.onclick = function() {{
                                window.chrome.webview.postMessage(""ad_clicked"");
                                overlay.style.display = 'none';
                            }};

                            // Focus tracking: if the window loses focus to an iframe, it's a click
                            window.onblur = function() {{
                                if (document.activeElement.tagName === 'IFRAME') {{
                                    window.chrome.webview.postMessage(""ad_clicked"");
                                }}
                            }};
                        </script>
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
