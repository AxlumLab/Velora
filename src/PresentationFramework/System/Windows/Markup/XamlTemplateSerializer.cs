// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   Class that serializes and deserializes Templates.
//

using System.Globalization;
#if !PBTCOMPILER
#endif

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal class XamlTemplateSerializer : XamlSerializer
{
#if PBTCOMPILER
    public XamlTemplateSerializer() : base()
    {
    }


    internal XamlTemplateSerializer(ParserHooks parserHooks) : base()
    {
        _parserHooks = parserHooks;
    }

    private ParserHooks _parserHooks = null;


    internal override void ConvertXamlToBaml (
        XamlReaderHelper             tokenReader,
        ParserContext          context,
        XamlNode               xamlNode,
        BamlRecordWriter       bamlWriter)
    {

        TemplateXamlParser templateParser = new TemplateXamlParser(tokenReader, context)
        {
            ParserHooks = _parserHooks,
            BamlRecordWriter = bamlWriter
        };

        // Process the xamlNode that is passed in so that the <Template> element is written to baml
        templateParser.WriteElementStart((XamlElementStartNode)xamlNode);

        // Parse the entire Template section now, writing everything out directly to BAML.
        templateParser.Parse();
   }
#else
    internal override object GetDictionaryKey(BamlRecord startRecord, ParserContext parserContext)
    {
        object key = null;
        var numberOfElements = 0;
        var record = startRecord;
        short ownerTypeId = 0;

        while (record != null)
        {
            if (record.RecordType == BamlRecordType.ElementStart)
            {
                var elementStart = record as BamlElementStartRecord;
                if (++numberOfElements == 1)
                    // save the type ID of the first element (i.e. <ControlTemplate>)
                    ownerTypeId = elementStart.TypeId;
                else
                    // We didn't find the key before a reading the
                    // VisualTree nodes of the template
                    break;
            }
            else if (record.RecordType == BamlRecordType.Property && numberOfElements == 1)
            {
                // look for the TargetType property on the <ControlTemplate> element
                // or the DataType property on the <DataTemplate> element
                var propertyRecord = record as BamlPropertyRecord;
                parserContext.MapTable.GetAttributeInfoFromId(propertyRecord.AttributeId, out var attributeOwnerTypeId,
                    out var attributeName, out var attributeUsage);
                if (attributeOwnerTypeId == ownerTypeId)
                {
                    if (attributeName == TargetTypePropertyName)
                    {
                        key = parserContext.XamlTypeMapper.GetDictionaryKey(propertyRecord.Value, parserContext);
                    }
                    else if (attributeName == DataTypePropertyName)
                    {
                        var dataType =
                            parserContext.XamlTypeMapper.GetDictionaryKey(propertyRecord.Value, parserContext);
                        var ex = TemplateKey.ValidateDataType(dataType, null);
                        if (ex != null)
                            ThrowException(nameof(SR.TemplateBadDictionaryKey),
                                parserContext.LineNumber,
                                parserContext.LinePosition,
                                ex);
                        key = new DataTemplateKey(dataType);
                    }
                }
            }
            else if (record.RecordType is BamlRecordType.PropertyComplexStart or
                     BamlRecordType.PropertyIListStart or
                     BamlRecordType.ElementEnd)
            {
                // We didn't find the targetType before a complex property like
                // FrameworkTemplate.VisualTree or the </ControlTemplate> tag or
                // TableTemplate.Tree or the </TableTemplate> tag
                break;
            }

            record = record.Next;
        }

        if (key == null)
            ThrowException(nameof(SR.StyleNoDictionaryKey),
                parserContext.LineNumber,
                parserContext.LinePosition,
                null);

        return key;
    }

    // Helper to insert line and position numbers into message, if they are present
    private void ThrowException(
        string id,
        int lineNumber,
        int linePosition,
        Exception innerException)
    {
        string message = SR.GetResourceString(id);
        XamlParseException parseException;

        // Throw the appropriate execption.  If we have line numbers, then we are
        // parsing a xaml file, so throw a xaml exception.  Otherwise were are
        // parsing a baml file.
        if (lineNumber > 0)
        {
            message += " ";
            message += SR.Format(SR.ParserLineAndOffset,
                lineNumber.ToString(CultureInfo.CurrentUICulture),
                linePosition.ToString(CultureInfo.CurrentUICulture));
            parseException = new XamlParseException(message, lineNumber, linePosition);
        }
        else
        {
            parseException = new XamlParseException(message);
        }

        throw parseException;
    }


#endif // !PBTCOMPILER


    // Constants used for emitting specific properties and attributes for a Style
    internal const string ControlTemplateTagName = "ControlTemplate";
    internal const string DataTemplateTagName = "DataTemplate";
    internal const string HierarchicalDataTemplateTagName = "HierarchicalDataTemplate";
    internal const string ItemsPanelTemplateTagName = "ItemsPanelTemplate";
    internal const string TargetTypePropertyName = "TargetType";
    internal const string DataTypePropertyName = "DataType";
    internal const string TriggersPropertyName = "Triggers";
    internal const string ResourcesPropertyName = "Resources";
    internal const string SettersPropertyName = "Setters";
    internal const string ItemsSourcePropertyName = "ItemsSource";
    internal const string ItemTemplatePropertyName = "ItemTemplate";
    internal const string ItemTemplateSelectorPropertyName = "ItemTemplateSelector";
    internal const string ItemContainerStylePropertyName = "ItemContainerStyle";
    internal const string ItemContainerStyleSelectorPropertyName = "ItemContainerStyleSelector";
    internal const string ItemStringFormatPropertyName = "ItemStringFormat";
    internal const string ItemBindingGroupPropertyName = "ItemBindingGroup";
    internal const string AlternationCountPropertyName = "AlternationCount";
    internal const string ControlTemplateTriggersFullPropertyName = $"{ControlTemplateTagName}.{TriggersPropertyName}";

    internal const string ControlTemplateResourcesFullPropertyName =
        $"{ControlTemplateTagName}.{ResourcesPropertyName}";

    internal const string DataTemplateTriggersFullPropertyName = $"{DataTemplateTagName}.{TriggersPropertyName}";
    internal const string DataTemplateResourcesFullPropertyName = $"{DataTemplateTagName}.{ResourcesPropertyName}";

    internal const string HierarchicalDataTemplateTriggersFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{TriggersPropertyName}";

    internal const string HierarchicalDataTemplateItemsSourceFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{ItemsSourcePropertyName}";

    internal const string HierarchicalDataTemplateItemTemplateFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{ItemTemplatePropertyName}";

    internal const string HierarchicalDataTemplateItemTemplateSelectorFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{ItemTemplateSelectorPropertyName}";

    internal const string HierarchicalDataTemplateItemContainerStyleFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{ItemContainerStylePropertyName}";

    internal const string HierarchicalDataTemplateItemContainerStyleSelectorFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{ItemContainerStyleSelectorPropertyName}";

    internal const string HierarchicalDataTemplateItemStringFormatFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{ItemStringFormatPropertyName}";

    internal const string HierarchicalDataTemplateItemBindingGroupFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{ItemBindingGroupPropertyName}";

    internal const string HierarchicalDataTemplateAlternationCountFullPropertyName =
        $"{HierarchicalDataTemplateTagName}.{AlternationCountPropertyName}";

    internal const string PropertyTriggerPropertyName = "Property";
    internal const string PropertyTriggerValuePropertyName = "Value";
    internal const string PropertyTriggerSourceName = "SourceName";
    internal const string PropertyTriggerEnterActions = "EnterActions";
    internal const string PropertyTriggerExitActions = "ExitActions";
    internal const string DataTriggerBindingPropertyName = "Binding";
    internal const string EventTriggerEventName = "RoutedEvent";
    internal const string EventTriggerSourceName = "SourceName";
    internal const string EventTriggerActions = "Actions";
    internal const string MultiPropertyTriggerConditionsPropertyName = "Conditions";
    internal const string SetterTagName = "Setter";
    internal const string SetterPropertyAttributeName = "Property";
    internal const string SetterValueAttributeName = "Value";
    internal const string SetterTargetAttributeName = "TargetName";
    internal const string SetterEventAttributeName = "Event";
    internal const string SetterHandlerAttributeName = "Handler";
#if HANDLEDEVENTSTOO
    internal const string SetterHandledEventsTooAttributeName = "HandledEventsToo";
#endif
}