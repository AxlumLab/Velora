// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Threading;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using MS.Internal;

//
// Description: Speller properties for TextBoxBase.
//

namespace System.Windows.Controls;

public sealed class SpellCheck
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(SpellCheck),
            new FrameworkPropertyMetadata(OnIsEnabledChanged));

    public static readonly DependencyProperty SpellingReformProperty =
        DependencyProperty.RegisterAttached(
            "SpellingReform",
            typeof(SpellingReform),
            typeof(SpellCheck),
            new FrameworkPropertyMetadata(
                Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName == "de"
                    ? SpellingReform.Postreform
                    : SpellingReform.PreAndPostreform,
                OnSpellingReformChanged));

    private static readonly DependencyPropertyKey CustomDictionariesPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "CustomDictionaries",
            typeof(IList),
            typeof(SpellCheck),
            new FrameworkPropertyMetadata(new DictionaryCollectionFactory()));

    public static readonly DependencyProperty CustomDictionariesProperty =
        CustomDictionariesPropertyKey.DependencyProperty;


    // TextBoxBase mapped to this object.
    private readonly TextBoxBase _owner;


    // Ctor.
    internal SpellCheck(TextBoxBase owner)
    {
        _owner = owner;
    }


    public bool IsEnabled
    {
        get => (bool)_owner.GetValue(IsEnabledProperty);

        set => _owner.SetValue(IsEnabledProperty, value);
    }

    public SpellingReform SpellingReform
    {
        get => (SpellingReform)_owner.GetValue(SpellingReformProperty);

        set => _owner.SetValue(SpellingReformProperty, value);
    }

    public IList CustomDictionaries => (IList)_owner.GetValue(CustomDictionariesProperty);

    public static void SetIsEnabled(TextBoxBase textBoxBase, bool value)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);

        textBoxBase.SetValue(IsEnabledProperty, value);
    }

    public static bool GetIsEnabled(TextBoxBase textBoxBase)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);

        return (bool)textBoxBase.GetValue(IsEnabledProperty);
    }


    public static void SetSpellingReform(TextBoxBase textBoxBase, SpellingReform value)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);

        textBoxBase.SetValue(SpellingReformProperty, value);
    }

    public static IList GetCustomDictionaries(TextBoxBase textBoxBase)
    {
        ArgumentNullException.ThrowIfNull(textBoxBase);
        return (IList)textBoxBase.GetValue(CustomDictionariesProperty);
    }


    // Callback for changes to the IsEnabled property.
    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxBase textBoxBase)
        {
            var textEditor = TextEditor._GetTextEditor(textBoxBase);

            if (textEditor != null)
            {
                textEditor.SetSpellCheckEnabled((bool)e.NewValue);
                if ((bool)e.NewValue != (bool)e.OldValue) textEditor.SetCustomDictionaries((bool)e.NewValue);
            }
        }
    }

    // SpellingReformProperty change callback.
    private static void OnSpellingReformChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxBase textBoxBase)
        {
            var textEditor = TextEditor._GetTextEditor(textBoxBase);

            textEditor?.SetSpellingReform((SpellingReform)e.NewValue);
        }
    }


    internal class DictionaryCollectionFactory : DefaultValueFactory
    {
        internal override object DefaultValue => null;

        internal override object CreateDefaultValue(DependencyObject owner, DependencyProperty property)
        {
            return new CustomDictionarySources(owner as TextBoxBase);
        }
    }
}