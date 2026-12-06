// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Define IInputLanguageSource interface.
//
//

using System.Collections;
using System.Globalization;

namespace System.Windows.Input;

// We may need to public this interface for a custom dispather.
public interface IInputLanguageSource
{
    CultureInfo CurrentInputLanguage { get; set; }

    IEnumerable InputLanguageList { get; }

    void Initialize();

    void Uninitialize();
}