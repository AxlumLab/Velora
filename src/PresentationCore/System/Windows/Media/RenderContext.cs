// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.Composition;

//
//
// Description:
//      Accumulates state during a render pass of the scene.
//

namespace System.Windows.Media;

internal sealed class RenderContext
{
    internal DUCE.Channel Channel { get; private set; }

    internal DUCE.ResourceHandle Root { get; private set; }


    internal void Initialize(
        DUCE.Channel channel,
        DUCE.ResourceHandle root)
    {
        Debug.Assert(channel != null);

        Channel = channel;
        Root = root;
    }
}