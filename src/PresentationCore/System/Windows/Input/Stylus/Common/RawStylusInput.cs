// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media;

namespace System.Windows.Input.StylusPlugIns;

public class RawStylusInput
{
    private RawStylusInputCustomDataList _customData;
    private StylusPointCollection _stylusPoints;

    internal RawStylusInput(
        RawStylusInputReport report,
        GeneralTransform tabletToElementTransform,
        StylusPlugInCollection targetPlugInCollection)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (tabletToElementTransform.Inverse == null)
            throw new ArgumentException(SR.Stylus_MatrixNotInvertable, nameof(tabletToElementTransform));
        ArgumentNullException.ThrowIfNull(targetPlugInCollection);

        // We should always see this GeneralTransform is frozen since we access this from multiple threads.
        Debug.Assert(tabletToElementTransform.IsFrozen);
        Report = report;
        ElementTransform = tabletToElementTransform;
        Target = targetPlugInCollection;
    }

    public int StylusDeviceId => Report.StylusDeviceId;

    public int TabletDeviceId => Report.TabletDeviceId;

    public int Timestamp => Report.Timestamp;

    internal bool StylusPointsModified => _stylusPoints != null;

    internal StylusPlugInCollection Target { get; }

    internal RawStylusInputReport Report { get; }

    internal GeneralTransform ElementTransform { get; }

    internal RawStylusInputCustomDataList CustomDataList
    {
        get
        {
            _customData ??= new RawStylusInputCustomDataList();
            return _customData;
        }
    }

    internal StylusPlugIn CurrentNotifyPlugIn { get; set; }

    public StylusPointCollection GetStylusPoints()
    {
        return GetStylusPoints(Transform.Identity);
    }

    internal StylusPointCollection GetStylusPoints(GeneralTransform transform)
    {
        if (_stylusPoints == null)
        {
            GeneralTransformGroup group = new();
            if (StylusDeviceId == 0)
                // Only do this for the Mouse
                group.Children.Add(new MatrixTransform(Report.InputSource.CompositionTarget.TransformFromDevice));
            group.Children.Add(ElementTransform);
            if (transform != null) group.Children.Add(transform);
            return new StylusPointCollection(Report.StylusPointDescription, Report.GetRawPacketData(), group,
                Matrix.Identity);
        }

        return _stylusPoints.Clone(transform, _stylusPoints.Description);
    }

    public void SetStylusPoints(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);

        if (!StylusPointDescription.AreCompatible(stylusPoints.Description,
                Report.StylusPointDescription))
            throw new ArgumentException(SR.IncompatibleStylusPointDescriptions, nameof(stylusPoints));
        if (stylusPoints.Count == 0)
            throw new ArgumentException(SR.Stylus_StylusPointsCantBeEmpty, nameof(stylusPoints));

        _stylusPoints = stylusPoints.Clone();
    }

    public void NotifyWhenProcessed(object callbackData)
    {
        if (CurrentNotifyPlugIn == null) throw new InvalidOperationException(SR.Stylus_CanOnlyCallForDownMoveOrUp);
        _customData ??= new RawStylusInputCustomDataList();
        _customData.Add(new RawStylusInputCustomData(CurrentNotifyPlugIn, callbackData));
    }
}