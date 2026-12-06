// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: The source of the input language of the thread.
//
//

using System.Collections;
using System.Globalization;

namespace System.Windows.Input;

internal sealed class InputLanguageSource : IInputLanguageSource, IDisposable
{
    // the connected input language manager.
    private readonly InputLanguageManager _inputlanguagemanager;

    // The dispatcher thread id.
    private int _dispatcherThreadId;

    // the reference to ITfInputProcessorProfile.
    private InputProcessorProfiles _ipp;


    // the current input language in LANGID.
    private short _langid;

    internal InputLanguageSource(InputLanguageManager inputlanguagemanager)
    {
        _inputlanguagemanager = inputlanguagemanager;

#if WPF_XPLAT
        _langid = (short)CultureInfo.CurrentCulture.LCID;
        _dispatcherThreadId = Environment.CurrentManagedThreadId;
#else
        // initialize the current input language.
        _langid = (short)NativeMethods.IntPtrToInt32(SafeNativeMethods.GetKeyboardLayout(0));

        // store the dispatcher thread id. This will be used to call GetKeyboardLayout() from
        // other thread.
        _dispatcherThreadId = SafeNativeMethods.GetCurrentThreadId();
#endif

        // Register source
        _inputlanguagemanager.RegisterInputLanguageSource(this);
    }


    private short _CurrentInputLanguage
    {
        get
        {
#if WPF_XPLAT
            return _langid;
#else
            // Return input language of the dispatcher thread.
            return (short)NativeMethods.IntPtrToInt32(SafeNativeMethods.GetKeyboardLayout(_dispatcherThreadId));
#endif
        }
        set
        {
#if WPF_XPLAT
            _langid = value;
#else
            EnsureInputProcessorProfile();
            _ipp?.CurrentInputLanguage = value;
#endif
        }
    }


    public void Dispose()
    {
        if (_ipp != null)
            Uninitialize();
    }

    public void Initialize()
    {
        EnsureInputProcessorProfile();
    }

    public void Uninitialize()
    {
        _ipp?.Uninitialize();
        _ipp = null;
    }


    public CultureInfo CurrentInputLanguage
    {
        get => new(_CurrentInputLanguage);
        set => _CurrentInputLanguage = (short)value.LCID;
    }

    public IEnumerable InputLanguageList
    {
        get
        {
            EnsureInputProcessorProfile();

            if (_ipp == null)
                return new CultureInfo[1] { CurrentInputLanguage };

            return _ipp.InputLanguageList;
        }
    }


    internal bool OnLanguageChange(short langid)
    {
        if (_langid != langid)
            // Call InputLanguageManager if its current source is this.
            if (InputLanguageManager.Current.Source == this)
                return InputLanguageManager.Current.ReportInputLanguageChanging(new CultureInfo(langid),
                    new CultureInfo(_langid));

        return true;
    }

    internal void OnLanguageChanged()
    {
        var langid = _CurrentInputLanguage;
        if (_langid != langid)
        {
            var prevlangid = _langid;
            _langid = langid;

            // Call InputLanguageManager if its current source is this.
            if (InputLanguageManager.Current.Source == this)
                InputLanguageManager.Current.ReportInputLanguageChanged(new CultureInfo(langid),
                    new CultureInfo(prevlangid));
        }
    }


    private void EnsureInputProcessorProfile()
    {
#if WPF_XPLAT
#else
        // _ipp has been initialzied. Don't do this again.
        if (_ipp != null)
            return;

        // We don't need to initialize _ipp if there is onlyone keyboard layout.
        // Only one input language is available.
        if (SafeNativeMethods.GetKeyboardLayoutList(0, null) <= 1)
            return;

        Debug.Assert(_ipp == null, "_EnsureInputProcesoorProfile has been called.");

        InputLanguageProfileNotifySink lpns;
        lpns = new InputLanguageProfileNotifySink(this);
        _ipp = new InputProcessorProfiles();

        if (!_ipp.Initialize(lpns))
        {
            _ipp = null;
        }
#endif
    }
}