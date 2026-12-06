// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

namespace System.Windows.Input;

public abstract class InputLanguageEventArgs : EventArgs
{
    // the new input language.
    private readonly CultureInfo _newLanguageId;

    // the previous input language.
    private readonly CultureInfo _previousLanguageId;

    protected InputLanguageEventArgs(CultureInfo newLanguageId, CultureInfo previousLanguageId)
    {
        _newLanguageId = newLanguageId;
        _previousLanguageId = previousLanguageId;
    }


    public virtual CultureInfo NewLanguage => _newLanguageId;

    public virtual CultureInfo PreviousLanguage => _previousLanguageId;
}

public class InputLanguageChangedEventArgs : InputLanguageEventArgs
{
    public InputLanguageChangedEventArgs(CultureInfo newLanguageId, CultureInfo previousLanguageId) : base(
        newLanguageId, previousLanguageId)
    {
    }
}

public class InputLanguageChangingEventArgs : InputLanguageEventArgs
{
    // bool to reject the input language change.

    public InputLanguageChangingEventArgs(CultureInfo newLanguageId, CultureInfo previousLanguageId) : base(
        newLanguageId, previousLanguageId)
    {
        Rejected = false;
    }


    public bool Rejected { get; set; }
}