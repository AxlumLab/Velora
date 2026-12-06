// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      The definition of ApplicationGesture enum type
//

namespace System.Windows.Ink;

public enum ApplicationGesture
{
    AllGestures = 0,
    ArrowDown = 61497,
    ArrowLeft = 61498,
    ArrowRight = 61499,
    ArrowUp = 61496,
    Check = 61445,
    ChevronDown = 61489,
    ChevronLeft = 61490,
    ChevronRight = 61491,
    ChevronUp = 61488,
    Circle = 61472,
    Curlicue = 61456,
    DoubleCircle = 61473,
    DoubleCurlicue = 61457,
    DoubleTap = 61681,
    Down = 61529,
    DownLeft = 61546,
    DownLeftLong = 61542,
    DownRight = 61547,
    DownRightLong = 61543,
    DownUp = 61537,
    Exclamation = 61604,
    Left = 61530,
    LeftDown = 61549,
    LeftRight = 61538,
    LeftUp = 61548,
    NoGesture = 61440,
    Right = 61531,
    RightDown = 61551,
    RightLeft = 61539,
    RightUp = 61550,
    ScratchOut = 61441,
    SemicircleLeft = 61480,
    SemicircleRight = 61481,
    Square = 61443,
    Star = 61444,
    Tap = 61680,
    Triangle = 61442,
    Up = 61528,
    UpDown = 61536,
    UpLeft = 61544,
    UpLeftLong = 61540,
    UpRight = 61545,
    UpRightLong = 61541
}

// Whenever the ApplicationGesture is modified, please update this ApplicationGestureHelper.IsDefined.
internal static class ApplicationGestureHelper
{
    // the number of enums defined, used by NativeRecognizer
    // to limit input
    internal const int CountOfValues = 44;

    // Helper like Enum.IsDefined,  for ApplicationGesture.  It is an fxcop violation
    // to use Enum.IsDefined (for perf reasons)
    internal static bool IsDefined(ApplicationGesture applicationGesture)
    {
        //note that we can't just check the upper and lower bounds since the app gesture
        //values are not contiguous
        switch (applicationGesture)
        {
            case ApplicationGesture.AllGestures:
            case ApplicationGesture.ArrowDown:
            case ApplicationGesture.ArrowLeft:
            case ApplicationGesture.ArrowRight:
            case ApplicationGesture.ArrowUp:
            case ApplicationGesture.Check:
            case ApplicationGesture.ChevronDown:
            case ApplicationGesture.ChevronLeft:
            case ApplicationGesture.ChevronRight:
            case ApplicationGesture.ChevronUp:
            case ApplicationGesture.Circle:
            case ApplicationGesture.Curlicue:
            case ApplicationGesture.DoubleCircle:
            case ApplicationGesture.DoubleCurlicue:
            case ApplicationGesture.DoubleTap:
            case ApplicationGesture.Down:
            case ApplicationGesture.DownLeft:
            case ApplicationGesture.DownLeftLong:
            case ApplicationGesture.DownRight:
            case ApplicationGesture.DownRightLong:
            case ApplicationGesture.DownUp:
            case ApplicationGesture.Exclamation:
            case ApplicationGesture.Left:
            case ApplicationGesture.LeftDown:
            case ApplicationGesture.LeftRight:
            case ApplicationGesture.LeftUp:
            case ApplicationGesture.NoGesture:
            case ApplicationGesture.Right:
            case ApplicationGesture.RightDown:
            case ApplicationGesture.RightLeft:
            case ApplicationGesture.RightUp:
            case ApplicationGesture.ScratchOut:
            case ApplicationGesture.SemicircleLeft:
            case ApplicationGesture.SemicircleRight:
            case ApplicationGesture.Square:
            case ApplicationGesture.Star:
            case ApplicationGesture.Tap:
            case ApplicationGesture.Triangle:
            case ApplicationGesture.Up:
            case ApplicationGesture.UpDown:
            case ApplicationGesture.UpLeft:
            case ApplicationGesture.UpLeftLong:
            case ApplicationGesture.UpRight:
            case ApplicationGesture.UpRightLong:
            {
                return true;
            }
            default:
            {
                return false;
            }
        }
    }
}