// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media.Media3D;

public sealed partial class MeshGeometry3D : Geometry3D
{
    public static readonly DependencyProperty PositionsProperty;
    public static readonly DependencyProperty NormalsProperty;
    public static readonly DependencyProperty TextureCoordinatesProperty;
    public static readonly DependencyProperty TriangleIndicesProperty;

    internal static Point3DCollection s_Positions = Point3DCollection.Empty;
    internal static Vector3DCollection s_Normals = Vector3DCollection.Empty;
    internal static PointCollection s_TextureCoordinates = PointCollection.Empty;
    internal static Int32Collection s_TriangleIndices = Int32Collection.Empty;


    internal DUCE.MultiChannelResource _duceResource;


    static MeshGeometry3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Positions == null || s_Positions.IsFrozen,
            "Detected context bound default value MeshGeometry3D.s_Positions (See OS Bug #947272).");


        Debug.Assert(s_Normals == null || s_Normals.IsFrozen,
            "Detected context bound default value MeshGeometry3D.s_Normals (See OS Bug #947272).");


        Debug.Assert(s_TextureCoordinates == null || s_TextureCoordinates.IsFrozen,
            "Detected context bound default value MeshGeometry3D.s_TextureCoordinates (See OS Bug #947272).");


        Debug.Assert(s_TriangleIndices == null || s_TriangleIndices.IsFrozen,
            "Detected context bound default value MeshGeometry3D.s_TriangleIndices (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(MeshGeometry3D);
        PositionsProperty =
            RegisterProperty("Positions",
                typeof(Point3DCollection),
                typeofThis,
                new FreezableDefaultValueFactory(Point3DCollection.Empty),
                PositionsPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        NormalsProperty =
            RegisterProperty("Normals",
                typeof(Vector3DCollection),
                typeofThis,
                new FreezableDefaultValueFactory(Vector3DCollection.Empty),
                NormalsPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        TextureCoordinatesProperty =
            RegisterProperty("TextureCoordinates",
                typeof(PointCollection),
                typeofThis,
                new FreezableDefaultValueFactory(PointCollection.Empty),
                TextureCoordinatesPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        TriangleIndicesProperty =
            RegisterProperty("TriangleIndices",
                typeof(Int32Collection),
                typeofThis,
                new FreezableDefaultValueFactory(Int32Collection.Empty),
                TriangleIndicesPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Point3DCollection Positions
    {
        get => (Point3DCollection)GetValue(PositionsProperty);
        set => SetValueInternal(PositionsProperty, value);
    }

    public Vector3DCollection Normals
    {
        get => (Vector3DCollection)GetValue(NormalsProperty);
        set => SetValueInternal(NormalsProperty, value);
    }

    public PointCollection TextureCoordinates
    {
        get => (PointCollection)GetValue(TextureCoordinatesProperty);
        set => SetValueInternal(TextureCoordinatesProperty, value);
    }

    public Int32Collection TriangleIndices
    {
        get => (Int32Collection)GetValue(TriangleIndicesProperty);
        set => SetValueInternal(TriangleIndicesProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Positions
    //    Normals
    //    TextureCoordinates
    //    TriangleIndices
    //
    internal override int EffectiveValuesInitialSize => 4;


    public new MeshGeometry3D Clone()
    {
        return (MeshGeometry3D)base.Clone();
    }

    public new MeshGeometry3D CloneCurrentValue()
    {
        return (MeshGeometry3D)base.CloneCurrentValue();
    }


    private static void PositionsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MeshGeometry3D)d;


        target.PropertyChanged(PositionsProperty);
    }

    private static void NormalsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MeshGeometry3D)d;


        target.PropertyChanged(NormalsProperty);
    }

    private static void TextureCoordinatesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MeshGeometry3D)d;


        target.PropertyChanged(TextureCoordinatesProperty);
    }

    private static void TriangleIndicesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MeshGeometry3D)d;


        target.PropertyChanged(TriangleIndicesProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new MeshGeometry3D();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vPositions = Positions;
            var vNormals = Normals;
            var vTextureCoordinates = TextureCoordinates;
            var vTriangleIndices = TriangleIndices;

            // Store the count of this resource's contained collections in local variables.
            var PositionsCount = vPositions == null ? 0 : vPositions.Count;
            var NormalsCount = vNormals == null ? 0 : vNormals.Count;
            var TextureCoordinatesCount = vTextureCoordinates == null ? 0 : vTextureCoordinates.Count;
            var TriangleIndicesCount = vTriangleIndices == null ? 0 : vTriangleIndices.Count;

            // Pack & send command packet
            DUCE.MILCMD_MESHGEOMETRY3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdMeshGeometry3D;
                data.Handle = _duceResource.GetHandle(channel);
                data.PositionsSize = (uint)(sizeof(MilPoint3F) * PositionsCount);
                data.NormalsSize = (uint)(sizeof(MilPoint3F) * NormalsCount);
                data.TextureCoordinatesSize = (uint)(sizeof(Point) * TextureCoordinatesCount);
                data.TriangleIndicesSize = (uint)(sizeof(int) * TriangleIndicesCount);

                channel.BeginCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_MESHGEOMETRY3D),
                    (int)(data.PositionsSize +
                          data.NormalsSize +
                          data.TextureCoordinatesSize +
                          data.TriangleIndicesSize)
                );


                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < PositionsCount; i++)
                {
                    var resource = CompositionResourceManager.Point3DToMilPoint3F(vPositions.Internal_GetItem(i));
                    channel.AppendCommandData(
                        (byte*)&resource,
                        sizeof(MilPoint3F)
                    );
                }

                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < NormalsCount; i++)
                {
                    var resource = CompositionResourceManager.Vector3DToMilPoint3F(vNormals.Internal_GetItem(i));
                    channel.AppendCommandData(
                        (byte*)&resource,
                        sizeof(MilPoint3F)
                    );
                }

                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < TextureCoordinatesCount; i++)
                {
                    var resource = vTextureCoordinates.Internal_GetItem(i);
                    channel.AppendCommandData(
                        (byte*)&resource,
                        sizeof(Point)
                    );
                }

                // Copy this collection's elements (or their handles) to reserved data
                for (var i = 0; i < TriangleIndicesCount; i++)
                {
                    var resource = vTriangleIndices.Internal_GetItem(i);
                    channel.AppendCommandData(
                        (byte*)&resource,
                        sizeof(int)
                    );
                }

                channel.EndCommand();
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_MESHGEOMETRY3D))
        {
            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel)) ReleaseOnChannelAnimations(channel);
    }

    internal override DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetHandle(channel);
    }

    internal override int GetChannelCountCore()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    internal override DUCE.Channel GetChannelCore(int index)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetChannel(index);
    }
}