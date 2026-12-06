// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Shell;

public enum TaskbarItemProgressState
{
    None,
    Indeterminate,
    Normal,
    Error,
    Paused
}

public sealed class TaskbarItemInfo : Freezable
{
    public static readonly DependencyProperty ProgressStateProperty = DependencyProperty.Register(
        "ProgressState",
        typeof(TaskbarItemProgressState),
        typeof(TaskbarItemInfo),
        new PropertyMetadata(
            TaskbarItemProgressState.None,
            (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e),
            (d, baseValue) => ((TaskbarItemInfo)d).CoerceProgressState((TaskbarItemProgressState)baseValue)));

    public static readonly DependencyProperty ProgressValueProperty = DependencyProperty.Register(
        "ProgressValue",
        typeof(double),
        typeof(TaskbarItemInfo),
        new PropertyMetadata(
            0d,
            (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e),
            (d, baseValue) => CoerceProgressValue((double)baseValue)));

    public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
        "Overlay",
        typeof(ImageSource),
        typeof(TaskbarItemInfo),
        new PropertyMetadata(
            null,
            (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e)));

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        "Description",
        typeof(string),
        typeof(TaskbarItemInfo),
        new PropertyMetadata(
            string.Empty,
            (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e)));

    public static readonly DependencyProperty ThumbnailClipMarginProperty = DependencyProperty.Register(
        "ThumbnailClipMargin",
        typeof(Thickness),
        typeof(TaskbarItemInfo),
        new PropertyMetadata(
            default(Thickness),
            (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e),
            (d, baseValue) => ((TaskbarItemInfo)d).CoerceThumbnailClipMargin((Thickness)baseValue)));

    public static readonly DependencyProperty ThumbButtonInfosProperty = DependencyProperty.Register(
        "ThumbButtonInfos",
        typeof(ThumbButtonInfoCollection),
        typeof(TaskbarItemInfo),
        new PropertyMetadata(
            new FreezableDefaultValueFactory(ThumbButtonInfoCollection.Empty),
            (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e)));

    public TaskbarItemProgressState ProgressState
    {
        get => (TaskbarItemProgressState)GetValue(ProgressStateProperty);
        set => SetValue(ProgressStateProperty, value);
    }

    public double ProgressValue
    {
        get => (double)GetValue(ProgressValueProperty);
        set => SetValue(ProgressValueProperty, value);
    }

    public ImageSource Overlay
    {
        get => (ImageSource)GetValue(OverlayProperty);
        set => SetValue(OverlayProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public Thickness ThumbnailClipMargin
    {
        get => (Thickness)GetValue(ThumbnailClipMarginProperty);
        set => SetValue(ThumbnailClipMarginProperty, value);
    }

    public ThumbButtonInfoCollection ThumbButtonInfos
    {
        get => (ThumbButtonInfoCollection)GetValue(ThumbButtonInfosProperty);
        set => SetValue(ThumbButtonInfosProperty, value);
    }

    protected override Freezable CreateInstanceCore()
    {
        return new TaskbarItemInfo();
    }

    private TaskbarItemProgressState CoerceProgressState(TaskbarItemProgressState value)
    {
        switch (value)
        {
            case TaskbarItemProgressState.Error:
            case TaskbarItemProgressState.Indeterminate:
            case TaskbarItemProgressState.None:
            case TaskbarItemProgressState.Normal:
            case TaskbarItemProgressState.Paused:
                break;
            default:
                // Convert bad data into no-progress bar.
                value = TaskbarItemProgressState.None;
                break;
        }

        return value;
    }

    private static double CoerceProgressValue(double progressValue)
    {
        if (double.IsNaN(progressValue))
        {
            progressValue = 0;
        }
        else
        {
            progressValue = Math.Max(progressValue, 0);
            progressValue = Math.Min(1, progressValue);
        }

        return progressValue;
    }

    private Thickness CoerceThumbnailClipMargin(Thickness margin)
    {
        // Any negative/NaN/Infinity margins we'll treat as nil.
        if (!margin.IsValid(false, false, false, false)) return new Thickness();

        return margin;
    }


    private void NotifyDependencyPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        var handler = PropertyChanged;
        if (handler != null) handler(this, e);
    }

    // Used by Window to receive notifications about sub-property changes.
    internal event DependencyPropertyChangedEventHandler PropertyChanged;
}