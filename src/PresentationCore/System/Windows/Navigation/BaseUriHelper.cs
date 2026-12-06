// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.IO.Packaging;
using MS.Internal.PresentationCore;
using PackUriHelper = System.IO.Packaging.PackUriHelper;

namespace System.Windows.Navigation;

public static class BaseUriHelper
{
    private const string SOOBASE = "SiteOfOrigin://";
    private const string APPBASE = "application://";

    // Cached result of calling
    // PackUriHelper.GetPackageUri(BaseUriHelper.PackAppBaseUri).GetComponents(
    // UriComponents.AbsoluteUri,
    // UriFormat.UriEscaped);
    private const string _packageApplicationBaseUriEscaped = "application:///";
    private const string _packageSiteOfOriginBaseUriEscaped = "siteoforigin:///";


    private const string COMPONENT = ";component";
    private const string VERSION = "v";
    private const char COMPONENT_DELIMITER = ';';


    public static readonly DependencyProperty BaseUriProperty =
        DependencyProperty.RegisterAttached(
            "BaseUri",
            typeof(Uri),
            typeof(BaseUriHelper),
            new PropertyMetadata((object)null));

    private static Assembly _resourceAssembly;

    static BaseUriHelper()
    {
        BaseUri = PackAppBaseUri;
        // Add an instance of the ResourceContainer to PreloadedPackages so that PackWebRequestFactory can find it
        // and mark it as thread-safe so PackWebResponse won't protect returned streams with a synchronizing wrapper
        PreloadedPackages.AddPackage(PackUriHelper.GetPackageUri(SiteOfOriginBaseUri), new SiteOfOriginContainer(),
            true);
    }


    internal static Uri SiteOfOriginBaseUri { get; } = PackUriHelper.Create(new Uri(SOOBASE));

    internal static Uri PackAppBaseUri { get; } = PackUriHelper.Create(new Uri(APPBASE));

    internal static Uri BaseUri { get; set; }

    internal static Assembly ResourceAssembly
    {
        get
        {
            if (_resourceAssembly == null) _resourceAssembly = Assembly.GetEntryAssembly();
            return _resourceAssembly;
        }
        set =>
            // This should only be called from Framework through Application.ResourceAssembly setter.
            _resourceAssembly = value;
    }


    public static Uri GetBaseUri(DependencyObject element)
    {
        var baseUri = GetBaseUriCore(element);

        //
        // Manipulate BaseUri after tree searching is done.
        //

        if (baseUri == null)
        {
            // If no BaseUri information is found from the current tree,
            // just take the Application's BaseUri.
            // Application's BaseUri must be an absolute Uri.

            baseUri = BaseUri;
        }
        else
        {
            if (!baseUri.IsAbsoluteUri)
                // Most likely the BaseUriDP in element or IUriContext.BaseUri
                // is set to a relative Uri programmatically in user's code.
                // For this case, we should resolve this relative Uri to PackAppBase
                // to generate an absolute Uri.
                //
                // BamlRecordReader now always sets absolute Uri for UriContext
                // element when the tree is generated from baml/xaml stream, this
                // code path would not run for parser-loaded tree.
                //
                baseUri = new Uri(BaseUri, baseUri);
        }

        return baseUri;
    }

    internal static bool IsPackApplicationUri(Uri uri)
    {
        return
            // Is the "outer" URI absolute?
            uri.IsAbsoluteUri &&

            // Does the "outer" URI have the pack: scheme?
            string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase) &&

            // Does the "inner" URI have the application: scheme
            string.Equals(
                PackUriHelper.GetPackageUri(uri).GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped),
                _packageApplicationBaseUriEscaped,
                StringComparison.OrdinalIgnoreCase);
    }

    // The method accepts a relative or absolute Uri and returns the appropriate assembly.
    //
    // For absolute Uri, it accepts only "pack://application:,,,/...", throw exception for
    // any other absolute Uri.
    //
    // If the first segment of that Uri contains ";component", returns the assembly whose
    // assembly name matches the text string in the first segment. otherwise, this method
    // would return EntryAssembly in the AppDomain.
    //
    internal static void GetAssemblyAndPartNameFromPackAppUri(Uri uri, out Assembly assembly, out string partName)
    {
        // The input Uri is assumed to be a valid absolute pack application Uri.
        // The caller should guarantee that.
        // Perform a sanity check to make sure the assumption stays.
        Debug.Assert(uri is not null && uri.IsAbsoluteUri &&
                     string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase) &&
                     IsPackApplicationUri(uri));

        // Generate a relative Uri which gets rid of the pack://application:,,, authority part.
        Uri partUri = new(uri.AbsolutePath, UriKind.Relative);


        GetAssemblyNameAndPart(partUri, out partName, out var assemblyName, out var assemblyVersion,
            out var assemblyKey);

        if (string.IsNullOrEmpty(assemblyName))
        {
            // The uri doesn't contain ";component". it should map to the enty application assembly.
            assembly = ResourceAssembly;

            // The partName returned from GetAssemblyNameAndPart should be escaped.
            Debug.Assert(string.Equals(partName, uri.GetComponents(UriComponents.Path, UriFormat.UriEscaped),
                StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            assembly = GetLoadedAssembly(assemblyName, assemblyVersion, assemblyKey);
        }
    }


    //
    //
    internal static Assembly GetLoadedAssembly(string assemblyName, string assemblyVersion, string assemblyKey)
    {
        Assembly assembly;
        AssemblyName asmName = new(assemblyName)
        {
            // We always use the primary assembly (culture neutral) for resource manager.
            // if the required resource lives in satellite assembly, ResourceManager can find
            // the right satellite assembly later.
            CultureInfo = new CultureInfo(string.Empty)
        };

        if (!string.IsNullOrEmpty(assemblyVersion)) asmName.Version = new Version(assemblyVersion);

        var keyToken = ParseAssemblyKey(assemblyKey);

        if (keyToken != null) asmName.SetPublicKeyToken(keyToken);

        assembly = SafeSecurityHelper.GetLoadedAssembly(asmName);

        if (assembly == null)
            // The assembly is not yet loaded to the AppDomain, try to load it with information specified in resource Uri.
            assembly = Assembly.Load(asmName);

        return assembly;
    }

    //
    // Return assembly Name, Version, Key and package Part from a relative Uri.
    //
    internal static void GetAssemblyNameAndPart(Uri uri, out string partName, out string assemblyName,
        out string assemblyVersion, out string assemblyKey)
    {
        Invariant.Assert(uri != null && !uri.IsAbsoluteUri, "This method accepts relative uri only.");

        var original = uri.ToString(); // only relative Uri here (enforced by Package)

        // Start and end points for the first segment in the Uri.
        var start = 0;
        int end;

        if (original[0] == '/') start = 1;

        partName = original[start..];

        assemblyName = string.Empty;
        assemblyVersion = string.Empty;
        assemblyKey = string.Empty;

        end = original.IndexOf('/', start);

        var firstSegment = string.Empty;
        var fHasComponent = false;

        if (end > 0)
        {
            // get the first section
            firstSegment = original[start..end];

            // The resource comes from dll
            if (firstSegment.EndsWith(COMPONENT, StringComparison.OrdinalIgnoreCase))
            {
                partName = original[(end + 1)..];
                fHasComponent = true;
            }
        }

        if (fHasComponent)
        {
            var assemblyInfo = firstSegment.Split(COMPONENT_DELIMITER);

            var count = assemblyInfo.Length;

            if (count is > 4 or < 2) throw new UriFormatException(SR.WrongFirstSegment);

            //
            // if the uri contains escaping character,
            // Convert it back to normal unicode string
            // so that the string as assembly name can be
            // recognized by Assembly.Load later.
            //
            assemblyName = Uri.UnescapeDataString(assemblyInfo[0]);

            for (var i = 1; i < count - 1; i++)
                if (assemblyInfo[i].StartsWith(VERSION, StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(assemblyVersion))
                        assemblyVersion = assemblyInfo[i][1..]; // Get rid of the leading "v"
                    else
                        throw new UriFormatException(SR.WrongFirstSegment);
                }
                else
                {
                    if (string.IsNullOrEmpty(assemblyKey))
                        assemblyKey = assemblyInfo[i];
                    else
                        throw new UriFormatException(SR.WrongFirstSegment);
                } // end of for loop
        } // end of if fHasComponent
    }

    internal static bool IsComponentEntryAssembly(string component)
    {
        if (component.EndsWith(COMPONENT, StringComparison.OrdinalIgnoreCase))
        {
            var assemblyInfo = component.Split(COMPONENT_DELIMITER);
            // Check whether the assembly name is the same as the EntryAssembly.
            var count = assemblyInfo.Length;
            if (count is >= 2 and <= 4)
            {
                var assemblyName = Uri.UnescapeDataString(assemblyInfo[0]);

                var assembly = ResourceAssembly;

                if (assembly != null)
                    return ReflectionUtils.GetAssemblyPartialName(assembly)
                        .Equals(assemblyName, StringComparison.OrdinalIgnoreCase);

                return false;
            }
        }

        return false;
    }

    internal static Uri GetResolvedUri(Uri baseUri, Uri orgUri)
    {
        return new Uri(baseUri, orgUri);
    }

    internal static Uri MakeRelativeToSiteOfOriginIfPossible(Uri sUri)
    {
        if (Uri.Compare(sUri, SiteOfOriginBaseUri, UriComponents.Scheme, UriFormat.UriEscaped,
                StringComparison.OrdinalIgnoreCase) == 0)
        {
            var packageUri = PackUriHelper.GetPackageUri(sUri);
            if (string.Equals(packageUri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped),
                    _packageSiteOfOriginBaseUriEscaped, StringComparison.OrdinalIgnoreCase))
                return new Uri(sUri.GetComponents(UriComponents.SchemeAndServer, UriFormat.UriEscaped))
                    .MakeRelativeUri(sUri);
        }

        return sUri;
    }

    internal static Uri ConvertPackUriToAbsoluteExternallyVisibleUri(Uri packUri)
    {
        Invariant.Assert(packUri.IsAbsoluteUri &&
                         string.Equals(packUri.Scheme, PackAppBaseUri.Scheme, StringComparison.OrdinalIgnoreCase));

        var relative = MakeRelativeToSiteOfOriginIfPossible(packUri);

        if (!relative.IsAbsoluteUri) return new Uri(SiteOfOriginContainer.SiteOfOrigin, relative);

        throw new InvalidOperationException(SR.Format(SR.CannotNavigateToApplicationResourcesInWebBrowser, packUri));
    }

    // If a Uri is constructed with a legacy path such as c:\foo\bar then the Uri
    // object will not correctly resolve relative Uris in some cases.  This method
    // detects and fixes this by constructing a new Uri with an original string
    // that contains the scheme file://.
    internal static Uri FixFileUri(Uri uri)
    {
        if (uri is not null && uri.IsAbsoluteUri &&
            string.Equals(uri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase) &&
            string.Compare(uri.OriginalString, 0, Uri.UriSchemeFile, 0, Uri.UriSchemeFile.Length,
                StringComparison.OrdinalIgnoreCase) != 0)
            return new Uri(uri.AbsoluteUri);

        return uri;
    }

    // If the Uri provided is a pack Uri calling out an assembly and the assembly name matches that from assemblyInfo
    // this method will append the version taken from assemblyInfo, provided the Uri does not already have a version,
    // if the Uri provided the public Key token we must also verify that it matches the one in assemblyInfo.
    // We only add the version if the Uri is missing both the version and the key, otherwise returns null.
    // If the Uri is not a pack Uri, or we can't extract the information we need this method returns null.
    internal static Uri AppendAssemblyVersion(Uri uri, Assembly assemblyInfo)
    {
        Uri source = null;
        Uri baseUri = null;

        // assemblyInfo.GetName does not work in PartialTrust, so do this instead.
        AssemblyName currAssemblyName = new(assemblyInfo.FullName);
        var version = currAssemblyName.Version?.ToString();

        if (uri != null && !string.IsNullOrEmpty(version))
        {
            if (uri.IsAbsoluteUri)
            {
                if (IsPackApplicationUri(uri))
                {
                    // Extract the relative Uri and keep the base Uri so we can
                    // put them back together after we append the version.
                    source = new Uri(uri.AbsolutePath, UriKind.Relative);
                    baseUri = new Uri(uri.GetLeftPart(UriPartial.Authority), UriKind.Absolute);
                }
            }
            else
            {
                source = uri;
            }


            if (source != null)
            {
                string appendedUri;

                GetAssemblyNameAndPart(source, out var partName, out var assemblyName, out var assemblyVersion,
                    out var assemblyKey);

                var assemblyKeyProvided = !string.IsNullOrEmpty(assemblyKey);

                // Make sure we:
                //      1) Successfully extracted the assemblyName from the Uri.
                //      2) No assembly version was already provided in the Uri.
                //      3) The assembly short name matches the name in assemblyInfo.
                //      4) If a public key token was provided in the Uri, verify
                //          that it matches the token in asssemblyInfo.
                if (!string.IsNullOrEmpty(assemblyName) && string.IsNullOrEmpty(assemblyVersion) &&
                    assemblyName.Equals(currAssemblyName.Name, StringComparison.Ordinal) &&
                    (!assemblyKeyProvided || AssemblyMatchesKeyString(currAssemblyName, assemblyKey)))
                {
                    StringBuilder uriStringBuilder = new();

                    uriStringBuilder.Append('/');
                    uriStringBuilder.Append(assemblyName);
                    uriStringBuilder.Append(COMPONENT_DELIMITER);
                    uriStringBuilder.Append(VERSION);
                    uriStringBuilder.Append(version);
                    if (assemblyKeyProvided)
                    {
                        uriStringBuilder.Append(COMPONENT_DELIMITER);
                        uriStringBuilder.Append(assemblyKey);
                    }

                    uriStringBuilder.Append(COMPONENT);
                    uriStringBuilder.Append('/');
                    uriStringBuilder.Append(partName);

                    appendedUri = uriStringBuilder.ToString();

                    if (baseUri != null) return new Uri(baseUri, appendedUri);

                    return new Uri(appendedUri, UriKind.Relative);
                }
            }
        }

        return null;
    }


    internal static Uri GetBaseUriCore(DependencyObject element)
    {
        Uri baseUri = null;
        DependencyObject doCurrent;

        ArgumentNullException.ThrowIfNull(element);

        //
        // Search the tree to find the closest parent which implements
        // IUriContext or have set value for BaseUri property.
        //
        doCurrent = element;

        while (doCurrent != null)
        {
            // Try to get BaseUri property value from current node.
            baseUri = doCurrent.GetValue(BaseUriProperty) as Uri;

            if (baseUri != null)
                // Got the right node which is the closest to original element.
                // Stop searching here.
                break;


            if (doCurrent is IUriContext uriContext)
            {
                // If the element implements IUriContext, and if the BaseUri
                // is not null, just take the BaseUri from there.
                // and stop the search loop.
                baseUri = uriContext.BaseUri;

                if (baseUri != null)
                    break;
            }

            //
            // The current node doesn't contain BaseUri value,
            // try its parent node in the tree.


            if (doCurrent is UIElement uie)
            {
                // Do the tree walk up
                doCurrent = uie.GetUIParent(true);
            }
            else
            {
                if (doCurrent is ContentElement ce)
                {
                    doCurrent = ce.Parent;
                }
                else
                {
                    if (doCurrent is Visual vis)
                        // Try the Visual tree search
                        doCurrent = VisualTreeHelper.GetParent(vis);
                    else
                        // Not a Visual.
                        // Stop here for the tree searching to aviod an infinite loop.
                        break;
                }
            }
        }

        return baseUri;
    }

    private static bool AssemblyMatchesKeyString(AssemblyName asmName, string assemblyKey)
    {
        var parsedKeyToken = ParseAssemblyKey(assemblyKey);
        var assemblyKeyToken = asmName.GetPublicKeyToken();

        return SafeSecurityHelper.IsSameKeyToken(assemblyKeyToken, parsedKeyToken);
    }

    private static byte[] ParseAssemblyKey(string assemblyKey)
    {
        if (!string.IsNullOrEmpty(assemblyKey))
        {
            var byteCount = assemblyKey.Length / 2;
            var keyToken = new byte[byteCount];
            for (var i = 0; i < byteCount; i++)
                keyToken[i] = byte.Parse(assemblyKey.AsSpan(i * 2, 2), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture);

            return keyToken;
        }

        return null;
    }
}