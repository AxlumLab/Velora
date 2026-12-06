// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;

namespace MS.Internal.ComponentModel;

internal class PropertyChangeTracker : Expression
{
    internal EventHandler Changed;

    private DependencyObject _object;
    private DependencyProperty _property;

    internal PropertyChangeTracker(DependencyObject obj, DependencyProperty property)
        : base(ExpressionMode.NonSharable | ExpressionMode.ForwardsInvalidations)
    {
        Debug.Assert(obj != null && property != null);
        _object = obj;
        _property = property;
        ChangeSources(_object, _property, [new DependencySource(obj, property)]);
    }

    internal bool CanClose => Changed == null;

    internal override void OnPropertyInvalidation(DependencyObject d, DependencyPropertyChangedEventArgs args)
    {
        var dp = args.Property;
        if (_object == d && _property == dp && Changed != null) Changed(_object, EventArgs.Empty);
    }

    internal void Close()
    {
        _object = null;
        _property = null;
        ChangeSources(null, null, null);
    }
}