using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed class CustomPhotoPicker : MonoBehaviour
{
    public Action<string> Result;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void SugarPickPhoto(string receiver);
#endif
    public void Browse()
    {
#if UNITY_EDITOR
        Receive(UnityEditor.EditorUtility.OpenFilePanelWithFilters("Choose your background", "", new[] { "Photo", "jpg,jpeg,png" }));
#elif UNITY_WEBGL
        SugarPickPhoto(gameObject.name);
#elif UNITY_ANDROID
        using (var picker = new AndroidJavaClass("com.sugarrush.PhotoChooser"))
            picker.CallStatic("open", gameObject.name);
#elif UNITY_STANDALONE_WIN
        var buffer = Marshal.AllocHGlobal(65536);
        try {
            Marshal.WriteInt16(buffer, 0);
            var dialog = new OpenFile { size = Marshal.SizeOf(typeof(OpenFile)), file = buffer, maxFile = 32768,
                filter = "Photos\0*.jpg;*.jpeg;*.png\0\0", flags = 0x1808 };
            Receive(GetOpenFileNameW(ref dialog) ? Marshal.PtrToStringUni(buffer) : "");
        } finally { Marshal.FreeHGlobal(buffer); }
#else
        Receive("!unsupported");
#endif
    }

    [UnityEngine.Scripting.Preserve]
    public void Receive(string path)
    {
        try { Result?.Invoke(path); }
        finally {
#if (UNITY_WEBGL || UNITY_ANDROID) && !UNITY_EDITOR
            if (!string.IsNullOrEmpty(path) && path[0] != '!' && File.Exists(path)) File.Delete(path);
#endif
        }
    }

    // Inspect encoded dimensions before asking Unity to allocate the decoded texture.
    public static bool Fits(byte[] data)
    {
        int w = 0, h = 0;
        if (data.Length >= 24 && data[0] == 137 && data[1] == 80 && data[2] == 78 && data[3] == 71) {
            for (int i = 0; i < 4; i++) { w = (w << 8) | data[16+i]; h = (h << 8) | data[20+i]; }
        } else if (data.Length > 4 && data[0] == 255 && data[1] == 216) {
            int p = 2;
            while (p + 8 < data.Length && data[p++] == 255) {
                while (p < data.Length && data[p] == 255) p++;
                if (p + 7 >= data.Length) break;
                int marker = data[p++], len = data[p] * 256 + data[p+1];
                if (marker == 0xda || len < 2 || len > data.Length - p) break;
                if (marker >= 0xc0 && marker <= 0xc3) {
                    h = data[p+3] * 256 + data[p+4]; w = data[p+5] * 256 + data[p+6]; break;
                }
                p += len;
            }
        }
        return w > 0 && h > 0 && w <= 8192 && h <= 8192 && (long)w*h <= 20000000;
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct OpenFile {
        public int size;
        public IntPtr owner, instance;
        public string filter;
        public IntPtr custom;
        public int maxCustom, index;
        public IntPtr file;
        public int maxFile;
        public IntPtr titleBuffer;
        public int maxTitle;
        public string initialDir, title;
        public int flags;
        public short offset, extension;
        public string defaultExt;
        public IntPtr data, hook, template, reserved;
        public int reserved2, flagsEx;
    }
    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern bool GetOpenFileNameW(ref OpenFile dialog);
#endif
}
