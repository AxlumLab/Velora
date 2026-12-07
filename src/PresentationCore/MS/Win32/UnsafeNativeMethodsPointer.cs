// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Runtime.InteropServices;

namespace MS.Win32.Pointer;

internal class UnsafeNativeMethods
{
    [Flags]
    internal enum TOUCH_FLAGS : uint
    {
        TOUCH_FLAG_NONE = 0x00000000
    }

    [Flags]
    internal enum TOUCH_MASK : uint
    {
        TOUCH_MASK_NONE = 0x00000000,
        TOUCH_MASK_CONTACTAREA = 0x00000001,
        TOUCH_MASK_ORIENTATION = 0x00000002,
        TOUCH_MASK_PRESSURE = 0x00000004
    }

    [Flags]
    internal enum PEN_MASK : uint
    {
        PEN_MASK_NONE = 0x00000000,
        PEN_MASK_PRESSURE = 0x00000001,
        PEN_MASK_ROTATION = 0x00000002,
        PEN_MASK_TILT_X = 0x00000004,
        PEN_MASK_TILT_Y = 0x00000008
    }

    [Flags]
    internal enum PEN_FLAGS : uint
    {
        PEN_FLAG_NONE = 0x00000000,
        PEN_FLAG_BARREL = 0x00000001,
        PEN_FLAG_INVERTED = 0x00000002,
        PEN_FLAG_ERASER = 0x00000004
    }

    internal enum POINTER_DEVICE_CURSOR_TYPE : uint
    {
        POINTER_DEVICE_CURSOR_TYPE_UNKNOWN = 0x00000000,
        POINTER_DEVICE_CURSOR_TYPE_TIP = 0x00000001,
        POINTER_DEVICE_CURSOR_TYPE_ERASER = 0x00000002,
        POINTER_DEVICE_CURSOR_TYPE_MAX = 0xFFFFFFFF
    }

    internal enum POINTER_DEVICE_TYPE : uint
    {
        POINTER_DEVICE_TYPE_INTEGRATED_PEN = 0x00000001,
        POINTER_DEVICE_TYPE_EXTERNAL_PEN = 0x00000002,
        POINTER_DEVICE_TYPE_TOUCH = 0x00000003,
        POINTER_DEVICE_TYPE_TOUCH_PAD = 0x00000004,
        POINTER_DEVICE_TYPE_MAX = 0xFFFFFFFF
    }

    internal enum POINTER_INPUT_TYPE : uint
    {
        PT_POINTER = 0x00000001,
        PT_TOUCH = 0x00000002,
        PT_PEN = 0x00000003,
        PT_MOUSE = 0x00000004,
        PT_TOUCHPAD = 0x00000005
    }

    [Flags]
    internal enum POINTER_FLAGS : uint
    {
        POINTER_FLAG_NONE = 0x00000000,
        POINTER_FLAG_NEW = 0x00000001,
        POINTER_FLAG_INRANGE = 0x00000002,
        POINTER_FLAG_INCONTACT = 0x00000004,
        POINTER_FLAG_FIRSTBUTTON = 0x00000010,
        POINTER_FLAG_SECONDBUTTON = 0x00000020,
        POINTER_FLAG_THIRDBUTTON = 0x00000040,
        POINTER_FLAG_FOURTHBUTTON = 0x00000080,
        POINTER_FLAG_FIFTHBUTTON = 0x00000100,
        POINTER_FLAG_PRIMARY = 0x00002000,
        POINTER_FLAG_CONFIDENCE = 0x000004000,
        POINTER_FLAG_CANCELED = 0x000008000,
        POINTER_FLAG_DOWN = 0x00010000,
        POINTER_FLAG_UPDATE = 0x00020000,
        POINTER_FLAG_UP = 0x00040000,
        POINTER_FLAG_WHEEL = 0x00080000,
        POINTER_FLAG_HWHEEL = 0x00100000,
        POINTER_FLAG_CAPTURECHANGED = 0x00200000,
        POINTER_FLAG_HASTRANSFORM = 0x00400000
    }

    internal enum POINTER_BUTTON_CHANGE_TYPE : uint
    {
        POINTER_CHANGE_NONE,
        POINTER_CHANGE_FIRSTBUTTON_DOWN,
        POINTER_CHANGE_FIRSTBUTTON_UP,
        POINTER_CHANGE_SECONDBUTTON_DOWN,
        POINTER_CHANGE_SECONDBUTTON_UP,
        POINTER_CHANGE_THIRDBUTTON_DOWN,
        POINTER_CHANGE_THIRDBUTTON_UP,
        POINTER_CHANGE_FOURTHBUTTON_DOWN,
        POINTER_CHANGE_FOURTHBUTTON_UP,
        POINTER_CHANGE_FIFTHBUTTON_DOWN,
        POINTER_CHANGE_FIFTHBUTTON_UP
    }


    internal enum InteractionMeasurementUnits : uint
    {
        HiMetric = 0,
        Screen = 1
    }

    internal enum INTERACTION_CONTEXT_PROPERTY : uint
    {
        INTERACTION_CONTEXT_PROPERTY_MEASUREMENT_UNITS = 0x00000001,
        INTERACTION_CONTEXT_PROPERTY_INTERACTION_UI_FEEDBACK = 0x00000002,
        INTERACTION_CONTEXT_PROPERTY_FILTER_POINTERS = 0x00000003,
        INTERACTION_CONTEXT_PROPERTY_MAX = 0xffffffff
    }

    [Flags]
    internal enum CROSS_SLIDE_FLAGS : uint
    {
        CROSS_SLIDE_FLAGS_NONE = 0x00000000,
        CROSS_SLIDE_FLAGS_SELECT = 0x00000001,
        CROSS_SLIDE_FLAGS_SPEED_BUMP = 0x00000002,
        CROSS_SLIDE_FLAGS_REARRANGE = 0x00000004,
        CROSS_SLIDE_FLAGS_MAX = 0xffffffff
    }

    internal enum MANIPULATION_RAILS_STATE : uint
    {
        MANIPULATION_RAILS_STATE_UNDECIDED = 0x00000000,
        MANIPULATION_RAILS_STATE_FREE = 0x00000001,
        MANIPULATION_RAILS_STATE_RAILED = 0x00000002,
        MANIPULATION_RAILS_STATE_MAX = 0xffffffff
    }

    [Flags]
    internal enum INTERACTION_FLAGS : uint
    {
        INTERACTION_FLAG_NONE = 0x00000000,
        INTERACTION_FLAG_BEGIN = 0x00000001,
        INTERACTION_FLAG_END = 0x00000002,
        INTERACTION_FLAG_CANCEL = 0x00000004,
        INTERACTION_FLAG_INERTIA = 0x00000008,
        INTERACTION_FLAG_MAX = 0xffffffff
    }

    internal enum INTERACTION_ID : uint
    {
        INTERACTION_ID_NONE = 0x00000000,
        INTERACTION_ID_MANIPULATION = 0x00000001,
        INTERACTION_ID_TAP = 0x00000002,
        INTERACTION_ID_SECONDARY_TAP = 0x00000003,
        INTERACTION_ID_HOLD = 0x00000004,
        INTERACTION_ID_DRAG = 0x00000005,
        INTERACTION_ID_CROSS_SLIDE = 0x00000006,
        INTERACTION_ID_MAX = 0xffffffff
    }

    [Flags]
    internal enum INTERACTION_CONFIGURATION_FLAGS : uint
    {
        INTERACTION_CONFIGURATION_FLAG_NONE = 0x00000000,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION = 0x00000001,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_TRANSLATION_X = 0x00000002,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_TRANSLATION_Y = 0x00000004,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_ROTATION = 0x00000008,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_SCALING = 0x00000010,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_TRANSLATION_INERTIA = 0x00000020,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_ROTATION_INERTIA = 0x00000040,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_SCALING_INERTIA = 0x00000080,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_RAILS_X = 0x00000100,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_RAILS_Y = 0x00000200,
        INTERACTION_CONFIGURATION_FLAG_MANIPULATION_EXACT = 0x00000400,
        INTERACTION_CONFIGURATION_FLAG_CROSS_SLIDE = 0x00000001,
        INTERACTION_CONFIGURATION_FLAG_CROSS_SLIDE_HORIZONTAL = 0x00000002,
        INTERACTION_CONFIGURATION_FLAG_CROSS_SLIDE_SELECT = 0x00000004,
        INTERACTION_CONFIGURATION_FLAG_CROSS_SLIDE_SPEED_BUMP = 0x00000008,
        INTERACTION_CONFIGURATION_FLAG_CROSS_SLIDE_REARRANGE = 0x00000010,
        INTERACTION_CONFIGURATION_FLAG_CROSS_SLIDE_EXACT = 0x00000020,
        INTERACTION_CONFIGURATION_FLAG_TAP = 0x00000001,
        INTERACTION_CONFIGURATION_FLAG_TAP_DOUBLE = 0x00000002,
        INTERACTION_CONFIGURATION_FLAG_SECONDARY_TAP = 0x00000001,
        INTERACTION_CONFIGURATION_FLAG_HOLD = 0x00000001,
        INTERACTION_CONFIGURATION_FLAG_HOLD_MOUSE = 0x00000002,
        INTERACTION_CONFIGURATION_FLAG_DRAG = 0x00000001,
        INTERACTION_CONFIGURATION_FLAG_MAX = 0xffffffff
    }


    internal const int POINTER_DEVICE_PRODUCT_STRING_MAX = 520;


    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct POINTER_TOUCH_INFO
    {
        internal POINTER_INFO pointerInfo;
        internal TOUCH_FLAGS touchFlags;
        internal TOUCH_MASK touchMask;
        internal RECT rcContact;
        internal RECT rcContactRaw;
        internal UInt32 orientation;
        internal UInt32 pressure;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct POINTER_DEVICE_PROPERTY
    {
        internal Int32 logicalMin;
        internal Int32 logicalMax;
        internal Int32 physicalMin;
        internal Int32 physicalMax;
        internal UInt32 unit;
        internal UInt32 unitExponent;
        internal UInt16 usagePageId;
        internal UInt16 usageId;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct POINTER_DEVICE_CURSOR_INFO
    {
        internal UInt32 cursorId;
        internal POINTER_DEVICE_CURSOR_TYPE cursor;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct POINTER_DEVICE_INFO
    {
        internal UInt32 displayOrientation;
        internal IntPtr device;
        internal POINTER_DEVICE_TYPE pointerDeviceType;
        internal IntPtr monitor;
        internal UInt32 startingCursorId;
        internal UInt16 maxActiveContacts;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = POINTER_DEVICE_PRODUCT_STRING_MAX)]
        internal string productString;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct POINT
    {
        internal Int32 X;
        internal Int32 Y;

        public override string ToString()
        {
            return $"X: {X}, Y: {Y}";
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct POINTER_PEN_INFO
    {
        internal POINTER_INFO pointerInfo;
        internal PEN_FLAGS penFlags;
        internal PEN_MASK penMask;
        internal UInt32 pressure;
        internal UInt32 rotation;
        internal Int32 tiltX;
        internal Int32 tiltY;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct POINTER_INFO
    {
        internal POINTER_INPUT_TYPE pointerType;
        internal UInt32 pointerId;
        internal UInt32 frameId;
        internal POINTER_FLAGS pointerFlags;
        internal IntPtr sourceDevice;
        internal IntPtr hwndTarget;
        internal POINT ptPixelLocation;
        internal POINT ptHimetricLocation;
        internal POINT ptPixelLocationRaw;
        internal POINT ptHimetricLocationRaw;
        internal UInt32 dwTime;
        internal UInt32 historyCount;
        internal Int32 inputData;
        internal UInt32 dwKeyStates;
        internal UInt64 PerformanceCount;
        internal POINTER_BUTTON_CHANGE_TYPE ButtonChangeType;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct RECT
    {
        internal int left;
        internal int top;
        internal int right;
        internal int bottom;
    }


    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct MANIPULATION_VELOCITY
    {
        internal float velocityX;
        internal float velocityY;
        internal float velocityExpansion;
        internal float velocityAngular;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct MANIPULATION_TRANSFORM
    {
        internal float translationX;
        internal float translationY;
        internal float scale;
        internal float expansion;
        internal float rotation;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct INTERACTION_ARGUMENTS_MANIPULATION
    {
        internal MANIPULATION_TRANSFORM delta;
        internal MANIPULATION_TRANSFORM cumulative;
        internal MANIPULATION_VELOCITY velocity;
        internal MANIPULATION_RAILS_STATE railsState;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct INTERACTION_CONTEXT_CONFIGURATION
    {
        internal INTERACTION_ID interactionId;
        internal INTERACTION_CONFIGURATION_FLAGS enable;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct INTERACTION_ARGUMENTS_TAP
    {
        internal UInt32 count;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct INTERACTION_ARGUMENTS_CROSS_SLIDE
    {
        internal CROSS_SLIDE_FLAGS flags;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct INTERACTION_CONTEXT_OUTPUT_UNION
    {
        [FieldOffset(0)] internal INTERACTION_ARGUMENTS_MANIPULATION manipulation;

        [FieldOffset(0)] internal INTERACTION_ARGUMENTS_TAP tap;

        [FieldOffset(0)] internal INTERACTION_ARGUMENTS_CROSS_SLIDE crossSlide;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct INTERACTION_CONTEXT_OUTPUT
    {
        internal INTERACTION_ID interactionId;
        internal INTERACTION_FLAGS interactionFlags;
        internal POINTER_INPUT_TYPE inputType;
        internal float x;
        internal float y;
        internal INTERACTION_CONTEXT_OUTPUT_UNION arguments;
    }


#if WPF_XPLAT
    internal static bool GetPointerDevices(ref uint deviceCount, POINTER_DEVICE_INFO[] devices)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerDevices");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerDevices", SetLastError = true)]
    internal static extern bool GetPointerDevices([In, Out] ref UInt32 deviceCount, [In, Out] POINTER_DEVICE_INFO[] devices);
#endif

#if WPF_XPLAT
    internal static bool GetPointerDeviceCursors(IntPtr device, ref uint cursorCount,
        POINTER_DEVICE_CURSOR_INFO[] cursors)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerDeviceCursors");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerDeviceCursors", SetLastError = true)]
    internal static extern bool GetPointerDeviceCursors([In] IntPtr device, [In, Out] ref UInt32 cursorCount, [In, Out] POINTER_DEVICE_CURSOR_INFO[] cursors);
#endif

#if WPF_XPLAT
    internal static bool GetPointerInfo(uint pointerId, ref POINTER_INFO pointerInfo)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerInfo");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerInfo", SetLastError = true)]
    internal static extern bool GetPointerInfo([In] UInt32 pointerId, [In, Out] ref POINTER_INFO pointerInfo);
#endif

#if WPF_XPLAT
    internal static bool GetPointerInfoHistory(uint pointerId, ref uint entriesCount, POINTER_INFO[] pointerInfo)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerInfoHistory");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerInfoHistory", SetLastError = true)]
    internal static extern bool GetPointerInfoHistory([In] UInt32 pointerId, [In, Out] ref UInt32 entriesCount, [In, Out] POINTER_INFO[] pointerInfo);
#endif

#if WPF_XPLAT
    internal static bool GetPointerDeviceProperties(IntPtr device, ref uint propertyCount,
        POINTER_DEVICE_PROPERTY[] pointerProperties)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerDeviceProperties");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerDeviceProperties", SetLastError = true)]
    internal static extern bool GetPointerDeviceProperties([In] IntPtr device, [In, Out] ref UInt32 propertyCount, [In, Out] POINTER_DEVICE_PROPERTY[] pointerProperties);
#endif

#if WPF_XPLAT
    internal static bool GetPointerDeviceRects(IntPtr device, ref RECT pointerDeviceRect, ref RECT displayRect)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerDeviceRects");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerDeviceRects", SetLastError = true)]
    internal static extern bool GetPointerDeviceRects([In] IntPtr device, [In, Out] ref RECT pointerDeviceRect, [In, Out] ref RECT displayRect);
#endif

#if WPF_XPLAT
    internal static bool GetPointerCursorId(uint pointerId, ref uint cursorId)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerCursorId");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerCursorId", SetLastError = true)]
    internal static extern bool GetPointerCursorId([In] UInt32 pointerId, [In, Out] ref UInt32 cursorId);
#endif

#if WPF_XPLAT
    internal static bool GetPointerPenInfo(uint pointerId, ref POINTER_PEN_INFO penInfo)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerPenInfo");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerPenInfo", SetLastError = true)]
    internal static extern bool GetPointerPenInfo([In] UInt32 pointerId, [In, Out] ref POINTER_PEN_INFO penInfo);
#endif

#if WPF_XPLAT
    internal static bool GetPointerTouchInfo(uint pointerId, ref POINTER_TOUCH_INFO touchInfo)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetPointerTouchInfo");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetPointerTouchInfo", SetLastError = true)]
    internal static extern bool GetPointerTouchInfo([In] UInt32 pointerId, [In, Out] ref POINTER_TOUCH_INFO touchInfo);
#endif

#if WPF_XPLAT
    internal static bool GetRawPointerDeviceData(uint pointerId, uint historyCount, uint propertiesCount,
        POINTER_DEVICE_PROPERTY[] pProperties, int[] pValues)
    {
        VeloraWin32Trace.LogUnimplemented("user32!GetRawPointerDeviceData");
        return default;
    }
#else
    [DllImport(DllImport.User32, EntryPoint = "GetRawPointerDeviceData", SetLastError = true)]
    internal static extern bool GetRawPointerDeviceData([In] UInt32 pointerId, [In] UInt32 historyCount, [In] UInt32 propertiesCount, [In] POINTER_DEVICE_PROPERTY[] pProperties, [In, Out] int[] pValues);
#endif


    internal delegate void
        INTERACTION_CONTEXT_OUTPUT_CALLBACK(IntPtr clientData, ref INTERACTION_CONTEXT_OUTPUT output);

#if WPF_XPLAT
    internal static void CreateInteractionContext(out IntPtr interactionContext)
    {
        VeloraWin32Trace.LogUnimplemented("ninput!CreateInteractionContext");
        interactionContext = default;
    }
#else
    [DllImport(DllImport.NInput, EntryPoint = "CreateInteractionContext", SetLastError = true)]
    internal static extern void CreateInteractionContext([Out] out IntPtr interactionContext);
#endif

#if WPF_XPLAT
    internal static void DestroyInteractionContext(IntPtr interactionContext)
    {
        VeloraWin32Trace.LogUnimplemented("ninput!DestroyInteractionContext");
    }
#else
    [DllImport(DllImport.NInput, EntryPoint = "DestroyInteractionContext", SetLastError = true)]
    internal static extern void DestroyInteractionContext([In] IntPtr interactionContext);
#endif

#if WPF_XPLAT
    internal static void SetInteractionConfigurationInteractionContext(IntPtr interactionContext,
        uint configurationCount, INTERACTION_CONTEXT_CONFIGURATION[] configuration)
    {
        VeloraWin32Trace.LogUnimplemented("ninput!SetInteractionConfigurationInteractionContext");
    }
#else
    [DllImport(DllImport.NInput, EntryPoint = "SetInteractionConfigurationInteractionContext", SetLastError = true)]
    internal static extern void SetInteractionConfigurationInteractionContext([In] IntPtr interactionContext, [In] UInt32 configurationCount, [In] INTERACTION_CONTEXT_CONFIGURATION[] configuration);
#endif

#if WPF_XPLAT
    internal static void RegisterOutputCallbackInteractionContext(IntPtr interactionContext,
        INTERACTION_CONTEXT_OUTPUT_CALLBACK outputCallback, IntPtr clientData = default)
    {
        VeloraWin32Trace.LogUnimplemented("ninput!RegisterOutputCallbackInteractionContext");
    }
#else
    [DllImport(DllImport.NInput, EntryPoint = "RegisterOutputCallbackInteractionContext", SetLastError =
 true, PreserveSig = false)]
    internal static extern void RegisterOutputCallbackInteractionContext([In] IntPtr interactionContext, [In] INTERACTION_CONTEXT_OUTPUT_CALLBACK outputCallback, [In, Optional] IntPtr clientData);
#endif

#if WPF_XPLAT
    internal static void SetPropertyInteractionContext(IntPtr interactionContext,
        INTERACTION_CONTEXT_PROPERTY contextProperty, uint value)
    {
        VeloraWin32Trace.LogUnimplemented("ninput!SetPropertyInteractionContext");
    }
#else
    [DllImport(DllImport.NInput, EntryPoint = "SetPropertyInteractionContext", SetLastError = true)]
    internal static extern void SetPropertyInteractionContext([In] IntPtr interactionContext, [In] INTERACTION_CONTEXT_PROPERTY contextProperty, [In] UInt32 value);
#endif

#if WPF_XPLAT
    internal static void BufferPointerPacketsInteractionContext(IntPtr interactionContext, uint entriesCount,
        POINTER_INFO[] pointerInfo)
    {
        VeloraWin32Trace.LogUnimplemented("ninput!BufferPointerPacketsInteractionContext");
    }
#else
    [DllImport(DllImport.NInput, EntryPoint = "BufferPointerPacketsInteractionContext", SetLastError = true, PreserveSig
 = false)]
    internal static extern void BufferPointerPacketsInteractionContext([In] IntPtr interactionContext, [In] UInt32 entriesCount, [In] POINTER_INFO[] pointerInfo);
#endif

#if WPF_XPLAT
    internal static void ProcessBufferedPacketsInteractionContext(IntPtr interactionContext)
    {
        VeloraWin32Trace.LogUnimplemented("ninput!ProcessBufferedPacketsInteractionContext");
    }
#else
    [DllImport(DllImport.NInput, EntryPoint = "ProcessBufferedPacketsInteractionContext", SetLastError =
 true, PreserveSig = false)]
    internal static extern void ProcessBufferedPacketsInteractionContext([In] IntPtr interactionContext);
#endif
}