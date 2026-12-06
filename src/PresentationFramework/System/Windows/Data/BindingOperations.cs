// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Helper operations for data bindings.
//
// See spec at Data Binding.mht
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Threading;
using MS.Internal.Data;

namespace System.Windows.Data;

public static class BindingOperations
{
    public static object DisconnectedSource => BindingExpressionBase.DisconnectedItem;


    public static BindingExpressionBase SetBinding(DependencyObject target, DependencyProperty dp, BindingBase binding)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        ArgumentNullException.ThrowIfNull(binding);
        //            target.VerifyAccess();

        var bindExpr = binding.CreateBindingExpression(target, dp);

        // BUG: should prevent transfers and updates until BindingExpression is ready
        //BindingExpression.SetFlag(BindingFlags.iInTransfer | BindingFlags.iInUpdate);
        target.SetValue(dp, bindExpr);

        return bindExpr;
    }


    public static BindingBase GetBindingBase(DependencyObject target, DependencyProperty dp)
    {
        var b = GetBindingExpressionBase(target, dp);
        return b?.ParentBindingBase;
    }

    public static Binding GetBinding(DependencyObject target, DependencyProperty dp)
    {
        return GetBindingBase(target, dp) as Binding;
    }

    public static PriorityBinding GetPriorityBinding(DependencyObject target, DependencyProperty dp)
    {
        return GetBindingBase(target, dp) as PriorityBinding;
    }

    public static MultiBinding GetMultiBinding(DependencyObject target, DependencyProperty dp)
    {
        return GetBindingBase(target, dp) as MultiBinding;
    }

    public static BindingExpressionBase GetBindingExpressionBase(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        //            target.VerifyAccess();

        var expr = StyleHelper.GetExpression(target, dp);
        return expr as BindingExpressionBase;
    }

    public static BindingExpression GetBindingExpression(DependencyObject target, DependencyProperty dp)
    {
        var expr = GetBindingExpressionBase(target, dp);

        if (expr is PriorityBindingExpression pb)
            expr = pb.ActiveBindingExpression;

        return expr as BindingExpression;
    }

    public static MultiBindingExpression GetMultiBindingExpression(DependencyObject target, DependencyProperty dp)
    {
        return GetBindingExpressionBase(target, dp) as MultiBindingExpression;
    }

    public static PriorityBindingExpression GetPriorityBindingExpression(DependencyObject target, DependencyProperty dp)
    {
        return GetBindingExpressionBase(target, dp) as PriorityBindingExpression;
    }

    public static void ClearBinding(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        //            target.VerifyAccess();

        if (IsDataBound(target, dp))
            target.ClearValue(dp);
    }

    public static void ClearAllBindings(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        //            target.VerifyAccess();

        var lve = target.GetLocalValueEnumerator();

        // Batch properties that have BindingExpressions since clearing
        // during a local value enumeration is illegal
        ArrayList batch = new(8);

        while (lve.MoveNext())
        {
            var entry = lve.Current;
            if (IsDataBound(target, entry.Property)) batch.Add(entry.Property);
        }

        // Clear all properties that are storing BindingExpressions
        for (var i = 0; i < batch.Count; i++) target.ClearValue((DependencyProperty)batch[i]);
    }

    public static bool IsDataBound(DependencyObject target, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(dp);
        //            target.VerifyAccess();

        object o = StyleHelper.GetExpression(target, dp);
        return o is BindingExpressionBase;
    }

    public static void EnableCollectionSynchronization(
        IEnumerable collection,
        object context,
        CollectionSynchronizationCallback synchronizationCallback)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(synchronizationCallback);

        ViewManager.Current.RegisterCollectionSynchronizationCallback(
            collection, context, synchronizationCallback);
    }

    public static void EnableCollectionSynchronization(
        IEnumerable collection,
        object lockObject)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(lockObject);

        ViewManager.Current.RegisterCollectionSynchronizationCallback(
            collection, lockObject, null);
    }

    public static void DisableCollectionSynchronization(
        IEnumerable collection)
    {
        ArgumentNullException.ThrowIfNull(collection);

        ViewManager.Current.RegisterCollectionSynchronizationCallback(
            collection, null, null);
    }

    public static void AccessCollection(
        IEnumerable collection,
        Action accessMethod,
        bool writeAccess)
    {
        var vm = ViewManager.Current;
        if (vm == null)
            throw new InvalidOperationException(SR.Format(SR.AccessCollectionAfterShutDown, collection));

        vm.AccessCollection(collection, accessMethod, writeAccess);
    }

    public static ReadOnlyCollection<BindingExpressionBase> GetSourceUpdatingBindings(DependencyObject root)
    {
        var list = DataBindEngine.CurrentDataBindEngine.CommitManager.GetBindingsInScope(root);
        return new ReadOnlyCollection<BindingExpressionBase>(list);
    }

    public static ReadOnlyCollection<BindingGroup> GetSourceUpdatingBindingGroups(DependencyObject root)
    {
        var list = DataBindEngine.CurrentDataBindEngine.CommitManager.GetBindingGroupsInScope(root);
        return new ReadOnlyCollection<BindingGroup>(list);
    }


    public static event EventHandler<CollectionRegisteringEventArgs> CollectionRegistering;

    public static event EventHandler<CollectionViewRegisteringEventArgs> CollectionViewRegistering;


    // return false if this is an invalid value for UpdateSourceTrigger
    internal static bool IsValidUpdateSourceTrigger(UpdateSourceTrigger value)
    {
        return value switch
        {
            UpdateSourceTrigger.Default or UpdateSourceTrigger.PropertyChanged or UpdateSourceTrigger.LostFocus
                or UpdateSourceTrigger.Explicit => true,
            _ => false
        };
    }

    // The following properties and methods have no internal callers.  They
    // can be called by suitably privileged external callers via reflection.
    // They are intended to be used by test programs and the DRT.

    // Enable or disable the cleanup pass.  For use by tests that measure
    // perf, to avoid noise from the cleanup pass.
    internal static bool IsCleanupEnabled
    {
        get => DataBindEngine.CurrentDataBindEngine.CleanupEnabled;
        set => DataBindEngine.CurrentDataBindEngine.CleanupEnabled = value;
    }

    // Force a cleanup pass (even if IsCleanupEnabled is true).  For use
    // by leak-detection tests, to avoid false leak reports about objects
    // held by the DataBindEngine that can be cleaned up.  Returns true
    // if something was actually cleaned up.
    internal static bool Cleanup()
    {
        return DataBindEngine.CurrentDataBindEngine.Cleanup();
    }

    // Print various interesting statistics
    [Conditional("DEBUG")]
    internal static void PrintStats()
    {
        DataBindEngine.CurrentDataBindEngine.AccessorTable.PrintStats();
    }

    // Trace the size of the accessor table after each generation
    internal static bool TraceAccessorTableSize
    {
        get => DataBindEngine.CurrentDataBindEngine.AccessorTable.TraceSize;
        set => DataBindEngine.CurrentDataBindEngine.AccessorTable.TraceSize = value;
    }

    // Raise the CollectionRegistering event
    internal static void OnCollectionRegistering(IEnumerable collection, object parent)
    {
        if (CollectionRegistering != null)
            CollectionRegistering(null, new CollectionRegisteringEventArgs(collection, parent));
    }

    // Raise the CollectionViewRegistering event
    internal static void OnCollectionViewRegistering(CollectionView view)
    {
        if (CollectionViewRegistering != null)
            CollectionViewRegistering(null, new CollectionViewRegisteringEventArgs(view));
    }

#if LiveShapingInstrumentation
    public static void SetNodeSize(int nodeSize)
    {
        LiveShapingBlock.SetNodeSize(nodeSize);
    }

    public static void SetQuickSortThreshold(int threshold)
    {
        LiveShapingTree.SetQuickSortThreshold(threshold);
    }

    public static void SetBinarySearchThreshold(int threshold)
    {
        LiveShapingTree.SetBinarySearchThreshold(threshold);
    }

    public static void ResetComparisons(ListCollectionView lcv)
    {
        lcv.ResetComparisons();
    }

    public static void ResetCopies(ListCollectionView lcv)
    {
        lcv.ResetCopies();
    }

    public static void ResetAverageCopy(ListCollectionView lcv)
    {
        lcv.ResetAverageCopy();
    }

    public static int GetComparisons(ListCollectionView lcv)
    {
        return lcv.GetComparisons();
    }

    public static int GetCopies(ListCollectionView lcv)
    {
        return lcv.GetCopies();
    }

    public static double GetAverageCopy(ListCollectionView lcv)
    {
        return lcv.GetAverageCopy();
    }

#endif // LiveShapingInstrumentation

    // For use when testing whether an exception is thrown, even though the
    // exception is caught.  The catch-block logs the exception, and the
    // test code can examine the log.

    // Enable exception-logging.
    // Test code uses the following pattern (suitably translated to reflection-based calls):
    //      using (ExceptionLogger logger = BindingOperations.EnableExceptionLogging())
    //      {
    //          DoSomethingThatMightThrowACaughtException();
    //          if (logger.Log.Count > 0)
    //          {
    //              // an exception was thrown - react appropriately
    //          }
    //      }
    internal static IDisposable EnableExceptionLogging()
    {
        ExceptionLogger newLogger = new();
        Interlocked.CompareExchange(ref _exceptionLogger, newLogger, null);
        return _exceptionLogger;
    }

    // Log an exception, if logging is active (called from framework catch-blocks that opt-in)
    internal static void LogException(Exception ex)
    {
        var logger = _exceptionLogger;
        logger?.LogException(ex);
    }

    private static ExceptionLogger _exceptionLogger;

    internal class ExceptionLogger : IDisposable
    {
        internal List<Exception> Log { get; } = new();

        // when the active logger is disposed, turn off logging
        void IDisposable.Dispose()
        {
            Interlocked.CompareExchange(ref _exceptionLogger, null, this);
        }

        // Log an exception
        internal void LogException(Exception ex)
        {
            Log.Add(ex);
        }
    }
}