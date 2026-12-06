// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using MS.Internal;
using MS.Internal.Ink;

namespace System.Windows.Ink
{
    public abstract class IncrementalHitTester
    {
        private StrokeCollection _strokes;


        internal IncrementalHitTester(StrokeCollection strokes)
        {
            Debug.Assert(strokes != null);

            // Create a StrokeInfo object for each stroke.
            StrokeInfos = new List<StrokeInfo>(strokes.Count);
            for (var x = 0; x < strokes.Count; x++)
            {
                var stroke = strokes[x];
                StrokeInfos.Add(new StrokeInfo(stroke));
            }

            _strokes = strokes;

            // Attach an event handler to the strokes' changed event
            _strokes.StrokesChangedInternal += OnStrokesChanged;
        }

        public bool IsValid { get; private set; } = true;


        internal List<StrokeInfo> StrokeInfos { get; private set; }

        public void AddPoint(Point point)
        {
            AddPoints(new Point[1] { point });
        }

        public void AddPoints(IEnumerable<Point> points)
        {
            ArgumentNullException.ThrowIfNull(points);

            if (IEnumerablePointHelper.GetCount(points) == 0)
                throw new ArgumentException(SR.EmptyArrayNotAllowedAsArgument, nameof(points));

            if (!IsValid) throw new InvalidOperationException(SR.EndHitTestingCalled);

            Debug.Assert(_strokes != null);

            AddPointsCore(points);
        }

        public void AddPoints(StylusPointCollection stylusPoints)
        {
            ArgumentNullException.ThrowIfNull(stylusPoints);

            if (stylusPoints.Count == 0)
                throw new ArgumentException(SR.EmptyArrayNotAllowedAsArgument, nameof(stylusPoints));

            if (!IsValid) throw new InvalidOperationException(SR.EndHitTestingCalled);

            Debug.Assert(_strokes != null);

            var points = new Point[stylusPoints.Count];
            for (var x = 0; x < stylusPoints.Count; x++) points[x] = (Point)stylusPoints[x];

            AddPointsCore(points);
        }


        public void EndHitTesting()
        {
            if (_strokes != null)
            {
                // Detach the event handler
                _strokes.StrokesChangedInternal -= OnStrokesChanged;
                _strokes = null;
                var count = StrokeInfos.Count;
                for (var i = 0; i < count; i++) StrokeInfos[i].Detach();
                StrokeInfos = null;
            }

            IsValid = false;
        }

        protected abstract void AddPointsCore(IEnumerable<Point> points);


        private void OnStrokesChanged(object sender, StrokeCollectionChangedEventArgs args)
        {
            Debug.Assert(_strokes != null && StrokeInfos != null && _strokes == sender);

            var added = args.Added;
            var removed = args.Removed;

            if (added.Count > 0)
            {
                var firstIndex = _strokes.IndexOf(added[0]);
                for (var i = 0; i < added.Count; i++)
                {
                    StrokeInfos.Insert(firstIndex, new StrokeInfo(added[i]));
                    firstIndex++;
                }
            }

            if (removed.Count > 0)
            {
                StrokeCollection localRemoved = new(removed);
                //we have to assume that removed strokes can be in any order in _strokes
                for (var i = 0; i < StrokeInfos.Count && localRemoved.Count > 0;)
                {
                    var found = false;
                    for (var j = 0; j < localRemoved.Count; j++)
                        if (localRemoved[j] == StrokeInfos[i].Stroke)
                        {
                            StrokeInfos.RemoveAt(i);
                            localRemoved.RemoveAt(j);

                            found = true;
                        }

                    //we didn't find a removed stroke at index i in _strokeInfos, so advance i
                    if (!found) i++;
                }
            }

            //validate our cache
            if (_strokes.Count != StrokeInfos.Count)
            {
                Debug.Fail("Benign assert.  IncrementalHitTester's _strokeInfos cache is out of sync, rebuilding.");
                RebuildStrokeInfoCache();
                return;
            }

            for (var i = 0; i < StrokeInfos.Count; i++)
                if (StrokeInfos[i].Stroke != _strokes[i])
                {
                    Debug.Fail("Benign assert.  IncrementalHitTester's _strokeInfos cache is out of sync, rebuilding.");
                    RebuildStrokeInfoCache();
                    return;
                }
        }

        private void RebuildStrokeInfoCache()
        {
            List<StrokeInfo> newStrokeInfos = new(_strokes.Count);
            foreach (var stroke in _strokes)
            {
                var found = false;
                for (var x = 0; x < StrokeInfos.Count; x++)
                {
                    var strokeInfo = StrokeInfos[x];
                    if (strokeInfo != null && stroke == strokeInfo.Stroke)
                    {
                        newStrokeInfos.Add(strokeInfo);
                        //just set to null instead of removing and shifting
                        //we're about to GC _strokeInfos
                        StrokeInfos[x] = null;
                        found = true;
                        break;
                    }
                }

                if (!found)
                    //we didn't find an existing strokeInfo
                    newStrokeInfos.Add(new StrokeInfo(stroke));
            }

            //detach the remaining strokeInfo's from their strokes
            for (var x = 0; x < StrokeInfos.Count; x++)
            {
                var strokeInfo = StrokeInfos[x];

                strokeInfo?.Detach();
            }

            StrokeInfos = newStrokeInfos;

#if DEBUG
            Debug.Assert(StrokeInfos.Count == _strokes.Count);
            for (var x = 0; x < StrokeInfos.Count; x++) Debug.Assert(StrokeInfos[x].Stroke == _strokes[x]);
#endif
        }
    }


    public class IncrementalLassoHitTester : IncrementalHitTester
    {
        private readonly Lasso _lasso;
        private readonly int _percentIntersect;

        internal IncrementalLassoHitTester(StrokeCollection strokes, int percentageWithinLasso)
            : base(strokes)
        {
            Debug.Assert(percentageWithinLasso is >= 0 and <= 100);
            _lasso = new SingleLoopLasso();
            _percentIntersect = percentageWithinLasso;
        }

        public event LassoSelectionChangedEventHandler SelectionChanged;

        protected override void AddPointsCore(IEnumerable<Point> points)
        {
            Debug.Assert(points != null && IEnumerablePointHelper.GetCount(points) != 0);

            // Add the new points to the lasso
            var lastPointIndex = 0 != _lasso.PointCount ? _lasso.PointCount - 1 : 0;
            _lasso.AddPoints(points);

            // Do nothing if there's not enough points, or there's nobody listening
            // The points may be filtered out, so if all the points are filtered out, (lastPointIndex == (_lasso.PointCount - 1).
            // For this case, check if the incremental lasso is disabled (i.e., points modified).
            if (_lasso.IsEmpty || (lastPointIndex == _lasso.PointCount - 1 && !_lasso.IsIncrementalLassoDirty)
                               || SelectionChanged == null)
                return;

            // Variables for possible HitChanged events to fire
            StrokeCollection strokesHit = null;
            StrokeCollection strokesUnhit = null;

            // Create a lasso that represents the current increment
            Lasso lassoUpdate = new();

            if (!_lasso.IsIncrementalLassoDirty)
            {
                if (0 < lastPointIndex) lassoUpdate.AddPoint(_lasso[0]);

                // Only the points the have been successfully added to _lasso will be added to
                // lassoUpdate.
                for (; lastPointIndex < _lasso.PointCount; lastPointIndex++)
                    lassoUpdate.AddPoint(_lasso[lastPointIndex]);
            }

            // Enumerate through the strokes and update their hit-test results
            foreach (var strokeInfo in StrokeInfos)
            {
                Lasso lasso;
                if (strokeInfo.IsDirty || _lasso.IsIncrementalLassoDirty)
                {
                    // If this is the first time this stroke gets hit-tested with this lasso,
                    // or if the stroke (or its DAs) has changed since the last hit-testing,
                    // or if the lasso points have been modified,
                    // then (re)hit-test this stroke against the entire lasso.
                    lasso = _lasso;
                    strokeInfo.IsDirty = false;
                }
                else
                {
                    // Otherwise, hit-test it against the lasso increment first and then only
                    // those ink points that are in that small lasso need to be hit-tested
                    // against the big (entire) lasso.
                    // This is supposed to be a significant piece of optimization, since
                    // lasso increments are usually very small, they are defined by just
                    // a few points and they don't capture and/or release too many ink nodes.
                    lasso = lassoUpdate;
                }

                // Skip those stroke which bounding box doesn't even intersects with the lasso bounds
                double hitWeightChange = 0f;
                if (lasso.Bounds.IntersectsWith(strokeInfo.StrokeBounds))
                {
                    // Get the stroke node points for the hit-testing.
                    var stylusPoints = strokeInfo.StylusPoints;

                    // Find out if the lasso update has changed the hit count of the stroke.
                    for (var i = 0; i < stylusPoints.Count; i++)
                        // Consider only the points that become captured/released with this particular update
                        if (lasso.Contains((Point)stylusPoints[i]))
                        {
                            var weight = strokeInfo.GetPointWeight(i);

                            if (lasso == _lasso || _lasso.Contains((Point)stylusPoints[i]))
                                hitWeightChange += weight;
                            else
                                hitWeightChange -= weight;
                        }
                }

                // Update the stroke hit weight and check whether it has crossed the margin
                // in either direction since the last update.
                if (hitWeightChange != 0 || lasso == _lasso)
                {
                    strokeInfo.HitWeight = lasso == _lasso ? hitWeightChange : strokeInfo.HitWeight + hitWeightChange;
                    var isHit = DoubleUtil.GreaterThanOrClose(strokeInfo.HitWeight,
                        strokeInfo.TotalWeight * _percentIntersect / 100f - Stroke.PercentageTolerance);

                    if (strokeInfo.IsHit != isHit)
                    {
                        strokeInfo.IsHit = isHit;
                        if (isHit)
                        {
                            // The hit count became greater than the margin percentage, the stroke
                            // needs to be reported for selection
                            if (null == strokesHit) strokesHit = new StrokeCollection();
                            strokesHit.Add(strokeInfo.Stroke);
                        }
                        else
                        {
                            // The hit count just became less than the margin percentage,
                            // the stroke needs to be reported for de-selection
                            if (null == strokesUnhit) strokesUnhit = new StrokeCollection();
                            strokesUnhit.Add(strokeInfo.Stroke);
                        }
                    }
                }
            }

            _lasso.IsIncrementalLassoDirty = false;
            // Raise StrokesHitChanged event if any strokes has changed thier
            // hit status and there're the event subscribers.
            if (null != strokesHit || null != strokesUnhit)
                OnSelectionChanged(new LassoSelectionChangedEventArgs(strokesHit, strokesUnhit));
        }

        protected void OnSelectionChanged(LassoSelectionChangedEventArgs eventArgs)
        {
            Debug.Assert(eventArgs != null);
            if (SelectionChanged != null) SelectionChanged(this, eventArgs);
        }
    }


    public class IncrementalStrokeHitTester : IncrementalHitTester
    {
        private readonly ErasingStroke _erasingStroke;


        internal IncrementalStrokeHitTester(StrokeCollection strokes, StylusShape eraserShape)
            : base(strokes)
        {
            Debug.Assert(eraserShape != null);

            // Create an ErasingStroke objects that implements the actual hit-testing
            _erasingStroke = new ErasingStroke(eraserShape);
        }

        public event StrokeHitEventHandler StrokeHit;

        protected override void AddPointsCore(IEnumerable<Point> points)
        {
            Debug.Assert(points != null && IEnumerablePointHelper.GetCount(points) != 0);
            Debug.Assert(_erasingStroke != null);

            // Move the shape through the new points and build the contour of the move.
            _erasingStroke.MoveTo(points);
            var erasingBounds = _erasingStroke.Bounds;
            if (erasingBounds.IsEmpty) return;

            List<StrokeHitEventArgs> strokeHitEventArgCollection = null;
            // Do nothing if there's nobody listening to the events
            if (StrokeHit != null)
            {
                List<StrokeIntersection> eraseAt = new();

                // Test stroke by stroke and collect the results.
                for (var x = 0; x < StrokeInfos.Count; x++)
                {
                    var strokeInfo = StrokeInfos[x];

                    // Skip the stroke if its bounding box doesn't intersect with the one of the hitting shape.
                    if (!erasingBounds.IntersectsWith(strokeInfo.StrokeBounds) ||
                        !_erasingStroke.EraseTest(
                            StrokeNodeIterator.GetIterator(strokeInfo.Stroke, strokeInfo.Stroke.DrawingAttributes),
                            eraseAt))
                        continue;

                    // Create an event args to raise after done with hit-testing
                    // We don't fire these events right away because user is expected to
                    // modify the stroke collection in her event handler, and that would
                    // invalidate this foreach loop.
                    strokeHitEventArgCollection ??= new List<StrokeHitEventArgs>();
                    strokeHitEventArgCollection.Add(new StrokeHitEventArgs(strokeInfo.Stroke, [.. eraseAt]));
                    // We must clear eraseAt or it will contain invalid results for the next strokes
                    eraseAt.Clear();
                }
            }

            // Raise StrokeHit event if needed.
            if (strokeHitEventArgCollection != null)
            {
                Debug.Assert(strokeHitEventArgCollection.Count != 0);
                for (var x = 0; x < strokeHitEventArgCollection.Count; x++)
                {
                    var eventArgs = strokeHitEventArgCollection[x];

                    Debug.Assert(eventArgs.HitStroke != null);
                    OnStrokeHit(eventArgs);
                }
            }
        }

        protected void OnStrokeHit(StrokeHitEventArgs eventArgs)
        {
            Debug.Assert(eventArgs != null);
            if (StrokeHit != null) StrokeHit(this, eventArgs);
        }
    }


    public delegate void LassoSelectionChangedEventHandler(object sender, LassoSelectionChangedEventArgs e);


    public delegate void StrokeHitEventHandler(object sender, StrokeHitEventArgs e);


    public class LassoSelectionChangedEventArgs : EventArgs
    {
        private readonly StrokeCollection _deselectedStrokes;

        private readonly StrokeCollection _selectedStrokes;

        internal LassoSelectionChangedEventArgs(StrokeCollection selectedStrokes, StrokeCollection deselectedStrokes)
        {
            _selectedStrokes = selectedStrokes;
            _deselectedStrokes = deselectedStrokes;
        }

        public StrokeCollection SelectedStrokes
        {
            get
            {
                if (_selectedStrokes != null)
                {
                    StrokeCollection sc = new();
                    sc.Add(_selectedStrokes);
                    return sc;
                }

                return new StrokeCollection();
            }
        }

        public StrokeCollection DeselectedStrokes
        {
            get
            {
                if (_deselectedStrokes != null)
                {
                    StrokeCollection sc = new();
                    sc.Add(_deselectedStrokes);
                    return sc;
                }

                return new StrokeCollection();
            }
        }
    }

    public class StrokeHitEventArgs : EventArgs
    {
        private readonly StrokeIntersection[] _hitFragments;

        internal StrokeHitEventArgs(Stroke stroke, StrokeIntersection[] hitFragments)
        {
            Debug.Assert(stroke != null && hitFragments != null && hitFragments.Length > 0);
            HitStroke = stroke;
            _hitFragments = hitFragments;
        }

        public Stroke HitStroke { get; }

        public StrokeCollection GetPointEraseResults()
        {
            return HitStroke.Erase(_hitFragments);
        }
    }
}

namespace MS.Internal.Ink
{
    internal class StrokeInfo
    {
        private double _hitWeight;


        private StylusPointCollection _stylusPoints; // Cache the stroke rendering points
        private double _totalWeight;
        private bool _totalWeightCached;

        internal StrokeInfo(Stroke stroke)
        {
            Debug.Assert(stroke != null);
            Stroke = stroke;
            StrokeBounds = stroke.GetBounds();

            // Start listening to the stroke events
            Stroke.DrawingAttributesChanged += OnStrokeDrawingAttributesChanged;
            Stroke.StylusPointsReplaced += OnStylusPointsReplaced;
            Stroke.StylusPoints.Changed += OnStylusPointsChanged;
            Stroke.DrawingAttributesReplaced += OnDrawingAttributesReplaced;
        }

        internal Stroke Stroke { get; private set; }

        internal Rect StrokeBounds { get; private set; }

        internal bool IsDirty { get; set; } = true;

        internal bool IsHit { get; set; }

        internal StylusPointCollection StylusPoints
        {
            get
            {
                if (_stylusPoints == null)
                {
                    if (Stroke.DrawingAttributes.FitToCurve)
                        _stylusPoints = Stroke.GetBezierStylusPoints();
                    else
                        _stylusPoints = Stroke.StylusPoints;
                }

                return _stylusPoints;
            }
        }

        internal double HitWeight
        {
            get => _hitWeight;
            set
            {
                // it is ok to clamp this off, rounding error sends it over or under by a minimal amount.
                if (DoubleUtil.GreaterThan(value, TotalWeight))
                    _hitWeight = TotalWeight;
                else if (DoubleUtil.LessThan(value, 0f))
                    _hitWeight = 0f;
                else
                    _hitWeight = value;
            }
        }

        internal double TotalWeight
        {
            get
            {
                if (!_totalWeightCached)
                {
                    _totalWeight = 0;
                    for (var i = 0; i < StylusPoints.Count; i++) _totalWeight += GetPointWeight(i);
                    _totalWeightCached = true;
                }

                return _totalWeight;
            }
        }

        internal double GetPointWeight(int index)
        {
            var stylusPoints = StylusPoints;
            var da = Stroke.DrawingAttributes;
            Debug.Assert(stylusPoints != null && index >= 0 && index < stylusPoints.Count);

            double weight = 0f;
            if (index == 0)
            {
                weight += Math.Sqrt(da.Width * da.Width + da.Height * da.Height) / 2.0f;
            }
            else
            {
                var spine = (Point)stylusPoints[index] - (Point)stylusPoints[index - 1];
                weight += Math.Sqrt(spine.LengthSquared) / 2.0f;
            }

            if (index == stylusPoints.Count - 1)
            {
                weight += Math.Sqrt(da.Width * da.Width + da.Height * da.Height) / 2.0f;
            }
            else
            {
                var spine = (Point)stylusPoints[index + 1] - (Point)stylusPoints[index];
                weight += Math.Sqrt(spine.LengthSquared) / 2.0f;
            }

            return weight;
        }

        internal void Detach()
        {
            if (Stroke != null)
            {
                // Detach the event handlers
                Stroke.DrawingAttributesChanged -= OnStrokeDrawingAttributesChanged;
                Stroke.StylusPointsReplaced -= OnStylusPointsReplaced;
                Stroke.StylusPoints.Changed -= OnStylusPointsChanged;
                Stroke.DrawingAttributesReplaced -= OnDrawingAttributesReplaced;

                Stroke = null;
            }
        }


        private void OnStylusPointsChanged(object sender, EventArgs args)
        {
            Invalidate();
        }

        private void OnStylusPointsReplaced(object sender, StylusPointsReplacedEventArgs args)
        {
            Invalidate();
        }

        private void OnStrokeDrawingAttributesChanged(object sender, PropertyDataChangedEventArgs args)
        {
            // Only enforce rehittesting of the whole stroke when the DrawingAttribute change may affect hittesting
            if (DrawingAttributes.IsGeometricalDaGuid(args.PropertyGuid)) Invalidate();
        }

        private void OnDrawingAttributesReplaced(object sender, DrawingAttributesReplacedEventArgs args)
        {
            // If the drawing attributes change involves Width, Height, StylusTipTransform, IgnorePressure, or FitToCurve,
            // we need to invalidate
            if (!DrawingAttributes.GeometricallyEqual(args.NewDrawingAttributes, args.PreviousDrawingAttributes))
                Invalidate();
        }

        private void Invalidate()
        {
            _totalWeightCached = false;
            _stylusPoints = null;
            _hitWeight = 0;

            // Let the hit-tester know that it should not use incremental hit-testing
            IsDirty = true;

            // The Stroke.GetBounds may be overriden in the 3rd party code.
            // The out-side code could throw exception. If an exception is thrown, _bounds will keep the original value.
            // Re-compute the stroke bounds
            StrokeBounds = Stroke.GetBounds();
        }
    }
}

// The following code is for Stroke-Erasing scenario. Currently the IncrementalStrokeHitTester
// can be used for Stroke-erasing but the following class is faster. If in the future there's a
// perf issue with Stroke-Erasing, consider adding the following code.
//#region Commented Code for IncrementalStrokeHitTester
//#region IncrementalStrokeHitTester

//public class IncrementalStrokeHitTester : IncrementalHitTester
//{
//    /// <summary>
//    /// event
//    /// </summary>
//    public event StrokesHitEventHandler StrokesHit;

//    #region C-tor and the overrides

//    /// <summary>
//    /// C-tor
//    /// </summary>
//    /// <param name="strokes">strokes to hit-test for erasing</param>
//    /// <param name="eraserShape">erasing shape</param>
//    internal IncrementalStrokeHitTester(StrokeCollection strokes, StylusShape eraserShape)
//        : base(strokes)
//    {
//        System.Diagnostics.Debug.Assert(eraserShape != null);

//        // Create an ErasingStroke objects that implements the actual hit-testing
//        _erasingStroke = new ErasingStroke(eraserShape);
//    }

//    /// <summary>
//    ///
//    /// </summary>
//    /// <param name="eventArgs"></param>
//    internal protected void OnStrokesHit(StrokesHitEventArgs eventArgs)
//    {
//        if (StrokesHit != null)
//        {
//            StrokesHit(this, eventArgs);
//        }
//    }

//    /// <summary>
//    /// The implementation behind the public methods AddPoint/AddPoints
//    /// </summary>
//    /// <param name="points">a set of points representing the last increment
//    /// in the moving of the erasing shape</param>
//    internal protected override void AddPointsCore(Point[] points)
//    {
//        System.Diagnostics.Debug.Assert((points != null) && (points.Length != 0));
//        System.Diagnostics.Debug.Assert(_erasingStroke != null);

//        // Move the shape through the new points and build the contour of the move.
//        _erasingStroke.MoveTo(points);
//        Rect erasingBounds = _erasingStroke.Bounds;
//        if (erasingBounds.IsEmpty)
//        {
//            return;
//        }

//        StrokeCollection strokesHit = null;
//        if (StrokesHit != null)
//        {
//            // Test stroke by stroke and collect hits.
//            foreach (StrokeInfo strokeInfo in StrokeInfos)
//            {
//                // Skip strokes that have already been reported hit or which bounds
//                // don't intersect with the bounds of the erasing stroke.
//                if ((strokeInfo.IsHit == false) && erasingBounds.IntersectsWith(strokeInfo.StrokeBounds)
//                    && _erasingStroke.HitTest(StrokeNodeIterator.GetIterator(strokeInfo.Stroke, strokeInfo.Overrides)))
//                {
//                    if (strokesHit == null)
//                    {
//                        strokesHit = new StrokeCollection();
//                    }
//                    strokesHit.Add(strokeInfo.Stroke);
//                    strokeInfo.IsHit = true;
//                }
//            }
//        }

//        // Raise StrokesHitChanged event if any strokes have been hit and there're listeners to the event.
//        if (strokesHit != null)
//        {
//            System.Diagnostics.Debug.Assert(strokesHit.Count != 0);
//            OnStrokesHit(new StrokesHitEventArgs(strokesHit));
//        }
//    }

//    #endregion

//    #region Fields

//    private ErasingStroke _erasingStroke;

//    #endregion
//}

//#endregion

//public delegate void StrokesHitEventHandler(object sender, StrokesHitEventArgs e);

//public class StrokesHitEventArgs : EventArgs
//{
//    internal StrokesHitEventArgs(StrokeCollection hitStrokes)
//    {
//        System.Diagnostics.Debug.Assert(hitStrokes != null && hitStrokes.Count > 0);
//        _hitStrokes = hitStrokes;
//    }

//    /// <summary>
//    ///
//    /// </summary>
//    public StrokeCollection HitStrokes
//    {
//        get { return _hitStrokes; }
//    }

//    private StrokeCollection _hitStrokes;
//}

//#endregion