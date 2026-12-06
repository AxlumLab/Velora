// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// This file specifies various assembly level attributes.
//

using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Markup;
using MS.Internal.PresentationFramework;

[assembly: TypeForwardedTo(typeof(NameScope))]
[assembly: TypeForwardedTo(typeof(ArrayExtension))]
[assembly: TypeForwardedTo(typeof(IProvideValueTarget))]
[assembly: TypeForwardedTo(typeof(NullExtension))]
[assembly: TypeForwardedTo(typeof(StaticExtension))]
[assembly: TypeForwardedTo(typeof(TypeExtension))]

// IProvidePropertyFallback is an internal interface and not included in the PresentationCore reference assembly.
// Therefore we need to ensure it's not included in the PresentationFramework reference assembly as it won't be defined there.
#if !PRESENTATION_FRAMEWORK_REF
[assembly: TypeForwardedTo(typeof(IProvidePropertyFallback))]
#endif

[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkRoyale)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkLuna)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkAero)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkAero2)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkAeroLite)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkClassic)]
[assembly: InternalsVisibleTo(BuildInfo.SystemWindowsPresentation)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkSystemCore)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkSystemXml)]
[assembly: InternalsVisibleTo(BuildInfo.SystemWindowsControlsRibbon)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkFluent)]
[assembly: DependencyAttribute("mscorlib,", LoadHint.Always)]
[assembly: DependencyAttribute("System,", LoadHint.Always)]
[assembly: DependencyAttribute("WindowsBase,", LoadHint.Always)]
[assembly: DependencyAttribute("PresentationCore,", LoadHint.Always)]
[assembly: DependencyAttribute("System.Xaml,", LoadHint.Sometimes)]

// Due to the XBAP script interop feature, we take a dependency on System.Core for the use
// of the dynamic pseudo-type, on BrowserInteropHelper.HostScript. The dynamic type really
// is System.Object with the DynamicAttribute applied to it, which lives in System.Core.
// It turns out that System.Core has [assembly:DefaultDependencyAttribute(LoadHint.Always)]
// applied on it, so every reference to it causes System.Core to be loaded regardless of
// whether code in it is actually hit. By setting the LoadHint below to Sometimes, we avoid
// this eager loading to be caused by PresentationFramework's dependency on it. Note there
// is a plan by the CLR team to remove the attribute on System.Core. At that point, we can
// likely drop the attribute below, but there should be no harm in leaving it.
[assembly: DependencyAttribute("System.Core,", LoadHint.Sometimes)]

[assembly: ThemeInfo(ResourceDictionaryLocation.ExternalAssembly, ResourceDictionaryLocation.None)]

// Namespace information for Xaml
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Controls")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Documents")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Shapes")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Shell")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Navigation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Data")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows")]
[assembly:
    XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Controls.Primitives")]
[assembly:
    XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Media.Animation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Input")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Media")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "av")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Controls")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Documents")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Shapes")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Shell")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Navigation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Data")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows")]
[assembly:
    XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Controls.Primitives")]
[assembly:
    XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Media.Animation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Input")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Media")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "wpf")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Controls")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Documents")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Shapes")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Shell")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Navigation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Data")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows")]
[assembly:
    XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Controls.Primitives")]
[assembly:
    XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Media.Animation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Input")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "wpf")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml", "System.Windows.Markup")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/winfx/2006/xaml", "x")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Controls")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Documents")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Shapes")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Navigation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Data")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Controls.Primitives")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Media.Animation")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Input")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/xps/2005/06", "metro")]

[assembly:
    XmlnsCompatibleWith("http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key",
        "http://schemas.microsoft.com/winfx/2006/xaml")]