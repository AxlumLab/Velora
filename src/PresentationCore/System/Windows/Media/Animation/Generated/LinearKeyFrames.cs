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

public class LinearByteKeyFrame : ByteKeyFrame
{
    public LinearByteKeyFrame()
    {
    }

    public LinearByteKeyFrame(byte value)
        : base(value)
    {
    }

    public LinearByteKeyFrame(byte value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearByteKeyFrame();
    }


    protected override byte InterpolateValueCore(byte baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateByte(baseValue, Value, keyFrameProgress);
    }
}

public class LinearColorKeyFrame : ColorKeyFrame
{
    public LinearColorKeyFrame()
    {
    }

    public LinearColorKeyFrame(Color value)
        : base(value)
    {
    }

    public LinearColorKeyFrame(Color value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearColorKeyFrame();
    }


    protected override Color InterpolateValueCore(Color baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateColor(baseValue, Value, keyFrameProgress);
    }
}

public class LinearDecimalKeyFrame : DecimalKeyFrame
{
    public LinearDecimalKeyFrame()
    {
    }

    public LinearDecimalKeyFrame(decimal value)
        : base(value)
    {
    }

    public LinearDecimalKeyFrame(decimal value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearDecimalKeyFrame();
    }


    protected override decimal InterpolateValueCore(decimal baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateDecimal(baseValue, Value, keyFrameProgress);
    }
}

public class LinearDoubleKeyFrame : DoubleKeyFrame
{
    public LinearDoubleKeyFrame()
    {
    }

    public LinearDoubleKeyFrame(double value)
        : base(value)
    {
    }

    public LinearDoubleKeyFrame(double value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearDoubleKeyFrame();
    }


    protected override double InterpolateValueCore(double baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateDouble(baseValue, Value, keyFrameProgress);
    }
}

public class LinearInt16KeyFrame : Int16KeyFrame
{
    public LinearInt16KeyFrame()
    {
    }

    public LinearInt16KeyFrame(short value)
        : base(value)
    {
    }

    public LinearInt16KeyFrame(short value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearInt16KeyFrame();
    }


    protected override short InterpolateValueCore(short baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateInt16(baseValue, Value, keyFrameProgress);
    }
}

public class LinearInt32KeyFrame : Int32KeyFrame
{
    public LinearInt32KeyFrame()
    {
    }

    public LinearInt32KeyFrame(int value)
        : base(value)
    {
    }

    public LinearInt32KeyFrame(int value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearInt32KeyFrame();
    }


    protected override int InterpolateValueCore(int baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateInt32(baseValue, Value, keyFrameProgress);
    }
}

public class LinearInt64KeyFrame : Int64KeyFrame
{
    public LinearInt64KeyFrame()
    {
    }

    public LinearInt64KeyFrame(long value)
        : base(value)
    {
    }

    public LinearInt64KeyFrame(long value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearInt64KeyFrame();
    }


    protected override long InterpolateValueCore(long baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateInt64(baseValue, Value, keyFrameProgress);
    }
}

public class LinearPointKeyFrame : PointKeyFrame
{
    public LinearPointKeyFrame()
    {
    }

    public LinearPointKeyFrame(Point value)
        : base(value)
    {
    }

    public LinearPointKeyFrame(Point value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearPointKeyFrame();
    }


    protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolatePoint(baseValue, Value, keyFrameProgress);
    }
}

public class LinearPoint3DKeyFrame : Point3DKeyFrame
{
    public LinearPoint3DKeyFrame()
    {
    }

    public LinearPoint3DKeyFrame(Point3D value)
        : base(value)
    {
    }

    public LinearPoint3DKeyFrame(Point3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearPoint3DKeyFrame();
    }


    protected override Point3D InterpolateValueCore(Point3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolatePoint3D(baseValue, Value, keyFrameProgress);
    }
}

public partial class LinearQuaternionKeyFrame : QuaternionKeyFrame
{
    public LinearQuaternionKeyFrame()
    {
    }

    public LinearQuaternionKeyFrame(Quaternion value)
        : base(value)
    {
    }

    public LinearQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearQuaternionKeyFrame();
    }


    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateQuaternion(baseValue, Value, keyFrameProgress, UseShortestPath);
    }
}

public class LinearRotation3DKeyFrame : Rotation3DKeyFrame
{
    public LinearRotation3DKeyFrame()
    {
    }

    public LinearRotation3DKeyFrame(Rotation3D value)
        : base(value)
    {
    }

    public LinearRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearRotation3DKeyFrame();
    }


    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateRotation3D(baseValue, Value, keyFrameProgress);
    }
}

public class LinearRectKeyFrame : RectKeyFrame
{
    public LinearRectKeyFrame()
    {
    }

    public LinearRectKeyFrame(Rect value)
        : base(value)
    {
    }

    public LinearRectKeyFrame(Rect value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearRectKeyFrame();
    }


    protected override Rect InterpolateValueCore(Rect baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateRect(baseValue, Value, keyFrameProgress);
    }
}

public class LinearSingleKeyFrame : SingleKeyFrame
{
    public LinearSingleKeyFrame()
    {
    }

    public LinearSingleKeyFrame(float value)
        : base(value)
    {
    }

    public LinearSingleKeyFrame(float value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearSingleKeyFrame();
    }


    protected override float InterpolateValueCore(float baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateSingle(baseValue, Value, keyFrameProgress);
    }
}

public class LinearSizeKeyFrame : SizeKeyFrame
{
    public LinearSizeKeyFrame()
    {
    }

    public LinearSizeKeyFrame(Size value)
        : base(value)
    {
    }

    public LinearSizeKeyFrame(Size value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearSizeKeyFrame();
    }


    protected override Size InterpolateValueCore(Size baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateSize(baseValue, Value, keyFrameProgress);
    }
}

public class LinearVectorKeyFrame : VectorKeyFrame
{
    public LinearVectorKeyFrame()
    {
    }

    public LinearVectorKeyFrame(Vector value)
        : base(value)
    {
    }

    public LinearVectorKeyFrame(Vector value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearVectorKeyFrame();
    }


    protected override Vector InterpolateValueCore(Vector baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateVector(baseValue, Value, keyFrameProgress);
    }
}

public class LinearVector3DKeyFrame : Vector3DKeyFrame
{
    public LinearVector3DKeyFrame()
    {
    }

    public LinearVector3DKeyFrame(Vector3D value)
        : base(value)
    {
    }

    public LinearVector3DKeyFrame(Vector3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new LinearVector3DKeyFrame();
    }


    protected override Vector3D InterpolateValueCore(Vector3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress == 0.0) return baseValue;

        if (keyFrameProgress == 1.0) return Value;

        return AnimatedTypeHelpers.InterpolateVector3D(baseValue, Value, keyFrameProgress);
    }
}