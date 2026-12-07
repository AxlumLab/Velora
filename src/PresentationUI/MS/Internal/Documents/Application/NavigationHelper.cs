// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  NavigationHelper is an internal utility class for Mongoose to deal
//  with Uri navigations.

using System;

namespace MS.Internal.Documents.Application
{
    internal static class NavigationHelper
    {
        internal static void NavigateToDocument(Document document)
        {
            Trace.SafeWrite(
               Trace.File,
               "Attempting to navigate to new document {0}.",
               document.Uri);

            Invariant.Assert(
               _navigate is not null,
                "Navigation delegate has not been assigned.");

            Invariant.Assert(
                document != null,
                "Target document has not been assigned.");

            _navigate(document.Uri);
        }

        internal static void NavigateToExternalUri(Uri uri)
        {
            Trace.SafeWrite(
                Trace.File,
                "Attempting to navigate to external Uri {0}.",
                uri);

            Invariant.Assert(
                _navigate is not null,
                "Navigation delegate has not been assigned.");

            Invariant.Assert(
                uri != null,
                "Target uri has not been assigned.");

            _navigate(uri);
        }


        internal static NavigateDelegate Navigate
        {
            get => _navigate;
            set => _navigate = value;
        }

        internal delegate void NavigateDelegate(Uri uri);

        private static NavigateDelegate _navigate;
    }
}
