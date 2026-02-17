using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace FlutterInstaller.Core
{
    public class PathManager
    {
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;
        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);

        public void AddToSystemPath(string pathToAdd)
        {
            if (IsInPath(pathToAdd)) return;

            string keyName = @"System\CurrentControlSet\Control\Session Manager\Environment";
            using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(keyName, true))
            {
                if (key == null) throw new InvalidOperationException("Could not open registry key.");

                string? currentPath = key.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                
                string newPath = currentPath == null || currentPath.Length == 0 ? pathToAdd : (currentPath.EndsWith(";") ? currentPath + pathToAdd : currentPath + ";" + pathToAdd);
                key.SetValue("Path", newPath, RegistryValueKind.ExpandString);
                BroadcastPathChange();
            }
        }

        public bool IsInPath(string pathToCheck)
        {
            string keyName = @"System\CurrentControlSet\Control\Session Manager\Environment";
            using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(keyName, false))
            {
                if (key == null) return false;
                string? currentPath = key.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                return currentPath != null && currentPath.Contains(pathToCheck, StringComparison.OrdinalIgnoreCase);
            }
        }

        public void SetUserEnvironmentVariable(string name, string value)
        {
            Environment.SetEnvironmentVariable(name, value, EnvironmentVariableTarget.Machine);
            BroadcastPathChange();
        }

        private void BroadcastPathChange()
        {
            SendMessageTimeout(HWND_BROADCAST, WM_SETTINGCHANGE, IntPtr.Zero, "Environment", SMTO_ABORTIFHUNG, 5000, out _);
        }
    }
}
