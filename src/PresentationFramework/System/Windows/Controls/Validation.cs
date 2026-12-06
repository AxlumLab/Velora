// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     Validation-related methods and DependencyProperties
//
// See specs at Validation.mht
//

using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.Controls;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

public static class Validation
{
    public static readonly RoutedEvent ErrorEvent =
        EventManager.RegisterRoutedEvent("ValidationError",
            RoutingStrategy.Bubble,
            typeof(EventHandler<ValidationErrorEventArgs>),
            typeof(Validation));

    internal static readonly DependencyPropertyKey ErrorsPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly("Errors",
            typeof(ReadOnlyObservableCollection<ValidationError>), typeof(Validation),
            new FrameworkPropertyMetadata(
                ValidationErrorCollection.Empty,
                FrameworkPropertyMetadataOptions.NotDataBindable));

    public static readonly DependencyProperty ErrorsProperty =
        ErrorsPropertyKey.DependencyProperty;

    internal static readonly DependencyProperty ValidationErrorsInternalProperty =
        DependencyProperty.RegisterAttached("ErrorsInternal",
            typeof(ValidationErrorCollection), typeof(Validation),
            new FrameworkPropertyMetadata(
                null,
                OnErrorsInternalChanged));

    internal static readonly DependencyPropertyKey HasErrorPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly("HasError",
            typeof(bool), typeof(Validation),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.NotDataBindable,
                OnHasErrorChanged));

    public static readonly DependencyProperty HasErrorProperty =
        HasErrorPropertyKey.DependencyProperty;

    public static readonly DependencyProperty ErrorTemplateProperty =
        DependencyProperty.RegisterAttached("ErrorTemplate",
            typeof(ControlTemplate), typeof(Validation),
            new FrameworkPropertyMetadata(
                CreateDefaultErrorTemplate(),
                FrameworkPropertyMetadataOptions.NotDataBindable,
                OnErrorTemplateChanged));


    public static readonly DependencyProperty ValidationAdornerSiteProperty =
        DependencyProperty.RegisterAttached("ValidationAdornerSite",
            typeof(DependencyObject), typeof(Validation),
            new FrameworkPropertyMetadata(null,
                OnValidationAdornerSiteChanged));


    public static readonly DependencyProperty ValidationAdornerSiteForProperty =
        DependencyProperty.RegisterAttached("ValidationAdornerSiteFor",
            typeof(DependencyObject), typeof(Validation),
            new FrameworkPropertyMetadata(null,
                OnValidationAdornerSiteForChanged));

    private static readonly DependencyProperty ValidationAdornerProperty =
        DependencyProperty.RegisterAttached("ValidationAdorner",
            typeof(TemplatedAdorner), typeof(Validation),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.NotDataBindable));


    public static void AddErrorHandler(DependencyObject element, EventHandler<ValidationErrorEventArgs> handler)
    {
        FrameworkElement.AddHandler(element, ErrorEvent, handler);
    }

    public static void RemoveErrorHandler(DependencyObject element, EventHandler<ValidationErrorEventArgs> handler)
    {
        FrameworkElement.RemoveHandler(element, ErrorEvent, handler);
    }

    public static ReadOnlyObservableCollection<ValidationError> GetErrors(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (ReadOnlyObservableCollection<ValidationError>)element.GetValue(ErrorsProperty);
    }

    // Update HasErrors and Invalidate the public ValidationErrors property whose GetOverride will return
    // the updated value of ValidationErrorsInternal, nicely wrapped into a ReadOnlyCollection<T>
    private static void OnErrorsInternalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is ValidationErrorCollection newErrors)
            d.SetValue(ErrorsPropertyKey, new ReadOnlyObservableCollection<ValidationError>(newErrors));
        else
            d.ClearValue(ErrorsPropertyKey);
    }

    internal static ValidationErrorCollection GetErrorsInternal(DependencyObject target)
    {
        return (ValidationErrorCollection)target.GetValue(ValidationErrorsInternalProperty);
    }


    // This is a workaround to notify the Control because if we try to override
    // metadata to have the control hook it's own property change handler
    // it introduces a strange ordering of static constructors when not ngened.
    private static void OnHasErrorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is Control control) Control.OnVisualStatePropertyChanged(control, e);
    }

    public static bool GetHasError(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(HasErrorProperty);
    }


    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ControlTemplate GetErrorTemplate(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element.GetValue(ErrorTemplateProperty) as ControlTemplate;
    }

    public static void SetErrorTemplate(DependencyObject element, ControlTemplate value)
    {
        ArgumentNullException.ThrowIfNull(element);

        // (perf) don't set if the existing value is already correct
        var oldValue = element.ReadLocalValue(ErrorTemplateProperty);
        if (!Equals(oldValue, value))
            element.SetValue(ErrorTemplateProperty, value);
    }

    // when ErrorTemplate changes, redraw the currently visible adorner
    private static void OnErrorTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (GetHasError(d))
        {
            ShowValidationAdorner(d, false);
            ShowValidationAdorner(d, true);
        }
    }


    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static DependencyObject GetValidationAdornerSite(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element.GetValue(ValidationAdornerSiteProperty) as DependencyObject;
    }

    public static void SetValidationAdornerSite(DependencyObject element, DependencyObject value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ValidationAdornerSiteProperty, value);
    }

    // when Site property changes, update the SiteFor property on the other end
    private static void OnValidationAdornerSiteChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // ignore SubPropertyChange - we don't care about properties on the site
        if (e.IsASubPropertyChange)
            return;

        var oldSite = (DependencyObject)e.OldValue;
        var newSite = (DependencyObject)e.NewValue;

        oldSite?.ClearValue(ValidationAdornerSiteForProperty);

        if (newSite != null)
            if (d != GetValidationAdornerSiteFor(newSite))
                SetValidationAdornerSiteFor(newSite, d);

        // if the adorner is currently visible, move it to the new site
        if (GetHasError(d))
        {
            oldSite ??= d;
            ShowValidationAdornerHelper(d, oldSite, false);
            ShowValidationAdorner(d, true);
        }
    }


    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static DependencyObject GetValidationAdornerSiteFor(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element.GetValue(ValidationAdornerSiteForProperty) as DependencyObject;
    }

    public static void SetValidationAdornerSiteFor(DependencyObject element, DependencyObject value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ValidationAdornerSiteForProperty, value);
    }

    // when SiteFor property changes, update the Site property on the other end
    private static void OnValidationAdornerSiteForChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // ignore SubPropertyChange - we don't care about properties on the siteFor
        if (e.IsASubPropertyChange)
            return;

        var oldSiteFor = (DependencyObject)e.OldValue;
        var newSiteFor = (DependencyObject)e.NewValue;

        oldSiteFor?.ClearValue(ValidationAdornerSiteProperty);

        if (newSiteFor != null)
            if (d != GetValidationAdornerSite(newSiteFor))
                SetValidationAdornerSite(newSiteFor, d);
    }

    internal static void ShowValidationAdorner(DependencyObject targetElement, bool show)
    {
        // If the element has a VisualStateGroup for validation, then dont show the Adorner
        // because the control will handle visualizing the error via VSM states.
        if (!HasValidationGroup(targetElement as FrameworkElement))
        {
            // redirect the adorner to the designated site, if any
            var adornerSite = GetValidationAdornerSite(targetElement);
            adornerSite ??= targetElement;

            ShowValidationAdornerHelper(targetElement, adornerSite, show);
        }
    }

    private static bool HasValidationGroup(FrameworkElement fe)
    {
        if (fe != null)
        {
            IList<VisualStateGroup> groups = VisualStateManager.GetVisualStateGroupsInternal(fe);

            // the Validation group could be on either the FE or it's StateGroupRoot
            if (HasValidationGroup(groups)) return true;

            if (fe.StateGroupsRoot != null)
            {
                groups = VisualStateManager.GetVisualStateGroupsInternal(fe.StateGroupsRoot);
                return HasValidationGroup(groups);
            }
        }

        return false;
    }

    private static bool HasValidationGroup(IList<VisualStateGroup> groups)
    {
        if (groups != null)
            for (var groupIndex = 0; groupIndex < groups.Count; ++groupIndex)
            {
                var g = groups[groupIndex];
                if (g.Name == VisualStates.GroupValidation) return true;
            }

        return false;
    }

    private static void ShowValidationAdornerHelper(DependencyObject targetElement, DependencyObject adornerSite,
        bool show)
    {
        ShowValidationAdornerHelper(targetElement, adornerSite, show, true);
    }

    private static object ShowValidationAdornerOperation(object arg)
    {
        var args = (object[])arg;
        var targetElement = (DependencyObject)args[0];
        var adornerSite = (DependencyObject)args[1];
        var show = (bool)args[2];

        // Check if the element is visible, if not try to show the adorner again once it gets visible.
        // This is needed because controls hosted in Expander or TabControl don't have a parent/AdornerLayer till the Expander is expanded or the TabItem is selected.
        if (adornerSite is UIElement { IsVisible: false } siteUIElement)
            siteUIElement.IsVisibleChanged += ShowValidationAdornerWhenAdornerSiteGetsVisible;
        else
            ShowValidationAdornerHelper(targetElement, adornerSite, show, false);

        return null;
    }

    private static void ShowValidationAdornerWhenAdornerSiteGetsVisible(object sender,
        DependencyPropertyChangedEventArgs e)
    {
        if (sender is not UIElement adornerSite) return;

        adornerSite.IsVisibleChanged -= ShowValidationAdornerWhenAdornerSiteGetsVisible;

        var targetElement = GetValidationAdornerSiteFor(adornerSite);
        targetElement ??= adornerSite;

        ShowValidationAdornerHelper(targetElement, adornerSite, (bool)e.NewValue && GetHasError(targetElement), false);
    }

    private static void ShowValidationAdornerHelper(DependencyObject targetElement, DependencyObject adornerSite,
        bool show, bool tryAgain)
    {
        if (adornerSite is not UIElement siteUIElement) return;

        var adornerLayer = AdornerLayer.GetAdornerLayer(siteUIElement);

        if (adornerLayer is null)
        {
            if (tryAgain)
                // try again later, perhaps giving layout a chance to create the adorner layer
                adornerSite.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                    new DispatcherOperationCallback(ShowValidationAdornerOperation),
                    new[] { targetElement, adornerSite, BooleanBoxes.Box(show) });
            return;
        }

        var validationAdorner = siteUIElement.ReadLocalValue(ValidationAdornerProperty) as TemplatedAdorner;

        if (show && validationAdorner is null)
        {
            // get the template from the site, or from the target element
            var validationTemplate = GetErrorTemplate(siteUIElement);
            validationTemplate ??= GetErrorTemplate(targetElement);

            if (validationTemplate is not null)
            {
                validationAdorner = new TemplatedAdorner(siteUIElement, validationTemplate);
                adornerLayer.Add(validationAdorner);

                siteUIElement.SetValue(ValidationAdornerProperty, validationAdorner);
            }
        }
        else if (!show && validationAdorner is not null)
        {
            validationAdorner.ClearChild();
            adornerLayer.Remove(validationAdorner);
            siteUIElement.ClearValue(ValidationAdornerProperty);
        }
    }

    public static void MarkInvalid(BindingExpressionBase bindingExpression, ValidationError validationError)
    {
        ArgumentNullException.ThrowIfNull(bindingExpression);
        ArgumentNullException.ThrowIfNull(validationError);

        bindingExpression.UpdateValidationError(validationError);
    }

    public static void ClearInvalid(BindingExpressionBase bindingExpression)
    {
        ArgumentNullException.ThrowIfNull(bindingExpression);
        bindingExpression.UpdateValidationError(null);
    }

    // add a validation error to the given element
    internal static void AddValidationError(ValidationError validationError, DependencyObject targetElement,
        bool shouldRaiseEvent)
    {
        if (targetElement == null)
            return;

        bool wasValid;
        var validationErrors = GetErrorsInternal(targetElement);

        if (validationErrors == null)
        {
            wasValid = true;
            validationErrors = new ValidationErrorCollection();
            validationErrors.Add(validationError);
            targetElement.SetValue(ValidationErrorsInternalProperty, validationErrors);
        }
        else
        {
            wasValid = validationErrors.Count == 0;
            validationErrors.Add(validationError);
        }

        if (wasValid) targetElement.SetValue(HasErrorPropertyKey, BooleanBoxes.TrueBox);

        if (shouldRaiseEvent) OnValidationError(targetElement, validationError, ValidationErrorEventAction.Added);

        if (wasValid) ShowValidationAdorner(targetElement, true);
    }

    // remove a validation error from the given element
    internal static void RemoveValidationError(ValidationError validationError, DependencyObject targetElement,
        bool shouldRaiseEvent)
    {
        if (targetElement == null)
            return;

        var validationErrors = GetErrorsInternal(targetElement);
        if (validationErrors == null || validationErrors.Count == 0 || !validationErrors.Contains(validationError))
            return;

        var isValid = validationErrors.Count == 1; // about to remove the last error

        if (isValid)
        {
            // instead of removing the last error, just discard the error collection.
            // This sends out only one property-change event, instead of two.
            // Any bindings to Errors[x] will appreciate the economy.
            targetElement.ClearValue(HasErrorPropertyKey);

            targetElement.ClearValue(ValidationErrorsInternalProperty);

            if (shouldRaiseEvent) OnValidationError(targetElement, validationError, ValidationErrorEventAction.Removed);

            ShowValidationAdorner(targetElement, false);
        }
        else
        {
            // if it's not the last error, just remove it.
            validationErrors.Remove(validationError);

            if (shouldRaiseEvent) OnValidationError(targetElement, validationError, ValidationErrorEventAction.Removed);
        }
    }

    private static void OnValidationError(DependencyObject source, ValidationError validationError,
        ValidationErrorEventAction action)
    {
        ValidationErrorEventArgs args = new(validationError, action);

        if (source is ContentElement)
            ((ContentElement)source).RaiseEvent(args);
        else if (source is UIElement)
            ((UIElement)source).RaiseEvent(args);
        else if (source is UIElement3D)
            ((UIElement3D)source).RaiseEvent(args);
    }

    private static ControlTemplate CreateDefaultErrorTemplate()
    {
        ControlTemplate defaultTemplate = new(typeof(Control));

        //<Border BorderThickness="1" BorderBrush="Red">
        //        <AdornedElementPlaceholder/>
        //</Border>

        FrameworkElementFactory border = new(typeof(Border), "Border");
        border.SetValue(Border.BorderBrushProperty, Brushes.Red);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));

        FrameworkElementFactory adornedElementPlaceHolder = new(typeof(AdornedElementPlaceholder), "Placeholder");

        border.AppendChild(adornedElementPlaceHolder);

        defaultTemplate.VisualTree = border;
        defaultTemplate.Seal();

        return defaultTemplate;
    }
}