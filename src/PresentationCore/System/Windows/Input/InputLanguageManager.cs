// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Threading;

namespace System.Windows.Input;

public sealed class InputLanguageManager : DispatcherObject
{
    public static readonly DependencyProperty InputLanguageProperty =
        DependencyProperty.RegisterAttached(
            "InputLanguage",
            typeof(CultureInfo),
            typeof(InputLanguageManager),
            new PropertyMetadata(CultureInfo.InvariantCulture)
        );


    public static readonly DependencyProperty RestoreInputLanguageProperty =
        DependencyProperty.RegisterAttached(
            "RestoreInputLanguage",
            typeof(bool),
            typeof(InputLanguageManager),
            new PropertyMetadata(false)
        );


    // the previous input language id this is used for restring input language at
    // losing focus.
    private CultureInfo _previousLanguageId;

    // The reference to the source of input language.


    private InputLanguageManager()
    {
        // register our default input language source.
        RegisterInputLanguageSource(new InputLanguageSource(this));
    }


    public static InputLanguageManager Current
    {
        get
        {
            // InputLanguageManager for the current Dispatcher is stored in InputMethod of
            // the current Dispatcher.
            if (InputMethod.Current.InputLanguageManager == null)
                InputMethod.Current.InputLanguageManager = new InputLanguageManager();
            return InputMethod.Current.InputLanguageManager;
        }
    }

    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo CurrentInputLanguage
    {
        get
        {
            // If the source is available, we should use it.
            if (Source != null) return Source.CurrentInputLanguage;

#if WPF_XPLAT
            return CultureInfo.CurrentCulture;
#else
            IntPtr hkl = SafeNativeMethods.GetKeyboardLayout(0);
            if (hkl == IntPtr.Zero)
            {
                return CultureInfo.InvariantCulture;
            }

            // This needs to work before source is attached.
            return new CultureInfo((short)NativeMethods.IntPtrToInt32(hkl));
#endif
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            SetSourceCurrentLanguageId(value);
        }
    }

    public IEnumerable AvailableInputLanguages
    {
        get
        {
            if (Source == null) return null;

            return Source.InputLanguageList;
        }
    }


    internal IInputLanguageSource Source { get; private set; }

    internal static bool IsMultipleKeyboardLayout
    {
        get
        {
#if WPF_XPLAT
            return false;
#else
            int count = SafeNativeMethods.GetKeyboardLayoutList(0, null);

            return (count > 1);
#endif
        }
    }

    public static void SetInputLanguage(DependencyObject target, CultureInfo inputLanguage)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(InputLanguageProperty, inputLanguage);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public static CultureInfo GetInputLanguage(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (CultureInfo)target.GetValue(InputLanguageProperty);
    }

    public static void SetRestoreInputLanguage(DependencyObject target, bool restore)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(RestoreInputLanguageProperty, restore);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static bool GetRestoreInputLanguage(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (bool)target.GetValue(RestoreInputLanguageProperty);
    }


    public void RegisterInputLanguageSource(IInputLanguageSource inputLanguageSource)
    {
        ArgumentNullException.ThrowIfNull(inputLanguageSource);

        Source = inputLanguageSource;

        if ((_InputLanguageChanged != null ||
             _InputLanguageChanging != null) &&
            IsMultipleKeyboardLayout)
            Source.Initialize();
    }

    public void ReportInputLanguageChanged(
        CultureInfo newLanguageId,
        CultureInfo previousLanguageId)
    {
        ArgumentNullException.ThrowIfNull(newLanguageId);

        ArgumentNullException.ThrowIfNull(previousLanguageId);

        //
        // if this language change was not done by SetFocus() and
        // InputLanguage Property of the element, we clear _previousLanguageId.
        //
        if (!previousLanguageId.Equals(_previousLanguageId)) _previousLanguageId = null;

        if (_InputLanguageChanged != null)
        {
            InputLanguageChangedEventArgs args = new(newLanguageId, previousLanguageId);

            // Stability Review: Task#32416
            //   - No state to be restored even exception happens while this callback.
            _InputLanguageChanged(this, args);
        }
    }

    public bool ReportInputLanguageChanging(
        CultureInfo newLanguageId,
        CultureInfo previousLanguageId)
    {
        ArgumentNullException.ThrowIfNull(newLanguageId);

        ArgumentNullException.ThrowIfNull(previousLanguageId);

        var accepted = true;

        if (_InputLanguageChanging != null)
        {
            InputLanguageChangingEventArgs args = new(newLanguageId, previousLanguageId);

            // Stability Review: Task#32416
            //   - No state to be restored even exception happens while this callback.
            _InputLanguageChanging(this, args);

            accepted = args.Rejected ? false : true;
        }

        return accepted;
    }


    public event InputLanguageEventHandler InputLanguageChanged
    {
        add
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_InputLanguageChanged == null &&
                _InputLanguageChanging == null &&
                IsMultipleKeyboardLayout &&
                Source != null)
                Source.Initialize();

            _InputLanguageChanged += value;
        }
        remove
        {
            ArgumentNullException.ThrowIfNull(value);

            _InputLanguageChanged -= value;
            if (_InputLanguageChanged == null &&
                _InputLanguageChanging == null &&
                IsMultipleKeyboardLayout &&
                Source != null)
                Source.Uninitialize();
        }
    }

    public event InputLanguageEventHandler InputLanguageChanging
    {
        add
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_InputLanguageChanged == null &&
                _InputLanguageChanging == null &&
                IsMultipleKeyboardLayout &&
                Source != null)
                Source.Initialize();

            _InputLanguageChanging += value;
        }
        remove
        {
            ArgumentNullException.ThrowIfNull(value);

            _InputLanguageChanging -= value;
            if (_InputLanguageChanged == null &&
                _InputLanguageChanging == null &&
                IsMultipleKeyboardLayout &&
                Source != null)
                Source.Uninitialize();
        }
    }


    internal void Focus(DependencyObject focus, DependencyObject focused)
    {
        CultureInfo culture = null;

        if (focus != null)
            //
            // Check the InputLanguageProperty of the focus element.
            //
            culture = (CultureInfo)focus.GetValue(InputLanguageProperty);

        if (culture == null ||
            culture.Equals(CultureInfo.InvariantCulture))
        {
            //
            // If the focus element does not have InputLanguage property,
            // we may need to restore the previous input language.
            //
            if (focused != null)
            {
                if (_previousLanguageId != null &&
                    (bool)focused.GetValue(RestoreInputLanguageProperty))
                    //
                    // set the current language id of source.
                    //
                    SetSourceCurrentLanguageId(_previousLanguageId);
                _previousLanguageId = null;
            }
        }
        else
        {
            // Cache the previous language id.
            // _previousLanguageId can be clear during SetSourceCurrentLanguageId() because the call back
            // ReportInputLanguageChanged() is called. We need to remember the current input language
            // to update _previousLanguageId.
            var previousLanguageId = Source.CurrentInputLanguage;

            //
            // set the current language id of source.
            //
            SetSourceCurrentLanguageId(culture);

            _previousLanguageId = previousLanguageId;
        }
    }


    private void SetSourceCurrentLanguageId(CultureInfo languageId)
    {
        if (Source == null)
            throw new InvalidOperationException(SR.InputLanguageManager_NotReadyToChangeCurrentLanguage);

        Source.CurrentInputLanguage = languageId;
    }


    private event InputLanguageEventHandler _InputLanguageChanged;

    private event InputLanguageEventHandler _InputLanguageChanging;
}

public delegate void InputLanguageEventHandler(object sender, InputLanguageEventArgs e);