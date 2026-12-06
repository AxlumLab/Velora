// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  This is a helper class for pack:// Uris. This is a part of the 
//  Metro Packaging Layer

using System.IO;

// for Path class

namespace MS.Internal.IO.Packaging;

internal static class PackUriHelper
{
    //we use this dummy URI to resolve relative URIs treating the container as the authority.
    private static readonly Uri _defaultUri = new("http://defaultcontainer/");

    //we use this dummy Uri to represent the root of the container.

    //Rels segment and extension
    private static readonly string _relationshipPartExtensionName = ".rels";


    // None


    static PackUriHelper()
    {
        // indicate that we want "basic" parsing
        if (!UriParser.IsKnownScheme(System.IO.Packaging.PackUriHelper.UriSchemePack))
            // Indicate that we want a default hierarchical parser with a registry based authority
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority),
                System.IO.Packaging.PackUriHelper.UriSchemePack, -1);
    }


    internal static Uri PackageRootUri { get; } = new("/", UriKind.Relative);


    internal static bool IsPackUri(Uri uri)
    {
        return uri != null &&
               string.Equals(uri.Scheme, System.IO.Packaging.PackUriHelper.UriSchemePack,
                   StringComparison.OrdinalIgnoreCase);
    }

    internal static ValidatedPartUri ValidatePartUri(Uri partUri)
    {
        if (partUri is ValidatedPartUri)
            return (ValidatedPartUri)partUri;

        var exception = GetExceptionIfPartUriInvalid(partUri, out var partUriString);
        if (exception != null)
        {
            Debug.Assert(partUriString != null && partUriString.Length == 0);
            throw exception;
        }

        Debug.Assert(partUriString != null && partUriString.Length > 0);
        return new ValidatedPartUri(partUriString);
    }

    //Returns the part name in its escaped string form.
    internal static string GetStringForPartUri(Uri partUri)
    {
        Debug.Assert(partUri != null, "Null reference check for this uri parameter should have been made earlier");
        if (partUri is not ValidatedPartUri)
            partUri = ValidatePartUri(partUri);

        return ((ValidatedPartUri)partUri).PartUriString;
    }


    private static Exception GetExceptionIfPartUriInvalid(Uri partUri, out string partUriString)
    {
        partUriString = string.Empty;

        if (partUri == null)
            return new ArgumentNullException(nameof(partUri));

        Exception argumentException = null;

        argumentException = GetExceptionIfAbsoluteUri(partUri);
        if (argumentException != null)
            return argumentException;

        var partName = GetStringForPartUriFromAnyUri(partUri);

        //We need to make sure that the URI passed to us is not just "/"
        //"/" is a valid relative uri, but is not a valid partname
        if (partName.Length == 0)
            return new ArgumentException(SR.PartUriIsEmpty);

        if (partName[0] != '/')
            return new ArgumentException(SR.PartUriShouldStartWithForwardSlash);

        argumentException = GetExceptionIfPartNameStartsWithTwoSlashes(partName);
        if (argumentException != null)
            return argumentException;

        argumentException = GetExceptionIfPartNameEndsWithSlash(partName);
        if (argumentException != null)
            return argumentException;

        argumentException = GetExceptionIfFragmentPresent(partName);
        if (argumentException != null)
            return argumentException;

        //We test if the URI is wellformed and refined.
        //The relative URI that was passed to us may not be correctly escaped and so we test that.
        //Also there might be navigation "/../" present in the URI which we need to detect.
        var wellFormedPartName =
            new Uri(_defaultUri, partName).GetComponents(UriComponents.Path |
                                                         UriComponents.KeepDelimiter, UriFormat.UriEscaped);

        //Note - For Relative Uris the output of ToString() and OriginalString property 
        //are the same as per the current implementation of System.Uri
        //Need to use OriginalString property or ToString() here as we are want to 
        //validate that the input uri given to us was valid in the first place.
        //We do not want to use GetComponents in this case as it might lead to
        //performing escaping or unescaping as per the UriFormat enum value and that 
        //may alter the string that the user created the Uri with and we may not be able 
        //to verify the uri correctly.
        //We perform the comparison in a case-insensitive manner, as at this point,
        //only escaped hex digits (A-F) might vary in casing.
        if (!string.Equals(partUri.OriginalString, wellFormedPartName, StringComparison.OrdinalIgnoreCase))
            return new ArgumentException(SR.InvalidPartUri);

        //if we get here, the partUri is valid and so we return null, as there is no exception.
        partUriString = partName;
        return null;
    }

    private static ArgumentException GetExceptionIfAbsoluteUri(Uri uri)
    {
        if (uri.IsAbsoluteUri)
            return new ArgumentException(SR.URIShouldNotBeAbsolute);
        return null;
    }

    private static ArgumentException GetExceptionIfFragmentPresent(string partName)
    {
        if (partName.Contains('#'))
            return new ArgumentException(SR.PartUriCannotHaveAFragment);
        return null;
    }

    private static ArgumentException GetExceptionIfPartNameEndsWithSlash(string partName)
    {
        if (partName.Length > 0)
            if (partName[^1] == '/')
                return new ArgumentException(SR.PartUriShouldNotEndWithForwardSlash);
        return null;
    }

    // A relative reference that begins with two slash characters is termed
    // a network-path reference; such references are rarely used. 
    // However, when they are resolved they represent the authority part of the URI
    // Absolute URI - `http://a/b/c/d;p?q
    // Relative URI - //m
    // Resolved URI - `http://m
    private static ArgumentException GetExceptionIfPartNameStartsWithTwoSlashes(string partName)
    {
        if (partName.Length > 1)
            if (partName[0] == '/' && partName[1] == '/')
                return new ArgumentException(SR.PartUriShouldNotStartWithTwoForwardSlashes);
        return null;
    }


    //Returns the part name in its escaped string form from an Absolute [must be pack://] or a Relative URI
    private static string GetStringForPartUriFromAnyUri(Uri partUri)
    {
        Debug.Assert(partUri != null, "Null reference check for this uri parameter should have been made earlier");
        Debug.Assert(partUri is not ValidatedPartUri,
            "This method should only be called when we have not already validated the part uri");

        Uri safeUnescapedUri;

        // Step 1: Get the safe-unescaped form of the URI first. This will unescape all the characters
        // that can be safely un-escaped, unreserved characters, unicode characters, etc.
        if (!partUri.IsAbsoluteUri)
            //We assume a well formed part uri has been passed to this method
            safeUnescapedUri =
                new Uri(partUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.SafeUnescaped),
                    UriKind.Relative);
        else
            safeUnescapedUri =
                new Uri(partUri.GetComponents(UriComponents.Path |
                                              UriComponents.KeepDelimiter, UriFormat.SafeUnescaped), UriKind.Relative);

        // Step 2: Get the canonically escaped Path with only ascii characters
        //Get the escaped string for the part name as part names should have only ascii characters
        var partName = safeUnescapedUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);

        //The part name can be empty in cases where we were passed a pack URI that has no part component
        if (IsPartNameEmpty(partName))
            return string.Empty;
        return partName;
    }

    //Verifies whether the part name is empty. PartName can be empty in two cases :
    //1. Empty String
    //2. String with just the begining "/"
    private static bool IsPartNameEmpty(string partName)
    {
        Debug.Assert(partName != null,
            "Null reference check for this partName parameter should have been made earlier");

        // Uri.GetComponents may return a single forward slash when there is no absolute path.  
        // This is Whidbey PS399695.  Until that is changed, we check for both cases - either an entirely empty string,
        // or a single forward slash character.  Either case means there is no part name.
        if (partName.Length == 0 || (partName.Length == 1 && partName[0] == '/'))
            return true;
        return false;
    }


    internal sealed class ValidatedPartUri : Uri, IComparable<ValidatedPartUri>, IEquatable<ValidatedPartUri>
    {
        //String Uppercase variants

        private static readonly string _relationshipPartUpperCaseExtension = ".RELS";
        private static readonly string _relationshipPartUpperCaseSegmentName = "_RELS";

        private static readonly string _relsrelsUpperCaseExtension =
            string.Concat(_relationshipPartUpperCaseExtension, _relationshipPartUpperCaseExtension);

        //need to use the private constructor to initialize this particular partUri as we need this in the 
        //IsRelationshipPartUri, that is called from the constructor.
        private static readonly Uri _containerRelationshipNormalizedPartUri = new ValidatedPartUri("/_RELS/.RELS",
            true,
            false,
            true);


        private ValidatedPartUri _normalizedPartUri;
        private string _normalizedPartUriString;


        internal ValidatedPartUri(string partUriString)
            : this(partUriString, false, true, false /*dummy value as we will compute it later*/)
        {
        }

        //Use this constructor when you already know if a given string is a relationship
        //or no. One place this is used is while creating a normalized uri for a part Uri
        //This will optimize the code and we will not have to parse the Uri to find out
        //if it is a relationship part uri
        internal ValidatedPartUri(string partUriString, bool isRelationshipUri)
            : this(partUriString, false, false, isRelationshipUri)
        {
        }


        //Note - isRelationshipPartUri parameter is only meaningful if computeIsRelationship
        //bool is false, in which case, it means that we already know whether the partUriString
        //represents a relationship or no, and as such there is no need to compute/parse to
        //find out if its a relationship.
        private ValidatedPartUri(string partUriString, bool isNormalized, bool computeIsRelationship,
            bool isRelationshipPartUri)
            : base(partUriString, UriKind.Relative)
        {
            Debug.Assert(partUriString != null && partUriString.Length > 0);

            PartUriString = partUriString;
            IsNormalized = isNormalized;
            if (computeIsRelationship)
                IsRelationshipPartUri = IsRelationshipUri();
            else
                IsRelationshipPartUri = isRelationshipPartUri;
        }


        //Returns the PartUri string
        internal string PartUriString { get; }

        //Returns the normalized string for the part uri.            
        internal string NormalizedPartUriString
        {
            get
            {
                _normalizedPartUriString ??= GetNormalizedPartUriString();

                return _normalizedPartUriString;
            }
        }

        //Returns the normalized part uri
        internal ValidatedPartUri NormalizedPartUri
        {
            get
            {
                if (_normalizedPartUri == null)
                    _normalizedPartUri = GetNormalizedPartUri();

                return _normalizedPartUri;
            }
        }

        //Returns true, if the original string passed to create 
        //this object was normalized
        internal bool IsNormalized { get; }

        //Returns, true is the partUri is a relationship part uri
        internal bool IsRelationshipPartUri { get; }

        private static ReadOnlySpan<char> ForwardSlashSeparator => ['/'];


        int IComparable<ValidatedPartUri>.CompareTo(ValidatedPartUri otherPartUri)
        {
            return Compare(otherPartUri);
        }


        bool IEquatable<ValidatedPartUri>.Equals(ValidatedPartUri otherPartUri)
        {
            return Compare(otherPartUri) == 0;
        }


        // IsRelationshipPartUri method returns a boolean indicating whether the
        // Uri given is a relationship part Uri or no.
        private bool IsRelationshipUri()
        {
            var result = false;

            //exit early if the partUri does not end with the relationship extention
            if (!NormalizedPartUriString.EndsWith(_relationshipPartUpperCaseExtension, StringComparison.Ordinal))
                return false;

            // if uri is /_rels/.rels then we return true
            if (System.IO.Packaging.PackUriHelper.ComparePartUri(_containerRelationshipNormalizedPartUri, this) == 0)
                return true;

            // Look for pattern that matches: "XXX/_rels/YYY.rels" where XXX is zero or more part name characters and
            // YYY is any legal part name characters.
            // We can assume that the string is a valid URI because it would have been rejected by the Uri parsing
            // code in the Uri constructor if it wasn't.
            // Uri's are case insensitive so we can compare them by upper-casing them
            // Essentially, we will just look for the existence of a "folder" called _rels and the trailing extension
            // of .rels.  The folder must also be the last "folder".
            // Comparing using the normalized string to reduce the number of ToUpperInvariant operations
            // required for case-insensitive comparison
            var segments =
                NormalizedPartUriString.Split(
                    ForwardSlashSeparator); //new Uri(_defaultUri, this).Segments; //partUri.Segments cannot be called on a relative Uri;

            // String.Split, will always return an empty string as the
            // first member in the array as the string starts with a "/"

            Debug.Assert(segments.Length > 0 && segments[0] == string.Empty);

            //If the extension was not equal to .rels, we would have exited early.
            Debug.Assert(string.Equals(Path.GetExtension(segments[^1]), _relationshipPartUpperCaseExtension,
                StringComparison.Ordinal));

            // must be at least two segments and the last one must end with .RELs
            // and the length of the segment should be greater than just the extension.
            if (segments.Length >= 3 &&
                segments[^1].Length > _relationshipPartExtensionName.Length)
                // look for "_RELS" segment which must be second last segment
                result = string.Equals(segments[^2], _relationshipPartUpperCaseSegmentName, StringComparison.Ordinal);

            // In addition we need to make sure that the relationship is not created by taking another relationship
            // as the source of this uri. So XXX/_rels/_rels/YYY.rels.rels would be invalid.
            if (segments.Length > 3 && result)
                if (segments[^1].EndsWith(_relsrelsUpperCaseExtension, StringComparison.Ordinal))
                    // look for "_rels" segment in the third last segment
                    if (string.Equals(segments[^3], _relationshipPartUpperCaseSegmentName, StringComparison.Ordinal))
                        throw new ArgumentException(SR.NotAValidRelationshipPartUri);

            return result;
        }

        //Returns the normalized string for the part uri.            
        //Currently normalizing the PartUriString consists of only one step - 
        //1. Take the wellformed and escaped partUri string and case fold to UpperInvariant            
        private string GetNormalizedPartUriString()
        {
            //Case Fold the partUri string to Invariant Upper case (this helps us perform case insensitive comparison)
            //We follow the Simple case folding specified in the Unicode standard

            if (IsNormalized)
                return PartUriString;
            return PartUriString.ToUpperInvariant();
        }

        private ValidatedPartUri GetNormalizedPartUri()
        {
            if (IsNormalized)
                return this;
            return new ValidatedPartUri(_normalizedPartUriString,
                true,
                false,
                IsRelationshipPartUri);
        }

        private int Compare(ValidatedPartUri otherPartUri)
        {
            //If otherPartUri is null then we return 1
            if (otherPartUri == null)
                return 1;

            //Compare the normalized uri strings for the two part uris.
            return string.CompareOrdinal(NormalizedPartUriString, otherPartUri.NormalizedPartUriString);
        }
    }
}