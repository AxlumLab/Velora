// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* A Storyboard coordinates a set of actions in a time-dependent manner.  An
*  example usage is to coordinate animation events such as start/stop/pause.
*
*
\***************************************************************************/

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Markup;
using MS.Internal;
using MS.Utility;
// DictionaryEntry
// HybridDictionary
// PropertyDescriptor
// PropertyInfo

// MediaElement
// INameScope
// Helper

// FrugalMap

namespace System.Windows.Media.Animation;

public class Storyboard : ParallelTimeline
{
    public static readonly DependencyProperty TargetProperty;

    public static readonly DependencyProperty TargetNameProperty =
        DependencyProperty.RegisterAttached("TargetName", typeof(string), typeof(Storyboard));

    public static readonly DependencyProperty TargetPropertyProperty =
        DependencyProperty.RegisterAttached("TargetProperty", typeof(PropertyPath), typeof(Storyboard));

    private static readonly UncommonField<HybridDictionary> StoryboardClockTreesField = new();

    private static readonly UncommonField<FrugalMap> ComplexPathCloneField = new();

    static Storyboard()
    {
        PropertyMetadata targetPropertyMetadata = new()
        {
            FreezeValueCallback = TargetFreezeValueCallback
        };

        TargetProperty = DependencyProperty.RegisterAttached("Target", typeof(DependencyObject), typeof(Storyboard),
            targetPropertyMetadata);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new Storyboard();
    }

    // We don't need to override CopyCore since it doesn't do anything, the
    // base class will handle what is necessary.

    public new Storyboard Clone()
    {
        return (Storyboard)base.Clone();
    }

    public static void SetTarget(DependencyObject element, DependencyObject value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TargetProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public static DependencyObject GetTarget(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (DependencyObject)element.GetValue(TargetProperty);
    }

    private static bool TargetFreezeValueCallback(
        DependencyObject d,
        DependencyProperty dp,
        EntryIndex entryIndex,
        PropertyMetadata metadata,
        bool isChecking)
    {
        // We allow the object to which the Target property is attached to be
        // frozen, even though the value of the Target property is not usable
        // from other threads.  Clocks clone & freeze copies of their original
        // timelines because the clocks will not respond to changes to those
        // timelines.
        return true;
    }

    // The static setter/getter methods for the TargetName property is required
    //  for parser support.

    public static void SetTargetName(DependencyObject element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(name);
        element.SetValue(TargetNameProperty, name);
    }

    public static string GetTargetName(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(TargetNameProperty);
    }

    // The static setter/getter methods for the TargetProperty property is required
    //  for parser support.

    public static void SetTargetProperty(DependencyObject element, PropertyPath path)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(path);
        element.SetValue(TargetPropertyProperty, path);
    }

    public static PropertyPath GetTargetProperty(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (PropertyPath)element.GetValue(TargetPropertyProperty);
    }

    internal static DependencyObject ResolveTargetName(
        string targetName,
        INameScope nameScope,
        DependencyObject element)
    {
        object nameScopeUsed = null;
        object namedObject = null;
        DependencyObject targetObject = null;

        if (element is FrameworkElement fe)
        {
            if (nameScope != null)
            {
                namedObject = ((FrameworkTemplate)nameScope).FindName(targetName, fe);
                nameScopeUsed = nameScope;
            }
            else
            {
                namedObject = fe.FindName(targetName);
                nameScopeUsed = fe;
            }
        }
        else if (element is FrameworkContentElement fce)
        {
            Debug.Assert(nameScope == null);
            namedObject = fce.FindName(targetName);
            nameScopeUsed = fce;
        }
        else
        {
            throw new InvalidOperationException(
                SR.Format(SR.Storyboard_NoNameScope, targetName));
        }

        if (namedObject == null)
            throw new InvalidOperationException(
                SR.Format(SR.Storyboard_NameNotFound, targetName, nameScopeUsed.GetType().ToString()));

        targetObject = namedObject as DependencyObject;
        if (targetObject == null)
            throw new InvalidOperationException(SR.Format(SR.Storyboard_TargetNameNotDependencyObject, targetName));

        return targetObject;
    }

    internal static BeginStoryboard ResolveBeginStoryboardName(
        string targetName,
        INameScope nameScope,
        FrameworkElement fe,
        FrameworkContentElement fce)
    {
        object namedObject = null;
        BeginStoryboard beginStoryboard = null;

        if (nameScope != null)
        {
            namedObject = nameScope.FindName(targetName);
            if (namedObject == null)
                throw new InvalidOperationException(
                    SR.Format(SR.Storyboard_NameNotFound, targetName, nameScope.GetType().ToString()));
        }
        else if (fe != null)
        {
            namedObject = fe.FindName(targetName);
            if (namedObject == null)
                throw new InvalidOperationException(
                    SR.Format(SR.Storyboard_NameNotFound, targetName, fe.GetType().ToString()));
        }
        else if (fce != null)
        {
            namedObject = fce.FindName(targetName);
            if (namedObject == null)
                throw new InvalidOperationException(
                    SR.Format(SR.Storyboard_NameNotFound, targetName, fce.GetType().ToString()));
        }
        else
        {
            throw new InvalidOperationException(
                SR.Format(SR.Storyboard_NoNameScope, targetName));
        }

        beginStoryboard = namedObject as BeginStoryboard;

        if (beginStoryboard == null)
            throw new InvalidOperationException(SR.Format(SR.Storyboard_BeginStoryboardNameNotFound, targetName));

        return beginStoryboard;
    }

    private void ClockTreeWalkRecursive(
        Clock currentClock, /* No two calls will have the same currentClock     */
        DependencyObject containingObject, /* Remains the same through all the recursive calls */
        INameScope nameScope, /* Remains the same through all the recursive calls */
        DependencyObject parentObject,
        string parentObjectName,
        PropertyPath parentPropertyPath,
        HandoffBehavior handoffBehavior, /* Remains the same through all the recursive calls */
        HybridDictionary clockMappings,
        long layer /* Remains the same through all the recursive calls */)
    {
        var currentTimeline = currentClock.Timeline;

        var targetObject = parentObject;
        var currentObjectName = parentObjectName;
        var currentPropertyPath = parentPropertyPath;

        // If we have target object/property information, use it instead of the
        //  parent's information.
        var nameString = (string)currentTimeline.GetValue(TargetNameProperty);
        if (nameString != null)
        {
            if (nameScope is Style)
                // We are inside a Style - we don't let people target anything.
                //  They're only allowed to modify the Styled object, which is
                //  already the implicit target.
                throw new InvalidOperationException(SR.Format(SR.Storyboard_TargetNameNotAllowedInStyle, nameString));
            currentObjectName = nameString;
        }

        // The TargetProperty trumps the TargetName property.
        var localTargetObject = (DependencyObject)currentTimeline.GetValue(TargetProperty);
        if (localTargetObject != null)
        {
            targetObject = localTargetObject;
            currentObjectName = null;
        }

        var propertyPath = (PropertyPath)currentTimeline.GetValue(TargetPropertyProperty);
        if (propertyPath != null) currentPropertyPath = propertyPath;

        // Now see if the current clock is an animation clock
        if (currentClock is AnimationClock)
        {
            DependencyProperty targetProperty = null;
            var animationClock = (AnimationClock)currentClock;

            if (targetObject == null)
            {
                // Resolve the target object name.  If no name specified, use the
                //  containing object.
                if (currentObjectName != null)
                {
                    var mentor = Helper.FindMentor(containingObject);

                    targetObject = ResolveTargetName(currentObjectName, nameScope, mentor);
                }
                else
                {
                    // The containing object must be either an FE or FCE.
                    // (Not a Storyboard, as used for "shared clocks" mode.)
                    targetObject = containingObject as FrameworkElement;
                    targetObject ??= containingObject as FrameworkContentElement;

                    if (targetObject == null)
                        // The containing object is not an FE or FCE.
                        throw new InvalidOperationException(SR.Format(SR.Storyboard_NoTarget,
                            currentTimeline.GetType().ToString()));
                }
            }

            // See if we have a property name to use.
            if (currentPropertyPath == null)
                throw new InvalidOperationException(SR.Format(SR.Storyboard_TargetPropertyRequired,
                    currentTimeline.GetType().ToString()));

            // A property name can be a straightforward property name (like "Angle")
            // but may be a more complex multi-step property path.  The two cases
            // are handled differently.
            using (currentPropertyPath.SetContext(targetObject))
            {
                if (currentPropertyPath.Length < 1)
                    throw new InvalidOperationException(SR.Storyboard_PropertyPathEmpty);

                VerifyPathIsAnimatable(currentPropertyPath);

                if (currentPropertyPath.Length == 1)
                {
                    // We have a simple single-step property.
                    targetProperty = currentPropertyPath.GetAccessor(0) as DependencyProperty;

                    if (targetProperty == null)
                        // Unfortunately it's not a DependencyProperty.
                        throw new InvalidOperationException(SR.Format(
                            SR.Storyboard_PropertyPathMustPointToDependencyProperty, currentPropertyPath.Path));

                    VerifyAnimationIsValid(targetProperty, animationClock);

                    ObjectPropertyPair animatedTarget = new(targetObject, targetProperty);
                    UpdateMappings(clockMappings, animatedTarget, animationClock);
                }
                else // path.Length > 1
                {
                    // This is a multi-step property path that requires more extensive
                    //  setup.
                    ProcessComplexPath(clockMappings, targetObject, currentPropertyPath, animationClock,
                        handoffBehavior, layer);
                }
            }
        }
        else if (currentClock is MediaClock) // Not an animation clock - maybe a media clock?
        {
            // Yes it's a media clock.  Try to find the corresponding object and
            //  apply the clock to that object.
            ApplyMediaClock(nameScope, containingObject, targetObject, currentObjectName, (MediaClock)currentClock);
        }
        else
        {
            // None of the types we recognize as leaf node clock types -
            //  recursively process child clocks.

            if (currentClock is ClockGroup currentClockGroup)
            {
                var childrenClocks = currentClockGroup.Children;

                for (var i = 0; i < childrenClocks.Count; i++)
                    ClockTreeWalkRecursive(
                        childrenClocks[i],
                        containingObject,
                        nameScope,
                        targetObject,
                        currentObjectName,
                        currentPropertyPath,
                        handoffBehavior,
                        clockMappings,
                        layer);
            }
        }
    }

    private static void ApplyMediaClock(INameScope nameScope, DependencyObject containingObject,
        DependencyObject currentObject, string currentObjectName, MediaClock mediaClock)
    {
        MediaElement targetMediaElement = null;

        if (currentObjectName != null)
        {
            // Find the object named as the current target name.
            var mentor = Helper.FindMentor(containingObject);
            targetMediaElement = ResolveTargetName(currentObjectName, nameScope, mentor) as MediaElement;

            if (targetMediaElement == null)
                throw new InvalidOperationException(SR.Format(SR.Storyboard_MediaElementNotFound, currentObjectName));
        }
        else if (currentObject != null)
        {
            targetMediaElement = currentObject as MediaElement;
        }
        else
        {
            targetMediaElement = containingObject as MediaElement;
        }

        if (targetMediaElement == null) throw new InvalidOperationException(SR.Storyboard_MediaElementRequired);

        targetMediaElement.Clock = mediaClock;
    }


    private static void UpdateMappings(
        HybridDictionary clockMappings,
        ObjectPropertyPair mappingKey,
        AnimationClock animationClock)
    {
        var mappedObject = clockMappings[mappingKey];

        Debug.Assert(mappedObject is null or AnimationClock or List<AnimationClock>,
            $"Internal error - clockMappings table contains an unexpected object {(mappedObject == null ? "" : mappedObject.GetType().ToString())}");

        if (mappedObject == null)
        {
            // No clock currently in storage, put this clock in that slot.
            clockMappings[mappingKey] = animationClock;
        }
        else if (mappedObject is AnimationClock)
        {
            // One clock currently in storage, up-convert to list and replace in slot.
            List<AnimationClock> clockList = new();

            clockList.Add((AnimationClock)mappedObject);
            clockList.Add(animationClock);

            clockMappings[mappingKey] = clockList;
        }
        else // mappedObject is List<AnimationClock>
        {
            // Add to existing list in storage.
            var clockList = (List<AnimationClock>)mappedObject;

            clockList.Add(animationClock);
        }
    }

    private static void ApplyAnimationClocks(HybridDictionary clockMappings, HandoffBehavior handoffBehavior,
        long layer)
    {
        foreach (DictionaryEntry entry in clockMappings)
        {
            var key = (ObjectPropertyPair)entry.Key;
            var value = entry.Value;
            List<AnimationClock> clockList;

            Debug.Assert(value is AnimationClock or List<AnimationClock>,
                $"Internal error - clockMappings table contains unexpected object of type{value.GetType()}");

            if (value is AnimationClock)
            {
                clockList = new List<AnimationClock>(1);
                clockList.Add((AnimationClock)value);
            }
            else // if( value is List<AnimationClock> )
            {
                clockList = (List<AnimationClock>)value;
            }

            AnimationStorage.ApplyAnimationClocksToLayer(
                key.DependencyObject,
                key.DependencyProperty,
                clockList,
                handoffBehavior,
                layer);
        }
    }


    // The rules currently in effect:
    // * The last object in the path must be a DependencyObject
    // * The last property (on that last object) must be a DependencyProperty
    // * Any of these objects may be Freezable objects.  There are two cases for
    //   this.
    //   1) The value of the first property is Frozen.  We might be able to
    //      handle this via the cloning mechanism, so we don't check Frozen-ness
    //      if we see the first property is Frozen.  Whether the cloning
    //      mechanism can be used is verified elsewhere.
    //   2) The value of the first property is not Frozen, or is not a Freezable
    //      at all.  In this case, the cloning code path does not apply, and
    //      thus we must not have any immutable Freezable objects any further
    //      down the line.

    // Another rule not enforced here:
    // * If cloning is required, the first property value must be a Freezable,
    //   which knows how to clone itself.  However, this is only needed in
    //   cases of complex property paths and is checked elsewhere.

    // Things we don't care about:
    // * Whether or not any of the intermediate objects are DependencyObject or
    //   not - this is supposed to work no matter the object type.
    // * Whether or not any of the intermediate properties are DP or not - this
    //   is supposed to work whether it's a CLR property or DependencyProperty.
    // * Whether or not any of the intermediate properties are animatable or not.
    //   Even though they are changing, we're not attaching an animation to clock
    //   to those properties specifically.
    // * By the same token, we don't care if any of them are marked Read-Only.

    // Note that this means: If the intention is to make something fixed, it is
    //  not sufficient to mark an intermediate property read-only and
    //  not-animatable.  In fact, in the current design, it is impossible to
    //  be 100% sure that something will stay put.
    internal static void VerifyPathIsAnimatable(PropertyPath path)
    {
        object intermediateObject = null;
        object intermediateProperty = null; // Might be DependencyProperty, PropertyInfo, or PropertyDescriptor
        var checkingFrozenState = true;
        Freezable intermediateFreezable = null;

        for (var i = 0; i < path.Length; i++)
        {
            intermediateObject = path.GetItem(i);
            intermediateProperty = path.GetAccessor(i);

            if (intermediateObject == null)
            {
                Debug.Assert(i > 0, "The caller should not have set the PropertyPath context to a null object.");
                throw new InvalidOperationException(SR.Format(SR.Storyboard_PropertyPathObjectNotFound,
                    AccessorName(path, i - 1), path.Path));
            }

            if (intermediateProperty == null)
                // Would love to throw error with the name of the property we couldn't find,
                //  but that information is not exposed from the PropertyPath class.
                throw new InvalidOperationException(SR.Format(SR.Storyboard_PropertyPathPropertyNotFound, path.Path));

            // If the first property value is an immutable Freezable, then turn
            //  off the Frozen state checking - let's hope we can use the cloning
            //  mechanism for that case.
            // Index of zero is the path context object itself, one (that we're
            //  checking here) is the value of the first property.
            // Example: Property path "Background.Opacity" as applied to Button.
            //  Object 0 is the Button, object 1 is the brush.
            if (i == 1)
            {
                intermediateFreezable = intermediateObject as Freezable;
                if (intermediateFreezable != null && intermediateFreezable.IsFrozen) checkingFrozenState = false;
            }
            // Freezable objects (other than the one returned as the value of
            //  the first property) must not be frozen if the first one isn't.
            else if (checkingFrozenState)
            {
                intermediateFreezable = intermediateObject as Freezable;
                if (intermediateFreezable != null && intermediateFreezable.IsFrozen)
                {
                    if (i > 0)
                        throw new InvalidOperationException(SR.Format(SR.Storyboard_PropertyPathFrozenCheckFailed,
                            AccessorName(path, i - 1), path.Path, intermediateFreezable.GetType().ToString()));

                    // i == 0 means the targeted object itself is a frozen Freezable.
                    //  This need a different error message.
                    throw new InvalidOperationException(SR.Format(SR.Storyboard_ImmutableTargetNotSupported,
                        path.Path));
                }
            }

            // The last object + property pairing (the one we're actually going
            //  to stick the clock on) has further requirements.
            if (i == path.Length - 1)
            {
                if (intermediateObject is not DependencyObject intermediateDO)
                {
                    Debug.Assert(i > 0,
                        "The caller should not have set the PropertyPath context to a non DependencyObject.");
                    throw new InvalidOperationException(SR.Format(SR.Storyboard_PropertyPathMustPointToDependencyObject,
                        AccessorName(path, i - 1), path.Path));
                }

                if (intermediateProperty is not DependencyProperty intermediateDP)
                    throw new InvalidOperationException(
                        SR.Format(SR.Storyboard_PropertyPathMustPointToDependencyProperty, path.Path));

                if (checkingFrozenState && intermediateDO.IsSealed)
                    throw new InvalidOperationException(SR.Format(SR.Storyboard_PropertyPathSealedCheckFailed,
                        intermediateDP.Name, path.Path, intermediateDO));

                if (!AnimationStorage.IsPropertyAnimatable(intermediateDO, intermediateDP))
                    throw new InvalidOperationException(SR.Format(
                        SR.Storyboard_PropertyPathIncludesNonAnimatableProperty, path.Path, intermediateDP.Name));
            }
        }
    }

    private static string AccessorName(PropertyPath path, int index)
    {
        var propertyAccessor = path.GetAccessor(index);

        if (propertyAccessor is DependencyProperty) return ((DependencyProperty)propertyAccessor).Name;

        if (propertyAccessor is PropertyInfo) return ((PropertyInfo)propertyAccessor).Name;

        if (propertyAccessor is PropertyDescriptor) return ((PropertyDescriptor)propertyAccessor).Name;

        return "[Unknown]";
    }

    private static void VerifyAnimationIsValid(DependencyProperty targetProperty, AnimationClock animationClock)
    {
        if (!AnimationStorage.IsAnimationClockValid(targetProperty, animationClock))
            throw new InvalidOperationException(SR.Format(SR.Storyboard_AnimationMismatch,
                animationClock.Timeline.GetType(), targetProperty.Name, targetProperty.PropertyType));
    }

    private void ProcessComplexPath(HybridDictionary clockMappings, DependencyObject targetObject,
        PropertyPath path, AnimationClock animationClock, HandoffBehavior handoffBehavior, long layer)
    {
        Debug.Assert(path.Length > 1, "This method shouldn't even be called for a simple property path.");

        // For complex paths, the target object/property differs from the actual
        //  animated object/property.
        //
        // Example:
        //  TargetName="Rect1" TargetProperty="(Rectangle.LayoutTransform).(RotateTransform.Angle)"
        //
        // The target object is a Rectangle.
        // The target property is LayoutTransform.
        // The animated object is a RotateTransform
        // The animated property is Angle.

        // Currently unsolved problem: If the LayoutTransform is not a RotateTransform,
        //  we have no way of knowing.  We'll merrily set up to animate the Angle
        //  property as an attached property, not knowing that the value will be
        //  completely ignored.

        var targetProperty = path.GetAccessor(0) as DependencyProperty;

        // Two different ways to deal with property paths.  If the target is
        //  on a frozen Freezable, we'll have to make a clone of the value and
        //  attach the animation on the clone instead.
        // For all other objects, we attach the animation clock directly on the
        //  specified animating object and property.
        var targetPropertyValue = targetObject.GetValue(targetProperty);

        if (path.LastItem is not DependencyObject animatedObject ||
            path.LastAccessor is not DependencyProperty animatedProperty ||
            targetProperty == null)
            throw new InvalidOperationException(SR.Format(SR.Storyboard_PropertyPathUnresolved, path.Path));

        VerifyAnimationIsValid(animatedProperty, animationClock);

        if (PropertyCloningRequired(targetPropertyValue))
        {
            // Verify that property paths are supported for the specified
            //  object and property.  If the property value query (usually in
            //  GetValueCore) doesn't call into Storyboard code, then none of this
            //  will have any effect.  (Silently do nothing.)
            // Throwing here is for user's sake to alert that nothing will happen.
            VerifyComplexPathSupport(targetObject);

            // We need to clone the value of the target, and from here onwards
            //  try to pretend that it is the actual value.
            Debug.Assert(targetPropertyValue is Freezable,
                "We shouldn't be trying to clone a type we don't understand.  PropertyCloningRequired() has improperly flagged the current value as 'need to clone'.");

            // To enable animations on frozen Freezable objects, complex
            //  path processing is done on a clone of the value.
            var clone = ((Freezable)targetPropertyValue).Clone();
            SetComplexPathClone(targetObject, targetProperty, targetPropertyValue, clone);

            // Promote the clone to the EffectiveValues cache
            targetObject.InvalidateProperty(targetProperty);

            // We're supposed to have the animatable clone in place by now.  But if
            //  things went sour for whatever reason, halt the app instead of corrupting
            //  the frozen object.
            if (targetObject.GetValue(targetProperty) != clone)
                throw new InvalidOperationException(SR.Format(SR.Storyboard_ImmutableTargetNotSupported, path.Path));

            // Now that we have a clone, update the animatedObject and animatedProperty
            //  with references to those on the clone.
            using (path.SetContext(targetObject))
            {
                animatedObject = path.LastItem as DependencyObject;
                animatedProperty = path.LastAccessor as DependencyProperty;
            }

            // And set up to listen to changes on this clone.
            ChangeListener.ListenToChangesOnFreezable(
                targetObject, clone, targetProperty, (Freezable)targetPropertyValue);
        }

        // Apply animation clock on the animated object/animated property.
        ObjectPropertyPair directApplyTarget = new(animatedObject, animatedProperty);
        UpdateMappings(clockMappings, directApplyTarget, animationClock);
    }

    private bool PropertyCloningRequired(object targetPropertyValue)
    {
        bool cloningRequired;

        if (targetPropertyValue is Freezable)
        {
            if (((Freezable)targetPropertyValue).IsFrozen)
                // The target property value is a Freezable, and is frozen.
                //  we will need to clone in order to use a complex property path.
                cloningRequired = true;
            else
                // The target property value is a Freezable, and is not frozen.
                //  We can apply the animation clocks directly.
                cloningRequired = false;
        }
        else
        {
            // We have no idea what this might be and can't tell if we need to
            //  clone it.  But even if we do, we don't know how, so we won't.
            cloningRequired = false;
        }

        return cloningRequired;
    }

    private void VerifyComplexPathSupport(DependencyObject targetObject)
    {
        if (targetObject is FrameworkElement)
            // FrameworkElement and derived types are supported.
            return;

        if (targetObject is FrameworkContentElement)
            // FrameworkContentElement and derived types are supported.
            return;

        // ... and anything else that knows to call into Storyboard.GetComplexPathValue.

        // Otherwise - throw.
        throw new InvalidOperationException(SR.Format(SR.Storyboard_ComplexPathNotSupported,
            targetObject.GetType().ToString()));
    }

    internal static void GetComplexPathValue(
        DependencyObject targetObject,
        DependencyProperty targetProperty,
        ref EffectiveValueEntry entry,
        PropertyMetadata metadata)
    {
        var cacheEntry = GetComplexPathClone(targetObject, targetProperty);

        if (cacheEntry != null)
        {
            var baseValue = entry.Value;
            if (baseValue == DependencyProperty.UnsetValue)
            {
                // If the incoming baseValue is DependencyProperty.UnsetValue, that
                // means the current property value is the default value.  Either
                // the cacheEntry.Clone was a clone of a default value (and should be
                // returned to the caller) or someone called ClearValue() (and
                // cacheEntry.Clone should be cleared accordingly).
                // To distinguish these cases we must check the cached source
                // against the default value.
                //
                // We don't have to handle the ClearValue case in this clause;
                // the comparison with the cached source to the base value
                // will fail in that case (since the cached source won't be UnsetValue)
                // and we'll clear out the cache.

                Debug.Assert(cacheEntry.Source != DependencyProperty.UnsetValue,
                    "Storyboard complex path\u2019s clone cache should never contain DependencyProperty.UnsetValue.  Either something went wrong in Storyboard.ProcessComplexPath() or somebody else is messing with the Storyboard clone cache.");

                if (cacheEntry.Source == metadata.GetDefaultValue(targetObject, targetProperty))
                {
                    //  The cacheEntry.Clone is the clone of the default value.  In normal
                    //  non-Storyboard code paths, BaseValueSourceInternal is Unknown for default
                    //  values at this time, so we need to switch it over explicitly.
                    //
                    //  And to prevent DependencyObject.UpdateEffectiveValue from misconstruing this
                    //  as an unaltered default value (which would result in UEV thinking no change
                    //  in value occurred and discarding this new value), we will go ahead and set the 
                    //  animated value modifier on this value entry. (jeffbog:  B#1616678  5/19/2006)
                    //
                    //  In all other cases, valueSource should have the correct
                    //  valueSource corresponding to the object we cloned from,
                    //  so we don't need to do anything.

                    entry.BaseValueSourceInternal = BaseValueSourceInternal.Default;
                    entry.SetAnimatedValue(cacheEntry.Clone, DependencyProperty.UnsetValue);
                    return;
                }
            }

            // If the incoming baseValue is a deferred object, we need to get the
            //  real value to make a valid comparison against the cache entry source.
            if (baseValue is DeferredReference deferredBaseValue)
            {
                baseValue = deferredBaseValue.GetValue(entry.BaseValueSourceInternal);
                entry.Value = baseValue;
            }

            // If the incoming baseValue is different from the original source object that
            // we cloned and cached then we need to invalidate this cache. Otherwise we use
            // the value in the cache as is.
            if (cacheEntry.Source == baseValue)
                CloneEffectiveValue(ref entry, cacheEntry);
            else
                // Setting to DependencyProperty.UnsetValue is how FrugalMap does delete.
                SetComplexPathClone(
                    targetObject,
                    targetProperty,
                    DependencyProperty.UnsetValue,
                    DependencyProperty.UnsetValue);
        }
    }

    private static void CloneEffectiveValue(ref EffectiveValueEntry entry, CloneCacheEntry cacheEntry)
    {
        var clonedValue = cacheEntry.Clone;
        /*
                if (!entry.IsExpression)
                {
                    if (entry.LocalValue != clonedValue)
                    {
                        entry.Value = clonedValue;
                    }
                }
                else
                {
                    ModifiedValue modifiedValue = entry.ModifiedValue;
                    if (modifiedValue.ExpressionValue != clonedValue)
                    {
                        modifiedValue.ExpressionValue = clonedValue;
                    }
                }
        */
        if (!entry.IsExpression)
            entry.Value = clonedValue;
        else
            entry.ModifiedValue.ExpressionValue = clonedValue;
    }

    public void Begin(FrameworkElement containingObject)
    {
        Begin(containingObject, HandoffBehavior.SnapshotAndReplace, false);
    }

    public void Begin(FrameworkElement containingObject, HandoffBehavior handoffBehavior)
    {
        Begin(containingObject, handoffBehavior, false);
    }

    public void Begin(FrameworkElement containingObject, bool isControllable)
    {
        Begin(containingObject, HandoffBehavior.SnapshotAndReplace, isControllable);
    }

    public void Begin(FrameworkElement containingObject, HandoffBehavior handoffBehavior, bool isControllable)
    {
        BeginCommon(containingObject, null, handoffBehavior, isControllable, Layers.Code);
    }

    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate)
    {
        Begin(containingObject, frameworkTemplate, HandoffBehavior.SnapshotAndReplace, false);
    }

    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate,
        HandoffBehavior handoffBehavior)
    {
        Begin(containingObject, frameworkTemplate, handoffBehavior, false);
    }

    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate, bool isControllable)
    {
        Begin(containingObject, frameworkTemplate, HandoffBehavior.SnapshotAndReplace, isControllable);
    }

    public void Begin(FrameworkElement containingObject, FrameworkTemplate frameworkTemplate,
        HandoffBehavior handoffBehavior, bool isControllable)
    {
        BeginCommon(containingObject, frameworkTemplate, handoffBehavior, isControllable, Layers.Code);
    }

    /*  This is the ContentControl+DataTemplate counterpert to Control+ControlTemplate above, need test signoff before enabling.
        public void Begin( ContentControl contentControl, DataTemplate dataTemplate )
        {
            Begin( contentControl, dataTemplate, HandoffBehavior.SnapshotAndReplace, false );
        }

        public void Begin( ContentControl contentControl, DataTemplate dataTemplate, HandoffBehavior handoffBehavior )
        {
            Begin( contentControl, dataTemplate, handoffBehavior, false );
        }

        public void Begin( ContentControl contentControl, DataTemplate dataTemplate, bool isControllable )
        {
            Begin( contentControl, dataTemplate, HandoffBehavior.SnapshotAndReplace, isControllable );
        }

        public void Begin( ContentControl contentControl, DataTemplate dataTemplate, HandoffBehavior handoffBehavior, bool isControllable )
        {
            BeginCommon( contentControl, dataTemplate, handoffBehavior, isControllable, Storyboard.Layers.Code );
        }
    */
    public void Begin(FrameworkContentElement containingObject)
    {
        Begin(containingObject, HandoffBehavior.SnapshotAndReplace, false);
    }

    public void Begin(FrameworkContentElement containingObject, HandoffBehavior handoffBehavior)
    {
        Begin(containingObject, handoffBehavior, false);
    }

    public void Begin(FrameworkContentElement containingObject, bool isControllable)
    {
        Begin(containingObject, HandoffBehavior.SnapshotAndReplace, isControllable);
    }

    public void Begin(FrameworkContentElement containingObject, HandoffBehavior handoffBehavior, bool isControllable)
    {
        BeginCommon(containingObject, null, handoffBehavior, isControllable, Layers.Code);
    }

    public void Begin()
    {
        DependencyObject containingObject = this; // Helper.FindMentor(this);
        INameScope nameScope = null;
        var handoffBehavior = HandoffBehavior.SnapshotAndReplace;
        var isControllable = true;
        var layer = Layers.Code;

        BeginCommon(containingObject, nameScope, handoffBehavior, isControllable, layer);
    }

    internal void BeginCommon(DependencyObject containingObject, INameScope nameScope,
        HandoffBehavior handoffBehavior, bool isControllable, long layer)
    {
        ArgumentNullException.ThrowIfNull(containingObject);

        if (!HandoffBehaviorEnum.IsDefined(handoffBehavior))
            throw new ArgumentException(SR.Storyboard_UnrecognizedHandoffBehavior);

        if (BeginTime == null)
            // a null BeginTime means to not allocate or start the clock
            return;

        // It's not possible to begin when there is no TimeManager.  This condition
        //  is known to occur during app shutdown.  Since an app being shut down
        //  won't care about its Storyboards, we silently exit.
        // If we don't exit here, we'll need to catch and handle the "no time
        //  manager" exception implemented for bug #1247862
        if (MediaContext.CurrentMediaContext.TimeManager == null) return;


        if (TraceAnimation.IsEnabled)
            TraceAnimation.TraceActivityItem(
                TraceAnimation.StoryboardBegin,
                this,
                Name,
                containingObject,
                nameScope);


        // This table maps an [object,property] key pair to one or more clocks.
        // If we have knowledge of whether this Storyboard was changed between multiple
        //  Begin(), we can cache this.  But we don't know, so we don't cache.
        HybridDictionary simplePathClockMappings = new();

        // Create (and Begin) a clock tree corresponding to this Storyboard timeline tree
        var storyboardClockTree = CreateClock(isControllable);

        // We now have one or more clocks that are created from this storyboard.
        //  However, the individual clocks are not necessarily intended for
        //  the containing object so we need to do a tree walk and sort out
        //  which clocks go on which objects and their properties.
        ClockTreeWalkRecursive(
            storyboardClockTree,
            containingObject,
            nameScope,
            null, /* target object */
            null, /* target object name */
            null, /* target property path */
            handoffBehavior,
            simplePathClockMappings,
            layer);

        // Apply the storyboard's animation clocks we found in the tree walk
        ApplyAnimationClocks(simplePathClockMappings, handoffBehavior, layer);

        if (isControllable)
            // Save a reference to this clock tree on the containingObject.  We
            //  need it there in order to control this clock tree later.
            SetStoryboardClock(containingObject, storyboardClockTree);
    }


    public double? GetCurrentGlobalSpeed(FrameworkElement containingObject)
    {
        return GetCurrentGlobalSpeedImpl(containingObject);
    }


    public double? GetCurrentGlobalSpeed(FrameworkContentElement containingObject)
    {
        return GetCurrentGlobalSpeedImpl(containingObject);
    }

    public double GetCurrentGlobalSpeed()
    {
        var currentGlobalSpeed = GetCurrentGlobalSpeedImpl(this);

        if (currentGlobalSpeed.HasValue) return currentGlobalSpeed.Value;

        return default;
    }

    private double? GetCurrentGlobalSpeedImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject);

        if (clock != null) return clock.CurrentGlobalSpeed;

        return null;
    }

    public int? GetCurrentIteration(FrameworkElement containingObject)
    {
        return GetCurrentIterationImpl(containingObject);
    }


    public int? GetCurrentIteration(FrameworkContentElement containingObject)
    {
        return GetCurrentIterationImpl(containingObject);
    }

    public int GetCurrentIteration()
    {
        var currentIteration = GetCurrentIterationImpl(this);

        if (currentIteration.HasValue) return currentIteration.Value;

        return default;
    }

    private int? GetCurrentIterationImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject);

        if (clock != null) return clock.CurrentIteration;

        return null;
    }

    public double? GetCurrentProgress(FrameworkElement containingObject)
    {
        return GetCurrentProgressImpl(containingObject);
    }

    public double? GetCurrentProgress(FrameworkContentElement containingObject)
    {
        return GetCurrentProgressImpl(containingObject);
    }

    public double GetCurrentProgress()
    {
        var currentProgress = GetCurrentProgressImpl(this);

        if (currentProgress.HasValue) return currentProgress.Value;

        return default;
    }

    private double? GetCurrentProgressImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject);

        if (clock != null) return clock.CurrentProgress;

        return null;
    }

    public ClockState GetCurrentState(FrameworkElement containingObject)
    {
        return GetCurrentStateImpl(containingObject);
    }

    public ClockState GetCurrentState(FrameworkContentElement containingObject)
    {
        return GetCurrentStateImpl(containingObject);
    }

    public ClockState GetCurrentState()
    {
        return GetCurrentStateImpl(this);
    }

    private ClockState GetCurrentStateImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject);

        if (clock != null) return clock.CurrentState;

        return ClockState.Stopped; // Not default(ClockState)...
    }

    public TimeSpan? GetCurrentTime(FrameworkElement containingObject)
    {
        return GetCurrentTimeImpl(containingObject);
    }


    public TimeSpan? GetCurrentTime(FrameworkContentElement containingObject)
    {
        return GetCurrentTimeImpl(containingObject);
    }

    public TimeSpan GetCurrentTime()
    {
        var currentTime = GetCurrentTimeImpl(this);

        if (currentTime.HasValue) return currentTime.Value;

        return default;
    }

    private TimeSpan? GetCurrentTimeImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject);

        if (clock != null) return clock.CurrentTime;

        return null;
    }

    public bool GetIsPaused(FrameworkElement containingObject)
    {
        return GetIsPausedImpl(containingObject);
    }


    public bool GetIsPaused(FrameworkContentElement containingObject)
    {
        return GetIsPausedImpl(containingObject);
    }

    public bool GetIsPaused()
    {
        return GetIsPausedImpl(this);
    }

    private bool GetIsPausedImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject);

        if (clock != null) return clock.IsPaused;

        // A clock that has been disposed is not in a paused state.
        return false;
    }

    public void Pause(FrameworkElement containingObject)
    {
        PauseImpl(containingObject);
    }

    public void Pause(FrameworkContentElement containingObject)
    {
        PauseImpl(containingObject);
    }

    public void Pause()
    {
        PauseImpl(this);
    }

    private void PauseImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.Pause);

        clock?.Controller.Pause();

        if (TraceAnimation.IsEnabled)
            TraceAnimation.TraceActivityItem(
                TraceAnimation.StoryboardPause,
                this,
                Name,
                this);
    }

    public void Remove(FrameworkElement containingObject)
    {
        RemoveImpl(containingObject);
    }

    public void Remove(FrameworkContentElement containingObject)
    {
        RemoveImpl(containingObject);
    }

    public void Remove()
    {
        RemoveImpl(this);
    }

    private void RemoveImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.Remove);

        if (clock != null)
        {
            clock.Controller.Remove();
            var clocks = StoryboardClockTreesField.GetValue(containingObject);
            clocks?.Remove(this);
        }

        if (TraceAnimation.IsEnabled)
            TraceAnimation.TraceActivityItem(
                TraceAnimation.StoryboardRemove,
                this,
                Name,
                containingObject);
    }

    public void Resume(FrameworkElement containingObject)
    {
        ResumeImpl(containingObject);
    }

    public void Resume(FrameworkContentElement containingObject)
    {
        ResumeImpl(containingObject);
    }

    public void Resume()
    {
        ResumeImpl(this);
    }

    private void ResumeImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.Resume);

        clock?.Controller.Resume();

        if (TraceAnimation.IsEnabled)
            TraceAnimation.TraceActivityItem(
                TraceAnimation.StoryboardResume,
                this,
                Name,
                containingObject);
    }

    public void Seek(FrameworkElement containingObject, TimeSpan offset, TimeSeekOrigin origin)
    {
        SeekImpl(containingObject, offset, origin);
    }

    public void Seek(FrameworkContentElement containingObject, TimeSpan offset, TimeSeekOrigin origin)
    {
        SeekImpl(containingObject, offset, origin);
    }

    public void Seek(TimeSpan offset, TimeSeekOrigin origin)
    {
        SeekImpl(this, offset, origin);
    }

    public void Seek(TimeSpan offset)
    {
        SeekImpl(this, offset, TimeSeekOrigin.BeginTime);
    }

    private void SeekImpl(DependencyObject containingObject, TimeSpan offset, TimeSeekOrigin origin)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.Seek);

        // Seek is a public API as well, so its parameters should get validated there.
        clock?.Controller.Seek(offset, origin);
    }

    public void SeekAlignedToLastTick(FrameworkElement containingObject, TimeSpan offset, TimeSeekOrigin origin)
    {
        SeekAlignedToLastTickImpl(containingObject, offset, origin);
    }

    public void SeekAlignedToLastTick(FrameworkContentElement containingObject, TimeSpan offset, TimeSeekOrigin origin)
    {
        SeekAlignedToLastTickImpl(containingObject, offset, origin);
    }

    public void SeekAlignedToLastTick(TimeSpan offset, TimeSeekOrigin origin)
    {
        SeekAlignedToLastTickImpl(this, offset, origin);
    }

    public void SeekAlignedToLastTick(TimeSpan offset)
    {
        SeekAlignedToLastTickImpl(this, offset, TimeSeekOrigin.BeginTime);
    }

    private void SeekAlignedToLastTickImpl(DependencyObject containingObject, TimeSpan offset, TimeSeekOrigin origin)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.SeekAlignedToLastTick);

        // SeekAlignedToLastTick is a public API as well, so its parameters should get validated there.
        clock?.Controller.SeekAlignedToLastTick(offset, origin);
    }

    public void SetSpeedRatio(FrameworkElement containingObject, double speedRatio)
    {
        SetSpeedRatioImpl(containingObject, speedRatio);
    }

    public void SetSpeedRatio(FrameworkContentElement containingObject, double speedRatio)
    {
        SetSpeedRatioImpl(containingObject, speedRatio);
    }

    public void SetSpeedRatio(double speedRatio)
    {
        SetSpeedRatioImpl(this, speedRatio);
    }

    private void SetSpeedRatioImpl(DependencyObject containingObject, double speedRatio)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.SetSpeedRatio);

        clock?.Controller.SpeedRatio = speedRatio;
    }

    public void SkipToFill(FrameworkElement containingObject)
    {
        SkipToFillImpl(containingObject);
    }

    public void SkipToFill(FrameworkContentElement containingObject)
    {
        SkipToFillImpl(containingObject);
    }

    public void SkipToFill()
    {
        SkipToFillImpl(this);
    }

    private void SkipToFillImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.SkipToFill);

        clock?.Controller.SkipToFill();
    }

    public void Stop(FrameworkElement containingObject)
    {
        StopImpl(containingObject);
    }

    public void Stop(FrameworkContentElement containingObject)
    {
        StopImpl(containingObject);
    }

    public void Stop()
    {
        StopImpl(this);
    }

    private void StopImpl(DependencyObject containingObject)
    {
        var clock = GetStoryboardClock(containingObject, false, InteractiveOperation.Stop);

        clock?.Controller.Stop();

        if (TraceAnimation.IsEnabled)
            TraceAnimation.TraceActivityItem(
                TraceAnimation.StoryboardStop,
                this,
                Name,
                containingObject);
    }

    private Clock GetStoryboardClock(DependencyObject o)
    {
        return GetStoryboardClock(o, true, InteractiveOperation.Unknown);
    }

    private Clock GetStoryboardClock(DependencyObject o, bool throwIfNull, InteractiveOperation operation)
    {
        Clock clock = null;
        WeakReference clockReference = null;

        var clocks = StoryboardClockTreesField.GetValue(o);

        if (clocks != null) clockReference = clocks[this] as WeakReference;

        if (clockReference == null)
        {
            if (throwIfNull)
                // This exception indicates that the storyboard has never been applied.
                // We check the weak reference because the only way it can be null
                // is if it had never been put in the dictionary.
                throw new InvalidOperationException(SR.Storyboard_NeverApplied);

            if (TraceAnimation.IsEnabledOverride)
                TraceAnimation.Trace(
                    TraceEventType.Warning,
                    TraceAnimation.StoryboardNotApplied,
                    operation,
                    this,
                    o);
        }


        if (clockReference != null) clock = clockReference.Target as Clock;
        // At this point the clock may have been garbage collected.
        // We may have a null clock even though this Storyboard had
        // been applied to the given DependencyObject. One way this
        // can happen is if another Storyboard Begins an animation
        // on that same DO / DP pair with SnapshotAndReplace semantics.
        // In that case AnimationStorage will toss out the old clock.
        return clock;
    }


    private void SetStoryboardClock(DependencyObject o, Clock clock)
    {
        var clocks = StoryboardClockTreesField.GetValue(o);

        if (clocks == null)
        {
            clocks = new HybridDictionary();
            StoryboardClockTreesField.SetValue(o, clocks);
        }

        clocks[this] = new WeakReference(clock);
    }

    private static CloneCacheEntry GetComplexPathClone(DependencyObject o, DependencyProperty dp)
    {
        var clonesMap = ComplexPathCloneField.GetValue(o);

        // FrugalMap is a struct, so no need to check against null.
        // when there is no clones field on this object we will get a FrugalMap with no elements.
        var value = clonesMap[dp.GlobalIndex];
        if (value != DependencyProperty.UnsetValue) return (CloneCacheEntry)clonesMap[dp.GlobalIndex];

        return null;
    }

    private static void SetComplexPathClone(
        DependencyObject o,
        DependencyProperty dp,
        object source,
        object clone)
    {
        var clonesMap = ComplexPathCloneField.GetValue(o);

        if (clone != DependencyProperty.UnsetValue)
            clonesMap[dp.GlobalIndex] = new CloneCacheEntry(source, clone);
        else
            clonesMap[dp.GlobalIndex] = DependencyProperty.UnsetValue;

        // FrugalMap is a struct - after a change it needs to be set back on the object.
        ComplexPathCloneField.SetValue(o, clonesMap);
    }


    private class ObjectPropertyPair
    {
        public ObjectPropertyPair(DependencyObject o, DependencyProperty p)
        {
            DependencyObject = o;
            DependencyProperty = p;
        }

        public DependencyObject DependencyObject { get; }

        public DependencyProperty DependencyProperty { get; }

        public override int GetHashCode()
        {
            return DependencyObject.GetHashCode() ^ DependencyProperty.GetHashCode();
        }

        public override bool Equals(object o)
        {
            if (o is not null and ObjectPropertyPair) return Equals((ObjectPropertyPair)o);

            return false;
        }

        public bool Equals(ObjectPropertyPair key)
        {
            return DependencyObject.Equals(key.DependencyObject) && DependencyProperty == key.DependencyProperty;
        }
    }

    // This is the entry in the ComplexPathClone cache
    private class CloneCacheEntry
    {
        internal readonly object Clone;

        internal readonly object Source;

        internal CloneCacheEntry(object source, object clone)
        {
            Source = source;
            Clone = clone;
        }
    }

    // Small object used to send a property invalidation when the InvalidatePropertyOnChange
    //  delegate is called in response to an event.
    // The ChangeListener class supports Storyboard animation scenarios with
    //  multi-step property paths.  In these cases, a clone of the original
    //  value is made and the storyboard animation is attached to the clone.
    // This class listens to the changes on both the original object and the
    //  clone.
    // If the original object has changed, this class signals the need to
    //  re-clone in order to pick up the state of the original object.
    // If the cloned object has changed, this class signals an animation-
    //  driven sub-property invalidation.
    internal class ChangeListener
    {
        private Freezable _clone; // The cloned Freezable whose Changed event we were listening to.
        private Freezable _original; // The original Freezable whose Changed event we're also listening to.
        private DependencyProperty _property; // The property to invalidate on the above object.

        private DependencyObject _target; // The object to invalidate

        // Constructor of the object, the parameters include the property to
        //  invalidate and the object to invalidate it on.  As well as the
        //  two Freezable objects (original and clone) that are associated
        //  with the property on the target object.
        internal ChangeListener(DependencyObject target, Freezable clone, DependencyProperty property,
            Freezable original)
        {
            Debug.Assert(target != null && clone != null && property != null && original != null,
                "Internal utility class requires non-null arguments.  Check the caller of this method for an error.");
            _target = target;
            _property = property;
            _clone = clone;
            _original = original;
        }

        // Called when the clone has changed.  We check the clone cache on
        //  the target object to see if we were the most recent clone.  If so,
        //  signal a sub-property invalidation.  If not, we are no longer
        //  relevant and we should clean up.
        internal void InvalidatePropertyOnCloneChange(object source, EventArgs e)
        {
            var cacheEntry = GetComplexPathClone(_target, _property);

            // If the changed freezable is the currently outstanding instance
            //  then we need to trigger a sub-property invalidation.
            if (cacheEntry != null && cacheEntry.Clone == _clone)
                _target.InvalidateSubProperty(_property);
            // Otherwise, we are no longer relevant and need to clean up.
            else
                Cleanup();
        }

        // This is the event handler on the original.  When the original
        //  changes, the clone is no longer valid.  This method triggers a
        //  re-clone by calling InvalidateProperty, then clean up.  Now that
        //  the associated clone is no longer valid, there's nothing useful
        //  for us to listen on.
        internal void InvalidatePropertyOnOriginalChange(object source, EventArgs e)
        {
            // recompute animated value
            _target.InvalidateProperty(_property);
            Cleanup();
        }

        // This is the internal method called to set up the listeners on both
        //  the original and the clone.
        internal static void ListenToChangesOnFreezable(
            DependencyObject target,
            Freezable clone,
            DependencyProperty dp,
            Freezable original)
        {
            ChangeListener listener = new(target, clone, dp, original);

            listener.Setup();
        }

        private void Setup()
        {
            EventHandler changeEventHandler = InvalidatePropertyOnCloneChange;

            // Listen to changes on clone.
            _clone.Changed += changeEventHandler;

            if (_original.IsFrozen)
            {
                // We skip setting up for the original object when it is Frozen,
                //  because it won't change so we don't need to worry about listening.
                _original = null;
            }
            else
            {
                // If the original is not Frozen, we do need to listen and
                //  signal a re-clone if the original changes.
                changeEventHandler = InvalidatePropertyOnOriginalChange;

                _original.Changed += changeEventHandler;
            }
        }

        // Stop listening to the Changed event on the given Freezable objects
        //  and clean up.
        private void Cleanup()
        {
            // Remove ourself from the clone
            EventHandler changeEventHandler = InvalidatePropertyOnCloneChange;

            _clone.Changed -= changeEventHandler;

            // If we're listening on the original, remove ourselves from there too.
            //  (In Setup() _original was nulled out if we aren't listening.)
            if (_original != null)
            {
                changeEventHandler = InvalidatePropertyOnOriginalChange;

                _original.Changed -= changeEventHandler;
            }

            // Clear all object references.
            _target = null;
            _property = null;
            _clone = null;
            _original = null;
        }
    }

    internal static class Layers
    {
        internal static long ElementEventTrigger = 1;
        internal static long StyleOrTemplateEventTrigger = 1;
        internal static long Code = 1;
        internal static long PropertyTriggerStartLayer = 2; // First PropertyTrigger takes this layer number.
    }

    // Describes the various interactive operations we can do to a controllable
    // storyboard.  Used by GetStoryboardClock for debug tracing.
    private enum InteractiveOperation : ushort
    {
        Unknown = 0,
        Pause,
        Remove,
        Resume,
        Seek,
        SeekAlignedToLastTick,
        SetSpeedRatio,
        SkipToFill,
        Stop
    }
}