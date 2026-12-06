// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using MS.Internal;

namespace System.Windows.Media.Animation;

[TypeConverter(typeof(KeySplineConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public class KeySpline : Freezable, IFormattable
{
    // constants
    private const double accuracy = .001; // 1/3 the desired accuracy in X
    private const double fuzz = .000001; // computational zero

    // Cached coefficients
    private double _Bx; // 3*points[0].X

    private double _By; // 3*points[0].Y
    private double _Cx; // 3*points[1].X
    private double _Cx_Bx; // 2*(Cx - Bx)
    private double _Cy; // 3*points[1].Y


    // This structure is way to large for, well, a structure.  I think the
    // animation class can allocate some data structures for calculation
    // purposes only when needed that this class can just hold the two
    // points and the bool.

    // Control points
    private Point _controlPoint1;
    private Point _controlPoint2;
    private bool _isDirty;
    private bool _isSpecified;

    // The parameter that corresponds to the most recent time
    private double _parameter;
    private double _three_Cx; // 3 - Cx

    public KeySpline()
    {
        _controlPoint1 = new Point(0.0, 0.0);
        _controlPoint2 = new Point(1.0, 1.0);
    }

    public KeySpline(double x1, double y1, double x2, double y2)
        : this(new Point(x1, y1), new Point(x2, y2))
    {
    }

    public KeySpline(Point controlPoint1, Point controlPoint2)
    {
        if (!IsValidControlPoint(controlPoint1))
            throw new ArgumentException(SR.Format(
                SR.Animation_KeySpline_InvalidValue,
                "controlPoint1",
                controlPoint1));

        if (!IsValidControlPoint(controlPoint2))
            throw new ArgumentException(SR.Format(
                SR.Animation_KeySpline_InvalidValue,
                "controlPoint2",
                controlPoint2));

        _controlPoint1 = controlPoint1;
        _controlPoint2 = controlPoint2;

        _isDirty = true;
    }


    public Point ControlPoint1
    {
        get
        {
            ReadPreamble();

            return _controlPoint1;
        }
        set
        {
            WritePreamble();

            if (value != _controlPoint1)
            {
                if (!IsValidControlPoint(value))
                    throw new ArgumentException(SR.Format(
                        SR.Animation_KeySpline_InvalidValue,
                        "ControlPoint1",
                        value));

                _controlPoint1 = value;

                WritePostscript();
            }
        }
    }

    public Point ControlPoint2
    {
        get
        {
            ReadPreamble();

            return _controlPoint2;
        }
        set
        {
            WritePreamble();

            if (value != _controlPoint2)
            {
                if (!IsValidControlPoint(value))
                    throw new ArgumentException(SR.Format(
                        SR.Animation_KeySpline_InvalidValue,
                        "ControlPoint2",
                        value));

                _controlPoint2 = value;

                WritePostscript();
            }
        }
    }

    string IFormattable.ToString(string format, IFormatProvider formatProvider)
    {
        ReadPreamble();

        return InternalConvertToString(format, formatProvider);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new KeySpline();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.CloneCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceKeySpline = (KeySpline)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CloneCommon(sourceKeySpline);
    }

    protected override void OnChanged()
    {
        _isDirty = true;

        base.OnChanged();
    }

    public double GetSplineProgress(double linearProgress)
    {
        ReadPreamble();

        if (_isDirty) Build();

        if (!_isSpecified) return linearProgress;

        SetParameterFromX(linearProgress);

        return GetBezierValue(_By, _Cy, _parameter);
    }


    private bool IsValidControlPoint(Point point)
    {
        return point.X is >= 0.0
            and <= 1.0;
    }

    private void Build()
    {
        Debug.Assert(_isDirty);

        if (_controlPoint1 == new Point(0, 0)
            && _controlPoint2 == new Point(1, 1))
        {
            // This KeySpline would have no effect on the progress.

            _isSpecified = false;
        }
        else
        {
            _isSpecified = true;

            _parameter = 0;

            // X coefficients
            _Bx = 3 * _controlPoint1.X;
            _Cx = 3 * _controlPoint2.X;
            _Cx_Bx = 2 * (_Cx - _Bx);
            _three_Cx = 3 - _Cx;

            // Y coefficients
            _By = 3 * _controlPoint1.Y;
            _Cy = 3 * _controlPoint2.Y;
        }

        _isDirty = false;
    }

    private static double GetBezierValue(double b, double c, double t)
    {
        var s = 1.0 - t;
        var t2 = t * t;

        return b * t * s * s + c * t2 * s + t2 * t;
    }

    private void GetXAndDx(double t, out double x, out double dx)
    {
        Debug.Assert(_isSpecified);

        var s = 1.0 - t;
        var t2 = t * t;
        var s2 = s * s;

        x = _Bx * t * s2 + _Cx * t2 * s + t2 * t;
        dx = _Bx * s2 + _Cx_Bx * s * t + _three_Cx * t2;
    }

    private void SetParameterFromX(double time)
    {
        Debug.Assert(_isSpecified);

        // Dynamic search interval to clamp with
        double bottom = 0;
        double top = 1;

        if (time == 0)
            _parameter = 0;
        else if (time == 1)
            _parameter = 1;
        else
            // Loop while improving the guess
            while (top - bottom > fuzz)
            {
                double absdx;

                // Get x and dx/dt at the current parameter
                GetXAndDx(_parameter, out var x, out var dx);
                absdx = Math.Abs(dx);

                // Clamp down the search interval, relying on the monotonicity of X(t)
                if (x > time)
                    top = _parameter; // because parameter > solution
                else
                    bottom = _parameter; // because parameter < solution

                // The desired accuracy is in ultimately in y, not in x, so the
                // accuracy needs to be multiplied by dx/dy = (dx/dt) / (dy/dt).
                // But dy/dt <=3, so we omit that
                if (Math.Abs(x - time) < accuracy * absdx) break; // We're there

                if (absdx > fuzz)
                {
                    // Nonzero derivative, use Newton-Raphson to obtain the next guess
                    var next = _parameter - (x - time) / dx;

                    // If next guess is out of the search interval then clamp it in
                    if (next >= top)
                        _parameter = (_parameter + top) / 2;
                    else if (next <= bottom)
                        _parameter = (_parameter + bottom) / 2;
                    else
                        // Next guess is inside the search interval, accept it
                        _parameter = next;
                }
                else // Zero derivative, halve the search interval
                {
                    _parameter = (bottom + top) / 2;
                }
            }
    }


    private void CloneCommon(KeySpline sourceKeySpline)
    {
        _controlPoint1 = sourceKeySpline._controlPoint1;
        _controlPoint2 = sourceKeySpline._controlPoint2;
        _isDirty = true;
    }


    public override string ToString()
    {
        ReadPreamble();

        return InternalConvertToString(null, null);
    }

    public string ToString(IFormatProvider formatProvider)
    {
        ReadPreamble();

        return InternalConvertToString(null, formatProvider);
    }

    internal string InternalConvertToString(string format, IFormatProvider formatProvider)
    {
        // Helper to get the numeric list separator for a given culture.
        var separator = TokenizerHelper.GetNumericListSeparator(formatProvider);

        return string.Format(
            formatProvider,
            "{1}{0}{2}",
            separator,
            _controlPoint1,
            _controlPoint2);
    }
}