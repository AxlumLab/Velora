// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the UIElementCollection base class.
//

using System.Collections;
using System.Windows.Media;

namespace System.Windows.Controls;

public class UIElementCollection : IList
{
    private readonly VisualCollection _visualChildren;

    public UIElementCollection(UIElement visualParent, FrameworkElement logicalParent)
    {
        if (visualParent == null)
            throw new ArgumentNullException(SR.Format(SR.Panel_NoNullVisualParent, "visualParent", GetType()));

        _visualChildren = new VisualCollection(visualParent);
        VisualParent = visualParent;
        LogicalParent = logicalParent;
    }

    public virtual int Capacity
    {
        get => _visualChildren.Capacity;
        set
        {
            VerifyWriteAccess();

            _visualChildren.Capacity = value;
        }
    }

    public virtual UIElement this[int index]
    {
        get => _visualChildren[index] as UIElement;
        set
        {
            VerifyWriteAccess();
            ValidateElement(value);

            var vc = _visualChildren;

            //if setting new element into slot or assigning null, 
            //remove previously hooked element from the logical tree
            if (vc[index] != value)
            {
                if (vc[index] is UIElement e)
                    ClearLogicalParent(e);

                vc[index] = value;

                SetLogicalParent(value);

                VisualParent.InvalidateMeasure();
            }
        }
    }

    internal UIElement VisualParent { get; }

    internal FrameworkElement LogicalParent { get; }


    public virtual int Count => _visualChildren.Count;

    public virtual bool IsSynchronized => _visualChildren.IsSynchronized;


    public virtual object SyncRoot => _visualChildren.SyncRoot;

    public virtual void CopyTo(Array array, int index)
    {
        _visualChildren.CopyTo(array, index);
    }

    public virtual void Clear()
    {
        VerifyWriteAccess();

        ClearInternal();
    }

    public virtual void RemoveAt(int index)
    {
        VerifyWriteAccess();

        var vc = _visualChildren;

        //disconnect from logical tree

        vc.RemoveAt(index);

        if (vc[index] is UIElement e)
            ClearLogicalParent(e);

        VisualParent.InvalidateMeasure();
    }


    int IList.Add(object value)
    {
        return Add(Cast(value));
    }

    bool IList.Contains(object value)
    {
        return Contains(value as UIElement);
    }

    int IList.IndexOf(object value)
    {
        return IndexOf(value as UIElement);
    }

    void IList.Insert(int index, object value)
    {
        Insert(index, Cast(value));
    }

    bool IList.IsFixedSize => false;

    bool IList.IsReadOnly => false;

    void IList.Remove(object value)
    {
        Remove(value as UIElement);
    }

    object IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }


    public virtual IEnumerator GetEnumerator()
    {
        return _visualChildren.GetEnumerator();
    }

    public virtual void CopyTo(UIElement[] array, int index)
    {
        _visualChildren.CopyTo(array, index);
    }

    // Warning: this method is very dangerous because it does not prevent adding children 
    // into collection populated by generator. This may cause crashes if used incorrectly.
    // Don't call this unless you are deriving a panel that is populating the collection 
    // in cooperation with the generator
    internal void SetInternal(int index, UIElement item)
    {
        ValidateElement(item);

        var vc = _visualChildren;

        if (vc[index] != item)
        {
            vc[index] = null; // explicitly disconnect the existing visual;
            vc[index] = item;

            VisualParent.InvalidateMeasure();
        }
    }


    public virtual int Add(UIElement element)
    {
        VerifyWriteAccess();

        return AddInternal(element);
    }

    // Warning: this method is very dangerous because it does not prevent adding children 
    // into collection populated by generator. This may cause crashes if used incorrectly.
    // Don't call this unless you are deriving a panel that is populating the collection 
    // in cooperation with the generator
    internal int AddInternal(UIElement element)
    {
        ValidateElement(element);

        SetLogicalParent(element);
        var retVal = _visualChildren.Add(element);

        // invalidate measure on visual parent
        VisualParent.InvalidateMeasure();

        return retVal;
    }

    public virtual int IndexOf(UIElement element)
    {
        return _visualChildren.IndexOf(element);
    }

    public virtual void Remove(UIElement element)
    {
        VerifyWriteAccess();

        RemoveInternal(element);
    }

    internal void RemoveInternal(UIElement element)
    {
        _visualChildren.Remove(element);
        ClearLogicalParent(element);
        VisualParent.InvalidateMeasure();
    }

    internal virtual void RemoveNoVerify(UIElement element)
    {
        _visualChildren.Remove(element);
    }

    public virtual bool Contains(UIElement element)
    {
        return _visualChildren.Contains(element);
    }


    // Warning: this method is very dangerous because it does not prevent adding children 
    // into collection populated by generator. This may cause crashes if used incorrectly.
    // Don't call this unless you are deriving a panel that is populating the collection 
    // in cooperation with the generator
    internal void ClearInternal()
    {
        var vc = _visualChildren;
        var cnt = vc.Count;

        if (cnt > 0)
        {
            // copy children in VisualCollection so that we can clear the visual link first, 
            // followed by the logical link
            var visuals = new Visual[cnt];
            for (var i = 0; i < cnt; i++) visuals[i] = vc[i];

            vc.Clear();

            //disconnect from logical tree
            for (var i = 0; i < cnt; i++)
                if (visuals[i] is UIElement e)
                    ClearLogicalParent(e);

            VisualParent.InvalidateMeasure();
        }
    }

    public virtual void Insert(int index, UIElement element)
    {
        VerifyWriteAccess();

        InsertInternal(index, element);
    }

    // Warning: this method is very dangerous because it does not prevent adding children 
    // into collection populated by generator. This may cause crashes if used incorrectly.
    // Don't call this unless you are deriving a panel that is populating the collection 
    // in cooperation with the generator
    internal void InsertInternal(int index, UIElement element)
    {
        ValidateElement(element);

        SetLogicalParent(element);
        _visualChildren.Insert(index, element);
        VisualParent.InvalidateMeasure();
    }


    public virtual void RemoveRange(int index, int count)
    {
        VerifyWriteAccess();

        RemoveRangeInternal(index, count);
    }

    // Warning: this method is very dangerous because it does not prevent adding children 
    // into collection populated by generator. This may cause crashes if used incorrectly.
    // Don't call this unless you are deriving a panel that is populating the collection 
    // in cooperation with the generator
    internal void RemoveRangeInternal(int index, int count)
    {
        var vc = _visualChildren;
        var cnt = vc.Count;
        if (count > cnt - index) count = cnt - index;

        if (count > 0)
        {
            // copy children in VisualCollection so that we can clear the visual link first, 
            // followed by the logical link
            var visuals = new Visual[count];
            var i = index;
            for (var loop = 0; loop < count; i++, loop++) visuals[loop] = vc[i];

            vc.RemoveRange(index, count);

            //disconnect from logical tree
            for (i = 0; i < count; i++)
                if (visuals[i] is UIElement e)
                    ClearLogicalParent(e);

            VisualParent.InvalidateMeasure();
        }
    }


    internal void MoveVisualChild(Visual visual, Visual destination)
    {
        _visualChildren.Move(visual, destination);
    }

    private UIElement Cast(object value)
    {
        if (value == null)
            throw new ArgumentException(SR.Format(SR.Collection_NoNull, "UIElementCollection"));


        if (value is not UIElement element)
            throw new ArgumentException(SR.Format(SR.Collection_BadType, "UIElementCollection", value.GetType().Name,
                "UIElement"));

        return element;
    }

    protected void SetLogicalParent(UIElement element)
    {
        LogicalParent?.AddLogicalChild(element);
    }

    protected void ClearLogicalParent(UIElement element)
    {
        LogicalParent?.RemoveLogicalChild(element);
    }

    // Helper function to validate element; will throw exceptions if problems are detected.
    private void ValidateElement(UIElement element)
    {
        if (element == null) throw new ArgumentNullException(SR.Format(SR.Panel_NoNullChildren, GetType()));
    }

    private void VerifyWriteAccess()
    {
        if (VisualParent is Panel p && p.IsDataBound)
            throw new InvalidOperationException(SR.Panel_BoundPanel_NoChildren);
    }
}