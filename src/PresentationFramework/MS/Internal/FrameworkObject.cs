// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Explicit polymorphism between FrameworkElement and FrameworkContentElement
//

/*
    This struct is intended for use as a local variable (i.e. on the stack, not
    on the heap) in situations where a DependencyObject must be cast to
    FrameworkElement or FrameworkContentElement.  It is a replacement for the
    Helper.DowncastToFEorFCE pattern.  It generates less code and uses the
    same amount of memory on the stack, but is more readable.

    Instead of

        DependencyObject d;
        FrameworkElement fe;
        FrameworkContentElement fce;

        Helper.DowncastToFEorFCE(d, out fe, out fce, false);

        if (fe != null)
        {
            fe.SomeMethod(arg);
        }
        else if (fce != null)
        {
            fce.SomeMethod(arg);
        }

    you would write

        DependencyObject d;
        FrameworkObject fo = new FrameworkObject(d);

        fo.SomeMethod(arg);
*/

using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;
// Visual, etc.

// Visual3D, etc.

namespace MS.Internal;

internal struct FrameworkObject
{
    internal FrameworkObject(DependencyObject d)
    {
        // [code should be identical to Reset(d)]
        DO = d;

        FE = d as FrameworkElement;
        FCE = d as FrameworkContentElement;
    }

    internal FrameworkObject(DependencyObject d, bool throwIfNeither)
        : this(d)
    {
        if (throwIfNeither && FE == null && FCE == null)
        {
            var arg = d != null ? d.GetType() : (object)"NULL";
            throw new InvalidOperationException(SR.Format(SR.MustBeFrameworkDerived, arg));
        }
    }

    internal FrameworkObject(FrameworkElement fe, FrameworkContentElement fce)
    {
        FE = fe;
        FCE = fce;

        if (fe != null)
            DO = fe;
        else
            DO = fce;
    }

    internal void Reset(DependencyObject d)
    {
        DO = d;

        FE = d as FrameworkElement;
        FCE = d as FrameworkContentElement;
    }


    internal FrameworkElement FE { get; private set; }

    internal FrameworkContentElement FCE { get; private set; }

    internal DependencyObject DO { get; private set; }

    internal bool IsFE => FE != null;
    internal bool IsFCE => FCE != null;
    internal bool IsValid => FE != null || FCE != null;


    // logical parent
    internal DependencyObject Parent
    {
        get
        {
            if (IsFE) return FE.Parent;

            if (IsFCE) return FCE.Parent;

            return null;
        }
    }

    internal int TemplateChildIndex
    {
        get
        {
            if (IsFE) return FE.TemplateChildIndex;

            if (IsFCE) return FCE.TemplateChildIndex;

            return -1;
        }
    }

    internal DependencyObject TemplatedParent
    {
        get
        {
            if (IsFE) return FE.TemplatedParent;

            if (IsFCE) return FCE.TemplatedParent;

            return null;
        }
    }

    internal Style ThemeStyle
    {
        get
        {
            if (IsFE) return FE.ThemeStyle;

            if (IsFCE) return FCE.ThemeStyle;

            return null;
        }
    }

    internal XmlLanguage Language
    {
        get
        {
            if (IsFE) return FE.Language;

            if (IsFCE) return FCE.Language;

            return null;
        }
    }

    internal FrameworkTemplate TemplateInternal
    {
        get
        {
            if (IsFE) return FE.TemplateInternal;

            return null;
        }
    }

    internal FrameworkObject FrameworkParent
    {
        get
        {
            if (IsFE)
            {
                var parent = FE.ContextVerifiedGetParent();

                // NOTE: Logical parent can only be an FE, FCE
                if (parent != null)
                {
                    Invariant.Assert(parent is FrameworkElement or FrameworkContentElement);

                    if (FE.IsParentAnFE) return new FrameworkObject((FrameworkElement)parent, null);

                    return new FrameworkObject(null, (FrameworkContentElement)parent);
                }

                // This is when current does not have a logical parent that is an fe or fce
                var foParent = GetContainingFrameworkElement(FE.InternalVisualParent);
                if (foParent.IsValid) return foParent;

                // allow subclasses to override (e.g. Popup)
                foParent.Reset(FE.GetUIParentCore());
                if (foParent.IsValid) return foParent;

                // try InheritanceContext
                foParent.Reset(Helper.FindMentor(FE.InheritanceContext));
                return foParent;
            }

            if (IsFCE)
            {
                var parent = FCE.Parent;

                // NOTE: Logical parent can only be an FE, FCE
                if (parent != null)
                {
                    Invariant.Assert(parent is FrameworkElement or FrameworkContentElement);

                    if (FCE.IsParentAnFE) return new FrameworkObject((FrameworkElement)parent, null);

                    return new FrameworkObject(null, (FrameworkContentElement)parent);
                }

                // This is when current does not have a logical parent that is an fe or fce
                parent = ContentOperations.GetParent(FCE);
                var foParent = GetContainingFrameworkElement(parent);
                if (foParent.IsValid) return foParent;

                // try InheritanceContext
                foParent.Reset(Helper.FindMentor(FCE.InheritanceContext));
                return foParent;
            }

            return GetContainingFrameworkElement(DO);
        }
    }

    internal static FrameworkObject GetContainingFrameworkElement(DependencyObject current)
    {
        FrameworkObject fo = new(current);

        while (!fo.IsValid && fo.DO != null)
            if (fo.DO is Visual visual)
                fo.Reset(VisualTreeHelper.GetParent(visual));
            else if (fo.DO is ContentElement ce)
                fo.Reset(ContentOperations.GetParent(ce));
            else if (fo.DO is Visual3D visual3D)
                fo.Reset(VisualTreeHelper.GetParent(visual3D));
            else
                // The parent could be an application.
                fo.Reset(null);

        return fo;
    }

    // Style property
    internal Style Style
    {
        get
        {
            if (IsFE) return FE.Style;

            if (IsFCE) return FCE.Style;

            return null;
        }
        set
        {
            if (IsFE)
                FE.Style = value;
            else if (IsFCE) FCE.Style = value;
        }
    }

    // IsStyleSetFromGenerator property
    internal bool IsStyleSetFromGenerator
    {
        get
        {
            if (IsFE) return FE.IsStyleSetFromGenerator;

            if (IsFCE) return FCE.IsStyleSetFromGenerator;

            return false;
        }
        set
        {
            if (IsFE)
                FE.IsStyleSetFromGenerator = value;
            else if (IsFCE) FCE.IsStyleSetFromGenerator = value;
        }
    }


    // returns the effective parent, whether visual, logical,
    // inheritance context, etc.
    internal DependencyObject EffectiveParent
    {
        get
        {
            DependencyObject parent;

            if (IsFE)
            {
                parent = VisualTreeHelper.GetParent(FE);
            }
            else if (IsFCE)
            {
                parent = FCE.Parent;
            }
            else
            {
                if (DO is Visual visual)
                    parent = VisualTreeHelper.GetParent(visual);
                else if (DO is ContentElement ce)
                    parent = ContentOperations.GetParent(ce);
                else if (DO is Visual3D visual3D)
                    parent = VisualTreeHelper.GetParent(visual3D);
                else
                    parent = null;
            }

            if (parent == null && DO != null) parent = DO.InheritanceContext;

            return parent;
        }
    }

    internal FrameworkObject PreferVisualParent => GetPreferVisualParent(false);

    internal bool IsLoaded
    {
        get
        {
            if (IsFE) return FE.IsLoaded;

            if (IsFCE) return FCE.IsLoaded;

            return BroadcastEventHelper.IsParentLoaded(DO);
        }
    }

    internal bool IsInitialized
    {
        get
        {
            if (IsFE) return FE.IsInitialized;

            if (IsFCE) return FCE.IsInitialized;

            return true;
        }
    }

    internal bool ThisHasLoadedChangeEventHandler
    {
        get
        {
            if (IsFE) return FE.ThisHasLoadedChangeEventHandler;

            if (IsFCE) return FCE.ThisHasLoadedChangeEventHandler;

            return false;
        }
    }

    internal bool SubtreeHasLoadedChangeHandler
    {
        get
        {
            if (IsFE) return FE.SubtreeHasLoadedChangeHandler;

            if (IsFCE) return FCE.SubtreeHasLoadedChangeHandler;

            return false;
        }
        set
        {
            if (IsFE)
                FE.SubtreeHasLoadedChangeHandler = value;
            else if (IsFCE) FCE.SubtreeHasLoadedChangeHandler = value;
        }
    }

    internal InheritanceBehavior InheritanceBehavior
    {
        get
        {
            if (IsFE) return FE.InheritanceBehavior;

            if (IsFCE) return FCE.InheritanceBehavior;

            return InheritanceBehavior.Default;
        }
    }

    internal bool StoresParentTemplateValues
    {
        get
        {
            if (IsFE) return FE.StoresParentTemplateValues;

            if (IsFCE) return FCE.StoresParentTemplateValues;

            return false;
        }
        set
        {
            if (IsFE)
                FE.StoresParentTemplateValues = value;
            else if (IsFCE) FCE.StoresParentTemplateValues = value;
        }
    }


    internal bool HasResourceReference
    {
        /* not used (yet)
        get
        {
            if (IsFE)
            {
                return _fe.HasResourceReference;
            }
            else if (IsFCE)
            {
                return _fce.HasResourceReference;
            }
            else
            {
                return false;
            }
        }
        */
        set
        {
            if (IsFE)
                FE.HasResourceReference = value;
            else if (IsFCE) FCE.HasResourceReference = value;
        }
    }

    /* not used (yet)
    internal bool HasStyleChanged
    {
        get
        {
            if (IsFE)
            {
                return _fe.HasStyleChanged;
            }
            else if (IsFCE)
            {
                return _fce.HasStyleChanged;
            }
            else
            {
                return false;
            }
        }
        set
        {
            if (IsFE)
            {
                _fe.HasStyleChanged = value;
            }
            else if (IsFCE)
            {
                _fce.HasStyleChanged = value;
            }
        }
    }
    */

    internal bool HasTemplateChanged
    {
        /* not used (yet)
        get
        {
            if (IsFE)
            {
                return _fe.HasTemplateChanged;
            }
            else
            {
                return false;
            }
        }
        */
        set
        {
            if (IsFE) FE.HasTemplateChanged = value;
        }
    }

    // Says if there are any implicit styles in the ancestry
    internal bool ShouldLookupImplicitStyles
    {
        get
        {
            if (IsFE) return FE.ShouldLookupImplicitStyles;

            if (IsFCE) return FCE.ShouldLookupImplicitStyles;

            return false;
        }
        set
        {
            if (IsFE)
                FE.ShouldLookupImplicitStyles = value;
            else if (IsFCE) FCE.ShouldLookupImplicitStyles = value;
        }
    }


    internal static bool IsEffectiveAncestor(DependencyObject d1, DependencyObject d2
#if TRACE_INHERITANCE_CONTEXT
                            , DependencyProperty dp
#endif
    )
    {
#if TRACE_INHERITANCE_CONTEXT
        int depth = 0;
#endif
        for (FrameworkObject fo = new(d2);
             fo.DO != null;
             fo.Reset(fo.EffectiveParent))
        {
            if (fo.DO == d1)
            {
#if TRACE_INHERITANCE_CONTEXT
                Log("{0} creates cycle at depth {1}", LogIC(d2, dp, d1), depth);
#endif
                return true;
            }
#if TRACE_INHERITANCE_CONTEXT
            ++depth;
#endif
        }

        return false;
    }

#if TRACE_INHERITANCE_CONTEXT
    static StreamWriter logFile;
    internal static void Log(string format, params object[] args)
    {
        if (logFile == null)
        {
            logFile = File.AppendText("IClog.txt");
            logFile.WriteLine();
            logFile.WriteLine("Log for {0}", Environment.CommandLine);
        }

        logFile.WriteLine(format, args);
        logFile.Flush();
    }

    internal static string LogIC(DependencyObject d1, DependencyProperty dp, DependencyObject d2)
    {
        string name = (dp == null) ? "[null]" : dp.Name;
        return String.Format("{0}.{1} = {2}", d1.GetType().Name, name, d2.GetType().Name);
    }
#endif

    internal void ChangeLogicalParent(DependencyObject newParent)
    {
        if (IsFE)
            FE.ChangeLogicalParent(newParent);
        else if (IsFCE) FCE.ChangeLogicalParent(newParent);
    }

    internal void BeginInit()
    {
        if (IsFE)
            FE.BeginInit();
        else if (IsFCE)
            FCE.BeginInit();
        else
            UnexpectedCall();
    }

    internal void EndInit()
    {
        if (IsFE)
            FE.EndInit();
        else if (IsFCE)
            FCE.EndInit();
        else
            UnexpectedCall();
    }

    internal object FindName(string name, out DependencyObject scopeOwner)
    {
        if (IsFE) return FE.FindName(name, out scopeOwner);

        if (IsFCE) return FCE.FindName(name, out scopeOwner);

        scopeOwner = null;
        return null;
    }

    // returns the parent in the "prefer-visual" sense.
    // That is, this method
    //  1. prefers visual to logical parent (with InheritanceContext last)
    //  2. does not see parents whose InheritanceBehavior forbids it
    // Call with force=true to get the parent even if the current object doesn't
    // allow it via rule 2.
    internal FrameworkObject GetPreferVisualParent(bool force)
    {
        // If we're not allowed to move up from here, return null
        var inheritanceBehavior = force ? InheritanceBehavior.Default : InheritanceBehavior;
        if (inheritanceBehavior != InheritanceBehavior.Default) return new FrameworkObject(null);

        var parent = GetRawPreferVisualParent();

        // make sure the parent allows itself to be found
        switch (parent.InheritanceBehavior)
        {
            case InheritanceBehavior.SkipToAppNow:
            case InheritanceBehavior.SkipToThemeNow:
            case InheritanceBehavior.SkipAllNow:
                parent.Reset(null);
                break;
        }

        return parent;
    }

    // helper used by GetPreferVisualParent - doesn't check InheritanceBehavior
    private FrameworkObject GetRawPreferVisualParent()
    {
        // the null object has no parent
        if (DO == null) return new FrameworkObject(null);

        // get visual parent
        DependencyObject visualParent;
        if (IsFE)
            visualParent = VisualTreeHelper.GetParent(FE);
        else if (IsFCE)
            visualParent = null;
        else if (DO != null)
            visualParent = DO is Visual visual ? VisualTreeHelper.GetParent(visual) : null;
        else
            visualParent = null;

        if (visualParent != null) return new FrameworkObject(visualParent);

        // if no visual parent, get logical parent
        DependencyObject logicalParent;
        if (IsFE)
            logicalParent = FE.Parent;
        else if (IsFCE)
            logicalParent = FCE.Parent;
        else if (DO != null)
            logicalParent = DO is ContentElement ce ? ContentOperations.GetParent(ce) : null;
        else
            logicalParent = null;

        if (logicalParent != null) return new FrameworkObject(logicalParent);
        DependencyObject uiCoreParent;
        if (DO is UIElement uiElement)
            uiCoreParent = uiElement.GetUIParentCore();
        else if (DO is ContentElement contentElement)
            uiCoreParent = contentElement.GetUIParentCore();
        else
            uiCoreParent = null;

        if (uiCoreParent != null) return new FrameworkObject(uiCoreParent);

        // if all else fails, use InheritanceContext
        return new FrameworkObject(DO.InheritanceContext);
    }

    internal void RaiseEvent(RoutedEventArgs args)
    {
        if (IsFE)
            FE.RaiseEvent(args);
        else if (IsFCE) FCE.RaiseEvent(args);
    }

    internal void OnLoaded(RoutedEventArgs args)
    {
        if (IsFE)
            FE.OnLoaded(args);
        else if (IsFCE) FCE.OnLoaded(args);
    }

    internal void OnUnloaded(RoutedEventArgs args)
    {
        if (IsFE)
            FE.OnUnloaded(args);
        else if (IsFCE) FCE.OnUnloaded(args);
    }

    internal void ChangeSubtreeHasLoadedChangedHandler(DependencyObject mentor)
    {
        if (IsFE)
            FE.ChangeSubtreeHasLoadedChangedHandler(mentor);
        else if (IsFCE) FCE.ChangeSubtreeHasLoadedChangedHandler(mentor);
    }

    internal void OnInheritedPropertyChanged(ref InheritablePropertyChangeInfo info)
    {
        if (IsFE)
            FE.RaiseInheritedPropertyChangedEvent(ref info);
        else if (IsFCE) FCE.RaiseInheritedPropertyChangedEvent(ref info);
    }

    // Set the ShouldLookupImplicitStyles flag on the current
    // node if the parent has it set to true.
    internal void SetShouldLookupImplicitStyles()
    {
        if (!ShouldLookupImplicitStyles)
        {
            var parent = FrameworkParent;
            if (parent.IsValid && parent.ShouldLookupImplicitStyles) ShouldLookupImplicitStyles = true;
        }
    }


    internal event RoutedEventHandler Loaded
    {
        add
        {
            if (IsFE)
                FE.Loaded += value;
            else if (IsFCE)
                FCE.Loaded += value;
            else
                UnexpectedCall();
        }
        remove
        {
            if (IsFE)
                FE.Loaded -= value;
            else if (IsFCE)
                FCE.Loaded -= value;
            else
                UnexpectedCall();
        }
    }

    internal event RoutedEventHandler Unloaded
    {
        add
        {
            if (IsFE)
                FE.Unloaded += value;
            else if (IsFCE)
                FCE.Unloaded += value;
            else
                UnexpectedCall();
        }
        remove
        {
            if (IsFE)
                FE.Unloaded -= value;
            else if (IsFCE)
                FCE.Unloaded -= value;
            else
                UnexpectedCall();
        }
    }

    internal event InheritedPropertyChangedEventHandler InheritedPropertyChanged
    {
        add
        {
            if (IsFE)
                FE.InheritedPropertyChanged += value;
            else if (IsFCE)
                FCE.InheritedPropertyChanged += value;
            else
                UnexpectedCall();
        }
        remove
        {
            if (IsFE)
                FE.InheritedPropertyChanged -= value;
            else if (IsFCE)
                FCE.InheritedPropertyChanged -= value;
            else
                UnexpectedCall();
        }
    }

    internal event EventHandler ResourcesChanged
    {
        add
        {
            if (IsFE)
                FE.ResourcesChanged += value;
            else if (IsFCE)
                FCE.ResourcesChanged += value;
            else
                UnexpectedCall();
        }
        remove
        {
            if (IsFE)
                FE.ResourcesChanged -= value;
            else if (IsFCE)
                FCE.ResourcesChanged -= value;
            else
                UnexpectedCall();
        }
    }


    private void UnexpectedCall()
    {
        Invariant.Assert(false, "Call to FrameworkObject expects either FE or FCE");
    }

    public override string ToString()
    {
        if (IsFE) return FE.ToString();

        if (IsFCE) return FCE.ToString();

        return "Null";
    }
}