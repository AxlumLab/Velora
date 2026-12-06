// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  base shaping engine buffers
//
//

namespace MS.Internal.Shaping;

internal class ShaperBuffers
{
    // these are one per shaping engine (or per thread) and are kept around
    // between calls (ie, we allocate these once for the lifetime of this
    // ShapingWorkspace instance)

    public ShaperBuffers(ushort charCount, ushort glyphCount)
    {
        // the charCount is used to provide an initial size for the
        // various buffers used by the shaper(s).  These may
        // grow over the shaper's life
        GlyphInfoList = new GlyphInfoList(glyphCount > charCount ? glyphCount : charCount, 16, false);
        CharMap = new UshortList(charCount, 16);
        LayoutWorkspace = new OpenTypeLayoutWorkspace();

        CharMap.SetRange(0, charCount);
        if (glyphCount > 0) GlyphInfoList.SetRange(0, glyphCount);
    }

    // I have laid these out alphabetically.  If a particular variable has
    // an accessor with a different name than the variable, I've added a
    // comment in the position of the variable...

    public UshortList CharMap { get; private set; }


    public GlyphInfoList GlyphInfoList { get; set; }


    public OpenTypeLayoutWorkspace LayoutWorkspace { get; private set; }

    //                                          NextIx; see CurrentCharIx


    public ShaperFeaturesList TextFeatures { get; private set; }

    ~ShaperBuffers()
    {
        GlyphInfoList = null;
        CharMap = null;
        LayoutWorkspace = null;
        TextFeatures = null;
    }


    public bool Initialize(ushort charCount, ushort glyphCount)
    {
        if (charCount <= 0) return false;

        // clear charmap and resize it        
        if (CharMap.Length > 0) CharMap.Remove(0, CharMap.Length);
        CharMap.Insert(0, charCount);
        Debug.Assert(CharMap.Length == charCount);

        // clear glyphinfolist
        if (GlyphInfoList.Length > 0) GlyphInfoList.Remove(0, GlyphInfoList.Length);
        if (glyphCount > 0) GlyphInfoList.Insert(0, glyphCount);
        Debug.Assert(GlyphInfoList.Length == glyphCount);

        return true;
    }


    public bool InitializeFeatureList(ushort size, ushort keep)
    {
        if (TextFeatures == null)
        {
            TextFeatures = new ShaperFeaturesList();
            if (TextFeatures == null) return false;

            TextFeatures.Initialize(size);
        }
        else
        {
            TextFeatures.Resize(size, keep);
        }

        return true;
    }
}

internal class ShaperFeaturesList
{
    private ushort _featuresCount;

    private ushort _minimumAddCount;
    public int FeaturesCount => _featuresCount;

    public Feature[] Features { get; private set; }

    public int NextIx => _featuresCount;

    public uint CurrentTag => _featuresCount == 0 ? 0 : Features[_featuresCount - 1].Tag;

    public int Length => _featuresCount;

    public void SetFeatureParameter(ushort featureIx, uint paramValue)
    {
        Invariant.Assert(_featuresCount > featureIx);
        Features[featureIx].Parameter = paramValue;
    }

    internal bool Initialize(ushort newSize)
    {
        if (Features == null ||
            newSize > Features.Length ||
            newSize == 0)
        {
            var newArray = new Feature[newSize];
            if (newArray != null) Features = newArray;
        }

        _featuresCount = 0;
        _minimumAddCount = 3; // add space for init,med,final whenever we need to actually resize array
        return Features != null;
    }

    internal bool Resize(ushort newSize, ushort keepCount)
    {
        _featuresCount = keepCount; // 

        if (Features != null &&
            Features.Length != 0 &&
            keepCount > 0 &&
            Features.Length >= keepCount)
        {
            // make sure keep count is no bigger than current
            // array size
            var currentLength = (ushort)Features.Length;

            // make sure new size is at least as big as keep count
            if (newSize < keepCount) newSize = keepCount;

            // if new size is bigger than the current array, create
            // a new array
            if (newSize > currentLength)
            {
                // always use minimum leap for adding to array
                if (newSize < currentLength + _minimumAddCount) newSize = (ushort)(currentLength + _minimumAddCount);

                var newArray = new Feature[newSize];
                if (newArray == null)
                    // can't create new array, leave (at least we still
                    // have our current array)
                    return false;

                // Our client wants us to keep the first "keepCount" entries.
                // so copy them now.
                for (var i = 0; i < keepCount; ++i) newArray[i] = Features[i];

                Features = newArray;
            }
        }
        else
        {
            // nothing to keep, or currently no array so initialize
            return Initialize(newSize);
        }

        return true;
    }

    internal void AddFeature(Feature feature)
    {
        if (_featuresCount == Features.Length)
            // need more space, so resize the array
            if (!Resize((ushort)(_featuresCount + 1), _featuresCount))
                return; // can't resize array, fail quietly (not going
        // to apply this feature!)
        Features[_featuresCount] = feature;
        ++_featuresCount;
    }

    internal void AddFeature(ushort startIndex, ushort length, uint featureTag, uint parameter)
    {
        if (_featuresCount == Features.Length)
            // need more space
            if (!Resize((ushort)(_featuresCount + 1), _featuresCount))
                return;

        if (Features[_featuresCount] != null)
        {
            Features[_featuresCount].Tag = featureTag;
            Features[_featuresCount].StartIndex = startIndex;
            Features[_featuresCount].Length = length;
            Features[_featuresCount].Parameter = parameter;
        }
        else
        {
            Features[_featuresCount] = new Feature(startIndex, length, featureTag, parameter);
        }

        ++_featuresCount;
    }

    internal void AddFeature(ushort charIx, uint featureTag)
    {
        if (featureTag == 1) // "NotShaped"
            return;

        if (_featuresCount > 0) // if previous feature exists
        {
            // see if this feature can just be subsumed in the latest feature
            var latestFeatureIx = (ushort)(_featuresCount - 1);
            if ((featureTag == 0 || featureTag == Features[latestFeatureIx].Tag) &&
                Features[latestFeatureIx].StartIndex +
                Features[latestFeatureIx].Length == charIx)
                Features[latestFeatureIx].Length += 1;
            else
                // can't be added to previous feature, so add one.
                AddFeature(charIx,
                    1,
                    featureTag == 0 ? Features[latestFeatureIx].Tag : featureTag,
                    1);
        }
        else if (featureTag != 0) // cant' be "Same" (there's no feature yet)
        {
            AddFeature(charIx, 1, featureTag, 1);
        }
    }

    internal void UpdatePreviousShapedChar(uint featureTag)
    {
        if (featureTag <= 1) // nothing to do if "NotShaped" or "Same"
            return;

        if (_featuresCount > 0)
        {
            // see if this feature can just be subsumed in the latest feature
            var latestFeatureIx = (ushort)(_featuresCount - 1);

            if (Features[latestFeatureIx].Tag != featureTag)
                // the previous char's feature just applied to
                // it, so update its tag and we're done
                Features[latestFeatureIx].Tag = featureTag;
        }
    }
}