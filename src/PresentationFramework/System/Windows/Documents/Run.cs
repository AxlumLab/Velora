// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Run class - Text node in Flow content (text run)
//

using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Markup;
using MS.Internal;
// Invariant.Assert
// ContentProperty

namespace System.Windows.Documents;

[ContentProperty("Text")]
public class Run : Inline
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register("Text", typeof(string),
        typeof(Run),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnTextPropertyChanged, CoerceText));


    // Number of nested TextContainer change notifications.
    private int _changeEventNestingCount;

    // If we are inside a property set caused by a backing store change.
    private bool _isInsideDeferredSet;


    public Run()
    {
    }

    public Run(string text) : this(text, null)
    {
    }

    public Run(string text, TextPointer insertionPosition)
    {
        insertionPosition?.TextContainer.BeginChange();
        try
        {
            // This will throw InvalidOperationException if schema validity is violated.
            insertionPosition?.InsertInline(this);

            if (text != null)
                // No need to duplicate the string data in TextProperty here. TextContainer will
                // set the property to a deferred reference.
                ContentStart.InsertTextInRun(text);
        }
        finally
        {
            insertionPosition?.TextContainer.EndChange();
        }
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 13;


    internal override void OnTextUpdated()
    {
        // If the value of Run.Text comes from a local value without a binding expression, we purposely allow the
        // redundant roundtrip property set here. (SetValue on Run.TextProperty causes a TextContainer change,
        // which causes this notification, and we set the property again.) We want to avoid keeping duplicate string
        // data (both in the property system and in the backing store) when Run.Text is set, so we replace the
        // original string property value with a deferred reference. This causes an extra property changed
        // notification, but this is better than duplicating the data.

        var textPropertySource = DependencyPropertyHelper.GetValueSource(this, TextProperty);
        if (!_isInsideDeferredSet && (_changeEventNestingCount == 0 ||
                                      (textPropertySource.BaseValueSource == BaseValueSource.Local
                                       && !textPropertySource.IsExpression)))
        {
            _changeEventNestingCount++;
            _isInsideDeferredSet = true;
            try
            {
                // Use a deferred reference as a performance optimization. Most of the time, no
                // one will even be watching this property.
                SetCurrentDeferredValue(TextProperty, new DeferredRunTextReference(this));
            }
            finally
            {
                _isInsideDeferredSet = false;
                _changeEventNestingCount--;
            }
        }
    }

    internal override void BeforeLogicalTreeChange()
    {
        _changeEventNestingCount++;
    }

    internal override void AfterLogicalTreeChange()
    {
        _changeEventNestingCount--;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeText(XamlDesignerSerializationManager manager)
    {
        return manager != null && manager.XmlWriter == null;
    }


    private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var run = (Run)d;

        // Return if this update was caused by a TextContainer change or a reentrant change. 
        if (run._changeEventNestingCount > 0) return;

        Invariant.Assert(!e.NewEntry.IsDeferredReference);

        // CoerceText will have already converted null -> String.Empty, but our default 
        // CoerceValueCallback could be overridden by a derived class.  So check again here.
        var newText = (string)e.NewValue;
        newText ??= string.Empty;

        // Run.TextProperty has changed. Update the backing store.
        run._changeEventNestingCount++;
        try
        {
            var textContainer = run.TextContainer;
            textContainer.BeginChange();

            try
            {
                var contentStart = run.ContentStart;
                if (!run.IsEmpty) textContainer.DeleteContentInternal(contentStart, run.ContentEnd);
                contentStart.InsertTextInRun(newText);
            }
            finally
            {
                textContainer.EndChange();
            }
        }
        finally
        {
            run._changeEventNestingCount--;
        }

        // We need to clear undo stack if we are in a RichTextBox and the value comes from
        // data binding or some other expression.
        if (run.TextContainer.Parent is FlowDocument document)
            if (document.Parent is RichTextBox rtb &&
                run.HasExpression(run.LookupEntry(TextProperty.GlobalIndex), TextProperty))
            {
                var undoManager = rtb.TextEditor._GetUndoManager();
                if (undoManager != null && undoManager.IsEnabled) undoManager.Clear();
            }
    }

    private static object CoerceText(DependencyObject d, object baseValue)
    {
        baseValue ??= string.Empty;

        return baseValue;
    }
}