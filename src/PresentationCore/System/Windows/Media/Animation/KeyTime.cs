// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Media.Animation;

[TypeConverter(typeof(KeyTimeConverter))]
public struct KeyTime : IEquatable<KeyTime>
{
    private object _value;


    public static KeyTime FromPercent(double percent)
    {
        if (percent is < 0.0 or > 1.0)
            throw new ArgumentOutOfRangeException(nameof(percent),
                SR.Format(SR.Animation_KeyTime_InvalidPercentValue, percent));

        KeyTime keyTime = new()
        {
            _value = percent,
            Type = KeyTimeType.Percent
        };

        return keyTime;
    }

    public static KeyTime FromTimeSpan(TimeSpan timeSpan)
    {
        if (timeSpan < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(timeSpan),
                SR.Format(SR.Animation_KeyTime_LessThanZero, timeSpan));

        KeyTime keyTime = new()
        {
            _value = timeSpan,
            Type = KeyTimeType.TimeSpan
        };

        return keyTime;
    }

    public static KeyTime Uniform
    {
        get
        {
            KeyTime keyTime = new()
            {
                Type = KeyTimeType.Uniform
            };

            return keyTime;
        }
    }

    public static KeyTime Paced
    {
        get
        {
            KeyTime keyTime = new()
            {
                Type = KeyTimeType.Paced
            };

            return keyTime;
        }
    }


    public static bool Equals(KeyTime keyTime1, KeyTime keyTime2)
    {
        if (keyTime1.Type == keyTime2.Type)
        {
            switch (keyTime1.Type)
            {
                case KeyTimeType.Uniform:
                    break;

                case KeyTimeType.Paced:
                    break;

                case KeyTimeType.Percent:
                    if ((double)keyTime1._value != (double)keyTime2._value) return false;
                    break;

                case KeyTimeType.TimeSpan:
                    if ((TimeSpan)keyTime1._value != (TimeSpan)keyTime2._value) return false;
                    break;
            }

            return true;
        }

        return false;
    }

    public static bool operator ==(KeyTime keyTime1, KeyTime keyTime2)
    {
        return Equals(keyTime1, keyTime2);
    }

    public static bool operator !=(KeyTime keyTime1, KeyTime keyTime2)
    {
        return !Equals(keyTime1, keyTime2);
    }


    public bool Equals(KeyTime value)
    {
        return Equals(this, value);
    }


    public override bool Equals(object value)
    {
        if (value is null
            or not KeyTime)
            return false;

        return this == (KeyTime)value;
    }

    public override int GetHashCode()
    {
        // If we don't have a value (uniform, or paced) then use the type
        // to determine the hash code
        if (_value != null) return _value.GetHashCode();

        return Type.GetHashCode();
    }

    public override string ToString()
    {
        KeyTimeConverter converter = new();

        return converter.ConvertToString(this);
    }


    public static implicit operator KeyTime(TimeSpan timeSpan)
    {
        return FromTimeSpan(timeSpan);
    }


    public TimeSpan TimeSpan
    {
        get
        {
            if (Type == KeyTimeType.TimeSpan) return (TimeSpan)_value;

            throw new InvalidOperationException();
        }
    }

    public double Percent
    {
        get
        {
            if (Type == KeyTimeType.Percent) return (double)_value;

            throw new InvalidOperationException();
        }
    }

    public KeyTimeType Type { get; private set; }
}