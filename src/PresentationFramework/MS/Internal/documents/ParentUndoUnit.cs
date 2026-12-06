// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//
//      See spec at Undo spec.htm 
//

using System.Collections;
using System;
using SR = System.Windows.SR;

namespace MS.Internal.Documents;

internal class ParentUndoUnit : IParentUndoUnit
{
    private object _container;


    private string _description;
    private bool _locked;


    public ParentUndoUnit(string description)
    {
        Init(description);
    }


    protected IParentUndoUnit DeepestOpenUnit
    {
        get
        {
            IParentUndoUnit openedUnit;

            openedUnit = OpenedUnit;
            if (openedUnit != null)
                while (openedUnit.OpenedUnit != null)
                    openedUnit = openedUnit.OpenedUnit;

            return openedUnit;
        }
    }

    protected object TopContainer
    {
        get
        {
            object container;

            container = this;
            while (container is IParentUndoUnit && ((IParentUndoUnit)container).Container != null)
                container = ((IParentUndoUnit)container).Container;
            return container;
        }
    }

    protected Stack Units { get; private set; }


    public virtual void Open(IParentUndoUnit newUnit)
    {
        IParentUndoUnit deepestOpen;

        ArgumentNullException.ThrowIfNull(newUnit);

        deepestOpen = DeepestOpenUnit;
        if (deepestOpen == null)
        {
            if (IsInParentUnitChain(newUnit)) throw new InvalidOperationException(SR.UndoUnitCantBeOpenedTwice);

            OpenedUnit = newUnit;
            newUnit?.Container = this;
        }
        else
        {
            newUnit?.Container = deepestOpen;

            deepestOpen.Open(newUnit);
        }
    }

    public virtual void Close(UndoCloseAction closeAction)
    {
        Close(OpenedUnit, closeAction);
    }


    public virtual void Close(IParentUndoUnit unit, UndoCloseAction closeAction)
    {
        UndoManager undoManager;

        ArgumentNullException.ThrowIfNull(unit);

        if (OpenedUnit == null) throw new InvalidOperationException(SR.UndoNoOpenUnit);

        // find the parent of the given unit
        if (OpenedUnit != unit)
        {
            IParentUndoUnit closeParent;

            closeParent = this;
            while (closeParent.OpenedUnit != null && closeParent.OpenedUnit != unit)
                closeParent = closeParent.OpenedUnit;

            if (closeParent.OpenedUnit == null) throw new ArgumentException(SR.UndoUnitNotFound, nameof(unit));

            if (closeParent != this)
            {
                closeParent.Close(closeAction);
                return;
            }
        }

        //
        // Close our open unit
        //

        // Get the undo manager
        undoManager = TopContainer as UndoManager;

        if (closeAction != UndoCloseAction.Commit)
        {
            // discard unit
            undoManager?.IsEnabled = false;

            if (OpenedUnit.OpenedUnit != null) OpenedUnit.Close(closeAction);

            if (closeAction == UndoCloseAction.Rollback) OpenedUnit.Do();

            OpenedUnit = null;

            // unlock previous unit(s)
            if (TopContainer is UndoManager)
                ((UndoManager)TopContainer).OnNextDiscard();
            else
                ((IParentUndoUnit)TopContainer).OnNextDiscard();

            undoManager?.IsEnabled = true;
        }
        else
        {
            // commit unit
            if (OpenedUnit.OpenedUnit != null) OpenedUnit.Close(UndoCloseAction.Commit);

            var openedUnit = OpenedUnit;
            OpenedUnit = null;
            Add(openedUnit);
            SetLastUnit(openedUnit);
        }
    }

    public virtual void Add(IUndoUnit unit)
    {
        IParentUndoUnit parentUndoUnit;

        ArgumentNullException.ThrowIfNull(unit);

        parentUndoUnit = DeepestOpenUnit;

        // If we have an open unit, call Add on it
        if (parentUndoUnit != null)
        {
            parentUndoUnit.Add(unit);
            return;
        }

        if (IsInParentUnitChain(unit)) throw new InvalidOperationException(SR.UndoUnitCantBeAddedTwice);

        if (Locked) throw new InvalidOperationException(SR.UndoUnitLocked);

        if (!Merge(unit))
        {
            Units.Push(unit);
            if (LastUnit is IParentUndoUnit) ((IParentUndoUnit)LastUnit).OnNextAdd();

            SetLastUnit(unit);
        }
    }

    public virtual void Clear()
    {
        if (Locked) throw new InvalidOperationException(SR.UndoUnitLocked);

        Units.Clear();
        SetOpenedUnit(null);
        SetLastUnit(null);
    }

    public virtual void OnNextAdd()
    {
        _locked = true;
        foreach (IUndoUnit unit in Units)
            if (unit is IParentUndoUnit)
                ((IParentUndoUnit)unit).OnNextAdd();
    }

    public virtual void OnNextDiscard()
    {
        _locked = false;
        IParentUndoUnit lastParent = this;
        foreach (IUndoUnit unit in Units)
            if (unit is IParentUndoUnit)
                lastParent = unit as IParentUndoUnit;

        if (lastParent != this) lastParent.OnNextDiscard();
    }

    public virtual void Do()
    {
        IParentUndoUnit redo;
        UndoManager topContainer;

        // Create the parent redo unit
        redo = CreateParentUndoUnitForSelf();
        topContainer = TopContainer as UndoManager;

        if (topContainer != null)
            if (topContainer.IsEnabled)
                topContainer.Open(redo);

        while (Units.Count > 0)
        {
            IUndoUnit unit;

            unit = Units.Pop() as IUndoUnit;
            unit.Do();
        }

        if (topContainer != null)
            if (topContainer.IsEnabled)
                topContainer.Close(redo, UndoCloseAction.Commit);
    }

    public virtual bool Merge(IUndoUnit unit)
    {
        Invariant.Assert(unit != null);
        return false;
    }


    public string Description
    {
        get => _description;
        set
        {
            value ??= string.Empty;

            _description = value;
        }
    }

    public IParentUndoUnit OpenedUnit { get; private set; }

    public IUndoUnit LastUnit { get; private set; }

    public virtual bool Locked
    {
        get => _locked;

        protected set => _locked = value;
    }

    public object Container
    {
        get => _container;
        set
        {
            if (value is not (IParentUndoUnit or UndoManager)) throw new Exception(SR.UndoContainerTypeMismatch);
            _container = value;
        }
    }


    protected void Init(string description)
    {
        description ??= string.Empty;

        _description = description;
        _locked = false;
        OpenedUnit = null;
        Units = new Stack(2);
        _container = null;
    }

    protected void SetOpenedUnit(IParentUndoUnit value)
    {
        OpenedUnit = value;
    }

    protected void SetLastUnit(IUndoUnit value)
    {
        LastUnit = value;
    }

    protected virtual IParentUndoUnit CreateParentUndoUnitForSelf()
    {
        return new ParentUndoUnit(Description);
    }


    private bool IsInParentUnitChain(IUndoUnit unit)
    {
        if (unit is IParentUndoUnit)
        {
            IParentUndoUnit parent;

            parent = this;
            do
            {
                if (parent == unit) return true;

                parent = parent.Container as IParentUndoUnit;
            } while (parent != null);
        }

        return false;
    }
}