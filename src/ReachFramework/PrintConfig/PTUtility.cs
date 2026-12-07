// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


Abstract:

    Definition and implementation of the internal PTUtility class, which
    contains static utility functions used internally only.



--*/

using System.Resources;

namespace MS.Internal.Printing.Configuration
{
    internal static class PTUtility
    {
        public static bool IsSuccessCode(uint hResult)
        {
            return (hResult < 0x80000000);
        }

        public static string GetTextFromResource(string key)
        {
            return _resManager.GetString(key, System.Threading.Thread.CurrentThread.CurrentUICulture);
        }

        private static ResourceManager _resManager =
            new ResourceManager("System.Printing", typeof(PTUtility).Assembly);
    }
}
