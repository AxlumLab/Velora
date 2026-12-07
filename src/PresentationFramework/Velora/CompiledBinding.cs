#if WPF_XPLAT
#nullable enable

using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Velora;

public static class CompiledBinding
{
    public static void BindOneWay<TViewModel, TValue>(
        FrameworkElement target,
        DependencyProperty property,
        Func<TViewModel, TValue> getter,
        string propertyName,
        Func<TValue, object?>? converter = null)
        where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentNullException.ThrowIfNull(propertyName);

        TViewModel? currentVm = null;

        void Apply(TViewModel vm)
        {
            var value = getter(vm);
            var boxed = converter is not null ? converter(value) : value;
            target.SetValue(property, boxed);
        }

        void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (currentVm is not null &&
                (string.IsNullOrEmpty(e.PropertyName) ||
                 string.Equals(e.PropertyName, propertyName, StringComparison.Ordinal)))
                Apply(currentVm);
        }

        void Attach(object? dataContext)
        {
            if (currentVm is INotifyPropertyChanged oldInpc) oldInpc.PropertyChanged -= OnPropertyChanged;

            currentVm = dataContext as TViewModel;
            if (currentVm is not null)
            {
                if (currentVm is INotifyPropertyChanged newInpc) newInpc.PropertyChanged += OnPropertyChanged;

                Apply(currentVm);
            }
        }

        target.DataContextChanged += (_, e) => Attach(e.NewValue);
        Attach(target.DataContext);
    }

    public static void BindTwoWay<TViewModel, TValue>(
        FrameworkElement target,
        DependencyProperty property,
        Func<TViewModel, TValue> getter,
        Action<TViewModel, TValue> setter,
        string propertyName,
        Func<object?, TValue>? fromTarget = null,
        Func<TValue, object?>? toTarget = null)
        where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentNullException.ThrowIfNull(setter);
        ArgumentNullException.ThrowIfNull(propertyName);

        TViewModel? currentVm = null;
        var isUpdating = false;

        void ApplyToTarget(TViewModel vm)
        {
            if (isUpdating) return;

            isUpdating = true;
            try
            {
                var value = getter(vm);
                var boxed = toTarget is not null ? toTarget(value) : value;
                target.SetValue(property, boxed);
            }
            finally
            {
                isUpdating = false;
            }
        }

        void PushToSource()
        {
            if (isUpdating || currentVm is null) return;

            isUpdating = true;
            try
            {
                var raw = target.GetValue(property);
                var typed = fromTarget is not null
                    ? fromTarget(raw)
                    : raw is TValue v
                        ? v
                        : default!;
                setter(currentVm, typed);
            }
            finally
            {
                isUpdating = false;
            }
        }

        void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (currentVm is not null &&
                (string.IsNullOrEmpty(e.PropertyName) ||
                 string.Equals(e.PropertyName, propertyName, StringComparison.Ordinal)))
                ApplyToTarget(currentVm);
        }

        void Attach(object? dataContext)
        {
            if (currentVm is INotifyPropertyChanged oldInpc) oldInpc.PropertyChanged -= OnPropertyChanged;

            currentVm = dataContext as TViewModel;
            if (currentVm is not null)
            {
                if (currentVm is INotifyPropertyChanged newInpc) newInpc.PropertyChanged += OnPropertyChanged;

                ApplyToTarget(currentVm);
            }
        }

        if (target is TextBox tb && property == TextBox.TextProperty)
        {
            tb.TextChanged += (_, _) => PushToSource();
        }
        else if (target is ToggleButton toggle && property == ToggleButton.IsCheckedProperty)
        {
            toggle.Checked += (_, _) => PushToSource();
            toggle.Unchecked += (_, _) => PushToSource();
            toggle.Indeterminate += (_, _) => PushToSource();
        }
        else if (target is RangeBase range && property == RangeBase.ValueProperty)
        {
            range.ValueChanged += (_, _) => PushToSource();
        }
        else if (target is Selector selector && property == Selector.SelectedIndexProperty)
        {
            selector.SelectionChanged += (_, _) => PushToSource();
        }

        target.DataContextChanged += (_, e) => Attach(e.NewValue);
        Attach(target.DataContext);
    }

    public static void BindCommand<TViewModel>(
        ButtonBase button,
        Func<TViewModel, ICommand?> getter,
        string propertyName)
        where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentNullException.ThrowIfNull(propertyName);

        TViewModel? currentVm = null;

        void Apply(TViewModel vm)
        {
            button.Command = getter(vm);
        }

        void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (currentVm is not null &&
                (string.IsNullOrEmpty(e.PropertyName) ||
                 string.Equals(e.PropertyName, propertyName, StringComparison.Ordinal)))
                Apply(currentVm);
        }

        void Attach(object? dataContext)
        {
            if (currentVm is INotifyPropertyChanged oldInpc) oldInpc.PropertyChanged -= OnPropertyChanged;

            currentVm = dataContext as TViewModel;
            if (currentVm is not null)
            {
                if (currentVm is INotifyPropertyChanged newInpc) newInpc.PropertyChanged += OnPropertyChanged;

                Apply(currentVm);
            }
            else
            {
                button.Command = null;
            }
        }

        button.DataContextChanged += (_, e) => Attach(e.NewValue);
        Attach(button.DataContext);
    }
}

#endif