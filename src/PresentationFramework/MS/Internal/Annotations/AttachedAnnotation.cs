// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     AttachedAnnotation defines the IAttachedAnnotation interface
//

using System.Windows;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;

namespace MS.Internal.Annotations;

[Flags]
internal enum AttachmentLevel
{
    Full = 0x00000007,
    StartPortion = 0x00000004,
    MiddlePortion = 0x00000002,
    EndPortion = 0x00000001,
    Incomplete = 0x00000100,
    Unresolved = 0x00000000
}

internal interface IAttachedAnnotation : IAnchorInfo
{
    object AttachedAnchor { get; }

    object FullyAttachedAnchor { get; }

    AttachmentLevel AttachmentLevel { get; }

    DependencyObject Parent { get; }

    Point AnchorPoint { get; }

    AnnotationStore Store { get; }

    bool IsAnchorEqual(object o);
}