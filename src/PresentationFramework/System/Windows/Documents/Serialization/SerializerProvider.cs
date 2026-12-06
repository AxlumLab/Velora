// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if !DONOTREFPRINTINGASMMETA

using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Xps.Serialization;

namespace System.Windows.Documents.Serialization;

public sealed class SerializerProvider
{
    public SerializerProvider()
    {
        SerializerDescriptor sd = null;

        List<SerializerDescriptor> installedSerializers = new();

        sd = CreateSystemSerializerDescriptor();

        if (sd != null) installedSerializers.Add(sd);

#if !WPF_XPLAT
        RegistryKey plugIns = _rootKey.CreateSubKey(_registryPath);

        if ( plugIns != null )
        {
            foreach ( string keyName in plugIns.GetSubKeyNames())
            {
                sd = SerializerDescriptor.CreateFromRegistry(plugIns, keyName);
                if (sd != null)
                {
                    installedSerializers.Add(sd);
                }
            }

            plugIns.Close();
        }
#endif

        InstalledSerializers = installedSerializers.AsReadOnly();
    }


    public static void RegisterSerializer(SerializerDescriptor serializerDescriptor, bool overwrite)
    {
        ArgumentNullException.ThrowIfNull(serializerDescriptor);
#if WPF_XPLAT
        throw new PlatformNotSupportedException(
            "Registry-based serializer registration is not supported on this platform.");
#else
        RegistryKey plugIns = _rootKey.CreateSubKey(_registryPath);
        string serializerKey =
 $"{serializerDescriptor.DisplayName}/{serializerDescriptor.AssemblyName}/{serializerDescriptor.AssemblyVersion}/{serializerDescriptor.WinFXVersion}";

        if (!overwrite && plugIns.OpenSubKey(serializerKey) != null)
        {
            throw new ArgumentException(SR.SerializerProviderAlreadyRegistered, serializerKey);
        }

        RegistryKey newPlugIn = plugIns.CreateSubKey(serializerKey);
        serializerDescriptor.WriteToRegistryKey(newPlugIn);
        newPlugIn.Close();
#endif
    }

    public static void UnregisterSerializer(SerializerDescriptor serializerDescriptor)
    {
        ArgumentNullException.ThrowIfNull(serializerDescriptor);
#if WPF_XPLAT
        throw new PlatformNotSupportedException(
            "Registry-based serializer registration is not supported on this platform.");
#else
        RegistryKey plugIns = _rootKey.CreateSubKey(_registryPath);
        string serializerKey =
 $"{serializerDescriptor.DisplayName}/{serializerDescriptor.AssemblyName}/{serializerDescriptor.AssemblyVersion}/{serializerDescriptor.WinFXVersion}";

        if (plugIns.OpenSubKey(serializerKey) == null)
        {
            throw new ArgumentException(SR.SerializerProviderNotRegistered, serializerKey);
        }

        plugIns.DeleteSubKeyTree(serializerKey);
#endif
    }

    public SerializerWriter CreateSerializerWriter(SerializerDescriptor serializerDescriptor, Stream stream)
    {
        SerializerWriter serializerWriter = null;

        ArgumentNullException.ThrowIfNull(serializerDescriptor);

        var serializerKey =
            $"{serializerDescriptor.DisplayName}/{serializerDescriptor.AssemblyName}/{serializerDescriptor.AssemblyVersion}/{serializerDescriptor.WinFXVersion}";

        if (!serializerDescriptor.IsLoadable)
            throw new ArgumentException(SR.SerializerProviderWrongVersion, serializerKey);
        ArgumentNullException.ThrowIfNull(stream);

        var found = false;
        foreach (var sd in InstalledSerializers)
            if (sd.Equals(serializerDescriptor))
            {
                found = true;
                break;
            }

        if (!found) throw new ArgumentException(SR.SerializerProviderUnknownSerializer, serializerKey);

        try
        {
            var factory = serializerDescriptor.CreateSerializerFactory();

            serializerWriter = factory.CreateSerializerWriter(stream);
        }
        catch (FileNotFoundException)
        {
            throw new ArgumentException(SR.SerializerProviderCannotLoad, serializerDescriptor.DisplayName);
        }
        catch (FileLoadException)
        {
            throw new ArgumentException(SR.SerializerProviderCannotLoad, serializerDescriptor.DisplayName);
        }
        catch (BadImageFormatException)
        {
            throw new ArgumentException(SR.SerializerProviderCannotLoad, serializerDescriptor.DisplayName);
        }
        catch (MissingMethodException)
        {
            throw new ArgumentException(SR.SerializerProviderCannotLoad, serializerDescriptor.DisplayName);
        }

        return serializerWriter;
    }


    private SerializerDescriptor CreateSystemSerializerDescriptor()
    {
        SerializerDescriptor serializerDescriptor = null;

        // The XpsSerializer (our default document serializer) is defined in ReachFramework.dll
        // But callers can only get here if the above demand succeeds, so they are already fully trusted
        serializerDescriptor = SerializerDescriptor.CreateFromFactoryInstance(
            new XpsSerializerFactory()
        );

        return serializerDescriptor;
    }


    public ReadOnlyCollection<SerializerDescriptor> InstalledSerializers { get; }


#if !WPF_XPLAT
    private const string _registryPath = @"SOFTWARE\Microsoft\WinFX Serializers";
    private static readonly RegistryKey _rootKey = Registry.LocalMachine;
#endif
}
#endif