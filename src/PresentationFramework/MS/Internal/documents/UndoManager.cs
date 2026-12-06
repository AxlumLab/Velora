// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//
//     See spec at Undo spec.htm
//

using System.Collections;
using System.Windows;

namespace MS.Internal.Documents;

internal enum UndoState
{
    Normal,

    Undo,

    Redo,

    Rollback
}

internal class UndoManager
{
    // Default value for UndoLimitProperty. This is the same as the default for Win32 edit controls.
    // See http://msdn.microsoft.com/en-us/library/ms652191.aspx
    private const int _undoLimitDefaultValue = 100;


    private static readonly DependencyProperty UndoManagerInstanceProperty = DependencyProperty.RegisterAttached( //
        "UndoManagerInstance", typeof(UndoManager), typeof(UndoManager), //
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    private int _bottomUndoIndex; // index of the bottommost unit in the undo stack
    private bool _imeSupportModeEnabled;
    private bool _isEnabled;


    private DependencyObject _scope; // an element to which this instance of scope is attached
    private int _topUndoIndex; // index of the topmost unit in the undo stack
    private int _undoLimit; // maximum size of undo stack, -1 means infinite.


    internal UndoManager()
    {
        _scope = null;
        State = UndoState.Normal;
        _isEnabled = false;
        UndoStack = new List<IUndoUnit>(4);
        RedoStack = new Stack(2);
        _topUndoIndex = -1;
        _bottomUndoIndex = 0;
        _undoLimit = _undoLimitDefaultValue;
    }


    internal bool IsImeSupportModeEnabled
    {
        get => _imeSupportModeEnabled;
        set
        {
            if (value != _imeSupportModeEnabled)
            {
                if (value)
                {
                    // While _imeSupportModeEnabled is in effect, the undo
                    // stack is not constrained.  If necessary, force it
                    // into the expected infinite stack configuration: growing from index 0.
                    if (_bottomUndoIndex != 0 && _topUndoIndex >= 0)
                    {
                        List<IUndoUnit> undoStack = new(UndoCount);
                        int i;

                        if (_bottomUndoIndex > _topUndoIndex)
                        {
                            for (i = _bottomUndoIndex; i < UndoLimit; i++) undoStack.Add(UndoStack[i]);
                            _bottomUndoIndex = 0;
                        }

                        for (i = _bottomUndoIndex; i <= _topUndoIndex; i++) undoStack.Add(UndoStack[i]);

                        UndoStack = undoStack;
                        _bottomUndoIndex = 0;
                        _topUndoIndex = undoStack.Count - 1;
                    }

                    _imeSupportModeEnabled = value;
                }
                else
                {
                    // Transitioning false.

                    _imeSupportModeEnabled = value;

                    if (!IsEnabled)
                    {
                        // If the stack was originally disabled, remove all content added.
                        DoClear();
                    }
                    else
                    {
                        // Free up units that exceed the original undo limit.
                        //
                        // NB: we are not clearing the undo stack here if UndoLimit changed
                        // while _imeSupportMode was true, which is at odds
                        // with behavior from the UndoLimit setter.  It always clears the
                        // stack when the UndoLimit changes.  We're skipping that step
                        // because supporting it would require adding an additional piece
                        // of state to this class (to delay the reset from happening
                        // until we get here).
                        //
                        // it would be more efficient to null out truncated values
                        // here rather than always reallocating the copying the entire
                        // stack.
                        if (UndoLimit >= 0 && _topUndoIndex >= UndoLimit)
                        {
                            List<IUndoUnit> undoStack = new(UndoLimit);

                            for (var i = _topUndoIndex + 1 - UndoLimit; i <= _topUndoIndex; i++)
                                undoStack.Add(UndoStack[i]);

                            UndoStack = undoStack;
                            _bottomUndoIndex = 0;
                            _topUndoIndex = UndoLimit - 1;
                        }
                    }
                }
            }
        }
    }

    internal int UndoLimit
    {
        get => _imeSupportModeEnabled ? -1 : _undoLimit;
        set
        {
            _undoLimit = value;

            // While _imeSupportModeEnabled == true, we must leave undo enabled and
            // the undo limit may not be cleared.
            if (!_imeSupportModeEnabled) DoClear();
        }
    }

    internal UndoState State { get; private set; }

    internal bool IsEnabled
    {
        get => _imeSupportModeEnabled || (_isEnabled && _undoLimit != 0);

        set => _isEnabled = value;
    }

    internal IParentUndoUnit OpenedUnit { get; private set; }

    internal IUndoUnit LastUnit { get; private set; }

    internal IParentUndoUnit LastReopenedUnit { get; private set; }

    internal int UndoCount
    {
        get
        {
            int count;
            if (UndoStack.Count == 0 || _topUndoIndex < 0)
                count = 0;
            else if (_topUndoIndex == _bottomUndoIndex - 1 && PeekUndoStack() == null)
                count = 0;
            else if (_topUndoIndex >= _bottomUndoIndex)
                count = _topUndoIndex - _bottomUndoIndex + 1;
            else
                count = _topUndoIndex + (UndoLimit - _bottomUndoIndex) + 1;
            return count;
        }
    }

    internal int RedoCount => RedoStack.Count;

    // Default value for UndoLimitProperty.
    internal static int UndoLimitDefaultValue => _undoLimitDefaultValue;

    internal int MinUndoStackCount { get; set; }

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


    protected List<IUndoUnit> UndoStack { get; private set; }

    protected Stack RedoStack { get; private set; }


    internal static void AttachUndoManager(DependencyObject scope, UndoManager undoManager)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(undoManager);

        if (undoManager is not null && undoManager._scope != null)
            throw new InvalidOperationException(SR.UndoManagerAlreadyAttached);

        // Detach existing instance of undo manager if any
        DetachUndoManager(scope);

        // Attach the service to the scope via private dependency property
        scope.SetValue(UndoManagerInstanceProperty, undoManager);
        if (undoManager is not null)
        {
            Debug.Assert(undoManager._scope == null);
            undoManager._scope = scope;
        }

        undoManager.IsEnabled = true;
    }

    internal static void DetachUndoManager(DependencyObject scope)
    {
        UndoManager undoManager;

        ArgumentNullException.ThrowIfNull(scope);

        // Detach existing undo service if any
        undoManager = scope.ReadLocalValue(UndoManagerInstanceProperty) as UndoManager;
        if (undoManager != null)
        {
            // Disable the service while in detached state
            undoManager.IsEnabled = false;

            // Remove the service from a tre
            scope.ClearValue(UndoManagerInstanceProperty);

            // Break the linkage to its scope
            if (undoManager is not null)
            {
                Debug.Assert(undoManager._scope == scope);
                undoManager._scope = null;
            }
        }
    }

    internal static UndoManager GetUndoManager(DependencyObject target)
    {
        if (target == null) return null;

        return target.GetValue(UndoManagerInstanceProperty) as UndoManager;
    }

    internal void Open(IParentUndoUnit unit)
    {
        IParentUndoUnit deepestOpen;

        if (!IsEnabled) throw new InvalidOperationException(SR.UndoServiceDisabled);

        ArgumentNullException.ThrowIfNull(unit);

        deepestOpen = DeepestOpenUnit;
        if (deepestOpen == unit) throw new InvalidOperationException(SR.UndoUnitCantBeOpenedTwice);

        if (deepestOpen == null)
        {
            if (unit != LastUnit)
            {
                // Don't want to add the unit again if we're just reopening it
                Add(unit);
                SetLastUnit(unit);
            }

            SetOpenedUnit(unit);
            unit.Container = this;
        }
        else
        {
            unit.Container = deepestOpen;
            deepestOpen.Open(unit);
        }
    }

    internal void Reopen(IParentUndoUnit unit)
    {
        if (!IsEnabled) throw new InvalidOperationException(SR.UndoServiceDisabled);

        ArgumentNullException.ThrowIfNull(unit);

        if (OpenedUnit != null) throw new InvalidOperationException(SR.UndoUnitAlreadyOpen);

        switch (State)
        {
            case UndoState.Normal:
            case UndoState.Redo:
            {
                if (UndoCount == 0 || PeekUndoStack() != unit)
                    throw new InvalidOperationException(SR.UndoUnitNotOnTopOfStack);

                break;
            }

            case UndoState.Undo:
            {
                if (RedoStack.Count == 0 || (IParentUndoUnit)RedoStack.Peek() != unit)
                    throw new InvalidOperationException(SR.UndoUnitNotOnTopOfStack);

                break;
            }

            case UndoState.Rollback:
            default:
                // should only happen if someone changes the UndoState enum or parameter validation
                Debug.Assert(false);
                break;
        }

        if (unit.Locked) throw new InvalidOperationException(SR.UndoUnitLocked);

        Open(unit);
        LastReopenedUnit = unit;
    }

    internal void Close(UndoCloseAction closeAction)
    {
        Close(OpenedUnit, closeAction);
    }

    internal void Close(IParentUndoUnit unit, UndoCloseAction closeAction)
    {
        if (!IsEnabled) throw new InvalidOperationException(SR.UndoServiceDisabled);

        ArgumentNullException.ThrowIfNull(unit);

        if (OpenedUnit == null) throw new InvalidOperationException(SR.UndoNoOpenUnit);

        // find the parent of the given unit
        if (OpenedUnit != unit)
        {
            IParentUndoUnit closeParent;

            closeParent = OpenedUnit;

            while (closeParent.OpenedUnit != null && closeParent.OpenedUnit != unit)
                closeParent = closeParent.OpenedUnit;

            if (closeParent.OpenedUnit == null) throw new ArgumentException(SR.UndoUnitNotFound, nameof(unit));

            closeParent.Close(closeAction);
            return;
        }

        //
        // Close our open unit
        //
        if (closeAction != UndoCloseAction.Commit)
        {
            // discard unit
            SetState(UndoState.Rollback);
            if (unit.OpenedUnit != null) unit.Close(closeAction);

            if (closeAction == UndoCloseAction.Rollback) unit.Do();

            PopUndoStack();

            SetOpenedUnit(null);
            OnNextDiscard();
            SetLastUnit(_topUndoIndex == -1 ? null : PeekUndoStack()); // can be null, which is fine
            SetState(UndoState.Normal);
        }
        else
        {
            // commit unit
            if (unit.OpenedUnit != null) unit.Close(UndoCloseAction.Commit);

            // flush redo stack
            if (State != UndoState.Redo && State != UndoState.Undo && RedoStack.Count > 0) RedoStack.Clear();

            SetOpenedUnit(null);
        }
    }

    internal void Add(IUndoUnit unit)
    {
        IParentUndoUnit parent;

        if (!IsEnabled) throw new InvalidOperationException(SR.UndoServiceDisabled);

        ArgumentNullException.ThrowIfNull(unit);

        parent = DeepestOpenUnit;
        if (parent != null)
        {
            parent.Add(unit);
        }
        else if (unit is IParentUndoUnit)
        {
            ((IParentUndoUnit)unit).Container = this;
            if (LastUnit is IParentUndoUnit) ((IParentUndoUnit)LastUnit).OnNextAdd();

            SetLastUnit(unit);
            if (State is UndoState.Normal or UndoState.Redo)
            {
                if (++_topUndoIndex == UndoLimit) _topUndoIndex = 0;
                if (!(_topUndoIndex < UndoStack.Count && PeekUndoStack() == null) // Non-null topmost stack item
                    && (UndoLimit == -1 || UndoStack.Count < UndoLimit))
                {
                    UndoStack.Add(unit);
                }
                else
                {
                    if (PeekUndoStack() != null)
                        if (++_bottomUndoIndex == UndoLimit)
                            _bottomUndoIndex = 0;

                    UndoStack[_topUndoIndex] = unit;
                }
            }
            else if (State == UndoState.Undo)
            {
                RedoStack.Push(unit);
            }
            else if (State == UndoState.Rollback)
            {
                // do nothing, throwing out the unit
            }
        }
        else
        {
            throw new InvalidOperationException(SR.UndoNoOpenParentUnit);
        }
    }

    internal void Clear()
    {
        if (!IsEnabled) throw new InvalidOperationException(SR.UndoServiceDisabled);

        // In practice, we only clear when the public IsUndoEnabled property is set false.
        // We'll check that property again when _imeSupportModeEnabled transitions to false.
        // While _imeSupportModeEnabled == true, we must leave undo enabled.
        if (!_imeSupportModeEnabled) DoClear();
    }

    internal void Undo(int count)
    {
        if (!IsEnabled) throw new InvalidOperationException(SR.UndoServiceDisabled);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, UndoCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        if (State != UndoState.Normal) throw new InvalidOperationException(SR.UndoNotInNormalState);

        if (OpenedUnit != null) throw new InvalidOperationException(SR.UndoUnitOpen);

        Invariant.Assert(UndoCount > MinUndoStackCount);

        SetState(UndoState.Undo);

        var exceptionThrown = true;

        try
        {
            while (count > 0)
            {
                IUndoUnit unit;

                unit = PopUndoStack();
                unit.Do();
                count--;
            }

            exceptionThrown = false;
        }
        finally
        {
            if (exceptionThrown) Clear();
        }

        SetState(UndoState.Normal);
    }


    internal void Redo(int count)
    {
        if (!IsEnabled) throw new InvalidOperationException(SR.UndoServiceDisabled);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, RedoStack.Count);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        if (State != UndoState.Normal) throw new InvalidOperationException(SR.UndoNotInNormalState);

        if (OpenedUnit != null) throw new InvalidOperationException(SR.UndoUnitOpen);

        SetState(UndoState.Redo);

        var exceptionThrown = true;

        try
        {
            while (count > 0)
            {
                IUndoUnit unit;

                unit = (IUndoUnit)RedoStack.Pop();
                unit.Do();
                count--;
            }

            exceptionThrown = false;
        }
        finally
        {
            if (exceptionThrown) Clear();
        }

        SetState(UndoState.Normal);
    }

    internal virtual void OnNextDiscard()
    {
        if (UndoCount > 0)
        {
            var lastParent = (IParentUndoUnit)PeekUndoStack();

            lastParent.OnNextDiscard();
        }
    }

    // Peek the unit of UndoStack and the return the top unit of UndoStack.
    internal IUndoUnit PeekUndoStack()
    {
        if (_topUndoIndex < 0 || _topUndoIndex == UndoStack.Count) return null;

        return UndoStack[_topUndoIndex];
    }

    internal Stack SetRedoStack(Stack value)
    {
        var previousValue = RedoStack;

        value ??= new Stack(2);

        RedoStack = value;

        return previousValue;
    }

    internal IUndoUnit GetUndoUnit(int index)
    {
        Invariant.Assert(index < UndoCount);
        Invariant.Assert(index >= 0);
        Invariant.Assert(_bottomUndoIndex == 0);
        Invariant.Assert(_imeSupportModeEnabled);

        return UndoStack[index];
    }

    internal void RemoveUndoRange(int index, int count)
    {
        Invariant.Assert(index >= 0);
        Invariant.Assert(count >= 0);
        Invariant.Assert(count + index <= UndoCount);
        Invariant.Assert(_bottomUndoIndex == 0);
        Invariant.Assert(_imeSupportModeEnabled);

        int i;

        // Slide following units backward to fill the gap.
        for (i = index + count; i <= _topUndoIndex; i++) UndoStack[i - count] = UndoStack[i];

        // null out old references.
        for (i = _topUndoIndex - (count - 1); i <= _topUndoIndex; i++) UndoStack[i] = null;

        // Decrement the top index.
        _topUndoIndex -= count;
    }


    protected void SetState(UndoState value)
    {
        State = value;
    }

    protected void SetOpenedUnit(IParentUndoUnit value)
    {
        OpenedUnit = value;
    }

    protected void SetLastUnit(IUndoUnit value)
    {
        LastUnit = value;
    }


    private void DoClear()
    {
        Invariant.Assert(!_imeSupportModeEnabled); // We can't clear the undo stack while ime code depends on it.

        if (UndoStack.Count > 0)
        {
            UndoStack.Clear();
            UndoStack.TrimExcess();
        }

        if (RedoStack.Count > 0) RedoStack.Clear();

        SetLastUnit(null);
        SetOpenedUnit(null);
        _topUndoIndex = -1;
        _bottomUndoIndex = 0;
    }

    private IUndoUnit PopUndoStack()
    {
        var undoCount = UndoCount - 1;
        var unit = UndoStack[_topUndoIndex];
        UndoStack[_topUndoIndex--] = null;
        if (_topUndoIndex < 0 && undoCount > 0)
        {
            Invariant.Assert(UndoLimit > 0);
            _topUndoIndex = UndoLimit - 1; // This should never be possible with an unlimited stack
        }

        return unit;
    }
}