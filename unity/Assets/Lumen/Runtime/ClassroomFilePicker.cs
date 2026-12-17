#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;

namespace Lumen.Runtime
{
    internal static class ClassroomFilePicker
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFile
        {
            public int size;
            public IntPtr owner, instance;
            public string filter;
            public IntPtr customFilter;
            public int customFilterSize, filterIndex;
            public IntPtr file;
            public int fileSize;
            public IntPtr fileTitle;
            public int fileTitleSize;
            public string initialDirectory, title;
            public int flags;
            public short fileOffset, extensionOffset;
            public string extension;
            public IntPtr userData, hook, template, reserved;
            public int reservedSize, extendedFlags;
        }
        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern bool GetOpenFileNameW(ref OpenFile file);
        [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();

        public static string Choose()
        {
            const int capacity = 4096;
            var buffer = Marshal.AllocHGlobal(capacity * 2);
            try
            {
                Marshal.WriteInt16(buffer, 0);
                var file = new OpenFile { size = Marshal.SizeOf(typeof(OpenFile)), owner = GetActiveWindow(),
                    filter = "Školské učivo (*.zip)\0*.zip\0\0", filterIndex = 1, file = buffer, fileSize = capacity,
                    title = "Vyber učivo od učiteľa", extension = "zip", flags = 0x80000 | 0x1000 | 0x800 | 0x8 };
                return GetOpenFileNameW(ref file) ? Marshal.PtrToStringUni(buffer) : null;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
    }
}
#endif
