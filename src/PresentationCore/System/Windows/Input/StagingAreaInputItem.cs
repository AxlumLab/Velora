// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace System.Windows.Input;

public class StagingAreaInputItem
{
    private Hashtable _dictionary;

    // Only we can make these.
    internal StagingAreaInputItem(bool isMarker)
    {
        IsMarker = isMarker;
    }

    public InputEventArgs Input { get; private set; }

    internal bool IsMarker { get; }

    // For performace reasons, we try to reuse these event args.
    // Allow an existing item to be promoted by keeping the existing dictionary. 
    internal void Reset(InputEventArgs input, StagingAreaInputItem promote)
    {
        Input = input;

        if (promote != null && promote._dictionary != null)
        {
            _dictionary = (Hashtable)promote._dictionary.Clone();
        }
        else
        {
            if (_dictionary != null)
                _dictionary.Clear();
            else
                _dictionary = new Hashtable();
        }
    }

    public object GetData(object key)
    {
        return _dictionary[key];
    }

    public void SetData(object key, object value)
    {
        _dictionary[key] = value;
    }
}