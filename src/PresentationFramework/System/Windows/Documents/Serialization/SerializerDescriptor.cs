// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Controls;
using Microsoft.Win32;

#if !DONOTREFPRINTINGASMMETA
//
//
// Description: Plug-in document serializers implement this class
//
//              See spec at <Need to post existing spec>
//
namespace System.Windows.Documents.Serialization;

public sealed class SerializerDescriptor
{
    private SerializerDescriptor()
    {
    }

    public string DisplayName { get; private set; }

    public string ManufacturerName { get; private set; }

    public Uri ManufacturerWebsite { get; private set; }

    public string DefaultFileExtension { get; private set; }

    public string AssemblyName { get; private set; }

    public string AssemblyPath { get; private set; }

    public string FactoryInterfaceName { get; private set; }

    public Version AssemblyVersion { get; private set; }

    public Version WinFXVersion { get; private set; }

    public bool IsLoadable { get; private set; }


    private static string GetNonEmptyRegistryString(RegistryKey key, string value)
    {
#if WPF_XPLAT
        throw new KeyNotFoundException();
#else
        string result = key.GetValue(value) as string;
        if ( result == null )
        {
            throw new KeyNotFoundException();
        }

        return result;
#endif
    }


    public static SerializerDescriptor CreateFromFactoryInstance(
        ISerializerFactory factoryInstance
    )
    {
        ArgumentNullException.ThrowIfNull(factoryInstance);
        if (factoryInstance.DisplayName == null) throw new ArgumentException(SR.SerializerProviderDisplayNameNull);
        if (factoryInstance.ManufacturerName == null)
            throw new ArgumentException(SR.SerializerProviderManufacturerNameNull);
        if (factoryInstance.ManufacturerWebsite == null)
            throw new ArgumentException(SR.SerializerProviderManufacturerWebsiteNull);
        if (factoryInstance.DefaultFileExtension == null)
            throw new ArgumentException(SR.SerializerProviderDefaultFileExtensionNull);

        SerializerDescriptor sd = new()
        {
            DisplayName = factoryInstance.DisplayName,
            ManufacturerName = factoryInstance.ManufacturerName,
            ManufacturerWebsite = factoryInstance.ManufacturerWebsite,
            DefaultFileExtension = factoryInstance.DefaultFileExtension,

            // When this is called with an instantiated factory object, it must be loadable
            IsLoadable = true
        };

        var factoryType = factoryInstance.GetType();
        sd.AssemblyName = factoryType.Assembly.FullName;
        sd.AssemblyPath = factoryType.Assembly.Location;
        sd.AssemblyVersion = factoryType.Assembly.GetName().Version;
        sd.FactoryInterfaceName = factoryType.FullName;
        sd.WinFXVersion = typeof(Button).Assembly.GetName().Version;

        return sd;
    }

    [SuppressMessage("Microsoft.Security", "CA2001:AvoidCallingProblematicMethods")]
    internal ISerializerFactory CreateSerializerFactory()
    {
        var assemblyPath = AssemblyPath;

        // This is the only way to load the plug-in assembly. The only permitted permission
        // if file read access to the actual plug-in assembly.
        var plugIn = Assembly.LoadFrom(assemblyPath);
        var factory = plugIn.CreateInstance(FactoryInterfaceName) as ISerializerFactory;

        return factory;
    }


    internal void WriteToRegistryKey(RegistryKey key)
    {
#if !WPF_XPLAT
        key.SetValue("uiLanguage",              CultureInfo.CurrentUICulture.Name);
        key.SetValue("displayName",             this.DisplayName);
        key.SetValue("manufacturerName",        this.ManufacturerName);
        key.SetValue("manufacturerWebsite",     this.ManufacturerWebsite);
        key.SetValue("defaultFileExtension",    this.DefaultFileExtension);
        key.SetValue("assemblyName",            this.AssemblyName);
        key.SetValue("assemblyPath",            this.AssemblyPath);
        key.SetValue("factoryInterfaceName",    this.FactoryInterfaceName);
        key.SetValue("assemblyVersion",         this.AssemblyVersion.ToString());
        key.SetValue("winFXVersion",            this.WinFXVersion.ToString());
#endif
    }

    internal static SerializerDescriptor CreateFromRegistry(RegistryKey plugIns, string keyName)
    {
#if WPF_XPLAT
        return null;
#else
        SerializerDescriptor sd = new SerializerDescriptor();

        try
        {
            RegistryKey key = plugIns.OpenSubKey(keyName);

            sd._displayName = GetNonEmptyRegistryString(key, "displayName");
            sd._manufacturerName = GetNonEmptyRegistryString(key, "manufacturerName");
            sd._manufacturerWebsite = new Uri(GetNonEmptyRegistryString(key, "manufacturerWebsite"));
            sd._defaultFileExtension = GetNonEmptyRegistryString(key, "defaultFileExtension");

            sd._assemblyName = GetNonEmptyRegistryString(key, "assemblyName");
            sd._assemblyPath = GetNonEmptyRegistryString(key, "assemblyPath");
            sd._factoryInterfaceName = GetNonEmptyRegistryString(key, "factoryInterfaceName");
            sd._assemblyVersion = new Version(GetNonEmptyRegistryString(key, "assemblyVersion"));
            sd._winFXVersion = new Version(GetNonEmptyRegistryString(key, "winFXVersion"));

            string uiLanguage = GetNonEmptyRegistryString(key, "uiLanguage");

            key.Close();

            // update language strings.
            if (!uiLanguage.Equals(CultureInfo.CurrentUICulture.Name))
            {
                ISerializerFactory factory = sd.CreateSerializerFactory();

                sd._displayName = factory.DisplayName;
                sd._manufacturerName = factory.ManufacturerName;
                sd._manufacturerWebsite = factory.ManufacturerWebsite;
                sd._defaultFileExtension = factory.DefaultFileExtension;

                key = plugIns.CreateSubKey(keyName);
                sd.WriteToRegistryKey(key);
                key.Close();
            }
        }
        catch (KeyNotFoundException)
        {
            sd = null;
        }

        if (sd != null)
        {
            // This will be noted in the release notes as an unsupported API until 4479 is fixed.
            // https://github.com/dotnet/wpf/issues/4479
#pragma warning disable SYSLIB0018 // 'Assembly.ReflectionOnlyLoadFrom(string)' is obsolete: 'ReflectionOnly loading is not su pported and throws PlatformNotSupportedException.'
            Assembly plugIn = Assembly.ReflectionOnlyLoadFrom(sd._assemblyPath);
#pragma warning restore SYSLIB0018 // 'Assembly.ReflectionOnlyLoadFrom(string)' is obsolete: 'ReflectionOnly loading is not supported and throws PlatformNotSupportedException.'
            if (typeof(System.Windows.Controls.Button).Assembly.GetName().Version == sd._winFXVersion &&
                    plugIn != null &&
                    plugIn.GetName().Version == sd._assemblyVersion)
            {
                sd._isLoadable = true;
            }
        }

        return sd;
#endif
    }


    public override bool Equals(object obj)
    {
        if (obj is SerializerDescriptor sd)
            return sd.DisplayName == DisplayName
                   && sd.AssemblyName == AssemblyName
                   && sd.AssemblyPath == AssemblyPath
                   && sd.FactoryInterfaceName == FactoryInterfaceName
                   && sd.DefaultFileExtension == DefaultFileExtension
                   && sd.AssemblyVersion == AssemblyVersion
                   && sd.WinFXVersion == WinFXVersion;
        return false;
    }

    public override int GetHashCode()
    {
        var id = $"{DisplayName}/{AssemblyName}/{AssemblyPath}/{FactoryInterfaceName}/{AssemblyVersion}/{WinFXVersion}";
        return id.GetHashCode();
    }
}
#endif