// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: ObjectRef is a general way to name objects used in data binding
//
// See spec at Data Binding.mht
//

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;

namespace MS.Internal.Data;

// args to GetObject and GetDataObject
internal class ObjectRefArgs
{
    internal bool IsTracing { get; set; }
    internal bool ResolveNamesInTemplate { get; set; }
    internal bool NameResolvedInOuterScope { get; set; }
}

internal abstract class ObjectRef
{
    internal bool UsesMentor => ProtectedUsesMentor;

    protected virtual bool ProtectedUsesMentor => true;

    internal virtual object GetObject(DependencyObject d, ObjectRefArgs args)
    {
        return null;
    }

    internal virtual object GetDataObject(DependencyObject d, ObjectRefArgs args)
    {
        return GetObject(d, args);
    }

    internal bool TreeContextIsRequired(DependencyObject target)
    {
        return ProtectedTreeContextIsRequired(target);
    }

    protected virtual bool ProtectedTreeContextIsRequired(DependencyObject target)
    {
        return false;
    }

    internal abstract string Identify();
}

internal sealed class ElementObjectRef : ObjectRef
{
    private readonly string _name;

    internal ElementObjectRef(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        _name = name.Trim();
    }


    internal override object GetObject(DependencyObject d, ObjectRefArgs args)
    {
        ArgumentNullException.ThrowIfNull(d);

        object o = null;
        if (args.ResolveNamesInTemplate)
        {
            // look in container's template (if any) first
            if (d is FrameworkElement fe && fe.TemplateInternal != null)
            {
                o = Helper.FindNameInTemplate(_name, d);

                if (args.IsTracing)
                    TraceData.TraceAndNotify(TraceEventType.Warning,
                        TraceData.ElementNameQueryTemplate(
                            _name,
                            TraceData.Identify(d)));
            }

            if (o == null) args.NameResolvedInOuterScope = true;
        }

        FrameworkObject fo = new(d);
        while (o == null && fo.DO != null)
        {
            o = fo.FindName(_name, out var scopeOwner);

            // if the original element is a scope owner, supports IComponentConnector,
            // and has a parent, don't use the result of FindName.  The
            // element is probably an instance of a Xaml-subclassed control;
            // we want to resolve the name starting in the next outer scope.
            // (bug 1669408)
            // Also, if the element's NavigationService property is locally
            // set, the element is the root of a navigation and should use the
            // inner scope (bug 1765041)
            if (d == scopeOwner && d is IComponentConnector &&
                d.ReadLocalValue(NavigationService.NavigationServiceProperty) == DependencyProperty.UnsetValue)
            {
                var parent = LogicalTreeHelper.GetParent(d);
                parent ??= Helper.FindMentor(d.InheritanceContext);

                if (parent != null)
                {
                    o = null;
                    fo.Reset(parent);
                    continue;
                }
            }

            if (args.IsTracing)
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.ElementNameQuery(
                        _name,
                        TraceData.Identify(fo.DO)));

            if (o == null)
            {
                args.NameResolvedInOuterScope = true;

                // move to the next outer namescope.
                // First try TemplatedParent of the scope owner.
                FrameworkObject foScopeOwner = new(scopeOwner);
                var dd = foScopeOwner.TemplatedParent;

                // if that doesn't work, we could be at the top of
                // generated content for an ItemsControl.  If so, use
                // the (visual) parent - a panel.
                if (dd == null)
                    if (fo.FrameworkParent.DO is Panel panel && panel.IsItemsHost)
                        dd = panel;

                // if the logical parent is a ContentControl whose content
                // points right back, move to the ContentControl.   This is the
                // moral equivalent of having the ContentControl as the TemplatedParent.
                // (The InheritanceBehavior clause prevents this for cases where the
                // parent ContentControl imposes a barrier, e.g. Frame)
                if (dd == null && scopeOwner == null)
                    if (LogicalTreeHelper.GetParent(fo.DO) is ContentControl cc && cc.Content == fo.DO &&
                        cc.InheritanceBehavior == InheritanceBehavior.Default)
                        dd = cc;

                // next, see if we're in a logical tree attached directly
                // to a ContentPresenter.  This is the moral equivalent of
                // having the ContentPresenter as the TemplatedParent.
                if (dd == null && scopeOwner == null)
                {
                    // go to the top of the logical subtree
                    DependencyObject parent;
                    for (dd = fo.DO;;)
                    {
                        parent = LogicalTreeHelper.GetParent(dd);
                        parent ??= Helper.FindMentor(dd.InheritanceContext);

                        if (parent == null)
                            break;

                        dd = parent;
                    }

                    // if it's attached to a ContentPresenter, move to the CP
                    var cp = VisualTreeHelper.IsVisualType(dd)
                        ? VisualTreeHelper.GetParent(dd) as ContentPresenter
                        : null;
                    dd = cp != null && cp.TemplateInternal.CanBuildVisualTree ? cp : null;
                }

                fo.Reset(dd);
            }
        }

        if (o == null)
        {
            o = DependencyProperty.UnsetValue;
            args.NameResolvedInOuterScope = false;
        }

        return o;
    }

    public override string ToString()
    {
        return $"ElementName={_name}";
    }

    internal override string Identify()
    {
        return "ElementName";
    }
}

internal sealed class RelativeObjectRef : ObjectRef
{
    private readonly RelativeSource _relativeSource;

    internal RelativeObjectRef(RelativeSource relativeSource)
    {
        ArgumentNullException.ThrowIfNull(relativeSource);

        _relativeSource = relativeSource;
    }

    internal bool ReturnsDataContext => _relativeSource.Mode == RelativeSourceMode.PreviousData;

    protected override bool ProtectedUsesMentor
    {
        get
        {
            return _relativeSource.Mode switch
            {
                RelativeSourceMode.TemplatedParent or RelativeSourceMode.PreviousData => true,
                _ => false
            };
        }
    }


    public override string ToString()
    {
        var s = _relativeSource.Mode switch
        {
            RelativeSourceMode.FindAncestor => string.Create(CultureInfo.InvariantCulture,
                $"RelativeSource {_relativeSource.Mode}, AncestorType='{_relativeSource.AncestorType}', AncestorLevel='{_relativeSource.AncestorLevel}'"),
            _ => string.Create(CultureInfo.InvariantCulture, $"RelativeSource {_relativeSource.Mode}")
        };
        return s;
    }

    internal override object GetObject(DependencyObject d, ObjectRefArgs args)
    {
        return GetDataObjectImpl(d, args);
    }

    internal override object GetDataObject(DependencyObject d, ObjectRefArgs args)
    {
        var o = GetDataObjectImpl(d, args);

        if (o is DependencyObject el && ReturnsDataContext)
        {
            // for generated wrappers, use the ItemForContainer property instead
            // of DataContext, since it's always set by the generator
            o = el.GetValue(ItemContainerGenerator.ItemForItemContainerProperty);
            o ??= el.GetValue(FrameworkElement.DataContextProperty);
        }

        return o;
    }

    private object GetDataObjectImpl(DependencyObject d, ObjectRefArgs args)
    {
        if (d == null)
            return null;

        switch (_relativeSource.Mode)
        {
            case RelativeSourceMode.Self:
                break; // nothing to do

            case RelativeSourceMode.TemplatedParent:
                d = Helper.GetTemplatedParent(d);
                break;

            case RelativeSourceMode.PreviousData:
                return GetPreviousData(d);

            case RelativeSourceMode.FindAncestor:
                d = FindAncestorOfType(_relativeSource.AncestorType, _relativeSource.AncestorLevel, d, args.IsTracing);
                if (d == null) return DependencyProperty.UnsetValue; // we fell off the tree
                break;

            default:
                return null;
        }

        if (args.IsTracing)
            TraceData.TraceAndNotify(TraceEventType.Warning,
                TraceData.RelativeSource(
                    _relativeSource.Mode,
                    TraceData.Identify(d)));

        return d;
    }

    protected override bool ProtectedTreeContextIsRequired(DependencyObject target)
    {
        return _relativeSource.Mode is RelativeSourceMode.FindAncestor
            or RelativeSourceMode.PreviousData;
    }

    internal override string Identify()
    {
        return string.Create(TypeConverterHelper.InvariantEnglishUS,
            $"RelativeSource ({_relativeSource.Mode})");
    }


    private object GetPreviousData(DependencyObject d)
    {
        // move up to the next containing DataContext scope
        for (; d != null; d = FrameworkElement.GetFrameworkParent(d))
            if (BindingExpression.HasLocalDataContext(d))
            {
                // special case:  if the element is a ContentPresenter
                // whose templated parent is a ContentControl or
                // HeaderedItemsControl, and both have the same
                // DataContext, we'll use the parent instead of the
                // ContentPresenter.  In this case, the DataContext
                // of the CP is set by various forwarding rules, and
                // shouldn't count as a new scope.
                // Similarly, do the same for a FE whose parent
                // is a GridViewRowPresenter;  this enables Previous bindings
                // inside ListView.
                FrameworkElement parent, child;

                if (d is ContentPresenter cp)
                {
                    child = cp;
                    parent = cp.TemplatedParent as FrameworkElement;
                    if (parent is not (ContentControl or HeaderedItemsControl))
                        parent = cp.Parent as GridViewRowPresenterBase;
                }
                else
                {
                    child = d as FrameworkElement;
                    parent = child?.Parent as GridViewRowPresenterBase;
                }

                if (child != null && parent != null &&
                    ItemsControl.EqualsEx(child.DataContext, parent.DataContext))
                {
                    d = parent;
                    if (!BindingExpression.HasLocalDataContext(parent)) continue;
                }

                break;
            }

        if (d == null)
            return DependencyProperty.UnsetValue; // we fell off the tree

        // this only makes sense within generated content.  If this
        // is the case, then d is now the wrapper element, its visual
        // parent is the layout element, and the layout's ItemsOwner
        // is the govening ItemsControl.
        var v = d as Visual;
        var layout = v != null ? VisualTreeHelper.GetParent(v) : null;
        var ic = ItemsControl.GetItemsOwner(layout);
        if (ic == null)
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.RefPreviousNotInContext);
            return null;
        }

        // now look up the wrapper's previous sibling within the
        // layout's children collection
        var v2 = layout as Visual;
        var count = v2 != null ? v2.InternalVisualChildrenCount : 0;
        var j = -1;
        Visual prevChild = null; //child at j-1th index
        if (count != 0) j = IndexOf(v2, v, out prevChild);
        if (j > 0)
        {
            d = prevChild;
        }
        else
        {
            d = null;
            if (j < 0 && TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.RefNoWrapperInChildren);
        }

        return d;
    }

    private DependencyObject FindAncestorOfType(Type type, int level, DependencyObject d, bool isTracing)
    {
        if (type == null)
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.RefAncestorTypeNotSpecified);
            return null;
        }

        if (level < 1)
        {
            if (TraceData.IsEnabled)
                TraceData.TraceAndNotify(TraceEventType.Error, TraceData.RefAncestorLevelInvalid);
            return null;
        }

        // initialize search to start at the parent of the given DO
        FrameworkObject fo = new(d);
        fo.Reset(fo.GetPreferVisualParent(true).DO);

        while (fo.DO != null)
        {
            if (isTracing)
                TraceData.TraceAndNotify(TraceEventType.Warning,
                    TraceData.AncestorLookup(
                        type.Name,
                        TraceData.Identify(fo.DO)));

            if (type.IsInstanceOfType(fo.DO)) // found it!
                if (--level <= 0)
                    break;

            fo.Reset(fo.PreferVisualParent.DO);
        }

        return fo.DO;
    }

    private int IndexOf(Visual parent, Visual child, out Visual prevChild)
    {
        Visual temp;
        var foundIndex = false;
        prevChild = null;
        var count = parent.InternalVisualChildrenCount;
        int i;
        for (i = 0; i < count; i++)
        {
            temp = parent.InternalGetVisualChild(i);
            if (child == temp)
            {
                foundIndex = true;
                break;
            }

            prevChild = temp;
        }

        if (foundIndex) return i;
        return -1;
    }
}

internal sealed class ExplicitObjectRef : ObjectRef
{
    private readonly WeakReference _element; // to DependencyObject (bug 986435)


    private readonly object _object;

    internal ExplicitObjectRef(object o)
    {
        if (o is DependencyObject)
            _element = new WeakReference(o);
        else
            _object = o;
    }

    protected override bool ProtectedUsesMentor => false;


    internal override object GetObject(DependencyObject d, ObjectRefArgs args)
    {
        return _element != null ? _element.Target : _object;
    }

    internal override string Identify()
    {
        return "Source";
    }
}