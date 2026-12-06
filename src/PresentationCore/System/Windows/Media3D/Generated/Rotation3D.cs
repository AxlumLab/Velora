// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;

namespace System.Windows.Media.Media3D;

public abstract partial class Rotation3D : Animatable, IFormattable, DUCE.IResource
{
    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }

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


    public new Rotation3D Clone()
    {
        return (Rotation3D)base.Clone();
    }

    public new Rotation3D CloneCurrentValue()
    {
        return (Rotation3D)base.CloneCurrentValue();
    }


    internal abstract DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel);
    internal abstract void ReleaseOnChannelCore(DUCE.Channel channel);
    internal abstract DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel);
    internal abstract int GetChannelCountCore();
    internal abstract DUCE.Channel GetChannelCore(int index);


    public override string ToString()
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, null /* format provider */);
    }

    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, provider);
    }

    internal virtual string ConvertToString(string format, IFormatProvider provider)
    {
        return base.ToString();
    }
}