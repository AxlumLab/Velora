// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;

namespace System.Windows.Media;

public partial class MediaTimeline : Timeline
{
    public static readonly DependencyProperty SourceProperty;


    internal static Uri s_Source = null;


    static MediaTimeline()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(MediaTimeline);
        SourceProperty =
            RegisterProperty("Source",
                typeof(Uri),
                typeofThis,
                null,
                null,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);
        set => SetValueInternal(SourceProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Source
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new MediaTimeline Clone()
    {
        return (MediaTimeline)base.Clone();
    }

    public new MediaTimeline CloneCurrentValue()
    {
        return (MediaTimeline)base.CloneCurrentValue();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new MediaTimeline();
    }
}