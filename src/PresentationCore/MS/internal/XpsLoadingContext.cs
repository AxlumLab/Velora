// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Unified XPS package-boundary enforcement and ambient loading context.
//
// Provides three entry points for XPS same-package containment checks:
//
//   1. IsUriAllowedInCurrentContext(uri)
//      Ambient check using AsyncLocal — used by PresentationCore sinks
//      (BitmapDecoder, PixelShader) that have no element context.
//
//   2. IsUriAllowedAgainstPackage(origin, uri)
//      Origin-tagged check — used for deferred/lazy resource loading
//      (FontSource, BitmapDownload, ColorContext) where the ambient context
//      is no longer active but the originating package URI was captured.
//
//   3. IsAllowedPackageRelativeUri(parentUri, resolvedUri)
//      Explicit check — used by PresentationFramework sinks
//      (DocumentReference, PageContent, Glyphs, ResourceDictionary) that
//      have access to the parent element's BaseUri.
//
// Set by PresentationFramework's XpsValidatingLoader during XPS content parsing.
//
// Kill switch (default off):
//   Switch.System.Windows.DisableXpsPackageBoundaryRestriction
//
// Security note:
//   Do NOT relax these checks without security review.
//   Fail-closed semantics are intentional.

using System.IO;
using System.IO.Packaging;
using System.Threading;

namespace MS.Internal;

internal static class XpsLoadingContext
{
    private static readonly AsyncLocal<Uri> s_activePackageUri = new();

    internal static Uri ActivePackageUri
    {
        get => s_activePackageUri.Value;
        set => s_activePackageUri.Value = value;
    }

    internal static bool IsActive => s_activePackageUri.Value != null;


    internal static bool IsUriAllowedInCurrentContext(Uri uri)
    {
        return IsUriAllowedAgainstPackage(s_activePackageUri.Value, uri);
    }


    internal static bool IsUriAllowedAgainstPackage(Uri xpsPackageOrigin, Uri uri)
    {
        if (CoreAppContextSwitches.DisableXpsPackageBoundaryRestriction) return true;

        if (xpsPackageOrigin == null) return true; // Not in XPS context — allow everything

        return IsSamePackageUri(xpsPackageOrigin, uri);
    }


    internal static bool IsAllowedPackageRelativeUri(Uri parentUri, Uri resolvedUri)
    {
        if (CoreAppContextSwitches.DisableXpsPackageBoundaryRestriction) return true;

        if (resolvedUri == null) return false;

        if (!IsXpsPackageContext(parentUri))
        {
            if (parentUri == null && IsActive)
            {
                parentUri = s_activePackageUri.Value;
                if (parentUri == null) return true;
            }
            else
            {
                return true;
            }
        }

        return IsSamePackageUri(parentUri, resolvedUri);
    }

    internal static void EnforcePackageRelativeUri(Uri parentUri, Uri resolvedUri)
    {
        if (!IsAllowedPackageRelativeUri(parentUri, resolvedUri))
            throw new FileFormatException(SR.Resource_XpsPackageBoundaryViolation);
    }

    internal static bool IsXpsPackageContext(Uri uri)
    {
        if (uri == null || !uri.IsAbsoluteUri) return false;

        if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase)) return false;

        var authority = uri.Authority ?? string.Empty;
        if (authority.StartsWith("application:", StringComparison.OrdinalIgnoreCase)
            || authority.StartsWith("siteoforigin:", StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }


    private static bool IsSamePackageUri(Uri packageOrigin, Uri uri)
    {
        if (uri == null || !uri.IsAbsoluteUri) return true; // Relative URIs are resolved later; allow them

        // In XPS context, only pack:// URIs from the same package are allowed
        if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack,
                StringComparison
                    .OrdinalIgnoreCase)) return false; // http, https, file, UNC — all blocked in XPS context

        // Reject WPF internal pack authorities (application:, siteoforigin:)
        // which point outside the current XPS package
        var authority = uri.Authority ?? string.Empty;
        if (authority.StartsWith("application:", StringComparison.OrdinalIgnoreCase)
            || authority.StartsWith("siteoforigin:", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            var resolvedPackage = PackUriHelper.GetPackageUri(uri);
            Uri originPackage;

            try
            {
                originPackage = PackUriHelper.GetPackageUri(packageOrigin);
            }
            catch (ArgumentException)
            {
                originPackage = packageOrigin;
            }
            catch (InvalidOperationException)
            {
                originPackage = packageOrigin;
            }
            catch (UriFormatException)
            {
                originPackage = packageOrigin;
            }

            return resolvedPackage != null
                   && originPackage != null
                   && originPackage.Equals(resolvedPackage);
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (UriFormatException)
        {
            return false;
        }
    }
}