// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* Purpose:  Helper functions for avalon code that require elevation but are safe to use.
*

\***************************************************************************/

using System.Windows;
using System.Windows.Media;

#if WINDOWS_BASE
namespace MS.Internal.WindowsBase
#elif PRESENTATION_CORE
namespace MS.Internal.PresentationCore
#elif PRESENTATIONFRAMEWORK
namespace MS.Internal.PresentationFramework
#elif DRT
namespace MS.Internal.Drt
#else
#error Attempting to use this class from an unknown assembly.
#endif
{


internal static partial class SafeSecurityHelper
{
    internal static bool IsConnectedToPresentationSource(Visual visual)
    {
        var isConnected = false;

        isConnected = PresentationSource.CriticalFromVisual(visual) != null;

        return isConnected;
    }
}
}
