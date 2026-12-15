using System.Runtime.InteropServices;

namespace MDRegUI.Infrastructure
{
    public static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "GetSystemMetrics")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("kernel32.dll", EntryPoint = "GetACP")]
        public static extern uint GetACP();

        [DllImport("winmm.dll", EntryPoint = "waveOutGetNumDevs")]
        public static extern uint waveOutGetNumDevs();

        [DllImport("kernel32.dll", EntryPoint = "DeleteFileW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DeleteFile(string name);
    }
}
