// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

[Experimental("WPF0001")]
public readonly struct ThemeMode : IEquatable<ThemeMode>
{
    public static ThemeMode None => new();

    public static ThemeMode Light => new("Light");

    public static ThemeMode Dark => new("Dark");

    public static ThemeMode System => new("System");

    public string Value => _value ?? "None";

    public ThemeMode(string value)
    {
        _value = value;
    }

    public bool Equals(ThemeMode other)
    {
        return string.Equals(Value, other.Value, StringComparison.Ordinal);
    }

    public override bool Equals(object obj)
    {
        return obj is ThemeMode other && Equals(other);
    }

    public override int GetHashCode()
    {
        return _value != null ? StringComparer.Ordinal.GetHashCode(_value) : 0;
    }

    public static bool operator ==(ThemeMode left, ThemeMode right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ThemeMode left, ThemeMode right)
    {
        return !left.Equals(right);
    }

    public override string ToString()
    {
        return Value;
    }

    private readonly string _value;
}