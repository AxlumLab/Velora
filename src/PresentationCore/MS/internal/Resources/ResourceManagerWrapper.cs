// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//  ResourceManagerWrapper is responsbile for getting resource 
//  stream for a given Uri from :
//
//     A.  Right SatelliteAssembly for localizable resource.
//     B.  Main assembly for non-localizable resource.
// 

using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;

// SafeSecurityHelper

namespace MS.Internal.Resources;

internal class ResourceManagerWrapper
{
    private const string LocalizableResourceNameSuffix = ".g";
    private const string UnLocalizableResourceNameSuffix = ".unlocalizable.g";
    private Assembly _assembly;
    private ArrayList _resourceList;


    private ResourceManager _resourceManager; // For localizable resources.

    private ResourceSet _resourceSet; // For non-localizable resources.

    //
    // Constructor 
    //
    // Take an Assembly instance as input.
    // For a Uri which stands for resource in  main application
    // assembly, this constructor will be called.
    //
    internal ResourceManagerWrapper(Assembly assembly)
    {
        _assembly = assembly;
    }


    internal Assembly Assembly
    {
        get => _assembly;
        set
        {
            _assembly = value;
            _resourceManager = null;
            _resourceSet = null;
            _resourceList = null;
        }
    }

    //
    // Readonly property
    // Return a list of resources available in this ResourceManagerWrapper.
    // It contains both localizable and unlocalizable resources.
    //
    internal IList ResourceList
    {
        get
        {
            if (_resourceList == null)
            {
                _resourceList = new ArrayList();

                if (ResourceManager != null)
                {
                    var ciNeutral = GetNeutralResourcesLanguage();

                    try
                    {
                        var rsLoc = ResourceManager.GetResourceSet(ciNeutral, true, false);

                        if (rsLoc != null)
                        {
                            AddResourceNameToList(rsLoc, ref _resourceList);

                            rsLoc.Close();
                        }
                    }
                    catch (SystemException e) when (e is MissingManifestResourceException or MissingSatelliteAssemblyException)
                    {
                    }
                }

                try
                {
                    if (ResourceSet != null)
                        // This contains non-localizable resources in Main assembly.
                        AddResourceNameToList(ResourceSet, ref _resourceList);
                }
                catch (SystemException e) when (e is MissingManifestResourceException or MissingSatelliteAssemblyException)
                {
                }

#if WPF_XPLAT
                if (_assembly != null)
                {
                    foreach (var manifestName in _assembly.GetManifestResourceNames())
                    {
                        if (!manifestName.EndsWith(".resources", System.StringComparison.OrdinalIgnoreCase) &&
                            !_resourceList.Contains(manifestName))
                        {
                            _resourceList.Add(manifestName);
                        }
                    }
                }
#endif
            }

            return _resourceList;
        }
    }


    //
    // Get ResourceSet for non-localizable resources.
    //
    private ResourceSet ResourceSet
    {
        get
        {
            if (_resourceSet == null)
            {
                //"$(AssemblyShortname).unlocalizable.g"
                var manifestResourceName =
                    $"{ReflectionUtils.GetAssemblyPartialName(_assembly)}{UnLocalizableResourceNameSuffix}";
                ResourceManager manager = new(manifestResourceName, _assembly);

                _resourceSet = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false);
            }

            return _resourceSet;
        }
    }


    //
    // Get ResourceManger for the localizable resources.
    //
    private ResourceManager ResourceManager
    {
        get
        {
            if (_resourceManager == null)
            {
                // Our build system always generate a resource base name "$(AssemblyShortname).g"
                var baseResourceName =
                    $"{ReflectionUtils.GetAssemblyPartialName(_assembly)}{LocalizableResourceNameSuffix}";
                _resourceManager = new ResourceManager(baseResourceName, _assembly);
            }

            return _resourceManager;
        }
    }


    internal Stream GetStream(string name)
    {
        Stream stream = null;

        //
        // Try to search the resource from localizable resourceManager.
        // ResourceManager will do all the culture probe-and-fallback work.
        //
        try
        {
            stream = ResourceManager.GetStream(name, CultureInfo.CurrentUICulture);
        }
        catch (SystemException e)
        {
            bool bMissingResource;

            bMissingResource = e is MissingManifestResourceException or MissingSatelliteAssemblyException;

            if (!bMissingResource) throw;

            // If it is missing Resource Manfifest exception, it is possible
            // the resource is in unlocalizable part. catch and eat the 
            // exception here so that the code has chance to search the resource 
            // from unlocalizable resource set part.
        }

        if (stream == null)
            // Try to search the unlocalizable resource from Main assembly only.
            try
            {
                if (ResourceSet != null)
                    stream = ResourceSet.GetObject(name) as Stream;
            }
            catch (SystemException e)
            {
                if (e is not MissingManifestResourceException) throw;
                // Don't throw exception here.
                // If it doesn't return a valid stream, later code GetStreamCore in 
                // ResourcePart will throw exception and let user know what happened 
                // with more helpful information.
                //
            }

#if WPF_XPLAT
        if (stream == null && _assembly != null && !string.IsNullOrEmpty(name))
        {
            stream = GetEmbeddedManifestResourceStream(_assembly, name);
        }
#endif

        return stream;
    }

#if WPF_XPLAT
    internal static Stream GetEmbeddedManifestResourceStream(Assembly assembly, string name)
    {
        if (assembly == null || string.IsNullOrEmpty(name))
            return null;

        string unescaped = Uri.UnescapeDataString(name).Replace('\\', '/').TrimStart('/');
        Stream direct = assembly.GetManifestResourceStream(unescaped);
        if (direct != null)
            return direct;

        string dotted = unescaped.Replace('/', '.');
        direct = assembly.GetManifestResourceStream(dotted);
        if (direct != null)
            return direct;

        string suffixSlash = "/" + unescaped;
        string suffixDot = "." + dotted;
        foreach (string candidate in assembly.GetManifestResourceNames())
        {
            string normalizedCandidate = candidate.Replace('\\', '/');
            if (normalizedCandidate.Equals(unescaped, StringComparison.OrdinalIgnoreCase) ||
                normalizedCandidate.EndsWith(suffixSlash, StringComparison.OrdinalIgnoreCase) ||
                candidate.Equals(dotted, StringComparison.OrdinalIgnoreCase) ||
                candidate.EndsWith(suffixDot, StringComparison.OrdinalIgnoreCase))
            {
                return assembly.GetManifestResourceStream(candidate);
            }
        }

        return null;
    }
#endif


    //
    // Get Neutral Resource language for the assembly of this ResourceManagerWrapper
    //
    private CultureInfo GetNeutralResourcesLanguage()
    {
        //
        // If NeutralResourceLanguageAttribute is not set, the resource must be
        // in Main assembly, return CultureInfor.InvariantCulture.
        //
        var ciNeutral = CultureInfo.InvariantCulture;


        if (Attribute.GetCustomAttribute(_assembly, typeof(NeutralResourcesLanguageAttribute)) is
            NeutralResourcesLanguageAttribute neutralLangAttr) ciNeutral = new CultureInfo(neutralLangAttr.CultureName);

        return ciNeutral;
    }


    // 
    // Add all the availabe resource names in ResourceSet to ArrayList
    //
    private void AddResourceNameToList(ResourceSet rs, ref ArrayList resourceList)
    {
        IDictionaryEnumerator deResources;

        deResources = rs.GetEnumerator();

        if (deResources != null)
            while (deResources.MoveNext())
            {
                var resName = deResources.Key as string;

                resourceList.Add(resName);
            }
    }
}