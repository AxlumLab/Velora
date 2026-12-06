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

public class EasingByteKeyFrame : ByteKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingByteKeyFrame));

    public EasingByteKeyFrame()
    {
    }

    public EasingByteKeyFrame(byte value)
        : this()
    {
        Value = value;
    }

    public EasingByteKeyFrame(byte value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingByteKeyFrame(byte value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingByteKeyFrame();
    }


    protected override byte InterpolateValueCore(byte baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateByte(baseValue, Value, keyFrameProgress);
    }
}

public class EasingColorKeyFrame : ColorKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingColorKeyFrame));

    public EasingColorKeyFrame()
    {
    }

    public EasingColorKeyFrame(Color value)
        : this()
    {
        Value = value;
    }

    public EasingColorKeyFrame(Color value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingColorKeyFrame(Color value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingColorKeyFrame();
    }


    protected override Color InterpolateValueCore(Color baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateColor(baseValue, Value, keyFrameProgress);
    }
}

public class EasingDecimalKeyFrame : DecimalKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingDecimalKeyFrame));

    public EasingDecimalKeyFrame()
    {
    }

    public EasingDecimalKeyFrame(decimal value)
        : this()
    {
        Value = value;
    }

    public EasingDecimalKeyFrame(decimal value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingDecimalKeyFrame(decimal value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingDecimalKeyFrame();
    }


    protected override decimal InterpolateValueCore(decimal baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateDecimal(baseValue, Value, keyFrameProgress);
    }
}

public class EasingDoubleKeyFrame : DoubleKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingDoubleKeyFrame));

    public EasingDoubleKeyFrame()
    {
    }

    public EasingDoubleKeyFrame(double value)
        : this()
    {
        Value = value;
    }

    public EasingDoubleKeyFrame(double value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingDoubleKeyFrame(double value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingDoubleKeyFrame();
    }


    protected override double InterpolateValueCore(double baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateDouble(baseValue, Value, keyFrameProgress);
    }
}

public class EasingInt16KeyFrame : Int16KeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingInt16KeyFrame));

    public EasingInt16KeyFrame()
    {
    }

    public EasingInt16KeyFrame(short value)
        : this()
    {
        Value = value;
    }

    public EasingInt16KeyFrame(short value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingInt16KeyFrame(short value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingInt16KeyFrame();
    }


    protected override short InterpolateValueCore(short baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateInt16(baseValue, Value, keyFrameProgress);
    }
}

public class EasingInt32KeyFrame : Int32KeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingInt32KeyFrame));

    public EasingInt32KeyFrame()
    {
    }

    public EasingInt32KeyFrame(int value)
        : this()
    {
        Value = value;
    }

    public EasingInt32KeyFrame(int value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingInt32KeyFrame(int value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingInt32KeyFrame();
    }


    protected override int InterpolateValueCore(int baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateInt32(baseValue, Value, keyFrameProgress);
    }
}

public class EasingInt64KeyFrame : Int64KeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingInt64KeyFrame));

    public EasingInt64KeyFrame()
    {
    }

    public EasingInt64KeyFrame(long value)
        : this()
    {
        Value = value;
    }

    public EasingInt64KeyFrame(long value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingInt64KeyFrame(long value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingInt64KeyFrame();
    }


    protected override long InterpolateValueCore(long baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateInt64(baseValue, Value, keyFrameProgress);
    }
}

public class EasingPointKeyFrame : PointKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingPointKeyFrame));

    public EasingPointKeyFrame()
    {
    }

    public EasingPointKeyFrame(Point value)
        : this()
    {
        Value = value;
    }

    public EasingPointKeyFrame(Point value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingPointKeyFrame(Point value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingPointKeyFrame();
    }


    protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolatePoint(baseValue, Value, keyFrameProgress);
    }
}

public class EasingPoint3DKeyFrame : Point3DKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingPoint3DKeyFrame));

    public EasingPoint3DKeyFrame()
    {
    }

    public EasingPoint3DKeyFrame(Point3D value)
        : this()
    {
        Value = value;
    }

    public EasingPoint3DKeyFrame(Point3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingPoint3DKeyFrame(Point3D value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingPoint3DKeyFrame();
    }


    protected override Point3D InterpolateValueCore(Point3D baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolatePoint3D(baseValue, Value, keyFrameProgress);
    }
}

public partial class EasingQuaternionKeyFrame : QuaternionKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingQuaternionKeyFrame));

    public EasingQuaternionKeyFrame()
    {
    }

    public EasingQuaternionKeyFrame(Quaternion value)
        : this()
    {
        Value = value;
    }

    public EasingQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingQuaternionKeyFrame(Quaternion value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingQuaternionKeyFrame();
    }


    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateQuaternion(baseValue, Value, keyFrameProgress, UseShortestPath);
    }
}

public class EasingRotation3DKeyFrame : Rotation3DKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingRotation3DKeyFrame));

    public EasingRotation3DKeyFrame()
    {
    }

    public EasingRotation3DKeyFrame(Rotation3D value)
        : this()
    {
        Value = value;
    }

    public EasingRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingRotation3DKeyFrame(Rotation3D value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingRotation3DKeyFrame();
    }


    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateRotation3D(baseValue, Value, keyFrameProgress);
    }
}

public class EasingRectKeyFrame : RectKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingRectKeyFrame));

    public EasingRectKeyFrame()
    {
    }

    public EasingRectKeyFrame(Rect value)
        : this()
    {
        Value = value;
    }

    public EasingRectKeyFrame(Rect value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingRectKeyFrame(Rect value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingRectKeyFrame();
    }


    protected override Rect InterpolateValueCore(Rect baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateRect(baseValue, Value, keyFrameProgress);
    }
}

public class EasingSingleKeyFrame : SingleKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingSingleKeyFrame));

    public EasingSingleKeyFrame()
    {
    }

    public EasingSingleKeyFrame(float value)
        : this()
    {
        Value = value;
    }

    public EasingSingleKeyFrame(float value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingSingleKeyFrame(float value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingSingleKeyFrame();
    }


    protected override float InterpolateValueCore(float baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateSingle(baseValue, Value, keyFrameProgress);
    }
}

public class EasingSizeKeyFrame : SizeKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingSizeKeyFrame));

    public EasingSizeKeyFrame()
    {
    }

    public EasingSizeKeyFrame(Size value)
        : this()
    {
        Value = value;
    }

    public EasingSizeKeyFrame(Size value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingSizeKeyFrame(Size value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingSizeKeyFrame();
    }


    protected override Size InterpolateValueCore(Size baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateSize(baseValue, Value, keyFrameProgress);
    }
}

public class EasingVectorKeyFrame : VectorKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingVectorKeyFrame));

    public EasingVectorKeyFrame()
    {
    }

    public EasingVectorKeyFrame(Vector value)
        : this()
    {
        Value = value;
    }

    public EasingVectorKeyFrame(Vector value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingVectorKeyFrame(Vector value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingVectorKeyFrame();
    }


    protected override Vector InterpolateValueCore(Vector baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateVector(baseValue, Value, keyFrameProgress);
    }
}

public class EasingVector3DKeyFrame : Vector3DKeyFrame
{
    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeof(EasingVector3DKeyFrame));

    public EasingVector3DKeyFrame()
    {
    }

    public EasingVector3DKeyFrame(Vector3D value)
        : this()
    {
        Value = value;
    }

    public EasingVector3DKeyFrame(Vector3D value, KeyTime keyTime)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
    }

    public EasingVector3DKeyFrame(Vector3D value, KeyTime keyTime, IEasingFunction easingFunction)
        : this()
    {
        Value = value;
        KeyTime = keyTime;
        EasingFunction = easingFunction;
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new EasingVector3DKeyFrame();
    }


    protected override Vector3D InterpolateValueCore(Vector3D baseValue, double keyFrameProgress)
    {
        var easingFunction = EasingFunction;
        if (easingFunction != null) keyFrameProgress = easingFunction.Ease(keyFrameProgress);

        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateVector3D(baseValue, Value, keyFrameProgress);
    }
}