// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public struct StylusPoint : IEquatable<StylusPoint>
{
    internal const float DefaultPressure = 0.5f;


    private double _x;
    private double _y;
    private float _pressureFactor;
    private int[] _additionalValues;
    private StylusPointDescription _stylusPointDescription;

    public StylusPoint(double x, double y)
        : this(x, y, DefaultPressure, null, null, false, false)
    {
    }

    public StylusPoint(double x, double y, float pressureFactor)
        : this(x, y, pressureFactor, null, null, false, true)
    {
    }


    public StylusPoint(double x, double y, float pressureFactor, StylusPointDescription stylusPointDescription,
        int[] additionalValues)
        : this(x, y, pressureFactor, stylusPointDescription, additionalValues, true, true)
    {
    }

    internal StylusPoint(
        double x,
        double y,
        float pressureFactor,
        StylusPointDescription stylusPointDescription,
        int[] additionalValues,
        bool validateAdditionalData,
        bool validatePressureFactor)
    {
        if (double.IsNaN(x)) throw new ArgumentOutOfRangeException(nameof(x), SR.InvalidStylusPointXYNaN);
        if (double.IsNaN(y)) throw new ArgumentOutOfRangeException(nameof(y), SR.InvalidStylusPointXYNaN);


        //we don't validate pressure when called by StylusPointDescription.Reformat
        if (validatePressureFactor &&
            (pressureFactor == float.NaN || pressureFactor < 0.0f || pressureFactor > 1.0f))
            throw new ArgumentOutOfRangeException(nameof(pressureFactor), SR.InvalidPressureValue);
        //
        // only accept values between MaxXY and MinXY
        // we don't throw when passed a value outside of that range, we just silently trunctate
        //
        _x = GetClampedXYValue(x);
        _y = GetClampedXYValue(y);
        _stylusPointDescription = stylusPointDescription;
        _additionalValues = additionalValues;
        _pressureFactor = pressureFactor;

        if (validateAdditionalData)
        {
            //
            // called from the public verbose ctor
            //
            ArgumentNullException.ThrowIfNull(stylusPointDescription);

            //
            // additionalValues can be null if PropertyCount == 3 (X, Y, P)
            //
            if (stylusPointDescription.PropertyCount > StylusPointDescription.RequiredCountOfProperties)
                ArgumentNullException.ThrowIfNull(additionalValues);

            if (additionalValues != null)
            {
                var properties
                    = stylusPointDescription.GetStylusPointProperties();

                var expectedAdditionalValues =
                    properties.Count - StylusPointDescription.RequiredCountOfProperties; //for x, y, pressure
                if (additionalValues.Length != expectedAdditionalValues)
                    throw new ArgumentException(SR.InvalidAdditionalDataForStylusPoint, nameof(additionalValues));

                //
                // any buttons passed in must each be in their own int.  We need to 
                // pack them all into one int here
                //
                var newAdditionalValues =
                    new int[stylusPointDescription.GetExpectedAdditionalDataCount()];

                _additionalValues = newAdditionalValues;
                for (int i = StylusPointDescription.RequiredCountOfProperties, j = 0; i < properties.Count; i++, j++)
                    //
                    // use SetPropertyValue, it validates buttons, but does not copy the 
                    // int[] on writes (since we pass the bool flag)
                    //
                    SetPropertyValue(properties[i], additionalValues[j], false);
            }
        }
    }


    public static readonly double MaxXY = 81164736.28346430d;

    public static readonly double MinXY = -81164736.32125960d;

    public double X
    {
        get => _x;
        set
        {
            if (double.IsNaN(value)) throw new ArgumentOutOfRangeException("X", SR.InvalidStylusPointXYNaN);
            //
            // only accept values between MaxXY and MinXY
            // we don't throw when passed a value outside of that range, we just silently trunctate
            //
            _x = GetClampedXYValue(value);
        }
    }

    public double Y
    {
        get => _y;
        set
        {
            if (double.IsNaN(value)) throw new ArgumentOutOfRangeException("Y", SR.InvalidStylusPointXYNaN);
            //
            // only accept values between MaxXY and MinXY
            // we don't throw when passed a value outside of that range, we just silently trunctate
            //
            _y = GetClampedXYValue(value);
        }
    }

    public float PressureFactor
    {
        get
        {
            //
            // note that pressure can be stored a > 1 or < 0. 
            // we need to clamp if this is the case
            //
            if (_pressureFactor > 1.0f) return 1.0f;
            if (_pressureFactor < 0.0f) return 0.0f;
            return _pressureFactor;
        }
        set
        {
            if (value is < 0.0f or > 1.0f)
                throw new ArgumentOutOfRangeException("PressureFactor", SR.InvalidPressureValue);
            _pressureFactor = value;
        }
    }

    public StylusPointDescription Description
    {
        get
        {
            if (null == _stylusPointDescription)
                // this can happen when you call new StylusPoint() 
                // a few of the ctor's lazy init this as well
                _stylusPointDescription = new StylusPointDescription();
            return _stylusPointDescription;
        }
        internal set
        {
            //
            // called by StylusPointCollection.Add / Set
            // to replace the StylusPoint.Description with the collections.
            //
            Debug.Assert(value != null &&
                         StylusPointDescription.AreCompatible(value, Description));

            _stylusPointDescription = value;
        }
    }

    public bool HasProperty(StylusPointProperty stylusPointProperty)
    {
        return Description.HasProperty(stylusPointProperty);
    }

    public int GetPropertyValue(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        if (stylusPointProperty.Id == StylusPointPropertyIds.X) return (int)_x;

        if (stylusPointProperty.Id == StylusPointPropertyIds.Y) return (int)_y;

        if (stylusPointProperty.Id == StylusPointPropertyIds.NormalPressure)
        {
            var info =
                Description.GetPropertyInfo(StylusPointProperties.NormalPressure);

            var max = info.Maximum;
            return (int)(_pressureFactor * max);
        }

        var propertyIndex = Description.GetPropertyIndex(stylusPointProperty.Id);
        if (-1 == propertyIndex)
            throw new ArgumentException(SR.InvalidStylusPointProperty, nameof(stylusPointProperty));
        if (stylusPointProperty.IsButton)
        {
            //
            // we get button data from a single int in the array
            //
            var buttonData = _additionalValues[^1];
            var buttonBitPosition = Description.GetButtonBitPosition(stylusPointProperty);
            var bit = 1 << buttonBitPosition;
            if ((buttonData & bit) != 0) return 1;

            return 0;
        }

        return _additionalValues[propertyIndex - 3];
    }

    public void SetPropertyValue(StylusPointProperty stylusPointProperty, int value)
    {
        SetPropertyValue(stylusPointProperty, value, true);
    }

    internal void SetPropertyValue(StylusPointProperty stylusPointProperty, int value, bool copyBeforeWrite)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        if (stylusPointProperty.Id == StylusPointPropertyIds.X)
        {
            var dVal = (double)value;
            //
            // only accept values between MaxXY and MinXY
            // we don't throw when passed a value outside of that range, we just silently trunctate
            //
            _x = GetClampedXYValue(dVal);
        }
        else if (stylusPointProperty.Id == StylusPointPropertyIds.Y)
        {
            var dVal = (double)value;
            //
            // only accept values between MaxXY and MinXY
            // we don't throw when passed a value outside of that range, we just silently trunctate
            //
            _y = GetClampedXYValue(dVal);
        }
        else if (stylusPointProperty.Id == StylusPointPropertyIds.NormalPressure)
        {
            var info =
                Description.GetPropertyInfo(StylusPointProperties.NormalPressure);

            var min = info.Minimum;
            var max = info.Maximum;
            if (max == 0)
                _pressureFactor = 0.0f;
            else
                _pressureFactor = Convert.ToSingle(min + value) / Convert.ToSingle(max);
        }
        else
        {
            var propertyIndex = Description.GetPropertyIndex(stylusPointProperty.Id);
            if (-1 == propertyIndex) throw new ArgumentException(SR.InvalidStylusPointProperty, "propertyId");
            if (stylusPointProperty.IsButton)
            {
                if (value is < 0 or > 1)
                    throw new ArgumentOutOfRangeException(nameof(value), SR.InvalidMinMaxForButton);

                if (copyBeforeWrite) CopyAdditionalData();

                //
                // we get button data from a single int in the array
                //
                var buttonData = _additionalValues[^1];
                var buttonBitPosition = Description.GetButtonBitPosition(stylusPointProperty);
                var bit = 1 << buttonBitPosition;
                if (value == 0)
                    //turn the bit off
                    buttonData &= ~bit;
                else
                    //turn the bit on
                    buttonData |= bit;
                _additionalValues[^1] = buttonData;
            }
            else
            {
                if (copyBeforeWrite) CopyAdditionalData();
                _additionalValues[propertyIndex - 3] = value;
            }
        }
    }

    public static explicit operator Point(StylusPoint stylusPoint)
    {
        return new Point(stylusPoint.X, stylusPoint.Y);
    }

    public Point ToPoint()
    {
        return new Point(X, Y);
    }


    public static bool operator ==(StylusPoint stylusPoint1, StylusPoint stylusPoint2)
    {
        return Equals(stylusPoint1, stylusPoint2);
    }

    public static bool operator !=(StylusPoint stylusPoint1, StylusPoint stylusPoint2)
    {
        return !Equals(stylusPoint1, stylusPoint2);
    }

    public static bool Equals(StylusPoint stylusPoint1, StylusPoint stylusPoint2)
    {
        //
        // do the cheap comparison first
        //
        var membersEqual =
            stylusPoint1._x == stylusPoint2._x &&
            stylusPoint1._y == stylusPoint2._y &&
            stylusPoint1._pressureFactor == stylusPoint2._pressureFactor;

        if (!membersEqual) return false;

        //
        // before we go checking the descriptions... check to see if both additionalData's are null
        // we can infer that the SPD's are just X,Y,P and that they are compatible.
        //
        if (stylusPoint1._additionalValues == null &&
            stylusPoint2._additionalValues == null)
        {
            Debug.Assert(StylusPointDescription.AreCompatible(stylusPoint1.Description, stylusPoint2.Description));
            return true;
        }

        //
        // ok, the members are equal.  compare the description and then additional data
        //
        if (ReferenceEquals(stylusPoint1.Description, stylusPoint2.Description) ||
            StylusPointDescription.AreCompatible(stylusPoint1.Description, stylusPoint2.Description))
        {
            //
            // descriptions match and there are equal numbers of additional values
            // let's check the values
            //
            for (var x = 0; x < stylusPoint1._additionalValues.Length; x++)
                if (stylusPoint1._additionalValues[x] != stylusPoint2._additionalValues[x])
                    return false;

            //
            // Ok, ok already, we're equal
            //
            return true;
        }

        return false;
    }

    public override bool Equals(object o)
    {
        if (o is null or not StylusPoint) return false;

        var value = (StylusPoint)o;
        return Equals(this, value);
    }

    public bool Equals(StylusPoint value)
    {
        return Equals(this, value);
    }

    public override int GetHashCode()
    {
        var hash =
            _x.GetHashCode() ^
            _y.GetHashCode() ^
            _pressureFactor.GetHashCode();

        if (_stylusPointDescription != null) hash ^= _stylusPointDescription.GetHashCode();

        if (_additionalValues != null)
            for (var x = 0; x < _additionalValues.Length; x++)
                hash ^= _additionalValues[x]; //don't call GetHashCode on integers, it just returns the int

        return hash;
    }

    internal int[] GetAdditionalData()
    {
        //return a direct ref
        return _additionalValues;
    }

    internal float GetUntruncatedPressureFactor()
    {
        return _pressureFactor;
    }

    internal int[] GetPacketData()
    {
        var count = 2; //x, y
        if (_additionalValues != null) count += _additionalValues.Length;
        if (Description.ContainsTruePressure) count++;
        var data = new int[count];
        data[0] = (int)_x;
        data[1] = (int)_y;
        var startIndex = 2;
        if (Description.ContainsTruePressure)
        {
            startIndex = 3;
            data[2] = GetPropertyValue(StylusPointProperties.NormalPressure);
        }

        if (_additionalValues != null)
            for (var x = 0; x < _additionalValues.Length; x++)
                data[x + startIndex] = _additionalValues[x];

        return data;
    }

    internal bool HasDefaultPressure => _pressureFactor == DefaultPressure;

    private void CopyAdditionalData()
    {
        _additionalValues = (int[])_additionalValues?.Clone();
    }

    private static double GetClampedXYValue(double xyValue)
    {
        if (xyValue > MaxXY) return MaxXY;
        if (xyValue < MinXY) return MinXY;

        return xyValue;
    }
}