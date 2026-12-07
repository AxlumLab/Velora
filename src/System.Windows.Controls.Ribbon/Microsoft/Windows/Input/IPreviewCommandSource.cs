// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input;

namespace Microsoft.Windows.Input
{
    public interface IPreviewCommandSource : ICommandSource
    {
        object PreviewCommandParameter
        {
            get;
        }
    }
}
