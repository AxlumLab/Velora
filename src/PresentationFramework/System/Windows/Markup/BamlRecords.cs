// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose:  Contains implementation for specific BamlRecords
*
\***************************************************************************/

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
#if !PBTCOMPILER
using System.Windows.Media;
// SafeSecurityHelper
#endif

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

// Types of records.  Note that this is a superset of XamlNodeTypes
internal enum BamlRecordType : byte
{
    // !!BamlRecordManager class relies on Unknown = 0 for initialization
    Unknown = 0,

    DocumentStart, // 1

    DocumentEnd, // 2

    ElementStart, // 3

    ElementEnd, // 4

    Property, // 5

    PropertyCustom, // 6

    PropertyComplexStart, // 7

    PropertyComplexEnd, // 8

    PropertyArrayStart, // 9

    PropertyArrayEnd, // 10

    PropertyIListStart, // 11

    PropertyIListEnd, // 12

    PropertyIDictionaryStart, // 13

    PropertyIDictionaryEnd, // 14

    LiteralContent, // 15

    Text, // 16

    TextWithConverter, // 17

    RoutedEvent, // 18

    ClrEvent, // 19

    XmlnsProperty, // 20

    XmlAttribute, // 21

    ProcessingInstruction, // 22

    Comment, // 23

    DefTag, // 24

    DefAttribute, // 25

    EndAttributes, // 26

    PIMapping, // 27

    AssemblyInfo, // 28

    TypeInfo, // 29

    TypeSerializerInfo, // 30

    AttributeInfo, // 31

    StringInfo, // 32

    PropertyStringReference, // 33

    PropertyTypeReference, // 34

    PropertyWithExtension, // 35

    PropertyWithConverter, // 36

    DeferableContentStart, // 37

    DefAttributeKeyString, // 38

    DefAttributeKeyType, // 39

    KeyElementStart, // 40


    KeyElementEnd, // 41

    ConstructorParametersStart, // 42

    ConstructorParametersEnd, // 43

    ConstructorParameterType, // 44

    ConnectionId, // 45

    ContentProperty, // 46

    NamedElementStart, // 47

    StaticResourceStart, // 48

    StaticResourceEnd, // 49

    StaticResourceId, // 50

    TextWithId, // 51

    PresentationOptionsAttribute, // 52

    LineNumberAndPosition, // 53

    LinePosition, // 54

    OptimizedStaticResource, // 55

    PropertyWithStaticResourceId, // 56

    LastRecordType
}

internal enum BamlAttributeUsage : short
{
    Default = 0,

    XmlLang,

    XmlSpace,

    RuntimeName
}

// This class handles allocation, read and write management of baml records.
internal class BamlRecordManager
{
    // Cache of BamlRecords, used during read, to avoid lots of records from being
    // created.  If a record gets pinned (BamlRecord.IsPinned gets set), it is not re-used.

#if !PBTCOMPILER
    private readonly BamlRecord[] _readCache = new BamlRecord[(int)BamlRecordType.LastRecordType];
#endif

    // Cache of BamlRecords, used during write, also to avoid lots of records
    // from being created.

    private BamlRecord[] _writeCache; //new BamlRecord[(int)BamlRecordType.LastRecordType];

    internal static bool TreatAsIAddChild(Type parentObjectType)
    {
        return KnownTypes.Types[(int)KnownElements.IAddChildInternal].IsAssignableFrom(parentObjectType);
    }

    internal static BamlRecordType GetPropertyStartRecordType(Type propertyType, bool propertyCanWrite)
    {
        BamlRecordType recordType;
        if (propertyType.IsArray)
            recordType = BamlRecordType.PropertyArrayStart;
#if PBTCOMPILER
        else if (ReflectionHelper.GetMscorlibType(typeof(IDictionary)).IsAssignableFrom(propertyType))
        {
            recordType = BamlRecordType.PropertyIDictionaryStart;
        }
        else if (ReflectionHelper.GetMscorlibType(typeof(IList)).IsAssignableFrom(propertyType) ||
           BamlRecordManager.TreatAsIAddChild(propertyType) ||
           (ReflectionHelper.GetMscorlibType(typeof(IEnumerable)).IsAssignableFrom(propertyType) && !propertyCanWrite))
#else
        else if (typeof(IDictionary).IsAssignableFrom(propertyType))
            recordType = BamlRecordType.PropertyIDictionaryStart;
        else if (typeof(IList).IsAssignableFrom(propertyType) ||
                 TreatAsIAddChild(propertyType) ||
                 (typeof(IEnumerable).IsAssignableFrom(propertyType) && !propertyCanWrite))
#endif
            // we're a list if:
            // 1) the property type is an IList.
            // 2) the property type is an IAddChild (internal).
            // 3) the property type is an IEnumerable and read-only and the parent is an IAddChild (internal).
            // for the third case, we can't check the parent until run-time.
            recordType = BamlRecordType.PropertyIListStart;
        else
            recordType = BamlRecordType.PropertyComplexStart;

        return recordType;
    }

#if !PBTCOMPILER
    internal BamlRecord CloneRecord(BamlRecord record)
    {
        BamlRecord newRecord;

        switch (record.RecordType)
        {
            case BamlRecordType.ElementStart:
                if (record is BamlNamedElementStartRecord)
                    newRecord = new BamlNamedElementStartRecord();
                else
                    newRecord = new BamlElementStartRecord();
                break;

            case BamlRecordType.PropertyCustom:
                if (record is BamlPropertyCustomWriteInfoRecord)
                    newRecord = new BamlPropertyCustomWriteInfoRecord();
                else
                    newRecord = new BamlPropertyCustomRecord();
                break;

            default:
                newRecord = AllocateRecord(record.RecordType);
                break;
        }

        record.Copy(newRecord);

        return newRecord;
    }
#endif

    // Helper function to create a BamlRecord from a BamlRecordType
    private BamlRecord AllocateWriteRecord(BamlRecordType recordType)
    {
        var record = recordType switch
        {
            BamlRecordType.PropertyCustom => new BamlPropertyCustomWriteInfoRecord(),
            _ => AllocateRecord(recordType)
        };
        return record;
    }

    // Helper function to create a BamlRecord from a BamlRecordType
    private BamlRecord AllocateRecord(BamlRecordType recordType)
    {
        BamlRecord record;

        switch (recordType)
        {
            case BamlRecordType.DocumentStart:
                record = new BamlDocumentStartRecord();
                break;
            case BamlRecordType.DocumentEnd:
                record = new BamlDocumentEndRecord();
                break;
            case BamlRecordType.ConnectionId:
                record = new BamlConnectionIdRecord();
                break;
            case BamlRecordType.ElementStart:
                record = new BamlElementStartRecord();
                break;
            case BamlRecordType.ElementEnd:
                record = new BamlElementEndRecord();
                break;
            case BamlRecordType.DeferableContentStart:
                record = new BamlDeferableContentStartRecord();
                break;
            case BamlRecordType.DefAttributeKeyString:
                record = new BamlDefAttributeKeyStringRecord();
                break;
            case BamlRecordType.DefAttributeKeyType:
                record = new BamlDefAttributeKeyTypeRecord();
                break;
            case BamlRecordType.LiteralContent:
                record = new BamlLiteralContentRecord();
                break;
            case BamlRecordType.Property:
                record = new BamlPropertyRecord();
                break;
            case BamlRecordType.PropertyWithConverter:
                record = new BamlPropertyWithConverterRecord();
                break;
            case BamlRecordType.PropertyStringReference:
                record = new BamlPropertyStringReferenceRecord();
                break;
            case BamlRecordType.PropertyTypeReference:
                record = new BamlPropertyTypeReferenceRecord();
                break;
            case BamlRecordType.PropertyWithExtension:
                record = new BamlPropertyWithExtensionRecord();
                break;
            case BamlRecordType.PropertyCustom:
                record = new BamlPropertyCustomRecord();
                break;
            case BamlRecordType.PropertyComplexStart:
                record = new BamlPropertyComplexStartRecord();
                break;
            case BamlRecordType.PropertyComplexEnd:
                record = new BamlPropertyComplexEndRecord();
                break;
            case BamlRecordType.RoutedEvent:
                record = new BamlRoutedEventRecord();
                break;
            case BamlRecordType.PropertyArrayStart:
                record = new BamlPropertyArrayStartRecord();
                break;
            case BamlRecordType.PropertyArrayEnd:
                record = new BamlPropertyArrayEndRecord();
                break;
            case BamlRecordType.PropertyIListStart:
                record = new BamlPropertyIListStartRecord();
                break;
            case BamlRecordType.PropertyIListEnd:
                record = new BamlPropertyIListEndRecord();
                break;
            case BamlRecordType.PropertyIDictionaryStart:
                record = new BamlPropertyIDictionaryStartRecord();
                break;
            case BamlRecordType.PropertyIDictionaryEnd:
                record = new BamlPropertyIDictionaryEndRecord();
                break;
            case BamlRecordType.Text:
                record = new BamlTextRecord();
                break;
            case BamlRecordType.TextWithConverter:
                record = new BamlTextWithConverterRecord();
                break;
            case BamlRecordType.TextWithId:
                record = new BamlTextWithIdRecord();
                break;
            case BamlRecordType.XmlnsProperty:
                record = new BamlXmlnsPropertyRecord();
                break;
            case BamlRecordType.PIMapping:
                record = new BamlPIMappingRecord();
                break;
            case BamlRecordType.DefAttribute:
                record = new BamlDefAttributeRecord();
                break;
            case BamlRecordType.PresentationOptionsAttribute:
                record = new BamlPresentationOptionsAttributeRecord();
                break;
            case BamlRecordType.KeyElementStart:
                record = new BamlKeyElementStartRecord();
                break;
            case BamlRecordType.KeyElementEnd:
                record = new BamlKeyElementEndRecord();
                break;
            case BamlRecordType.ConstructorParametersStart:
                record = new BamlConstructorParametersStartRecord();
                break;
            case BamlRecordType.ConstructorParametersEnd:
                record = new BamlConstructorParametersEndRecord();
                break;
            case BamlRecordType.ConstructorParameterType:
                record = new BamlConstructorParameterTypeRecord();
                break;
            case BamlRecordType.ContentProperty:
                record = new BamlContentPropertyRecord();
                break;
            case BamlRecordType.AssemblyInfo:
            case BamlRecordType.TypeInfo:
            case BamlRecordType.TypeSerializerInfo:
            case BamlRecordType.AttributeInfo:
            case BamlRecordType.StringInfo:
                Debug.Fail("Assembly, Type and Attribute records are not cached, so don't ask for one.");
                record = null;
                break;
            case BamlRecordType.StaticResourceStart:
                record = new BamlStaticResourceStartRecord();
                break;
            case BamlRecordType.StaticResourceEnd:
                record = new BamlStaticResourceEndRecord();
                break;
            case BamlRecordType.StaticResourceId:
                record = new BamlStaticResourceIdRecord();
                break;
            case BamlRecordType.LineNumberAndPosition:
                record = new BamlLineAndPositionRecord();
                break;
            case BamlRecordType.LinePosition:
                record = new BamlLinePositionRecord();
                break;
            case BamlRecordType.OptimizedStaticResource:
                record = new BamlOptimizedStaticResourceRecord();
                break;
            case BamlRecordType.PropertyWithStaticResourceId:
                record = new BamlPropertyWithStaticResourceIdRecord();
                break;
            default:
                Debug.Fail("Unknown RecordType");
                record = null;
                break;
        }

        return record;
    }

    // This should only be called from BamlRecordWriter -- it gets a record from the record
    // cache that must be freed with ReleaseRecord before GetRecord is called again.
    internal BamlRecord GetWriteRecord(BamlRecordType recordType)
    {
        // Create the cache of records used in writing, on demand

        _writeCache ??= new BamlRecord[(int)BamlRecordType.LastRecordType];

        var record = _writeCache[(int)recordType];
        if (null == record)
            record = AllocateWriteRecord(recordType);
        else
            _writeCache[(int)recordType] = null;

        // It is important to set RecordSize for variable size records
        // to a negative number to indicate that it has not been set yet.
        // Fixed size records should ignore this set.
        record.RecordSize = -1;
        return record;
    }


    //+---------------------------------------------------------------------------------------------
    //
    //  ReleaseWriteRecord
    //
    //  Frees a record originally claimed with GetWriteRecord. Note that records in the
    //  read cache are implicitly recycled, and records in the write cache are explicitly
    //  recycled (i.e., there's a ReleaseWriteRecord, but no ReleaseReadRecord).
    //
    //+---------------------------------------------------------------------------------------------

    internal void ReleaseWriteRecord(BamlRecord record)
    {
        // Put the write record back into the cache, if we're allowed to recycle it.

        if (!record.IsPinned)
        {
            Debug.Assert(null == _writeCache[(int)record.RecordType]);
            if (null != _writeCache[(int)record.RecordType])
                // This is really an internal error.
                throw new InvalidOperationException(SR.ParserMultiBamls);
            _writeCache[(int)record.RecordType] = record;
        }
    }
#if !PBTCOMPILER
    // Genericaly load and create the proper class.
    // This method assumes the seek pointer has already moved passed the recordType
    // field and is at the RecordSize or record contents (depending on record).
    // This method is used so the caller can first read the type of record, and expects
    // to get back the entire record, or nothing (for async support).
    internal BamlRecord ReadNextRecord(
        BinaryReader bamlBinaryReader,
        long bytesAvailable,
        BamlRecordType recordType)
    {
        BamlRecord bamlRecord; // = null

        // Create the proper BamlRecord based on the recordType.  The assembly,
        // type and attribute records are created every time, since they are
        // used by the BamlMapTable.  The other records are re-used, so they
        // are created once and cached.
        switch (recordType)
        {
            case BamlRecordType.AssemblyInfo:
                bamlRecord = new BamlAssemblyInfoRecord();
                break;
            case BamlRecordType.TypeInfo:
                bamlRecord = new BamlTypeInfoRecord();
                break;
            case BamlRecordType.TypeSerializerInfo:
                bamlRecord = new BamlTypeInfoWithSerializerRecord();
                break;
            case BamlRecordType.AttributeInfo:
                bamlRecord = new BamlAttributeInfoRecord();
                break;
            case BamlRecordType.StringInfo:
                bamlRecord = new BamlStringInfoRecord();
                break;
            case BamlRecordType.DefAttributeKeyString:
                bamlRecord = new BamlDefAttributeKeyStringRecord();
                break;
            case BamlRecordType.DefAttributeKeyType:
                bamlRecord = new BamlDefAttributeKeyTypeRecord();
                break;
            case BamlRecordType.KeyElementStart:
                bamlRecord = new BamlKeyElementStartRecord();
                break;

            default:

                // Get the current record from the cache.  If there's nothing there yet,
                // or if what is there is pinned, then create one.  Note that records in the
                // read cache are implicitly recycled, and records in the write cache are explicitly
                // recycled (i.e., there's a ReleaseWriteRecord, but no ReleaseReadRecord).

                bamlRecord = _readCache[(int)recordType];
                if (null == bamlRecord || bamlRecord.IsPinned)
                    bamlRecord = _readCache[(int)recordType] = AllocateRecord(recordType);

                break;
        }

        bamlRecord.Next = null;

        if (null != bamlRecord)
        {
            // If LoadRecordSize indicates it can determine the record size
            // and has determined that there is enough content to load the
            // entire record, then continue.
            if (bamlRecord.LoadRecordSize(bamlBinaryReader, bytesAvailable) &&
                bytesAvailable >= bamlRecord.RecordSize)
                bamlRecord.LoadRecordData(bamlBinaryReader);
            else
                bamlRecord = null;
        }

        return bamlRecord;
    }

    internal static IAddChild AsIAddChild(object obj)
    {
        IAddChild iac = obj as IAddChildInternal;
        return iac;
    }
#endif
}

// The base of all baml records.  This gives a fixed size record that contains
// line number information used for generating error messages.  Note that the
// line number information is not currently written out to the baml stream.
internal abstract class BamlRecord
{
    // Size of the record type field in the baml file.
    internal const int RecordTypeFieldLength = 1;

    // Allocate space in _flags.


    // Internal flags for efficient storage
    // NOTE: bits here are used by sub-classes also.
    // This BitVector32 field is shared by subclasses to save working set.  Sharing flags like this
    // is easier in e.g. FrameworkElement, where the class hierarchy is linear, but can be bug-prone otherwise.  To make the
    // code less fragile, each class abstractly provides it's last section to subclasses(LastFlagsSection), which they can
    // use in their call to CreateSection.

    internal BitVector32 _flags;


#if !PBTCOMPILER
#endif


    // Actual size of the complete BamlRecord (excluding RecordType) in bytes.
    // Currently limited to 2 gigabytes.  Default size is 0 bytes of data.
    // Subclasses must override if they have a different size.
    internal virtual int RecordSize
    {
        get => 0;
        set => Debug.Assert(value == -1, "Setting fixed record to an invalid size");
    }

    // Identifies the type off BAML record.  This is used when casting to
    // a BamlRecord subclass.  All subclasses **MUST** override this.
    internal virtual BamlRecordType RecordType
    {
        get
        {
            Debug.Fail("Must override RecordType");
            return BamlRecordType.Unknown;
        }
    }


#if !PBTCOMPILER
    // Next Record pointer - used in BamlObjectFactory
    internal BamlRecord Next { get; set; }
#endif

    // The BamlRecorManager keeps a cache of baml records and tries to reuse them automatically.
    // To keep a record from being cached, it can be pinned.  For correct pinning we keep a
    // pin count.  To save working set, we only have two bits for the reference count.
    // So if the reference count reaches three the record becomes permanently pinned.

    internal bool IsPinned => PinnedCount > 0;

    // (See comment on IsPinned.)
    internal int PinnedCount
    {
        get => _flags[LastFlagsSection];

        set
        {
            Debug.Assert(value is <= 3 and >= 0);
            _flags[LastFlagsSection] = value;
        }
    }

    // This provides subclasses with a referece section to create their own section.
    internal static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(3 /* Allocates two bits to store values up to 3 */);

    // Writes data at the current position seek pointer points
    // to byte after the end of record when done.
    internal virtual void Write(BinaryWriter bamlBinaryWriter)
    {
        // BamlRecords may be used without a stream, so if you attempt to write when there
        // isn't a writer, just ignore it.
        if (bamlBinaryWriter == null) return;

        // Baml records always start with record type
        bamlBinaryWriter.Write((byte)RecordType);

        // IMPORTANT:  The RecordType is the last thing written before calling
        //             WriteRecordData.  Some records assume the record type is located
        //             directly before the current stream location and may change it, so
        //             don't change where the record type is written in the stream!!!
        //             Paint is one example of a DP object that will seek back to change
        //             the record type if it is unable to serialize itself.
        WriteRecordData(bamlBinaryWriter);
    }

    // Write contents of the record, excluding size (if any) and record type.
    // If the subclass has no specific data to write out, don't override this.
    internal virtual void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
    }

    // (See comment on IsPinned.)
    internal void Pin()
    {
        if (PinnedCount < 3) ++PinnedCount;
    }

#if !PBTCOMPILER
    // If there are enough bytes available, load the record size from the
    // binary reader.  For fixed size records that derive from BamlRecord,
    // there is no size field in the baml file, so this always succeeds.
    internal virtual bool LoadRecordSize(
        BinaryReader bamlBinaryReader,
        long bytesAvailable)
    {
        return true;
    }

    // Load record data.  This does not include the record type, or the
    // size field, which are loaded separately.  If the subclass has no
    // specific data to load, then don't override this.
    internal virtual void LoadRecordData(BinaryReader bamlBinaryReader)
    {
    }
#endif

#if !PBTCOMPILER
    // (See comment on IsPinned.)
    internal void Unpin()
    {
        if (PinnedCount < 3) --PinnedCount;
    }

    internal virtual void Copy(BamlRecord record)
    {
        record._flags = _flags;
        record.Next = Next;
    }

#endif

#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{RecordType}");
    }

    protected static string GetTypeName(int typeId)
    {
        var typeName = typeId.ToString(CultureInfo.InvariantCulture);
        if (typeId < 0)
        {
            var elm = (KnownElements)(-typeId);
            typeName = elm.ToString();
        }

        return typeName;
    }


    // This helper checks for records that indicate that you're out of
    // an element start, and into it's "content" (in the xml sense).
    // We have to infer this, because unlike Xml, Baml doesn't provide
    // an end-attributes record.

    internal static bool IsContentRecord(BamlRecordType bamlRecordType)
    {
        return bamlRecordType is BamlRecordType.PropertyComplexStart
            or
            BamlRecordType.PropertyArrayStart
            or
            BamlRecordType.PropertyIListStart
            or
            BamlRecordType.PropertyIDictionaryStart
            or
            BamlRecordType.Text;
    }

#endif
}

// An abstract base class for records that record their size as part of the
// baml stream.
internal abstract class BamlVariableSizedRecord : BamlRecord
{
    // Size of the RecordSize field in the baml file.  This must be in
    // sync the type type of _recordSize below.
    internal const int MaxRecordSizeFieldLength = 4;

    private int _recordSize = -1; // we use a 7 bit encoded variable size


    // Actual size of the complete BamlRecord in bytes.  Currently
    // limited to 2 gigabytes.
    internal override int RecordSize
    {
        get => _recordSize;
        set => _recordSize = value;
    }

    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection => BamlRecord.LastFlagsSection;

    protected int ComputeSizeOfVariableLengthRecord(long start, long end)
    {
        var size = (int)(end - start);
        var sizeOfSize = BamlBinaryWriter.SizeOf7bitEncodedSize(size);
        sizeOfSize = BamlBinaryWriter.SizeOf7bitEncodedSize(sizeOfSize + size);
        return sizeOfSize + size;
    }

    // Writes data at the current position seek pointer points
    // to byte after the end of record when done.
    internal override void Write(BinaryWriter bamlBinaryWriter)
    {
        // BamlRecords may be used without a stream, so if you attempt to write when there
        // isn't a writer, just ignore it.
        if (bamlBinaryWriter == null) return;


        // Baml records always start with record type
        bamlBinaryWriter.Write((byte)RecordType);

        // Remember the file location of this baml record.  This
        // is needed if we have to come back later to update the sync mode.
        // IMPORTANT:  The RecordType is the last thing written before calling
        //             WriteRecordData.  Some records assume the record type is located
        //             directly before the current stream location and may change it, so
        //             don't change where the record type is written in the stream!!!
        //             Paint is one example of a DP object that will seek back to change
        //             the record type if it is unable to serialize itself.

        //  Write just the data, this is just to measure the size.
        var startSeekPosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        WriteRecordData(bamlBinaryWriter);
        var endSeekPosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);

        Debug.Assert(RecordSize < 0);
        RecordSize = ComputeSizeOfVariableLengthRecord(startSeekPosition, endSeekPosition);

        // seek back to the begining,  this time write the size, then the data.
        bamlBinaryWriter.Seek((int)startSeekPosition, SeekOrigin.Begin);
        WriteRecordSize(bamlBinaryWriter);
        WriteRecordData(bamlBinaryWriter);
    }

    // Write the size of this record.  The default action is to write the 4 byte
    // size, which may be overwritten later once WriteRecordData has been called.
    internal void WriteRecordSize(BinaryWriter bamlBinaryWriter)
    {
        ((BamlBinaryWriter)bamlBinaryWriter).Write7BitEncodedInt(RecordSize);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlVariableSizedRecord)record;
        newRecord._recordSize = _recordSize;
    }
#endif

#if !PBTCOMPILER
    // If there are enough bytes available, load the record size from the
    // binary reader.  The default action is to load the 4 byte size from
    // the reader, if there are at least 4 bytes available.
    internal override bool LoadRecordSize(
        BinaryReader bamlBinaryReader,
        long bytesAvailable)
    {
        var loadedSize = LoadVariableRecordSize(bamlBinaryReader, bytesAvailable, out var recordSize);
        if (loadedSize) RecordSize = recordSize;
        return loadedSize;
    }

    // If there are enough bytes available, load the record size from the
    // binary reader.  The default action is to load the 4 byte size from
    // the reader, if there are at least 4 bytes available.
    internal static bool LoadVariableRecordSize(
        BinaryReader bamlBinaryReader,
        long bytesAvailable,
        out int recordSize)
    {
        if (bytesAvailable >= MaxRecordSizeFieldLength)
        {
            recordSize = ((BamlBinaryReader)bamlBinaryReader).Read7BitEncodedInt();
            return true;
        }

        recordSize = -1;
        return false;
    }
#endif
}

internal class BamlXmlnsPropertyRecord : BamlVariableSizedRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.XmlnsProperty;

    internal string Prefix { get; set; }

    internal string XmlNamespace { get; set; }

    internal short[] AssemblyIds { get; set; }

#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        Prefix = bamlBinaryReader.ReadString();
        XmlNamespace = bamlBinaryReader.ReadString();

        var count = bamlBinaryReader.ReadInt16();

        if (count > 0)
        {
            AssemblyIds = new short[count];

            for (short i = 0; i < count; i++) AssemblyIds[i] = bamlBinaryReader.ReadInt16();
        }
        else
        {
            AssemblyIds = null;
        }
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(Prefix);
        bamlBinaryWriter.Write(XmlNamespace);

        // Write the AssemblyIds which contain XmlnsDefinitionAttribute
        // for this xmlns Uri.
        // The format should be CountN Id1 Id2 ... IdN
        //
        short count = 0;

        if (AssemblyIds != null && AssemblyIds.Length > 0) count = (short)AssemblyIds.Length;

        bamlBinaryWriter.Write(count);

        if (count > 0)
            for (short i = 0; i < count; i++)
                bamlBinaryWriter.Write(AssemblyIds[i]);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlXmlnsPropertyRecord)record;
        newRecord.Prefix = Prefix;
        newRecord.XmlNamespace = XmlNamespace;
        newRecord.AssemblyIds = AssemblyIds;
    }
#endif
}

internal class BamlPIMappingRecord : BamlVariableSizedRecord
{
    // Allocate space in _flags.
    // BitVector32 doesn't support 16 bit sections, so we have to break
    // it up into 2 sections.

    private static readonly BitVector32.Section _assemblyIdLowSection
        = BitVector32.CreateSection(0xff, BamlVariableSizedRecord.LastFlagsSection);


    internal override BamlRecordType RecordType => BamlRecordType.PIMapping;

    internal string XmlNamespace { get; set; }

    internal string ClrNamespace { get; set; }

    internal short AssemblyId
    {
        get
        {
            var value = (short)_flags[_assemblyIdLowSection];
            value |= (short)(_flags[LastFlagsSection] << 8);

            return value;
        }

        set
        {
            _flags[_assemblyIdLowSection] = (short)(value & 0xff);
            _flags[LastFlagsSection] = (short)((value & 0xff00) >> 8);
        }
    }

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(0xff, _assemblyIdLowSection);
#endif

#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        XmlNamespace = bamlBinaryReader.ReadString();
        ClrNamespace = bamlBinaryReader.ReadString();
        AssemblyId = bamlBinaryReader.ReadInt16();
    }
#endif
    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        // write out an int for record size but we'll go back and fill
        bamlBinaryWriter.Write(XmlNamespace);
        bamlBinaryWriter.Write(ClrNamespace);
        bamlBinaryWriter.Write(AssemblyId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPIMappingRecord)record;
        newRecord.XmlNamespace = XmlNamespace;
        newRecord.ClrNamespace = ClrNamespace;
    }
#endif
}

// Common base class for variables sized records that contain a string value
internal abstract class BamlStringValueRecord : BamlVariableSizedRecord
{
    internal string Value { get; set; }

#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        Value = bamlBinaryReader.ReadString();
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(Value);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlStringValueRecord)record;
        newRecord.Value = Value;
    }
#endif
}

// Common methods for baml records that serve as keys in a dictionary.
internal interface IBamlDictionaryKey
{
    // Relative stream position in the baml stream where the value associated
    // with this key starts.  It is relative to the end of the keys section,
    // or the start of the values section.
    int ValuePosition { get; set; }

    // The actual key object used in the dictionary.  This may be a string,
    // field, type or other object.
    object KeyObject { get; set; }

    // Position in the stream where ValuePosition was written.  This is needed
    // when updating the ValuePosition.
    long ValuePositionPosition { get; set; }

    // True if the value associated with this key is shared.
    bool Shared { get; set; }

    // Whether Shared was set.
    bool SharedSet { get; set; }

#if !PBTCOMPILER
    object[] StaticResourceValues { get; set; }
#endif
    // Update the pointer to the Value that was written out when WriteRecordData
    // was first called.
    void UpdateValuePosition(
        int newPosition,
        BinaryWriter bamlBinaryWriter);
}

// Common interface implemented by BamlRecords that
// use optimized storage for MarkupExtensions.
internal interface IOptimizedMarkupExtension
{
    short ExtensionTypeId { get; }

    short ValueId { get; }

    bool IsValueTypeExtension { get; }

    bool IsValueStaticExtension { get; }
}

// BamlRecord use in a defer loaded dictionary as the key for adding a value.
// The value is a type that is refered to using a TypeID
internal class BamlDefAttributeKeyTypeRecord : BamlElementStartRecord, IBamlDictionaryKey
{
    // Size in bytes of the ValuePosition field written out to baml.  This
    // must be in sync with the size of _valuePosition below.
    internal const int ValuePositionSize = 4;


    // Allocate space in _flags.

    private static readonly BitVector32.Section _sharedSection
        = BitVector32.CreateSection(1, BamlElementStartRecord.LastFlagsSection);

    // Actual object key used by a dictionary.  This is a Type object
    private object _keyObject;

#if !PBTCOMPILER
    private object[] _staticResourceValues;
#endif

    // Relative position in the stream where the value associated with this key starts
    private int _valuePosition;

    // Position in the stream where ValuePosition was written.  This is needed
    // when updating the ValuePosition.
    private long _valuePositionPosition = -1;

    internal BamlDefAttributeKeyTypeRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
    }


    internal override BamlRecordType RecordType => BamlRecordType.DefAttributeKeyType;

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } = BitVector32.CreateSection(1, _sharedSection);
#endif

    // Update the pointer to the Value that was written out when WriteRecordData
    // was first called.  At that time the true position was probably not known,
    // so it is written out later.  Be certain to leave the passed writer pointing
    // to the same location it was at when this call was made.
    void IBamlDictionaryKey.UpdateValuePosition(
        int newPosition,
        BinaryWriter bamlBinaryWriter)
    {
        Debug.Assert(_valuePositionPosition != -1,
            "Must call WriteRecordData before updating position");

        // Use relative positions to reduce the possibility of truncation,
        // since Seek takes a 32 bit int, but position is a 64 bit int.
        var existingPosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        var deltaPosition = (int)(_valuePositionPosition - existingPosition);

        bamlBinaryWriter.Seek(deltaPosition, SeekOrigin.Current);
        bamlBinaryWriter.Write(newPosition);
        bamlBinaryWriter.Seek(-ValuePositionSize - deltaPosition, SeekOrigin.Current);
    }

    // Relative stream position in the baml stream where the value associated
    // with this key starts.  It is relative to the end of the keys section,
    // or the start of the values section.
    int IBamlDictionaryKey.ValuePosition
    {
        get => _valuePosition;
        set => _valuePosition = value;
    }

    // The actual key used in the defer loaded dictionary.  For this type of
    // record the key is a Type that is obtained at runtime from the base
    // classes TypeId
    object IBamlDictionaryKey.KeyObject
    {
        get => _keyObject;
        set => _keyObject = value;
    }

    // Position in the stream where ValuePosition was written.  This is needed
    // when updating the ValuePosition.
    long IBamlDictionaryKey.ValuePositionPosition
    {
        get => _valuePositionPosition;
        set => _valuePositionPosition = value;
    }

    // True if the value associated with this key is shared.
    bool IBamlDictionaryKey.Shared
    {
        get => _flags[_sharedSection] == 1 ? true : false;

        set => _flags[_sharedSection] = value ? 1 : 0;
    }

    // Whether Shared was set
    bool IBamlDictionaryKey.SharedSet
    {
        get => _flags[LastFlagsSection] == 1 ? true : false;

        set => _flags[LastFlagsSection] = value ? 1 : 0;
    }

#if !PBTCOMPILER
    object[] IBamlDictionaryKey.StaticResourceValues
    {
        get => _staticResourceValues;
        set => _staticResourceValues = value;
    }
#endif


#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        base.LoadRecordData(bamlBinaryReader);
        _valuePosition = bamlBinaryReader.ReadInt32();
        ((IBamlDictionaryKey)this).Shared = bamlBinaryReader.ReadBoolean();
        ((IBamlDictionaryKey)this).SharedSet = bamlBinaryReader.ReadBoolean();
    }
#endif

    // Write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        base.WriteRecordData(bamlBinaryWriter);
        _valuePositionPosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        bamlBinaryWriter.Write(_valuePosition);
        bamlBinaryWriter.Write(((IBamlDictionaryKey)this).Shared);
        bamlBinaryWriter.Write(((IBamlDictionaryKey)this).SharedSet);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlDefAttributeKeyTypeRecord)record;
        newRecord._valuePosition = _valuePosition;
        newRecord._valuePositionPosition = _valuePositionPosition;
        newRecord._keyObject = _keyObject;
        newRecord._staticResourceValues = _staticResourceValues;
    }
#endif
}

// BamlRecord for x:Key attribute when used in a defer loaded dictionary
// as the key for adding a value.  The value is stored as a string.
internal class BamlDefAttributeKeyStringRecord : BamlStringValueRecord, IBamlDictionaryKey
{
    // Size in bytes of the ValuePosition field written out to baml.  This
    // must be in sync with the size of _valuePosition below.
    internal const int ValuePositionSize = 4;

    // Allocate space in _flags.

    private static readonly BitVector32.Section _sharedSection
        = BitVector32.CreateSection(1, BamlStringValueRecord.LastFlagsSection);

    // Actual object key used by a dictionary.  This is the Value string
    // after conversion.
    private object _keyObject;

#if !PBTCOMPILER
    private object[] _staticResourceValues;
#endif

    // Relative position in the stream where the value associated with this key starts
    private int _valuePosition;

    // Position in the stream where ValuePosition was written.  This is needed
    // when updating the ValuePosition.
    private long _valuePositionPosition = -1;

    internal BamlDefAttributeKeyStringRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
    }


    internal override BamlRecordType RecordType => BamlRecordType.DefAttributeKeyString;

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } = BitVector32.CreateSection(1, _sharedSection);
#endif

    internal short ValueId { get; set; }

    // Update the pointer to the Value that was written out when WriteRecordData
    // was first called.  At that time the true position was probably not known,
    // so it is written out later.  Be certain to leave the passed writer pointing
    // to the same location it was at when this call was made.
    void IBamlDictionaryKey.UpdateValuePosition(
        int newPosition,
        BinaryWriter bamlBinaryWriter)
    {
        Debug.Assert(_valuePositionPosition != -1,
            "Must call WriteRecordData before updating position");

        // Use relative positions to reduce the possibility of truncation,
        // since Seek takes a 32 bit int, but position is a 64 bit int.
        var existingPosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        var deltaPosition = (int)(_valuePositionPosition - existingPosition);

        bamlBinaryWriter.Seek(deltaPosition, SeekOrigin.Current);
        bamlBinaryWriter.Write(newPosition);
        bamlBinaryWriter.Seek(-ValuePositionSize - deltaPosition, SeekOrigin.Current);
    }

    // Relative stream position in the baml stream where the value associated
    // with this key starts.  It is relative to the end of the keys section,
    // or the start of the values section.
    int IBamlDictionaryKey.ValuePosition
    {
        get => _valuePosition;
        set => _valuePosition = value;
    }

    // True if the value associated with this key is shared.
    bool IBamlDictionaryKey.Shared
    {
        get => _flags[_sharedSection] == 1 ? true : false;

        set => _flags[_sharedSection] = value ? 1 : 0;
    }

    // Whether Shared was set
    bool IBamlDictionaryKey.SharedSet
    {
        get => _flags[LastFlagsSection] == 1 ? true : false;

        set => _flags[LastFlagsSection] = value ? 1 : 0;
    }


    // The following are NOT written out to BAML but are cached at runtime

    // The string value translated into a key object.  The string may represent
    // a type, field, or other object that can be translated into an object using
    // using the Mapper.
    object IBamlDictionaryKey.KeyObject
    {
        get => _keyObject;
        set => _keyObject = value;
    }

    // Position in the stream where ValuePosition was written.  This is needed
    // when updating the ValuePosition.
    long IBamlDictionaryKey.ValuePositionPosition
    {
        get => _valuePositionPosition;
        set => _valuePositionPosition = value;
    }


#if !PBTCOMPILER
    object[] IBamlDictionaryKey.StaticResourceValues
    {
        get => _staticResourceValues;
        set => _staticResourceValues = value;
    }
#endif


#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        ValueId = bamlBinaryReader.ReadInt16();
        _valuePosition = bamlBinaryReader.ReadInt32();
        ((IBamlDictionaryKey)this).Shared = bamlBinaryReader.ReadBoolean();
        ((IBamlDictionaryKey)this).SharedSet = bamlBinaryReader.ReadBoolean();
        _keyObject = null;
    }
#endif

    // Write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(ValueId);
        _valuePositionPosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        bamlBinaryWriter.Write(_valuePosition);
        bamlBinaryWriter.Write(((IBamlDictionaryKey)this).Shared);
        bamlBinaryWriter.Write(((IBamlDictionaryKey)this).SharedSet);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlDefAttributeKeyStringRecord)record;
        newRecord._valuePosition = _valuePosition;
        newRecord._valuePositionPosition = _valuePositionPosition;
        newRecord._keyObject = _keyObject;
        newRecord.ValueId = ValueId;
        newRecord._staticResourceValues = _staticResourceValues;
    }
#endif
}

// BamlRecord for x:Whatever attribute
internal class BamlDefAttributeRecord : BamlStringValueRecord
{
    private BamlAttributeUsage _attributeUsage;

    private string _name;


    internal override BamlRecordType RecordType => BamlRecordType.DefAttribute;

    // The following is written out the baml file.

    internal short NameId { get; set; }

    // The following are cached locally, but not written to baml.

    internal string Name
    {
#if !PBTCOMPILER
        get { return _name; }
#endif
        set { _name = value; }
    }

    // Some attributes have special usage, such as setting the XmlLang and XmlSpace
    // strings in the parser context.  This is flagged with this property
    internal BamlAttributeUsage AttributeUsage
    {
#if !PBTCOMPILER
        get { return _attributeUsage; }
#endif
        set { _attributeUsage = value; }
    }

#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        Value = bamlBinaryReader.ReadString();
        NameId = bamlBinaryReader.ReadInt16();
        Name = null;
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(Value);
        bamlBinaryWriter.Write(NameId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlDefAttributeRecord)record;
        newRecord._name = _name;
        newRecord.NameId = NameId;
        newRecord._attributeUsage = _attributeUsage;
    }
#endif


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} nameId({NameId}) is '{Name}' usage={AttributeUsage}");
    }
#endif
}

// BamlRecord for PresentationOptions:Whatever attribute
internal class BamlPresentationOptionsAttributeRecord : BamlStringValueRecord
{
    private string _name;


    internal override BamlRecordType RecordType => BamlRecordType.PresentationOptionsAttribute;

    // The following is written out the baml file.

    internal short NameId { get; set; }

    // The following are cached locally, but not written to baml.

    internal string Name
    {
#if !PBTCOMPILER
        get { return _name; }
#endif
        set { _name = value; }
    }

#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        Value = bamlBinaryReader.ReadString();
        NameId = bamlBinaryReader.ReadInt16();
        Name = null;
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(Value);
        bamlBinaryWriter.Write(NameId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPresentationOptionsAttributeRecord)record;
        newRecord._name = _name;
        newRecord.NameId = NameId;
    }
#endif


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{RecordType} nameId({NameId}) is '{Name}'");
    }
#endif
}

//
// BamlPropertyComplexStartRecord is for Complex DependencyProperty declarations
// in markup, where the actual type and value is determined by subsequent records.
//
internal class BamlPropertyComplexStartRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyComplexStart;

    internal short AttributeId { get; set; } = -1;

    internal override int RecordSize
    {
        get => 2;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(AttributeId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyComplexStartRecord)record;
        newRecord.AttributeId = AttributeId;
    }
#endif


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{RecordType} attr({AttributeId})");
    }
#endif
}

//
// BamlPropertyStringReferenceRecord is for Property values that are written
// out as references into the string table.
//
internal class BamlPropertyStringReferenceRecord : BamlPropertyComplexStartRecord
{
    private short _stringId;


    internal override BamlRecordType RecordType => BamlRecordType.PropertyStringReference;

    internal short StringId
    {
        get { return _stringId; }
#if !PBTCOMPILER
        set { _stringId = value; }
#endif
    }

    internal override int RecordSize
    {
        get => 4;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        StringId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(AttributeId);
        bamlBinaryWriter.Write(StringId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyStringReferenceRecord)record;
        newRecord._stringId = _stringId;
    }
#endif
}

//
// BamlPropertyTypeReferenceRecord is for Property values that are written
// out as references into the type table.  So the property value is a 'Type' object.
//
internal class BamlPropertyTypeReferenceRecord : BamlPropertyComplexStartRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyTypeReference;

    internal short TypeId { get; set; }

    internal override int RecordSize
    {
        get => 4;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        TypeId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(AttributeId);
        bamlBinaryWriter.Write(TypeId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyTypeReferenceRecord)record;
        newRecord.TypeId = TypeId;
    }
#endif
}

//
// BamlPropertyWithConverterRecord information for property with custom type converter
//
internal class BamlPropertyWithConverterRecord : BamlPropertyRecord
{
    // The following are stored in the baml stream

    // ID of this type converter.  Referenced in other baml records where a
    // Type is needed.
    internal short ConverterTypeId { get; set; }

    // Additional properties not stored in the baml stream

    internal override BamlRecordType RecordType => BamlRecordType.PropertyWithConverter;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        base.LoadRecordData(bamlBinaryReader);
        ConverterTypeId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        base.WriteRecordData(bamlBinaryWriter);
        bamlBinaryWriter.Write(ConverterTypeId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyWithConverterRecord)record;
        newRecord.ConverterTypeId = ConverterTypeId;
    }
#endif
}

//
// BamlPropertyRecord is for DependencyProperty values that are written
// out as strings.
//
internal class BamlPropertyRecord : BamlStringValueRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.Property;

    internal short AttributeId { get; set; } = -1;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        Value = bamlBinaryReader.ReadString();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(AttributeId);
        bamlBinaryWriter.Write(Value);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyRecord)record;
        newRecord.AttributeId = AttributeId;
    }
#endif


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{RecordType} attr({AttributeId}) <== '{Value}'");
    }
#endif
}

//
// BamlPropertyWithExtensionRecord is for property values that are Markup extensions
// with a single param member that are written out as attributeIds.
//
internal class BamlPropertyWithExtensionRecord : BamlRecord, IOptimizedMarkupExtension
{
    // Allocate space in _flags.
    private static readonly BitVector32.Section _isValueTypeExtensionSection
        = BitVector32.CreateSection(1, BamlRecord.LastFlagsSection);

    private static readonly short ExtensionIdMask = 0x0FFF;
    private static readonly short TypeExtensionValueMask = 0x4000;
    private static readonly short StaticExtensionValueMask = 0x2000;


    private short _extensionTypeId;


    internal override BamlRecordType RecordType => BamlRecordType.PropertyWithExtension;

    // Id of the property whose value is the simple ME
    internal short AttributeId { get; set; } = -1;

    internal override int RecordSize
    {
        get => 6;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

    // KnownElement Id of the MarkupExtension
    public short ExtensionTypeId
    {
        get => _extensionTypeId;
        set
        {
            // we shouldn't ever be intruding on the flags portion of the ExtensionTypeId
            Debug.Assert(value <= ExtensionIdMask);
            _extensionTypeId = value;
        }
    }

    // For StaticExtension: AttributeId of a member
    // For TemplateBindingExtension: AttributeId of a DependencyProperty
    // For a DynamicResourceExtension:
    //      StringId if the value is a string
    //      TypeId if the value is a TypeExtension
    //      AttributeId of the member if the value is a StaticExtension
    public short ValueId { get; set; }

    // For DynamicResourceExtension, if the value is itself a simple TypeExtension
    public bool IsValueTypeExtension
    {
        get => _flags[_isValueTypeExtensionSection] == 1 ? true : false;
        set => _flags[_isValueTypeExtensionSection] = value ? 1 : 0;
    }

    // For DynamicResourceExtension, if the value is itself a simple StaticExtension
    public bool IsValueStaticExtension
    {
        get => _flags[LastFlagsSection] == 1 ? true : false;
        set => _flags[LastFlagsSection] = value ? 1 : 0;
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        var extensionTypeId = bamlBinaryReader.ReadInt16();
        ValueId = bamlBinaryReader.ReadInt16();

        // The upper 4 bits of the ExtensionTypeId are used as flags
        _extensionTypeId = (short)(extensionTypeId & ExtensionIdMask);
        IsValueTypeExtension = (extensionTypeId & TypeExtensionValueMask) == TypeExtensionValueMask;
        IsValueStaticExtension = (extensionTypeId & StaticExtensionValueMask) == StaticExtensionValueMask;
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(AttributeId);
        var extensionTypeId = ExtensionTypeId;
        if (IsValueTypeExtension)
            extensionTypeId |= TypeExtensionValueMask;
        else if (IsValueStaticExtension) extensionTypeId |= StaticExtensionValueMask;
        bamlBinaryWriter.Write(extensionTypeId);
        bamlBinaryWriter.Write(ValueId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyWithExtensionRecord)record;
        newRecord.AttributeId = AttributeId;
        newRecord._extensionTypeId = _extensionTypeId;
        newRecord.ValueId = ValueId;
    }
#endif

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(1, _isValueTypeExtensionSection);

    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} attr({AttributeId}) extn({_extensionTypeId}) valueId({ValueId})");
    }
#endif
}

//
// BamlPropertyCustomWriteInfoRecord is for DependencyProperty values that support
// custom Avalon serialization. The property value objects write directly onto
// the BAML stream in whatever format they understand. This record is used only
// during BAML write time.
//
internal class BamlPropertyCustomWriteInfoRecord : BamlPropertyCustomRecord
{
    // The KnownProperty Id of the Value, if it is a property and can be converted into one,
    // or the TypeId of the owner of the property value
    internal short ValueId { get; set; }

    // If ValueId is a TypeId, then this holds the name of the member.
    internal string ValueMemberName { get; set; }

    // The following properties are NOT written to the BAML stream.

    // Type of this property
    internal Type ValueType { get; set; }

    // The string Value of the property.
    internal string Value { get; set; }

    // Type of the XamlSerializer associated with this property.  Null
    // if this type is custom serialized by the parser itself.
    internal Type SerializerType { get; set; }

    // Context used for type conversion of built in types.
    internal ITypeDescriptorContext TypeContext { get; set; }

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        var writePositionStart = (int)bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        var serializerTypeId = SerializerTypeId;

        bamlBinaryWriter.Write(AttributeId);
        if (serializerTypeId == (short)KnownElements.DependencyPropertyConverter)
        {
            // There is no need to actually use a real Converter here since we already have the
            // DP value as an AttributeInfoId.

            // if ValueMemberName exists then remember that the ValueId is a TypeId of the
            // type that declares ValueMemberName, so that it can be resolved correctly at
            // load time.
            if (ValueMemberName != null)
                bamlBinaryWriter.Write((short)(serializerTypeId | TypeIdValueMask));
            else
                bamlBinaryWriter.Write(serializerTypeId);

            // if ValueMemberName does not exist, ValueId is a KnownProperty Id
            // else it is a TypeId of the declaring type.
            bamlBinaryWriter.Write(ValueId);

            // Write out the ValueMemberName if it exists
            if (ValueMemberName != null) bamlBinaryWriter.Write(ValueMemberName);

            return;
        }

        bamlBinaryWriter.Write(serializerTypeId);

        var converted = false;

        // If we have an enum or a bool, do conversion to custom binary data here,
        // since we do not have a serializer associated with these types.
        if (ValueType != null && ValueType.IsEnum)
        {
            uint uintValue = 0;
            var enumValues = Value.Split(',');

            // if the Enum is a flag, then resolve each flag value in the enum value string.
            foreach (var enumValue in enumValues)
            {
                var enumField = ValueType.GetField(enumValue.Trim(),
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.IgnoreCase);
                if (enumField != null)
                {
                    // get the raw va;ue of the enum field and convert to a uint.
                    var rawEnumValue = enumField.GetRawConstantValue();
                    uintValue += (uint)Convert.ChangeType(rawEnumValue, typeof(uint),
                        TypeConverterHelper.InvariantEnglishUS);
                    converted = true;
                }
                else
                {
                    converted = false;
                    break;
                }
            }

            if (converted) bamlBinaryWriter.Write(uintValue);
        }
        else if (ValueType == typeof(bool))
        {
            var boolConverter = TypeDescriptor.GetConverter(typeof(bool));
            var convertedValue =
                boolConverter.ConvertFromString(TypeContext, TypeConverterHelper.InvariantEnglishUS, Value);
            bamlBinaryWriter.Write((byte)Convert.ChangeType(convertedValue, typeof(byte),
                TypeConverterHelper.InvariantEnglishUS));
            converted = true;
        }
        else if (SerializerType == typeof(XamlBrushSerializer))
        {
            XamlSerializer serializer = new XamlBrushSerializer();

            // If we custom serialize this particular value at this point, then see
            // if it can convert.
            // NOTE:  This is sensitive to changes in the BamlRecordWriter and
            //        BamlRecordManager code and must be kept in sync with them...
            converted = serializer.ConvertStringToCustomBinary(bamlBinaryWriter, Value);
        }
        else if (SerializerType == typeof(XamlPoint3DCollectionSerializer))
        {
            XamlSerializer serializer = new XamlPoint3DCollectionSerializer();

            // If we custom serialize this particular value at this point, then see
            // if it can convert.
            // NOTE:  This is sensitive to changes in the BamlRecordWriter and
            //        BamlRecordManager code and must be kept in sync with them...
            converted = serializer.ConvertStringToCustomBinary(bamlBinaryWriter, Value);
        }
        else if (SerializerType == typeof(XamlVector3DCollectionSerializer))
        {
            XamlSerializer serializer = new XamlVector3DCollectionSerializer();

            // If we custom serialize this particular value at this point, then see
            // if it can convert.
            // NOTE:  This is sensitive to changes in the BamlRecordWriter and
            //        BamlRecordManager code and must be kept in sync with them...
            converted = serializer.ConvertStringToCustomBinary(bamlBinaryWriter, Value);
        }
        else if (SerializerType == typeof(XamlPointCollectionSerializer))
        {
            XamlSerializer serializer = new XamlPointCollectionSerializer();

            // If we custom serialize this particular value at this point, then see
            // if it can convert.
            // NOTE:  This is sensitive to changes in the BamlRecordWriter and
            //        BamlRecordManager code and must be kept in sync with them...
            converted = serializer.ConvertStringToCustomBinary(bamlBinaryWriter, Value);
        }
        else if (SerializerType == typeof(XamlInt32CollectionSerializer))
        {
            XamlSerializer serializer = new XamlInt32CollectionSerializer();

            // If we custom serialize this particular value at this point, then see
            // if it can convert.
            // NOTE:  This is sensitive to changes in the BamlRecordWriter and
            //        BamlRecordManager code and must be kept in sync with them...
            converted = serializer.ConvertStringToCustomBinary(bamlBinaryWriter, Value);
        }
        else if (SerializerType == typeof(XamlPathDataSerializer))
        {
            XamlSerializer serializer = new XamlPathDataSerializer();

            // If we custom serialize this particular value at this point, then see
            // if it can convert.
            // NOTE:  This is sensitive to changes in the BamlRecordWriter and
            //        BamlRecordManager code and must be kept in sync with them...
            converted = serializer.ConvertStringToCustomBinary(bamlBinaryWriter, Value);
        }

        if (!converted) throw new XamlParseException(SR.Format(SR.ParserBadString, Value, ValueType.Name));
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyCustomWriteInfoRecord)record;
        newRecord.ValueId = ValueId;
        newRecord.ValueType = ValueType;
        newRecord.Value = Value;
        newRecord.ValueMemberName = ValueMemberName;
        newRecord.SerializerType = SerializerType;
        newRecord.TypeContext = TypeContext;
    }
#endif
}

//
// BamlPropertyCustomRecord is for DependencyProperty values that support
// custom Avalon serialization. This record is used only during BAML load.
// The property value objects are read directly from the BAML stream by the
// custom binary serializer for the property.
//
internal class BamlPropertyCustomRecord : BamlVariableSizedRecord
{
    internal static readonly short TypeIdValueMask = 0x4000;


    internal override BamlRecordType RecordType => BamlRecordType.PropertyCustom;

    internal short AttributeId { get; set; }

    // ID of this serializer type.  Referenced in other baml records where a
    // Type is needed.
    internal short SerializerTypeId { get; set; }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        var serializerTypeId = bamlBinaryReader.ReadInt16();

        IsValueTypeId = (serializerTypeId & TypeIdValueMask) == TypeIdValueMask;
        if (IsValueTypeId) serializerTypeId &= (short)~TypeIdValueMask;

        SerializerTypeId = serializerTypeId;

        ValueObjectSet = false;
        IsRawEnumValueSet = false;
        ValueObject = null;

        // ValueObject and ValueObject are not set until BamlRecordReader.ReadPropertyCustomRecord
        // because the Mapper is needed for custom DPs

        // NOTE: above may no longer true, so this could be potentially changed to be in sync with
        // other record. Needs more investigation.
    }

    // Read the binary data using the passed reader and use that to set the ValueObject.
    internal object GetCustomValue(BinaryReader reader, Type propertyType, short serializerId,
        BamlRecordReader bamlRecordReader)
    {
        Debug.Assert(!ValueObjectSet);

        // Handle enums and bools here directly.
        // Otherwise call the known custom serializers directly.
        switch (serializerId)
        {
            case (short)KnownElements.EnumConverter:

                uint enumBits;
                if (ValueObject == null)
                    // if no raw value has been read in yet, read it now
                    // from the baml stream.
                    enumBits = reader.ReadUInt32();
                else
                    // raw value has been read in earlier, so try to resolve into
                    // an actual enum value now.
                    enumBits = (uint)ValueObject;

                if (propertyType.IsEnum)
                {
                    // property Type is an enum, so raw value can be resolved now.
                    ValueObject = Enum.ToObject(propertyType, enumBits);
                    ValueObjectSet = true;
                    IsRawEnumValueSet = false;
                }
                else
                {
                    // property Type is not available yet, so raw value cannot
                    // be resolved now. Store it and try later.
                    ValueObject = enumBits;
                    ValueObjectSet = false;
                    IsRawEnumValueSet = true;
                }

                return ValueObject;

            case (short)KnownElements.BooleanConverter:

                var boolByte = reader.ReadByte();
                ValueObject = boolByte == 1;
                break;

            case (short)KnownElements.XamlBrushSerializer:

                // Don't bother creating a XamlBrushSerializer instance & calling ConvertCustomBinaryToObject
                // on it since that just calls SCB directly liek below. This saves big on perf.
                ValueObject = SolidColorBrush.DeserializeFrom(reader, bamlRecordReader.TypeConvertContext);
                break;

            case (short)KnownElements.XamlPathDataSerializer:

                ValueObject = XamlPathDataSerializer.StaticConvertCustomBinaryToObject(reader);
                break;

            case (short)KnownElements.XamlPoint3DCollectionSerializer:

                ValueObject = XamlPoint3DCollectionSerializer.StaticConvertCustomBinaryToObject(reader);
                break;

            case (short)KnownElements.XamlVector3DCollectionSerializer:

                ValueObject = XamlVector3DCollectionSerializer.StaticConvertCustomBinaryToObject(reader);
                break;

            case (short)KnownElements.XamlPointCollectionSerializer:

                ValueObject = XamlPointCollectionSerializer.StaticConvertCustomBinaryToObject(reader);
                break;

            case (short)KnownElements.XamlInt32CollectionSerializer:

                ValueObject = XamlInt32CollectionSerializer.StaticConvertCustomBinaryToObject(reader);
                break;

            default:
                Debug.Assert(false, "Unknown custom serializer");
                return null;
        }

        ValueObjectSet = true;
        return ValueObject;
    }

    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyCustomRecord)record;
        newRecord.ValueObject = ValueObject;
        newRecord.AttributeId = AttributeId;
        newRecord.SerializerTypeId = SerializerTypeId;
    }

#endif

    // The following properties are NOT written to the BAML stream.

#if !PBTCOMPILER
    // Value of the converted object.
    internal object ValueObject { get; set; }

    // Return true if GetCustomValue has been called, indicating that
    // a conversion from binary custom data to a ValueObject has occurred.
    internal bool ValueObjectSet
    {
        get => _flags[_isValueSetSection] == 1 ? true : false;
        set => _flags[_isValueSetSection] = value ? 1 : 0;
    }

    internal bool IsValueTypeId
    {
        get => _flags[_isValueTypeIdSection] == 1 ? true : false;
        set => _flags[_isValueTypeIdSection] = value ? 1 : 0;
    }

    // true if only the raw value of enum has been read as it cannot yet be
    // converted into an enum as the Type is not available yet.
    internal bool IsRawEnumValueSet
    {
        get => _flags[LastFlagsSection] == 1 ? true : false;
        set => _flags[LastFlagsSection] = value ? 1 : 0;
    }

    // Allocate space in _flags.
    private static readonly BitVector32.Section _isValueSetSection
        = BitVector32.CreateSection(1, BamlVariableSizedRecord.LastFlagsSection);

    // Allocate space in _flags.
    private static readonly BitVector32.Section _isValueTypeIdSection
        = BitVector32.CreateSection(1, _isValueSetSection);

    // Allocate space in _flags.

    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(1, _isValueTypeIdSection);
#endif
}

internal class BamlPropertyArrayEndRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyArrayEnd;
}

internal class BamlConstructorParametersStartRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.ConstructorParametersStart;
}

internal class BamlConstructorParametersEndRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.ConstructorParametersEnd;
}

internal class BamlConstructorParameterTypeRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.ConstructorParameterType;

    internal short TypeId { get; set; }

    internal override int RecordSize
    {
        get => 2;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        TypeId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(TypeId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlConstructorParameterTypeRecord)record;
        newRecord.TypeId = TypeId;
    }
#endif
}

internal class BamlPropertyIListEndRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyIListEnd;
}

internal class BamlPropertyIDictionaryEndRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyIDictionaryEnd;
}

internal class BamlPropertyComplexEndRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyComplexEnd;
}

internal class BamlPropertyArrayStartRecord : BamlPropertyComplexStartRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyArrayStart;
}

internal class BamlPropertyIListStartRecord : BamlPropertyComplexStartRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyIListStart;
}

internal class BamlPropertyIDictionaryStartRecord : BamlPropertyComplexStartRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyIDictionaryStart;
}

internal class BamlRoutedEventRecord : BamlStringValueRecord
{
    private short _attributeId = -1;


    internal override BamlRecordType RecordType => BamlRecordType.RoutedEvent;

    internal short AttributeId
    {
        get { return _attributeId; }
#if !PBTCOMPILER
        set { _attributeId = value; }
#endif
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        Value = bamlBinaryReader.ReadString();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(AttributeId);
        bamlBinaryWriter.Write(Value);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlRoutedEventRecord)record;
        newRecord._attributeId = _attributeId;
    }
#endif
}

// A section of literal content.
internal class BamlLiteralContentRecord : BamlStringValueRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.LiteralContent;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        Value = bamlBinaryReader.ReadString();

        var _lineNumber = bamlBinaryReader.ReadInt32();
        var _linePosition = bamlBinaryReader.ReadInt32();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(Value);

        bamlBinaryWriter.Write(0);
        bamlBinaryWriter.Write(0);
    }
}

// An record for the connection id that the (Style)BamlRecordReader uses to
// hookup an ID or event on any element in the object tree or Style visual tree.
internal class BamlConnectionIdRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.ConnectionId;

    // Id of the type of this object
    internal int ConnectionId { get; set; } = -1;

    internal override int RecordSize
    {
        get => 4;
        set => Debug.Assert(value == -1, "Wrong size set for element record");
    }
#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        ConnectionId = bamlBinaryReader.ReadInt32();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(ConnectionId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlConnectionIdRecord)record;
        newRecord.ConnectionId = ConnectionId;
    }
#endif
}

// An object record in the object tree.  This can be a CLR
// object or a DependencyObject.
internal class BamlElementStartRecord : BamlRecord
{
    // Allocate space in _flags.
    // BitVector32 doesn't support 16 bit sections, so we have to break
    // it up into 2 sections.

    private static readonly BitVector32.Section _typeIdLowSection
        = BitVector32.CreateSection(0xff, BamlRecord.LastFlagsSection);

    private static readonly BitVector32.Section _typeIdHighSection
        = BitVector32.CreateSection(0xff, _typeIdLowSection);

    private static readonly BitVector32.Section _useTypeConverter
        = BitVector32.CreateSection(1, _typeIdHighSection);


    internal override BamlRecordType RecordType => BamlRecordType.ElementStart;

    // Id of the type of this object
    internal short TypeId
    {
        get
        {
            var value = (short)_flags[_typeIdLowSection];
            value |= (short)(_flags[_typeIdHighSection] << 8);

            return value;
        }

        set
        {
            _flags[_typeIdLowSection] = (short)(value & 0xff);
            _flags[_typeIdHighSection] = (short)((value & 0xff00) >> 8);
        }
    }

    // Whether this object instance is expected to be created via TypeConverter
    internal bool CreateUsingTypeConverter
    {
        get => _flags[_useTypeConverter] == 1 ? true : false;

        set => _flags[_useTypeConverter] = value ? 1 : 0;
    }

    // Whether this element start record is just an injected tag that should not be processed
    internal bool IsInjected
    {
        get => _flags[LastFlagsSection] == 1 ? true : false;

        set => _flags[LastFlagsSection] = value ? 1 : 0;
    }

    internal override int RecordSize
    {
        get => 3;
        set => Debug.Assert(value == -1, "Wrong size set for element record");
    }


    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } = BitVector32.CreateSection(1, _useTypeConverter);

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        TypeId = bamlBinaryReader.ReadInt16();
        var flags = bamlBinaryReader.ReadByte();
        CreateUsingTypeConverter = (flags & 1) != 0;
        IsInjected = (flags & 2) != 0;
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(TypeId);
        var flags = (byte)((CreateUsingTypeConverter ? 1 : 0) | (IsInjected ? 2 : 0));
        bamlBinaryWriter.Write(flags);
    }


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{RecordType} typeId={GetTypeName(TypeId)}");
    }
#endif
}

//+----------------------------------------------------------------------------------------------------------------
//
//  BamlNamedElementStartRecord
//
//  This is a BamlElementStartRecord that also carries an element name.
//
//  This is currently internal, used only for templates.  The original intent for this record was that
//  it become the new design for named objects; any object with an x:Name set, would have that name
//  incorporated into the element start record.  But that design did not happen, instead the
//  property attribute are re-ordered such that the name always immediately follows the element
//  start record.  So this should be removed, and the template code updated accordingly.  (And in fact,
//  the template design should be updated so as not to be reliant on naming, as that is too fragile.)
//
//+----------------------------------------------------------------------------------------------------------------
#if !PBTCOMPILER
internal class BamlNamedElementStartRecord : BamlElementStartRecord
{
    // This flag is used by templates to indicate that an ElementStart
    // record is for an object that will be a template child.  We had to add
    // this to allow some validation during template application.  This isn't
    // a good solution, because we shouldn't have this record understanding
    // template children.  But the long-term plan is to break the template design
    // away from a dependence on names, at which point this whole BamlNamedElementStartRecord
    // will go away.


    // Id of the type of this object


    internal string RuntimeName { get; set; }

    internal bool IsTemplateChild { get; set; }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        TypeId = bamlBinaryReader.ReadInt16();
        RuntimeName = bamlBinaryReader.ReadString();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(TypeId);

        if (RuntimeName != null) bamlBinaryWriter.Write(RuntimeName);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlNamedElementStartRecord)record;
        newRecord.IsTemplateChild = IsTemplateChild;
        newRecord.RuntimeName = RuntimeName;
    }
#endif
}
#endif

// Marks a block that has deferable content.  This record contains the size
// of the deferable section, excluding the start and end records themselves.
internal class BamlDeferableContentStartRecord : BamlRecord
{
    // Size of the ContentSize field written out to the baml stream.  This
    // must be kept in sync with the size of the _contentSize field.
    private const long ContentSizeSize = 4;

    // Size of the content between the end of the start record and the
    // beginning of the end record for this element.
    private int _contentSize = -1;

    // Absolute position in the stream where ContentSize is written.
    private long _contentSizePosition = -1;

#if !PBTCOMPILER

#endif


    internal override BamlRecordType RecordType => BamlRecordType.DeferableContentStart;

    internal int ContentSize
    {
        get { return _contentSize; }
#if !PBTCOMPILER
        set { _contentSize = value; }
#endif
    }

    internal override int RecordSize
    {
        get => 4;
        set => Debug.Assert(value == -1, "Wrong size set for element record");
    }

#if !PBTCOMPILER

    internal byte[] ValuesBuffer { get; set; }
#endif

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        ContentSize = bamlBinaryReader.ReadInt32();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        _contentSizePosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        bamlBinaryWriter.Write(ContentSize);
    }

    // Update the size of the content contained between the end of the start
    // record and the beginning of the end record.  The size of the content is
    // usually not known when the start record is written out.
    internal void UpdateContentSize(
        int contentSize,
        BinaryWriter bamlBinaryWriter)
    {
        Debug.Assert(_contentSizePosition != -1,
            "Must call WriteRecordData before updating content size");

        // Use relative positions to reduce the possibility of truncation,
        // since Seek takes a 32 bit int, but position is a 64 bit int.
        var existingPosition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);
        var deltaPosition = (int)(_contentSizePosition - existingPosition);

        bamlBinaryWriter.Seek(deltaPosition, SeekOrigin.Current);
        bamlBinaryWriter.Write(contentSize);
        bamlBinaryWriter.Seek((int)(-ContentSizeSize - deltaPosition), SeekOrigin.Current);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlDeferableContentStartRecord)record;
        newRecord._contentSize = _contentSize;
        newRecord._contentSizePosition = _contentSizePosition;
        newRecord.ValuesBuffer = ValuesBuffer;
    }
#endif
}

//+----------------------------------------------------------------------------------------------------------------
//
//  BamlStaticResourceStartRecord
//
//  This record marks the start of a StaticResourceExtension within the header for a deferred section.
//
//+----------------------------------------------------------------------------------------------------------------

internal class BamlStaticResourceStartRecord : BamlElementStartRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.StaticResourceStart;
}

//+----------------------------------------------------------------------------------------------------------------
//
//  BamlStaticResourceEndRecord
//
//  This record marks the end of a StaticResourceExtension within the header for a deferred section.
//
//+----------------------------------------------------------------------------------------------------------------

internal class BamlStaticResourceEndRecord : BamlElementEndRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.StaticResourceEnd;
}

//+----------------------------------------------------------------------------------------------------------------
//
//  BamlOptimizedStaticResourceRecord
//
//  This record represents an optimized StaticResourceExtension within the header for a deferred section.
//
//+----------------------------------------------------------------------------------------------------------------

internal class BamlOptimizedStaticResourceRecord : BamlRecord, IOptimizedMarkupExtension
{
    private static readonly byte TypeExtensionValueMask = 0x01;
    private static readonly byte StaticExtensionValueMask = 0x02;

    // Allocate space in _flags.
    private static readonly BitVector32.Section _isValueTypeExtensionSection
        = BitVector32.CreateSection(1, BamlRecord.LastFlagsSection);


    internal override BamlRecordType RecordType => BamlRecordType.OptimizedStaticResource;

    internal override int RecordSize
    {
        get => 3;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(1, _isValueTypeExtensionSection);

    public short ExtensionTypeId => (short)KnownElements.StaticResourceExtension;

    // StringId if the value is a string
    // TypeId if the value is a TypeExtension
    // AttributeId of the member if the value is a StaticExtension
    public short ValueId { get; set; }

    // If the value is itself a simple TypeExtension
    public bool IsValueTypeExtension
    {
        get => _flags[_isValueTypeExtensionSection] == 1 ? true : false;
        set => _flags[_isValueTypeExtensionSection] = value ? 1 : 0;
    }

    // If the value is itself a simple StaticExtension
    public bool IsValueStaticExtension
    {
        get => _flags[LastFlagsSection] == 1 ? true : false;
        set => _flags[LastFlagsSection] = value ? 1 : 0;
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        var flags = bamlBinaryReader.ReadByte();
        ValueId = bamlBinaryReader.ReadInt16();

        IsValueTypeExtension = (flags & TypeExtensionValueMask) != 0;
        IsValueStaticExtension = (flags & StaticExtensionValueMask) != 0;
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        byte flags = 0;
        if (IsValueTypeExtension)
            flags |= TypeExtensionValueMask;
        else if (IsValueStaticExtension) flags |= StaticExtensionValueMask;
        bamlBinaryWriter.Write(flags);
        bamlBinaryWriter.Write(ValueId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlOptimizedStaticResourceRecord)record;
        newRecord.ValueId = ValueId;
    }
#endif

#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} extn(StaticResourceExtension) valueId({ValueId})");
    }
#endif
}

//+----------------------------------------------------------------------------------------------------------------
//
//  BamlStaticResourceIdRecord
//
//  This BamlRecord is an identifier for a StaticResourceExtension within the header for a deferred section.
//
//+----------------------------------------------------------------------------------------------------------------

internal class BamlStaticResourceIdRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.StaticResourceId;

    internal override int RecordSize
    {
        get => 2;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

    internal short StaticResourceId { get; set; } = -1;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        StaticResourceId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(StaticResourceId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlStaticResourceIdRecord)record;
        newRecord.StaticResourceId = StaticResourceId;
    }
#endif

#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} staticResourceId({StaticResourceId})");
    }
#endif
}

//+----------------------------------------------------------------------------------------------------------------
//
//  BamlPropertyWithStaticResourceIdRecord
//
//  This BamlRecord represents a BamlPropertyRecord with a StaticResourceId as place holder for
//  a StaticResourceExtension within a deferred section.
//
//+----------------------------------------------------------------------------------------------------------------

internal class BamlPropertyWithStaticResourceIdRecord : BamlStaticResourceIdRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.PropertyWithStaticResourceId;

    internal override int RecordSize
    {
        get => 4;
        set => Debug.Assert(value == -1, "Wrong size set for complex prop record");
    }

    // Id of the property whose value is the simple SR
    internal short AttributeId { get; set; } = -1;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        StaticResourceId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(AttributeId);
        bamlBinaryWriter.Write(StaticResourceId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlPropertyWithStaticResourceIdRecord)record;
        newRecord.AttributeId = AttributeId;
    }
#endif

#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} attr({AttributeId}) staticResourceId({StaticResourceId})");
    }
#endif
}

// Text content between the begin and end tag of an element.
internal class BamlTextRecord : BamlStringValueRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.Text;
}

// This is a text record within a [Static/Dynamic]ResourceExtension.
internal class BamlTextWithIdRecord : BamlTextRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.TextWithId;

    internal short ValueId { get; set; }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        ValueId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(ValueId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlTextWithIdRecord)record;
        newRecord.ValueId = ValueId;
    }
#endif
}

// Text content between the begin and end tag of an element that will be parsed using a type converter.
internal class BamlTextWithConverterRecord : BamlTextRecord
{
    // The following are stored in the baml stream

    // ID of this type converter.  Referenced in other baml records where a
    // Type is needed.
    internal short ConverterTypeId { get; set; }

    // Additional properties not stored in the baml stream

    internal override BamlRecordType RecordType => BamlRecordType.TextWithConverter;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        base.LoadRecordData(bamlBinaryReader);
        ConverterTypeId = bamlBinaryReader.ReadInt16();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        base.WriteRecordData(bamlBinaryWriter);
        bamlBinaryWriter.Write(ConverterTypeId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlTextWithConverterRecord)record;
        newRecord.ConverterTypeId = ConverterTypeId;
    }
#endif
}

// Marks the start of a Baml document.  This must always be the first
// record in a BAML stream.   It contains version information, and other
// document wide directives.
internal class BamlDocumentStartRecord : BamlRecord
{
    private bool _loadAsync;


    internal override BamlRecordType RecordType => BamlRecordType.DocumentStart;

    internal bool LoadAsync
    {
        get { return _loadAsync; }
#if !PBTCOMPILER
        set { _loadAsync = value; }
#endif
    }

    internal int MaxAsyncRecords { get; set; } = -1;

    // Position in the baml file stream
    internal long FilePos { get; set; } = -1;

    // Are there Debug Baml Records in this Baml Stream
    internal bool DebugBaml { get; set; }

    // Writes data at the current position.  The seek pointer points
    // to byte after the end of record when done.
    internal override void Write(BinaryWriter bamlBinaryWriter)
    {
        // Remember the file location of this baml record.  This
        // is needed if we have to come back later to update the sync mode.
        if (FilePos == -1 && bamlBinaryWriter != null) FilePos = bamlBinaryWriter.Seek(0, SeekOrigin.Current);

        base.Write(bamlBinaryWriter);
    }

    // Adjust seeks pointer to this Record and updates the data.
    // Then sets seek pointer pack to original.
    // NOTE:  This will ONLY work for file sizes under 2 gig.  This is
    //        not a problem for current useage, since this is mostly used
    //        when updating LoadAsync attribute on the DocumentStart record,
    //        which is usually set on the first element in the xaml file.
    internal virtual void UpdateWrite(BinaryWriter bamlBinaryWriter)
    {
        // default implementation, class should override if
        // wants to optimize to only update dirty data.
        var currentPosiition = bamlBinaryWriter.Seek(0, SeekOrigin.Current);

        // seek to original record position.

        Debug.Assert(FilePos != -1, "UpdateWrite called but Write Never was");

        // Note: This only works for files up to 2 gig in length.
        //       This is not a new restriction, but it should be
        //       fixed to work with larger files...
        bamlBinaryWriter.Seek((int)FilePos, SeekOrigin.Begin);
        Write(bamlBinaryWriter);
        bamlBinaryWriter.Seek((int)currentPosiition, SeekOrigin.Begin);
    }

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        LoadAsync = bamlBinaryReader.ReadBoolean();
        MaxAsyncRecords = bamlBinaryReader.ReadInt32();
        DebugBaml = bamlBinaryReader.ReadBoolean();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(LoadAsync);
        bamlBinaryWriter.Write(MaxAsyncRecords);
        bamlBinaryWriter.Write(DebugBaml);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlDocumentStartRecord)record;
        newRecord.MaxAsyncRecords = MaxAsyncRecords;
        newRecord._loadAsync = _loadAsync;
        newRecord.FilePos = FilePos;
        newRecord.DebugBaml = DebugBaml;
    }
#endif
}

// This marks the end tag of an element
internal class BamlElementEndRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.ElementEnd;
}

// This marks the start tag of an element being used as the key for an IDictionary
internal class BamlKeyElementStartRecord : BamlDefAttributeKeyTypeRecord, IBamlDictionaryKey
{
    internal BamlKeyElementStartRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
    }


    internal override BamlRecordType RecordType => BamlRecordType.KeyElementStart;
}

// This marks the end tag of an element being used as the key for an IDictionary
internal class BamlKeyElementEndRecord : BamlElementEndRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.KeyElementEnd;
}

// This marks the end of the baml stream, or document.
internal class BamlDocumentEndRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.DocumentEnd;
}

// The following records are used internally in the baml stream to
// define attribute (eg - property), type and assembly information
// for records that follow later on in the stream.  They are never
// publically exposed

// Information about an assembly where a type is defined
internal class BamlAssemblyInfoRecord : BamlVariableSizedRecord
{
    // Allocate space in _flags.
    // BitVector32 doesn't support 16 bit sections, so we have to break
    // it up into 2 sections.

    private static readonly BitVector32.Section _assemblyIdLowSection
        = BitVector32.CreateSection(0xff, BamlVariableSizedRecord.LastFlagsSection);


    internal BamlAssemblyInfoRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
        AssemblyId = -1;
    }


    // The following are stored in the baml stream

    // ID of this assembly
    internal short AssemblyId
    {
        get
        {
            var value = (short)_flags[_assemblyIdLowSection];
            value |= (short)(_flags[LastFlagsSection] << 8);

            return value;
        }

        set
        {
            _flags[_assemblyIdLowSection] = (short)(value & 0xff);
            _flags[LastFlagsSection] = (short)((value & 0xff00) >> 8);
        }
    }

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(0xff, _assemblyIdLowSection);
#endif

    // Full name of this assembly, excluding any suffix.  This has
    // the format "AssemblyName, Version, Culture, PublicKeyToken" when we
    // have a true full name.  Sometimes we aren't given the full assembly
    // name, in which case the full name is the same as the short name.
    internal string AssemblyFullName { get; set; }

    // The following are not part of the BAML stream

    // Identify type of record
    internal override BamlRecordType RecordType => BamlRecordType.AssemblyInfo;

    // The actual loaded assembly
    internal Assembly Assembly { get; set; }


#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AssemblyId = bamlBinaryReader.ReadInt16();
        AssemblyFullName = bamlBinaryReader.ReadString();
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        // write out an int for record size but we'll go back and fill
        bamlBinaryWriter.Write(AssemblyId);
        bamlBinaryWriter.Write(AssemblyFullName);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlAssemblyInfoRecord)record;
        newRecord.AssemblyFullName = AssemblyFullName;
        newRecord.Assembly = Assembly;
    }
#endif
}

// Information about a type for an element, object or property
internal class BamlTypeInfoRecord : BamlVariableSizedRecord
{
    // Allocate space in _flags.
    // BitVector32 doesn't support 16 bit sections, so we have to break
    // it up into 2 sections.

    private static readonly BitVector32.Section _typeIdLowSection
        = BitVector32.CreateSection(0xff, BamlVariableSizedRecord.LastFlagsSection);

    private short _assemblyId = -1;
#if !PBTCOMPILER
#endif

    private TypeInfoFlags _typeInfoFlags = 0;

    internal BamlTypeInfoRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
        TypeId = -1;
    }


    // The following are stored in the baml stream

    // ID of this type.  Refenced in other baml records where a
    // Type is needed.
    internal short TypeId
    {
        get
        {
            var value = (short)_flags[_typeIdLowSection];
            value |= (short)(_flags[LastFlagsSection] << 8);

            return value;
        }

        set
        {
            _flags[_typeIdLowSection] = (short)(value & 0xff);
            _flags[LastFlagsSection] = (short)((value & 0xff00) >> 8);
        }
    }

    // Assembly id of the assembly where this type is defined.
    // NOTE:  This is always positive in BAML files, but can be set
    //        to -1 for known types when created programmatically.
    internal short AssemblyId
    {
        get => _assemblyId;
        set
        {
            // Make sure we don't intrude on the Flags portion of the assembly ID
            if (_assemblyId > 0x0FFF) throw new XamlParseException(SR.ParserTooManyAssemblies);
            _assemblyId = value;
        }
    }

    // Fully qualified name of type, including namespace
    internal string TypeFullName { get; set; }

    // Additional properties not stored in the baml stream

    internal override BamlRecordType RecordType => BamlRecordType.TypeInfo;

    // True if there is a serializer associated with this type
    internal virtual bool HasSerializer => false;

    internal bool IsInternalType
    {
#if !PBTCOMPILER
        get { return (_typeInfoFlags & TypeInfoFlags.Internal) == TypeInfoFlags.Internal; }
#endif

        set
        {
            // Don't allow resetting to false (i.e. converting back top public if
            // it becomes non-public, for added safety.
            if (value) _typeInfoFlags |= TypeInfoFlags.Internal;
        }
    }

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(0xff, _typeIdLowSection);
#endif


#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        TypeId = bamlBinaryReader.ReadInt16();
        AssemblyId = bamlBinaryReader.ReadInt16();
        TypeFullName = bamlBinaryReader.ReadString();

        // Note that the upper 4 bits of the AssemblyId are used for flags
        _typeInfoFlags = (TypeInfoFlags)(AssemblyId >> 12);
        _assemblyId &= 0x0FFF;
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        // write out an int for record size but we'll go back and fill
        bamlBinaryWriter.Write(TypeId);
        // Note that the upper 4 bits of the AssemblyId are used for flags
        bamlBinaryWriter.Write((short)((ushort)AssemblyId | ((ushort)_typeInfoFlags << 12)));
        bamlBinaryWriter.Write(TypeFullName);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlTypeInfoRecord)record;
        newRecord._typeInfoFlags = _typeInfoFlags;
        newRecord._assemblyId = _assemblyId;
        newRecord.TypeFullName = TypeFullName;
        newRecord.Type = Type;
    }
#endif


    // Flags contained in TypeInfo that give additional information
    // about the type that is determined at compile time.
    [Flags]
    private enum TypeInfoFlags : byte
    {
        Internal = 0x1,
        UnusedTwo = 0x2,
        UnusedThree = 0x4
    }

#if !PBTCOMPILER
    // Actual type.  Filled in here when xaml is used to create
    // a tree, and the token reader knows the type
    internal Type Type { get; set; }

    // Extract the namespace from the type full name and return
    // it.  We are assuming here that the type full name has a single
    // classname at the end and we are not refering to a nested class...
    internal string ClrNamespace
    {
        get
        {
            var periodIndex = TypeFullName.LastIndexOf('.');
            return periodIndex > 0 ? TypeFullName[..periodIndex] : string.Empty;
        }
    }
#endif
}

// Type info record for a type that has a custom serializer associated with it.
// This gives the serializer type that will be used when deserializing this type
internal class BamlTypeInfoWithSerializerRecord : BamlTypeInfoRecord
{
#if !PBTCOMPILER
#endif


    internal BamlTypeInfoWithSerializerRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
    }


    // The following are stored in the baml stream

    // ID of this type.  Refenced in other baml records where a
    // Type is needed.
    internal short SerializerTypeId { get; set; }

    // Additional properties not stored in the baml stream

    internal override BamlRecordType RecordType => BamlRecordType.TypeSerializerInfo;

#if !PBTCOMPILER
    // Actual type of associated serializer.  Filled in here when xaml is used to create
    // a tree, and the token reader knows the type of the serializer, or
    // when we are reading the baml file and have determined the
    // serializer type.
    internal Type SerializerType { get; set; }
#endif

    // True if there is a serializer associated with this type.  A serializer
    // will never be the first type object in a baml file, so its type ID will
    // never be 0.  Any other ID indicates we have a serializer.
    internal override bool HasSerializer
    {
        get
        {
            Debug.Assert(SerializerTypeId != 0);
            return true;
        }
    }


#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        base.LoadRecordData(bamlBinaryReader);
        SerializerTypeId = bamlBinaryReader.ReadInt16();
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        base.WriteRecordData(bamlBinaryWriter);
        bamlBinaryWriter.Write(SerializerTypeId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlTypeInfoWithSerializerRecord)record;
        newRecord.SerializerTypeId = SerializerTypeId;
        newRecord.SerializerType = SerializerType;
    }
#endif
}

// Used for mapping properties and events to an owner type, given the
// name of the attribute.  Note that Attribute is used for historical
// reasons and for similarities to Xml attributes.  For us attributes
// are just properties and events.
internal class BamlAttributeInfoRecord : BamlVariableSizedRecord
{
    // Allocate space in _flags.

    private static readonly BitVector32.Section _isInternalSection
        = BitVector32.CreateSection(1, BamlVariableSizedRecord.LastFlagsSection);


    internal BamlAttributeInfoRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
        AttributeUsage = BamlAttributeUsage.Default;
    }


    // The following 3 properties are stored in the Baml file and are read and
    // written by the BamlRecordReader and BamlXamlNodeWriter

    internal short OwnerTypeId { get; set; }

    internal short AttributeId { get; set; }

    internal string Name { get; set; }

    // The following properties are derived at runtime from the above 3 properties using
    // the Mapper.  Which are set depends on the attribute and the context in which it is
    // used.

    internal override BamlRecordType RecordType => BamlRecordType.AttributeInfo;

    // Cached value of the DependencyProperty, MethodInfo for the static setter
    // method, or the PropertyInfo for a given property.  If this is an
    // event, then this is null.
    internal object PropertyMember { get; set; }

    // Some attributes have special usage, such as setting the XmlLang and XmlSpace
    // strings in the parser context.  This is flagged with this property
    internal BamlAttributeUsage AttributeUsage
    {
        get => (BamlAttributeUsage)_flags[LastFlagsSection];

        set => _flags[LastFlagsSection] = (int)value;
    }

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(3, _isInternalSection);
#endif


#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
        OwnerTypeId = bamlBinaryReader.ReadInt16();
        AttributeUsage = (BamlAttributeUsage)bamlBinaryReader.ReadByte();
        Name = bamlBinaryReader.ReadString();
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        // write out an int for record size but we'll go back and fill
        bamlBinaryWriter.Write(AttributeId);
        bamlBinaryWriter.Write(OwnerTypeId);
        bamlBinaryWriter.Write((byte)AttributeUsage);
        bamlBinaryWriter.Write(Name);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlAttributeInfoRecord)record;
        newRecord.OwnerTypeId = OwnerTypeId;
        newRecord.AttributeId = AttributeId;
        newRecord.Name = Name;
        newRecord.OwnerType = OwnerType;
        newRecord.Event = Event;
        newRecord._dp = _dp;
        newRecord.EventInfo = EventInfo;
        newRecord.PropInfo = PropInfo;
        newRecord.AttachedPropertySetter = AttachedPropertySetter;
        newRecord.AttachedPropertyGetter = AttachedPropertyGetter;
        newRecord.PropertyMember = PropertyMember;
    }
#endif

#if !PBTCOMPILER
    // Return type of property.  Note that this uses the same logic as
    // Mapper.GetPropertyType but uses the cached values of DP, PropInfo
    // and AttachedPropertySetter.
    internal Type GetPropertyType()
    {
        Type validType = null;
        var dp = DP;
        if (dp == null)
        {
            var methodInfo = AttachedPropertySetter;
            if (methodInfo == null)
            {
                var propInfo = PropInfo;
                validType = propInfo.PropertyType;
            }
            else
            {
                var paramInfo = methodInfo.GetParameters();
                validType = paramInfo[1].ParameterType;
            }
        }
        else
        {
            validType = dp.PropertyType;
        }

        return validType;
    }
#endif

    internal void SetPropertyMember(object propertyMember)
    {
        Debug.Assert(propertyMember is MethodInfo || propertyMember is PropertyInfo
                                                  || KnownTypes.Types[(int)KnownElements.DependencyProperty]
                                                      .IsAssignableFrom(propertyMember.GetType()),
            "Cache can hold either a MethodInfo and/or a PropertyInfo and/or a DependencyProperty for a given attribute");

        if (PropertyMember == null)
        {
            PropertyMember = propertyMember;
        }
        else
        {
            // Cache a additional MemberInfo for the given attribute
            if (PropertyMember is not object[] arr)
            {
                arr = new object[3];
                arr[0] = PropertyMember;
                arr[1] = propertyMember;
            }
            else
            {
                Debug.Assert(arr.Length == 3 && arr[0] != null && arr[1] != null);
                arr[2] = propertyMember;
            }
        }
    }

    internal object GetPropertyMember(bool onlyPropInfo)
    {
        if (PropertyMember == null ||
            PropertyMember is MemberInfo ||
            KnownTypes.Types[(int)KnownElements.DependencyProperty].IsAssignableFrom(PropertyMember.GetType()))
        {
            if (onlyPropInfo)
            {
#if PBTCOMPILER
                return PropertyMember as PropertyInfo;
#else
                return PropInfo;
#endif
            }

            return PropertyMember;
        }

        // The attribute has multiple member info. Choose which one to return.
        var arr = (object[])PropertyMember;
        Debug.Assert(arr.Length == 3 && arr[0] != null && arr[1] != null);

        // If someone queries any MemberInfo for the given attribute then we return the
        // first member info cached for it. If they are looking specifically for a
        // PropertyInfo we try and find them one.
        if (onlyPropInfo)
        {
            if (arr[0] is PropertyInfo) return (PropertyInfo)arr[0];

            if (arr[1] is PropertyInfo) return (PropertyInfo)arr[1];

            return arr[2] as PropertyInfo;
        }

        return arr[0];
    }


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} owner={GetTypeName(OwnerTypeId)} attr({AttributeId}) is '{Name}'");
    }
#endif

#if !PBTCOMPILER

    // The cached type of the owner or declarer of this property
    internal Type OwnerType { get; set; }

    // Cached value of the routed event id, if this attribute is for a
    // routed event.  If not a routed event, this is null.
    internal RoutedEvent Event { get; set; }

    // Cached value of DP, if available
    internal DependencyProperty DP
    {
        get
        {
            if (null != _dp)
                return _dp;
            return PropertyMember as DependencyProperty;
        }
        set
        {
            _dp = value;
            if (_dp != null)
                // Release the other copy of the string
                Name = _dp.Name;
        }
    }

    // Cached value of static property setter method info, if available
    internal MethodInfo AttachedPropertySetter { get; set; }

    // Cached value of static property getter method info, if available
    internal MethodInfo AttachedPropertyGetter { get; set; }

    // Cached value of EventInfo, if available
    internal EventInfo EventInfo { get; set; }

    // Cached value of PropertyInfo, if available
    internal PropertyInfo PropInfo { get; set; }

    internal bool IsInternal
    {
        get => _flags[_isInternalSection] == 1 ? true : false;

        set => _flags[_isInternalSection] = value ? 1 : 0;
    }
#endif

#if !PBTCOMPILER
    private DependencyProperty _dp;
#endif
}

// Information about a String that is an entry in the String table.
internal class BamlStringInfoRecord : BamlVariableSizedRecord
{
    // Allocate space in _flags.
    // BitVector32 doesn't support 16 bit sections, so we have to break
    // it up into 2 sections.

    private static readonly BitVector32.Section _stringIdLowSection
        = BitVector32.CreateSection(0xff, BamlVariableSizedRecord.LastFlagsSection);

    internal BamlStringInfoRecord()
    {
        Pin(); // Don't allow this record to be recycled in the read cache.
        StringId = -1;
    }


    // Resource Identifier pointing to the StringTable Entry
    internal short StringId
    {
        get
        {
            var value = (short)_flags[_stringIdLowSection];
            value |= (short)(_flags[LastFlagsSection] << 8);

            return value;
        }

        set
        {
            _flags[_stringIdLowSection] = (short)(value & 0xff);
            _flags[LastFlagsSection] = (short)((value & 0xff00) >> 8);
        }
    }

    // Resource String
    internal string Value { get; set; }

    // Additional properties not stored in the baml stream
    internal override BamlRecordType RecordType => BamlRecordType.StringInfo;

    // True if there is a serializer associated with this type
    internal virtual bool HasSerializer => false;

#if !PBTCOMPILER
    // This provides subclasses with a referece section to create their own section.
    internal new static BitVector32.Section LastFlagsSection { get; } =
        BitVector32.CreateSection(0xff, _stringIdLowSection);
#endif


#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        StringId = bamlBinaryReader.ReadInt16();
        Value = bamlBinaryReader.ReadString();
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        // write out an int for string Id
        bamlBinaryWriter.Write(StringId);
        bamlBinaryWriter.Write(Value);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlStringInfoRecord)record;
        newRecord.Value = Value;
    }
#endif

#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} stringId({StringId}='{Value}'");
    }
#endif
}

// Sets the content property context for an element
internal class BamlContentPropertyRecord : BamlRecord
{
    // Id of the property being set as the context
    internal short AttributeId { get; set; } = -1;

    // Additional properties not stored in the baml stream
    internal override BamlRecordType RecordType => BamlRecordType.ContentProperty;

    // True if there is a serializer associated with this type
    internal virtual bool HasSerializer => false;

#if !PBTCOMPILER
    // LoadRecord specific data
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        AttributeId = bamlBinaryReader.ReadInt16();
    }
#endif

    // write record specific Data.
    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        // write out an int for attribute Id
        bamlBinaryWriter.Write(AttributeId);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlContentPropertyRecord)record;
        newRecord.AttributeId = AttributeId;
    }
#endif
}

// Debugging Linenumber record.  Linenumber from the XAML
internal class BamlLineAndPositionRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.LineNumberAndPosition;

    // Id of the type of this object
    internal uint LineNumber { get; set; }

    internal uint LinePosition { get; set; }

    internal override int RecordSize => 8;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        LineNumber = (uint)bamlBinaryReader.ReadInt32();
        LinePosition = (uint)bamlBinaryReader.ReadInt32();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(LineNumber);
        bamlBinaryWriter.Write(LinePosition);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlLineAndPositionRecord)record;
        newRecord.LineNumber = LineNumber;
        newRecord.LinePosition = LinePosition;
    }
#endif


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} LineNum={LineNumber} Pos={LinePosition}");
    }
#endif
}

// Debugging Line Position record.  Line Position from the XAML
internal class BamlLinePositionRecord : BamlRecord
{
    internal override BamlRecordType RecordType => BamlRecordType.LinePosition;

    internal uint LinePosition { get; set; }

    internal override int RecordSize => 4;

#if !PBTCOMPILER
    internal override void LoadRecordData(BinaryReader bamlBinaryReader)
    {
        LinePosition = (uint)bamlBinaryReader.ReadInt32();
    }
#endif

    internal override void WriteRecordData(BinaryWriter bamlBinaryWriter)
    {
        bamlBinaryWriter.Write(LinePosition);
    }

#if !PBTCOMPILER
    internal override void Copy(BamlRecord record)
    {
        base.Copy(record);

        var newRecord = (BamlLinePositionRecord)record;
        newRecord.LinePosition = LinePosition;
    }
#endif


#if !PBTCOMPILER
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"{RecordType} LinePos={LinePosition}");
    }
#endif
}