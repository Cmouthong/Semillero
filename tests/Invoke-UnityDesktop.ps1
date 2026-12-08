[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$UnityEditorPath,
    [Parameter(Mandatory)][string[]]$Arguments,
    [int]$TimeoutMs = 180000
)

$ErrorActionPreference = 'Stop'
if (-not ('MoCapTestDesktop' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

public static class MoCapTestDesktop
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int Size;
        public string Reserved, Desktop, Title;
        public int X, Y, Width, Height, XChars, YChars, Fill, Flags;
        public short Show, ReservedCount;
        public IntPtr ReservedBytes, Input, Output, Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public IntPtr Process, Thread;
        public uint ProcessId, ThreadId;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, uint flags, uint access, IntPtr security);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcess(string exe, StringBuilder args, IntPtr processSecurity, IntPtr threadSecurity,
        bool inherit, uint flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInfo process);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(IntPtr process, uint exitCode);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(IntPtr process, out uint code);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    public static int Run(string exe, string args, int timeoutMs)
    {
        string name = "MoCapH021-" + Guid.NewGuid().ToString("N");
        // Read/write objects and create windows/menus. Do not request SWITCHDESKTOP.
        IntPtr desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x87, IntPtr.Zero);
        if (desktop == IntPtr.Zero) throw new Win32Exception();
        try
        {
            var startup = new StartupInfo();
            startup.Size = Marshal.SizeOf(startup);
            startup.Desktop = @"WinSta0\" + name;
            var command = new StringBuilder("\"" + exe + "\" " + args);
            ProcessInfo process;
            if (!CreateProcess(exe, command, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, null, ref startup, out process))
                throw new Win32Exception();
            try
            {
                uint wait = WaitForSingleObject(process.Process, (uint)timeoutMs);
                if (wait == 258)
                {
                    if (!TerminateProcess(process.Process, 1)) throw new Win32Exception();
                    WaitForSingleObject(process.Process, 10000);
                    throw new TimeoutException("Unity did not exit on the isolated desktop.");
                }
                uint code;
                if (wait != 0 || !GetExitCodeProcess(process.Process, out code)) throw new Win32Exception();
                return unchecked((int)code);
            }
            finally
            {
                CloseHandle(process.Thread);
                CloseHandle(process.Process);
            }
        }
        finally { CloseDesktop(desktop); }
    }
}
'@
}
[MoCapTestDesktop]::Run($UnityEditorPath, ($Arguments -join ' '), $TimeoutMs)
