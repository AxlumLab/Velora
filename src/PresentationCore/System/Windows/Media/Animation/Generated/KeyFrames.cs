// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

public abstract class BooleanKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(BooleanKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(bool),
            typeof(BooleanKeyFrame),
            new PropertyMetadata());

    protected BooleanKeyFrame()
    {
    }

    protected BooleanKeyFrame(bool value)
        : this()
    {
        Value = value;
    }

    protected BooleanKeyFrame(bool value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public bool Value
    {
        get => (bool)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (bool)value;
    }


    public bool InterpolateValue(
        bool baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract bool InterpolateValueCore(
        bool baseValue,
        double keyFrameProgress);
}

public abstract class ByteKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(ByteKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(byte),
            typeof(ByteKeyFrame),
            new PropertyMetadata());

    protected ByteKeyFrame()
    {
    }

    protected ByteKeyFrame(byte value)
        : this()
    {
        Value = value;
    }

    protected ByteKeyFrame(byte value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public byte Value
    {
        get => (byte)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (byte)value;
    }


    public byte InterpolateValue(
        byte baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract byte InterpolateValueCore(
        byte baseValue,
        double keyFrameProgress);
}

public abstract class CharKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(CharKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(char),
            typeof(CharKeyFrame),
            new PropertyMetadata());

    protected CharKeyFrame()
    {
    }

    protected CharKeyFrame(char value)
        : this()
    {
        Value = value;
    }

    protected CharKeyFrame(char value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public char Value
    {
        get => (char)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (char)value;
    }


    public char InterpolateValue(
        char baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract char InterpolateValueCore(
        char baseValue,
        double keyFrameProgress);
}

public abstract class ColorKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(ColorKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Color),
            typeof(ColorKeyFrame),
            new PropertyMetadata());

    protected ColorKeyFrame()
    {
    }

    protected ColorKeyFrame(Color value)
        : this()
    {
        Value = value;
    }

    protected ColorKeyFrame(Color value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Color Value
    {
        get => (Color)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Color)value;
    }


    public Color InterpolateValue(
        Color baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Color InterpolateValueCore(
        Color baseValue,
        double keyFrameProgress);
}

public abstract class DecimalKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(DecimalKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(decimal),
            typeof(DecimalKeyFrame),
            new PropertyMetadata());

    protected DecimalKeyFrame()
    {
    }

    protected DecimalKeyFrame(decimal value)
        : this()
    {
        Value = value;
    }

    protected DecimalKeyFrame(decimal value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public decimal Value
    {
        get => (decimal)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (decimal)value;
    }


    public decimal InterpolateValue(
        decimal baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract decimal InterpolateValueCore(
        decimal baseValue,
        double keyFrameProgress);
}

public abstract class DoubleKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(DoubleKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(double),
            typeof(DoubleKeyFrame),
            new PropertyMetadata());

    protected DoubleKeyFrame()
    {
    }

    protected DoubleKeyFrame(double value)
        : this()
    {
        Value = value;
    }

    protected DoubleKeyFrame(double value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (double)value;
    }


    public double InterpolateValue(
        double baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract double InterpolateValueCore(
        double baseValue,
        double keyFrameProgress);
}

public abstract class Int16KeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(Int16KeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(short),
            typeof(Int16KeyFrame),
            new PropertyMetadata());

    protected Int16KeyFrame()
    {
    }

    protected Int16KeyFrame(short value)
        : this()
    {
        Value = value;
    }

    protected Int16KeyFrame(short value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public short Value
    {
        get => (short)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (short)value;
    }


    public short InterpolateValue(
        short baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract short InterpolateValueCore(
        short baseValue,
        double keyFrameProgress);
}

public abstract class Int32KeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(Int32KeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(int),
            typeof(Int32KeyFrame),
            new PropertyMetadata());

    protected Int32KeyFrame()
    {
    }

    protected Int32KeyFrame(int value)
        : this()
    {
        Value = value;
    }

    protected Int32KeyFrame(int value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (int)value;
    }


    public int InterpolateValue(
        int baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract int InterpolateValueCore(
        int baseValue,
        double keyFrameProgress);
}

public abstract class Int64KeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(Int64KeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(long),
            typeof(Int64KeyFrame),
            new PropertyMetadata());

    protected Int64KeyFrame()
    {
    }

    protected Int64KeyFrame(long value)
        : this()
    {
        Value = value;
    }

    protected Int64KeyFrame(long value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public long Value
    {
        get => (long)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (long)value;
    }


    public long InterpolateValue(
        long baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract long InterpolateValueCore(
        long baseValue,
        double keyFrameProgress);
}

public abstract class MatrixKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(MatrixKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Matrix),
            typeof(MatrixKeyFrame),
            new PropertyMetadata());

    protected MatrixKeyFrame()
    {
    }

    protected MatrixKeyFrame(Matrix value)
        : this()
    {
        Value = value;
    }

    protected MatrixKeyFrame(Matrix value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Matrix Value
    {
        get => (Matrix)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Matrix)value;
    }


    public Matrix InterpolateValue(
        Matrix baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Matrix InterpolateValueCore(
        Matrix baseValue,
        double keyFrameProgress);
}

public abstract class ObjectKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(ObjectKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(object),
            typeof(ObjectKeyFrame),
            new PropertyMetadata());

    protected ObjectKeyFrame()
    {
    }

    protected ObjectKeyFrame(object value)
        : this()
    {
        Value = value;
    }

    protected ObjectKeyFrame(object value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public object Value
    {
        get => GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = value;
    }


    public object InterpolateValue(
        object baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract object InterpolateValueCore(
        object baseValue,
        double keyFrameProgress);
}

public abstract class PointKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(PointKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Point),
            typeof(PointKeyFrame),
            new PropertyMetadata());

    protected PointKeyFrame()
    {
    }

    protected PointKeyFrame(Point value)
        : this()
    {
        Value = value;
    }

    protected PointKeyFrame(Point value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Point Value
    {
        get => (Point)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Point)value;
    }


    public Point InterpolateValue(
        Point baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Point InterpolateValueCore(
        Point baseValue,
        double keyFrameProgress);
}

public abstract class Point3DKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(Point3DKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Point3D),
            typeof(Point3DKeyFrame),
            new PropertyMetadata());

    protected Point3DKeyFrame()
    {
    }

    protected Point3DKeyFrame(Point3D value)
        : this()
    {
        Value = value;
    }

    protected Point3DKeyFrame(Point3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Point3D Value
    {
        get => (Point3D)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Point3D)value;
    }


    public Point3D InterpolateValue(
        Point3D baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Point3D InterpolateValueCore(
        Point3D baseValue,
        double keyFrameProgress);
}

public abstract class QuaternionKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(QuaternionKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Quaternion),
            typeof(QuaternionKeyFrame),
            new PropertyMetadata());

    protected QuaternionKeyFrame()
    {
    }

    protected QuaternionKeyFrame(Quaternion value)
        : this()
    {
        Value = value;
    }

    protected QuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Quaternion Value
    {
        get => (Quaternion)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Quaternion)value;
    }


    public Quaternion InterpolateValue(
        Quaternion baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Quaternion InterpolateValueCore(
        Quaternion baseValue,
        double keyFrameProgress);
}

public abstract class Rotation3DKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(Rotation3DKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Rotation3D),
            typeof(Rotation3DKeyFrame),
            new PropertyMetadata());

    protected Rotation3DKeyFrame()
    {
    }

    protected Rotation3DKeyFrame(Rotation3D value)
        : this()
    {
        Value = value;
    }

    protected Rotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Rotation3D Value
    {
        get => (Rotation3D)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Rotation3D)value;
    }


    public Rotation3D InterpolateValue(
        Rotation3D baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Rotation3D InterpolateValueCore(
        Rotation3D baseValue,
        double keyFrameProgress);
}

public abstract class RectKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(RectKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Rect),
            typeof(RectKeyFrame),
            new PropertyMetadata());

    protected RectKeyFrame()
    {
    }

    protected RectKeyFrame(Rect value)
        : this()
    {
        Value = value;
    }

    protected RectKeyFrame(Rect value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Rect Value
    {
        get => (Rect)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Rect)value;
    }


    public Rect InterpolateValue(
        Rect baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Rect InterpolateValueCore(
        Rect baseValue,
        double keyFrameProgress);
}

public abstract class SingleKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(SingleKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(float),
            typeof(SingleKeyFrame),
            new PropertyMetadata());

    protected SingleKeyFrame()
    {
    }

    protected SingleKeyFrame(float value)
        : this()
    {
        Value = value;
    }

    protected SingleKeyFrame(float value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public float Value
    {
        get => (float)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (float)value;
    }


    public float InterpolateValue(
        float baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract float InterpolateValueCore(
        float baseValue,
        double keyFrameProgress);
}

public abstract class SizeKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(SizeKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Size),
            typeof(SizeKeyFrame),
            new PropertyMetadata());

    protected SizeKeyFrame()
    {
    }

    protected SizeKeyFrame(Size value)
        : this()
    {
        Value = value;
    }

    protected SizeKeyFrame(Size value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Size Value
    {
        get => (Size)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Size)value;
    }


    public Size InterpolateValue(
        Size baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Size InterpolateValueCore(
        Size baseValue,
        double keyFrameProgress);
}

public abstract class StringKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(StringKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(string),
            typeof(StringKeyFrame),
            new PropertyMetadata());

    protected StringKeyFrame()
    {
    }

    protected StringKeyFrame(string value)
        : this()
    {
        Value = value;
    }

    protected StringKeyFrame(string value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (string)value;
    }


    public string InterpolateValue(
        string baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract string InterpolateValueCore(
        string baseValue,
        double keyFrameProgress);
}

public abstract class VectorKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(VectorKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Vector),
            typeof(VectorKeyFrame),
            new PropertyMetadata());

    protected VectorKeyFrame()
    {
    }

    protected VectorKeyFrame(Vector value)
        : this()
    {
        Value = value;
    }

    protected VectorKeyFrame(Vector value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Vector Value
    {
        get => (Vector)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Vector)value;
    }


    public Vector InterpolateValue(
        Vector baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Vector InterpolateValueCore(
        Vector baseValue,
        double keyFrameProgress);
}

public abstract class Vector3DKeyFrame : Freezable, IKeyFrame
{
    public static readonly DependencyProperty KeyTimeProperty =
        DependencyProperty.Register(
            "KeyTime",
            typeof(KeyTime),
            typeof(Vector3DKeyFrame),
            new PropertyMetadata(KeyTime.Uniform));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            "Value",
            typeof(Vector3D),
            typeof(Vector3DKeyFrame),
            new PropertyMetadata());

    protected Vector3DKeyFrame()
    {
    }

    protected Vector3DKeyFrame(Vector3D value)
        : this()
    {
        Value = value;
    }

    protected Vector3DKeyFrame(Vector3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public Vector3D Value
    {
        get => (Vector3D)GetValue(ValueProperty);
        set => SetValueInternal(ValueProperty, value);
    }

    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValueInternal(KeyTimeProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Vector3D)value;
    }


    public Vector3D InterpolateValue(
        Vector3D baseValue,
        double keyFrameProgress)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(keyFrameProgress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(keyFrameProgress, 1.0);

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }


    protected abstract Vector3D InterpolateValueCore(
        Vector3D baseValue,
        double keyFrameProgress);
}