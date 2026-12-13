#if UNITY_STANDALONE_OSX
using System;
using System.Runtime.InteropServices;
using UnityEngine;

// 창 테두리와 제목 표시줄을 제외한 게임 영역만 16:9로 제한한다.
internal sealed class MacGameWindow : MonoBehaviour
{
    Vector2Int lastSize;
    float applyAt = float.PositiveInfinity;

    void Update()
    {
        if (Screen.fullScreenMode != FullScreenMode.Windowed)
        {
            lastSize = default;
            applyAt = float.PositiveInfinity;
            return;
        }

        // 전체화면 전환 중에는 macOS가 창의 크기를 여러 번 바꾼다.
        var size = new Vector2Int(Screen.width, Screen.height);
        if (size != lastSize)
        {
            lastSize = size;
            applyAt = Time.unscaledTime + 0.15f;
        }
        if (Time.unscaledTime < applyAt) return;
        applyAt = ApplyAspect() ? float.PositiveInfinity : Time.unscaledTime + 0.15f;
    }

    static bool ApplyAspect()
    {
        var app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
        var window = Send(app, sel_registerName("mainWindow"));
        if (window == IntPtr.Zero || SendBool(window, sel_registerName("inLiveResize"))) return false;
        const long fullScreenMask = 1L << 14;
        if ((Send(window, sel_registerName("styleMask")).ToInt64() & fullScreenMask) != 0) return false;

        // AppKit이 드래그 중 비율을 유지한다. 저장된 창의 초기 크기도 별도로 맞춘다.
        var view = Send(window, sel_registerName("contentView"));
        if (view == IntPtr.Zero) return false;
        var bounds = sel_registerName("bounds");
        NativeRect rect;
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
            GetRectIntel(out rect, view, bounds);
        else
            rect = GetRect(view, bounds);

        SetSize(window, sel_registerName("setContentAspectRatio:"), new NativeSize(16, 9));
        double unit = Math.Floor(Math.Min(rect.width / 16, rect.height / 9));
        if (unit >= 1 && Math.Abs(rect.height - rect.width * 9 / 16) > 1)
            SetSize(window, sel_registerName("setContentSize:"), new NativeSize(unit * 16, unit * 9));
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect { public double x, y, width, height; }

    [StructLayout(LayoutKind.Sequential)]
    struct NativeSize
    {
        public double width, height;
        public NativeSize(double w, double h) { width = w; height = h; }
    }

    const string ObjC = "/usr/lib/libobjc.A.dylib";
    [DllImport(ObjC)] static extern IntPtr objc_getClass(string name);
    [DllImport(ObjC)] static extern IntPtr sel_registerName(string name);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    static extern IntPtr Send(IntPtr target, IntPtr selector);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    [return: MarshalAs(UnmanagedType.I1)]
    static extern bool SendBool(IntPtr target, IntPtr selector);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    static extern void SetSize(IntPtr target, IntPtr selector, NativeSize size);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    static extern NativeRect GetRect(IntPtr target, IntPtr selector);
    // Intel Mac은 큰 구조체 반환 시 별도의 호출 규약을 사용한다.
    [DllImport(ObjC, EntryPoint = "objc_msgSend_stret")]
    static extern void GetRectIntel(out NativeRect result, IntPtr target, IntPtr selector);
}
#endif
