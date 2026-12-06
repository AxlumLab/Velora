// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WINDOWS_BASE
namespace MS.Internal.WindowsBase.Interop
#elif PRESENTATION_CORE
namespace System.Windows.Interop
#elif PRESENTATIONFRAMEWORK
namespace MS.Internal.PresentationFramework.Interop
#elif UIAUTOMATIONTYPES
namespace MS.Internal.UIAutomationTypes.Interop
#else
namespace Microsoft.Internal.Interop
#endif
{


internal enum OperatingSystemVersion
{
    WindowsXPSP2,
    WindowsXPSP3,
    WindowsVista,
    WindowsVistaSP1,
    WindowsVistaSP2,
    Windows7,
    Windows7SP1,
    Windows8,
    Windows8Point1,
    Windows10,
    Windows10TH2,
    Windows10RS1,
    Windows10RS2,
    Windows10RS3,
    Windows10RS4,
    Windows10RS5
}
}
