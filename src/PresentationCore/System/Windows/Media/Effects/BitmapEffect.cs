// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media.Imaging;
using MS.Internal.Media;

namespace System.Windows.Media.Effects;

public abstract partial class BitmapEffect
{
    protected BitmapEffect()
    {
        // STA Requirement
        //
        // Avalon doesn't necessarily require STA, but many components do.  Examples
        // include Cicero, OLE, COM, etc.  So we throw an exception here if the
        // thread is not STA.
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new InvalidOperationException(SR.RequiresSTA);
    }


    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected abstract void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect);


    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected abstract SafeHandle CreateUnmanagedEffect();

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected static void SetValue(SafeHandle effect, string propertyName, object value)
    {
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected static SafeHandle /* IMILBitmapEffect */ CreateBitmapEffectOuter()
    {
        return null;
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    protected static void InitializeBitmapEffect(SafeHandle /*IMILBitmapEffect */ outerObject,
        SafeHandle /* IMILBitmapEffectPrimitive */ innerObject)
    {
    }


    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public BitmapSource GetOutput(BitmapEffectInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        // if we don't have the input set, we should not be calling the output property
        if (input.Input == null) throw new ArgumentException(SR.Effect_No_InputSource, nameof(input));

        if (input.Input == BitmapEffectInput.ContextInputSource)
            throw new InvalidOperationException(SR.Format(SR.Effect_No_ContextInputSource, null));

        return input.Input.Clone();
    }


    internal virtual bool CanBeEmulatedUsingEffectPipeline()
    {
        return false;
    }

    internal virtual Effect GetEmulatingEffect()
    {
        throw new NotImplementedException();
    }
}