// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Extension of DrawingVisual for state that TextBoxView needs.
//

using System.Windows.Media;

namespace System.Windows.Controls;

internal class TextBoxLineDrawingVisual : DrawingVisual
{
    internal bool DiscardOnArrange { get; set; }
}