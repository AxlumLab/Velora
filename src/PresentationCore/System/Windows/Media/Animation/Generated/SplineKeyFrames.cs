// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Media3D;
using MS.Internal.PresentationCore;

namespace System.Windows.Media.Animation;

public class SplineByteKeyFrame : ByteKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineByteKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineByteKeyFrame()
    {
    }

    public SplineByteKeyFrame(byte value)
        : this()
    {
        Value = value;
    }

    public SplineByteKeyFrame(byte value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineByteKeyFrame(byte value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineByteKeyFrame();
    }


    protected override byte InterpolateValueCore(byte baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateByte(baseValue, Value, splineProgress);
    }
}

public class SplineColorKeyFrame : ColorKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineColorKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineColorKeyFrame()
    {
    }

    public SplineColorKeyFrame(Color value)
        : this()
    {
        Value = value;
    }

    public SplineColorKeyFrame(Color value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineColorKeyFrame(Color value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineColorKeyFrame();
    }


    protected override Color InterpolateValueCore(Color baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateColor(baseValue, Value, splineProgress);
    }
}

public class SplineDecimalKeyFrame : DecimalKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineDecimalKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineDecimalKeyFrame()
    {
    }

    public SplineDecimalKeyFrame(decimal value)
        : this()
    {
        Value = value;
    }

    public SplineDecimalKeyFrame(decimal value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineDecimalKeyFrame(decimal value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineDecimalKeyFrame();
    }


    protected override decimal InterpolateValueCore(decimal baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateDecimal(baseValue, Value, splineProgress);
    }
}

public class SplineDoubleKeyFrame : DoubleKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineDoubleKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineDoubleKeyFrame()
    {
    }

    public SplineDoubleKeyFrame(double value)
        : this()
    {
        Value = value;
    }

    public SplineDoubleKeyFrame(double value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineDoubleKeyFrame(double value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineDoubleKeyFrame();
    }


    protected override double InterpolateValueCore(double baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateDouble(baseValue, Value, splineProgress);
    }
}

public class SplineInt16KeyFrame : Int16KeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineInt16KeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineInt16KeyFrame()
    {
    }

    public SplineInt16KeyFrame(short value)
        : this()
    {
        Value = value;
    }

    public SplineInt16KeyFrame(short value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineInt16KeyFrame(short value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineInt16KeyFrame();
    }


    protected override short InterpolateValueCore(short baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateInt16(baseValue, Value, splineProgress);
    }
}

public class SplineInt32KeyFrame : Int32KeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineInt32KeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineInt32KeyFrame()
    {
    }

    public SplineInt32KeyFrame(int value)
        : this()
    {
        Value = value;
    }

    public SplineInt32KeyFrame(int value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineInt32KeyFrame(int value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineInt32KeyFrame();
    }


    protected override int InterpolateValueCore(int baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateInt32(baseValue, Value, splineProgress);
    }
}

public class SplineInt64KeyFrame : Int64KeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineInt64KeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineInt64KeyFrame()
    {
    }

    public SplineInt64KeyFrame(long value)
        : this()
    {
        Value = value;
    }

    public SplineInt64KeyFrame(long value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineInt64KeyFrame(long value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineInt64KeyFrame();
    }


    protected override long InterpolateValueCore(long baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateInt64(baseValue, Value, splineProgress);
    }
}

public class SplinePointKeyFrame : PointKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplinePointKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplinePointKeyFrame()
    {
    }

    public SplinePointKeyFrame(Point value)
        : this()
    {
        Value = value;
    }

    public SplinePointKeyFrame(Point value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplinePointKeyFrame(Point value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplinePointKeyFrame();
    }


    protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolatePoint(baseValue, Value, splineProgress);
    }
}

public class SplinePoint3DKeyFrame : Point3DKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplinePoint3DKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplinePoint3DKeyFrame()
    {
    }

    public SplinePoint3DKeyFrame(Point3D value)
        : this()
    {
        Value = value;
    }

    public SplinePoint3DKeyFrame(Point3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplinePoint3DKeyFrame(Point3D value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplinePoint3DKeyFrame();
    }


    protected override Point3D InterpolateValueCore(Point3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolatePoint3D(baseValue, Value, splineProgress);
    }
}

public partial class SplineQuaternionKeyFrame : QuaternionKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineQuaternionKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineQuaternionKeyFrame()
    {
    }

    public SplineQuaternionKeyFrame(Quaternion value)
        : this()
    {
        Value = value;
    }

    public SplineQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineQuaternionKeyFrame(Quaternion value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineQuaternionKeyFrame();
    }


    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateQuaternion(baseValue, Value, splineProgress, UseShortestPath);
    }
}

public class SplineRotation3DKeyFrame : Rotation3DKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineRotation3DKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineRotation3DKeyFrame()
    {
    }

    public SplineRotation3DKeyFrame(Rotation3D value)
        : this()
    {
        Value = value;
    }

    public SplineRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineRotation3DKeyFrame(Rotation3D value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineRotation3DKeyFrame();
    }


    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateRotation3D(baseValue, Value, splineProgress);
    }
}

public class SplineRectKeyFrame : RectKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineRectKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineRectKeyFrame()
    {
    }

    public SplineRectKeyFrame(Rect value)
        : this()
    {
        Value = value;
    }

    public SplineRectKeyFrame(Rect value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineRectKeyFrame(Rect value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineRectKeyFrame();
    }


    protected override Rect InterpolateValueCore(Rect baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateRect(baseValue, Value, splineProgress);
    }
}

public class SplineSingleKeyFrame : SingleKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineSingleKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineSingleKeyFrame()
    {
    }

    public SplineSingleKeyFrame(float value)
        : this()
    {
        Value = value;
    }

    public SplineSingleKeyFrame(float value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineSingleKeyFrame(float value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineSingleKeyFrame();
    }


    protected override float InterpolateValueCore(float baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateSingle(baseValue, Value, splineProgress);
    }
}

public class SplineSizeKeyFrame : SizeKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineSizeKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineSizeKeyFrame()
    {
    }

    public SplineSizeKeyFrame(Size value)
        : this()
    {
        Value = value;
    }

    public SplineSizeKeyFrame(Size value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineSizeKeyFrame(Size value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineSizeKeyFrame();
    }


    protected override Size InterpolateValueCore(Size baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateSize(baseValue, Value, splineProgress);
    }
}

public class SplineVectorKeyFrame : VectorKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineVectorKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineVectorKeyFrame()
    {
    }

    public SplineVectorKeyFrame(Vector value)
        : this()
    {
        Value = value;
    }

    public SplineVectorKeyFrame(Vector value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineVectorKeyFrame(Vector value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineVectorKeyFrame();
    }


    protected override Vector InterpolateValueCore(Vector baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateVector(baseValue, Value, splineProgress);
    }
}

public class SplineVector3DKeyFrame : Vector3DKeyFrame
{
    public static readonly DependencyProperty KeySplineProperty =
        DependencyProperty.Register(
            "KeySpline",
            typeof(KeySpline),
            typeof(SplineVector3DKeyFrame),
            new PropertyMetadata(new KeySpline()));

    public SplineVector3DKeyFrame()
    {
    }

    public SplineVector3DKeyFrame(Vector3D value)
        : this()
    {
        Value = value;
    }

    public SplineVector3DKeyFrame(Vector3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public SplineVector3DKeyFrame(Vector3D value, KeyTime keyTime, KeySpline keySpline)
        : this()
    {
        ArgumentNullException.ThrowIfNull(keySpline);

        Value = value;
        KeyTime = keyTime;
        KeySpline = keySpline;
    }

    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SplineVector3DKeyFrame();
    }


    protected override Vector3D InterpolateValueCore(Vector3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        var splineProgress = KeySpline.GetSplineProgress(keyFrameProgress);

        return AnimatedTypeHelpers.InterpolateVector3D(baseValue, Value, splineProgress);
    }
}