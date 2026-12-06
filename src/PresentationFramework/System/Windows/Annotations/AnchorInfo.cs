// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     IAnchorInfo is the public portion of IAttachedAnnotation.
//

namespace System.Windows.Annotations;

public interface IAnchorInfo
{
    Annotation Annotation { get; }

    AnnotationResource Anchor { get; }

    object ResolvedAnchor { get; }
}