// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Ink;

internal sealed class ExtendedPropertyCollection //does not implement ICollection, we don't need it
{
    // the set of ExtendedProperties stored in this collection
    private readonly List<ExtendedProperty> _extendedProperties = new();


    //used to optimize across Contains / Index calls
    private int _optimisticIndex = -1;

    internal object this[Guid attributeId]
    {
        get
        {
            var ep = GetExtendedPropertyById(attributeId);
            if (ep == null) throw new ArgumentException(SR.EPNotFound, nameof(attributeId));
            return ep.Value;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            for (var i = 0; i < _extendedProperties.Count; i++)
            {
                var currentProperty = _extendedProperties[i];

                if (currentProperty.Id == attributeId)
                {
                    var oldValue = currentProperty.Value;
                    //this will raise events
                    currentProperty.Value = value;

                    //raise change if anyone is listening
                    if (Changed != null)
                    {
                        ExtendedPropertiesChangedEventArgs eventArgs
                            = new(
                                new ExtendedProperty(currentProperty.Id, oldValue), //old prop
                                currentProperty); //new prop

                        Changed(this, eventArgs);
                    }

                    return;
                }
            }

            //
            //  we didn't find the Id in the collection, we need to add it.
            //  this will raise change notifications
            //
            ExtendedProperty attributeToAdd = new(attributeId, value);
            Add(attributeToAdd);
        }
    }

    internal ExtendedProperty this[int index] => _extendedProperties[index];

    internal int Count => _extendedProperties.Count;

    public override bool Equals(object o)
    {
        if (o == null || o.GetType() != GetType()) return false;

        //
        // compare counts
        //
        var that = (ExtendedPropertyCollection)o;
        if (that.Count != Count) return false;

        //
        // counts are equal, compare individual items
        // 
        //
        for (var x = 0; x < that.Count; x++)
        {
            var cont = false;
            for (var i = 0; i < _extendedProperties.Count; i++)
                if (_extendedProperties[i].Equals(that[x]))
                {
                    cont = true;
                    break;
                }

            if (!cont) return false;
        }

        return true;
    }

    public static bool operator ==(ExtendedPropertyCollection first, ExtendedPropertyCollection second)
    {
        // compare the GC ptrs for the obvious reference equality
        if (((object)first == null && (object)second == null) ||
            first == (object)second)
            return true;
        // otherwise, if one of the ptrs are null, but not the other then return false
        if ((object)first == null || (object)second == null) return false;
        // finally use the full `blown value-style comparison against the collection contents
        return first.Equals(second);
    }

    public static bool operator !=(ExtendedPropertyCollection first, ExtendedPropertyCollection second)
    {
        return !(first == second);
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    internal bool Contains(Guid attributeId)
    {
        for (var x = 0; x < _extendedProperties.Count; x++)
            if (_extendedProperties[x].Id == attributeId)
            {
                //
                // a typical pattern is to first check if 
                // ep.Contains(guid)
                // before accessing:
                // object o = ep[guid];
                //
                // I'm caching the index that contains returns so that we
                // can look there first for the guid in the indexer
                //
                _optimisticIndex = x;
                return true;
            }

        return false;
    }

    internal ExtendedPropertyCollection Clone()
    {
        ExtendedPropertyCollection copied = new();
        for (var x = 0; x < _extendedProperties.Count; x++) copied.Add(_extendedProperties[x].Clone());
        return copied;
    }

    internal void Add(Guid id, object value)
    {
        if (Contains(id)) throw new ArgumentException(SR.EPExists, nameof(id));

        ExtendedProperty extendedProperty = new(id, value);

        //this will raise change events
        Add(extendedProperty);
    }


    internal void Remove(Guid id)
    {
        if (!Contains(id)) throw new ArgumentException(SR.EPGuidNotFound, nameof(id));

        var propertyToRemove = GetExtendedPropertyById(id);
        Debug.Assert(propertyToRemove != null);

        _extendedProperties.Remove(propertyToRemove);

        //
        // this value is bogus now
        //
        _optimisticIndex = -1;

        // fire notification event
        if (Changed != null)
        {
            ExtendedPropertiesChangedEventArgs eventArgs
                = new(propertyToRemove, null);
            Changed(this, eventArgs);
        }
    }

    internal Guid[] GetGuidArray()
    {
        if (_extendedProperties.Count > 0)
        {
            var guids = new Guid[_extendedProperties.Count];
            for (var i = 0; i < _extendedProperties.Count; i++) guids[i] = this[i].Id;
            return guids;
        }

        return [];
    }

    internal event ExtendedPropertiesChangedEventHandler Changed;


    private void Add(ExtendedProperty extendedProperty)
    {
        Debug.Assert(!Contains(extendedProperty.Id), "ExtendedProperty already belongs to the collection");

        _extendedProperties.Add(extendedProperty);

        // fire notification event
        if (Changed != null)
        {
            ExtendedPropertiesChangedEventArgs eventArgs
                = new(null, extendedProperty);
            Changed(this, eventArgs);
        }
    }

    private ExtendedProperty GetExtendedPropertyById(Guid id)
    {
        //
        // a typical pattern is to first check if 
        // ep.Contains(guid)
        // before accessing:
        // object o = ep[guid];
        //
        // The last call to .Contains sets this index
        //
        if (_optimisticIndex != -1 &&
            _optimisticIndex < _extendedProperties.Count &&
            _extendedProperties[_optimisticIndex].Id == id)
            return _extendedProperties[_optimisticIndex];

        //we didn't find the ep optimistically, perform linear lookup
        for (var i = 0; i < _extendedProperties.Count; i++)
            if (_extendedProperties[i].Id == id)
                return _extendedProperties[i];

        return null;
    }
}