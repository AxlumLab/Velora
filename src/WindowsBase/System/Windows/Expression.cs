// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows;

internal enum ExpressionMode
{
    None = 0,

    NonSharable,

    ForwardsInvalidations,

    SupportsUnboundSources
}

[TypeConverter(typeof(ExpressionConverter))]
public class Expression
{
    internal static readonly object NoValue = new();

    private InternalFlags _flags;

    internal Expression() : this(ExpressionMode.None)
    {
    }

    internal Expression(ExpressionMode mode)
    {
        _flags = 0;

        switch (mode)
        {
            case ExpressionMode.None:
                break;

            case ExpressionMode.NonSharable:
                _flags |= InternalFlags.NonShareable;
                break;

            case ExpressionMode.ForwardsInvalidations:
                _flags |= InternalFlags.ForwardsInvalidations;
                _flags |= InternalFlags.NonShareable;
                break;

            case ExpressionMode.SupportsUnboundSources:
                _flags |= InternalFlags.ForwardsInvalidations;
                _flags |= InternalFlags.NonShareable;
                _flags |= InternalFlags.SupportsUnboundSources;
                break;

            default:
                throw new ArgumentException(SR.UnknownExpressionMode);
        }
    }


    // Determines if Expression can be attached:
    //    1) If Shareable
    //    2) If NonShareable and not HasBeenAttached
    internal bool Attachable =>
        // Once a NonShareable has been Attached, it can't be used anywhere
        // else again (even if it's been Detached)
        Shareable || !HasBeenAttached;

    internal bool Shareable => (_flags & InternalFlags.NonShareable) == 0;

    internal bool ForwardsInvalidations => (_flags & InternalFlags.ForwardsInvalidations) != 0;

    internal bool SupportsUnboundSources => (_flags & InternalFlags.SupportsUnboundSources) != 0;

    internal bool HasBeenAttached => (_flags & InternalFlags.Attached) != 0;

    internal bool HasBeenDetached => (_flags & InternalFlags.Detached) != 0;


    // We need this Clone method to copy a binding during Freezable.Copy.  We shouldn't be taking
    // the target object/dp parameters here, but Binding.ProvideValue requires it.  (Binding
    // could probably be re-factored so that we don't need this).
    internal virtual Expression Copy(DependencyObject targetObject, DependencyProperty targetDP)
    {
        // By default, just use the same copy.
        return this;
    }


    internal virtual DependencySource[] GetSources()
    {
        return null;
    }

    internal virtual object GetValue(DependencyObject d, DependencyProperty dp)
    {
        return DependencyProperty.UnsetValue;
    }

    internal virtual bool SetValue(DependencyObject d, DependencyProperty dp, object value)
    {
        return false;
    }

    internal virtual void OnAttach(DependencyObject d, DependencyProperty dp)
    {
    }

    internal virtual void OnDetach(DependencyObject d, DependencyProperty dp)
    {
    }

    internal virtual void OnPropertyInvalidation(DependencyObject d, DependencyPropertyChangedEventArgs args)
    {
    }


    internal void ChangeSources(DependencyObject d, DependencyProperty dp, DependencySource[] newSources)
    {
        if (!ForwardsInvalidations)
        {
            ArgumentNullException.ThrowIfNull(d);
            ArgumentNullException.ThrowIfNull(dp);
        }

        if (Shareable) throw new InvalidOperationException(SR.ShareableExpressionsCannotChangeSources);

        DependencyObject.ValidateSources(d, newSources, this);

        // Additional validation in callee
        if (ForwardsInvalidations)
            DependencyObject.ChangeExpressionSources(this, null, null, newSources);
        else
            DependencyObject.ChangeExpressionSources(this, d, dp, newSources);
    }

    internal void MarkAttached()
    {
        _flags |= InternalFlags.Attached;
    }

    internal void MarkDetached()
    {
        _flags |= InternalFlags.Detached;
    }

    [Flags]
    private enum InternalFlags
    {
        None = 0x0,
        NonShareable = 0x1,
        ForwardsInvalidations = 0x2,
        SupportsUnboundSources = 0x4,
        Attached = 0x8,
        Detached = 0x10
    }
}