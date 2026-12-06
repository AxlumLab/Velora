// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
                                                                              
    Module Name:                                                                
        UriEqualityComparer.cs                                                             
                                                                              
    Abstract:
        This file implements an IEqualityComparer for System.Uri
	System.Uri.Equals ignores the uri fragment which means
	http://example.com/page is equal to http://example.com/page#fragment
        This causes cache lookups in hash tables and dictionaries to fail
                
--*/

namespace MS.Internal
{
    internal class UriComparer : IEqualityComparer<Uri>
    {

        public static UriComparer Default
        {
            get { return _default; }
        }



        public bool Equals(Uri a, Uri b)
        {
            if(object.ReferenceEquals(a, b))
            {
                return true;
            }
            
            if (a == null || b == null)
            {
                return false;
            }

            return String.Equals(a.ToString(), b.ToString(), StringComparison.Ordinal);
        }

        public int GetHashCode(Uri uri)
        {
            if (uri == null)
            {
                return _nullHashcode;
            }

            string uriAsString = uri.ToString();
            if(uriAsString == null)
            {
                return _nullHashcode;
            }

            return uriAsString.GetHashCode();
        }



        private static readonly UriComparer _default = new UriComparer();
        private static readonly int _nullHashcode = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(null);

    }
}
