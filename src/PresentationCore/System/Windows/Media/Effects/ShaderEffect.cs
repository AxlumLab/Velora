// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Media.Composition;
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Effects;

public abstract partial class ShaderEffect : Effect
{
    private const SamplingMode _defaultSamplingMode = SamplingMode.Auto;

    private const int PS_2_0_FLOAT_REGISTER_LIMIT = 32;
    private const int PS_3_0_FLOAT_REGISTER_LIMIT = 224;
    private const int PS_3_0_INT_REGISTER_LIMIT = 16;
    private const int PS_3_0_BOOL_REGISTER_LIMIT = 16;

    // ps_2_0 allows max 16, but some cards seem to have trouble with 16 samplers being set. 
    // Restricting to 4 for now. 
    private const int PS_2_0_SAMPLER_LIMIT = 4;
    private const int PS_3_0_SAMPLER_LIMIT = 8;
    private uint _boolCount;
    private List<bool?> _boolRegisters;
    private double _bottomPadding;

    private int _ddxUvDdyUvRegisterIndex = -1;
    private uint _floatCount;
    private List<MilColorF?> _floatRegisters;
    private uint _intCount;
    private List<MilColorI?> _intRegisters;
    private double _leftPadding;
    private double _rightPadding;
    private uint _samplerCount;
    private List<SamplerData?> _samplerData;

    // Instance data
    private double _topPadding;

    protected double PaddingTop
    {
        get
        {
            ReadPreamble();
            return _topPadding;
        }
        set
        {
            WritePreamble();
            if (value < 0.0) throw new ArgumentOutOfRangeException(nameof(value), value, SR.Effect_ShaderEffectPadding);

            _topPadding = value;
            RegisterForAsyncUpdateResource();
            WritePostscript();
        }
    }

    protected double PaddingBottom
    {
        get
        {
            ReadPreamble();
            return _bottomPadding;
        }
        set
        {
            WritePreamble();
            if (value < 0.0) throw new ArgumentOutOfRangeException(nameof(value), value, SR.Effect_ShaderEffectPadding);

            _bottomPadding = value;
            RegisterForAsyncUpdateResource();
            WritePostscript();
        }
    }

    protected double PaddingLeft
    {
        get
        {
            ReadPreamble();
            return _leftPadding;
        }
        set
        {
            WritePreamble();
            if (value < 0.0) throw new ArgumentOutOfRangeException(nameof(value), value, SR.Effect_ShaderEffectPadding);

            _leftPadding = value;
            RegisterForAsyncUpdateResource();
            WritePostscript();
        }
    }

    protected double PaddingRight
    {
        get
        {
            ReadPreamble();
            return _rightPadding;
        }
        set
        {
            WritePreamble();
            if (value < 0.0) throw new ArgumentOutOfRangeException(nameof(value), value, SR.Effect_ShaderEffectPadding);

            _rightPadding = value;
            RegisterForAsyncUpdateResource();
            WritePostscript();
        }
    }

    protected int DdxUvDdyUvRegisterIndex

    {
        get
        {
            ReadPreamble();
            return _ddxUvDdyUvRegisterIndex;
        }

        set
        {
            WritePreamble();
            _ddxUvDdyUvRegisterIndex = value;
            WritePostscript();
        }
    }

    internal override Rect GetRenderBounds(Rect contentBounds)
    {
        Point topLeft = new();
        Point bottomRight = new();

        topLeft.X = contentBounds.TopLeft.X - PaddingLeft;
        topLeft.Y = contentBounds.TopLeft.Y - PaddingTop;
        bottomRight.X = contentBounds.BottomRight.X + PaddingRight;
        bottomRight.Y = contentBounds.BottomRight.Y + PaddingBottom;

        return new Rect(topLeft, bottomRight);
    }

    private void PixelShaderPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        var oldShader = (PixelShader)e.OldValue;
        oldShader?._shaderBytecodeChanged -= OnPixelShaderBytecodeChanged;

        var newShader = (PixelShader)e.NewValue;
        newShader?._shaderBytecodeChanged += OnPixelShaderBytecodeChanged;

        OnPixelShaderBytecodeChanged(PixelShader, null);
    }

    private void OnPixelShaderBytecodeChanged(object sender, EventArgs e)
    {
        var pixelShader = (PixelShader)sender;

        if (pixelShader != null &&
            pixelShader.ShaderMajorVersion == 2 &&
            pixelShader.ShaderMinorVersion == 0 &&
            UsesPS30OnlyRegisters())
            throw new InvalidOperationException(SR.Effect_20ShaderUsing30Registers);
    }

    private bool UsesPS30OnlyRegisters()
    {
        // int and bool registers are ps_3_0 only
        if (_intCount > 0 || _intRegisters != null ||
            _boolCount > 0 || _boolRegisters != null)
            return true;

        // float registers 32 or above are ps_3_0 only
        if (_floatRegisters != null)
            for (var i = PS_2_0_FLOAT_REGISTER_LIMIT; i < _floatRegisters.Count; i++)
                if (_floatRegisters[i] != null)
                    return true;

        // sampler registers 4 or above are ps_3_0 only
        // Note: it's really 16, but we use 4 because some cards have trouble with 16 samplers
        // being set.
        if (_samplerData != null)
            for (var i = PS_2_0_SAMPLER_LIMIT; i < _samplerData.Count; i++)
                if (_samplerData[i] != null)
                    return true;

        return false;
    }

    protected void UpdateShaderValue(DependencyProperty dp)
    {
        if (dp != null)
        {
            WritePreamble();
            var val = GetValue(dp);
            var metadata = dp.GetMetadata(this);
            if (metadata != null)
            {
                var callback = metadata.PropertyChangedCallback;
                if (callback != null) callback(this, new DependencyPropertyChangedEventArgs(dp, val, val));
            }

            WritePostscript();
        }
    }

    protected static PropertyChangedCallback PixelShaderConstantCallback(int floatRegisterIndex)
    {
        return
            (obj, args) =>
            {
                var eff = obj as ShaderEffect;
                eff?.UpdateShaderConstant(args.Property, args.NewValue, floatRegisterIndex);
            };
    }

    protected static PropertyChangedCallback PixelShaderSamplerCallback(int samplerRegisterIndex)
    {
        return PixelShaderSamplerCallback(samplerRegisterIndex, _defaultSamplingMode);
    }

    protected static PropertyChangedCallback PixelShaderSamplerCallback(int samplerRegisterIndex,
        SamplingMode samplingMode)
    {
        return
            (obj, args) =>
            {
                if (obj is ShaderEffect eff)
                    if (args.IsAValueChange)
                        eff.UpdateShaderSampler(args.Property, args.NewValue, samplerRegisterIndex, samplingMode);
            };
    }

    protected static DependencyProperty RegisterPixelShaderSamplerProperty(string dpName,
        Type ownerType,
        int samplerRegisterIndex)
    {
        return RegisterPixelShaderSamplerProperty(dpName, ownerType, samplerRegisterIndex, _defaultSamplingMode);
    }

    protected static DependencyProperty RegisterPixelShaderSamplerProperty(string dpName,
        Type ownerType,
        int samplerRegisterIndex,
        SamplingMode samplingMode)
    {
        return
            DependencyProperty.Register(dpName, typeof(Brush), ownerType,
                new UIPropertyMetadata(ImplicitInput,
                    PixelShaderSamplerCallback(samplerRegisterIndex,
                        samplingMode)));
    }


    // Updates the shader constant referred to by the DP.  Converts to the
    // form that the HLSL shaders want, and stores that value, since it will
    // be sent on every update.
    // We WritePreamble/Postscript here since this method is called by the user with the callback 
    // created in PixelShaderConstantCallback.
    private void UpdateShaderConstant(DependencyProperty dp, object newValue, int registerIndex)
    {
        WritePreamble();
        var t = DetermineShaderConstantType(dp.PropertyType, PixelShader);

        if (t == null)
            throw new InvalidOperationException(SR.Format(SR.Effect_ShaderConstantType, dp.PropertyType.Name));

        //
        // Treat as a float constant in ps_2_0 by default
        //
        var registerMax = PS_2_0_FLOAT_REGISTER_LIMIT;
        var srid = nameof(SR.Effect_Shader20ConstantRegisterLimit);

        if (PixelShader != null && PixelShader.ShaderMajorVersion >= 3)
        {
            //
            // If there's a ps_3_0 shader, the limit depends on the type
            //
            if (t == typeof(float))
            {
                registerMax = PS_3_0_FLOAT_REGISTER_LIMIT;
                srid = nameof(SR.Effect_Shader30FloatConstantRegisterLimit);
            }
            else if (t == typeof(int))
            {
                registerMax = PS_3_0_INT_REGISTER_LIMIT;
                srid = nameof(SR.Effect_Shader30IntConstantRegisterLimit);
            }
            else if (t == typeof(bool))
            {
                registerMax = PS_3_0_BOOL_REGISTER_LIMIT;
                srid = nameof(SR.Effect_Shader30BoolConstantRegisterLimit);
            }
        }

        if (registerIndex >= registerMax || registerIndex < 0)
            throw new ArgumentException(SR.GetResourceString(srid), nameof(dp));

        if (t == typeof(float))
        {
            ConvertValueToMilColorF(newValue, out var fourTuple);
            StashInPosition(ref _floatRegisters, registerIndex, fourTuple, registerMax, ref _floatCount);
        }
        else if (t == typeof(int))
        {
            ConvertValueToMilColorI(newValue, out var fourTuple);
            StashInPosition(ref _intRegisters, registerIndex, fourTuple, registerMax, ref _intCount);
        }
        else if (t == typeof(bool))
        {
            StashInPosition(ref _boolRegisters, registerIndex, (bool)newValue, registerMax, ref _boolCount);
        }
        else
        {
            // We should have converted all acceptable types.
            Debug.Assert(false);
        }

        // Propagate dirty
        PropertyChanged(dp);
        WritePostscript();
    }


    // Updates the shader sampler referred to by the DP.  Converts to the
    // form that the HLSL shaders want, and stores that value, since it will
    // be sent on every update.
    // We WritePreamble/Postscript here since this method is called by the user with the callback 
    // created in PixelShaderSamplerCallback.
    private void UpdateShaderSampler(DependencyProperty dp, object newValue, int registerIndex,
        SamplingMode samplingMode)
    {
        WritePreamble();

        if (newValue != null)
            if (newValue is not VisualBrush
                and not BitmapCacheBrush
                and not ImplicitInputBrush
                and not ImageBrush)
                // Note that if the type of the brush is ImplicitInputBrush and the value is non null, the value is actually
                // Effect.ImplicitInput. This is because ImplicitInputBrush is internal and the user can only get to the singleton
                // Effect.ImplicitInput.
                throw new ArgumentException(SR.Effect_ShaderSamplerType, nameof(dp));

        //
        // Treat as ps_2_0 by default
        //
        var registerMax = PS_2_0_SAMPLER_LIMIT;
        var srid = nameof(SR.Effect_Shader20SamplerRegisterLimit);

        if (PixelShader != null && PixelShader.ShaderMajorVersion >= 3)
        {
            registerMax = PS_3_0_SAMPLER_LIMIT;
            srid = nameof(SR.Effect_Shader30SamplerRegisterLimit);
        }

        if (registerIndex >= registerMax || registerIndex < 0) throw new ArgumentException(SR.GetResourceString(srid));

        SamplerData sd = new()
        {
            _brush = (Brush)newValue,
            _samplingMode = samplingMode
        };

        StashSamplerDataInPosition(registerIndex, sd, registerMax);

        // Propagate dirty
        PropertyChanged(dp);
        WritePostscript();
    }


    // Ensures that list is extended to 'position', and that
    // the specified value is inserted there.  For lists of value types.
    private static void StashInPosition<T>(ref List<T?> list, int position, T value, int maxIndex, ref uint count)
        where T : struct
    {
        list ??= new List<T?>(maxIndex);

        if (list.Count <= position)
        {
            var numToAdd = position - list.Count + 1;
            for (var i = 0; i < numToAdd; i++) list.Add(null);
        }

        if (!list[position].HasValue)
            // Going from null to having a value, so increment count
            count++;

        list[position] = value;
    }

    // Ensures that _samplerData is extended to 'position', and that
    // the specified value is inserted there.
    private void StashSamplerDataInPosition(int position, SamplerData newSampler, int maxIndex)
    {
        _samplerData ??= new List<SamplerData?>(maxIndex);

        if (_samplerData.Count <= position)
        {
            var numToAdd = position - _samplerData.Count + 1;
            for (var i = 0; i < numToAdd; i++) _samplerData.Add(null);
        }

        if (!_samplerData[position].HasValue)
            // Going from null to having a value, so increment count
            _samplerCount++;

        var dispatcher = Dispatcher;

        // Release the old value if it is a resource on channel.  AddRef the
        // new value.
        if (dispatcher != null)
        {
            var oldSampler = _samplerData[position];
            Brush oldBrush = null;
            if (oldSampler.HasValue)
            {
                var ss = oldSampler.Value;

                oldBrush = ss._brush;
            }

            var newBrush = newSampler._brush;

            var targetResource = (DUCE.IResource)this;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    ReleaseResource(oldBrush, channel);
                    AddRefResource(newBrush, channel);
                }
            }
        }

        _samplerData[position] = newSampler;
    }

    private void ManualUpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            if (PixelShader == null) throw new InvalidOperationException(SR.Effect_ShaderPixelShaderSet);

            checked
            {
                DUCE.MILCMD_SHADEREFFECT data;
                data.Type = MILCMD.MilCmdShaderEffect;
                data.Handle = _duceResource.GetHandle(channel);

                data.TopPadding = _topPadding;
                data.BottomPadding = _bottomPadding;
                data.LeftPadding = _leftPadding;
                data.RightPadding = _rightPadding;

                data.DdxUvDdyUvRegisterIndex = DdxUvDdyUvRegisterIndex;
                data.hPixelShader = ((DUCE.IResource)PixelShader).GetHandle(channel);

                unsafe
                {
                    data.ShaderConstantFloatRegistersSize = sizeof(short) * _floatCount;
                    data.DependencyPropertyFloatValuesSize = 4 * sizeof(float) * _floatCount;
                    data.ShaderConstantIntRegistersSize = sizeof(short) * _intCount;
                    data.DependencyPropertyIntValuesSize = 4 * sizeof(int) * _intCount;
                    data.ShaderConstantBoolRegistersSize = sizeof(short) * _boolCount;
                    //
                    // Note: the multiply by 4 is not because the boolean register holds 4
                    // values, but to compensate for the difference between sizeof(bool)
                    // in managed code (1) and sizeof(BOOL) in native code (4).
                    //
                    data.DependencyPropertyBoolValuesSize = 4 * sizeof(bool) * _boolCount;
                    data.ShaderSamplerRegistrationInfoSize =
                        2 * sizeof(uint) * _samplerCount; // 2 pieces of data per sampler.
                    data.DependencyPropertySamplerValuesSize = (uint)(1 * sizeof(DUCE.ResourceHandle) * _samplerCount);

                    channel.BeginCommand(
                        (byte*)&data,
                        sizeof(DUCE.MILCMD_SHADEREFFECT),
                        (int)(data.ShaderConstantFloatRegistersSize +
                              data.DependencyPropertyFloatValuesSize +
                              data.ShaderConstantIntRegistersSize +
                              data.DependencyPropertyIntValuesSize +
                              data.ShaderConstantBoolRegistersSize +
                              data.DependencyPropertyBoolValuesSize +
                              data.ShaderSamplerRegistrationInfoSize +
                              data.DependencyPropertySamplerValuesSize)
                    );

                    // Arrays appear in this order:
                    // 1) float register indices
                    // 2) float dp values
                    // 3) int register indices
                    // 4) int dp values
                    // 5) bool register indices
                    // 6) bool dp values
                    // 7) sampler registration info
                    // 8) sampler dp values

                    // 1) float register indices
                    AppendRegisters(channel, _floatRegisters);

                    // 2) float dp values
                    if (_floatRegisters != null)
                        for (var i = 0; i < _floatRegisters.Count; i++)
                        {
                            var v = _floatRegisters[i];
                            if (v.HasValue)
                            {
                                var valueToPush = v.Value;
                                channel.AppendCommandData((byte*)&valueToPush, sizeof(MilColorF));
                            }
                        }

                    // 3) int register indices
                    AppendRegisters(channel, _intRegisters);

                    // 4) int dp values
                    if (_intRegisters != null)
                        for (var i = 0; i < _intRegisters.Count; i++)
                        {
                            var v = _intRegisters[i];
                            if (v.HasValue)
                            {
                                var valueToPush = v.Value;
                                channel.AppendCommandData((byte*)&valueToPush, sizeof(MilColorI));
                            }
                        }

                    // 5) bool register indices
                    AppendRegisters(channel, _boolRegisters);

                    // 6) bool dp values
                    if (_boolRegisters != null)
                        for (var i = 0; i < _boolRegisters.Count; i++)
                        {
                            var v = _boolRegisters[i];
                            if (v.HasValue)
                            {
                                //
                                // Note: need 4 bytes for the bool, because the render thread
                                // unmarshals it into a 4-byte BOOL. See the comment above for
                                // DependencyPropertyBoolValuesSize for more details.
                                //
                                var valueToPush = v.Value ? 1 : 0;
                                channel.AppendCommandData((byte*)&valueToPush, sizeof(int));
                            }
                        }

                    // 7) sampler registration info
                    if (_samplerCount > 0)
                    {
                        var count = _samplerData.Count;
                        for (var i = 0; i < count; i++)
                        {
                            var ssn = _samplerData[i];
                            if (ssn.HasValue)
                            {
                                var ss = ssn.Value;

                                // add as a 2-tuple (SamplerRegisterIndex,
                                // SamplingMode)  

                                channel.AppendCommandData((byte*)&i, sizeof(int));

                                var value = (int)ss._samplingMode;
                                channel.AppendCommandData((byte*)&value, sizeof(int));
                            }
                        }
                    }


                    // 8) sampler dp values
                    if (_samplerCount > 0)
                        for (var i = 0; i < _samplerData.Count; i++)
                        {
                            var ssn = _samplerData[i];
                            if (ssn.HasValue)
                            {
                                var ss = ssn.Value;

                                // Making this assumption by storing a collection of
                                // handles as an Int32Collection
                                Debug.Assert(sizeof(DUCE.ResourceHandle) == sizeof(int));

                                var hBrush = ss._brush != null
                                    ? ((DUCE.IResource)ss._brush).GetHandle(channel)
                                    : DUCE.ResourceHandle.Null;

                                Debug.Assert(!hBrush.IsNull || ss._brush == null,
                                    "If brush isn't null, hBrush better not be");

                                channel.AppendCommandData((byte*)&hBrush, sizeof(DUCE.ResourceHandle));
                            }
                        }

                    // That's it...
                    channel.EndCommand();
                }
            }
        }
    }

    // write the non-null values of the list of nullables to the command data.
    private void AppendRegisters<T>(DUCE.Channel channel, List<T?> list) where T : struct
    {
        if (list != null)
            unsafe
            {
                for (var i = 0; i < list.Count; i++)
                {
                    var v = list[i];
                    if (v.HasValue)
                    {
                        var regIndex = (short)i; // put onto stack so next &-operator compiles
                        channel.AppendCommandData((byte*)&regIndex, sizeof(short));
                    }
                }
            }
    }


    // Written by hand to include management of input Brushes (which aren't DPs).
    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_SHADEREFFECT))
        {
            // Ensures brushes are property instantiated into Duce resources.
            if (_samplerCount > 0)
            {
                var numSamplers = _samplerData.Count;
                for (var i = 0; i < numSamplers; i++)
                {
                    var ssn = _samplerData[i];
                    if (ssn.HasValue)
                    {
                        var ss = ssn.Value;

                        var brush = ss._brush as DUCE.IResource;
                        brush?.AddRefOnChannel(channel);
                    }
                }
            }

            var vPixelShader = PixelShader;
            if (vPixelShader != null) ((DUCE.IResource)vPixelShader).AddRefOnChannel(channel);

            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* We already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }


    // Written by hand to include management of input Brushes (which aren't DPs).
    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            // Ensure that brushes are released.
            if (_samplerCount > 0)
            {
                var numSamplers = _samplerData.Count;
                for (var i = 0; i < numSamplers; i++)
                {
                    var ssn = _samplerData[i];
                    if (ssn.HasValue)
                    {
                        var ss = ssn.Value;

                        var brush = ss._brush as DUCE.IResource;
                        brush?.ReleaseOnChannel(channel);
                    }
                }
            }

            var vPixelShader = PixelShader;
            if (vPixelShader != null) ((DUCE.IResource)vPixelShader).ReleaseOnChannel(channel);

            ReleaseOnChannelAnimations(channel);
        }
    }


    // Shader constants can be coerced into 4-tuples of floats in ps_2_0. Ints and bools are
    // also supported in ps_3_0.
    internal static Type DetermineShaderConstantType(Type type, PixelShader pixelShader)
    {
        Type result = null;
        if (type == typeof(double) ||
            type == typeof(float) ||
            type == typeof(Color) ||
            type == typeof(Point) ||
            type == typeof(Size) ||
            type == typeof(Vector) ||
            type == typeof(Point3D) ||
            type == typeof(Vector3D) ||
            type == typeof(Point4D))
        {
            result = typeof(float);
        }
        else if (pixelShader != null && pixelShader.ShaderMajorVersion >= 3)
        {
            //
            // int and bool are also supported by ps_3_0.
            //
            if (type == typeof(int) ||
                type == typeof(uint) ||
                type == typeof(byte) ||
                type == typeof(sbyte) ||
                type == typeof(long) ||
                type == typeof(ulong) ||
                type == typeof(short) ||
                type == typeof(ushort) ||
                type == typeof(char))
                result = typeof(int);
            else if (type == typeof(bool)) result = typeof(bool);
        }

        return result;
    }


    // Convert to float four tuple
    internal static void ConvertValueToMilColorF(object value, out MilColorF newVal)
    {
        var t = value.GetType();

        // Fill in four-tuples.  Always fill in 1.0's for where there are
        // empty slots, to avoid division by zero on vector operations that
        // these values are subjected to.

        // Should order these in terms of most likely to be hit first.
        if (t == typeof(double) || t == typeof(float))
        {
            var fVal = t == typeof(double) ? (float)(double)value : (float)value;

            // Scalars extend out to fill entire vector.
            newVal.r = newVal.g = newVal.b = newVal.a = fVal;
        }
        else if (t == typeof(Color))
        {
            var col = (Color)value;
            newVal.r = col.R / 255f;
            newVal.g = col.G / 255f;
            newVal.b = col.B / 255f;
            newVal.a = col.A / 255f;
        }
        else if (t == typeof(Point))
        {
            var p = (Point)value;
            newVal.r = (float)p.X;
            newVal.g = (float)p.Y;
            newVal.b = 1f;
            newVal.a = 1f;
        }
        else if (t == typeof(Size))
        {
            var s = (Size)value;
            newVal.r = (float)s.Width;
            newVal.g = (float)s.Height;
            newVal.b = 1f;
            newVal.a = 1f;
        }
        else if (t == typeof(Vector))
        {
            var v = (Vector)value;
            newVal.r = (float)v.X;
            newVal.g = (float)v.Y;
            newVal.b = 1f;
            newVal.a = 1f;
        }
        else if (t == typeof(Point3D))
        {
            var p = (Point3D)value;
            newVal.r = (float)p.X;
            newVal.g = (float)p.Y;
            newVal.b = (float)p.Z;
            newVal.a = 1f;
        }
        else if (t == typeof(Vector3D))
        {
            var v = (Vector3D)value;
            newVal.r = (float)v.X;
            newVal.g = (float)v.Y;
            newVal.b = (float)v.Z;
            newVal.a = 1f;
        }
        else if (t == typeof(Point4D))
        {
            var p = (Point4D)value;
            newVal.r = (float)p.X;
            newVal.g = (float)p.Y;
            newVal.b = (float)p.Z;
            newVal.a = (float)p.W;
        }
        else
        {
            // We should never hit this case, since we check the type using DetermineShaderConstantType
            // before we call this method.
            Debug.Assert(false);
            newVal.r = newVal.b = newVal.g = newVal.a = 1f;
        }
    }

    // Convert to int four tuple
    internal static void ConvertValueToMilColorI(object value, out MilColorI newVal)
    {
        var t = value.GetType();

        // Fill in four-tuples.  Always fill in 1's for where there are
        // empty slots, to avoid division by zero on vector operations that
        // these values are subjected to.
        var iVal = 1;

        //
        // Note: conversions from long/ulong/uint can change the sign of the number
        //
        if (t == typeof(long))
            iVal = (int)(long)value;
        else if (t == typeof(ulong))
            iVal = (int)(ulong)value;
        else if (t == typeof(uint))
            iVal = (int)(uint)value;
        else if (t == typeof(short))
            iVal = (short)value;
        else if (t == typeof(ushort))
            iVal = (ushort)value;
        else if (t == typeof(byte))
            iVal = (byte)value;
        else if (t == typeof(sbyte))
            iVal = (sbyte)value;
        else if (t == typeof(char))
            iVal = (char)value;
        else
            iVal = (int)value;

        // Scalars extend out to fill entire vector.
        newVal.r = newVal.g = newVal.b = newVal.a = iVal;
    }


    protected override void CloneCore(Freezable sourceFreezable)
    {
        var effect = (ShaderEffect)sourceFreezable;
        base.CloneCore(sourceFreezable);
        CopyCommon(effect);
    }


    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var effect = (ShaderEffect)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);
        CopyCommon(effect);
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var effect = (ShaderEffect)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);
        CopyCommon(effect);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var effect = (ShaderEffect)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyCommon(effect);
    }

    private void CopyCommon(ShaderEffect effect)
    {
        _topPadding = effect._topPadding;
        _bottomPadding = effect._bottomPadding;
        _leftPadding = effect._leftPadding;
        _rightPadding = effect._rightPadding;
        if (_floatRegisters != null) _floatRegisters = new List<MilColorF?>(effect._floatRegisters);
        if (_samplerData != null) _samplerData = new List<SamplerData?>(effect._samplerData);
        _floatCount = effect._floatCount;
        _samplerCount = effect._samplerCount;
        _ddxUvDdyUvRegisterIndex = effect._ddxUvDdyUvRegisterIndex;
    }


    private struct SamplerData
    {
        public Brush _brush;
        public SamplingMode _samplingMode;
    }
}