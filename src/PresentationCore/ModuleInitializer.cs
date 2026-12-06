// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Media;

internal static class ModuleInitializer
{
#pragma warning disable CA2255
    [ModuleInitializer]
    public static void Initialize()
    {
#if !WPF_XPLAT
        IsProcessDpiAware();

        DWriteLoader.LoadDWrite();

        AppDomain.CurrentDomain.ProcessExit += static (object sender, EventArgs e) =>
        {
            DWriteLoader.UnloadDWrite();
        };

        MS.Internal.NativeWPFDLLLoader.LoadDwrite();
#endif
    }
#pragma warning restore CA2255

    private static void IsProcessDpiAware()
    {
        var disableDpiAware = false;

        // By default, Application is DPIAware.
        var assemblyApp = Assembly.GetEntryAssembly();

        // Check if the Application has explicitly set DisableDpiAwareness attribute.
        if (assemblyApp != null && Attribute.IsDefined(assemblyApp, typeof(DisableDpiAwarenessAttribute)))
            disableDpiAware = true;

        if (!disableDpiAware)
        {
#if !WPF_XPLAT
            // DpiAware composition is enabled for this application.
            SetProcessDPIAware_Internal();
#endif
        }

        // Only when DisableDpiAwareness attribute is set in Application assembly,
        // It will ignore the SetProcessDPIAware API call.
    }

#if !WPF_XPLAT
    [DllImport("user32.dll", EntryPoint = "SetProcessDPIAware")]
    private static extern void SetProcessDPIAware_Internal();
#endif
}