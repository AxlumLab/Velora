// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows;

[ContentProperty("States")]
[RuntimeNameProperty("Name")]
public class VisualStateGroup : DependencyObject
{
    private Collection<Storyboard> _currentStoryboards;
    private FreezableCollection<VisualState> _states;
    private FreezableCollection<VisualTransition> _transitions;

    public string Name { get; set; }

    public IList States
    {
        get
        {
            _states ??= new FreezableCollection<VisualState>();

            return _states;
        }
    }

    public IList Transitions
    {
        get
        {
            _transitions ??= new FreezableCollection<VisualTransition>();

            return _transitions;
        }
    }

    public VisualState CurrentState { get; internal set; }

    internal Collection<Storyboard> CurrentStoryboards
    {
        get
        {
            _currentStoryboards ??= new Collection<Storyboard>();

            return _currentStoryboards;
        }
    }

    internal VisualState GetState(string stateName)
    {
        for (var stateIndex = 0; stateIndex < States.Count; ++stateIndex)
        {
            var state = (VisualState)States[stateIndex];
            if (state.Name == stateName) return state;
        }

        return null;
    }

    internal void StartNewThenStopOld(FrameworkElement element, params ReadOnlySpan<Storyboard> newStoryboards)
    {
        // Remove the old Storyboards. Remove is delayed until the next TimeManager tick, so the
        // handoff to the new storyboard is unaffected.
        for (var i = 0; i < CurrentStoryboards.Count; i++)
        {
            var currentStoryboard = CurrentStoryboards[i];
            if (currentStoryboard is null)
                continue;

            currentStoryboard.Remove(element);
        }

        CurrentStoryboards.Clear();

        // Start the new Storyboards
        foreach (var newStoryboard in newStoryboards)
        {
            if (newStoryboard is null)
                continue;

            newStoryboard.Begin(element, HandoffBehavior.SnapshotAndReplace, true);

            // Hold on to the running Storyboards
            CurrentStoryboards.Add(newStoryboard);

            // Silverlight had an issue where initially, a checked CheckBox would not show the check mark
            // until the second frame. They chose to do a Seek(0) at this point, which this line
            // is supposed to mimic. It does not seem to be equivalent, though, and WPF ends up
            // with some odd animation behavior. I haven't seen the CheckBox issue on WPF, so
            // commenting this out for now.
            // newStoryboard.SeekAlignedToLastTick(element, TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        }
    }

    internal void RaiseCurrentStateChanging(FrameworkElement stateGroupsRoot, VisualState oldState,
        VisualState newState, FrameworkElement control)
    {
        if (CurrentStateChanging != null)
            CurrentStateChanging(stateGroupsRoot,
                new VisualStateChangedEventArgs(oldState, newState, control, stateGroupsRoot));
    }

    internal void RaiseCurrentStateChanged(FrameworkElement stateGroupsRoot, VisualState oldState, VisualState newState,
        FrameworkElement control)
    {
        if (CurrentStateChanged != null)
            CurrentStateChanged(stateGroupsRoot,
                new VisualStateChangedEventArgs(oldState, newState, control, stateGroupsRoot));
    }

    public event EventHandler<VisualStateChangedEventArgs> CurrentStateChanged;

    public event EventHandler<VisualStateChangedEventArgs> CurrentStateChanging;
}