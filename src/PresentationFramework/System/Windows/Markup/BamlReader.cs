// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose:  Public interface for reading BamlRecords with an interface
*           that is similar to XmlReader
*
\***************************************************************************/

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;

namespace System.Windows.Markup;

internal enum BamlNodeType
{
    None,

    StartDocument,

    EndDocument,

    ConnectionId,

    StartElement,

    EndElement,

    Property,

    ContentProperty,

    XmlnsProperty,

    StartComplexProperty,

    EndComplexProperty,

    LiteralContent,

    Text,

    RoutedEvent,

    Event,

    IncludeReference,

    DefAttribute,

    PresentationOptionsAttribute,

    PIMapping,

    StartConstructor,

    EndConstructor
}

internal class BamlReader
{
    // Stack of node information about the element tree being built.
    private readonly Stack<BamlNodeInfo> _nodeStack;

    // Context information used when reading baml file.  This contains the XamlTypeMapper used
    // for resolving binary property information into strings.
    private readonly ParserContext _parserContext;

    // Dictionary with XML namespaces as keys and prefixes as values.  This is
    // the same information kept in _parserContext.XmlnsDictionary, but we lookup
    // by Xmlns more often, so it is more efficient to keep another dictionary.
    private readonly XmlnsDictionary _prefixDictionary;

    // Arraylist of various PropertyInfo objects in the order retrieved from the baml stream
    private readonly ArrayList _properties;

    // Maps CLRNameSpace#AssemblyFullName  <-->  List of XmlNamespacesURIs.
    private readonly Dictionary<string, List<string>> _reverseXmlnsTable;

    // The value of the assembly name for the current node
    private string _assemblyName;

    // Defines what this property is used for such as being an alias for
    // xml:lang, xml:space or x:ID

    // The type of current BAML node (or a condensed version of the real baml record type)


    // The BamlRecordReader that is handling getting records from the baml stream
    private BamlRecordReader _bamlRecordReader;

    // Clr namespace for the current node;

    // connection Id of current element for hooking up IDs and events.

    // contentProperty Name of current element.
    private string _contentPropertyName;

    // The last record read in from the _bamlRecordReader
    private BamlRecord _currentBamlRecord;

    // Info for the key being currently read.
    private BamlKeyInfo _currentKeyInfo;
    private int _currentStaticResourceRecordIndex;

    // The currently active StaticResourceInfo
    private List<BamlRecord> _currentStaticResourceRecords;

    // List of keys for a deferable content dictionary.  These are arranged at the front
    // of the deferable content block and are read into a list before processing the
    // values for the dictionary.
    private List<BamlKeyInfo> _deferKeys;

    // Stack depth where a deferable content block starts.  -1 if not in deferable content.
    private int _deferableContentBlockDepth;

    // The position in the stream where deferable content values begin
    private long _deferableContentPosition;

    // The _currentBamlRecord is valid, but has not been processed yet.
    private bool _haveUnprocessedRecord;

    // The local part of the name of the current node, without class or prefix

    // The fully qualified name of the current node

    // The fully qualified class name of the current node's owner type, without prefix
    // Applies only to properties and events
    private string _ownerTypeName;

    // The value of the namespace prefix for the current node
    private string _prefix;

    // Index of current property in _properties collection that is being viewed.
    private int _propertiesIndex;

    // DP value of a property. If this is set the type of this property is used to resolve the
    // value of any subsequent property. Setter.Property & Setter.Value is an example of this sceanrio.
    private DependencyProperty _propertyDP;

    // The current read state of this BamlReader.
    private ReadState _readState;

    // The attribute value for the current node, if a property or namespace

    // Xml namespace for the current node;
    private string _xmlNamespace;

    public BamlReader(Stream bamlStream)
    {
        _parserContext = new ParserContext
        {
            XamlTypeMapper = XmlParserDefaults.DefaultMapper
        };
        _bamlRecordReader = new BamlRecordReader(bamlStream, _parserContext, false);
        _readState = ReadState.Initial;
        NodeType = BamlNodeType.None;
        _prefixDictionary = new XmlnsDictionary();
        Value = string.Empty;
        _assemblyName = string.Empty;
        _prefix = string.Empty;
        _xmlNamespace = string.Empty;
        ClrNamespace = string.Empty;
        Name = string.Empty;
        LocalName = string.Empty;
        _ownerTypeName = string.Empty;
        _properties = new ArrayList();
        _haveUnprocessedRecord = false;
        _deferableContentBlockDepth = -1;
        _nodeStack = new Stack<BamlNodeInfo>();
        _reverseXmlnsTable = new Dictionary<string, List<string>>();
    }


    public int PropertyCount => _properties.Count;

    public bool HasProperties => PropertyCount > 0;

    public int ConnectionId { get; private set; }

    public BamlAttributeUsage AttributeUsage { get; private set; }

    public BamlNodeType NodeType { get; private set; }

    public string Name { get; private set; }

    public string LocalName { get; private set; }

    //
    // NOTE: Used by the localization tools via reflection.
    //
    public string Prefix => _prefix;

    public string AssemblyName => _assemblyName;

    public string XmlNamespace => _xmlNamespace;

    public string ClrNamespace { get; private set; }

    public string Value { get; private set; }

    public bool IsInjected { get; private set; }

    // Whether this object instance is expected to be created via TypeConverter
    public bool CreateUsingTypeConverter { get; private set; }

    public string TypeConverterName { get; private set; }

    public string TypeConverterAssemblyName { get; private set; }

    private BamlNodeType NodeTypeInternal
    {
        set => NodeType = value;
    }

    /***************************************************************************\
    *
    * BamlReader.MapTable
    *
    * Get value of map table from the parser context.
    *
    \***************************************************************************/

    private BamlMapTable MapTable => _parserContext.MapTable;

    public bool Read()
    {
        if (_readState is ReadState.EndOfFile or
            ReadState.Closed)
            throw new InvalidOperationException(SR.BamlReaderClosed);

        ReadNextRecord();

        return _readState != ReadState.EndOfFile;
    }

    private void AddToPropertyInfoCollection(object info)
    {
        _properties.Add(info);
    }

    public void Close()
    {
        if (_readState != ReadState.Closed)
        {
            _bamlRecordReader.Close();
            _currentBamlRecord = null;
            _bamlRecordReader = null;
            _readState = ReadState.Closed;
        }
    }

    public bool MoveToFirstProperty()
    {
        if (HasProperties)
        {
            _propertiesIndex = -1;
            return MoveToNextProperty();
        }

        return false;
    }


    public bool MoveToNextProperty()
    {
        if (_propertiesIndex < _properties.Count - 1)
        {
            _propertiesIndex++;
            var obj = _properties[_propertiesIndex];

            if (obj is BamlPropertyInfo info)
            {
                Name = info.Name;
                LocalName = info.LocalName;
                var index = info.Name.LastIndexOf('.');
                if (index > 0)
                    _ownerTypeName = info.Name[..index];
                else
                    // Eg. xmlns property
                    _ownerTypeName = string.Empty;
                Value = info.Value;
                _assemblyName = info.AssemblyName;
                _prefix = info.Prefix;
                _xmlNamespace = info.XmlNamespace;
                ClrNamespace = info.ClrNamespace;
                ConnectionId = 0;
                _contentPropertyName = string.Empty;
                AttributeUsage = info.AttributeUsage;

                // There are several node types for properties, but for now the only one that
                // doesn't map to BamlNodeType.Property is xml namespace declarations.
                if (info.RecordType == BamlRecordType.XmlnsProperty)
                    NodeTypeInternal = BamlNodeType.XmlnsProperty;
                else if (info.RecordType == BamlRecordType.DefAttribute)
                    NodeTypeInternal = BamlNodeType.DefAttribute;
                else if (info.RecordType == BamlRecordType.PresentationOptionsAttribute)
                    NodeTypeInternal = BamlNodeType.PresentationOptionsAttribute;
                else
                    NodeTypeInternal = BamlNodeType.Property;
                return true;
            }

            if (obj is BamlContentPropertyInfo cpInfo)
            {
                _contentPropertyName = cpInfo.LocalName;
                ConnectionId = 0;
                _prefix = string.Empty;
                Name = cpInfo.Name;
                var index = cpInfo.Name.LastIndexOf('.');
                if (index > 0) _ownerTypeName = cpInfo.Name[..index];

                LocalName = cpInfo.LocalName;
                _ownerTypeName = string.Empty;
                _assemblyName = cpInfo.AssemblyName;
                _xmlNamespace = string.Empty;
                ClrNamespace = string.Empty;
                AttributeUsage = BamlAttributeUsage.Default;
                Value = cpInfo.LocalName;
                NodeTypeInternal = BamlNodeType.ContentProperty;
                return true;
            }

            // Otherwise it must be a ConnectionId.
            // Is there something we can Assert on for that?
            ConnectionId = (int)obj;
            _contentPropertyName = string.Empty;
            _prefix = string.Empty;
            Name = string.Empty;
            LocalName = string.Empty;
            _ownerTypeName = string.Empty;
            _assemblyName = string.Empty;
            _xmlNamespace = string.Empty;
            ClrNamespace = string.Empty;
            AttributeUsage = BamlAttributeUsage.Default;
            Value = ConnectionId.ToString(CultureInfo.CurrentCulture);
            NodeTypeInternal = BamlNodeType.ConnectionId;
            return true;
        }

        return false;
    }


    private void GetNextRecord()
    {
        if (_currentStaticResourceRecords != null)
        {
            // Load the record from the front loaded static resource
            _currentBamlRecord = _currentStaticResourceRecords[_currentStaticResourceRecordIndex++];

            if (_currentStaticResourceRecordIndex == _currentStaticResourceRecords.Count)
            {
                // We are done with the records for this front loaded static resource
                _currentStaticResourceRecords = null;
                _currentStaticResourceRecordIndex = -1;
            }
        }
        else
        {
            // Use the BamlRecord Reader to get the record
            _currentBamlRecord = _bamlRecordReader.GetNextRecord();
        }
    }

    /***************************************************************************\
    *
    * BamlReader.ReadNextRecord
    *
    * Read the next record, setting the ReadState, NodeType and other pertinent
    * information about the record just read.
    *
    \***************************************************************************/

    private void ReadNextRecord()
    {
        // If this is the first call to Read.  Then read the Version Header.
        if (_readState == ReadState.Initial) _bamlRecordReader.ReadVersionHeader();

        // We'll read in a loop until we get to a significant record.  Note that Assembly,
        // Type and Attribute records are read and processed, but the BamlReader never stops
        // on one of these records, since they are not externally exposed.
        var keepOnReading = true;
        while (keepOnReading)
        {
            // We may already have a record that was previously read in but not
            // processed.  This occurs when we've looped through all the properties
            // on an element and have encountered a non-property record to stop
            // the loop.  In that case don't read another record and just process
            // the one we have.
            if (_haveUnprocessedRecord)
                _haveUnprocessedRecord = false;
            else
                GetNextRecord();

            // If the current baml record is null, then the stream is finished, closed
            // or something else that prevents us reading further, so treat this
            // as an end-of-file condition
            if (_currentBamlRecord == null)
            {
                NodeTypeInternal = BamlNodeType.None;
                _readState = ReadState.EndOfFile;
                ClearProperties();
                return;
            }


            // By default, the read state is interactive after a record has been read, and we
            // should stop reading after this record is processed.  This may be altered for
            // specific record types.
            _readState = ReadState.Interactive;
            keepOnReading = false;

            switch (_currentBamlRecord.RecordType)
            {
                // The following three records are internal to the BAMLReader and
                // are not exposed publicly.  They are used to update the map table
                // that maps ids to assemblies, types and attributes.
                case BamlRecordType.AssemblyInfo:
                    ReadAssemblyInfoRecord();
                    keepOnReading = true;
                    break;

                case BamlRecordType.TypeInfo:
                case BamlRecordType.TypeSerializerInfo:
                    MapTable.LoadTypeInfoRecord((BamlTypeInfoRecord)_currentBamlRecord);
                    keepOnReading = true;
                    break;

                case BamlRecordType.AttributeInfo:
                    MapTable.LoadAttributeInfoRecord((BamlAttributeInfoRecord)_currentBamlRecord);
                    keepOnReading = true;
                    break;

                case BamlRecordType.StringInfo:
                    MapTable.LoadStringInfoRecord((BamlStringInfoRecord)_currentBamlRecord);
                    keepOnReading = true;
                    break;

                case BamlRecordType.ContentProperty:
                    // This is just a cache of meta-data, no visible effect.
                    ReadContentPropertyRecord();
                    keepOnReading = true;
                    break;

                // The following records are publically exposed
                case BamlRecordType.DocumentStart:
                    ReadDocumentStartRecord();
                    break;

                case BamlRecordType.DocumentEnd:
                    ReadDocumentEndRecord();
                    break;

                case BamlRecordType.PIMapping:
                    ReadPIMappingRecord();
                    break;

                case BamlRecordType.LiteralContent:
                    ReadLiteralContentRecord();
                    break;

                case BamlRecordType.ElementStart:
                case BamlRecordType.StaticResourceStart:
                    ReadElementStartRecord();
                    break;

                case BamlRecordType.ElementEnd:
                case BamlRecordType.StaticResourceEnd:
                    ReadElementEndRecord();
                    break;

                case BamlRecordType.PropertyComplexStart:
                case BamlRecordType.PropertyArrayStart:
                case BamlRecordType.PropertyIListStart:
                case BamlRecordType.PropertyIDictionaryStart:
                    ReadPropertyComplexStartRecord();
                    break;

                case BamlRecordType.PropertyComplexEnd:
                case BamlRecordType.PropertyArrayEnd:
                case BamlRecordType.PropertyIListEnd:
                case BamlRecordType.PropertyIDictionaryEnd:
                    ReadPropertyComplexEndRecord();
                    break;

                case BamlRecordType.Text:
                case BamlRecordType.TextWithId:
                case BamlRecordType.TextWithConverter:
                    ReadTextRecord();
                    break;

                case BamlRecordType.DeferableContentStart:
                    ReadDeferableContentRecord();
                    keepOnReading = true;
                    break;

                case BamlRecordType.ConstructorParametersStart:
                    ReadConstructorStart();
                    break;

                case BamlRecordType.ConstructorParametersEnd:
                    ReadConstructorEnd();
                    break;

                case BamlRecordType.ConnectionId:
                    ReadConnectionIdRecord();
                    break;

                case BamlRecordType.StaticResourceId:
                    ReadStaticResourceId();
                    keepOnReading = true;
                    break;

                default:
                    // Can't have any other type of record at this point.
                    throw new InvalidOperationException(SR.Format(SR.ParserUnknownBaml,
                        ((int)_currentBamlRecord.RecordType).ToString(CultureInfo.CurrentCulture)));
            }
        }
    }

    /***************************************************************************\
    *
    * BamlReader.ReadProperties
    *
    * This is called when an element start has been encountered (or something
    * similar) and a number of properties may or may not follow.  Read all the
    * properties, storing them in the _properties arraylist.  When a non-property
    * record is encountered, stop, but store that record as the
    * _currentBamlRecord.
    *
    \***************************************************************************/

    private void ReadProperties()
    {
        // Keep reading records until we get one that is not processed
        while (!_haveUnprocessedRecord)
        {
            GetNextRecord();

            ProcessPropertyRecord();
        }
    }

    /***************************************************************************\
    *
    * BamlReader.ProcessPropertyRecord
    *
    * This is called we assume we have a record that is an attribute in the start
    * tag of an xml element.  It is processed here.  If we encounter something
    * that is not a 'property', then set the _haveUnprocessedRecord flag.
    *
    \***************************************************************************/

    private void ProcessPropertyRecord()
    {
        switch (_currentBamlRecord.RecordType)
        {
            // The following five records are internal to the BAMLReader and
            // are not exposed publicly.  They are used to update the map table
            // that maps ids to assemblies, types and attributes.
            case BamlRecordType.AssemblyInfo:
                ReadAssemblyInfoRecord();
                break;

            case BamlRecordType.TypeInfo:
            case BamlRecordType.TypeSerializerInfo:
                MapTable.LoadTypeInfoRecord((BamlTypeInfoRecord)_currentBamlRecord);
                break;

            case BamlRecordType.AttributeInfo:
                MapTable.LoadAttributeInfoRecord((BamlAttributeInfoRecord)_currentBamlRecord);
                break;

            case BamlRecordType.StringInfo:
                MapTable.LoadStringInfoRecord((BamlStringInfoRecord)_currentBamlRecord);
                break;

            // The following records are property-like
            case BamlRecordType.XmlnsProperty:
                ReadXmlnsPropertyRecord();
                break;

            case BamlRecordType.ConnectionId:
                ReadConnectionIdRecord();
                break;

            case BamlRecordType.Property:
            case BamlRecordType.PropertyWithConverter:
                ReadPropertyRecord();
                break;

            case BamlRecordType.ContentProperty:
                // This is just a cache of meta-data, no visible effect.
                ReadContentPropertyRecord();
                break;

            case BamlRecordType.PropertyStringReference:
                ReadPropertyStringRecord();
                break;

            case BamlRecordType.PropertyTypeReference:
                ReadPropertyTypeRecord();
                break;

            case BamlRecordType.PropertyWithExtension:
                ReadPropertyWithExtensionRecord();
                break;

            case BamlRecordType.PropertyWithStaticResourceId:
                ReadPropertyWithStaticResourceIdRecord();
                break;

            case BamlRecordType.PropertyCustom:
                ReadPropertyCustomRecord();
                break;

            case BamlRecordType.DefAttribute:
                ReadDefAttributeRecord();
                break;

            case BamlRecordType.PresentationOptionsAttribute:
                ReadPresentationOptionsAttributeRecord();
                break;

            case BamlRecordType.DefAttributeKeyType:
                ReadDefAttributeKeyTypeRecord();
                break;

            case BamlRecordType.RoutedEvent:
                ReadRoutedEventRecord();
                break;

            case BamlRecordType.ClrEvent:
                ReadClrEventRecord();
                break;

            case BamlRecordType.KeyElementStart:
            {
                // Process the subtree that is stored as part of a key tree and
                // translate this back into a compact MarkupExtension string that
                // is represented as a x:Key="something"
                var info = ProcessKeyTree();
                AddToPropertyInfoCollection(info);
            }
                break;

            // Any other record types are not processed here
            default:
                _haveUnprocessedRecord = true;
                break;
        }
    }


    /***************************************************************************\
    *
    * BamlReader.ReadXmlnsPropertyRecord
    *
    * Read the namespace record and update the namespace dictionary with the
    * key being the namespace prefix and the value being the namespace string.
    * Note that Xmlns properties are not the same as regular properties, since
    * prefix, xmlnamespace, clrnamespace and name have quite different meanings.
    *
    \***************************************************************************/

    private void ReadXmlnsPropertyRecord()
    {
        var bamlRecord = (BamlXmlnsPropertyRecord)_currentBamlRecord;
        _parserContext.XmlnsDictionary[bamlRecord.Prefix] = bamlRecord.XmlNamespace;
        _prefixDictionary[bamlRecord.XmlNamespace] = bamlRecord.Prefix;

        BamlPropertyInfo info = new()
        {
            Value = bamlRecord.XmlNamespace,
            XmlNamespace = string.Empty,
            ClrNamespace = string.Empty,
            AssemblyName = string.Empty,
            Prefix = "xmlns",
            LocalName = bamlRecord.Prefix ?? string.Empty,
            Name = string.IsNullOrEmpty(bamlRecord.Prefix) ? "xmlns" : $"xmlns:{bamlRecord.Prefix}",
            RecordType = BamlRecordType.XmlnsProperty
        };

        AddToPropertyInfoCollection(info);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPropertyRecord
    *
    * Read the property record and store the pertinent contents in the
    * _properties array list.
    *
    \***************************************************************************/

    private void ReadPropertyRecord()
    {
        var value = ((BamlPropertyRecord)_currentBamlRecord).Value;

        // Escape the text as necessary to avoid being mistaken for a MarkupExtension.
        value = MarkupExtensionParser.AddEscapeToLiteralString(value);

        AddToPropertyInfoCollection(ReadPropertyRecordCore(value));
    }

    private void ReadContentPropertyRecord()
    {
        BamlContentPropertyInfo cpInfo = new();

        var bamlRecord = (BamlContentPropertyRecord)_currentBamlRecord;
        SetCommonPropertyInfo(cpInfo, bamlRecord.AttributeId);

        cpInfo.RecordType = _currentBamlRecord.RecordType;
        AddToPropertyInfoCollection(cpInfo);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPropertyStringRecord
    *
    * Read the property record and store the pertinent contents in the
    * _properties array list.
    *
    \***************************************************************************/

    private void ReadPropertyStringRecord()
    {
        var value = MapTable.GetStringFromStringId(((BamlPropertyStringReferenceRecord)_currentBamlRecord).StringId);
        AddToPropertyInfoCollection(ReadPropertyRecordCore(value));
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPropertyTypeRecord
    *
    * Read the property record and store the pertinent contents in the
    * _properties array list.  Convert the TypeId into a fully qualified type
    * name.
    *
    \***************************************************************************/

    private void ReadPropertyTypeRecord()
    {
        BamlPropertyInfo info = new();

        SetCommonPropertyInfo(info,
            ((BamlPropertyTypeReferenceRecord)_currentBamlRecord).AttributeId);

        info.RecordType = _currentBamlRecord.RecordType;
        info.Value = GetTypeValueString(((BamlPropertyTypeReferenceRecord)_currentBamlRecord).TypeId);
        info.AttributeUsage = BamlAttributeUsage.Default;

        AddToPropertyInfoCollection(info);
    }

    private void ReadPropertyWithExtensionRecord()
    {
        BamlPropertyInfo info = new();
        SetCommonPropertyInfo(info, ((BamlPropertyWithExtensionRecord)_currentBamlRecord).AttributeId);

        info.RecordType = _currentBamlRecord.RecordType;
        info.Value = GetExtensionValueString((IOptimizedMarkupExtension)_currentBamlRecord);
        info.AttributeUsage = BamlAttributeUsage.Default;

        AddToPropertyInfoCollection(info);
    }

    private void ReadPropertyWithStaticResourceIdRecord()
    {
        var bamlPropertyWithStaticResourceIdRecord =
            (BamlPropertyWithStaticResourceIdRecord)_currentBamlRecord;

        BamlPropertyInfo info = new();
        SetCommonPropertyInfo(info, bamlPropertyWithStaticResourceIdRecord.AttributeId);

        info.RecordType = _currentBamlRecord.RecordType;

        var optimizedStaticResourceRecord =
            (BamlOptimizedStaticResourceRecord)_currentKeyInfo.StaticResources[
                bamlPropertyWithStaticResourceIdRecord.StaticResourceId][0];

        info.Value = GetExtensionValueString(optimizedStaticResourceRecord);
        info.AttributeUsage = BamlAttributeUsage.Default;

        AddToPropertyInfoCollection(info);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPropertyRecordCore
    *
    * Read the property record and return the pertinent contents in a
    * BamlPropertyInfo record.
    *
    \***************************************************************************/

    private BamlPropertyInfo ReadPropertyRecordCore(string value)
    {
        BamlPropertyInfo info = new();

        SetCommonPropertyInfo(info,
            ((BamlPropertyRecord)_currentBamlRecord).AttributeId);

        info.RecordType = _currentBamlRecord.RecordType;
        info.Value = value;

        return info;
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPropertyCustomRecord
    *
    * Read the custom property record and store the pertinent contents in the
    * _properties array list.  This involves reversing the binary representation
    * of the data back into a string using the TypeConverter for the
    * property type.
    *
    \***************************************************************************/

    private void ReadPropertyCustomRecord()
    {
        var info = GetPropertyCustomRecordInfo();
        AddToPropertyInfoCollection(info);
    }

    private BamlPropertyInfo GetPropertyCustomRecordInfo()
    {
        BamlPropertyInfo info = new();

        var attrInfo = SetCommonPropertyInfo(info,
            ((BamlPropertyCustomRecord)_currentBamlRecord).AttributeId);
        info.RecordType = _currentBamlRecord.RecordType;
        info.AttributeUsage = BamlAttributeUsage.Default;

        var bamlRecord = (BamlPropertyCustomRecord)_currentBamlRecord;

        // Reverse the binary data stored in the record into a string by first getting the
        // property.  If it has not already been cached in the attribute info record, then
        // attempt to resolve it as a DependencyProperty or a PropertyInfo.
        if (attrInfo.DP == null && attrInfo.PropInfo == null)
        {
            attrInfo.DP = MapTable.GetDependencyProperty(attrInfo);

            if (attrInfo.OwnerType == null)
                throw new InvalidOperationException(SR.Format(SR.BamlReaderNoOwnerType, attrInfo.Name, AssemblyName));
            if (attrInfo.DP == null)
            {
                try
                {
                    attrInfo.PropInfo = attrInfo.OwnerType.GetProperty(attrInfo.Name,
                        BindingFlags.Instance | BindingFlags.Public);
                }
                catch (AmbiguousMatchException)
                {
                    // Handle ambiguous match just like XamlTypeMapper.PropertyInfoFromName does.
                    // This is for consistency, although it's probably wrong.
                    // The doc for GetProperties says:
                    //      The GetProperties method does not return properties
                    //      in a particular order, such as alphabetical or
                    //      declaration order. Your code must not depend on the
                    //      order in which properties are returned, because that
                    //      order varies.
                    // It's probably more correct to walk up the base class
                    // tree calling GetProperty with the DeclaredOnly flag.

                    var infos = attrInfo.OwnerType.GetProperties(
                        BindingFlags.Instance | BindingFlags.Public);
                    for (var i = 0; i < infos.Length; i++)
                        if (infos[i].Name == attrInfo.Name)
                        {
                            attrInfo.PropInfo = infos[i];
                            break;
                        }
                }

                if (attrInfo.PropInfo == null)
                    throw new InvalidOperationException(SR.Format(SR.ParserCantGetDPOrPi, info.Name));
            }
        }

        // If we have a property, then get its type and call GetCustomValue,
        // which uses the XamlSerializer to turn the binary data into a
        // real object
        var propertyType = attrInfo.GetPropertyType();
        var propertyName = attrInfo.Name;
        var sid = bamlRecord.SerializerTypeId;

        // if a Setter of Trigger's Property property is being set, then its value is always
        // a DP. Get the attribInfo of this DP property from the ValueId read into the custom
        // property record and resolve it into an actual DP instance.
        if (sid == (short)KnownElements.DependencyPropertyConverter)
        {
            _propertyDP = _bamlRecordReader.GetCustomDependencyPropertyValue(bamlRecord, out var declaringType);
            declaringType ??= _propertyDP.OwnerType;
            info.Value = $"{declaringType.Name}.{_propertyDP.Name}";

            var xmlns = _parserContext.XamlTypeMapper.GetXmlNamespace(declaringType.Namespace,
                declaringType.Assembly.FullName);

            var prefix = GetXmlnsPrefix(xmlns);
            if (prefix != string.Empty) info.Value = $"{prefix}:{info.Value}";

            if (!_propertyDP.PropertyType.IsEnum) _propertyDP = null;
        }
        else
        {
            if (_propertyDP != null)
            {
                propertyType = _propertyDP.PropertyType;
                propertyName = _propertyDP.Name;
                _propertyDP = null;
            }

            var value = _bamlRecordReader.GetCustomValue(bamlRecord, propertyType, propertyName);

            // Once we have a real object, turn that back into a string, and store this
            // as the value for this property
            var converter = TypeDescriptor.GetConverter(value.GetType());
            info.Value = converter.ConvertToString(null,
                TypeConverterHelper.InvariantEnglishUS,
                value);
        }

        return info;
    }

    /***************************************************************************\
    *
    * BamlReader.ReadDefAttributeRecord
    *
    * Read a x: record that contains the object to use as a key when inserting
    * the current element into a dictionary.
    *
    \***************************************************************************/

    private void ReadDefAttributeRecord()
    {
        var bamlRecord = (BamlDefAttributeRecord)_currentBamlRecord;
        bamlRecord.Name = MapTable.GetStringFromStringId(bamlRecord.NameId);

        BamlPropertyInfo info = new()
        {
            Value = bamlRecord.Value,
            AssemblyName = string.Empty,
            Prefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI],
            XmlNamespace = XamlReaderHelper.DefinitionNamespaceURI,
            ClrNamespace = string.Empty,
            Name = bamlRecord.Name
        };
        info.LocalName = info.Name;
        info.RecordType = BamlRecordType.DefAttribute;

        AddToPropertyInfoCollection(info);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPresentationOptionsAttributeRecord
    *
    * Read a PresentationsOptions: record used for WPF-specific
    * parsing options (e.g., PresentationOptions:Freeze).
    *
    \***************************************************************************/

    private void ReadPresentationOptionsAttributeRecord()
    {
        var bamlRecord = (BamlPresentationOptionsAttributeRecord)_currentBamlRecord;
        bamlRecord.Name = MapTable.GetStringFromStringId(bamlRecord.NameId);

        BamlPropertyInfo info = new()
        {
            Value = bamlRecord.Value,
            AssemblyName = string.Empty,
            Prefix = _prefixDictionary[XamlReaderHelper.PresentationOptionsNamespaceURI],
            XmlNamespace = XamlReaderHelper.PresentationOptionsNamespaceURI,
            ClrNamespace = string.Empty,
            Name = bamlRecord.Name
        };
        info.LocalName = info.Name;
        info.RecordType = BamlRecordType.PresentationOptionsAttribute;

        AddToPropertyInfoCollection(info);
    }


    /***************************************************************************\
    *
    * BamlReader.ReadDefAttributeKeyTypeRecord
    *
    * Read a x: record that contains the object to use as a key when inserting
    * the current element into a dictionary.
    *
    \***************************************************************************/

    private void ReadDefAttributeKeyTypeRecord()
    {
        var bamlRecord = (BamlDefAttributeKeyTypeRecord)_currentBamlRecord;

        BamlPropertyInfo info = new()
        {
            Value = GetTypeValueString(bamlRecord.TypeId),
            AssemblyName = string.Empty,
            Prefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI],
            XmlNamespace = XamlReaderHelper.DefinitionNamespaceURI,
            ClrNamespace = string.Empty,
            Name = XamlReaderHelper.DefinitionName
        };
        info.LocalName = info.Name;
        info.RecordType = BamlRecordType.DefAttribute;

        AddToPropertyInfoCollection(info);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadDeferableContentRecord
    *
    * Read defered content section of a baml file.  Note that this is written
    * to baml with the following format:
    *     BamlDeferableContentStartRecord
    *     BamlDefAttributeKeyString/Type records, one for each value
    *     BamlElementStartRecord, one for each value
    *       BamlRecords within the element
    *     BamlElementEndRecord
    *
    * This is presented to the user like a 'normal' dictionary, so here is
    * what the user should see:
    *     ElementStart for the dictionary
    *      ElementStart, one for each value
    *       DictionaryKey record, one for each value
    *       Records within the element
    *      ElementEnd
    *     ElementEnd for the dictionary
    *
    * To do this, queue up the entire contents of the Deferable block and
    * re-arrange the records.
    *
    \***************************************************************************/

    private void ReadDeferableContentRecord()
    {
        _deferableContentBlockDepth = _nodeStack.Count;

        // The start of a block of deferable content has been reached.  Build
        // a key table that will be inserted into the Values as they are loaded.
        _deferableContentPosition = ReadDeferKeys();
    }

    /***************************************************************************\
    *
    * BamlReader.ReadDeferKeys
    *
    * Read the keys in a defered content section, and build a table that holds
    * these records.  These keys are automagically inserted into the outer level
    * value start element records to make it look like a x:Key attribute.
    * Return the baml stream position for the end of the key section to which
    * all key offsets are relative
    *
    \***************************************************************************/

    private long ReadDeferKeys()
    {
        // Keep reading records until we get one that is not processed
        long endOfDefKeys = -1;
        _deferKeys = new List<BamlKeyInfo>();
        while (!_haveUnprocessedRecord)
        {
            GetNextRecord();

            ProcessDeferKey();

            if (!_haveUnprocessedRecord) endOfDefKeys = _bamlRecordReader.StreamPosition;
        }

        return endOfDefKeys;
    }

    /***************************************************************************\
    *
    * BamlReader.ProcessDeferKey
    *
    * Read a single baml record.  If it is a defer key, add it to the table of
    * keys.  If we encounter something that is not a 'key', then set the
    *_haveUnprocessedRecord flag.
    *
    \***************************************************************************/

    private void ProcessDeferKey()
    {
        switch (_currentBamlRecord.RecordType)
        {
            // The following three records are internal to the BAMLReader and
            // are not exposed publicly.  They are used to update the map table
            // that maps ids to assemblies, types and attributes.
            case BamlRecordType.DefAttributeKeyString:
                if (_currentBamlRecord is BamlDefAttributeKeyStringRecord stringKeyRecord)
                {
                    BamlKeyInfo info;

                    // The "Shared"ness is stored in the BAML with the Key
                    // But at the XAML level it is a sibling attribute of the key.
                    info = CheckForSharedness();
                    if (null != info)
                        _deferKeys.Add(info);

                    // Get the value string from the string table, and cache it in the
                    // record.
                    stringKeyRecord.Value = MapTable.GetStringFromStringId(
                        stringKeyRecord.ValueId);

                    // Add information to the key list to indicate we have a x:Key
                    // attribute
                    info = new BamlKeyInfo
                    {
                        Value = stringKeyRecord.Value,
                        AssemblyName = string.Empty,
                        Prefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI],
                        XmlNamespace = XamlReaderHelper.DefinitionNamespaceURI,
                        ClrNamespace = string.Empty,
                        Name = XamlReaderHelper.DefinitionName
                    };
                    info.LocalName = info.Name;
                    info.RecordType = BamlRecordType.DefAttribute;
                    info.Offset = ((IBamlDictionaryKey)stringKeyRecord).ValuePosition;
                    _deferKeys.Add(info);
                }

                break;

            case BamlRecordType.DefAttributeKeyType:
                if (_currentBamlRecord is BamlDefAttributeKeyTypeRecord typeKeyRecord)
                {
                    // Translate the type information held in the baml record into
                    // the {x:Type prefix:Classname} format that would be used on
                    // a x:Key attribute.
                    var typeExtensionPrefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI];
                    string typeExtensionName;
                    if (typeExtensionPrefix != string.Empty)
                        typeExtensionName = $"{{{typeExtensionPrefix}:Type ";
                    else
                        typeExtensionName = "{Type ";
                    var typeInfo = MapTable.GetTypeInfoFromId(typeKeyRecord.TypeId);
                    var typeName = typeInfo.TypeFullName;
                    typeName = typeName[(typeName.LastIndexOf('.') + 1)..];
                    GetAssemblyAndPrefixAndXmlns(typeInfo, out var assemblyName, out var prefix, out var xmlNamespace);
                    if (prefix != string.Empty)
                        typeName = $"{typeExtensionName}{prefix}:{typeName}}}";
                    else
                        typeName = $"{typeExtensionName}{typeName}}}";

                    // Add information to the key list to indicate we have a x:Key
                    // attribute
                    BamlKeyInfo info = new()
                    {
                        Value = typeName,
                        AssemblyName = string.Empty,
                        Prefix = typeExtensionPrefix,
                        XmlNamespace = XamlReaderHelper.DefinitionNamespaceURI,
                        ClrNamespace = string.Empty,
                        Name = XamlReaderHelper.DefinitionName
                    };
                    info.LocalName = info.Name;
                    info.RecordType = BamlRecordType.DefAttribute;
                    info.Offset = ((IBamlDictionaryKey)typeKeyRecord).ValuePosition;
                    _deferKeys.Add(info);
                }

                break;

            case BamlRecordType.KeyElementStart:
            {
                BamlKeyInfo info;

                // The "Shared"ness is stored in the BAML with the Key
                // But at the XAML level it is a sibling attribute of the key.
                info = CheckForSharedness();
                if (null != info)
                    _deferKeys.Add(info);

                // Process the subtree that is stored as part of a key tree and
                // translate this back into a compact MarkupExtension string.
                // Add information to the key list to indicate we have a x:Key
                // with a MarkupExtension
                info = ProcessKeyTree();
                _deferKeys.Add(info);
            }
                break;

            case BamlRecordType.StaticResourceStart:
            case BamlRecordType.OptimizedStaticResource:
            {
                // Process the subtree stored as part of a StaticResource
                List<BamlRecord> srRecords = new();

                // This is for the start record
                _currentBamlRecord.Pin();
                srRecords.Add(_currentBamlRecord);

                // Note that BamlOptmizedStaticResourceRecord is a singleton record
                if (_currentBamlRecord.RecordType == BamlRecordType.StaticResourceStart)
                    // Process the subtree that is stored as part of this static resource
                    ProcessStaticResourceTree(srRecords);

                // Add the current StaticResource record to the list of StaticResources held per key
                var keyInfo = _deferKeys[^1];
                keyInfo.StaticResources.Add(srRecords);
            }
                break;

            // Any other record types are not processed here
            default:
                _haveUnprocessedRecord = true;
                break;
        }
    }

    private BamlKeyInfo CheckForSharedness()
    {
        var dictKey = (IBamlDictionaryKey)_currentBamlRecord;
        Debug.Assert(dictKey != null, "Bad Key record");
        if (!dictKey.SharedSet)
            return null;

        BamlKeyInfo info = new()
        {
            Value = dictKey.Shared.ToString(),
            AssemblyName = string.Empty,
            Prefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI],
            XmlNamespace = XamlReaderHelper.DefinitionNamespaceURI,
            ClrNamespace = string.Empty,
            Name = XamlReaderHelper.DefinitionShared
        };
        info.LocalName = info.Name;
        info.RecordType = BamlRecordType.DefAttribute;
        info.Offset = dictKey.ValuePosition;

        return info;
    }

    /***************************************************************************\
    *
    * BamlReader.ProcessKeyTree
    *
    * Read a tree of baml records that make up a dictionary key and translate them
    * back in the compact syntax representation of a MarkupExtension section.
    * When we encounter KeyElementEnd record, then stop.
    *
    \***************************************************************************/

    private BamlKeyInfo ProcessKeyTree()
    {
        var keyStartRecord = _currentBamlRecord as BamlKeyElementStartRecord;
        Debug.Assert(keyStartRecord != null, "Bad Key Element Start record");

        // Translate the type information held in the baml record into
        // the "{prefix:Classname " format that would be used on
        // a x:Key attribute.
        var typeInfo = MapTable.GetTypeInfoFromId(keyStartRecord.TypeId);
        var markupString = typeInfo.TypeFullName;
        markupString = markupString[(markupString.LastIndexOf('.') + 1)..];
        GetAssemblyAndPrefixAndXmlns(typeInfo, out var assemblyName, out var prefix, out var xmlNamespace);
        if (prefix != string.Empty)
            markupString = $"{{{prefix}:{markupString} ";
        else
            markupString = $"{{{markupString} ";

        var notDone = true;
        BamlNodeInfo nodeInfo;

        // Keep track of whether we have written a property or not at a given nesting
        // level so that we know when to add commas between properties.  Also keep
        // track of when we have entered a constructor parameter section and when
        // we have written out the first parameter to handle adding commas between
        // constructor parameters.
        Stack<bool> readProperty = new();
        Stack<bool> readConstructor = new();
        Stack<bool> readFirstConstructor = new();
        readProperty.Push(false); // Property has not yet been read
        readConstructor.Push(false); // Constructor section has not been read
        readFirstConstructor.Push(false); // First constructor parameter has not been read

        while (notDone)
        {
            // Read the next record.  Some of the processing below reads ahead one
            // record and sets _haveUnprocessedRecord to true, in which case we
            // don't want to read another one.
            if (!_haveUnprocessedRecord)
                GetNextRecord();
            else
                _haveUnprocessedRecord = false;

            switch (_currentBamlRecord.RecordType)
            {
                // The following five records are internal to the BAMLReader and
                // are not exposed publicly.  They are used to update the map table
                // that maps ids to assemblies, types and attributes.
                case BamlRecordType.AssemblyInfo:
                    ReadAssemblyInfoRecord();
                    break;

                case BamlRecordType.TypeInfo:
                case BamlRecordType.TypeSerializerInfo:
                    MapTable.LoadTypeInfoRecord((BamlTypeInfoRecord)_currentBamlRecord);
                    break;

                case BamlRecordType.AttributeInfo:
                    MapTable.LoadAttributeInfoRecord((BamlAttributeInfoRecord)_currentBamlRecord);
                    break;

                case BamlRecordType.StringInfo:
                    MapTable.LoadStringInfoRecord((BamlStringInfoRecord)_currentBamlRecord);
                    break;


                case BamlRecordType.PropertyComplexStart:
                    ReadPropertyComplexStartRecord();
                    nodeInfo = _nodeStack.Pop();
                    if (readProperty.Pop()) markupString += ", ";
                    markupString += $"{nodeInfo.LocalName}=";
                    readProperty.Push(true);
                    break;

                case BamlRecordType.PropertyComplexEnd:
                    break;

                case BamlRecordType.Text:
                case BamlRecordType.TextWithId:

                    var textWithIdRecord = _currentBamlRecord as BamlTextWithIdRecord;
                    // Get the value string from the string table, and cache it in the
                    // record.
                    textWithIdRecord?.Value = MapTable.GetStringFromStringId(
                        textWithIdRecord.ValueId);

                    // If the text contains '{' or '}' then we have to escape these
                    // so that it won't be interpreted as a MarkupExtension
                    var escapedString = EscapeString(((BamlTextRecord)_currentBamlRecord).Value);
                    if (readFirstConstructor.Peek()) markupString += ", ";
                    markupString += escapedString;
                    if (readConstructor.Peek())
                    {
                        readFirstConstructor.Pop();
                        readFirstConstructor.Push(true);
                    }

                    break;

                case BamlRecordType.ElementStart:
                    // Process commas between constructor parameters
                    if (readFirstConstructor.Peek()) markupString += ", ";
                    if (readConstructor.Peek())
                    {
                        readFirstConstructor.Pop();
                        readFirstConstructor.Push(true);
                    }

                    // Setup for the next level
                    readProperty.Push(false);
                    readConstructor.Push(false);
                    readFirstConstructor.Push(false);
                    // Write element type. Translate the type information held in the
                    // baml record into the "prefix:Classname" format
                    var elementStartRecord = _currentBamlRecord as BamlElementStartRecord;
                    var elementTypeInfo = MapTable.GetTypeInfoFromId(elementStartRecord.TypeId);
                    var typename = elementTypeInfo.TypeFullName;
                    typename = typename[(typename.LastIndexOf('.') + 1)..];
                    GetAssemblyAndPrefixAndXmlns(elementTypeInfo, out assemblyName, out prefix, out xmlNamespace);
                    if (prefix != string.Empty)
                        markupString += $"{{{prefix}:{typename} ";
                    else
                        markupString = $"{{{typename} ";
                    break;

                case BamlRecordType.ElementEnd:
                    readProperty.Pop();
                    readConstructor.Pop();
                    readFirstConstructor.Pop();
                    markupString += "}";
                    break;

                case BamlRecordType.ConstructorParametersStart:
                    readConstructor.Pop();
                    readConstructor.Push(true);
                    break;

                case BamlRecordType.ConstructorParametersEnd:
                    readConstructor.Pop();
                    readConstructor.Push(false);
                    readFirstConstructor.Pop();
                    readFirstConstructor.Push(false);
                    break;

                case BamlRecordType.ConstructorParameterType:
                    // Process commas between constructor parameters
                    if (readFirstConstructor.Peek()) markupString += ", ";
                    if (readConstructor.Peek())
                    {
                        readFirstConstructor.Pop();
                        readFirstConstructor.Push(true);
                    }

                    var constTypeRecord = _currentBamlRecord as BamlConstructorParameterTypeRecord;
                    markupString += GetTypeValueString(constTypeRecord.TypeId);
                    break;

                case BamlRecordType.Property:
                case BamlRecordType.PropertyWithConverter:
                {
                    var value = ((BamlPropertyRecord)_currentBamlRecord).Value;
                    var propertyInfo = ReadPropertyRecordCore(value);
                    if (readProperty.Pop()) markupString += ", ";
                    markupString += $"{propertyInfo.LocalName}={propertyInfo.Value}";
                    readProperty.Push(true);
                }
                    break;

                case BamlRecordType.PropertyCustom:
                {
                    var propertyInfo = GetPropertyCustomRecordInfo();
                    if (readProperty.Pop()) markupString += ", ";
                    markupString += $"{propertyInfo.LocalName}={propertyInfo.Value}";
                    readProperty.Push(true);
                }
                    break;

                case BamlRecordType.PropertyStringReference:
                {
                    var value = MapTable.GetStringFromStringId(((BamlPropertyStringReferenceRecord)_currentBamlRecord)
                        .StringId);
                    var propertyInfo = ReadPropertyRecordCore(value);
                    if (readProperty.Pop()) markupString += ", ";
                    markupString += $"{propertyInfo.LocalName}={propertyInfo.Value}";
                    readProperty.Push(true);
                }
                    break;

                case BamlRecordType.PropertyTypeReference:
                {
                    var value = GetTypeValueString(((BamlPropertyTypeReferenceRecord)_currentBamlRecord).TypeId);
                    var attributeName = MapTable.GetAttributeNameFromId(
                        ((BamlPropertyTypeReferenceRecord)_currentBamlRecord).AttributeId);
                    if (readProperty.Pop()) markupString += ", ";
                    markupString += $"{attributeName}={value}";
                    readProperty.Push(true);
                }
                    break;

                case BamlRecordType.PropertyWithExtension:
                {
                    var value = GetExtensionValueString((BamlPropertyWithExtensionRecord)_currentBamlRecord);
                    var attributeName = MapTable.GetAttributeNameFromId(
                        ((BamlPropertyWithExtensionRecord)_currentBamlRecord).AttributeId);
                    if (readProperty.Pop()) markupString += ", ";
                    markupString += $"{attributeName}={value}";
                    readProperty.Push(true);
                }
                    break;

                case BamlRecordType.KeyElementEnd:
                    markupString += "}";
                    notDone = false;
                    _haveUnprocessedRecord = false;
                    break;

                default:
                    // Can't have any other type of record at this point.
                    throw new InvalidOperationException(SR.Format(SR.ParserUnknownBaml,
                        ((int)_currentBamlRecord.RecordType).ToString(CultureInfo.CurrentCulture)));
            }
        }

        // At this point the markup string representing the MarkupExtension should
        // be complete, so set this as the value for this key.
        BamlKeyInfo info = new()
        {
            Value = markupString,
            AssemblyName = string.Empty,
            Prefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI],
            XmlNamespace = XamlReaderHelper.DefinitionNamespaceURI,
            ClrNamespace = string.Empty,
            Name = XamlReaderHelper.DefinitionName
        };
        info.LocalName = info.Name;
        info.RecordType = BamlRecordType.DefAttribute;
        info.Offset = ((IBamlDictionaryKey)keyStartRecord).ValuePosition;

        return info;
    }

    private void ProcessStaticResourceTree(List<BamlRecord> srRecords)
    {
        var notDone = true;
        while (notDone)
        {
            // We may already have a record that was previously read in but not
            // processed.  This occurs when we've looped through all the properties
            // on an element and have encountered a non-property record to stop
            // the loop.  In that case don't read another record and just process
            // the one we have.
            if (_haveUnprocessedRecord)
                _haveUnprocessedRecord = false;
            else
                GetNextRecord();

            // Remember the BamlRecords beloning to this StaticResource
            _currentBamlRecord.Pin();
            srRecords.Add(_currentBamlRecord);

            if (_currentBamlRecord.RecordType == BamlRecordType.StaticResourceEnd) notDone = false;
        }
    }

    private void ReadStaticResourceId()
    {
        var bamlRecord = (BamlStaticResourceIdRecord)_currentBamlRecord;
        _currentStaticResourceRecords = _currentKeyInfo.StaticResources[bamlRecord.StaticResourceId];
        _currentStaticResourceRecordIndex = 0;
    }

    /***************************************************************************\
    *
    * BamlReader.EscapeString
    *
    * Check for '{' and '}' and escape any that are found in the passed value.
    * Don't create a new string unless you have to.
    *
    \***************************************************************************/

    private string EscapeString(string value)
    {
        StringBuilder builder = null;
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] is '{' or '}')
            {
                if (builder == null)
                {
                    builder = new StringBuilder(value.Length + 2);
                    builder.Append(value, 0, i);
                }

                builder.Append('\\');
            }

            builder?.Append(value[i]);
        }

        if (builder == null) return value;

        return builder.ToString();
    }

    /***************************************************************************\
    *
    * BamlReader.ReadRoutedEventRecord
    *
    * Read a routed event record.  These are currently not stored in the
    * BAML stream, but are handled by code generated by the compiler.
    *
    \***************************************************************************/

    private void ReadRoutedEventRecord()
    {
        throw new InvalidOperationException(SR.Format(SR.ParserBamlEvent, string.Empty));
    }

    /***************************************************************************\
    *
    * BamlReader.ReadClrEventRecord
    *
    * Read a clr event record.  These are currently not stored in the
    * BAML stream, but are handled by code generated by the compiler.
    *
    \***************************************************************************/

    private void ReadClrEventRecord()
    {
        throw new InvalidOperationException(SR.Format(SR.ParserBamlEvent, string.Empty));
    }

    /***************************************************************************\
    *
    * BamlReader.ReadDocumentStartRecord
    *
    * Read the start of the document record.  This should contain some
    * version information.
    *
    \***************************************************************************/

    private void ReadDocumentStartRecord()
    {
        ClearProperties();
        NodeTypeInternal = BamlNodeType.StartDocument;

        var documentStartRecord = (BamlDocumentStartRecord)_currentBamlRecord;
        _parserContext.IsDebugBamlStream = documentStartRecord.DebugBaml;

        // Push information on the node stack to indicate we have a start document
        BamlNodeInfo nodeInfo = new()
        {
            RecordType = BamlRecordType.DocumentStart
        };
        _nodeStack.Push(nodeInfo);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadDocumentEndRecord
    *
    * Read the end of the document record.  This is used to flag that the end
    * of the file has been reached.
    *
    \***************************************************************************/

    private void ReadDocumentEndRecord()
    {
        // Pop information off the node stack to ensure we have matched all the
        // start and end nodes and have nothing left but the start document node.
        var nodeInfo = _nodeStack.Pop();
        if (nodeInfo.RecordType != BamlRecordType.DocumentStart)
            throw new InvalidOperationException(SR.Format(SR.BamlScopeError,
                nodeInfo.RecordType.ToString(),
                "DocumentEnd"));

        ClearProperties();
        NodeTypeInternal = BamlNodeType.EndDocument;
    }

    private void ReadAssemblyInfoRecord()
    {
        var asmRecord = (BamlAssemblyInfoRecord)_currentBamlRecord;
        MapTable.LoadAssemblyInfoRecord(asmRecord);

        var asm = Assembly.Load(asmRecord.AssemblyFullName);
        foreach (XmlnsDefinitionAttribute xmlnsDef in asm.GetCustomAttributes(typeof(XmlnsDefinitionAttribute), true))
            SetXmlNamespace(xmlnsDef.ClrNamespace, asm.FullName, xmlnsDef.XmlNamespace);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPIMappingRecord
    *
    * Read the clr to xml namespace to assembly mapping record.  The contents
    * of this record are represented as three properties, one each for
    * XmlNamespace, ClrNamespace and Assembly Name.
    *
    \***************************************************************************/

    private void ReadPIMappingRecord()
    {
        var piMappingRecord = (BamlPIMappingRecord)_currentBamlRecord;
        var assemblyInfo = MapTable.GetAssemblyInfoFromId(
            piMappingRecord.AssemblyId);
        if (assemblyInfo == null) throw new InvalidOperationException(SR.ParserMapPIMissingAssembly);

        // If this mapping has not already been set up, then set it now
        if (!_parserContext.XamlTypeMapper.PITable.Contains(piMappingRecord.XmlNamespace))
            // Add information to the MappingPI hashtable and the reverse lookup
            // hashtable.
            _parserContext.XamlTypeMapper.AddMappingProcessingInstruction(piMappingRecord.XmlNamespace,
                piMappingRecord.ClrNamespace,
                assemblyInfo.AssemblyFullName);

        ClearProperties();
        NodeTypeInternal = BamlNodeType.PIMapping;
        Name = "Mapping";
        LocalName = Name;
        _ownerTypeName = string.Empty;

        // Set the xml namespace, clr namespace and assembly properties as defined
        // in the mapping PI.
        _xmlNamespace = piMappingRecord.XmlNamespace;
        ClrNamespace = piMappingRecord.ClrNamespace;
        _assemblyName = assemblyInfo.AssemblyFullName;

        Value = string.Create(null, stackalloc char[100],
            $"XmlNamespace=\"{_xmlNamespace}\" ClrNamespace=\"{ClrNamespace}\" Assembly=\"{_assemblyName}\"");
    }

    /***************************************************************************\
    *
    * BamlReader.ReadLiteralContentRecord
    *
    * Read literal content record, which is the responsibility of the current
    * element to parse.
    *
    \***************************************************************************/

    private void ReadLiteralContentRecord()
    {
        ClearProperties();

        var bamlRecord = (BamlLiteralContentRecord)_currentBamlRecord;
        NodeTypeInternal = BamlNodeType.LiteralContent;
        Value = bamlRecord.Value;
    }

    private void ReadConnectionIdRecord()
    {
        var bamlRecord = (BamlConnectionIdRecord)_currentBamlRecord;
        AddToPropertyInfoCollection(bamlRecord.ConnectionId);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadElementStartRecord
    *
    * Read the start of an element.  This is either a CLR or DependencyObject
    * that is part of an object tree.
    *
    \***************************************************************************/

    private void ReadElementStartRecord()
    {
        ClearProperties();
        _propertyDP = null;
        _parserContext.PushScope();
        _prefixDictionary.PushScope();

        var bamlRecord = (BamlElementStartRecord)_currentBamlRecord;
        var typeInfo = MapTable.GetTypeInfoFromId(bamlRecord.TypeId);

        NodeTypeInternal = BamlNodeType.StartElement;
        Name = typeInfo.TypeFullName;
        LocalName = Name[(Name.LastIndexOf('.') + 1)..];
        _ownerTypeName = string.Empty;
        ClrNamespace = typeInfo.ClrNamespace;
        GetAssemblyAndPrefixAndXmlns(typeInfo, out _assemblyName, out _prefix, out _xmlNamespace);

        // Push information on the node stack to indicate we have a start element
        BamlNodeInfo nodeInfo = new()
        {
            Name = Name,
            LocalName = LocalName,
            AssemblyName = _assemblyName,
            Prefix = _prefix,
            ClrNamespace = ClrNamespace,
            XmlNamespace = _xmlNamespace,
            RecordType = BamlRecordType.ElementStart
        };

        CreateUsingTypeConverter = bamlRecord.CreateUsingTypeConverter;
        IsInjected = bamlRecord.IsInjected;

        // If we are in a deferable block, then see if this is a top level element for
        // that block that matches an offset in the list of defered dictionary keys.  If
        // so, then insert a x:Key="keystring" to make this appear like a normal
        // dictionary.
        if (_deferableContentBlockDepth == _nodeStack.Count)
        {
            // Calculate the offset for the start of the current element record in
            // the baml stream.
            var offset = (int)(_bamlRecordReader.StreamPosition - _deferableContentPosition);

            // Subtract off the size of the current Record.
            offset -= bamlRecord.RecordSize + BamlRecord.RecordTypeFieldLength;

            // If there is a debug extension record then subtract that off also.
            if (BamlRecordHelper.HasDebugExtensionRecord(_parserContext.IsDebugBamlStream, bamlRecord))
            {
                var bamlDebugRecord = bamlRecord.Next;
                offset -= bamlDebugRecord.RecordSize + BamlRecord.RecordTypeFieldLength;
            }

            InsertDeferedKey(offset);
        }

        _nodeStack.Push(nodeInfo);

        // Read the properties that may be part of the start tag of this element
        ReadProperties();
    }

    /***************************************************************************\
    *
    * BamlReader.ReadElementEndRecord
    *
    * Read the end of an element.  This is either a CLR or DependencyObject
    * that is part of an object tree.
    *
    \***************************************************************************/

    private void ReadElementEndRecord()
    {
        // If we are processing a deferable content block and we've reached the
        // end record for the deferable element, then pop off the deferable content
        // start record that is on the stack.
        if (_deferableContentBlockDepth == _nodeStack.Count)
        {
            _deferableContentBlockDepth = -1;
            _deferableContentPosition = -1;
        }

        // Pop information off the node stack that tells us what element this
        // is the end of.  Check to make sure the record on the stack is for a
        // start element.
        var nodeInfo = _nodeStack.Pop();
        if (nodeInfo.RecordType != BamlRecordType.ElementStart)
            throw new InvalidOperationException(SR.Format(SR.BamlScopeError,
                _currentBamlRecord.RecordType.ToString(),
                BamlRecordType.ElementEnd.ToString()));

        ClearProperties();
        NodeTypeInternal = BamlNodeType.EndElement;
        Name = nodeInfo.Name;
        LocalName = nodeInfo.LocalName;
        _ownerTypeName = string.Empty;
        _assemblyName = nodeInfo.AssemblyName;
        _prefix = nodeInfo.Prefix;
        _xmlNamespace = nodeInfo.XmlNamespace;
        ClrNamespace = nodeInfo.ClrNamespace;
        _parserContext.PopScope();
        _prefixDictionary.PopScope();

        // read properties, if any, after this end tag.
        ReadProperties();
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPropertyComplexStartRecord
    *
    * Read the start of a complex property.  This can be any type of complex
    * property, including arrays, ILists, IDictionaries, Clr properties or
    * dependency properties.
    *
    \***************************************************************************/

    private void ReadPropertyComplexStartRecord()
    {
        ClearProperties();
        _parserContext.PushScope();
        _prefixDictionary.PushScope();

        BamlNodeInfo nodeInfo = new();

        SetCommonPropertyInfo(nodeInfo,
            ((BamlPropertyComplexStartRecord)_currentBamlRecord).AttributeId);

        // Set instance variables to node info extracted from record.
        NodeTypeInternal = BamlNodeType.StartComplexProperty;
        LocalName = nodeInfo.LocalName;
        var index = nodeInfo.Name.LastIndexOf('.');
        if (index > 0)
            _ownerTypeName = nodeInfo.Name[..index];
        else
            // Eg. xmlns property
            _ownerTypeName = string.Empty;
        Name = nodeInfo.Name;
        ClrNamespace = nodeInfo.ClrNamespace;
        _assemblyName = nodeInfo.AssemblyName;
        _prefix = nodeInfo.Prefix;
        _xmlNamespace = nodeInfo.XmlNamespace;
        nodeInfo.RecordType = _currentBamlRecord.RecordType;


        _nodeStack.Push(nodeInfo);

        // Read the properties that may be part of the start tag
        ReadProperties();
    }

    /***************************************************************************\
    *
    * BamlReader.ReadPropertyComplexEndRecord
    *
    * Read the end of a complex property.  This can be any type of complex
    * property, including arrays, ILists, IDictionaries, Clr properties or
    * dependency properties.
    *
    \***************************************************************************/

    private void ReadPropertyComplexEndRecord()
    {
        // Pop information off the node info stack that tells us what the starting
        // record was for this ending record.  Check to make sure it is the
        // correct type.  If not, throw an exception.
        var nodeInfo = _nodeStack.Pop();
        var expectedType = nodeInfo.RecordType switch
        {
            BamlRecordType.PropertyComplexStart => BamlRecordType.PropertyComplexEnd,
            BamlRecordType.PropertyArrayStart => BamlRecordType.PropertyArrayEnd,
            BamlRecordType.PropertyIListStart => BamlRecordType.PropertyIListEnd,
            BamlRecordType.PropertyIDictionaryStart => BamlRecordType.PropertyIDictionaryEnd,
            _ => BamlRecordType.Unknown
        };
        if (_currentBamlRecord.RecordType != expectedType)
            throw new InvalidOperationException(SR.Format(SR.BamlScopeError,
                _currentBamlRecord.RecordType.ToString(),
                expectedType.ToString()));

        ClearProperties();
        NodeTypeInternal = BamlNodeType.EndComplexProperty;
        Name = nodeInfo.Name;
        LocalName = nodeInfo.LocalName;
        var index = nodeInfo.Name.LastIndexOf('.');
        if (index > 0)
            _ownerTypeName = nodeInfo.Name[..index];
        else
            // Eg. xmlns property
            _ownerTypeName = string.Empty;
        _assemblyName = nodeInfo.AssemblyName;
        _prefix = nodeInfo.Prefix;
        _xmlNamespace = nodeInfo.XmlNamespace;
        ClrNamespace = nodeInfo.ClrNamespace;
        _parserContext.PopScope();
        _prefixDictionary.PopScope();

        ReadProperties();
    }

    /***************************************************************************\
    *
    * BamlReader.ReadTextRecord
    *
    * Read record containing text content that goes between the start and end
    * tags of an object.
    *
    \***************************************************************************/

    private void ReadTextRecord()
    {
        ClearProperties();

        var textWithIdRecord = _currentBamlRecord as BamlTextWithIdRecord;
        // Get the value string from the string table, and cache it in the
        // record.
        textWithIdRecord?.Value = MapTable.GetStringFromStringId(
            textWithIdRecord.ValueId);

        if (_currentBamlRecord is BamlTextWithConverterRecord textWithConverter)
        {
            var converterTypeId = textWithConverter.ConverterTypeId;
            var converter = MapTable.GetTypeFromId(converterTypeId);
            TypeConverterAssemblyName = converter.Assembly.FullName;
            TypeConverterName = converter.FullName;
        }

        NodeTypeInternal = BamlNodeType.Text;
        _prefix = string.Empty;
        Value = ((BamlTextRecord)_currentBamlRecord).Value;
    }

    /***************************************************************************\
    *
    * BamlReader.ReadConstructorStart
    *
    * Read a <x:ConstructorParameters   ...   > start tag, which indicates that
    * the following objects are to be used as constructor parameters.
    *
    \***************************************************************************/

    private void ReadConstructorStart()
    {
        ClearProperties();

        NodeTypeInternal = BamlNodeType.StartConstructor;

        // Push information on the node stack to indicate we have a start array
        BamlNodeInfo nodeInfo = new()
        {
            RecordType = BamlRecordType.ConstructorParametersStart
        };

        _nodeStack.Push(nodeInfo);
    }

    /***************************************************************************\
    *
    * BamlReader.ReadConstructorEnd
    *
    * Read a <\x:ConstructorParameters   ...   > end tag, which indicates that
    * the previous objects are to be used as constructor parameters.
    *
    \***************************************************************************/

    private void ReadConstructorEnd()
    {
        ClearProperties();

        NodeTypeInternal = BamlNodeType.EndConstructor;

        // Pop information off the node stack that tells us what element this
        // is the end of.  Check to make sure the record on the stack is for a
        // start element.
        var nodeInfo = _nodeStack.Pop();
        if (nodeInfo.RecordType != BamlRecordType.ConstructorParametersStart)
            throw new InvalidOperationException(SR.Format(SR.BamlScopeError,
                _currentBamlRecord.RecordType.ToString(),
                BamlRecordType.ConstructorParametersEnd.ToString()));

        // read properties, if any, after this end tag.
        ReadProperties();
    }

    /***************************************************************************\
    *
    * BamlReader.InsertDeferedKey
    *
    * Search the _deferedKeys list for a dictionary key that has the same offset
    * as the current baml stream position.  If one is found, generate a
    * def attribute record to simulate a dictionary key.
    *
    \***************************************************************************/

    private void InsertDeferedKey(int valueOffset)
    {
        if (_deferKeys == null) return;

        var keyInfo = _deferKeys[0];
        while (keyInfo.Offset == valueOffset)
        {
            // Remember the _currentKeyInfo so that we can use it to resolve StaticResourceId
            // records that may occur within the corresponding value.
            _currentKeyInfo = keyInfo;

            BamlPropertyInfo info = new()
            {
                Value = keyInfo.Value,
                AssemblyName = string.Empty,
                Prefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI],
                XmlNamespace = XamlReaderHelper.DefinitionNamespaceURI,
                ClrNamespace = string.Empty,
                Name = keyInfo.Name
            };
            info.LocalName = info.Name;
            info.RecordType = BamlRecordType.DefAttribute;

            AddToPropertyInfoCollection(info);

            // We no longer need this key record, so remove it to make subsequent
            // searches faster.
            _deferKeys.RemoveAt(0);

            if (_deferKeys.Count > 0)
                keyInfo = _deferKeys[0];
            else
                return;
        }
    }

    /***************************************************************************\
    *
    * BamlReader.ClearProperties
    *
    * Clear properties that are likely to change as different baml records
    * are read in.
    *
    \***************************************************************************/

    private void ClearProperties()
    {
        Value = string.Empty;
        _prefix = string.Empty;
        Name = string.Empty;
        LocalName = string.Empty;
        _ownerTypeName = string.Empty;
        _assemblyName = string.Empty;
        _xmlNamespace = string.Empty;
        ClrNamespace = string.Empty;
        ConnectionId = 0;
        _contentPropertyName = string.Empty;
        AttributeUsage = BamlAttributeUsage.Default;
        TypeConverterAssemblyName = string.Empty;
        TypeConverterName = string.Empty;
        _properties.Clear();
    }

    /***************************************************************************\
    *
    * BamlReader.SetCommonPropertyInfo
    *
    * Get information that is common to all types of property records and
    * fill in the passed node info record with this information.
    * Return the attribute info found.
    *
    \***************************************************************************/

    private BamlAttributeInfoRecord SetCommonPropertyInfo(
        BamlNodeInfo nodeInfo,
        short attrId)
    {
        var attrInfo = MapTable.GetAttributeInfoFromId(attrId);
        var typeInfo = MapTable.GetTypeInfoFromId(attrInfo.OwnerTypeId);

        // Fill node info record with this data.
        nodeInfo.LocalName = attrInfo.Name;
        nodeInfo.Name = $"{typeInfo.TypeFullName}.{nodeInfo.LocalName}";
        GetAssemblyAndPrefixAndXmlns(typeInfo, out var assembly, out var prefix, out var namespaceUri);
        nodeInfo.AssemblyName = assembly;
        nodeInfo.Prefix = prefix;
        nodeInfo.XmlNamespace = namespaceUri;
        nodeInfo.ClrNamespace = typeInfo.ClrNamespace;
        nodeInfo.AttributeUsage = attrInfo.AttributeUsage;

        return attrInfo;
    }

    private string GetTemplateBindingExtensionValueString(short memberId)
    {
        var valueString = string.Empty;
        string valuePrefix = null;
        string typeName = null;
        string propName = null;

        if (memberId < 0)
        {
            memberId = (short)-memberId;
            DependencyProperty dp = null;
            if (memberId < (short)KnownProperties.MaxDependencyProperty)
            {
                var knownId = (KnownProperties)memberId;
                {
                    dp = KnownTypes.GetKnownDependencyPropertyFromId(knownId);
                }
            }

            if (dp == null) throw new InvalidOperationException(SR.BamlBadExtensionValue);

            typeName = dp.OwnerType.Name;
            propName = dp.Name;

            object prefixObject = _prefixDictionary[XamlReaderHelper.DefaultNamespaceURI];
            valuePrefix = prefixObject == null ? string.Empty : (string)prefixObject;
        }
        else
        {
            var attrInfo = MapTable.GetAttributeInfoFromId(memberId);
            var valueTypeInfo = MapTable.GetTypeInfoFromId(attrInfo.OwnerTypeId);
            GetAssemblyAndPrefixAndXmlns(valueTypeInfo, out var valueAssemblyName, out valuePrefix,
                out var valueXmlNamespace);
            typeName = valueTypeInfo.TypeFullName;
            typeName = typeName[(typeName.LastIndexOf('.') + 1)..];
            propName = attrInfo.Name;
        }

        if (valuePrefix == string.Empty)
            valueString += typeName;
        else
            valueString += $"{valuePrefix}:{typeName}";

        valueString += $".{propName}}}";
        return valueString;
    }

    private string GetStaticExtensionValueString(short memberId)
    {
        var valueString = string.Empty;
        string valuePrefix = null;
        string typeName = null;
        string propName = null;
        var extensionPrefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI];

        if (extensionPrefix != string.Empty)
            valueString = $"{{{extensionPrefix}:Static ";
        else
            valueString = "{Static ";

        if (memberId < 0)
        {
            memberId = (short)-memberId;

            // this is a known StaticExtension param.
            // if keyId is more than the range it is the actual resource,
            // else it is the key.

            memberId = SystemResourceKey.GetSystemResourceKeyIdFromBamlId(memberId, out var isKey);

            var keyId = (SystemResourceKeyID)memberId;
            if (Enum.IsDefined(keyId))
            {
                typeName = SystemKeyConverter.GetSystemClassName(keyId);

                if (isKey)
                    propName = SystemKeyConverter.GetSystemKeyName(keyId);
                else
                    propName = SystemKeyConverter.GetSystemPropertyName(keyId);
            }
            else
            {
                throw new InvalidOperationException(SR.BamlBadExtensionValue);
            }

            object prefixObject = _prefixDictionary[XamlReaderHelper.DefaultNamespaceURI];
            valuePrefix = prefixObject == null ? string.Empty : (string)prefixObject;
        }
        else
        {
            var attrInfo = MapTable.GetAttributeInfoFromId(memberId);
            var valueTypeInfo = MapTable.GetTypeInfoFromId(attrInfo.OwnerTypeId);
            GetAssemblyAndPrefixAndXmlns(valueTypeInfo, out var valueAssemblyName, out valuePrefix,
                out var valueXmlNamespace);
            typeName = valueTypeInfo.TypeFullName;
            typeName = typeName[(typeName.LastIndexOf('.') + 1)..];
            propName = attrInfo.Name;
        }

        if (valuePrefix == string.Empty)
            valueString += typeName;
        else
            valueString += $"{valuePrefix}:{typeName}";

        valueString += $".{propName}}}";
        return valueString;
    }

    private string GetExtensionPrefixString(string extensionName)
    {
        var valueString = string.Empty;
        var extensionPrefix = _prefixDictionary[XamlReaderHelper.DefaultNamespaceURI];

        if (!string.IsNullOrEmpty(extensionPrefix))
            valueString = $"{{{extensionPrefix}:{extensionName} ";
        else
            valueString = $"{{{extensionName} ";

        return valueString;
    }

    private string GetInnerExtensionValueString(IOptimizedMarkupExtension optimizedMarkupExtensionRecord)
    {
        var valueString = string.Empty;
        var memberId = optimizedMarkupExtensionRecord.ValueId;

        if (optimizedMarkupExtensionRecord.IsValueTypeExtension)
            valueString = GetTypeValueString(memberId);
        else if (optimizedMarkupExtensionRecord.IsValueStaticExtension)
            valueString = GetStaticExtensionValueString(memberId);
        else
            valueString = MapTable.GetStringFromStringId(memberId);

        return $"{valueString}}}";
    }

    private string GetExtensionValueString(IOptimizedMarkupExtension optimizedMarkupExtensionRecord)
    {
        var valueString = string.Empty;
        var memberId = optimizedMarkupExtensionRecord.ValueId;
        var extensionId = optimizedMarkupExtensionRecord.ExtensionTypeId;

        switch (extensionId)
        {
            case (short)KnownElements.StaticExtension:
                valueString = GetStaticExtensionValueString(memberId);
                break;

            case (short)KnownElements.TemplateBindingExtension:
                valueString = GetExtensionPrefixString("TemplateBinding");
                valueString += GetTemplateBindingExtensionValueString(memberId);
                break;

            case (short)KnownElements.DynamicResourceExtension:
                valueString = GetExtensionPrefixString("DynamicResource");
                valueString += GetInnerExtensionValueString(optimizedMarkupExtensionRecord);
                break;

            case (short)KnownElements.StaticResourceExtension:
                valueString = GetExtensionPrefixString("StaticResource");
                valueString += GetInnerExtensionValueString(optimizedMarkupExtensionRecord);
                break;
        }

        return valueString;
    }

    /***************************************************************************\
    *
    * BamlReader.GetTypeValueString
    *
    * Construct a MarkupExtension that represents the type given its ID in the
    * BamlMapTable.
    *
    \***************************************************************************/

    private string GetTypeValueString(short typeId)
    {
        var typeExtensionPrefix = _prefixDictionary[XamlReaderHelper.DefinitionNamespaceURI];
        string valueString;
        if (typeExtensionPrefix != string.Empty)
            valueString = $"{{{typeExtensionPrefix}:Type ";
        else
            valueString = "{Type ";

        var valueTypeInfo = MapTable.GetTypeInfoFromId(typeId);
        GetAssemblyAndPrefixAndXmlns(valueTypeInfo, out var valueAssemblyName, out var valuePrefix,
            out var valueXmlNamespace);
        var typeName = valueTypeInfo.TypeFullName;
        typeName = typeName[(typeName.LastIndexOf('.') + 1)..];
        if (valuePrefix == string.Empty)
            valueString += typeName;
        else
            valueString += $"{valuePrefix}:{typeName}";
        valueString += "}";

        return valueString;
    }

    /***************************************************************************\
    *
    * BamlReader.GetAssemblyAndPrefixAndXmlns
    *
    * Get a namespace prefix and the associated Xml namespace for a given type.
    * If none, return empty strings.
    *
    \***************************************************************************/

    private void GetAssemblyAndPrefixAndXmlns(
        BamlTypeInfoRecord typeInfo,
        out string assemblyFullName,
        out string prefix,
        out string xmlns)
    {
        // If the typeInfo indicates the type is NOT a core Avalon type, then the
        // assembly should be in the Assembly table of the BamlMapTable.  Otherwise
        // we have to get the Assembly information from the actual type.
        if (typeInfo.AssemblyId >= 0 || typeInfo.Type == null)
        {
            var assyInfo = MapTable.GetAssemblyInfoFromId(
                typeInfo.AssemblyId);
            assemblyFullName = assyInfo.AssemblyFullName;
        }
        else
        {
            var typeAssembly = typeInfo.Type.Assembly;
            assemblyFullName = typeAssembly.FullName;
        }

        // Look through the mapping table for an xml namespace that matches
        // the assembly and type namespace.
        // Note that it may be one of the known namespaces, such as the definition
        // namespace so check for that first.
        if (typeInfo.ClrNamespace == "System.Windows.Markup" &&
            (assemblyFullName.StartsWith("PresentationFramework", StringComparison.Ordinal)
             || assemblyFullName.StartsWith("System.Xaml", StringComparison.Ordinal)))
        {
            xmlns = XamlReaderHelper.DefinitionNamespaceURI;
        }
        else
        {
            // XamlTypeMapper only stored MappingPI Xml Namesaces
            xmlns = _parserContext.XamlTypeMapper.GetXmlNamespace(
                typeInfo.ClrNamespace, assemblyFullName);

            // Now check our own private list for URI based Xml Namespaces
            if (string.IsNullOrEmpty(xmlns))
            {
                var xmlnsList = GetXmlNamespaceList(typeInfo.ClrNamespace, assemblyFullName);
                prefix = GetXmlnsPrefix(xmlnsList);
                return;
            }
        }

        prefix = GetXmlnsPrefix(xmlns);
    }


    // store the all XmlNs UIRs that map to each CLRNamespace + AssemblyName
    private void SetXmlNamespace(string clrNamespace, string assemblyFullName, string xmlNs)
    {
        var fullName = $"{clrNamespace}#{assemblyFullName}";
        List<string> list;
        if (_reverseXmlnsTable.ContainsKey(fullName))
        {
            list = _reverseXmlnsTable[fullName];
        }
        else
        {
            list = new List<string>();
            _reverseXmlnsTable[fullName] = list;
        }

        list.Add(xmlNs);
    }


    // Retrieve the XmlNs UIRs that map to a CLRNamespace + AssemblyName
    private List<string> GetXmlNamespaceList(string clrNamespace, string assemblyFullName)
    {
        var fullName = $"{clrNamespace}#{assemblyFullName}";
        List<string> xmlnsList = null;

        if (_reverseXmlnsTable.ContainsKey(fullName)) xmlnsList = _reverseXmlnsTable[fullName];
        return xmlnsList;
    }


    internal string GetXmlnsPrefix(string xmlns)
    {
        var prefix = string.Empty;

        // If we don't find an xmlns, then the clr namespace must be in the
        // default definition file group for this file.  Otherwise, lookup the
        // prefix in the xmlns-to-prefix dictionary built up in ReadXmlnsProperty
        if (xmlns == string.Empty)
        {
            xmlns = _parserContext.XmlnsDictionary[string.Empty];
        }
        else
        {
            object prefixObject = _prefixDictionary[xmlns];
            // If there is nothing in the prefix dictionary for this namespace,
            // then assume this is the default namespace and set prefix to
            // an empty string.
            if (prefixObject != null) prefix = (string)prefixObject;
        }

        return prefix;
    }

    private string GetXmlnsPrefix(List<string> xmlnsList)
    {
        string prefix;
        string xmlns;

        if (xmlnsList != null)
            // return the first non-null prefix defined.
            // the default prefix is "" and is non-null.
            for (var i = 0; i < xmlnsList.Count; i++)
            {
                xmlns = xmlnsList[i];
                prefix = _prefixDictionary[xmlns];
                if (prefix != null)
                    return prefix;
            }

        return string.Empty; // and error actually but old code defaulted this way.
    }


    /***************************************************************************\
    *
    * BamlNodeInfo
    *
    * This class holds information about a single element or other node record
    * that is encountered when reading the baml file.
    *
    \***************************************************************************/

    internal class BamlNodeInfo
    {
        // The value of the assembly name for the declaring type of the current node or property

        // Defines what this property is used for such as being an alias for
        // xml:lang, xml:space or x:ID

        // Clr namespace for the current node or property

        // The local part of the name of the current node or property

        // The fully qualified name of the current node or property

        // The value of the namespace prefix for the current node or property

        // The type of record, be it element, complex property, array, etc.

        // Xml namespace for the current node or property
        // Create an empty property info record

        // The type of record, be it element, complex property, array, etc.
        internal BamlRecordType RecordType { get; set; }

        // The value of the assembly name for the declaring type of the current node or property
        internal string AssemblyName { get; set; }

        // The value of the namespace prefix for the current node or property
        internal string Prefix { get; set; }

        // Xml namespace for the current node or property
        internal string XmlNamespace { get; set; }

        // Clr namespace for the current node or property
        internal string ClrNamespace { get; set; }

        // The fully qualified name of the current node or property
        internal string Name { get; set; }

        // The local part of the name of the current node or property
        internal string LocalName { get; set; }

        // Defines what this property is used for such as being an alias for
        // xml:lang, xml:space or x:ID
        internal BamlAttributeUsage AttributeUsage { get; set; }
    }

    /***************************************************************************\
    *
    * BamlPropertyInfo
    *
    * This class holds information about a single Baml property record that is
    * encountered when reading all the property-like records on an element.
    *
    \***************************************************************************/

    internal class BamlPropertyInfo : BamlNodeInfo
    {
        // The string value for the current property
        // Create an empty property info record

        // The string value for the current property
        internal string Value { get; set; }
    }

    /***************************************************************************\
    *
    * BamlContentPropertyInfo
    *
    * This class holds information about a single Baml property record that is
    * encountered when reading all the property-like records on an element.
    *
    \***************************************************************************/

    internal class BamlContentPropertyInfo : BamlNodeInfo
    {
        // this doesn't need any different fields it just needs to be
        // a different type.
    }

    /***************************************************************************\
    *
    * BamlKeyInfo
    *
    * This class holds information about a single Baml property record that is
    * encountered when reading all the property-like records on an element.
    *
    \***************************************************************************/

    [DebuggerDisplay("{Offset}")]
    internal class BamlKeyInfo : BamlPropertyInfo
    {
        private List<List<BamlRecord>> _staticResources;
        // Create an empty info record

        // The offset of the value from the start of the values section.
        internal int Offset { get; set; }

        internal List<List<BamlRecord>> StaticResources
        {
            get
            {
                _staticResources ??= new List<List<BamlRecord>>();

                return _staticResources;
            }
        }
    }
}