// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using static MS.Win32.Pointer.UnsafeNativeMethods;

namespace System.Windows.Input.StylusPointer;

internal class PointerData
{
    private readonly POINTER_INFO _info;

    private readonly POINTER_PEN_INFO _penInfo;

    private readonly POINTER_TOUCH_INFO _touchInfo;


    internal PointerData(uint pointerId)
    {
        if (IsValid = GetPointerInfo(pointerId, ref _info))
        {
            History = new POINTER_INFO[_info.historyCount];

            // Fill the pointer history
            // If we fail just return a blank history
            if (!GetPointerInfoHistory(pointerId, ref _info.historyCount, History)) History = [];

            switch (_info.pointerType)
            {
                case POINTER_INPUT_TYPE.PT_TOUCH:
                {
                    // If we have a touch device, pull the touch specific information down
                    IsValid &= GetPointerTouchInfo(pointerId, ref _touchInfo);
                }
                    break;
                case POINTER_INPUT_TYPE.PT_PEN:
                {
                    // Otherwise we have a pen device, so pull down pen specific information
                    IsValid &= GetPointerPenInfo(pointerId, ref _penInfo);
                }
                    break;
                default:
                {
                    // Only process touch or pen messages, do not process mouse or touchpad
                    IsValid = false;
                }
                    break;
            }
        }
    }


    internal bool IsValid { get; }

    internal POINTER_INFO Info => _info;

    internal POINTER_TOUCH_INFO TouchInfo => _touchInfo;

    internal POINTER_PEN_INFO PenInfo => _penInfo;

    internal POINTER_INFO[] History { get; }
}