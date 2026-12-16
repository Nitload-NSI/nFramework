// -----------------------------------------------------------------------------
// file="glfw"
// Project: ['.] nFramework
// Copyright (c) Nitload.
// SPDX-License-Identifier: MIT
// -----------------------------------------------------------------------------

using Nitload.Common.Internal;
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Nitload.Graphics
{
    public class GraphicModule : IStaticModule
    {

        public string ModuleName => "Graphics";

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void InitializeModule(
                    IModuleInitializeConfiguration profile
        )
        {
            GraphicFramework.LoadGlfw();
            if (GraphicFramework.glfwInit() == 0) {
                throw new InvalidOperationException("Failed to initialize GLFW.");
            }
        }

        public void UninitializeModule()
        {
            GraphicFramework.glfwTerminate();
        }

    }

    internal static unsafe partial class GraphicFramework
    {

        private static GLFWFunction _glfw ;

        public static ref readonly GLFWFunction Context => ref _glfw;

        [LibraryImport(Native.LibName, EntryPoint = "nfn_load_glfw_functions")]
        internal static  partial void glfwLoadLibrary(
                                      GLFWFunction* context
        );

        internal static  void LoadGlfw()
        {
            _glfw = new GLFWFunction();
            fixed (GLFWFunction* func = &_glfw) {
                glfwLoadLibrary(func);
            }
        }

        #region api call

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwInit()
        {
            return _glfw.glfwInit();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwTerminate()
        {
            _glfw.glfwTerminate();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwInitHint(
                              int hint,
                              int value
        )
        {
            _glfw.glfwInitHint(hint, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetVersion(
                              int* major,
                              int* minor,
                              int* rev
        )
        {
            _glfw.glfwGetVersion(major, minor, rev);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetVersionString()
        {
            return _glfw.glfwGetVersionString();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwGetError(
                             byte** description
        )
        {
            return _glfw.glfwGetError(description);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<int, byte*, void> glfwSetErrorCallback(
                                                                      delegate* unmanaged[Cdecl]<int, byte*, void> callback
        )
        {
            return _glfw.glfwSetErrorCallback(callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr* glfwGetMonitors(
                                 int* count
        )
        {
            return _glfw.glfwGetMonitors(count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwGetPrimaryMonitor()
        {
            return _glfw.glfwGetPrimaryMonitor();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetMonitorPos(
                              IntPtr monitor,
                              int* xpos,
                              int* ypos
        )
        {
            _glfw.glfwGetMonitorPos(monitor, xpos, ypos);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetMonitorWorkArea(
                              IntPtr monitor,
                              int* xPos,
                              int* yPos,
                              int* width,
                              int* height
        )
        {
            _glfw.glfwGetMonitorWorkarea(monitor, xPos, yPos, width, height);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetMonitorPhysicalSize(
                              IntPtr monitor,
                              int* widthMM,
                              int* heightMM
        )
        {
            _glfw.glfwGetMonitorPhysicalSize(monitor, widthMM, heightMM);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetMonitorContentScale(
                              IntPtr monitor,
                              float* xscale,
                              float* yscale
        )
        {
            _glfw.glfwGetMonitorContentScale(monitor, xscale, yscale);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetMonitorName(
                               IntPtr monitor
        )
        {
            return _glfw.glfwGetMonitorName(monitor);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetMonitorUserPointer(
                              IntPtr monitor,
                              void* pointer
        )
        {
            _glfw.glfwSetMonitorUserPointer(monitor, pointer);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void* glfwGetMonitorUserPointer(
                               IntPtr monitor
        )
        {
            return _glfw.glfwGetMonitorUserPointer(monitor);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, void> glfwSetMonitorCallback(
                                                                       delegate* unmanaged[Cdecl]<IntPtr, int, void> callback
        )
        {
            return _glfw.glfwSetMonitorCallback(callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  glfwVideomode* glfwGetVideoModes(
                                        IntPtr monitor,
                                        int* count
        )
        {
            return (glfwVideomode*)_glfw.glfwGetVideoModes(monitor, count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  glfwVideomode* glfwGetVideoMode(
                                        IntPtr monitor
        )
        {
            return (glfwVideomode*)_glfw.glfwGetVideoMode(monitor);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetGamma(
                              IntPtr monitor,
                              float gamma
        )
        {
            _glfw.glfwSetGamma(monitor, gamma);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  glfwGammaramp* glfwGetGammaRamp(
                                        IntPtr monitor
        )
        {
            return (glfwGammaramp*)_glfw.glfwGetGammaRamp(monitor);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetGammaRamp(
                              IntPtr monitor,
                              glfwGammaramp* ramp
        )
        {
            _glfw.glfwSetGammaRamp(monitor, (IntPtr)ramp);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwDefaultWindowHints()
        {
            _glfw.glfwDefaultWindowHints();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwWindowHint(
                              int hint,
                              int value
        )
        {
            _glfw.glfwWindowHint(hint, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwWindowHintString(
                              int hint,
                              byte* value
        )
        {
            _glfw.glfwWindowHintString(hint, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  nint glfwCreateWindow(
                              int width,
                              int height,
                              Span<byte> title,
                              IntPtr monitor,
                              IntPtr share
        )
        {
            nint handle;
            fixed (byte* titlePtr = title) {
                handle = _glfw.glfwCreateWindow(width, height, titlePtr, monitor, share);
            }
            if (handle == 0)
            {
                byte* desc;
                int code = _glfw.glfwGetError(&desc);
                string msg = $"{code}: {Marshal.PtrToStringUTF8((nint)desc)}";
                throw new InvalidOperationException(msg);
            }
            return handle;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwDestroyWindow(
                              IntPtr window
        )
        {
            _glfw.glfwDestroyWindow(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwWindowShouldClose(
                             IntPtr window
        )
        {
            return _glfw.glfwWindowShouldClose(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowShouldClose(
                              IntPtr window,
                              int value
        )
        {
            _glfw.glfwSetWindowShouldClose(window, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowTitle(
                              IntPtr window,
                              byte* title
        )
        {
            _glfw.glfwSetWindowTitle(window, title);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowIcon(
                              IntPtr window,
                              int count,
                              GlfwImageNative* images
        )
        {
            _glfw.glfwSetWindowIcon(window, count, (IntPtr)images);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetWindowPos(
                              IntPtr window,
                              int* xpos,
                              int* ypos
        )
        {
            _glfw.glfwGetWindowPos(window, xpos, ypos);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowPos(
                              IntPtr window,
                              int xpos,
                              int ypos
        )
        {
            _glfw.glfwSetWindowPos(window, xpos, ypos);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetWindowSize(
                              IntPtr window,
                              int* width,
                              int* height
        )
        {
            _glfw.glfwGetWindowSize(window, width, height);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowSizeLimits(
                              IntPtr window,
                              int minWidth,
                              int minHeight,
                              int maxWidth,
                              int maxHeight
        )
        {
            _glfw.glfwSetWindowSizeLimits(window, minWidth, minHeight, maxWidth, maxHeight);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowAspectRatio(
                              IntPtr window,
                              int numer,
                              int denom
        )
        {
            _glfw.glfwSetWindowAspectRatio(window, numer, denom);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowSize(
                              IntPtr window,
                              int width,
                              int height
        )
        {
            _glfw.glfwSetWindowSize(window, width, height);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetFramebufferSize(
                              IntPtr window,
                              int* width,
                              int* height
        )
        {
            _glfw.glfwGetFrameBufferSize(window, width, height);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetWindowFrameSize(
                              IntPtr window,
                              int* left,
                              int* top,
                              int* right,
                              int* bottom
        )
        {
            _glfw.glfwGetWindowFrameSize(window, left, top, right, bottom);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetWindowContentScale(
                              IntPtr window,
                              float* xscale,
                              float* yscale
        )
        {
            _glfw.glfwGetWindowContentScale(window, xscale, yscale);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  float glfwGetWindowOpacity(
                               IntPtr window
        )
        {
            return _glfw.glfwGetWindowOpacity(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowOpacity(
                              IntPtr window,
                              float opacity
        )
        {
            _glfw.glfwSetWindowOpacity(window, opacity);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwIconifyWindow(
                              IntPtr window
        )
        {
            _glfw.glfwIconifyWindow(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwRestoreWindow(
                              IntPtr window
        )
        {
            _glfw.glfwRestoreWindow(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwMaximizeWindow(
                              IntPtr window
        )
        {
            _glfw.glfwMaximizeWindow(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwShowWindow(
                              IntPtr window
        )
        {
            _glfw.glfwShowWindow(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwHideWindow(
                              IntPtr window
        )
        {
            _glfw.glfwHideWindow(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwFocusWindow(
                              IntPtr window
        )
        {
            _glfw.glfwFocusWindow(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwRequestWindowAttention(
                              IntPtr window
        )
        {
            _glfw.glfwRequestWindowAttention(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwGetWindowMonitor(
                                IntPtr window
        )
        {
            return _glfw.glfwGetWindowMonitor(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowMonitor(
                              IntPtr window,
                              IntPtr monitor,
                              int xpos,
                              int ypos,
                              int width,
                              int height,
                              int refreshRate
        )
        {
            _glfw.glfwSetWindowMonitor(window, monitor, xpos, ypos, width, height, refreshRate);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwGetWindowAttrib(
                             IntPtr window,
                             int attrib
        )
        {
            return _glfw.glfwGetWindowAttrib(window, attrib);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowAttrib(
                              IntPtr window,
                              int attrib,
                              int value
        )
        {
            _glfw.glfwSetWindowAttrib(window, attrib, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetWindowUserPointer(
                              IntPtr window,
                              void* pointer
        )
        {
            _glfw.glfwSetWindowUserPointer(window, pointer);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void* glfwGetWindowUserPointer(
                               IntPtr window
        )
        {
            return _glfw.glfwGetWindowUserPointer(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, int, void> glfwSetWindowPosCallback(
                                                                            IntPtr window,
                                                                            delegate* unmanaged[Cdecl]<IntPtr, int, int, void> callback
        )
        {
            return _glfw.glfwSetWindowPosCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, int, void> glfwSetWindowSizeCallback(
                                                                            IntPtr window,
                                                                            delegate* unmanaged[Cdecl]<IntPtr, int, int, void> callback
        )
        {
            return _glfw.glfwSetWindowSizeCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, void> glfwSetWindowCloseCallback(
                                                                  IntPtr window,
                                                                  delegate* unmanaged[Cdecl]<IntPtr, void> callback
        )
        {
            return _glfw.glfwSetWindowCloseCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, void> glfwSetWindowRefreshCallback(
                                                                  IntPtr window,
                                                                  delegate* unmanaged[Cdecl]<IntPtr, void> callback
        )
        {
            return _glfw.glfwSetWindowRefreshCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, void> glfwSetWindowFocusCallback(
                                                                       IntPtr window,
                                                                       delegate* unmanaged[Cdecl]<IntPtr, int, void> callback
        )
        {
            return _glfw.glfwSetWindowFocusCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, void> glfwSetWindowIconifyCallback(
                                                                       IntPtr window,
                                                                       delegate* unmanaged[Cdecl]<IntPtr, int, void> callback
        )
        {
            return _glfw.glfwSetWindowIconifyCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, void> glfwSetWindowMaximizeCallback(
                                                                       IntPtr window,
                                                                       delegate* unmanaged[Cdecl]<IntPtr, int, void> callback
        )
        {
            return _glfw.glfwSetWindowMaximizeCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, int, void> glfwSetFrameBufferSizeCallback(
                                                                            IntPtr window,
                                                                            delegate* unmanaged[Cdecl]<IntPtr, int, int, void> callback
        )
        {
            return _glfw.glfwSetFramebufferSizeCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, float, float, void> glfwSetWindowContentScaleCallback(
                                                                                IntPtr window,
                                                                                delegate* unmanaged[Cdecl]<IntPtr, float, float, void> callback
        )
        {
            return _glfw.glfwSetWindowContentScaleCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwPollEvents()
        {
            _glfw.glfwPollEvents();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwWaitEvents()
        {
            _glfw.glfwWaitEvents();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwWaitEventsTimeout(
                              double timeout
        )
        {
            _glfw.glfwWaitEventsTimeout(timeout);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwPostEmptyEvent()
        {
            _glfw.glfwPostEmptyEvent();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwGetInputMode(
                             IntPtr window,
                             int mode
        )
        {
            return _glfw.glfwGetInputMode(window, mode);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetInputMode(
                              IntPtr window,
                              int mode,
                              int value
        )
        {
            _glfw.glfwSetInputMode(window, mode, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwRawMouseMotionSupported()
        {
            return _glfw.glfwRawMouseMotionSupported();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  ReadOnlySpan<byte> glfwGetKeyName(
                                            int key,
                                            int scancode
        )
        {
            byte* ptr = _glfw.glfwGetKeyName(key, scancode);
            int count = 0;
            for (; ptr[count] != 0; count++) { }
            return new ReadOnlySpan<byte>(ptr, count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwGetKeyScancode(
                             int key
        )
        {
            return _glfw.glfwGetKeyScancode(key);
        }
        /**/

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwGetKey(
                             IntPtr window,
                             int key
        )
        {
            return _glfw.glfwGetKey(window, key);
        }
        /**/

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwGetMouseButton(
                             IntPtr window,
                             int button
        )
        {
            return _glfw.glfwGetMouseButton(window, button);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwGetCursorPos(
                              IntPtr window,
                              double* xpos,
                              double* ypos
        )
        {
            _glfw.glfwGetCursorPos(window, xpos, ypos);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetCursorPos(
                              IntPtr window,
                              double xpos,
                              double ypos
        )
        {
            _glfw.glfwSetCursorPos(window, xpos, ypos);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwCreateCursor(
                                GlfwImageNative* image,
                                int xhot,
                                int yhot
        )
        {
            return _glfw.glfwCreateCursor((IntPtr)image, xhot, yhot);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwCreateStandardCursor(
                                int shape
        )
        {
            return _glfw.glfwCreateStandardCursor(shape);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwDestroyCursor(
                              IntPtr cursor
        )
        {
            _glfw.glfwDestroyCursor(cursor);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetCursor(
                              IntPtr window,
                              IntPtr cursor
        )
        {
            _glfw.glfwSetCursor(window, cursor);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, int, int, int, void> glfwSetKeyCallback(
                                                                                      IntPtr window,
                                                                                      delegate* unmanaged[Cdecl]<IntPtr, int, int, int, int, void> callback
        )
        {
            return _glfw.glfwSetKeyCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, uint, void> glfwSetCharCallback(
                                                                        IntPtr window,
                                                                        delegate* unmanaged[Cdecl]<IntPtr, uint, void> callback
        )
        {
            return _glfw.glfwSetCharCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, uint, int, void> glfwSetCharModsCallback(
                                                                             IntPtr window,
                                                                             delegate* unmanaged[Cdecl]<IntPtr, uint, int, void> callback
        )
        {
            return _glfw.glfwSetCharModsCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, int, int, void> glfwSetMouseButtonCallback(
                                                                                 IntPtr window,
                                                                                 delegate* unmanaged[Cdecl]<IntPtr, int, int, int, void> callback
        )
        {
            return _glfw.glfwSetMouseButtonCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, double, double, void> glfwSetCursorPosCallback(
                                                                                  IntPtr window,
                                                                                  delegate* unmanaged[Cdecl]<IntPtr, double, double, void> callback
        )
        {
            return _glfw.glfwSetCursorPosCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, void> glfwSetCursorEnterCallback(
                                                                       IntPtr window,
                                                                       delegate* unmanaged[Cdecl]<IntPtr, int, void> callback
        )
        {
            return _glfw.glfwSetCursorEnterCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, double, double, void> glfwSetScrollCallback(
                                                                                  IntPtr window,
                                                                                  delegate* unmanaged[Cdecl]<IntPtr, double, double, void> callback
        )
        {
            return _glfw.glfwSetScrollCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<IntPtr, int, byte**, void> glfwSetDropCallback(
                                                                               IntPtr window,
                                                                               delegate* unmanaged[Cdecl]<IntPtr, int, byte**, void> callback
        )
        {
            return _glfw.glfwSetDropCallback(window, callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwJoystickPresent(
                             int jid
        )
        {
            return _glfw.glfwJoystickPresent(jid);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  float* glfwGetJoystickAxes(
                                int jid,
                                int* count
        )
        {
            return _glfw.glfwGetJoystickAxes(jid, count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetJoystickButtons(
                               int jid,
                               int* count
        )
        {
            return _glfw.glfwGetJoystickButtons(jid, count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetJoystickHats(
                               int jid,
                               int* count
        )
        {
            return _glfw.glfwGetJoystickHats(jid, count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetJoystickName(
                               int jid
        )
        {
            return _glfw.glfwGetJoystickName(jid);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetJoystickGUID(
                               int jid
        )
        {
            return _glfw.glfwGetJoystickGUID(jid);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetJoystickUserPointer(
                              int jid,
                              void* pointer
        )
        {
            _glfw.glfwSetJoystickUserPointer(jid, pointer);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void* glfwGetJoystickUserPointer(
                               int jid
        )
        {
            return _glfw.glfwGetJoystickUserPointer(jid);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwJoystickIsGamepad(
                             int jid
        )
        {
            return _glfw.glfwJoystickIsGamePad(jid);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  delegate* unmanaged[Cdecl]<int, int, void> glfwSetJoystickCallback(
                                                                    delegate* unmanaged[Cdecl]<int, int, void> callback
        )
        {
            return _glfw.glfwSetJoystickCallback(callback);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwUpdateGamePadMappings(
                             byte* str
        )
        {
            return _glfw.glfwUpdateGamePadMappings(str);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetGamePadName(
                               int jid
        )
        {
            return _glfw.glfwGetGamepadName(jid);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwGetGamePadState(
                             int jid,
                             GLFWgamepadstate* state
        )
        {
            return _glfw.glfwGetGamepadState(jid, (IntPtr)state);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetClipboardString(
                              IntPtr window,
                              byte* str
        )
        {
            _glfw.glfwSetClipboardString(window, str);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte* glfwGetClipboardString(
                               IntPtr window
        )
        {
            return _glfw.glfwGetClipboardString(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  double glfwGetTime()
        {
            return _glfw.glfwGetTime();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSetTime(
                              double time
        )
        {
            _glfw.glfwSetTime(time);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  ulong glfwGetTimerValue()
        {
            return _glfw.glfwGetTimerValue();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  ulong glfwGetTimerFrequency()
        {
            return _glfw.glfwGetTimerFrequency();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwMakeContextCurrent(
                              IntPtr window
        )
        {
            _glfw.glfwMakeContextCurrent(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwGetCurrentContext()
        {
            return _glfw.glfwGetCurrentContext();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSwapBuffers(
                              IntPtr window
        )
        {
            _glfw.glfwSwapBuffers(window);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  void glfwSwapInterval(
                              int interval
        )
        {
            _glfw.glfwSwapInterval(interval);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwExtensionSupported(
                             byte* extension
        )
        {
            return _glfw.glfwExtensionSupported(extension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwGetProcAddress(
                                string procName
        )
        {
            return glfwGetProcAddress(Encoding.UTF8.GetBytes(procName));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwGetProcAddress(
                                ReadOnlySpan<byte> procName
        )
        {
            fixed (byte* sPtr = procName) {
                return _glfw.glfwGetProcAddress(sPtr);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  IntPtr glfwGetProcAddress(
                                Span<byte> procName
        )
        {
            fixed (byte* bPtr = procName) {
                return _glfw.glfwGetProcAddress(bPtr);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  int glfwVulkanSupported()
        {
            return _glfw.glfwVulkanSupported();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static  byte** glfwGetRequiredInstanceExtensions(
                                uint* count
        )
        {
            return _glfw.glfwGetRequiredInstanceExtensions(count);
        }

        #endregion
    }
}

