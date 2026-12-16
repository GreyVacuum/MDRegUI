using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MDRegUI.Infrastructure;
using MDRegUI.Localization;

namespace MDRegUI.ViewModel.Tasks
{
    // ====================================================================
    //  系统诊断（只读）——9 项，逻辑逐行移植自上游
    // ====================================================================

    public sealed class BasicInfoTask : TaskBase
    {
        public override string TaskId { get { return "BasicInfo"; } }
        public override string DescriptionKey { get { return "Task_BasicInfo"; } }

        public override void DoWork(TaskContext ctx)
        {
            // ComputerInfo 在 net40 位于 Microsoft.VisualBasic —— 改用等价 WMI-free 方式：
            // OS 名称经 Environment.OSVersion 组装；物理内存经 GlobalMemoryStatusEx。
            string osName = GetOsName();
            this.Info(Strings.F("BasicInfoTask_OperatingSystem", osName, Environment.OSVersion.Version.ToString()));

            uint codepage = NativeMethods.GetACP();
            this.Info(Strings.F("BasicInfoTask_CurrentAnsiCodePage", codepage.ToString()));

            ulong total, available;
            GetPhysicalMemory(out total, out available);
            this.Info(Strings.F("BasicInfoTask_PhysicalMemory",
                total / 1073741824.0, available / 1073741824.0));
        }

        private static string GetOsName()
        {
            // 与上游 ComputerInfo.OSFullName 的语义近似（上游返回 "Microsoft Windows xxx"）
            var v = Environment.OSVersion;
            string name = "Microsoft Windows";
            if (v.Version.Major == 10) { name = v.Version.Build >= 22000 ? "Microsoft Windows 11" : "Microsoft Windows 10"; }
            else if (v.Version.Major == 6)
            {
                if (v.Version.Minor == 1) { name = "Microsoft Windows 7"; }
                else if (v.Version.Minor == 2) { name = "Microsoft Windows 8"; }
                else if (v.Version.Minor == 3) { name = "Microsoft Windows 8.1"; }
                else { name = "Microsoft Windows Vista"; }
            }
            return name + " " + v.VersionString;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private static void GetPhysicalMemory(out ulong total, out ulong available)
        {
            var status = new MEMORYSTATUSEX();
            status.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            total = 0; available = 0;
            if (GlobalMemoryStatusEx(ref status))
            {
                total = status.ullTotalPhys;
                available = status.ullAvailPhys;
            }
        }

        private void Info(string text) { TaskReporter.Info(this, text); }
    }

    public sealed class RuntimeComponentTask : TaskBase
    {
        public override string TaskId { get { return "RuntimeComponent"; } }
        public override string DescriptionKey { get { return "Task_RuntimeComponent"; } }

        private const int NET_FRAMEWORK_4_8_RELEASE_KEY = 528040;

        public override void DoWork(TaskContext ctx)
        {
            string net4 = GetInstalledNetFramework4VersionString();
            if (net4 == null)
            {
                this.Error(Strings.T("RuntimeComponentTask_DotNet4NotInstalled"));
            }
            else
            {
                this.Info(Strings.F("RuntimeComponentTask_DotNet4Installed", net4));
            }

            int? net45plus = GetInstalledNetFramework45VersionNumber();
            bool isDotNet45Installed = net45plus.GetValueOrDefault() >= NET_FRAMEWORK_4_8_RELEASE_KEY;
            if (!isDotNet45Installed)
            {
                this.Error(Strings.T("RuntimeComponentTask_DotNet4VersionTooLow"));
            }

            bool isXna4Installed = IsXNAFramework4Installed();
            this.Info(isXna4Installed
                ? Strings.T("RuntimeComponentTask_Xna4Installed")
                : Strings.T("RuntimeComponentTask_Xna4NotInstalled"));
        }

        private static int? GetInstalledNetFramework45VersionNumber()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", false))
                {
                    object installValue = key == null ? null : key.GetValue("Release");
                    return installValue != null ? Convert.ToInt32(installValue, CultureInfo.InvariantCulture) : (int?)null;
                }
            }
            catch (Exception) { return null; }
        }

        private static string GetInstalledNetFramework4VersionString()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", false))
                {
                    object versionValue = key == null ? null : key.GetValue("Version");
                    return versionValue as string;
                }
            }
            catch (Exception) { return null; }
        }

        private static bool IsXNAFramework4Installed()
        {
            try
            {
                // RegistryKey 持有原生句柄，必须用 using 释放；此前此处泄漏两个句柄。
                using (var HKLM_32 = Microsoft.Win32.RegistryKey.OpenBaseKey(
                    Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry32))
                using (var xnaKey = HKLM_32.OpenSubKey(@"SOFTWARE\Microsoft\XNA\Framework\v4.0"))
                {
                    object installValue = xnaKey == null ? null : xnaKey.GetValue("Installed");
                    return installValue != null && Convert.ToInt32(installValue, CultureInfo.InvariantCulture) == 1;
                }
            }
            catch (Exception) { return false; }
        }

        private void Error(string text) { TaskReporter.Error(this, text); }
        private void Info(string text) { TaskReporter.Info(this, text); }
    }

    public sealed class EncodingCheckTask : TaskBase
    {
        public override string TaskId { get { return "EncodingCheck"; } }
        public override string DescriptionKey { get { return "Task_EncodingCheck"; } }

        public override void DoWork(TaskContext ctx)
        {
            uint codepage = NativeMethods.GetACP();
            if (codepage == 65001)
            {
                TaskReporter.Warn(this, Strings.T("EncodingCheckTask_Utf8Warning"));
            }
        }
    }

    public sealed class PathCheckTask : TaskBase
    {
        public override string TaskId { get { return "PathCheck"; } }
        public override string DescriptionKey { get { return "Task_PathCheck"; } }

        public override void DoWork(TaskContext ctx)
        {
            this.DoPathLengthCheck(ctx.GameDir);
            this.DoLongPathAwarenessCheck(ctx);
        }

        private void DoPathLengthCheck(string gameDir)
        {
            // 与上游一致：转 ANSI 后不超过 130 字节
            byte[] ansiBytes = Encoding.Convert(Encoding.Unicode, Encoding.Default, Encoding.Unicode.GetBytes(gameDir));
            if (ansiBytes.Count() > 130)
            {
                throw new LocalizedException(Strings.T("PathCheckTask_PathTooLong"));
            }

            if (gameDir.Contains(@"%"))
            {
                TaskReporter.Error(this, Strings.T("PathCheckTask_PathContainsPercent"));
            }
        }

        private void DoLongPathAwarenessCheck(TaskContext ctx)
        {
            if (Environment.OSVersion.Version.CompareTo(new Version(10, 0, 14393)) < 0)
            {
                TaskReporter.Warn(this, Strings.T("LongPathAwarenessTask_OsVersionTooLow"));
                return;
            }

            const string keyPath = @"SYSTEM\CurrentControlSet\Control\FileSystem";
            const string valueName = "LongPathsEnabled";

            bool longPathsEnabled;
            using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(keyPath))
            {
                object val = key == null ? null : key.GetValue(valueName);
                longPathsEnabled = val != null && Convert.ToInt32(val, CultureInfo.InvariantCulture) == 1;
            }

            if (longPathsEnabled)
            {
                TaskReporter.Info(this, Strings.T("LongPathAwarenessTask_AlreadyEnabled"));
                return;
            }

            // 修改类：先备份原值再写（可还原）
            ctx.Backup.SnapshotRegistryValue(this.TaskId, "HKLM", keyPath, valueName, Strings.T("Backup_Desc_LongPaths"));

            using (var writableKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(keyPath, true))
            {
                if (writableKey == null)
                {
                    TaskReporter.Error(this, Strings.T("LongPathAwarenessTask_RegistryKeyUnavailable"));
                    return;
                }
                TaskReporter.Warn(this, Strings.T("LongPathAwarenessTask_Disabled"));
                writableKey.SetValue(valueName, 1, Microsoft.Win32.RegistryValueKind.DWord);
                TaskReporter.Info(this, Strings.T("LongPathAwarenessTask_Fixed"));
            }
        }
    }

    public sealed class QResTask : TaskBase
    {
        public override string TaskId { get { return "QRes"; } }
        public override string DescriptionKey { get { return "Task_QRes"; } }

        public override void DoWork(TaskContext ctx)
        {
            string qresPath = System.IO.Path.Combine(ctx.GameDir, "qres.dat");
            byte[] qresOldVersionSha2 = HexToByteArray("D9BB2BFA4A3F1FADA6514E1AE7741439C3B85530F519BBABC03B4557B5879138");
            using (var hash = System.Security.Cryptography.SHA256.Create())
            {
                try
                {
                    // 纯只读校验：以只读+共享方式打开，避免索取独占写锁；
                    // 游戏正在运行占用 qres.dat 时也能完成哈希检查，不会误报失败。
                    using (var file = new System.IO.FileStream(qresPath, System.IO.FileMode.Open,
                        System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite))
                    {
                        byte[] digest = hash.ComputeHash(file);
                        if (digest.SequenceEqual(qresOldVersionSha2))
                        {
                            TaskReporter.Warn(this, Strings.T("QResTask_UnfixedQRes"));
                        }
                    }
                }
                catch (Exception ex)
                {
                    TaskReporter.Warn(this, Strings.F("QResTask_CheckFailed", ex.Message));
                }
            }
        }

        private static byte[] HexToByteArray(string hex)
        {
            return Enumerable.Range(0, hex.Length)
                .Where(x => x % 2 == 0)
                .Select(x => Convert.ToByte(hex.Substring(x, 2), 16))
                .ToArray();
        }
    }

    public sealed class FalsePositiveTask : TaskBase
    {
        public override string TaskId { get { return "FalsePositive"; } }
        public override string DescriptionKey { get { return "Task_FalsePositive"; } }

        public override void DoWork(TaskContext ctx)
        {
            foreach (string avExe in Config.AppConfig.Current.VulnerableAvExes)
            {
                string avExeReplaced = avExe.Replace('/', System.IO.Path.DirectorySeparatorChar);
                if (!System.IO.File.Exists(System.IO.Path.Combine(ctx.GameDir, avExeReplaced)))
                {
                    throw new LocalizedException(Strings.F("FalsePositiveTask_FileNotFound", avExeReplaced));
                }
            }
        }
    }

    public sealed class SpeakerNumTask : TaskBase
    {
        public override string TaskId { get { return "SpeakerNum"; } }
        public override string DescriptionKey { get { return "Task_SpeakerNum"; } }

        public override void DoWork(TaskContext ctx)
        {
            uint num = NativeMethods.waveOutGetNumDevs();
            if (num == 0)
            {
                throw new LocalizedException(Strings.T("SpeakerNumTask_NoAudioDevice"));
            }
            TaskReporter.Info(this, Strings.F("SpeakerNumTask_AudioDevicesFound", num));
        }
    }

    public sealed class NetworkInterfaceTask : TaskBase
    {
        public override string TaskId { get { return "NetworkInterface"; } }
        public override string DescriptionKey { get { return "Task_NetworkInterface"; } }

        public override void DoWork(TaskContext ctx)
        {
            var interfaceIPv4s = new List<KeyValuePair<string, List<System.Net.IPAddress>>>();

            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                var ipv4s = new List<System.Net.IPAddress>();
                if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211
                    || ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet)
                {
                    foreach (var ip in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            ipv4s.Add(ip.Address);
                        }
                    }
                }
                if (ipv4s.Count > 0)
                {
                    interfaceIPv4s.Add(new KeyValuePair<string, List<System.Net.IPAddress>>(ni.Name, ipv4s));
                }
            }

            if (interfaceIPv4s.Count > 1)
            {
                var ips = new StringBuilder();
                foreach (var kv in interfaceIPv4s)
                {
                    foreach (var addr in kv.Value)
                    {
                        ips.Append("\n" + kv.Key + " --- " + addr.ToString());
                    }
                }
                TaskReporter.Warn(this, Strings.F("NetworkInterfaceTask_MultipleNetworkCards", ips.ToString()));
            }
        }
    }

    public sealed class DirectXRuntimeTask : TaskBase
    {
        public override string TaskId { get { return "DirectXRuntime"; } }
        public override string DescriptionKey { get { return "Task_DirectXRuntime"; } }

        private static readonly string[] dllNames = new string[] {
            "d3dcompiler_33.dll", "d3dcompiler_34.dll", "d3dcompiler_35.dll", "d3dcompiler_36.dll", "D3DCompiler_37.dll", "D3DCompiler_38.dll", "D3DCompiler_39.dll", "D3DCompiler_40.dll", "D3DCompiler_41.dll", "D3DCompiler_42.dll", "D3DCompiler_43.dll",
            "d3dcsx_42.dll", "d3dcsx_43.dll",
            "d3dx10.dll", "d3dx10_33.dll", "d3dx10_34.dll", "d3dx10_35.dll", "d3dx10_36.dll", "d3dx10_37.dll", "d3dx10_38.dll", "d3dx10_39.dll", "d3dx10_40.dll", "d3dx10_41.dll", "d3dx10_42.dll", "d3dx10_43.dll",
            "d3dx11_42.dll", "d3dx11_43.dll",
            "d3dx9_24.dll", "d3dx9_25.dll", "d3dx9_26.dll", "d3dx9_27.dll", "d3dx9_28.dll", "d3dx9_29.dll", "d3dx9_30.dll", "d3dx9_31.dll", "d3dx9_32.dll", "d3dx9_33.dll", "d3dx9_34.dll", "d3dx9_35.dll", "d3dx9_36.dll", "d3dx9_37.dll", "d3dx9_38.dll", "d3dx9_39.dll", "d3dx9_40.dll", "d3dx9_41.dll", "d3dx9_42.dll", "d3dx9_43.dll",
            "x3daudio1_0.dll", "x3daudio1_1.dll", "x3daudio1_2.dll", "X3DAudio1_3.dll", "X3DAudio1_4.dll", "X3DAudio1_5.dll", "X3DAudio1_6.dll", "X3DAudio1_7.dll",
            "xactengine2_0.dll", "xactengine2_1.dll", "xactengine2_10.dll", "xactengine2_2.dll", "xactengine2_3.dll", "xactengine2_4.dll", "xactengine2_5.dll", "xactengine2_6.dll", "xactengine2_7.dll", "xactengine2_8.dll", "xactengine2_9.dll", "xactengine3_0.dll", "xactengine3_1.dll", "xactengine3_2.dll", "xactengine3_3.dll", "xactengine3_4.dll", "xactengine3_5.dll", "xactengine3_6.dll", "xactengine3_7.dll",
            "XAPOFX1_0.dll", "XAPOFX1_1.dll", "XAPOFX1_2.dll", "XAPOFX1_3.dll", "XAPOFX1_4.dll", "XAPOFX1_5.dll",
            "XAudio2_0.dll", "XAudio2_1.dll", "XAudio2_2.dll", "XAudio2_3.dll", "XAudio2_4.dll", "XAudio2_5.dll", "XAudio2_6.dll", "XAudio2_7.dll",
            "xinput1_1.dll", "xinput1_2.dll", "xinput1_3.dll", "xinput9_1_0.dll",
        };

        public override void DoWork(TaskContext ctx)
        {
            var sysFolders = new HashSet<string>
            {
                Environment.GetFolderPath(Environment.SpecialFolder.SystemX86),
                Environment.GetFolderPath(Environment.SpecialFolder.System),
            };

            foreach (string sysFolder in sysFolders)
            {
                foreach (string dllName in dllNames)
                {
                    if (!System.IO.File.Exists(System.IO.Path.Combine(sysFolder, dllName)))
                    {
                        throw new LocalizedException(Strings.F("DirectXRuntimeTask_NotInstalled", dllName));
                    }
                }
            }
        }
    }
}
