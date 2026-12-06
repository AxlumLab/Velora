// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// This file specifies various assembly level attributes.
//

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.IO.Packaging;
using System.Runtime.CompilerServices;
using System.Security.Permissions;
using System.Windows.Markup;
using MS.Internal.WindowsBase;

[assembly: DependencyAttribute("System,", LoadHint.Always)]
[assembly: DependencyAttribute("System.Xaml,", LoadHint.Sometimes)]

[assembly: InternalsVisibleTo(BuildInfo.DirectWriteForwarder)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationCore)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFramework)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationUI)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkRoyale)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkLuna)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkAero)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkAero2)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkAeroLite)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkClassic)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkFluent)]
[assembly: InternalsVisibleTo(BuildInfo.ReachFramework)]
[assembly: InternalsVisibleTo(BuildInfo.SystemWindowsPresentation)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkSystemCore)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkSystemData)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkSystemDrawing)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkSystemXml)]
[assembly: InternalsVisibleTo(BuildInfo.PresentationFrameworkSystemXmlLinq)]

[assembly: TypeForwardedTo(typeof(ValueSerializer))]
[assembly: TypeForwardedTo(typeof(ArrayExtension))]
[assembly: TypeForwardedTo(typeof(DateTimeValueSerializer))]
[assembly: TypeForwardedTo(typeof(IComponentConnector))]
[assembly: TypeForwardedTo(typeof(INameScope))]
[assembly: TypeForwardedTo(typeof(IProvideValueTarget))]
[assembly: TypeForwardedTo(typeof(IUriContext))]
[assembly: TypeForwardedTo(typeof(IValueSerializerContext))]
[assembly: TypeForwardedTo(typeof(IXamlTypeResolver))]
[assembly: TypeForwardedTo(typeof(MarkupExtension))]
[assembly: TypeForwardedTo(typeof(NullExtension))]
[assembly: TypeForwardedTo(typeof(StaticExtension))]
[assembly: TypeForwardedTo(typeof(TypeExtension))]
[assembly: TypeForwardedTo(typeof(AmbientAttribute))]
[assembly: TypeForwardedTo(typeof(UsableDuringInitializationAttribute))]
[assembly: TypeForwardedTo(typeof(ConstructorArgumentAttribute))]
[assembly: TypeForwardedTo(typeof(ContentPropertyAttribute))]
[assembly: TypeForwardedTo(typeof(ContentWrapperAttribute))]
[assembly: TypeForwardedTo(typeof(DependsOnAttribute))]
[assembly: TypeForwardedTo(typeof(DictionaryKeyPropertyAttribute))]
[assembly: TypeForwardedTo(typeof(MarkupExtensionReturnTypeAttribute))]
[assembly: TypeForwardedTo(typeof(NameScopePropertyAttribute))]
[assembly: TypeForwardedTo(typeof(RootNamespaceAttribute))]
[assembly: TypeForwardedTo(typeof(TrimSurroundingWhitespaceAttribute))]
[assembly: TypeForwardedTo(typeof(UidPropertyAttribute))]
[assembly: TypeForwardedTo(typeof(ValueSerializerAttribute))]
[assembly: TypeForwardedTo(typeof(WhitespaceSignificantCollectionAttribute))]
[assembly: TypeForwardedTo(typeof(XmlLangPropertyAttribute))]
[assembly: TypeForwardedTo(typeof(XmlnsCompatibleWithAttribute))]
[assembly: TypeForwardedTo(typeof(XmlnsDefinitionAttribute))]
[assembly: TypeForwardedTo(typeof(XmlnsPrefixAttribute))]
[assembly: TypeForwardedTo(typeof(System.Windows.Markup.RuntimeNamePropertyAttribute))]

[assembly: TypeForwardedTo(typeof(FileFormatException))]
[assembly: TypeForwardedTo(typeof(Package))]
[assembly: TypeForwardedTo(typeof(PackagePart))]
[assembly: TypeForwardedTo(typeof(PackageProperties))]
[assembly: TypeForwardedTo(typeof(PackagePartCollection))]
[assembly: TypeForwardedTo(typeof(TargetMode))]
[assembly: TypeForwardedTo(typeof(PackageRelationship))]
[assembly: TypeForwardedTo(typeof(PackageRelationshipCollection))]
[assembly: TypeForwardedTo(typeof(PackUriHelper))]
[assembly: TypeForwardedTo(typeof(ZipPackage))]
[assembly: TypeForwardedTo(typeof(ZipPackagePart))]
[assembly: TypeForwardedTo(typeof(CompressionOption))]
[assembly: TypeForwardedTo(typeof(EncryptionOption))]
[assembly: TypeForwardedTo(typeof(PackageRelationshipSelector))]
[assembly: TypeForwardedTo(typeof(PackageRelationshipSelectorType))]

#pragma warning disable SYSLIB0003 // Type or member is obsolete
[assembly: TypeForwardedTo(typeof(MediaPermissionAudio))]
[assembly: TypeForwardedTo(typeof(MediaPermissionVideo))]
[assembly: TypeForwardedTo(typeof(MediaPermissionImage))]
[assembly: TypeForwardedTo(typeof(MediaPermission))]
[assembly: TypeForwardedTo(typeof(MediaPermissionAttribute))]
[assembly: TypeForwardedTo(typeof(WebBrowserPermissionLevel))]
[assembly: TypeForwardedTo(typeof(WebBrowserPermission))]
[assembly: TypeForwardedTo(typeof(WebBrowserPermissionAttribute))]
#pragma warning restore SYSLIB0003 // Type or member is obsolete

[assembly: TypeForwardedTo(typeof(ReadOnlyObservableCollection<>))]
[assembly: TypeForwardedTo(typeof(ObservableCollection<>))]
[assembly: TypeForwardedTo(typeof(NotifyCollectionChangedAction))]
[assembly: TypeForwardedTo(typeof(NotifyCollectionChangedEventArgs))]
[assembly: TypeForwardedTo(typeof(NotifyCollectionChangedEventHandler))]
[assembly: TypeForwardedTo(typeof(INotifyCollectionChanged))]

// XAML namespace definitions
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Input")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Windows.Media")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "System.Diagnostics")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "av")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml", "System.Windows.Markup")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/composite-font", "System.Windows.Media")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Input")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Windows.Media")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "System.Diagnostics")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/netfx/2007/xaml/presentation", "wpf")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Input")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Windows.Media")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "System.Diagnostics")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/netfx/2009/xaml/presentation", "wpf")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Input")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06", "System.Windows.Media")]
[assembly: XmlnsPrefix("http://schemas.microsoft.com/xps/2005/06", "metro")]