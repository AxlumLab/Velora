// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Media;
using MS.Internal.Ink.InkSerializedFormat;

// Primary root namespace for TabletPC/Ink/Handwriting/Recognition in .NET

namespace System.Windows.Ink;

[TypeConverter(typeof(StrokeCollectionConverter))]
public partial class StrokeCollection : Collection<Stroke>, INotifyPropertyChanged, INotifyCollectionChanged
{
    private const string IndexerName = "Item[]";
    private const string CountName = "Count";
    public static readonly string InkSerializedFormat = "Ink Serialized Format";

    // private CollectionChanged event raiser
    private NotifyCollectionChangedEventHandler _collectionChanged;

    // Custom 'user-defined' attributes assigned to this collection
    //  In v1, these were called Ink.ExtendedProperties
    private ExtendedPropertyCollection _extendedProperties;

    // The private PropertyChanged event
    private PropertyChangedEventHandler _propertyChanged;

    public StrokeCollection()
    {
    }

    public StrokeCollection(IEnumerable<Stroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);

        var items = (List<Stroke>)Items;

        //unfortunately we have to check for dupes with this ctor
        foreach (var stroke in strokes)
        {
            if (items.Contains(stroke))
            {
                //clear and throw
                items.Clear();
                throw new ArgumentException(SR.StrokeIsDuplicated, nameof(strokes));
            }

            items.Add(stroke);
        }
    }

    public StrokeCollection(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead) throw new ArgumentException(SR.Image_StreamRead, nameof(stream));

        var seekableStream = GetSeekableStream(stream);
        if (seekableStream == null) throw new ArgumentException(SR.Invalid_isfData_Length, nameof(stream));

        //this will init our stroke collection
        StrokeCollectionSerializer serializer = new(this);
        serializer.DecodeISF(seekableStream);
    }


    internal ExtendedPropertyCollection ExtendedProperties
    {
        get
        {
            //
            // internal getter is used by the serialization code
            //
            if (_extendedProperties == null) _extendedProperties = new ExtendedPropertyCollection();

            return _extendedProperties;
        }
        private set
        {
            //
            // private setter used by copy
            //
            if (value != null) _extendedProperties = value;
        }
    }

    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
    {
        add => _collectionChanged += value;
        remove => _collectionChanged -= value;
    }

    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }


    public virtual void Save(Stream stream, bool compress)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanWrite) throw new ArgumentException(SR.Image_StreamWrite, nameof(stream));
        SaveIsf(stream, compress);
    }

    public void Save(Stream stream)
    {
        Save(stream, true);
    }

    internal void SaveIsf(Stream stream, bool compress)
    {
        StrokeCollectionSerializer serializer = new(this)
        {
            CurrentCompressionMode = compress ? CompressionMode.Compressed : CompressionMode.NoCompression
        };
        serializer.EncodeISF(stream);
    }

    private Stream GetSeekableStream(Stream stream)
    {
        Debug.Assert(stream != null);
        Debug.Assert(stream.CanRead);
        if (stream.CanSeek)
        {
            var bytesToRead = (int)(stream.Length - stream.Position);
            if (bytesToRead < 1) return null; //nothing to read
            //we can write to this
            return stream;
        }

        //Not all Stream implementations support Length.  Streams derived from 
        //NetworkStream and CryptoStream are the primary examples, but there are others
        //theyll throw NotSupportedException
        MemoryStream ms = new();

        var bufferSize = 4096;
        var buffer = new byte[bufferSize];
        var count = bufferSize;
        while (count == bufferSize)
        {
            count = stream.Read(buffer, 0, 4096);
            ms.Write(buffer, 0, count);
        }

        ms.Position = 0;
        return ms;
    }

    public void AddPropertyData(Guid propertyDataId, object propertyData)
    {
        DrawingAttributes.ValidateStylusTipTransform(propertyDataId, propertyData);
        object oldValue = null;
        if (ContainsPropertyData(propertyDataId))
        {
            oldValue = GetPropertyData(propertyDataId);
            ExtendedProperties[propertyDataId] = propertyData;
        }
        else
        {
            ExtendedProperties.Add(propertyDataId, propertyData);
        }

        // fire notification
        OnPropertyDataChanged(new PropertyDataChangedEventArgs(propertyDataId, propertyData, oldValue));
    }

    public void RemovePropertyData(Guid propertyDataId)
    {
        var propertyData = GetPropertyData(propertyDataId);
        ExtendedProperties.Remove(propertyDataId);
        // fire notification
        OnPropertyDataChanged(new PropertyDataChangedEventArgs(propertyDataId, null, propertyData));
    }

    public object GetPropertyData(Guid propertyDataId)
    {
        if (propertyDataId == Guid.Empty) throw new ArgumentException(SR.InvalidGuid, nameof(propertyDataId));

        return ExtendedProperties[propertyDataId];
    }

    public Guid[] GetPropertyDataIds()
    {
        return ExtendedProperties.GetGuidArray();
    }

    public bool ContainsPropertyData(Guid propertyDataId)
    {
        return ExtendedProperties.Contains(propertyDataId);
    }

    public void Transform(Matrix transformMatrix, bool applyToStylusTip)
    {
        // Ensure that the transformMatrix is invertible.
        if (!transformMatrix.HasInverse)
            throw new ArgumentException(SR.MatrixNotInvertible, nameof(transformMatrix));

        // if transformMatrix is identity or the StrokeCollection is empty
        //      then no change will occur anyway
        if (transformMatrix.IsIdentity || Count == 0) return;

        // Apply the transform to each strokes
        foreach (var stroke in this)
            // Presharp gives a warning when get methods might deref a null.  It's complaining
            // here that 'stroke'' could be null, but StrokeCollection never allows nulls to be added
            // so this is not possible
            stroke.Transform(transformMatrix, applyToStylusTip);
    }

    public virtual StrokeCollection Clone()
    {
        StrokeCollection clone = new();
        foreach (var s in this)
            // Presharp gives a warning when get methods might deref a null.  It's complaining
            // here that s could be null, but StrokeCollection never allows nulls to be added
            // so this is not possible
            clone.Add(s.Clone());

        //
        // clone epc if we have them
        //
        if (_extendedProperties != null) clone._extendedProperties = _extendedProperties.Clone();
        return clone;
    }

    protected sealed override void ClearItems()
    {
        if (Count > 0)
        {
            StrokeCollection removed = new();
            for (var x = 0; x < Count; x++) ((List<Stroke>)removed.Items).Add(this[x]);

            base.ClearItems();

            RaiseStrokesChanged(null, removed, -1);
        }
    }

    protected sealed override void RemoveItem(int index)
    {
        var removedStroke = this[index];
        base.RemoveItem(index);

        StrokeCollection removed = new();
        ((List<Stroke>)removed.Items).Add(removedStroke);
        RaiseStrokesChanged(null, removed, index);
    }

    protected sealed override void InsertItem(int index, Stroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        if (IndexOf(stroke) != -1) throw new ArgumentException(SR.StrokeIsDuplicated, nameof(stroke));

        base.InsertItem(index, stroke);

        StrokeCollection addedStrokes = new();
        ((List<Stroke>)addedStrokes.Items).Add(stroke);
        RaiseStrokesChanged(addedStrokes, null, index);
    }

    protected sealed override void SetItem(int index, Stroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        if (IndexOf(stroke) != -1) throw new ArgumentException(SR.StrokeIsDuplicated, nameof(stroke));

        var removedStroke = this[index];
        base.SetItem(index, stroke);

        StrokeCollection removed = new();
        ((List<Stroke>)removed.Items).Add(removedStroke);

        StrokeCollection added = new();
        ((List<Stroke>)added.Items).Add(stroke);
        RaiseStrokesChanged(added, removed, index);
    }

    public new int IndexOf(Stroke stroke)
    {
        if (stroke == null)
            //we never allow null strokes
            return -1;
        for (var i = 0; i < Count; i++)
            if (ReferenceEquals(this[i], stroke))
                return i;

        return -1;
    }

    public void Remove(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count == 0)
            // NOTICE-2004/06/08-WAYNEZEN:
            // We don't throw if an empty collection is going to be removed. And there is no event either.
            // This rule is also applied to invoking Clear() with an empty StrokeCollection.
            return;

        var indexes = GetStrokeIndexes(strokes);
        if (indexes == null)
        {
            // At least one stroke doesn't exist in our collection. We throw.
            ArgumentException ae = new(SR.InvalidRemovedStroke, nameof(strokes));
            //
            // we add a tag here so we can check for this in EraserBehavior.OnPointEraseResultChanged
            // to determine if this method is the origin of an ArgumentException we harden against
            //
            ae.Data.Add("System.Windows.Ink.StrokeCollection", "");
            throw ae;
        }

        for (var x = indexes.Length - 1; x >= 0; x--)
            //bypass this.RemoveAt, which calls changed events
            //and call our protected List<Stroke> directly
            //remove from the back so the indexes are correct
            ((List<Stroke>)Items).RemoveAt(indexes[x]);

        RaiseStrokesChanged(null, strokes, indexes[0]);
    }

    public void Add(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count == 0)
            // NOTICE-2004/06/08-WAYNEZEN:
            // We don't throw if an empty collection is going to be added. And there is no event either.
            return;

        var index = Count;

        //validate that none of the strokes exist in the collection
        for (var x = 0; x < strokes.Count; x++)
        {
            var stroke = strokes[x];
            if (IndexOf(stroke) != -1) throw new ArgumentException(SR.StrokeIsDuplicated, nameof(strokes));
        }

        //add the strokes
        //bypass this.AddRange, which calls changed events
        //and call our protected List<Stroke> directly
        ((List<Stroke>)Items).AddRange(strokes);

        RaiseStrokesChanged(strokes, null, index);
    }

    public void Replace(Stroke strokeToReplace, StrokeCollection strokesToReplaceWith)
    {
        if (strokeToReplace == null) throw new ArgumentNullException(SR.EmptyScToReplace);

        StrokeCollection strokesToReplace = new();
        strokesToReplace.Add(strokeToReplace);
        Replace(strokesToReplace, strokesToReplaceWith);
    }

    public void Replace(StrokeCollection strokesToReplace, StrokeCollection strokesToReplaceWith)
    {
        if (strokesToReplace == null) throw new ArgumentNullException(SR.EmptyScToReplace);
        if (strokesToReplaceWith == null) throw new ArgumentNullException(SR.EmptyScToReplaceWith);

        var replaceCount = strokesToReplace.Count;
        if (replaceCount == 0)
        {
            ArgumentException ae = new(SR.EmptyScToReplace, nameof(strokesToReplace));
            //
            // we add a tag here so we can check for this in EraserBehavior.OnPointEraseResultChanged
            // to determine if this method is the origin of an ArgumentException we harden against
            //
            ae.Data.Add("System.Windows.Ink.StrokeCollection", "");
            throw ae;
        }

        var indexes = GetStrokeIndexes(strokesToReplace);
        if (indexes == null)
        {
            // At least one stroke doesn't exist in our collection. We throw.
            ArgumentException ae = new(SR.InvalidRemovedStroke, nameof(strokesToReplace));
            //
            // we add a tag here so we can check for this in EraserBehavior.OnPointEraseResultChanged
            // to determine if this method is the origin of an ArgumentException we harden against
            //
            ae.Data.Add("System.Windows.Ink.StrokeCollection", "");
            throw ae;
        }


        //validate that none of the relplaceWith strokes exist in the collection
        for (var x = 0; x < strokesToReplaceWith.Count; x++)
        {
            var stroke = strokesToReplaceWith[x];
            if (IndexOf(stroke) != -1) throw new ArgumentException(SR.StrokeIsDuplicated, nameof(strokesToReplaceWith));
        }

        //bypass this.RemoveAt / InsertRange, which calls changed events
        //and call our protected List<Stroke> directly
        for (var x = indexes.Length - 1; x >= 0; x--)
            //bypass this.RemoveAt, which calls changed events
            //and call our protected List<Stroke> directly
            //remove from the back so the indexes are correct
            ((List<Stroke>)Items).RemoveAt(indexes[x]);

        if (strokesToReplaceWith.Count > 0)
            //insert at the 
            ((List<Stroke>)Items).InsertRange(indexes[0], strokesToReplaceWith);


        RaiseStrokesChanged(strokesToReplaceWith, strokesToReplace, indexes[0]);
    }

    internal void AddWithoutEvent(Stroke stroke)
    {
        Debug.Assert(stroke != null && IndexOf(stroke) == -1);
        ((List<Stroke>)Items).Add(stroke);
    }

    public event StrokeCollectionChangedEventHandler StrokesChanged;

    internal event StrokeCollectionChangedEventHandler StrokesChangedInternal;

    public event PropertyDataChangedEventHandler PropertyDataChanged;


    protected virtual void OnStrokesChanged(StrokeCollectionChangedEventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        //raise our internal event first.  This is used by
        //our Renderer and IncrementalHitTester since if they can assume
        //they are the first in the delegate chain, they can be optimized
        //to not have to handle out of order events caused by 3rd party code
        //getting called first
        if (StrokesChangedInternal != null) StrokesChangedInternal(this, e);
        if (StrokesChanged != null) StrokesChanged(this, e);
        if (_collectionChanged != null)
        {
            //raise CollectionChanged.  We support the following 
            //NotifyCollectionChangedActions
            NotifyCollectionChangedEventArgs args = null;
            if (Count == 0)
            {
                //Reset
                Debug.Assert(e.Removed.Count > 0);
                args = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset);
            }
            else if (e.Added.Count == 0)
            {
                //Remove
                args = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, e.Removed, e.Index);
            }
            else if (e.Removed.Count == 0)
            {
                //Add
                args = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, e.Added, e.Index);
            }
            else
            {
                //Replace
                args = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, e.Added, e.Removed,
                    e.Index);
            }

            _collectionChanged(this, args);
        }
    }


    protected virtual void OnPropertyDataChanged(PropertyDataChangedEventArgs e)
    {
        if (null == e) throw new ArgumentNullException(nameof(e), SR.EventArgIsNull);

        if (PropertyDataChanged != null) PropertyDataChanged(this, e);
    }

    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (_propertyChanged != null) _propertyChanged(this, e);
    }


    private int OptimisticIndexOf(int startingIndex, Stroke stroke)
    {
        Debug.Assert(startingIndex >= 0);
        for (var x = startingIndex; x < Count; x++)
            if (this[x] == stroke)
                return x;

        //we didn't find anything on the first pass, now search the beginning
        for (var x = 0; x < startingIndex; x++)
            if (this[x] == stroke)
                return x;

        return -1;
    }

    private int[] GetStrokeIndexes(StrokeCollection strokes)
    {
        //to keep from walking the StrokeCollection twice for each stroke, we will maintain an index of
        //strokes to remove as we go
        var indexes = new int[strokes.Count];
        for (var x = 0; x < indexes.Length; x++) indexes[x] = int.MaxValue;

        var currentIndex = 0;
        var highestIndex = -1;
        var usedIndexCount = 0;
        for (var x = 0; x < strokes.Count; x++)
        {
            currentIndex = OptimisticIndexOf(currentIndex, strokes[x]);
            if (currentIndex == -1)
                //stroke doe3sn't exist, bail out.
                return null;

            //
            // optimize for the most common case... replace is passes strokes
            // in contiguous order.  Only do the sort if we need to
            //
            if (currentIndex > highestIndex)
            {
                //write current to the next available slot
                indexes[usedIndexCount++] = currentIndex;
                highestIndex = currentIndex;
                continue;
            }

            //keep in sorted order (smallest to largest) with a simple insertion sort
            for (var y = 0; y < indexes.Length; y++)
                if (currentIndex < indexes[y])
                {
                    if (indexes[y] != int.MaxValue)
                        //shift from the end
                        for (var i = indexes.Length - 1; i > y; i--)
                            indexes[i] = indexes[i - 1];

                    indexes[y] = currentIndex;
                    usedIndexCount++;

                    if (currentIndex > highestIndex) highestIndex = currentIndex;
                    break;
                }
        }

        return indexes;
    }

    // This function will invoke OnStrokesChanged method.
    //      addedStrokes    -   the collection which contains the added strokes during the previous op.
    //      removedStrokes  -   the collection which contains the removed strokes during the previous op.
    private void RaiseStrokesChanged(StrokeCollection addedStrokes, StrokeCollection removedStrokes, int index)
    {
        StrokeCollectionChangedEventArgs eventArgs =
            new(addedStrokes, removedStrokes, index);

        // Invoke OnPropertyChanged
        OnPropertyChanged(CountName);
        OnPropertyChanged(IndexerName);

        // Invoke OnStrokesChanged which will fire the StrokesChanged event AND the CollectionChanged event.
        OnStrokesChanged(eventArgs);
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }

    //
    // Nested types...
    //

    internal class ReadOnlyStrokeCollection : StrokeCollection, ICollection<Stroke>, IList
    {
        internal ReadOnlyStrokeCollection(StrokeCollection strokeCollection)
        {
            if (strokeCollection != null) ((List<Stroke>)Items).AddRange(strokeCollection);
        }

        bool ICollection<Stroke>.IsReadOnly => true;

        bool IList.IsReadOnly => true;

        protected override void OnStrokesChanged(StrokeCollectionChangedEventArgs e)
        {
            throw new NotSupportedException(SR.StrokeCollectionIsReadOnly);
        }
    }
}