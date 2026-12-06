// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines Binding object, which describes an instance of data Binding.
//
// See spec at Data Binding.mht
//

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xml;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Data;
// Validation
// Invariant.Assert
// Validation

namespace System.Windows.Data;

public enum BindingStatus
{
    Unattached = 0,
    Inactive,
    Active,
    Detached,
    AsyncRequestPending,
    PathError,
    UpdateTargetError,
    UpdateSourceError
}

internal enum BindingStatusInternal : byte
{
    Unattached = 0,
    Inactive,
    Active,
    Detached,
    AsyncRequestPending,
    PathError,
    UpdateTargetError,
    UpdateSourceError
}

public class Binding : BindingBase
{
    public const string IndexerName = "Item[]";


    public static readonly RoutedEvent SourceUpdatedEvent =
        EventManager.RegisterRoutedEvent("SourceUpdated",
            RoutingStrategy.Bubble,
            typeof(EventHandler<DataTransferEventArgs>),
            typeof(Binding));

    public static readonly RoutedEvent TargetUpdatedEvent =
        EventManager.RegisterRoutedEvent("TargetUpdated",
            RoutingStrategy.Bubble,
            typeof(EventHandler<DataTransferEventArgs>),
            typeof(Binding));

    public static readonly DependencyProperty XmlNamespaceManagerProperty =
        DependencyProperty.RegisterAttached("XmlNamespaceManager", typeof(object), typeof(Binding),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits),
            IsValidXmlNamespaceManager);


    public static readonly object DoNothing = new NamedObject("Binding.DoNothing");

    private static readonly ObjectRef UnsetSource = new ExplicitObjectRef(null);
    private static readonly ObjectRef StaticSourceRef = new ExplicitObjectRef(BindingExpression.StaticSource);

    private int _attachedPropertiesInPath;
    private bool _bindsDirectlyToSource;
    private bool _doesNotTransferDefaultValue; // initially = false

    private bool _isAsync;

    private PropertyPath _ppath;
    private ObjectRef _source = UnsetSource;


    private SourceProperties _sourceInUse;


    public Binding()
    {
    }

    public Binding(string path)
    {
        if (path != null)
        {
            if (Dispatcher.CurrentDispatcher == null)
                throw
                    new InvalidOperationException(); // This is actually never called since CurrentDispatcher will throw if null.

            Path = new PropertyPath(path, (object[])null);
        }
    }


    public Collection<ValidationRule> ValidationRules
    {
        get
        {
            if (!HasValue(Feature.ValidationRules))
                SetValue(Feature.ValidationRules, new ValidationRuleCollection());

            return (ValidationRuleCollection)GetValue(Feature.ValidationRules, null);
        }
    }

    [DefaultValue(false)]
    public bool ValidatesOnExceptions
    {
        get => TestFlag(BindingFlags.ValidatesOnExceptions);
        set
        {
            var currentValue = TestFlag(BindingFlags.ValidatesOnExceptions);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.ValidatesOnExceptions, value);
            }
        }
    }

    [DefaultValue(false)]
    public bool ValidatesOnDataErrors
    {
        get => TestFlag(BindingFlags.ValidatesOnDataErrors);
        set
        {
            var currentValue = TestFlag(BindingFlags.ValidatesOnDataErrors);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.ValidatesOnDataErrors, value);
            }
        }
    }

    [DefaultValue(true)]
    public bool ValidatesOnNotifyDataErrors
    {
        get => TestFlag(BindingFlags.ValidatesOnNotifyDataErrors);
        set
        {
            var currentValue = TestFlag(BindingFlags.ValidatesOnNotifyDataErrors);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.ValidatesOnNotifyDataErrors, value);
            }
        }
    }


    public PropertyPath Path
    {
        get => _ppath;
        set
        {
            CheckSealed();

            _ppath = value;
            _attachedPropertiesInPath = -1;
            ClearFlag(BindingFlags.PathGeneratedInternally);

            if (_ppath != null && _ppath.StartsWithStaticProperty)
            {
                if (_sourceInUse == SourceProperties.None || _sourceInUse == SourceProperties.StaticSource ||
                    FrameworkCompatibilityPreferences.TargetsDesktop_V4_0)
                    // net 4.5 breaks static bindings - this is for compat
                    SourceReference = StaticSourceRef;
                else
                    throw new InvalidOperationException(SR.Format(SR.BindingConflict, SourceProperties.StaticSource,
                        _sourceInUse));
            }
        }
    }

    [DefaultValue(null)]
    public string XPath
    {
        get => (string)GetValue(Feature.XPath, null);
        set
        {
            CheckSealed();
            SetValue(Feature.XPath, value, null);
        }
    }

    [DefaultValue(BindingMode.Default)]
    public BindingMode Mode
    {
        get
        {
            switch (GetFlagsWithinMask(BindingFlags.PropagationMask))
            {
                case BindingFlags.OneWay: return BindingMode.OneWay;
                case BindingFlags.TwoWay: return BindingMode.TwoWay;
                case BindingFlags.OneWayToSource: return BindingMode.OneWayToSource;
                case BindingFlags.OneTime: return BindingMode.OneTime;
                case BindingFlags.PropDefault: return BindingMode.Default;
            }

            Invariant.Assert(false, "Unexpected BindingMode value");
            return 0;
        }
        set
        {
            CheckSealed();

            var flags = FlagsFrom(value);
            if (flags == BindingFlags.IllegalInput)
                throw new InvalidEnumArgumentException("value", (int)value, typeof(BindingMode));

            ChangeFlagsWithinMask(BindingFlags.PropagationMask, flags);
        }
    }

    [DefaultValue(UpdateSourceTrigger.Default)]
    public UpdateSourceTrigger UpdateSourceTrigger
    {
        get
        {
            switch (GetFlagsWithinMask(BindingFlags.UpdateMask))
            {
                case BindingFlags.UpdateOnPropertyChanged: return UpdateSourceTrigger.PropertyChanged;
                case BindingFlags.UpdateOnLostFocus: return UpdateSourceTrigger.LostFocus;
                case BindingFlags.UpdateExplicitly: return UpdateSourceTrigger.Explicit;
                case BindingFlags.UpdateDefault: return UpdateSourceTrigger.Default;
            }

            Invariant.Assert(false, "Unexpected UpdateSourceTrigger value");
            return 0;
        }
        set
        {
            CheckSealed();

            var flags = FlagsFrom(value);
            if (flags == BindingFlags.IllegalInput)
                throw new InvalidEnumArgumentException("value", (int)value, typeof(UpdateSourceTrigger));

            ChangeFlagsWithinMask(BindingFlags.UpdateMask, flags);
        }
    }

    [DefaultValue(false)]
    public bool NotifyOnSourceUpdated
    {
        get => TestFlag(BindingFlags.NotifyOnSourceUpdated);
        set
        {
            var currentValue = TestFlag(BindingFlags.NotifyOnSourceUpdated);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.NotifyOnSourceUpdated, value);
            }
        }
    }


    [DefaultValue(false)]
    public bool NotifyOnTargetUpdated
    {
        get => TestFlag(BindingFlags.NotifyOnTargetUpdated);
        set
        {
            var currentValue = TestFlag(BindingFlags.NotifyOnTargetUpdated);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.NotifyOnTargetUpdated, value);
            }
        }
    }

    [DefaultValue(false)]
    public bool NotifyOnValidationError
    {
        get => TestFlag(BindingFlags.NotifyOnValidationError);
        set
        {
            var currentValue = TestFlag(BindingFlags.NotifyOnValidationError);
            if (currentValue != value)
            {
                CheckSealed();
                ChangeFlag(BindingFlags.NotifyOnValidationError, value);
            }
        }
    }

    [DefaultValue(null)]
    public IValueConverter Converter
    {
        get => (IValueConverter)GetValue(Feature.Converter, null);
        set
        {
            CheckSealed();
            SetValue(Feature.Converter, value, null);
        }
    }

    [DefaultValue(null)]
    public object ConverterParameter
    {
        get => GetValue(Feature.ConverterParameter, null);
        set
        {
            CheckSealed();
            SetValue(Feature.ConverterParameter, value, null);
        }
    }

    [DefaultValue(null)]
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo ConverterCulture
    {
        get => (CultureInfo)GetValue(Feature.Culture, null);
        set
        {
            CheckSealed();
            SetValue(Feature.Culture, value, null);
        }
    }

    public object Source
    {
        get
        {
            var wr = (WeakReference<object>)GetValue(Feature.ObjectSource, null);
            if (wr == null)
                return null;
            return wr.TryGetTarget(out var target) ? target : null;
        }
        set
        {
            CheckSealed();

            if (_sourceInUse is SourceProperties.None or SourceProperties.Source)
            {
                if (value != DependencyProperty.UnsetValue)
                {
                    SetValue(Feature.ObjectSource, new WeakReference<object>(value));
                    SourceReference = new ExplicitObjectRef(value);
                }
                else
                {
                    ClearValue(Feature.ObjectSource);
                    SourceReference = null;
                }
            }
            else
            {
                throw new InvalidOperationException(
                    SR.Format(SR.BindingConflict, SourceProperties.Source, _sourceInUse));
            }
        }
    }

    [DefaultValue(null)]
    public RelativeSource RelativeSource
    {
        get => (RelativeSource)GetValue(Feature.RelativeSource, null);
        set
        {
            CheckSealed();

            if (_sourceInUse is SourceProperties.None or SourceProperties.RelativeSource)
            {
                SetValue(Feature.RelativeSource, value, null);
                SourceReference = value != null ? new RelativeObjectRef(value) : null;
            }
            else
            {
                throw new InvalidOperationException(SR.Format(SR.BindingConflict, SourceProperties.RelativeSource,
                    _sourceInUse));
            }
        }
    }

    [DefaultValue(null)]
    public string ElementName
    {
        get => (string)GetValue(Feature.ElementSource, null);
        set
        {
            CheckSealed();

            if (_sourceInUse is SourceProperties.None or SourceProperties.ElementName)
            {
                SetValue(Feature.ElementSource, value, null);
                SourceReference = value != null ? new ElementObjectRef(value) : null;
            }
            else
            {
                throw new InvalidOperationException(SR.Format(SR.BindingConflict, SourceProperties.ElementName,
                    _sourceInUse));
            }
        }
    }

    [DefaultValue(false)]
    public bool IsAsync
    {
        get => _isAsync;
        set
        {
            CheckSealed();
            _isAsync = value;
        }
    }

    [DefaultValue(null)]
    public object AsyncState
    {
        get => GetValue(Feature.AsyncState, null);
        set
        {
            CheckSealed();
            SetValue(Feature.AsyncState, value, null);
        }
    }

    [DefaultValue(false)]
    public bool BindsDirectlyToSource
    {
        get => _bindsDirectlyToSource;
        set
        {
            CheckSealed();
            _bindsDirectlyToSource = value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UpdateSourceExceptionFilterCallback UpdateSourceExceptionFilter
    {
        get => (UpdateSourceExceptionFilterCallback)GetValue(Feature.ExceptionFilterCallback, null);
        set => SetValue(Feature.ExceptionFilterCallback, value, null);
    }


    internal override CultureInfo ConverterCultureInternal => ConverterCulture;

    internal ObjectRef SourceReference
    {
        get => _source == UnsetSource ? null : _source;
        set
        {
            CheckSealed();
            _source = value;
            DetermineSource();
        }
    }

    internal bool TreeContextIsRequired
    {
        get
        {
            bool treeContextIsRequired;

            // attached properties in the property path (like "(DockPanel.Dock)")
            // need inherited value of XmlAttributeProperties properties for namespaces,
            // unless the properties are pre-resolved by the parser
            if (_attachedPropertiesInPath < 0)
            {
                if (_ppath != null)
                    _attachedPropertiesInPath = _ppath.ComputeUnresolvedAttachedPropertiesInPath();
                else
                    _attachedPropertiesInPath = 0;
            }

            treeContextIsRequired = _attachedPropertiesInPath > 0;

            // namespace prefixes in the XPath need an XmlNamespaceManager
            if (!treeContextIsRequired && HasValue(Feature.XPath) && XPath.Contains(':')) treeContextIsRequired = true;

            return treeContextIsRequired;
        }
    }

    // same as the public ValidationRules property, but
    // doesn't try to create an instance if there isn't one there
    internal override Collection<ValidationRule> ValidationRulesInternal =>
        (ValidationRuleCollection)GetValue(Feature.ValidationRules, null);

    // when the source property has its default value, this flag controls
    // whether the binding transfers the value anyway, or simply "hides"
    // so that the property engine obtains the target value some other way.
    internal bool TransfersDefaultValue
    {
        get => !_doesNotTransferDefaultValue;
        set
        {
            CheckSealed();
            _doesNotTransferDefaultValue = !value;
        }
    }

    internal override bool ValidatesOnNotifyDataErrorsInternal => ValidatesOnNotifyDataErrors;

    public static void AddSourceUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler)
    {
        FrameworkElement.AddHandler(element, SourceUpdatedEvent, handler);
    }

    public static void RemoveSourceUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler)
    {
        FrameworkElement.RemoveHandler(element, SourceUpdatedEvent, handler);
    }

    public static void AddTargetUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler)
    {
        FrameworkElement.AddHandler(element, TargetUpdatedEvent, handler);
    }

    public static void RemoveTargetUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler)
    {
        FrameworkElement.RemoveHandler(element, TargetUpdatedEvent, handler);
    }

    public static XmlNamespaceManager GetXmlNamespaceManager(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);

        return (XmlNamespaceManager)target.GetValue(XmlNamespaceManagerProperty);
    }

    public static void SetXmlNamespaceManager(DependencyObject target, XmlNamespaceManager value)
    {
        ArgumentNullException.ThrowIfNull(target);

        target.SetValue(XmlNamespaceManagerProperty, value);
    }

    private static bool IsValidXmlNamespaceManager(object value)
    {
        return value == null || SystemXmlHelper.IsXmlNamespaceManager(value);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeValidationRules()
    {
        return HasValue(Feature.ValidationRules) && ValidationRules.Count > 0;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializePath()
    {
        return _ppath != null && !TestFlag(BindingFlags.PathGeneratedInternally);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeSource()
    {
        //return _objectSource.IsAlive && _objectSource.Target != DependencyProperty.UnsetValue;

        // M8.2: always false
        return false;
    }


    internal override BindingExpressionBase CreateBindingExpressionOverride(DependencyObject target,
        DependencyProperty dp, BindingExpressionBase owner)
    {
        return BindingExpression.CreateBindingExpression(target, dp, this, owner);
    }

    internal override ValidationRule LookupValidationRule(Type type)
    {
        return LookupValidationRule(type, ValidationRulesInternal);
    }


    internal object DoFilterException(object bindExpr, Exception exception)
    {
        var callback = (UpdateSourceExceptionFilterCallback)GetValue(Feature.ExceptionFilterCallback, null);
        if (callback != null)
            return callback(bindExpr, exception);

        return exception;
    }

    // called by BindingExpression when the Binding doesn't specify a path.
    // (Can't use Path setter, since that replaces the BindingExpression.)
    internal void UsePath(PropertyPath path)
    {
        _ppath = path;
        SetFlag(BindingFlags.PathGeneratedInternally);
    }

    internal override BindingBase CreateClone()
    {
        return new Binding();
    }

    internal override void InitializeClone(BindingBase baseClone, BindingMode mode)
    {
        var clone = (Binding)baseClone;

        clone._ppath = _ppath;
        CopyValue(Feature.XPath, clone);
        clone._source = _source;
        CopyValue(Feature.Culture, clone);
        clone._isAsync = _isAsync;
        CopyValue(Feature.AsyncState, clone);
        clone._bindsDirectlyToSource = _bindsDirectlyToSource;
        clone._doesNotTransferDefaultValue = _doesNotTransferDefaultValue;
        CopyValue(Feature.ObjectSource, clone);
        CopyValue(Feature.RelativeSource, clone);
        CopyValue(Feature.Converter, clone);
        CopyValue(Feature.ConverterParameter, clone);
        clone._attachedPropertiesInPath = _attachedPropertiesInPath;
        CopyValue(Feature.ValidationRules, clone);

        base.InitializeClone(baseClone, mode);
    }


    // determine the source property currently in use
    private void DetermineSource()
    {
        _sourceInUse =
            _source == UnsetSource ? SourceProperties.None :
            HasValue(Feature.RelativeSource) ? SourceProperties.RelativeSource :
            HasValue(Feature.ElementSource) ? SourceProperties.ElementName :
            HasValue(Feature.ObjectSource) ? SourceProperties.Source :
            _source == StaticSourceRef ? SourceProperties.StaticSource :
            SourceProperties.InternalSource;
    }

    // Which source property is in use
    private enum SourceProperties : byte
    {
        None,
        RelativeSource,
        ElementName,
        Source,
        StaticSource,
        InternalSource
    }
}