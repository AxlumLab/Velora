// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Composition;
using System.Windows.Media.Converters;
using MS.Internal;

namespace System.Windows.Media;

[TypeConverter(typeof(TransformConverter))]
[ValueSerializer(typeof(TransformValueSerializer))] // Used by MarkupWriter
public abstract partial class Transform : GeneralTransform, DUCE.IResource
{
    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            return AddRefOnChannelCore(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            ReleaseOnChannelCore(channel);
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle handle;

        using (CompositionEngineLock.Acquire())
        {
            handle = GetHandleCore(channel);
        }

        return handle;
    }

    int DUCE.IResource.GetChannelCount()
    {
        // must already be in composition lock here
        return GetChannelCountCore();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        // must already be in composition lock here
        return GetChannelCore(index);
    }


    public new Transform Clone()
    {
        return (Transform)base.Clone();
    }

    public new Transform CloneCurrentValue()
    {
        return (Transform)base.CloneCurrentValue();
    }


    internal abstract DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel);
    internal abstract void ReleaseOnChannelCore(DUCE.Channel channel);
    internal abstract DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel);
    internal abstract int GetChannelCountCore();
    internal abstract DUCE.Channel GetChannelCore(int index);


    public static Transform Parse(string source)
    {
        IFormatProvider formatProvider = Markup.TypeConverterHelper.InvariantEnglishUS;

        return Parsers.ParseTransform(source, formatProvider);
    }
}