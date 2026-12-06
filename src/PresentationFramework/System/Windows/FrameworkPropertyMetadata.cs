// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
// InvalidEnumArgumentException

// UpdateSourceTrigger

namespace System.Windows;

[Flags]
public enum FrameworkPropertyMetadataOptions
{
    None = 0x000,

    AffectsMeasure = 0x001,

    AffectsArrange = 0x002,

    AffectsParentMeasure = 0x004,

    AffectsParentArrange = 0x008,

    AffectsRender = 0x010,

    Inherits = 0x020,

    OverridesInheritanceBehavior = 0x040,

    NotDataBindable = 0x080,

    BindsTwoWayByDefault = 0x100,

    Journal = 0x400,

    SubPropertiesDoNotAffectRender = 0x800
}

public class FrameworkPropertyMetadata : UIPropertyMetadata
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata()
    {
        Initialize();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue) :
        base(defaultValue)
    {
        Initialize();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(PropertyChangedCallback propertyChangedCallback) :
        base(propertyChangedCallback)
    {
        Initialize();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback) :
        base(propertyChangedCallback)
    {
        Initialize();
        CoerceValueCallback = coerceValueCallback;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue,
        PropertyChangedCallback propertyChangedCallback) :
        base(defaultValue, propertyChangedCallback)
    {
        Initialize();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue,
        PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback) :
        base(defaultValue, propertyChangedCallback, coerceValueCallback)
    {
        Initialize();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue, FrameworkPropertyMetadataOptions flags) :
        base(defaultValue)
    {
        TranslateFlags(flags);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue,
        FrameworkPropertyMetadataOptions flags,
        PropertyChangedCallback propertyChangedCallback) :
        base(defaultValue, propertyChangedCallback)
    {
        TranslateFlags(flags);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue,
        FrameworkPropertyMetadataOptions flags,
        PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback) :
        base(defaultValue, propertyChangedCallback, coerceValueCallback)
    {
        TranslateFlags(flags);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue,
        FrameworkPropertyMetadataOptions flags,
        PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback,
        bool isAnimationProhibited) :
        base(defaultValue, propertyChangedCallback, coerceValueCallback, isAnimationProhibited)
    {
        TranslateFlags(flags);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public FrameworkPropertyMetadata(object defaultValue,
        FrameworkPropertyMetadataOptions flags,
        PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback,
        bool isAnimationProhibited,
        UpdateSourceTrigger defaultUpdateSourceTrigger) :
        base(defaultValue, propertyChangedCallback, coerceValueCallback, isAnimationProhibited)
    {
        if (!BindingOperations.IsValidUpdateSourceTrigger(defaultUpdateSourceTrigger))
            throw new InvalidEnumArgumentException("defaultUpdateSourceTrigger", (int)defaultUpdateSourceTrigger,
                typeof(UpdateSourceTrigger));
        if (defaultUpdateSourceTrigger == UpdateSourceTrigger.Default)
            throw new ArgumentException(SR.NoDefaultUpdateSourceTrigger, nameof(defaultUpdateSourceTrigger));

        TranslateFlags(flags);
        DefaultUpdateSourceTrigger = defaultUpdateSourceTrigger;
    }

    public bool AffectsMeasure
    {
        get => ReadFlag(MetadataFlags.FW_AffectsMeasureID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_AffectsMeasureID, value);
        }
    }

    public bool AffectsArrange
    {
        get => ReadFlag(MetadataFlags.FW_AffectsArrangeID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_AffectsArrangeID, value);
        }
    }

    public bool AffectsParentMeasure
    {
        get => ReadFlag(MetadataFlags.FW_AffectsParentMeasureID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_AffectsParentMeasureID, value);
        }
    }

    public bool AffectsParentArrange
    {
        get => ReadFlag(MetadataFlags.FW_AffectsParentArrangeID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_AffectsParentArrangeID, value);
        }
    }

    public bool AffectsRender
    {
        get => ReadFlag(MetadataFlags.FW_AffectsRenderID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_AffectsRenderID, value);
        }
    }

    public bool Inherits
    {
        get => IsInherited;
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            IsInherited = value;

            SetModified(MetadataFlags.FW_InheritsModifiedID);
        }
    }

    public bool OverridesInheritanceBehavior
    {
        get => ReadFlag(MetadataFlags.FW_OverridesInheritanceBehaviorID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_OverridesInheritanceBehaviorID, value);

            SetModified(MetadataFlags.FW_OverridesInheritanceBehaviorModifiedID);
        }
    }

    public bool IsNotDataBindable
    {
        get => ReadFlag(MetadataFlags.FW_IsNotDataBindableID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_IsNotDataBindableID, value);
        }
    }

    public bool BindsTwoWayByDefault
    {
        get => ReadFlag(MetadataFlags.FW_BindsTwoWayByDefaultID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_BindsTwoWayByDefaultID, value);
        }
    }

    public UpdateSourceTrigger DefaultUpdateSourceTrigger
    {
        // FW_DefaultUpdateSourceTriggerEnumBit1        = 0x40000000,
        // FW_DefaultUpdateSourceTriggerEnumBit2        = 0x80000000,
        get => (UpdateSourceTrigger)(((uint)_flags >> 30) & 0x3);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);
            if (!BindingOperations.IsValidUpdateSourceTrigger(value))
                throw new InvalidEnumArgumentException("value", (int)value, typeof(UpdateSourceTrigger));
            if (value == UpdateSourceTrigger.Default)
                throw new ArgumentException(SR.NoDefaultUpdateSourceTrigger, nameof(value));

            // FW_DefaultUpdateSourceTriggerEnumBit1        = 0x40000000,
            // FW_DefaultUpdateSourceTriggerEnumBit2        = 0x80000000,
            _flags = (MetadataFlags)(((uint)_flags & 0x3FFFFFFF) | ((uint)value << 30));
            SetModified(MetadataFlags.FW_DefaultUpdateSourceTriggerModifiedID);
        }
    }


    public bool Journal
    {
        get => ReadFlag(MetadataFlags.FW_ShouldBeJournaledID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_ShouldBeJournaledID, value);

            SetModified(MetadataFlags.FW_ShouldBeJournaledModifiedID);
        }
    }

    public bool SubPropertiesDoNotAffectRender
    {
        get => ReadFlag(MetadataFlags.FW_SubPropertiesDoNotAffectRenderID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_SubPropertiesDoNotAffectRenderID, value);

            SetModified(MetadataFlags.FW_SubPropertiesDoNotAffectRenderModifiedID);
        }
    }

    private bool ReadOnly
    {
        get => ReadFlag(MetadataFlags.FW_ReadOnlyID);
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.TypeMetadataCannotChangeAfterUse);

            WriteFlag(MetadataFlags.FW_ReadOnlyID, value);
        }
    }


    public bool IsDataBindingAllowed => !ReadFlag(MetadataFlags.FW_IsNotDataBindableID) && !ReadOnly;

    private void Initialize()
    {
        // FW_DefaultUpdateSourceTriggerEnumBit1        = 0x40000000,
        // FW_DefaultUpdateSourceTriggerEnumBit2        = 0x80000000,
        _flags = (MetadataFlags)(((uint)_flags & 0x3FFFFFFF) | ((uint)UpdateSourceTrigger.PropertyChanged << 30));
    }

    private static bool IsFlagSet(FrameworkPropertyMetadataOptions flag, FrameworkPropertyMetadataOptions flags)
    {
        return (flags & flag) != 0;
    }

    private void TranslateFlags(FrameworkPropertyMetadataOptions flags)
    {
        Initialize();

        // Convert flags to state sets. If a flag is set, then,
        // the value is set on the respective property. Otherwise,
        // the state remains unset

        // This means that state is cumulative across base classes
        // on a merge where appropriate

        if (IsFlagSet(FrameworkPropertyMetadataOptions.AffectsMeasure, flags)) AffectsMeasure = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.AffectsArrange, flags)) AffectsArrange = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.AffectsParentMeasure, flags)) AffectsParentMeasure = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.AffectsParentArrange, flags)) AffectsParentArrange = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.AffectsRender, flags)) AffectsRender = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.Inherits, flags)) IsInherited = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior, flags))
            OverridesInheritanceBehavior = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.NotDataBindable, flags)) IsNotDataBindable = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, flags)) BindsTwoWayByDefault = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.Journal, flags)) Journal = true;

        if (IsFlagSet(FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender, flags))
            SubPropertiesDoNotAffectRender = true;
    }

    internal override PropertyMetadata CreateInstance()
    {
        return new FrameworkPropertyMetadata();
    }

    protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
    {
        // Does parameter validation
        base.Merge(baseMetadata, dp);

        // Source type is guaranteed to be the same type or base type
        if (baseMetadata is FrameworkPropertyMetadata fbaseMetadata)
        {
            // Merge source metadata into this

            // Modify metadata merge state fields directly (not through accessors
            // so that "modified" bits remain intact

            // Merge state
            // Defaults to false, derived classes can only enable
            WriteFlag(MetadataFlags.FW_AffectsMeasureID,
                ReadFlag(MetadataFlags.FW_AffectsMeasureID) | fbaseMetadata.AffectsMeasure);
            WriteFlag(MetadataFlags.FW_AffectsArrangeID,
                ReadFlag(MetadataFlags.FW_AffectsArrangeID) | fbaseMetadata.AffectsArrange);
            WriteFlag(MetadataFlags.FW_AffectsParentMeasureID,
                ReadFlag(MetadataFlags.FW_AffectsParentMeasureID) | fbaseMetadata.AffectsParentMeasure);
            WriteFlag(MetadataFlags.FW_AffectsParentArrangeID,
                ReadFlag(MetadataFlags.FW_AffectsParentArrangeID) | fbaseMetadata.AffectsParentArrange);
            WriteFlag(MetadataFlags.FW_AffectsRenderID,
                ReadFlag(MetadataFlags.FW_AffectsRenderID) | fbaseMetadata.AffectsRender);
            WriteFlag(MetadataFlags.FW_BindsTwoWayByDefaultID,
                ReadFlag(MetadataFlags.FW_BindsTwoWayByDefaultID) | fbaseMetadata.BindsTwoWayByDefault);
            WriteFlag(MetadataFlags.FW_IsNotDataBindableID,
                ReadFlag(MetadataFlags.FW_IsNotDataBindableID) | fbaseMetadata.IsNotDataBindable);

            // Override state
            if (!IsModified(MetadataFlags.FW_SubPropertiesDoNotAffectRenderModifiedID))
                WriteFlag(MetadataFlags.FW_SubPropertiesDoNotAffectRenderID,
                    fbaseMetadata.SubPropertiesDoNotAffectRender);

            if (!IsModified(MetadataFlags.FW_InheritsModifiedID)) IsInherited = fbaseMetadata.Inherits;

            if (!IsModified(MetadataFlags.FW_OverridesInheritanceBehaviorModifiedID))
                WriteFlag(MetadataFlags.FW_OverridesInheritanceBehaviorID, fbaseMetadata.OverridesInheritanceBehavior);

            if (!IsModified(MetadataFlags.FW_ShouldBeJournaledModifiedID))
                WriteFlag(MetadataFlags.FW_ShouldBeJournaledID, fbaseMetadata.Journal);

            if (!IsModified(MetadataFlags.FW_DefaultUpdateSourceTriggerModifiedID))
                // FW_DefaultUpdateSourceTriggerEnumBit1        = 0x40000000,
                // FW_DefaultUpdateSourceTriggerEnumBit2        = 0x80000000,
                _flags = (MetadataFlags)(((uint)_flags & 0x3FFFFFFF) |
                                         ((uint)fbaseMetadata.DefaultUpdateSourceTrigger << 30));
        }
    }


    protected override void OnApply(DependencyProperty dp, Type targetType)
    {
        // Remember if this is the metadata for a ReadOnly property
        ReadOnly = dp.ReadOnly;

        base.OnApply(dp, targetType);
    }

    internal void SetModified(MetadataFlags id)
    {
        WriteFlag(id, true);
    }

    internal bool IsModified(MetadataFlags id)
    {
        return ReadFlag(id);
    }
}