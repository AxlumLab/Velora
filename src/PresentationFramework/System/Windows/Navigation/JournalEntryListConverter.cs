// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implements the Converter to limit journal views to 9 items.
//
//
//

using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Navigation;

public sealed class JournalEntryListConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value != null ? ((JournalEntryStack)value).GetLimitedJournalEntryStackEnumerable() : null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}

public enum JournalEntryPosition
{
    Back,

    Current,

    Forward
}

public sealed class JournalEntryUnifiedViewConverter : IMultiValueConverter
{
    public static readonly DependencyProperty JournalEntryPositionProperty =
        DependencyProperty.RegisterAttached(
            "JournalEntryPosition",
            typeof(JournalEntryPosition),
            typeof(JournalEntryUnifiedViewConverter),
            new PropertyMetadata(JournalEntryPosition.Current));


    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values != null && values.Length == 2)
            if (values[0] is JournalEntryStack backStack && values[1] is JournalEntryStack forwardStack)
            {
                var limitedBackStack =
                    (LimitedJournalEntryStackEnumerable)backStack.GetLimitedJournalEntryStackEnumerable();
                var limitedForwardStack =
                    (LimitedJournalEntryStackEnumerable)forwardStack.GetLimitedJournalEntryStackEnumerable();

                return new UnifiedJournalEntryStackEnumerable(limitedBackStack, limitedForwardStack);
            }

        return null;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        return [Binding.DoNothing];
    }

    public static JournalEntryPosition GetJournalEntryPosition(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (JournalEntryPosition)element.GetValue(JournalEntryPositionProperty);
    }

    public static void SetJournalEntryPosition(DependencyObject element, JournalEntryPosition position)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(JournalEntryPositionProperty, position);
    }
}

// Merges LimitedBack and Forward Stack into one list and 
internal class UnifiedJournalEntryStackEnumerable : IEnumerable, INotifyCollectionChanged
{
    private readonly LimitedJournalEntryStackEnumerable _backStack;
    private readonly LimitedJournalEntryStackEnumerable _forwardStack;
    private ArrayList _items;

    internal UnifiedJournalEntryStackEnumerable(LimitedJournalEntryStackEnumerable backStack,
        LimitedJournalEntryStackEnumerable forwardStack)
    {
        _backStack = backStack;
        _backStack.CollectionChanged += StacksChanged;

        _forwardStack = forwardStack;
        _forwardStack.CollectionChanged += StacksChanged;
    }

    public IEnumerator GetEnumerator()
    {
        if (_items == null)
        {
            // Reserve space so this will not have to reallocate. The most it will ever be is
            // 9 for the forward stack, 9 for the back stack, 1 for the title bar
            _items = new ArrayList(19);

            // Add ForwardStack in reverse order
            foreach (JournalEntry o in _forwardStack)
            {
                _items.Insert(0, o);
                JournalEntryUnifiedViewConverter.SetJournalEntryPosition(o, JournalEntryPosition.Forward);
            }

            DependencyObject current = new();
            current.SetValue(JournalEntry.NameProperty, SR.NavWindowMenuCurrentPage);

            // "Current Page"
            _items.Add(current);

            foreach (JournalEntry o in _backStack)
            {
                _items.Add(o);
                JournalEntryUnifiedViewConverter.SetJournalEntryPosition(o, JournalEntryPosition.Back);
            }
        }

        return _items.GetEnumerator();
    }

    public event NotifyCollectionChangedEventHandler CollectionChanged;

    internal void StacksChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        _items = null;
        if (CollectionChanged != null)
            CollectionChanged(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}