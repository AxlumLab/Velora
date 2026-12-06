// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Runtime.Serialization;

namespace System.Windows.Media.Animation;

[Serializable]
public sealed class AnimationException : SystemException
{
    [NonSerialized] private AnimationClock _clock;

    [NonSerialized] private DependencyProperty _property;

    [NonSerialized] private IAnimatable _targetElement;


    internal AnimationException(
        AnimationClock clock, DependencyProperty property, IAnimatable target,
        string message, Exception innerException)
        : base(message, innerException)
    {
        _clock = clock;
        _property = property;
        _targetElement = target;
    }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
    private AnimationException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete


    public AnimationClock Clock => _clock;

    public DependencyProperty Property => _property;

    public IAnimatable Target => _targetElement;
}