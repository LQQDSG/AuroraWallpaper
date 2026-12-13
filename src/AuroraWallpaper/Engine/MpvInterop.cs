using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AuroraWallpaper.Engine;

/// <summary>
/// libmpv-2.dll 原生 P/Invoke 封装（LGPL-2.1+ 动态链接）。
/// 不依赖用户安装 VLC、Lively 或 Wallpaper Engine。
/// </summary>
internal static class MpvInterop
{
    private const string DllName = "libmpv-2.dll";

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr mpv_create();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int mpv_initialize(IntPtr ctx);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void mpv_terminate_destroy(IntPtr ctx);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_set_option_string(IntPtr ctx, byte[] name, byte[] data);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_set_property_string(IntPtr ctx, byte[] name, byte[] data);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_command(IntPtr ctx, IntPtr[] args);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr mpv_error_string(int error);

    private static byte[] ToUtf8NullTerminated(string text)
    {
        int byteCount = Encoding.UTF8.GetByteCount(text);
        var bytes = new byte[byteCount + 1];
        Encoding.UTF8.GetBytes(text, 0, text.Length, bytes, 0);
        bytes[byteCount] = 0;
        return bytes;
    }

    public static int SetOptionString(IntPtr ctx, string name, string value)
    {
        return mpv_set_option_string(ctx, ToUtf8NullTerminated(name), ToUtf8NullTerminated(value));
    }

    public static int SetPropertyString(IntPtr ctx, string name, string value)
    {
        return mpv_set_property_string(ctx, ToUtf8NullTerminated(name), ToUtf8NullTerminated(value));
    }

    public static int Command(IntPtr ctx, params string[] args)
    {
        var ptrs = new IntPtr[args.Length + 1];
        var allocated = new IntPtr[args.Length];
        try
        {
            for (int i = 0; i < args.Length; i++)
            {
                byte[] utf8 = ToUtf8NullTerminated(args[i]);
                IntPtr mem = Marshal.AllocHGlobal(utf8.Length);
                Marshal.Copy(utf8, 0, mem, utf8.Length);
                ptrs[i] = mem;
                allocated[i] = mem;
            }
            ptrs[args.Length] = IntPtr.Zero;
            return mpv_command(ctx, ptrs);
        }
        finally
        {
            foreach (var mem in allocated)
            {
                if (mem != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(mem);
                }
            }
        }
    }

    public static string GetErrorString(int code)
    {
        IntPtr ptr = mpv_error_string(code);
        return ptr == IntPtr.Zero ? $"mpv error {code}" : (Marshal.PtrToStringUTF8(ptr) ?? $"mpv error {code}");
    }
}
