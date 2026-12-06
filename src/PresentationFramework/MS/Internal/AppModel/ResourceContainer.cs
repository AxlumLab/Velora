// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
// ResourceContainer is an implementation of the abstract Package class. 
// It contains nontrivial overrides for GetPartCore and Exists.
// Many of the methods on Package are not applicable to loading application 
// resources, so the ResourceContainer implementations of these methods throw 
// the NotSupportedException.
// 

using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Windows;
using System.Windows.Navigation;
using MS.Internal.Resources;

namespace MS.Internal.AppModel;

internal sealed class ResourceContainer : Package
{
    internal const string XamlExt = ".xaml";
    internal const string BamlExt = ".baml";


    private static readonly Dictionary<string, ResourceManagerWrapper> s_registeredResourceManagers =
        new(StringComparer.Ordinal);

    private static readonly Dictionary<string, ResourceManagerWrapper>.AlternateLookup<ReadOnlySpan<char>>
        s_registeredResourceManagersLookup = s_registeredResourceManagers.GetAlternateLookup<ReadOnlySpan<char>>();

    private static ResourceManagerWrapper s_applicationResourceManagerWrapper;
    private static bool s_assemblyLoadHandlerAttached;


    internal ResourceContainer() : base(FileAccess.Read)
    {
    }


    internal static ResourceManagerWrapper ApplicationResourceManagerWrapper
    {
        get
        {
            if (s_applicationResourceManagerWrapper == null)
            {
                // load main executable assembly
                var asmApplication = Application.ResourceAssembly;

                if (asmApplication != null)
                    s_applicationResourceManagerWrapper = new ResourceManagerWrapper(asmApplication);
            }

            return s_applicationResourceManagerWrapper;
        }
    }

    internal static FileShare FileShare { get; } = FileShare.Read;


    public override bool PartExists(Uri uri)
    {
        return true;
    }


    protected override PackagePart GetPartCore(Uri uri)
    {
        // AppDomain.AssemblyLoad event handler for standalone apps. This is added specifically for designer (Sparkle) scenario.
        // We use the assembly name to fetch the cached resource manager. With this mechanism we will still get resource from the 
        // old version dll when a newer one is loaded. So whenever the AssemblyLoad event is fired, we will need to update the cache 
        // with the newly loaded assembly. This is currently only for designer so not needed for browser hosted apps. 
        // Attach the event handler before the first time we get the ResourceManagerWrapper.
        if (!s_assemblyLoadHandlerAttached)
        {
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoadEventHandler;
            s_assemblyLoadHandlerAttached = true;
        }

        var rmWrapper = GetResourceManagerWrapper(uri, out var partName, out var isContentFile);

        // If the part name was specified as Content at compile time then we will try to load
        // the file directly. Otherwise we assume the user is looking for a resource.
        if (isContentFile) return new ContentFilePart(this, uri);
        // Uri maps to a resource stream.

        // Make sure the resource id is exactly same as the one we used to create Resource 
        // at compile time.
        partName = ResourceIDHelper.GetResourceIDFromRelativePath(partName);

        return new ResourcePart(this, uri, partName, rmWrapper);
    }


    // AppDomain.AssemblyLoad event handler. Check whether the assembly's ResourceManager has
    // been added to the cache. If it has, we need to update the cache with the newly loaded dll.
    private void OnAssemblyLoadEventHandler(object sender, AssemblyLoadEventArgs args)
    {
        var assembly = args.LoadedAssembly;
        // This is specific for designer (Sparkle) scenario: rebuild and reload dll using Load(Byte[]).
        // We do not care about assemblies loaded into the reflection-only context or the GACed assemblies.
        // For example, in Sparkle whenever a project is built all dependent assemblies will be loaded reflection only.
        // We do no care about those. Only when a assembly is loaded into the execution context, we will need to update the cache. 
        if (!assembly.ReflectionOnly)
        {
            var assemblyName = ReflectionUtils.GetAssemblyPartialName(assembly);
            ReflectionUtils.GetAssemblyVersionPlusToken(assembly, out var assemblyVersion, out var assemblyToken);
            var totalLength = assemblyName.Length + assemblyVersion.Length + assemblyToken.Length;

            var key = totalLength <= 256 ? stackalloc char[totalLength] : new char[totalLength];
            assemblyName.ToLowerInvariant(key);

            // Check if this newly loaded assembly is in the cache. If so, update the cache.
            // If it is not in cache, do not do anything. It will be added on demand.
            // The key could be Name, Name + Version, Name + PublicKeyToken, or Name + Version + PublicKeyToken.  
            // Otherwise, update the cache with the newly loaded dll.

            // Firstly, check the Name
            UpdateCachedRMW(key[..assemblyName.Length], assembly);

            // Check Name + Version
            if (!assemblyVersion.IsEmpty)
            {
                assemblyVersion.CopyTo(key[assemblyName.Length..]);
                UpdateCachedRMW(key[..(assemblyName.Length + assemblyVersion.Length)], assembly);
            }

            if (!assemblyToken.IsEmpty)
            {
                // Check Name + Version + KeyToken
                if (!assemblyVersion.IsEmpty)
                {
                    assemblyToken.CopyTo(key[(assemblyName.Length + assemblyVersion.Length)..]);
                    UpdateCachedRMW(key[..totalLength], assembly);
                }

                // Check Name + KeyToken
                assemblyToken.CopyTo(key[assemblyName.Length..]);
                UpdateCachedRMW(key[..(assemblyName.Length + assemblyToken.Length)], assembly);
            }
        }
    }

    private static void UpdateCachedRMW(ReadOnlySpan<char> key, Assembly assembly)
    {
        if (s_registeredResourceManagersLookup.TryGetValue(key, out var value))
            // Update the ResourceManagerWrapper with the new assembly. 
            // Note Package caches Part and Part holds on to ResourceManagerWrapper. Package does not provide a way for 
            // us to update their cache, so we update the assembly that the ResourceManagerWrapper holds on to. This way the 
            // Part cached in the Package class can reference the new dll too. 
            value.Assembly = assembly;
    }

    private static ResourceManagerWrapper GetResourceManagerWrapper(Uri uri, out string partName,
        out bool isContentFile)
    {
        var rmwResult = ApplicationResourceManagerWrapper;
        isContentFile = false;

        BaseUriHelper.GetAssemblyNameAndPart(uri, out partName, out var assemblyName, out var assemblyVersion,
            out var assemblyToken);

        if (!string.IsNullOrEmpty(assemblyName))
        {
            // Create the key, in format of $"{assemblyName}{assemblyVersion}{assemblyToken}"
            var totalLength = assemblyName.Length + assemblyVersion.Length + assemblyToken.Length;
            var key = totalLength <= 256 ? stackalloc char[totalLength] : new char[totalLength];
            assemblyName.AsSpan().ToLowerInvariant(key);
            assemblyVersion.CopyTo(key[assemblyName.Length..]);
            assemblyToken.CopyTo(key[(assemblyName.Length + assemblyVersion.Length)..]);

            // First time; add this to the dictionary and create the wrapper if its not the application entry assembly
            if (!s_registeredResourceManagersLookup.TryGetValue(key[..totalLength], out rmwResult))
            {
                var assembly = BaseUriHelper.GetLoadedAssembly(assemblyName, assemblyVersion, assemblyToken);
                if (assembly.Equals(Application.ResourceAssembly))
                    // This Uri maps to Application Entry assembly even though it has ";component".
                    rmwResult = ApplicationResourceManagerWrapper;
                else
                    rmwResult = new ResourceManagerWrapper(assembly);

                s_registeredResourceManagersLookup[key[..totalLength]] = rmwResult;
            }
        }

        if (rmwResult == ApplicationResourceManagerWrapper)
        {
            if (rmwResult != null)
            {
                // If this is not a resource from a component then it might be
                // a content file and not an application resource.
                if (ContentFileHelper.IsContentFile(partName))
                {
                    isContentFile = true;
                    rmwResult = null;
                }
            }
            else
            {
                // Throw when Application.ResourceAssembly is null. 
                throw new IOException(SR.EntryAssemblyIsNull);
            }
        }

        return rmwResult;
    }


    protected override PackagePart CreatePartCore(Uri uri, string contentType, CompressionOption compressionOption)
    {
        return null;
    }

    protected override void DeletePartCore(Uri uri)
    {
        throw new NotSupportedException();
    }

    protected override PackagePart[] GetPartsCore()
    {
        throw new NotSupportedException();
    }

    protected override void FlushCore()
    {
        throw new NotSupportedException();
    }
}