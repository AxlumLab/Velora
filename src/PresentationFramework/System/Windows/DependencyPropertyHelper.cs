// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Helper class for miscellaneous framework-level features related
// to DependencyProperties.
//
// See spec at GetValueSource.mht
//

using MS.Internal;

namespace System.Windows;

public enum BaseValueSource
{
    Unknown = BaseValueSourceInternal.Unknown,
    Default = BaseValueSourceInternal.Default,
    Inherited = BaseValueSourceInternal.Inherited,
    DefaultStyle = BaseValueSourceInternal.ThemeStyle,
    DefaultStyleTrigger = BaseValueSourceInternal.ThemeStyleTrigger,
    Style = BaseValueSourceInternal.Style,
    TemplateTrigger = BaseValueSourceInternal.TemplateTrigger,
    StyleTrigger = BaseValueSourceInternal.StyleTrigger,
    ImplicitStyleReference = BaseValueSourceInternal.ImplicitReference,
    ParentTemplate = BaseValueSourceInternal.ParentTemplate,
    ParentTemplateTrigger = BaseValueSourceInternal.ParentTemplateTrigger,
    Local = BaseValueSourceInternal.Local
}

public struct ValueSource
{
    internal ValueSource(BaseValueSourceInternal source, bool isExpression, bool isAnimated, bool isCoerced,
        bool isCurrent)
    {
        // this cast is justified because the public BaseValueSource enum
        // values agree with the internal BaseValueSourceInternal enum values.
        BaseValueSource = (BaseValueSource)source;

        IsExpression = isExpression;
        IsAnimated = isAnimated;
        IsCoerced = isCoerced;
        IsCurrent = isCurrent;
    }

    public BaseValueSource BaseValueSource { get; }

    public bool IsExpression { get; }

    public bool IsAnimated { get; }

    public bool IsCoerced { get; }

    public bool IsCurrent { get; }


    public override int GetHashCode()
    {
        return BaseValueSource.GetHashCode();
    }

    public override bool Equals(object o)
    {
        if (o is ValueSource that)
            return BaseValueSource == that.BaseValueSource &&
                   IsExpression == that.IsExpression &&
                   IsAnimated == that.IsAnimated &&
                   IsCoerced == that.IsCoerced;

        return false;
    }

    public static bool operator ==(ValueSource vs1, ValueSource vs2)
    {
        return vs1.Equals(vs2);
    }

    public static bool operator !=(ValueSource vs1, ValueSource vs2)
    {
        return !vs1.Equals(vs2);
    }
}

public static class DependencyPropertyHelper
{
    public static ValueSource GetValueSource(DependencyObject dependencyObject, DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        ArgumentNullException.ThrowIfNull(dependencyProperty);

        dependencyObject.VerifyAccess();

        var source = dependencyObject.GetValueSource(dependencyProperty, null, out var hasModifiers,
            out var isExpression, out var isAnimated, out var isCoerced, out var isCurrent);

        return new ValueSource(source, isExpression, isAnimated, isCoerced, isCurrent);
    }

    public static bool IsTemplatedValueDynamic(DependencyObject elementInTemplate,
        DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(elementInTemplate);
        ArgumentNullException.ThrowIfNull(dependencyProperty);

        FrameworkObject child = new(elementInTemplate);
        var templatedParent = child.TemplatedParent;

        if (templatedParent == null)
            throw new ArgumentException(SR.ElementMustBelongToTemplate, nameof(elementInTemplate));

        var templateChildIndex = child.TemplateChildIndex;
        return StyleHelper.IsValueDynamic(templatedParent, templateChildIndex, dependencyProperty);
    }
}