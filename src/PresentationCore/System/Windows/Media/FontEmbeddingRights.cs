// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Definition of FontEmbeddingRight enum. The FontEmbeddingRight enum is used to describe
// font embedding permissions specified in an OpenType font file.
//
//


namespace System.Windows.Media;

public enum FontEmbeddingRight
{
    Installable = 0,

    InstallableButNoSubsetting,

    InstallableButWithBitmapsOnly,

    InstallableButNoSubsettingAndWithBitmapsOnly,

    RestrictedLicense,

    PreviewAndPrint,

    PreviewAndPrintButNoSubsetting,

    PreviewAndPrintButWithBitmapsOnly,

    PreviewAndPrintButNoSubsettingAndWithBitmapsOnly,

    Editable,

    EditableButNoSubsetting,

    EditableButWithBitmapsOnly,

    EditableButNoSubsettingAndWithBitmapsOnly
}