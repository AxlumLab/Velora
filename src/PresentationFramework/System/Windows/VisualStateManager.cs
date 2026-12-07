// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Media.Animation;
using MS.Internal;

// ObservableCollectionDefaultValueFactory

namespace System.Windows;

public class VisualStateManager : DependencyObject
{
    public static readonly DependencyProperty CustomVisualStateManagerProperty =
        DependencyProperty.RegisterAttached(
            "CustomVisualStateManager",
            typeof(VisualStateManager),
            typeof(VisualStateManager),
            null);


    private static readonly DependencyPropertyKey VisualStateGroupsPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "VisualStateGroups",
            typeof(IList),
            typeof(VisualStateManager),
            new FrameworkPropertyMetadata(new ObservableCollectionDefaultValueFactory<VisualStateGroup>()));

    public static readonly DependencyProperty VisualStateGroupsProperty =
        VisualStateGroupsPropertyKey.DependencyProperty;


    private static readonly Duration DurationZero = new(TimeSpan.Zero);

    private static bool GoToStateCommon(FrameworkElement control, FrameworkElement stateGroupsRoot, string stateName,
        bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(stateName);

        if (stateGroupsRoot == null) return false; // Ignore state changes if a stateGroupsRoot doesn't exist yet

        IList<VisualStateGroup> groups = GetVisualStateGroupsInternal(stateGroupsRoot);
        if (groups == null) return false;

        TryGetState(groups, stateName, out var group, out var state);

        // Look for a custom VSM, and call it if it was found, regardless of whether the state was found or not.
        // This is because we don't know what the custom VSM will want to do. But for our default implementation,
        // we know that if we haven't found the state, we don't actually want to do anything.
        var customVsm = GetCustomVisualStateManager(stateGroupsRoot);
        if (customVsm != null)
            return customVsm.GoToStateCore(control, stateGroupsRoot, stateName, group, state, useTransitions);

        if (state != null) return GoToStateInternal(control, stateGroupsRoot, group, state, useTransitions);

        return false;
    }

    public static bool GoToState(FrameworkElement control, string stateName, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(control);

        var stateGroupsRoot = control.StateGroupsRoot;

        return GoToStateCommon(control, stateGroupsRoot, stateName, useTransitions);
    }

    public static bool GoToElementState(FrameworkElement stateGroupsRoot, string stateName, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(stateGroupsRoot);

        return GoToStateCommon(null, stateGroupsRoot, stateName, useTransitions);
    }

    protected virtual bool GoToStateCore(FrameworkElement control, FrameworkElement stateGroupsRoot, string stateName,
        VisualStateGroup group, VisualState state, bool useTransitions)
    {
        return GoToStateInternal(control, stateGroupsRoot, group, state, useTransitions);
    }

    public static VisualStateManager GetCustomVisualStateManager(FrameworkElement obj)
    {
        ArgumentNullException.ThrowIfNull(obj);

        return obj.GetValue(CustomVisualStateManagerProperty) as VisualStateManager;
    }

    public static void SetCustomVisualStateManager(FrameworkElement obj, VisualStateManager value)
    {
        ArgumentNullException.ThrowIfNull(obj);

        obj.SetValue(CustomVisualStateManagerProperty, value);
    }

    internal static Collection<VisualStateGroup> GetVisualStateGroupsInternal(FrameworkElement obj)
    {
        ArgumentNullException.ThrowIfNull(obj);

        // We don't want to get the default value because it will create/return an empty colleciton.
        var source = obj.GetValueSource(VisualStateGroupsProperty, null, out var hasModifiers);
        if (source != BaseValueSourceInternal.Default)
            return obj.GetValue(VisualStateGroupsProperty) as Collection<VisualStateGroup>;

        return null;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public static IList GetVisualStateGroups(FrameworkElement obj)
    {
        ArgumentNullException.ThrowIfNull(obj);

        return obj.GetValue(VisualStateGroupsProperty) as IList;
    }


    internal static bool TryGetState(IList<VisualStateGroup> groups, string stateName, out VisualStateGroup group,
        out VisualState state)
    {
        for (var groupIndex = 0; groupIndex < groups.Count; ++groupIndex)
        {
            var g = groups[groupIndex];
            var s = g.GetState(stateName);
            if (s != null)
            {
                group = g;
                state = s;
                return true;
            }
        }

        group = null;
        state = null;
        return false;
    }

    private static bool GoToStateInternal(FrameworkElement control, FrameworkElement stateGroupsRoot,
        VisualStateGroup group, VisualState state, bool useTransitions)
    {
        ArgumentNullException.ThrowIfNull(stateGroupsRoot);
        ArgumentNullException.ThrowIfNull(state);

        if (group == null) throw new InvalidOperationException();

        var lastState = group.CurrentState;
        if (lastState == state) return true;

        // Get the transition Storyboard. Even if there are no transitions specified, there might
        // be properties that we're rolling back to their default values.
        var transition = useTransitions ? GetTransition(stateGroupsRoot, group, lastState, state) : null;

        // Generate dynamicTransition Storyboard
        var dynamicTransition = GenerateDynamicTransitionAnimations(stateGroupsRoot, group, state, transition);

        // If the transition is null, then we want to instantly snap. The dynamicTransition will
        // consist of everything that is being moved back to the default state.
        // If the transition.Duration and explicit storyboard duration is zero, then we want both the dynamic 
        // and state Storyboards to happen in the same tick, so we start them at the same time.
        if (transition == null || (transition.GeneratedDuration == DurationZero &&
                                   (transition.Storyboard == null || transition.Storyboard.Duration == DurationZero)))
        {
            // Start new state Storyboard and stop any previously running Storyboards
            if (transition != null && transition.Storyboard != null)
                group.StartNewThenStopOld(stateGroupsRoot, transition.Storyboard, state.Storyboard);
            else
                group.StartNewThenStopOld(stateGroupsRoot, state.Storyboard);

            // Fire both CurrentStateChanging and CurrentStateChanged events
            group.RaiseCurrentStateChanging(stateGroupsRoot, lastState, state, control);
            group.RaiseCurrentStateChanged(stateGroupsRoot, lastState, state, control);
        }
        else
        {
            // In this case, we have an interstitial storyboard of duration > 0 and/or
            // explicit storyboard of duration >0 , so we need 
            // to run them first, and then we'll run the state storyboard.
            // we have to wait for both storyboards to complete before
            // starting the steady state animations.
            transition.DynamicStoryboardCompleted = false;

            // Removing a completed Clock can raise Completed again. A transition
            // completion handler must be one-shot, including on that clock's copy
            // of the timeline handlers, or it starts the state storyboard twice.
            var dynamicCompleted = false;
            EventHandler dynamicTransitionCompleted = null;
            dynamicTransitionCompleted = delegate
            {
                if (dynamicCompleted) return;
                dynamicCompleted = true;
                dynamicTransition.Completed -= dynamicTransitionCompleted;
                transition.DynamicStoryboardCompleted = true;
                if ((transition.Storyboard == null || transition.ExplicitStoryboardCompleted) &&
                    ShouldRunStateStoryboard(control, stateGroupsRoot, state, group))
                {
                    group.StartNewThenStopOld(stateGroupsRoot, state.Storyboard);
                    group.RaiseCurrentStateChanged(stateGroupsRoot, lastState, state, control);
                }
            };
            dynamicTransition.Completed += dynamicTransitionCompleted;

            if (transition.Storyboard != null && transition.ExplicitStoryboardCompleted)
            {
                var explicitCompleted = false;
                EventHandler transitionCompleted = null;
                transitionCompleted = delegate
                {
                    if (explicitCompleted) return;
                    explicitCompleted = true;
                    transition.Storyboard.Completed -= transitionCompleted;
                    transition.ExplicitStoryboardCompleted = true;
                    if (transition.DynamicStoryboardCompleted &&
                        ShouldRunStateStoryboard(control, stateGroupsRoot, state, group))
                    {
                        group.StartNewThenStopOld(stateGroupsRoot, state.Storyboard);
                        group.RaiseCurrentStateChanged(stateGroupsRoot, lastState, state, control);
                    }
                };

                // hook up explicit storyboard's Completed event handler
                transition.ExplicitStoryboardCompleted = false;
                transition.Storyboard.Completed += transitionCompleted;
            }

            // Start transition and dynamicTransition Storyboards
            // Stop any previously running Storyboards
            group.StartNewThenStopOld(stateGroupsRoot, transition.Storyboard, dynamicTransition);

            group.RaiseCurrentStateChanging(stateGroupsRoot, lastState, state, control);
        }

        group.CurrentState = state;

        return true;
    }

    private static bool ShouldRunStateStoryboard(FrameworkElement control, FrameworkElement stateGroupsRoot,
        VisualState state, VisualStateGroup group)
    {
        var controlInTree = true;
        var stateGroupsRootInTree = true;

        // We cannot simply check control.IsLoaded because the control may not be in the visual tree
        // even though IsLoaded is true.  Instead we will check that it can find a PresentationSource
        // which would tell us it's in the visual tree.
        if (control != null)
            // If it's visible then it's in the visual tree, so we don't even have to look for a 
            // PresentationSource
            if (!control.IsVisible)
                controlInTree = PresentationSource.CriticalFromVisual(control) != null;

        if (stateGroupsRoot != null)
            if (!stateGroupsRoot.IsVisible)
                stateGroupsRootInTree = PresentationSource.CriticalFromVisual(stateGroupsRoot) != null;

        return controlInTree && stateGroupsRootInTree && state == group.CurrentState;
    }

    protected void RaiseCurrentStateChanging(VisualStateGroup stateGroup, VisualState oldState, VisualState newState,
        FrameworkElement control, FrameworkElement stateGroupsRoot)
    {
        ArgumentNullException.ThrowIfNull(stateGroup);
        ArgumentNullException.ThrowIfNull(newState);

        if (stateGroupsRoot == null) return; // Ignore if a ControlTemplate hasn't been applied

        stateGroup.RaiseCurrentStateChanging(stateGroupsRoot, oldState, newState, control);
    }

    protected void RaiseCurrentStateChanged(VisualStateGroup stateGroup, VisualState oldState, VisualState newState,
        FrameworkElement control, FrameworkElement stateGroupsRoot)
    {
        ArgumentNullException.ThrowIfNull(stateGroup);
        ArgumentNullException.ThrowIfNull(newState);

        if (stateGroupsRoot == null) return; // Ignore if a ControlTemplate hasn't been applied

        stateGroup.RaiseCurrentStateChanged(stateGroupsRoot, oldState, newState, control);
    }


    private static Storyboard GenerateDynamicTransitionAnimations(FrameworkElement root, VisualStateGroup group,
        VisualState newState, VisualTransition transition)
    {
        IEasingFunction easingFunction = null;
        Storyboard dynamic = new();

        if (transition != null)
        {
            if (transition.GeneratedDuration != DurationZero) dynamic.Duration = transition.GeneratedDuration;

            easingFunction = transition.GeneratedEasingFunction;
        }
        else
        {
            dynamic.Duration = new Duration(TimeSpan.Zero);
        }

        var currentAnimations = FlattenTimelines(group.CurrentStoryboards);
        var transitionAnimations = FlattenTimelines(transition?.Storyboard);
        var newStateAnimations = FlattenTimelines(newState.Storyboard);

        // Remove any animations that the transition already animates.
        // There is no need to create an interstitial animation if one already exists.
        foreach (var pair in transitionAnimations)
        {
            currentAnimations.Remove(pair.Key);
            newStateAnimations.Remove(pair.Key);
        }

        // Generate the "to" animations
        foreach (var pair in newStateAnimations)
        {
            // The new "To" Animation -- the root is passed as a reference point for name
            // lookup.  
            var toAnimation = GenerateToAnimation(root, pair.Value, easingFunction, true);

            // If the animation is of a type that we can't generate transition animations
            // for, GenerateToAnimation will return null, and we should just keep going.
            if (toAnimation != null)
            {
                toAnimation.Duration = dynamic.Duration;
                dynamic.Children.Add(toAnimation);
            }

            // Remove this from the list of current state animations we have to consider next
            currentAnimations.Remove(pair.Key);
        }

        // Generate the "from" animations
        foreach (var pair in currentAnimations)
        {
            var fromAnimation = GenerateFromAnimation(root, pair.Value, easingFunction);
            if (fromAnimation != null)
            {
                fromAnimation.Duration = dynamic.Duration;
                dynamic.Children.Add(fromAnimation);
            }
        }

        return dynamic;
    }

    private static Timeline GenerateFromAnimation(FrameworkElement root, Timeline timeline,
        IEasingFunction easingFunction)
    {
        Timeline result = null;

        if (timeline is ColorAnimation or ColorAnimationUsingKeyFrames)
            result = new ColorAnimation { EasingFunction = easingFunction };
        else if (timeline is DoubleAnimation or DoubleAnimationUsingKeyFrames)
            result = new DoubleAnimation { EasingFunction = easingFunction };
        else if (timeline is PointAnimation or PointAnimationUsingKeyFrames)
            result = new PointAnimation { EasingFunction = easingFunction };

        if (result != null) CopyStoryboardTargetProperties(root, timeline, result);

        // All other animation types are ignored. We will not build transitions for them,
        // but they will end up being executed.
        return result;
    }

    private static Timeline GenerateToAnimation(FrameworkElement root, Timeline timeline,
        IEasingFunction easingFunction, bool isEntering)
    {
        Timeline result = null;

        var targetColor = GetTargetColor(timeline, isEntering);
        if (targetColor.HasValue)
        {
            ColorAnimation ca = new() { To = targetColor, EasingFunction = easingFunction };
            result = ca;
        }

        if (result == null)
        {
            var targetDouble = GetTargetDouble(timeline, isEntering);
            if (targetDouble.HasValue)
            {
                DoubleAnimation da = new() { To = targetDouble, EasingFunction = easingFunction };
                result = da;
            }
        }

        if (result == null)
        {
            var targetPoint = GetTargetPoint(timeline, isEntering);
            if (targetPoint.HasValue)
            {
                PointAnimation pa = new() { To = targetPoint, EasingFunction = easingFunction };
                result = pa;
            }
        }

        if (result != null) CopyStoryboardTargetProperties(root, timeline, result);

        return result;
    }

    private static void CopyStoryboardTargetProperties(FrameworkElement root, Timeline source, Timeline destination)
    {
        if (source != null || destination != null)
        {
            // Target takes priority over TargetName
            var targetName = Storyboard.GetTargetName(source);
            var target = Storyboard.GetTarget(source);
            var path = Storyboard.GetTargetProperty(source);

            if (target == null && !string.IsNullOrEmpty(targetName))
                target = root.FindName(targetName) as DependencyObject;

            if (targetName != null) Storyboard.SetTargetName(destination, targetName);

            if (target != null) Storyboard.SetTarget(destination, target);

            if (path != null) Storyboard.SetTargetProperty(destination, path);
        }
    }

    internal static VisualTransition GetTransition(FrameworkElement element, VisualStateGroup group, VisualState from,
        VisualState to)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(to);

        VisualTransition best = null;
        VisualTransition defaultTransition = null;
        var bestScore = -1;

        var transitions = (IList<VisualTransition>)group.Transitions;
        if (transitions != null)
            foreach (var transition in transitions)
            {
                if (defaultTransition == null && transition.IsDefault)
                {
                    defaultTransition = transition;
                    continue;
                }

                var score = -1;

                var transitionFromState = group.GetState(transition.From);
                var transitionToState = group.GetState(transition.To);

                if (from == transitionFromState)
                    score += 1;
                else if (transitionFromState != null) continue;

                if (to == transitionToState)
                    score += 2;
                else if (transitionToState != null) continue;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = transition;
                }
            }

        return best ?? defaultTransition;
    }


    // These methods are used when generating a transition animation between states.
    // The timeline is the "to" state, and we need to find the To value for the
    // animation we're generating.
    private static Color? GetTargetColor(Timeline timeline, bool isEntering)
    {
        if (timeline is ColorAnimation ca) return ca.From.HasValue ? ca.From : ca.To;

        if (timeline is ColorAnimationUsingKeyFrames cak)
        {
            if (cak.KeyFrames.Count == 0) return null;

            var keyFrame = cak.KeyFrames[isEntering ? 0 : cak.KeyFrames.Count - 1];
            return keyFrame.Value;
        }

        return null;
    }

    private static double? GetTargetDouble(Timeline timeline, bool isEntering)
    {
        if (timeline is DoubleAnimation da) return da.From.HasValue ? da.From : da.To;

        if (timeline is DoubleAnimationUsingKeyFrames dak)
        {
            if (dak.KeyFrames.Count == 0) return null;

            var keyFrame = dak.KeyFrames[isEntering ? 0 : dak.KeyFrames.Count - 1];
            return keyFrame.Value;
        }

        return null;
    }

    private static Point? GetTargetPoint(Timeline timeline, bool isEntering)
    {
        if (timeline is PointAnimation pa) return pa.From.HasValue ? pa.From : pa.To;

        if (timeline is PointAnimationUsingKeyFrames pak)
        {
            if (pak.KeyFrames.Count == 0) return null;

            var keyFrame = pak.KeyFrames[isEntering ? 0 : pak.KeyFrames.Count - 1];
            return keyFrame.Value;
        }

        return null;
    }


    // These methods exist to put extract all animations from a Storyboard, and store them in 
    // a Dictionary keyed on what element:property is being animated. Storyboards can contain
    // Storyboards, hence the "Flatten".
    private static Dictionary<TimelineDataToken, Timeline> FlattenTimelines(Storyboard storyboard)
    {
        Dictionary<TimelineDataToken, Timeline> result = new();

        FlattenTimelines(storyboard, result);

        return result;
    }

    private static Dictionary<TimelineDataToken, Timeline> FlattenTimelines(Collection<Storyboard> storyboards)
    {
        Dictionary<TimelineDataToken, Timeline> result = new();

        for (var index = 0; index < storyboards.Count; ++index) FlattenTimelines(storyboards[index], result);

        return result;
    }

    private static void FlattenTimelines(Storyboard storyboard, Dictionary<TimelineDataToken, Timeline> result)
    {
        if (storyboard == null) return;

        for (var index = 0; index < storyboard.Children.Count; ++index)
        {
            var child = storyboard.Children[index];
            if (child is Storyboard childStoryboard)
                FlattenTimelines(childStoryboard, result);
            else
                result[new TimelineDataToken(child)] = child;
        }
    }

    // specifies a token to uniquely identify a Timeline object
    private struct TimelineDataToken : IEquatable<TimelineDataToken>
    {
        public TimelineDataToken(Timeline timeline)
        {
            _target = Storyboard.GetTarget(timeline);
            _targetName = Storyboard.GetTargetName(timeline);
            _targetProperty = Storyboard.GetTargetProperty(timeline);
        }

        public bool Equals(TimelineDataToken other)
        {
            var targetsEqual = false;
            if (_targetName != null)
                targetsEqual = other._targetName == _targetName;
            else if (_target != null)
                targetsEqual = other._target == _target;
            else
                targetsEqual = other._target == null && other._targetName == null;

            if (targetsEqual &&
                other._targetProperty.Path == _targetProperty.Path &&
                other._targetProperty.PathParameters.Count == _targetProperty.PathParameters.Count)
            {
                var paramsEqual = true;

                for (int i = 0, count = _targetProperty.PathParameters.Count; i < count; i++)
                    if (other._targetProperty.PathParameters[i] != _targetProperty.PathParameters[i])
                    {
                        paramsEqual = false;
                        break;
                    }

                return paramsEqual;
            }

            return false;
        }

        public override int GetHashCode()
        {
            //
            // The below code has some limitations.  We don't handle canonicalizing property paths, so
            // having two paths that target the same object/property can easily get different hash codes.
            //
            // For example the Opacity can be specified either from a string "Opacity" or via the string "(0)"
            // and a parameter Visual.OpacityPropety.  These wont match as far as VSM is concerned.
            //
            var targetHash = _target != null ? _target.GetHashCode() : 0;
            var targetNameHash = _targetName != null ? _targetName.GetHashCode() : 0;
            var targetPropertyHash = _targetProperty != null && _targetProperty.Path != null
                ? _targetProperty.Path.GetHashCode()
                : 0;

            return (_targetName != null ? targetNameHash : targetHash) ^ targetPropertyHash;
        }

        private readonly DependencyObject _target;
        private readonly string _targetName;
        private readonly PropertyPath _targetProperty;
    }
}