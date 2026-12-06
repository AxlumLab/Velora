// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace System.Windows.Media;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct UriHolder
{
    internal Uri BaseUri;

    internal Uri OriginalUri;
}

internal static class TypeConverterHelper
{
    internal static UriHolder GetUriFromUriContext(ITypeDescriptorContext context, object inputString)
    {
        UriHolder uriHolder = new();

        if (inputString is string)
        {
            uriHolder.OriginalUri = new Uri((string)inputString, UriKind.RelativeOrAbsolute);
        }
        else
        {
            Debug.Assert(inputString is Uri);
            uriHolder.OriginalUri = (Uri)inputString;
        }

        if (!uriHolder.OriginalUri.IsAbsoluteUri)
            //Debug.Assert (context != null, "Context should not be null");
            if (context != null)
            {
                var iuc = (IUriContext)context.GetService(typeof(IUriContext));

                //Debug.Assert (iuc != null, "IUriContext should not be null here");
                if (iuc != null)
                {
                    // the base uri is NOT ""
                    if (iuc.BaseUri != null)
                    {
                        uriHolder.BaseUri = iuc.BaseUri;

                        if (!uriHolder.BaseUri.IsAbsoluteUri)
                            uriHolder.BaseUri = new Uri(BaseUriHelper.BaseUri, uriHolder.BaseUri);
                    } // uriHolder.BaseUriString != ""
                    else
                    {
                        // if we reach here, the base uri we got from IUriContext is ""
                        // and the inputString is a relative uri.  Here we resolve it to
                        // application's base
                        uriHolder.BaseUri = BaseUriHelper.BaseUri;
                    }
                } // iuc != null
            } // context!= null

        // uriHolder.OriginalUri.IsAbsoluteUri == false
        return uriHolder;
    }
}