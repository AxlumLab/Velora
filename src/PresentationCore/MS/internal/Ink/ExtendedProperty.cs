// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.Ink.InkSerializedFormat;

namespace System.Windows.Ink;

internal sealed class ExtendedProperty
{
    private object _value; // data in attribute

    internal ExtendedProperty(Guid id, object value)
    {
        if (id == Guid.Empty) throw new ArgumentException(SR.InvalidGuid);
        Id = id;
        Value = value;
    }

    internal Guid Id { get; }

    internal object Value
    {
        get => _value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            // validate the type information for the id against the id
            ExtendedPropertySerializer.Validate(Id, value);

            _value = value;
        }
    }

    public override int GetHashCode()
    {
        return Id.GetHashCode() ^ Value.GetHashCode();
    }

    public override bool Equals(object obj)
    {
        if (obj == null || obj.GetType() != GetType()) return false;

        var that = (ExtendedProperty)obj;

        if (that.Id == Id)
        {
            var type1 = Value.GetType();
            var type2 = that.Value.GetType();

            if (type1.IsArray && type2.IsArray)
            {
                var elementType1 = type1.GetElementType();
                var elementType2 = type2.GetElementType();
                if (elementType1 == elementType2 &&
                    elementType1.IsValueType &&
                    type1.GetArrayRank() == 1 &&
                    elementType2.IsValueType &&
                    type2.GetArrayRank() == 1)
                {
                    var array1 = (Array)Value;
                    var array2 = (Array)that.Value;
                    if (array1.Length == array2.Length)
                    {
                        for (var i = 0; i < array1.Length; i++)
                            if (!array1.GetValue(i).Equals(array2.GetValue(i)))
                                return false;

                        return true;
                    }
                }
            }
            else
            {
                return that.Value.Equals(Value);
            }
        }

        return false;
    }

    public static bool operator ==(ExtendedProperty first, ExtendedProperty second)
    {
        if ((object)first == null && (object)second == null) return true;

        if ((object)first == null || (object)second == null) return false;

        return first.Equals(second);
    }

    public static bool operator !=(ExtendedProperty first, ExtendedProperty second)
    {
        return !(first == second);
    }

    public override string ToString()
    {
        string val;
        if (Value == null)
            val = "<undefined value>";
        else if (Value is string)
            val = "\"" + Value + "\"";
        else
            val = Value.ToString();
        return KnownIds.ConvertToString(Id) + "," + val;
    }

    internal ExtendedProperty Clone()
    {
        //
        // the only properties we accept are value types or arrays of
        // value types with the exception of string.
        //
        var guid = Id; //Guid is a ValueType that copies on assignment
        var type = _value.GetType();

        //
        // check for the very common, copy on assignment
        // types (ValueType or string)
        //
        if (type.IsValueType || type == typeof(string))
            //
            // either ValueType or string is passed by value
            //
            return new ExtendedProperty(guid, _value);

        if (type.IsArray)
        {
            var elementType = type.GetElementType();
            if (elementType.IsValueType && type.GetArrayRank() == 1)
            {
                //
                // copy the array memebers, which we know are copy
                // on assignment value types
                //
                var newArray = Array.CreateInstance(elementType, ((Array)_value).Length);
                Array.Copy((Array)_value, newArray, ((Array)_value).Length);
                return new ExtendedProperty(guid, newArray);
            }
        }

        //
        // we didn't find a type we expect, throw
        //
        throw new InvalidOperationException(SR.InvalidDataTypeForExtendedProperty);
    }
}