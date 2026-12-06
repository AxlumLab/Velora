// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media;

// This enum intentionally does not have a [Flags] attribute.  Internally we break this enum
// into flags, but the enum values already contain all legal combinations.  Users should not
// be combining these flags.  (Windows OS #1010970)
public enum HitTestFilterBehavior
{
    ContinueSkipChildren = HTFBInterpreter.c_DoHitTest,

    ContinueSkipSelfAndChildren = 0,

    ContinueSkipSelf = HTFBInterpreter.c_IncludeChidren,

    Continue = HTFBInterpreter.c_DoHitTest | HTFBInterpreter.c_IncludeChidren,

    Stop = HTFBInterpreter.c_Stop
}

public delegate HitTestFilterBehavior HitTestFilterCallback(DependencyObject potentialHitTestTarget);

// Static helper class with methods for interpreting the HitTestFilterBehavior enum.
internal static class HTFBInterpreter
{
    internal const int c_DoHitTest = 1 << 1;
    internal const int c_IncludeChidren = 1 << 2;
    internal const int c_Stop = 1 << 3;

    internal static bool DoHitTest(HitTestFilterBehavior behavior)
    {
        return ((int)behavior & c_DoHitTest) == c_DoHitTest;
    }

    internal static bool IncludeChildren(HitTestFilterBehavior behavior)
    {
        return ((int)behavior & c_IncludeChidren) == c_IncludeChidren;
    }

    internal static bool Stop(HitTestFilterBehavior behavior)
    {
        return ((int)behavior & c_Stop) == c_Stop;
    }

    internal static bool SkipSubgraph(HitTestFilterBehavior behavior)
    {
        return behavior == HitTestFilterBehavior.ContinueSkipSelfAndChildren;
    }
}