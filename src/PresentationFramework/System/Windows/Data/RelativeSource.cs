// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines RelativeSource MarkupExtension.
//

using System.ComponentModel;
using System.Windows.Markup;
// ISupportInitialize

// MarkupExtension

namespace System.Windows.Data;

public enum RelativeSourceMode
{
    PreviousData,

    TemplatedParent,

    Self,

    FindAncestor
}

[MarkupExtensionReturnType(typeof(RelativeSource))]
public class RelativeSource : MarkupExtension, ISupportInitialize
{
    private static RelativeSource s_previousData;
    private static RelativeSource s_templatedParent;
    private static RelativeSource s_self;
    private int _ancestorLevel = -1; // while -1, indicates _mode has not been set
    private Type _ancestorType;


    private RelativeSourceMode _mode;

    public RelativeSource()
    {
        // default mode to FindAncestor so that setting Type and Level would be OK
        _mode = RelativeSourceMode.FindAncestor;
    }

    public RelativeSource(RelativeSourceMode mode)
    {
        InitializeMode(mode);
    }

    public RelativeSource(RelativeSourceMode mode, Type ancestorType, int ancestorLevel)
    {
        InitializeMode(mode);
        AncestorType = ancestorType;
        AncestorLevel = ancestorLevel;
    }


    public static RelativeSource PreviousData
    {
        get
        {
            s_previousData ??= new RelativeSource(RelativeSourceMode.PreviousData);
            return s_previousData;
        }
    }

    public static RelativeSource TemplatedParent
    {
        get
        {
            s_templatedParent ??= new RelativeSource(RelativeSourceMode.TemplatedParent);
            return s_templatedParent;
        }
    }

    public static RelativeSource Self
    {
        get
        {
            s_self ??= new RelativeSource(RelativeSourceMode.Self);
            return s_self;
        }
    }

    [ConstructorArgument("mode")]
    public RelativeSourceMode Mode
    {
        get => _mode;
        set
        {
            if (IsUninitialized)
                InitializeMode(value);
            else if (value != _mode) // mode changes are not allowed
                throw new InvalidOperationException(SR.RelativeSourceModeIsImmutable);
        }
    }

    public Type AncestorType
    {
        get => _ancestorType;
        set
        {
            if (IsUninitialized)
            {
                Debug.Assert(_mode == RelativeSourceMode.FindAncestor);
                AncestorLevel = 1; // lock the mode and set default level
            }

            if (_mode != RelativeSourceMode.FindAncestor)
            {
                // in all other modes, AncestorType should not get set to a non-null value
                if (value != null)
                    throw new InvalidOperationException(SR.RelativeSourceNotInFindAncestorMode);
            }
            else
            {
                _ancestorType = value;
            }
        }
    }

    public int AncestorLevel
    {
        get => _ancestorLevel;
        set
        {
            Debug.Assert(!IsUninitialized || _mode == RelativeSourceMode.FindAncestor);

            if (_mode != RelativeSourceMode.FindAncestor)
            {
                // in all other modes, AncestorLevel should not get set to a non-zero value
                if (value != 0)
                    throw new InvalidOperationException(SR.RelativeSourceNotInFindAncestorMode);
            }
            else if (value < 1)
            {
                throw new ArgumentOutOfRangeException(SR.RelativeSourceInvalidAncestorLevel);
            }
            else
            {
                _ancestorLevel = value;
            }
        }
    }


    private bool IsUninitialized => _ancestorLevel == -1;


    void ISupportInitialize.BeginInit()
    {
    }

    void ISupportInitialize.EndInit()
    {
        if (IsUninitialized)
            throw new InvalidOperationException(SR.RelativeSourceNeedsMode);
        if (_mode == RelativeSourceMode.FindAncestor && AncestorType == null)
            throw new InvalidOperationException(SR.RelativeSourceNeedsAncestorType);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeAncestorType()
    {
        return _mode == RelativeSourceMode.FindAncestor;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeAncestorLevel()
    {
        return _mode == RelativeSourceMode.FindAncestor;
    }


    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (_mode == RelativeSourceMode.PreviousData)
            return PreviousData;
        if (_mode == RelativeSourceMode.Self)
            return Self;
        if (_mode == RelativeSourceMode.TemplatedParent)
            return TemplatedParent;
        return this;
    }

    private void InitializeMode(RelativeSourceMode mode)
    {
        Debug.Assert(IsUninitialized);

        if (mode == RelativeSourceMode.FindAncestor)
        {
            // default level
            _ancestorLevel = 1;
            _mode = mode;
        }
        else if (mode is RelativeSourceMode.PreviousData
                 or RelativeSourceMode.Self
                 or RelativeSourceMode.TemplatedParent)
        {
            _ancestorLevel = 0;
            _mode = mode;
        }
        else
        {
            throw new ArgumentException(SR.RelativeSourceModeInvalid, nameof(mode));
        }
    }
}