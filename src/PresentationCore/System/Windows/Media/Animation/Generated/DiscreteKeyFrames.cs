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

public class DiscreteBooleanKeyFrame : BooleanKeyFrame
{
    public DiscreteBooleanKeyFrame()
    {
    }

    public DiscreteBooleanKeyFrame(bool value)
        : base(value)
    {
    }

    public DiscreteBooleanKeyFrame(bool value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteBooleanKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override bool InterpolateValueCore(bool baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteByteKeyFrame : ByteKeyFrame
{
    public DiscreteByteKeyFrame()
    {
    }

    public DiscreteByteKeyFrame(byte value)
        : base(value)
    {
    }

    public DiscreteByteKeyFrame(byte value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteByteKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override byte InterpolateValueCore(byte baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteCharKeyFrame : CharKeyFrame
{
    public DiscreteCharKeyFrame()
    {
    }

    public DiscreteCharKeyFrame(char value)
        : base(value)
    {
    }

    public DiscreteCharKeyFrame(char value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteCharKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override char InterpolateValueCore(char baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteColorKeyFrame : ColorKeyFrame
{
    public DiscreteColorKeyFrame()
    {
    }

    public DiscreteColorKeyFrame(Color value)
        : base(value)
    {
    }

    public DiscreteColorKeyFrame(Color value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteColorKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Color InterpolateValueCore(Color baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteDecimalKeyFrame : DecimalKeyFrame
{
    public DiscreteDecimalKeyFrame()
    {
    }

    public DiscreteDecimalKeyFrame(decimal value)
        : base(value)
    {
    }

    public DiscreteDecimalKeyFrame(decimal value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteDecimalKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override decimal InterpolateValueCore(decimal baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteDoubleKeyFrame : DoubleKeyFrame
{
    public DiscreteDoubleKeyFrame()
    {
    }

    public DiscreteDoubleKeyFrame(double value)
        : base(value)
    {
    }

    public DiscreteDoubleKeyFrame(double value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteDoubleKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override double InterpolateValueCore(double baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteInt16KeyFrame : Int16KeyFrame
{
    public DiscreteInt16KeyFrame()
    {
    }

    public DiscreteInt16KeyFrame(short value)
        : base(value)
    {
    }

    public DiscreteInt16KeyFrame(short value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteInt16KeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override short InterpolateValueCore(short baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteInt32KeyFrame : Int32KeyFrame
{
    public DiscreteInt32KeyFrame()
    {
    }

    public DiscreteInt32KeyFrame(int value)
        : base(value)
    {
    }

    public DiscreteInt32KeyFrame(int value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteInt32KeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override int InterpolateValueCore(int baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteInt64KeyFrame : Int64KeyFrame
{
    public DiscreteInt64KeyFrame()
    {
    }

    public DiscreteInt64KeyFrame(long value)
        : base(value)
    {
    }

    public DiscreteInt64KeyFrame(long value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteInt64KeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override long InterpolateValueCore(long baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteMatrixKeyFrame : MatrixKeyFrame
{
    public DiscreteMatrixKeyFrame()
    {
    }

    public DiscreteMatrixKeyFrame(Matrix value)
        : base(value)
    {
    }

    public DiscreteMatrixKeyFrame(Matrix value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteMatrixKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Matrix InterpolateValueCore(Matrix baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteObjectKeyFrame : ObjectKeyFrame
{
    public DiscreteObjectKeyFrame()
    {
    }

    public DiscreteObjectKeyFrame(object value)
        : base(value)
    {
    }

    public DiscreteObjectKeyFrame(object value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteObjectKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override object InterpolateValueCore(object baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscretePointKeyFrame : PointKeyFrame
{
    public DiscretePointKeyFrame()
    {
    }

    public DiscretePointKeyFrame(Point value)
        : base(value)
    {
    }

    public DiscretePointKeyFrame(Point value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscretePointKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscretePoint3DKeyFrame : Point3DKeyFrame
{
    public DiscretePoint3DKeyFrame()
    {
    }

    public DiscretePoint3DKeyFrame(Point3D value)
        : base(value)
    {
    }

    public DiscretePoint3DKeyFrame(Point3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscretePoint3DKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Point3D InterpolateValueCore(Point3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteQuaternionKeyFrame : QuaternionKeyFrame
{
    public DiscreteQuaternionKeyFrame()
    {
    }

    public DiscreteQuaternionKeyFrame(Quaternion value)
        : base(value)
    {
    }

    public DiscreteQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteQuaternionKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteRotation3DKeyFrame : Rotation3DKeyFrame
{
    public DiscreteRotation3DKeyFrame()
    {
    }

    public DiscreteRotation3DKeyFrame(Rotation3D value)
        : base(value)
    {
    }

    public DiscreteRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteRotation3DKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteRectKeyFrame : RectKeyFrame
{
    public DiscreteRectKeyFrame()
    {
    }

    public DiscreteRectKeyFrame(Rect value)
        : base(value)
    {
    }

    public DiscreteRectKeyFrame(Rect value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteRectKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Rect InterpolateValueCore(Rect baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteSingleKeyFrame : SingleKeyFrame
{
    public DiscreteSingleKeyFrame()
    {
    }

    public DiscreteSingleKeyFrame(float value)
        : base(value)
    {
    }

    public DiscreteSingleKeyFrame(float value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteSingleKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override float InterpolateValueCore(float baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteSizeKeyFrame : SizeKeyFrame
{
    public DiscreteSizeKeyFrame()
    {
    }

    public DiscreteSizeKeyFrame(Size value)
        : base(value)
    {
    }

    public DiscreteSizeKeyFrame(Size value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteSizeKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Size InterpolateValueCore(Size baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteStringKeyFrame : StringKeyFrame
{
    public DiscreteStringKeyFrame()
    {
    }

    public DiscreteStringKeyFrame(string value)
        : base(value)
    {
    }

    public DiscreteStringKeyFrame(string value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteStringKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override string InterpolateValueCore(string baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteVectorKeyFrame : VectorKeyFrame
{
    public DiscreteVectorKeyFrame()
    {
    }

    public DiscreteVectorKeyFrame(Vector value)
        : base(value)
    {
    }

    public DiscreteVectorKeyFrame(Vector value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteVectorKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Vector InterpolateValueCore(Vector baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}

public class DiscreteVector3DKeyFrame : Vector3DKeyFrame
{
    public DiscreteVector3DKeyFrame()
    {
    }

    public DiscreteVector3DKeyFrame(Vector3D value)
        : base(value)
    {
    }

    public DiscreteVector3DKeyFrame(Vector3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }


    protected override Freezable CreateInstanceCore()
    {
        return new DiscreteVector3DKeyFrame();
    }

    // We don't need to override CloneCore because it won't do anything


    protected override Vector3D InterpolateValueCore(Vector3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress < 1.0) return baseValue;

        return Value;
    }
}