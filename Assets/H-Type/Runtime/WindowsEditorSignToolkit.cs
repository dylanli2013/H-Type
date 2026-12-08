#if UNITY_EDITOR_WIN
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor.PackageManager;
using UnityEngine;

namespace ASLSpaceDefense
{
    internal static class WindowsEditorSignToolkit
    {
        private const string WindowsPackage = "edu.gatech.ccg.slrgtk.windows";
        private const string PluginFolder = "Runtime/Plugins/Windows/x86_64";
        private const string RecognizerLibrary = "slrgtk_agnostic.dll";
        private const uint SearchDllLoadDirectory = 0x00000100;
        private const uint SearchDefaultDirectories = 0x00001000;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void LoadRecognizer()
        {
            // The toolkit boots BeforeSceneLoad, and its video DLLs are in a separate package.
            if (GetModuleHandle(RecognizerLibrary) != IntPtr.Zero) return;

            var recognizer = PackageInfo.FindForAssetPath($"Packages/{WindowsPackage}/package.json");
            var video = PackageInfo.FindForAssetPath($"Packages/{WindowsPackage}.video/package.json");
            if (recognizer == null || video == null)
            {
                Debug.LogError("SLR Toolkit requires both the Windows and Windows Video packages.");
                return;
            }

            string recognizerPath = Path.GetFullPath(Path.Combine(recognizer.resolvedPath, PluginFolder, RecognizerLibrary));
            string videoPath = Path.GetFullPath(Path.Combine(video.resolvedPath, PluginFolder));
            IntPtr videoDirectory = AddDllDirectory(videoPath);
            if (videoDirectory == IntPtr.Zero)
            {
                ReportLoadError("add the Windows Video package to the DLL search path");
                return;
            }

            try
            {
                // Keep the native module loaded for this Editor process, including across Play sessions.
                if (LoadLibraryEx(recognizerPath, IntPtr.Zero, SearchDllLoadDirectory | SearchDefaultDirectories) == IntPtr.Zero)
                    ReportLoadError("load the Windows recognizer DLL");
            }
            finally
            {
                RemoveDllDirectory(videoDirectory);
            }
        }

        private static void ReportLoadError(string action)
        {
            int error = Marshal.GetLastWin32Error();
            Debug.LogError($"SLR Toolkit could not {action}. Windows error {error}: {new Win32Exception(error).Message}");
        }

        [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern IntPtr GetModuleHandle(string name);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern IntPtr AddDllDirectory(string directory);

        [DllImport("kernel32.dll", EntryPoint = "LoadLibraryExW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern IntPtr LoadLibraryEx(string fileName, IntPtr reserved, uint flags);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveDllDirectory(IntPtr directory);
    }
}
#endif
