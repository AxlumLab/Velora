// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// This class is used to compress a Path to BAML.
//
//  At compile-time this api is called into to "flatten" graphics calls to a BinaryWriter
//  At run-time this api is called into to rehydrate the flattened graphics calls
//        via invoking methods on a supplied StreamGeometryContext.
//
//  Via this compression - we reduce the time spent parsing at startup, we create smaller baml,
//  and we reduce creation of temporary strings.
//

#if PBTCOMPILER
using MS.Internal.Markup;

namespace MS.Internal.Markup
#else
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace MS.Internal.Media;
#endif

internal class ParserStreamGeometryContext : StreamGeometryContext
{
    private enum ParserGeometryContextOpCodes : byte
    {
        BeginFigure = 0,
        LineTo = 1,
        QuadraticBezierTo = 2,
        BezierTo = 3,
        PolyLineTo = 4,
        PolyQuadraticBezierTo = 5,
        PolyBezierTo = 6,
        ArcTo = 7,
        Closed = 8,
        FillRule = 9
    }

    private const byte HighNibble = 0xF0;
    private const byte LowNibble = 0x0F;

    private const byte SetBool1 = 0x10; // 00010000
    private const byte SetBool2 = 0x20; // 00100000
    private const byte SetBool3 = 0x40; // 01000000
    private const byte SetBool4 = 0x80; // 10000000


    internal ParserStreamGeometryContext(BinaryWriter bw)
    {
        _bw = bw;
    }


#if PRESENTATION_CORE
    internal void SetFillRule(FillRule fillRule)
#else
    internal void SetFillRule(bool boolFillRule)
#endif
    {
#if PRESENTATION_CORE
        var boolFillRule = FillRuleToBool(fillRule);
#endif

        var packedByte = PackByte(ParserGeometryContextOpCodes.FillRule, boolFillRule, false);

        _bw.Write(packedByte);
    }


    public override void BeginFigure(Point startPoint, bool isFilled, bool isClosed)
    {
        //
        // We need to update the BeginFigure block of the last figure (if
        // there was one).
        //
        FinishFigure();

        _startPoint = startPoint;
        _isFilled = isFilled;
        _isClosed = isClosed;

        _figureStreamPosition = CurrentStreamPosition;

        //
        // This will be overwritten later when we start the next figure (i.e. when we're sure isClosed isn't
        // going to change). We write it out now to ensure that we reserve exactly the right amount of space.
        // Note that the number of bytes written is dependant on the particular value of startPoint, since
        // we can compress doubles when they are in fact integral.
        //
        SerializePointAndTwoBools(ParserGeometryContextOpCodes.BeginFigure, startPoint, isFilled, isClosed);
    }

    public override void LineTo(Point point, bool isStroked, bool isSmoothJoin)
    {
        SerializePointAndTwoBools(ParserGeometryContextOpCodes.LineTo, point, isStroked, isSmoothJoin);
    }

    public override void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
    {
        SerializePointAndTwoBools(ParserGeometryContextOpCodes.QuadraticBezierTo, point1, isStroked, isSmoothJoin);

        XamlSerializationHelper.WriteDouble(_bw, point2.X);
        XamlSerializationHelper.WriteDouble(_bw, point2.Y);
    }

    public override void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
    {
        SerializePointAndTwoBools(ParserGeometryContextOpCodes.BezierTo, point1, isStroked, isSmoothJoin);

        XamlSerializationHelper.WriteDouble(_bw, point2.X);
        XamlSerializationHelper.WriteDouble(_bw, point2.Y);

        XamlSerializationHelper.WriteDouble(_bw, point3.X);
        XamlSerializationHelper.WriteDouble(_bw, point3.Y);
    }

    public override void PolyLineTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        SerializeListOfPointsAndTwoBools(ParserGeometryContextOpCodes.PolyLineTo, points, isStroked, isSmoothJoin);
    }

    public override void PolyQuadraticBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        SerializeListOfPointsAndTwoBools(ParserGeometryContextOpCodes.PolyQuadraticBezierTo, points, isStroked,
            isSmoothJoin);
    }

    public override void PolyBezierTo(IList<Point> points, bool isStroked, bool isSmoothJoin)
    {
        SerializeListOfPointsAndTwoBools(ParserGeometryContextOpCodes.PolyBezierTo, points, isStroked, isSmoothJoin);
    }

#if PBTCOMPILER
    public override void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, bool sweepDirection, bool isStroked, bool isSmoothJoin)
#else
    public override void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc,
        SweepDirection sweepDirection, bool isStroked, bool isSmoothJoin)
#endif
    {
        SerializePointAndTwoBools(ParserGeometryContextOpCodes.ArcTo, point, isStroked, isSmoothJoin);

        //
        // Pack isLargeArc & sweepDirection into a single byte.
        //
        byte packMe = 0;
        if (isLargeArc) packMe = LowNibble;

#if PBTCOMPILER
        if (sweepDirection)
#else
        if (SweepToBool(sweepDirection))
#endif
            packMe |= HighNibble;

        _bw.Write(packMe);

        //
        // Write out Size & Rotation Angle.
        //
        XamlSerializationHelper.WriteDouble(_bw, size.Width);
        XamlSerializationHelper.WriteDouble(_bw, size.Height);
        XamlSerializationHelper.WriteDouble(_bw, rotationAngle);
    }

    internal bool FigurePending => _figureStreamPosition > -1;

    internal int CurrentStreamPosition => checked((int)_bw.Seek(0, SeekOrigin.Current));

    internal void FinishFigure()
    {
        if (FigurePending)
        {
            var currentOffset = CurrentStreamPosition;

            //
            // Go back and overwrite our existing begin figure block. See comment in BeginFigure.
            //
            _bw.Seek(_figureStreamPosition, SeekOrigin.Begin);
            SerializePointAndTwoBools(ParserGeometryContextOpCodes.BeginFigure, _startPoint, _isFilled, _isClosed);

            _bw.Seek(currentOffset, SeekOrigin.Begin);
        }
    }

    internal override void DisposeCore()
    {
    }

    internal override void SetClosedState(bool closed)
    {
        _isClosed = closed;
    }

    internal void MarkEOF()
    {
        //
        // We need to update the BeginFigure block of the last figure (if
        // there was one).
        //
        FinishFigure();
        _bw.Write((byte)ParserGeometryContextOpCodes.Closed);
    }

#if PRESENTATION_CORE
    internal static void Deserialize(BinaryReader br, StreamGeometryContext sc, StreamGeometry geometry)
    {
        var closed = false;
        byte currentByte;

        while (!closed)
        {
            currentByte = br.ReadByte();

            var opCode = UnPackOpCode(currentByte);

            switch (opCode)
            {
                case ParserGeometryContextOpCodes.FillRule:
                    DeserializeFillRule(br, currentByte, geometry);
                    break;

                case ParserGeometryContextOpCodes.BeginFigure:
                    DeserializeBeginFigure(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.LineTo:
                    DeserializeLineTo(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.QuadraticBezierTo:
                    DeserializeQuadraticBezierTo(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.BezierTo:
                    DeserializeBezierTo(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.PolyLineTo:
                    DeserializePolyLineTo(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.PolyQuadraticBezierTo:
                    DeserializePolyQuadraticBezierTo(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.PolyBezierTo:
                    DeserializePolyBezierTo(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.ArcTo:
                    DeserializeArcTo(br, currentByte, sc);
                    break;

                case ParserGeometryContextOpCodes.Closed:
                    closed = true;
                    break;
            }
        }
    }
#endif


    //
    // Deserialization Methods.
    //
    // These are only required at "runtime" - therefore only in PRESENTATION_CORE
    //

#if PRESENTATION_CORE

    private static void DeserializeFillRule(BinaryReader br, byte firstByte, StreamGeometry geometry)
    {
        FillRule fillRule;

        UnPackBools(firstByte, out var boolFillRule, out var unused);

        fillRule = BoolToFillRule(boolFillRule);

        geometry.FillRule = fillRule;
    }

    private static void DeserializeBeginFigure(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        DeserializePointAndTwoBools(br, firstByte, out var point, out var isFilled, out var isClosed);

        sc.BeginFigure(point, isFilled, isClosed);
    }

    private static void DeserializeLineTo(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        DeserializePointAndTwoBools(br, firstByte, out var point, out var isStroked, out var isSmoothJoin);

        sc.LineTo(point, isStroked, isSmoothJoin);
    }

    private static void DeserializeQuadraticBezierTo(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        Point point2 = new();

        DeserializePointAndTwoBools(br, firstByte, out var point1, out var isStroked, out var isSmoothJoin);

        point2.X = XamlSerializationHelper.ReadDouble(br);
        point2.Y = XamlSerializationHelper.ReadDouble(br);

        sc.QuadraticBezierTo(point1, point2, isStroked, isSmoothJoin);
    }

    private static void DeserializeBezierTo(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        Point point2 = new();
        Point point3 = new();


        DeserializePointAndTwoBools(br, firstByte, out var point1, out var isStroked, out var isSmoothJoin);

        point2.X = XamlSerializationHelper.ReadDouble(br);
        point2.Y = XamlSerializationHelper.ReadDouble(br);

        point3.X = XamlSerializationHelper.ReadDouble(br);
        point3.Y = XamlSerializationHelper.ReadDouble(br);

        sc.BezierTo(point1, point2, point3, isStroked, isSmoothJoin);
    }

    private static void DeserializePolyLineTo(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        IList<Point> points;

        points = DeserializeListOfPointsAndTwoBools(br, firstByte, out var isStroked, out var isSmoothJoin);

        sc.PolyLineTo(points, isStroked, isSmoothJoin);
    }

    private static void DeserializePolyQuadraticBezierTo(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        IList<Point> points;

        points = DeserializeListOfPointsAndTwoBools(br, firstByte, out var isStroked, out var isSmoothJoin);

        sc.PolyQuadraticBezierTo(points, isStroked, isSmoothJoin);
    }

    private static void DeserializePolyBezierTo(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        IList<Point> points;

        points = DeserializeListOfPointsAndTwoBools(br, firstByte, out var isStroked, out var isSmoothJoin);

        sc.PolyBezierTo(points, isStroked, isSmoothJoin);
    }


    private static void DeserializeArcTo(BinaryReader br, byte firstByte, StreamGeometryContext sc)
    {
        Size size = new();
        double rotationAngle;
        bool isLargeArc;
        SweepDirection sweepDirection;

        DeserializePointAndTwoBools(br, firstByte, out var point, out var isStroked, out var isSmoothJoin);

        // Read the packed byte for isLargeArd & sweepDirection.

        //
        // Pack isLargeArc & sweepDirection into a signle byte.
        //
        var packedByte = br.ReadByte();

        isLargeArc = (packedByte & LowNibble) != 0;

        sweepDirection = BoolToSweep((packedByte & HighNibble) != 0);


        size.Width = XamlSerializationHelper.ReadDouble(br);
        size.Height = XamlSerializationHelper.ReadDouble(br);
        rotationAngle = XamlSerializationHelper.ReadDouble(br);

        sc.ArcTo(point, size, rotationAngle, isLargeArc, sweepDirection, isStroked, isSmoothJoin);
    }

    //
    //  Private Deserialization helpers.
    //

    private static void UnPackBools(byte packedByte, out bool bool1, out bool bool2)
    {
        bool1 = (packedByte & SetBool1) != 0;
        bool2 = (packedByte & SetBool2) != 0;
    }

    private static void UnPackBools(byte packedByte, out bool bool1, out bool bool2, out bool bool3, out bool bool4)
    {
        bool1 = (packedByte & SetBool1) != 0;
        bool2 = (packedByte & SetBool2) != 0;
        bool3 = (packedByte & SetBool3) != 0;
        bool4 = (packedByte & SetBool4) != 0;
    }

    private static ParserGeometryContextOpCodes UnPackOpCode(byte packedByte)
    {
        return (ParserGeometryContextOpCodes)(packedByte & 0x0F);
    }

    private static IList<Point> DeserializeListOfPointsAndTwoBools(BinaryReader br, byte firstByte, out bool bool1,
        out bool bool2)
    {
        int count;
        IList<Point> points;
        Point point;

        // Pack the two bools into one byte
        UnPackBools(firstByte, out bool1, out bool2);

        count = br.ReadInt32();

        points = new List<Point>(count);

        for (var i = 0; i < count; i++)
        {
            point = new Point(XamlSerializationHelper.ReadDouble(br),
                XamlSerializationHelper.ReadDouble(br));

            points.Add(point);
        }

        return points;
    }


    private static void DeserializePointAndTwoBools(BinaryReader br, byte firstByte, out Point point, out bool bool1,
        out bool bool2)
    {
        UnPackBools(firstByte, out bool1, out bool2, out var isScaledIntegerX, out var isScaledIntegerY);

        point = new Point(DeserializeDouble(br, isScaledIntegerX),
            DeserializeDouble(br, isScaledIntegerY));
    }

    private static double DeserializeDouble(BinaryReader br, bool isScaledInt)
    {
        if (isScaledInt) return XamlSerializationHelper.ReadScaledInteger(br);

        return XamlSerializationHelper.ReadDouble(br);
    }

    //
    // Private serialization helpers
    //

    private static SweepDirection BoolToSweep(bool value)
    {
        if (!value)
            return SweepDirection.Counterclockwise;
        return SweepDirection.Clockwise;
    }

    private static bool SweepToBool(SweepDirection sweep)
    {
        if (sweep == SweepDirection.Counterclockwise)
            return false;
        return true;
    }

    private static FillRule BoolToFillRule(bool value)
    {
        if (!value)
            return FillRule.EvenOdd;
        return FillRule.Nonzero;
    }

    private static bool FillRuleToBool(FillRule fill)
    {
        if (fill == FillRule.EvenOdd)
            return false;
        return true;
    }

#endif

    //
    // SerializePointAndTwoBools
    //
    // Binary format is :
    //
    //  <Byte+OpCode> <Number1> <Number2>
    //
    //      Where :
    //          <Byte+OpCode> := OpCode + bool1 + bool2 + isScaledIntegerX + isScaledIntegerY
    //          <NumberN> := <ScaledInteger> | <SerializationFloatTypeForSpecialNumbers> | <SerializationFloatType.Double+Double>
    //          <SerializationFloatTypeForSpecialNumbers> := <SerializationFloatType.Zero> | <SerializationFloatType.One> | <SerializationFloatType.MinusOne>
    //          <SerializationFloatType.Double+Double> := <SerializationFloatType.Double> <Double>
    //
    // By packing the flags for isScaledInteger into the first byte - we save 2 extra bytes per number for the common case.
    //
    // As a result - most LineTo's (and other operations) will be stored in 9 bytes.
    //               Some LineTo's will be 6 (or even sometimes 3)
    //               Max LineTo will be 19 (two doubles).
    private void SerializePointAndTwoBools(ParserGeometryContextOpCodes opCode,
        Point point,
        bool bool1,
        bool bool2)
    {
        var intValueX = 0;
        var intValueY = 0;
        bool isScaledIntegerX, isScaledIntegerY;

        isScaledIntegerX = XamlSerializationHelper.CanConvertToInteger(point.X, ref intValueX);
        isScaledIntegerY = XamlSerializationHelper.CanConvertToInteger(point.Y, ref intValueY);

        _bw.Write(PackByte(opCode, bool1, bool2, isScaledIntegerX, isScaledIntegerY));

        SerializeDouble(point.X, isScaledIntegerX, intValueX);
        SerializeDouble(point.Y, isScaledIntegerY, intValueY);
    }

    // SerializeListOfPointsAndTwoBools
    //
    // Binary format is :
    //
    //  <Byte+OpCode> <Count> <Number1> ... <NumberN>
    //
    //      <Byte+OpCode> := OpCode + bool1 + bool2
    //      <Count> := int32
    //      <NumberN> := <SerializationFloatType.ScaledInteger+Integer> | <SerializationFloatTypeForSpecialNumbers> | <SerializationFloatType.Double+Double>
    private void SerializeListOfPointsAndTwoBools(ParserGeometryContextOpCodes opCode, IList<Point> points, bool bool1,
        bool bool2)
    {
        // Pack the two bools into one byte
        var packedByte = PackByte(opCode, bool1, bool2);
        _bw.Write(packedByte);

        // Write the count.
        _bw.Write(points.Count);

        // Write out all the Points
        for (var i = 0; i < points.Count; i++)
        {
            XamlSerializationHelper.WriteDouble(_bw, points[i].X);
            XamlSerializationHelper.WriteDouble(_bw, points[i].Y);
        }
    }

    private void SerializeDouble(double value, bool isScaledInt, int scaledIntValue)
    {
        if (isScaledInt)
            _bw.Write(scaledIntValue);
        else
            XamlSerializationHelper.WriteDouble(_bw, value);
    }

    private static byte PackByte(ParserGeometryContextOpCodes opCode, bool bool1, bool bool2)
    {
        return PackByte(opCode, bool1, bool2, false, false);
    }


    // PackByte
    //      Packs an op-code, and up to 4 booleans into a single byte.
    //
    // Binary format is :
    //      First 4 bits map directly to the op-code.
    //      Next 4 bits map to booleans 1 - 4.
    //
    //          Like this:
    //
    //              7| 6  | 5  | 4  | 3 | 2 | 1 | 0 |
    //           <B4>|<B3>|<B2>|<B1><-  Op Code    ->
    //
    private static byte PackByte(ParserGeometryContextOpCodes opCode, bool bool1, bool bool2, bool bool3, bool bool4)
    {
        var packedByte = (byte)opCode;

        if (packedByte >= 16) throw new ArgumentException(SR.UnknownPathOperationType);

        if (bool1) packedByte |= SetBool1;

        if (bool2) packedByte |= SetBool2;

        if (bool3) packedByte |= SetBool3;

        if (bool4) packedByte |= SetBool4;

        return packedByte;
    }


    private readonly BinaryWriter _bw;

    private Point _startPoint;
    private bool _isClosed;
    private bool _isFilled;

    private int _figureStreamPosition = -1;
}