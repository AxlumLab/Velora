// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.ComponentModel;

namespace System.Windows.Media.Effects;

public abstract partial class Effect
{
    private GeneralTransform _mruInnerGeneralTransform;


    // Stores the "cache" of bounds x inner transform -> world space transform.
    private Rect _mruWorldBounds = Rect.Empty;
    private GeneralTransform _mruWorldSpaceGeneralTransform;

    static Effect()
    {
        // Let the ImplicitInput be a very obscure brush, and treat it as
        // the implicit input if the exact color matches.  Note that this
        // color will be matched in native code that recognized
        // ImplicitInput, so don't change.

        // This specific brush is used as a placeholder for the implicit input 
        // texture. This is a little hacky, but *way* easier than adding a new 
        // Brush subclass for the implicit input and having it work properly 
        // as a real brush.

        ImplicitInput = new ImplicitInputBrush();
        ImplicitInput.Freeze();
    }

    [Browsable(false)] public static Brush ImplicitInput { get; }


    protected internal virtual GeneralTransform EffectMapping => Transform.Identity;


    internal abstract Rect GetRenderBounds(Rect contentBounds);


    // The GeneralTransform returned by Effect is in unit space.  The
    // invocation of GeneralTransform is in world space.  This method
    // returns a GeneralTransform that maps between the two.
    internal GeneralTransform CoerceToUnitSpaceGeneralTransform(GeneralTransform gt,
        Rect worldBounds)
    {
        GeneralTransform result;

        // First, if the gt is identity, just return it straight away.
        if (gt == Transform.Identity)
        {
            result = Transform.Identity;
        }
        else
        {
            // Maintain an MRU cache of GeneralTransforms with exactly one in
            // it.  May want to extend in the future.  Note that this will
            // thrash if the effect is used on multiple elements with different
            // sizes, but that's not our sweetspot.
            if (_mruWorldBounds != worldBounds || _mruInnerGeneralTransform != gt)
            {
                _mruWorldBounds = worldBounds;
                _mruInnerGeneralTransform = gt;
                _mruWorldSpaceGeneralTransform = new UnitSpaceCoercingGeneralTransform(worldBounds, gt);
            }

            result = _mruWorldSpaceGeneralTransform;
        }

        return result;
    }

    // If worldBounds is Rect.Empty, will return (NaN, NaN) which tends to propagate silently and eventually show up as corruption much later
    private static Point UnitToWorldUnsafe(Point unitPoint, Rect worldBounds)
    {
        return new Point(
            worldBounds.Left + unitPoint.X * worldBounds.Width,
            worldBounds.Top + unitPoint.Y * worldBounds.Height);
    }

    internal static Point? UnitToWorld(Point unitPoint, Rect worldBounds)
    {
        return worldBounds.IsEmpty ? null : new Point?(UnitToWorldUnsafe(unitPoint, worldBounds));
    }

    internal static Point? WorldToUnit(Point worldPoint, Rect worldBounds)
    {
        if (worldBounds.Width == 0 || worldBounds.Height == 0) return null;

        return new Point(
            (worldPoint.X - worldBounds.Left) / worldBounds.Width,
            (worldPoint.Y - worldBounds.Top) / worldBounds.Height);
    }

    internal static Rect UnitToWorld(Rect unitRect, Rect worldBounds)
    {
        return worldBounds.IsEmpty
            ? Rect.Empty
            : new Rect(UnitToWorldUnsafe(unitRect.TopLeft, worldBounds),
                UnitToWorldUnsafe(unitRect.BottomRight, worldBounds));
    }

    internal static Rect? WorldToUnit(Rect worldRect, Rect worldBounds)
    {
        var tl = WorldToUnit(worldRect.TopLeft, worldBounds);
        var br = WorldToUnit(worldRect.BottomRight, worldBounds);

        if (tl == null || br == null) return null;

        return new Rect(tl.Value, br.Value);
    }


    // Private GeneralTransform subclass that's all about transforming from
    // and to the unit square.
    private class UnitSpaceCoercingGeneralTransform : GeneralTransform
    {
        private readonly GeneralTransform _innerTransform;

        private readonly Rect _worldBounds;
        private GeneralTransform _innerTransformInverse;
        private UnitSpaceCoercingGeneralTransform _inverseTransform;
        private bool _isInverse;

        public UnitSpaceCoercingGeneralTransform(Rect worldBounds, GeneralTransform innerTransform)
        {
            _worldBounds = worldBounds;
            _innerTransform = innerTransform;
            _isInverse = false;
        }

        public override GeneralTransform Inverse
        {
            get
            {
                if (_inverseTransform == null)
                {
                    // We can cache the clone because the _worldBounds and
                    // inner transform won't change.
                    _inverseTransform = (UnitSpaceCoercingGeneralTransform)Clone();
                    _inverseTransform._isInverse = !_isInverse;
                }

                return _inverseTransform;
            }
        }

        public override Rect TransformBounds(Rect rect)
        {
            // Since this doesn't rotate or skew, we can just pass each
            // point to the point transformer.
            Point topLeftResult = new();
            Point bottomRightResult = new();

            var ok = TryTransform(rect.TopLeft, out topLeftResult)
                     && TryTransform(rect.BottomRight, out bottomRightResult);

            if (!ok) return Rect.Empty;

            return new Rect(topLeftResult, bottomRightResult);
        }

        public override bool TryTransform(Point inPoint, out Point result)
        {
            var ok = false;
            result = new Point();

            // Both the normal and the inverse require the point to first be
            // translated from world space to unit space.
            var unitSpace = WorldToUnit(inPoint, _worldBounds);
            if (unitSpace != null)
            {
                // Now just run through the normal or the inverse version of the
                // inner effect.
                var innerToUse = GetCorrectInnerTransform();

                if (innerToUse.TryTransform(unitSpace.Value, out var unitResult))
                {
                    // Both the normal and the inverse require the unit-space result
                    // to be converted back to world space
                    var worldSpace = UnitToWorld(unitResult, _worldBounds);
                    if (worldSpace != null)
                    {
                        result = worldSpace.Value;
                        ok = true;
                    }
                }
            }

            return ok;
        }

        protected override Freezable CreateInstanceCore()
        {
            return new UnitSpaceCoercingGeneralTransform(_worldBounds, _innerTransform) { _isInverse = _isInverse };
        }

        private GeneralTransform GetCorrectInnerTransform()
        {
            GeneralTransform result;
            if (_isInverse)
            {
                // Cache the inverse so it doesn't get new'd up all the
                // time. 
                _innerTransformInverse ??= _innerTransform.Inverse;
                result = _innerTransformInverse;
            }
            else
            {
                result = _innerTransform;
            }

            return result;
        }
    }
}