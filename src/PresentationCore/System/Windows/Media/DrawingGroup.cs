// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

[ContentProperty("Children")]
public sealed partial class DrawingGroup : Drawing
{
    private bool _open;


    private bool _openedForAppend;

    public DrawingContext Open()
    {
        VerifyOpen();

        _openedForAppend = false;

        return new DrawingGroupDrawingContext(this);
    }

    public DrawingContext Append()
    {
        VerifyOpen();

        _openedForAppend = true;

        return new DrawingGroupDrawingContext(this);
    }


    internal void Close(DrawingCollection rootDrawingGroupChildren)
    {
        WritePreamble();

        Debug.Assert(_open);
        Debug.Assert(rootDrawingGroupChildren != null);

        if (!_openedForAppend)
        {
            // Clear out the previous contents by replacing the current collection with 
            // the new collection.
            //
            // When more than one element exists in rootDrawingGroupChildren, the
            // DrawingContext had to create this new collection anyways.  To behave
            // consistently between the one-element and many-element cases,
            // we always set Children to a new DrawingCollection instance during Close().
            //
            // Doing this also avoids having to protect against exceptions being thrown
            // from user-code, which could be executed if a Changed event was fired when
            // we tried to add elements to a pre-existing collection.
            //
            // The collection created by the DrawingContext will no longer be
            // used after the DrawingContext is closed, so we can take ownership
            // of the reference here to avoid any more unneccesary copies.
            Children = rootDrawingGroupChildren;
        }
        else
        {
            //
            //
            // Append the collection to the current Children collection                
            //
            //
            var children = Children;

            // 
            // Ensure that we can Append to the Children collection
            //

            if (children == null) throw new InvalidOperationException(SR.DrawingGroup_CannotAppendToNullCollection);

            if (children.IsFrozen) throw new InvalidOperationException(SR.DrawingGroup_CannotAppendToFrozenCollection);

            // Append the new collection to our current Children.
            //
            // TransactionalAppend rolls-back the Append operation in the event
            // an exception is thrown from the Changed event.                
            children.TransactionalAppend(rootDrawingGroupChildren);
        }

        // This DrawingGroup is no longer open
        _open = false;
    }

    internal override void WalkCurrentValue(DrawingContextWalker ctx)
    {
        var popCount = 0;

        // We avoid unneccessary ShouldStopWalking checks based on assumptions
        // about when ShouldStopWalking is set.  Guard that assumption with an
        // assertion.
        //
        // ShouldStopWalking is currently only set during a hit-test walk after
        // an object has been hit.  Because a DrawingGroup can't be hit until after 
        // the first Drawing is tested, this method doesn't check ShouldStopWalking
        // until after the first child.  
        //
        // We don't need to add this check to other Drawing subclasses for
        // the same reason -- if the Drawing being tested isn't a DrawingGroup,
        // they are always the 'first child'.  
        //
        // If this assumption is ever broken then the ShouldStopWalking
        // check should be done on the first child -- including in the
        // WalkCurrentValue method of other Drawing subclasses.
        Debug.Assert(!ctx.ShouldStopWalking);

        //
        // Draw the transform property
        //

        // Avoid calling PushTransform if the base value is set to the default and
        // no animations have been set on the property.
        if (!IsBaseValueDefault(TransformProperty) ||
            null != AnimationStorage.GetStorage(this, TransformProperty))
        {
            ctx.PushTransform(Transform);

            popCount++;
        }

        //
        // Draw the clip property
        //

        // Avoid calling PushClip if the base value is set to the default and
        // no animations have been set on the property.
        if (!IsBaseValueDefault(ClipGeometryProperty) ||
            null != AnimationStorage.GetStorage(this, ClipGeometryProperty))
        {
            ctx.PushClip(ClipGeometry);

            popCount++;
        }

        //
        // Draw the opacity property
        //

        // Avoid calling PushOpacity if the base value is set to the default and
        // no animations have been set on the property.
        if (!IsBaseValueDefault(OpacityProperty) ||
            null != AnimationStorage.GetStorage(this, OpacityProperty))
        {
            // Push the current value of the opacity property, which
            // is what Opacity returns.
            ctx.PushOpacity(Opacity);

            popCount++;
        }

        // Draw the opacity mask property
        //
        if (OpacityMask != null)
        {
            ctx.PushOpacityMask(OpacityMask);
            popCount++;
        }

        //
        // Draw the effect property
        //

        // Push the current value of the effect property, which
        // is what BitmapEffect returns.
        if (BitmapEffect != null)
        {
            // Disable warning about obsolete method.  This code must remain active 
            // until we can remove the public BitmapEffect APIs.
#pragma warning disable 0618
            ctx.PushEffect(BitmapEffect, BitmapEffectInput);
#pragma warning restore 0618
            popCount++;
        }

        //
        // Draw the Children collection
        // 

        // Get the current value of the children collection
        var collection = Children;

        // Call Walk on each child
        if (collection != null)
            for (var i = 0; i < collection.Count; i++)
            {
                var drawing = collection.Internal_GetItem(i);
                if (drawing != null)
                {
                    drawing.WalkCurrentValue(ctx);

                    // Don't visit the remaining children if the previous 
                    // child caused us to stop walking.
                    if (ctx.ShouldStopWalking) break;
                }
            }

        //
        // Call Pop() for every Push
        // 
        // Avoid placing this logic in a finally block because if an exception is
        // thrown, the Walk is simply aborted.  There is no requirement to Walk
        // through Pop instructions when an exception is thrown.
        //

        for (var i = 0; i < popCount; i++) ctx.Pop();
    }


    private void VerifyOpen()
    {
        WritePreamble();

        // Throw an exception if we are already opened
        if (_open) throw new InvalidOperationException(SR.DrawingGroup_AlreadyOpen);

        _open = true;
    }
}