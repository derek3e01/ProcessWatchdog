using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace ProcessWatchdog
{
    /// <summary>Details read from a .lnk shortcut.</summary>
    internal sealed class ShortcutInfo
    {
        public string? TargetPath { get; set; }
        public string? Arguments { get; set; }
        public string? WorkingDirectory { get; set; }
        public bool RunAsAdministrator { get; set; }
    }

    /// <summary>Reads shortcut data and detects "run as administrator" settings.</summary>
    internal static class ShellItemInspector
    {
        private const uint SLDF_RUNAS_USER = 0x00002000;
        private const uint SLGP_RAWPATH = 0x4;

        public static ShortcutInfo? ReadShortcut(string lnkPath)
        {
            object? link = null;
            try
            {
                link = new ShellLink();
                ((IPersistFile)link).Load(lnkPath, 0);

                var sl = (IShellLinkW)link;
                var info = new ShortcutInfo();

                var sb = new StringBuilder(1024);
                sl.GetPath(sb, sb.Capacity, IntPtr.Zero, SLGP_RAWPATH);
                info.TargetPath = sb.Length > 0 ? sb.ToString() : null;

                sb.Clear();
                sl.GetArguments(sb, sb.Capacity);
                info.Arguments = sb.Length > 0 ? sb.ToString() : null;

                sb.Clear();
                sl.GetWorkingDirectory(sb, sb.Capacity);
                info.WorkingDirectory = sb.Length > 0 ? sb.ToString() : null;

                if (link is IShellLinkDataList dl && dl.GetFlags(out var flags) == 0)
                    info.RunAsAdministrator = (flags & SLDF_RUNAS_USER) != 0;

                return info;
            }
            catch (Exception ex) when (ex is COMException || ex is IOException || ex is InvalidCastException || ex is UnauthorizedAccessException)
            {
                return null;
            }
            finally
            {
                if (link != null && Marshal.IsComObject(link)) Marshal.ReleaseComObject(link);
            }
        }

        /// <summary>Checks the AppCompatFlags Layers entries (current user and all users) for RUNASADMIN.</summary>
        public static bool HasCompatRunAsAdmin(string? exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath)) return false;
            string full;
            try { full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(exePath)); }
            catch (Exception) { return false; }

            const string layers = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";
            foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
            {
                foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    try
                    {
                        using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                        using var key = baseKey.OpenSubKey(layers, false);
                        if (key?.GetValue(full) is string value &&
                            value.IndexOf("RUNASADMIN", StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
                    }
                    catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException)
                    {
                        // Unreadable hive: treat as not set.
                    }
                }
            }
            return false;
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
            [PreserveSig] int GetIDList(out IntPtr ppidl);
            [PreserveSig] int SetIDList(IntPtr pidl);
            [PreserveSig] int GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
            [PreserveSig] int SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            [PreserveSig] int GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
            [PreserveSig] int SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            [PreserveSig] int GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
            [PreserveSig] int SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            [PreserveSig] int GetHotkey(out short pwHotkey);
            [PreserveSig] int SetHotkey(short wHotkey);
            [PreserveSig] int GetShowCmd(out int piShowCmd);
            [PreserveSig] int SetShowCmd(int iShowCmd);
            [PreserveSig] int GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
            [PreserveSig] int SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            [PreserveSig] int SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
            [PreserveSig] int Resolve(IntPtr hwnd, uint fFlags);
            [PreserveSig] int SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport, Guid("45E2B4AE-B1C3-11D0-B92F-00A0C90312E1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkDataList
        {
            [PreserveSig] int AddDataBlock(IntPtr pDataBlock);
            [PreserveSig] int CopyDataBlock(uint dwSig, out IntPtr ppDataBlock);
            [PreserveSig] int RemoveDataBlock(uint dwSig);
            [PreserveSig] int GetFlags(out uint pdwFlags);
            [PreserveSig] int SetFlags(uint dwFlags);
        }

        [ComImport, Guid("0000010B-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPersistFile
        {
            void GetClassID(out Guid pClassID);
            [PreserveSig] int IsDirty();
            void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
            void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
            void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
            void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
        }
    }
}
