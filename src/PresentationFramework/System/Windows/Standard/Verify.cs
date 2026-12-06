// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Threading;

// This file contains general utilities to aid in development.
// Classes here generally shouldn't be exposed publicly since
// they're not particular to any library functionality.
// Because the classes here are internal, it's likely this file
// might be included in multiple assemblies.

namespace Standard;

internal static class Verify
{
    [DebuggerStepThrough]
    public static void IsApartmentState(ApartmentState requiredState, string message)
    {
        if (Thread.CurrentThread.GetApartmentState() != requiredState) throw new InvalidOperationException(message);
    }

    [SuppressMessage("Microsoft.Performance", "CA1820:TestForEmptyStringsUsingStringLength")]
    [DebuggerStepThrough]
    public static void IsNeitherNullNorEmpty(string value, string name)
    {
        // catch caller errors, mixing up the parameters.  Name should never be empty.
        Assert.IsNeitherNullNorEmpty(name);

        // Notice that ArgumentNullException and ArgumentException take the parameters in opposite order :P
        const string errorMessage = "The parameter can not be either null or empty.";
        if (null == value) throw new ArgumentNullException(name, errorMessage);
        if ("" == value) throw new ArgumentException(errorMessage, name);
    }

    [SuppressMessage("Microsoft.Performance", "CA1820:TestForEmptyStringsUsingStringLength")]
    [DebuggerStepThrough]
    public static void IsNeitherNullNorWhitespace(string value, string name)
    {
        // catch caller errors, mixing up the parameters.  Name should never be empty.
        Assert.IsNeitherNullNorEmpty(name);

        // Notice that ArgumentNullException and ArgumentException take the parameters in opposite order :P
        const string errorMessage =
            "The parameter can not be either null or empty or consist only of white space characters.";
        if (null == value) throw new ArgumentNullException(name, errorMessage);
        if ("" == value.Trim()) throw new ArgumentException(errorMessage, name);
    }

    [DebuggerStepThrough]
    public static void IsNotDefault<T>(T obj, string name) where T : struct
    {
        if (default(T).Equals(obj)) throw new ArgumentException("The parameter must not be the default value.", name);
    }

    [DebuggerStepThrough]
    public static void IsNotNull<T>(T obj, string name) where T : class
    {
        if (null == obj) throw new ArgumentNullException(name);
    }

    [DebuggerStepThrough]
    public static void IsNull<T>(T obj, string name) where T : class
    {
        if (null != obj) throw new ArgumentException("The parameter must be null.", name);
    }

    [DebuggerStepThrough]
    public static void PropertyIsNotNull<T>(T obj, string name) where T : class
    {
        if (null == obj) throw new InvalidOperationException($"The property {name} cannot be null at this time.");
    }

    [DebuggerStepThrough]
    public static void PropertyIsNull<T>(T obj, string name) where T : class
    {
        if (null != obj) throw new InvalidOperationException($"The property {name} must be null at this time.");
    }

    [DebuggerStepThrough]
    public static void IsTrue(bool statement, string name)
    {
        if (!statement) throw new ArgumentException("", name);
    }

    [DebuggerStepThrough]
    public static void IsTrue(bool statement, string name, string message)
    {
        if (!statement) throw new ArgumentException(message, name);
    }

    [DebuggerStepThrough]
    public static void AreEqual<T>(T expected, T actual, string parameterName, string message)
    {
        if (null == expected)
        {
            // Two nulls are considered equal, regardless of type semantics.
            if (null != actual && !actual.Equals(expected)) throw new ArgumentException(message, parameterName);
        }
        else if (!expected.Equals(actual))
        {
            throw new ArgumentException(message, parameterName);
        }
    }

    [DebuggerStepThrough]
    public static void AreNotEqual<T>(T notExpected, T actual, string parameterName, string message)
    {
        if (null == notExpected)
        {
            // Two nulls are considered equal, regardless of type semantics.
            if (null == actual || actual.Equals(notExpected)) throw new ArgumentException(message, parameterName);
        }
        else if (notExpected.Equals(actual))
        {
            throw new ArgumentException(message, parameterName);
        }
    }

    [DebuggerStepThrough]
    public static void UriIsAbsolute(Uri uri, string parameterName)
    {
        IsNotNull(uri, parameterName);
        if (!uri.IsAbsoluteUri) throw new ArgumentException("The URI must be absolute.", parameterName);
    }

    [DebuggerStepThrough]
    public static void BoundedInteger(int lowerBoundInclusive, int value, int upperBoundExclusive, string parameterName)
    {
        if (value < lowerBoundInclusive || value >= upperBoundExclusive)
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture,
                    $"The integer value must be bounded with [{lowerBoundInclusive}, {upperBoundExclusive})"),
                parameterName);
    }

    [DebuggerStepThrough]
    public static void BoundedDoubleInc(double lowerBoundInclusive, double value, double upperBoundInclusive,
        string message, string parameter)
    {
        if (value < lowerBoundInclusive || value > upperBoundInclusive) throw new ArgumentException(message, parameter);
    }

    [DebuggerStepThrough]
    public static void TypeSupportsInterface(Type type, Type interfaceType, string parameterName)
    {
        Assert.IsNeitherNullNorEmpty(parameterName);
        IsNotNull(type, "type");
        IsNotNull(interfaceType, "interfaceType");

        if (type.GetInterface(interfaceType.Name) == null)
            throw new ArgumentException("The type of this parameter does not support a required interface",
                parameterName);
    }

    [DebuggerStepThrough]
    public static void FileExists(string filePath, string parameterName)
    {
        IsNeitherNullNorEmpty(filePath, parameterName);
        if (!File.Exists(filePath)) throw new ArgumentException($"No file exists at \"{filePath}\"", parameterName);
    }

    [DebuggerStepThrough]
    internal static void ImplementsInterface(object parameter, Type interfaceType, string parameterName)
    {
        Assert.IsNotNull(parameter);
        Assert.IsNotNull(interfaceType);
        Assert.IsTrue(interfaceType.IsInterface);

        var isImplemented = false;
        foreach (var ifaceType in parameter.GetType().GetInterfaces())
            if (ifaceType == interfaceType)
            {
                isImplemented = true;
                break;
            }

        if (!isImplemented)
            throw new ArgumentException($"The parameter must implement interface {interfaceType}.", parameterName);
    }
}