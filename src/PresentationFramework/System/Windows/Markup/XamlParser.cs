// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose:  Class for compiling Xaml.
*
\***************************************************************************/


using System.Globalization;
#if PBTCOMPILER
namespace MS.Internal.Markup
#else

namespace System.Windows.Markup;
#endif


internal enum XamlParseMode
{
    Uninitialized,

    Synchronous,

    Asynchronous
}

internal class XamlParser
{
#if PBTCOMPILER
    public XamlParser(
        ParserContext parserContext,
        BamlRecordWriter bamlWriter,
        Stream xamlStream,
        bool multipleRoots) : this(parserContext, bamlWriter,
                                    new XmlTextReader(xamlStream,
                                    multipleRoots ? XmlNodeType.Element : XmlNodeType.Document,
                                    (XmlParserContext)parserContext)                             )
    {
    }

    protected XamlParser(
        ParserContext parserContext,
        BamlRecordWriter bamlWriter,
        XmlTextReader textReader) : this(parserContext, bamlWriter)
    {

        // When the XML 1.0 specification was authored, security was not a top concern, and as a result DTDs have the
        // unfortunate capability of severe Denial of Service (DoS) attacks, typically through the use of an internal
        // entity expansion technique. In System.Xml V2.0, in order to provide protection against DTD DoS attacks there
        // is the capability of turning off DTD parsing through the use of the ProhibitDtd property.

#pragma warning disable 0618
        // CS0618: A class member was marked with the Obsolete attribute, such that a warning 
        // will be issued when the class member is referenced. 
        textReader.ProhibitDtd = true;
#pragma warning restore 0618 

        XmlCompatibilityReader xcr = new XmlCompatibilityReader(textReader,
                                                                new IsXmlNamespaceSupportedCallback(IsXmlNamespaceSupported),
                                                                _predefinedNamespaces );

        TokenReader = new XamlReaderHelper(this,parserContext,xcr);
    }

    protected XamlParser(
        ParserContext parserContext,
        BamlRecordWriter bamlWriter)
    {
        _parserContext = parserContext;
        _bamlWriter = bamlWriter;
    }


    // Default constructor to aid in subclassing
    protected XamlParser()
    {
    }




    public void Parse()
    {
        // if parseMode hasn't been set then set it now to synchronous.
        if (XamlParseMode == XamlParseMode.Uninitialized)
        {
            XamlParseMode = XamlParseMode.Synchronous;
        }

        _Parse();
    }




    // !! Review - now that have separate out into XamlReaderHelper
    // review if still need all the virtuals or the caller of the TokenReader
    // can dispatch as they feel appropriate.
    public bool ReadXaml(bool singleRecordMode)
    {
        XamlNode xamlNode = null;
        bool     cleanup = !singleRecordMode;
        bool     done = false;

        try // What do we do with Exceptions we catch on this thread?.
        {

            while (TokenReader.Read(ref xamlNode))
            {
                SetParserAction(xamlNode);

                if (ParserAction == ParserAction.Normal)
                {
                    // If processing of the xaml node determines that we are done,
                    // then stop now.  This can happen if ProcessXamlNode is
                    // overridden (such as when processing styles) and the parsed
                    // block is finished, but the overall file is not.  In that
                    // case exit this parser, but leave everything intact.
                    ProcessXamlNode(xamlNode, ref cleanup, ref done);

                    if (done)
                    {
                        break;
                    }

                    // return here in single record mode since we don't want
                    // to set the parser loop to Done.
                    if (singleRecordMode)
                    {
                        return true;
                    }

                }
            }

        }
        catch (Exception e)
        {
            if (CriticalExceptions.IsCriticalException(e))
            {
               throw;
            }
            else
            {
                // Don't treat an AssemblyVersion parsing error as a XamlParseException.
                // Throw it back to the task execution.
                if(e is AssemblyVersionParseException)
                {
                    throw;
                }

                if (e is XamlParseException)
                {
                    throw;
                }
                // If the exception was a XamlParse exception on the other
                // side of a Reflection Invoke, then just pull up the Parse exception.
                if (e is TargetInvocationException &&  e.InnerException is XamlParseException)
                {
                    throw e.InnerException;
                }

                int lineNumber = 0;
                int linePosition = 0;
                string newMessage = null;

                if (e is XmlException xmlEx)
                {
                    lineNumber = xmlEx.LineNumber;
                    linePosition = xmlEx.LinePosition;
                    newMessage = xmlEx.Message;
                }
                else
                {
                    // generic exception, If have a xamlNode then use the
                    // nodes values for the line Numbers.
                    if (null != xamlNode)
                    {
                        lineNumber = xamlNode.LineNumber;
                        linePosition = xamlNode.LinePosition;
                    }
                    newMessage = $"{e.Message} {SR.Format(SR.ParserLineAndOffset,
                        lineNumber.ToString(CultureInfo.CurrentCulture),
                        linePosition.ToString(CultureInfo.CurrentCulture))}";
                }
                XamlParseException parseException = new XamlParseException(newMessage, lineNumber, linePosition, e);
                ParseError(parseException);

                // Recurse on error
                cleanup = true;
                throw parseException;
            }
        }
        finally
        {
            // Perform cleanup only if we encountered a non-recoverable error, or
            // we're finished reading the stream (EndDocument reached in single
            // record mode, or end of stream reached in multi-record mode)
            if (cleanup)
            {
                // Close the reader, which will close the underlying stream.
                TokenReader.Close();
            }
        }

        return false;
    }

   internal virtual void ProcessXamlNode(
           XamlNode xamlNode,
       ref bool     cleanup,
       ref bool     done)
   {
        switch(xamlNode.TokenType)
        {
            case XamlNodeType.DocumentStart:
                XamlDocumentStartNode xamlDocumentStartNode =
                    (XamlDocumentStartNode) xamlNode;

                WriteDocumentStart(xamlDocumentStartNode);

                break;
            case XamlNodeType.DocumentEnd:
                XamlDocumentEndNode xamlEndDocumentNode =
                    (XamlDocumentEndNode) xamlNode;
                cleanup = true;
                done = true;
                WriteDocumentEnd(xamlEndDocumentNode);

                break;

            case XamlNodeType.ElementStart:
                XamlElementStartNode xamlElementNode =
                    (XamlElementStartNode) xamlNode;
                WriteElementStart(xamlElementNode);

                break;

            case XamlNodeType.ElementEnd:
                XamlElementEndNode xamlEndElementNode =
                    (XamlElementEndNode) xamlNode;

                WriteElementEnd(xamlEndElementNode);

                break;
            case XamlNodeType.UnknownTagStart:
                XamlUnknownTagStartNode xamlUnknownTagStartNode =
                    (XamlUnknownTagStartNode) xamlNode;

                WriteUnknownTagStart(xamlUnknownTagStartNode);

                break;
            case XamlNodeType.UnknownTagEnd:
                XamlUnknownTagEndNode xamlUnknownTagEndNode =
                    (XamlUnknownTagEndNode) xamlNode;

                WriteUnknownTagEnd(xamlUnknownTagEndNode);

                break;
            case XamlNodeType.XmlnsProperty:

                XamlXmlnsPropertyNode xamlXmlnsPropertyNode =
                    (XamlXmlnsPropertyNode) xamlNode;

                WriteNamespacePrefix(xamlXmlnsPropertyNode);

                break;

            case XamlNodeType.Property:

                XamlPropertyNode xamlPropertyNode =
                    (XamlPropertyNode) xamlNode;
                if (xamlPropertyNode.AttributeUsage == BamlAttributeUsage.RuntimeName)
                {
                    _parserContext.XamlTypeMapper.ValidateNames(
                                        xamlPropertyNode.Value,
                                        xamlPropertyNode.LineNumber,
                                        xamlPropertyNode.LinePosition);
                }

                WriteProperty(xamlPropertyNode);
                break;

            case XamlNodeType.PropertyWithExtension:

                XamlPropertyWithExtensionNode xamlPropertyWithExtensionNode =
                    (XamlPropertyWithExtensionNode)xamlNode;
                WritePropertyWithExtension(xamlPropertyWithExtensionNode);
                break;

            case XamlNodeType.PropertyWithType:

                XamlPropertyWithTypeNode xamlPropertyWithTypeNode =
                    (XamlPropertyWithTypeNode) xamlNode;
                WritePropertyWithType(xamlPropertyWithTypeNode);
                break;

            case XamlNodeType.UnknownAttribute:
                XamlUnknownAttributeNode xamlUnknownAttributeNode =
                    (XamlUnknownAttributeNode) xamlNode;

                WriteUnknownAttribute(xamlUnknownAttributeNode);

                break;

            case XamlNodeType.PropertyComplexStart:
                XamlPropertyComplexStartNode xamlPropertyComplexStartNode =
                    (XamlPropertyComplexStartNode) xamlNode;
                WritePropertyComplexStart(xamlPropertyComplexStartNode);
                break;

            case XamlNodeType.PropertyComplexEnd:
                XamlPropertyComplexEndNode xamlPropertyComplexEndNode =
                    (XamlPropertyComplexEndNode) xamlNode;
                WritePropertyComplexEnd(xamlPropertyComplexEndNode);
                break;

            case XamlNodeType.LiteralContent:
                XamlLiteralContentNode xamlLiteralContentNode =
                    (XamlLiteralContentNode) xamlNode;
                WriteLiteralContent(xamlLiteralContentNode);
                break;

            case XamlNodeType.Text:
                XamlTextNode xamlTextNode =
                    (XamlTextNode) xamlNode;
                WriteText(xamlTextNode);
                break;

            case XamlNodeType.ClrEvent:
                XamlClrEventNode xamlClrEventNode =
                    (XamlClrEventNode) xamlNode;
                WriteClrEvent(xamlClrEventNode);
                break;


            case XamlNodeType.PropertyArrayStart:
                XamlPropertyArrayStartNode xamlPropertyArrayStartNode =
                    (XamlPropertyArrayStartNode) xamlNode;
                WritePropertyArrayStart(xamlPropertyArrayStartNode);
                break;

            case XamlNodeType.PropertyArrayEnd:
                XamlPropertyArrayEndNode xamlPropertyArrayEndNode =
                    (XamlPropertyArrayEndNode) xamlNode;
                WritePropertyArrayEnd(xamlPropertyArrayEndNode);
                break;

            case XamlNodeType.PropertyIListStart:
                XamlPropertyIListStartNode xamlPropertyIListStartNode =
                    (XamlPropertyIListStartNode) xamlNode;
                WritePropertyIListStart(xamlPropertyIListStartNode);
                break;

            case XamlNodeType.PropertyIListEnd:
                XamlPropertyIListEndNode xamlPropertyIListEndNode =
                    (XamlPropertyIListEndNode) xamlNode;
                WritePropertyIListEnd(xamlPropertyIListEndNode);
                break;

            case XamlNodeType.PropertyIDictionaryStart:
                XamlPropertyIDictionaryStartNode xamlPropertyIDictionaryStartNode =
                    (XamlPropertyIDictionaryStartNode) xamlNode;
                WritePropertyIDictionaryStart(xamlPropertyIDictionaryStartNode);
                break;

            case XamlNodeType.PropertyIDictionaryEnd:
                XamlPropertyIDictionaryEndNode xamlPropertyIDictionaryEndNode =
                    (XamlPropertyIDictionaryEndNode) xamlNode;
                WritePropertyIDictionaryEnd(xamlPropertyIDictionaryEndNode);
                break;

            case XamlNodeType.DefTag:
                XamlDefTagNode xamlDefTagNode =
                    (XamlDefTagNode) xamlNode;
                WriteDefTag(xamlDefTagNode);

                break;

            case XamlNodeType.DefKeyTypeAttribute:
                XamlDefAttributeKeyTypeNode xamlDefAttributeKeyTypeNode =
                    (XamlDefAttributeKeyTypeNode) xamlNode;
                WriteDefAttributeKeyType(xamlDefAttributeKeyTypeNode);
                break;

            case XamlNodeType.DefAttribute:
                XamlDefAttributeNode xamlDefAttributeNode =
                    (XamlDefAttributeNode) xamlNode;

                if (xamlDefAttributeNode.AttributeUsage == BamlAttributeUsage.RuntimeName)
                {
                    _parserContext.XamlTypeMapper.ValidateNames(
                                        xamlDefAttributeNode.Value,
                                        xamlDefAttributeNode.LineNumber,
                                        xamlDefAttributeNode.LinePosition);
                }

                WriteDefAttributeCore(xamlDefAttributeNode);
                break;

            case XamlNodeType.PresentationOptionsAttribute:
                XamlPresentationOptionsAttributeNode xamlPresentationOptionsAttributeNode =
                    (XamlPresentationOptionsAttributeNode) xamlNode;
                WritePresentationOptionsAttribute(xamlPresentationOptionsAttributeNode);
                break;

            case XamlNodeType.PIMapping:
                XamlPIMappingNode xamlPIMappingNode =
                    (XamlPIMappingNode) xamlNode;
                WritePIMapping(xamlPIMappingNode);
                break;

            // The following tokens that are used primarily by the markup compiler
            case XamlNodeType.EndAttributes:
                XamlEndAttributesNode xamlEndAttributesNode =
                    (XamlEndAttributesNode) xamlNode;
                // if first tag and haven't alredy set the ParseMode
                // set it to synchronous.
                if (0 == xamlEndAttributesNode.Depth)
                {
                    if (XamlParseMode == XamlParseMode.Uninitialized)
                    {
                        XamlParseMode = XamlParseMode.Synchronous;
                    }
                }
                WriteEndAttributes(xamlEndAttributesNode);
                break;

            case XamlNodeType.KeyElementStart:
                XamlKeyElementStartNode xamlKeyElementStartNode =
                    (XamlKeyElementStartNode) xamlNode;
                WriteKeyElementStart(xamlKeyElementStartNode);
                break;

            case XamlNodeType.KeyElementEnd:
                XamlKeyElementEndNode xamlKeyElementEndNode =
                    (XamlKeyElementEndNode) xamlNode;
                WriteKeyElementEnd(xamlKeyElementEndNode);
                break;

            case XamlNodeType.ConstructorParametersEnd:
                XamlConstructorParametersEndNode xamlConstructorParametersEndNode =
                    (XamlConstructorParametersEndNode) xamlNode;
                WriteConstructorParametersEnd(xamlConstructorParametersEndNode);
                break;

            case XamlNodeType.ConstructorParametersStart:
                XamlConstructorParametersStartNode xamlConstructorParametersStartNode =
                    (XamlConstructorParametersStartNode) xamlNode;
                WriteConstructorParametersStart(xamlConstructorParametersStartNode);
                break;

            case XamlNodeType.ContentProperty:
                XamlContentPropertyNode xamlContentPropertyNode =
                    (XamlContentPropertyNode)xamlNode;
                WriteContentProperty(xamlContentPropertyNode);
                break;

            case XamlNodeType.ConstructorParameterType:
                XamlConstructorParameterTypeNode xamlConstructorParameterTypeNode =
                    (XamlConstructorParameterTypeNode)xamlNode;
                WriteConstructorParameterType(xamlConstructorParameterTypeNode);
                break;
            default:
                Debug.Fail("Unknown Xaml Token.");
                break;
        }

   }



    public virtual void WriteDocumentStart(XamlDocumentStartNode XamlDocumentStartNode)
    {
        BamlRecordWriter?.WriteDocumentStart(XamlDocumentStartNode);
    }

    public virtual void WriteDocumentEnd(XamlDocumentEndNode xamlEndDocumentNode)
    {
        BamlRecordWriter?.WriteDocumentEnd(xamlEndDocumentNode);
    }

    public virtual void WriteElementStart(XamlElementStartNode xamlElementStartNode)
    {
        BamlRecordWriter?.WriteElementStart(xamlElementStartNode);
    }

    public virtual void WriteUnknownTagStart(XamlUnknownTagStartNode xamlUnknownTagStartNode)
    {
        // The default action for unknown tags is throw an exception.
        ThrowException(nameof(SR.ParserUnknownTag),
                    xamlUnknownTagStartNode.Value,
                    xamlUnknownTagStartNode.XmlNamespace,
                    xamlUnknownTagStartNode.LineNumber,
                    xamlUnknownTagStartNode.LinePosition);
    }

    public virtual void WriteUnknownTagEnd(XamlUnknownTagEndNode xamlUnknownTagEndNode)
    {
        // The default action for unknown tags is throw an exception.  This should never
        // get here unless there is a coding error, since it would first hit
        // WriteUnknownTagStart
        ThrowException(nameof(SR.ParserUnknownTag),
                    "???",
                    xamlUnknownTagEndNode.LineNumber,
                    xamlUnknownTagEndNode.LinePosition);
    }

    public virtual void WriteElementEnd(XamlElementEndNode xamlElementEndNode)
    {
        BamlRecordWriter?.WriteElementEnd(xamlElementEndNode);
    }

    public virtual void WriteLiteralContent(XamlLiteralContentNode xamlLiteralContentNode)
    {
        BamlRecordWriter?.WriteLiteralContent(xamlLiteralContentNode);
    }

    public virtual void WritePropertyComplexStart(
        XamlPropertyComplexStartNode xamlPropertyComplexStartNode)
    {
        BamlRecordWriter?.WritePropertyComplexStart(xamlPropertyComplexStartNode);
    }



    public virtual void WritePropertyComplexEnd(
        XamlPropertyComplexEndNode xamlPropertyComplexEndNode)
    {
        BamlRecordWriter?.WritePropertyComplexEnd(xamlPropertyComplexEndNode);
    }

    public virtual void WriteKeyElementStart(
        XamlElementStartNode xamlKeyElementStartNode)
    {
        BamlRecordWriter?.WriteKeyElementStart(xamlKeyElementStartNode);
    }

    public virtual void WriteKeyElementEnd(
        XamlElementEndNode xamlKeyElementEndNode)
    {
        BamlRecordWriter?.WriteKeyElementEnd(xamlKeyElementEndNode);
    }

    public virtual void WriteUnknownAttribute(XamlUnknownAttributeNode xamlUnknownAttributeNode)
    {
        // The default action for unknown attributes is throw an exception.
        ThrowException(nameof(SR.ParserUnknownAttribute),
                    xamlUnknownAttributeNode.Name,
                    xamlUnknownAttributeNode.XmlNamespace,
                    xamlUnknownAttributeNode.LineNumber,
                    xamlUnknownAttributeNode.LinePosition);
    }

    public virtual void WriteProperty(XamlPropertyNode xamlPropertyNode)
    {
        BamlRecordWriter?.WriteProperty(xamlPropertyNode);
    }

    internal void WriteBaseProperty(XamlPropertyNode xamlPropertyNode)
    {
        BamlRecordWriter?.BaseWriteProperty(xamlPropertyNode);
    }

    public virtual void WritePropertyWithType(XamlPropertyWithTypeNode xamlPropertyNode)
    {
        if (BamlRecordWriter != null)
        {
            if (xamlPropertyNode.ValueElementType == null)
            {
                ThrowException(nameof(SR.ParserNoType),
                               xamlPropertyNode.ValueTypeFullName,
                               xamlPropertyNode.LineNumber,
                               xamlPropertyNode.LinePosition);
            }

            BamlRecordWriter.WritePropertyWithType(xamlPropertyNode);
        }
    }

    public virtual void WritePropertyWithExtension(XamlPropertyWithExtensionNode xamlPropertyWithExtensionNode)
    {
        BamlRecordWriter?.WritePropertyWithExtension(xamlPropertyWithExtensionNode);
    }


    public virtual void WriteText(XamlTextNode xamlTextNode)
    {
        BamlRecordWriter?.WriteText(xamlTextNode);
    }


    public virtual void WriteNamespacePrefix(XamlXmlnsPropertyNode xamlXmlnsPropertyNode)
    {
        BamlRecordWriter?.WriteNamespacePrefix(xamlXmlnsPropertyNode);
    }


    public virtual void WritePIMapping(XamlPIMappingNode xamlPIMappingNode)
    {
        // The only case when the assembly name can be empty is when there is a local assembly
        // specified in the Mapping PI, but the compiler extension should have resolved it by
        // now. So if we are still seeing an empty string here that means we in the pure xaml
        // parsing scenario and should throw.
        if (xamlPIMappingNode.AssemblyName.Length == 0)
        {
            ThrowException(nameof(SR.ParserMapPIMissingKey), xamlPIMappingNode.LineNumber, xamlPIMappingNode.LinePosition);
        }

        BamlRecordWriter?.WritePIMapping(xamlPIMappingNode);
    }

    public virtual void WriteClrEvent(XamlClrEventNode xamlClrEventNode)
    {
        // Parser currently doesn't support hooking up Events directly from
        // XAML so throw an exception. In the compile case this method
        // is overriden.

        if (null == ParserHooks)
        {
            ThrowException(nameof(SR.ParserNoEvents),
                xamlClrEventNode.LineNumber,
                xamlClrEventNode.LinePosition);
        }
        else
        {
            BamlRecordWriter?.WriteClrEvent(xamlClrEventNode);
        }
    }

    public virtual void WritePropertyArrayStart(XamlPropertyArrayStartNode xamlPropertyArrayStartNode)
    {
        BamlRecordWriter?.WritePropertyArrayStart(xamlPropertyArrayStartNode);
    }


    public virtual void WritePropertyArrayEnd(XamlPropertyArrayEndNode xamlPropertyArrayEndNode)
    {
        BamlRecordWriter?.WritePropertyArrayEnd(xamlPropertyArrayEndNode);
    }


    public virtual void WritePropertyIListStart(XamlPropertyIListStartNode xamlPropertyIListStartNode)
    {
        BamlRecordWriter?.WritePropertyIListStart(xamlPropertyIListStartNode);
    }


    public virtual void WritePropertyIListEnd(XamlPropertyIListEndNode xamlPropertyIListEndNode)
    {
        BamlRecordWriter?.WritePropertyIListEnd(xamlPropertyIListEndNode);
    }

    public virtual void WritePropertyIDictionaryStart(XamlPropertyIDictionaryStartNode xamlPropertyIDictionaryStartNode)
    {
        BamlRecordWriter?.WritePropertyIDictionaryStart(xamlPropertyIDictionaryStartNode);
    }


    public virtual void WritePropertyIDictionaryEnd(XamlPropertyIDictionaryEndNode xamlPropertyIDictionaryEndNode)
    {
        BamlRecordWriter?.WritePropertyIDictionaryEnd(xamlPropertyIDictionaryEndNode);
    }


    public virtual void WriteEndAttributes(XamlEndAttributesNode xamlEndAttributesNode)
    {
        BamlRecordWriter?.WriteEndAttributes(xamlEndAttributesNode);
    }

    public virtual void WriteDefTag(XamlDefTagNode xamlDefTagNode)
    {
        ThrowException(nameof(SR.ParserDefTag),
                    xamlDefTagNode.Value,
                    xamlDefTagNode.LineNumber,
                    xamlDefTagNode.LinePosition);
    }

    public virtual void WriteDefAttributeKeyType(XamlDefAttributeKeyTypeNode xamlDefNode)
    {
        BamlRecordWriter?.WriteDefAttributeKeyType(xamlDefNode);
    }

    public virtual void WriteDefAttribute(XamlDefAttributeNode xamlDefAttributeNode)
    {
        string attributeValue = xamlDefAttributeNode.Value;

        // There are several known def attributes, and these are checked for
        // correctness by running the known type converters.
        switch(xamlDefAttributeNode.Name)
        {
           case XamlReaderHelper.DefinitionSynchronousMode:
               if (BamlRecordWriter != null)
               {
                   if (xamlDefAttributeNode.Value == "Async")
                   {
                       ThrowException(nameof(SR.ParserNoBamlAsync), "Async",
                                  xamlDefAttributeNode.LineNumber,
                                  xamlDefAttributeNode.LinePosition);
                   }
               }
               break;

           case XamlReaderHelper.DefinitionAsyncRecords:
                // Update the AsyncRecords and don't store this as a def attribute
                   ThrowException(nameof(SR.ParserNoBamlAsync), xamlDefAttributeNode.Name,
                                  xamlDefAttributeNode.LineNumber,
                                  xamlDefAttributeNode.LinePosition);
               break;

            case XamlReaderHelper.DefinitionShared:
                Boolean.Parse(attributeValue);   // For validation only.
                BamlRecordWriter?.WriteDefAttribute(xamlDefAttributeNode);
                break;

            case XamlReaderHelper.DefinitionUid:
            case XamlReaderHelper.DefinitionRuntimeName:
                //Error if x:Uid or x:Name are markup extensions
                if (MarkupExtensionParser.LooksLikeAMarkupExtension(attributeValue))
                {
                    string message = SR.Format(SR.ParserBadUidOrNameME, attributeValue);
                    message += " ";
                    message += SR.Format(SR.ParserLineAndOffset,
                                xamlDefAttributeNode.LineNumber.ToString(CultureInfo.CurrentCulture),
                                xamlDefAttributeNode.LinePosition.ToString(CultureInfo.CurrentCulture));

                    XamlParseException parseException = new XamlParseException(message,
                            xamlDefAttributeNode.LineNumber, xamlDefAttributeNode.LinePosition);

                    throw parseException;
                }

                BamlRecordWriter?.WriteDefAttribute(xamlDefAttributeNode);
                break;

            case XamlReaderHelper.DefinitionName:
                BamlRecordWriter?.WriteDefAttribute(xamlDefAttributeNode);
                break;

            default:
                string errorID;
                    errorID = nameof(SR.ParserUnknownDefAttribute);
                    ThrowException(errorID,
                               xamlDefAttributeNode.Name,
                               xamlDefAttributeNode.LineNumber,
                               xamlDefAttributeNode.LinePosition);
                break;
        }
    }

    public virtual void WritePresentationOptionsAttribute(XamlPresentationOptionsAttributeNode xamlPresentationOptionsAttributeNode)
    {
        BamlRecordWriter?.WritePresentationOptionsAttribute(xamlPresentationOptionsAttributeNode);
    }

    public virtual void WriteConstructorParametersStart(XamlConstructorParametersStartNode xamlConstructorParametersStartNode)
    {
        BamlRecordWriter?.WriteConstructorParametersStart(xamlConstructorParametersStartNode);
    }

    public virtual void WriteContentProperty(XamlContentPropertyNode xamlContentPropertyNode)
    {
        BamlRecordWriter?.WriteContentProperty(xamlContentPropertyNode);
    }

    public virtual void WriteConstructorParameterType(
         XamlConstructorParameterTypeNode xamlConstructorParameterTypeNode)
    {
        BamlRecordWriter?.WriteConstructorParameterType(xamlConstructorParameterTypeNode);
    }

    public virtual void WriteConstructorParametersEnd(XamlConstructorParametersEndNode xamlConstructorParametersEndNode)
    {
        BamlRecordWriter?.WriteConstructorParametersEnd(xamlConstructorParametersEndNode);
    }

    public virtual bool GetElementType(
            XmlReader  reader,
            string     localName,
            string     namespaceUri,
        ref string     assemblyName,
        ref string     typeFullName,
        ref Type       baseType,
        ref Type       serializerType)
    {
        bool result = false;

        assemblyName = string.Empty;
        typeFullName = string.Empty;
        serializerType = null;
        baseType = null;

        // if no namespaceURI or local name don't bother
        if (null == namespaceUri || null == localName)
        {
            return false;
        }

        TypeAndSerializer typeAndSerializer =
            XamlTypeMapper.GetTypeAndSerializer(namespaceUri, localName, null);

        if (typeAndSerializer != null &&
            typeAndSerializer.ObjectType != null)
        {
            serializerType = typeAndSerializer.SerializerType;
            baseType = typeAndSerializer.ObjectType;
            typeFullName = baseType.FullName;
            assemblyName = baseType.Assembly.FullName;
            result = true;

            Debug.Assert(null != assemblyName, "assembly name returned from GetBaseElement is null");
            Debug.Assert(null != typeFullName, "Type name returned from GetBaseElement is null");
        }

        return result;
    }




    protected internal void WriteConnectionId(Int32 connectionId)
    {
        BamlRecordWriter?.WriteConnectionId(connectionId);
    }

    private void WriteDefAttributeCore(XamlDefAttributeNode xamlDefAttributeNode)
    {

        string attributeValue = xamlDefAttributeNode.Value;

        switch(xamlDefAttributeNode.Name)
        {
            case  XamlReaderHelper.DefinitionSynchronousMode:
                XamlParseMode documentParseMode = XamlParseMode.Synchronous;

                if (attributeValue.Equals("Async"))
                {
                    documentParseMode = XamlParseMode.Asynchronous;
                }
                else if (attributeValue.Equals("Sync"))
                {
                    documentParseMode = XamlParseMode.Synchronous;
                }
                else
                {
                    ThrowException(nameof(SR.ParserBadSyncMode),
                           xamlDefAttributeNode.LineNumber,
                           xamlDefAttributeNode.LinePosition );
                }

                // if we haven't initialized the the parseMode yet set it
                if (XamlParseMode == XamlParseMode.Uninitialized)
                {
                    XamlParseMode = documentParseMode;

                }
                break;
            default:
                break;
        }

        WriteDefAttribute(xamlDefAttributeNode);
    }


    // virtuals to override the default implementation. used by the compiler
    // for internal virtuals review why not public as the others?

    // Used when an exception is thrown.The default action is to shutdown the parser
    // and throw the exception.
    internal virtual void ParseError(XamlParseException e)
    {
    }

    internal virtual void  ParseCancelled()
    {
    }

    internal virtual void ParseCompleted()
    {
    }



    internal virtual void _Parse()
    {

        ReadXaml(false /* want to parse the entire thing */);

    }


    private void SetParserAction(XamlNode xamlNode)
    {
        // if no ParserHooks then process as normal
        if (null == ParserHooks)
        {
            ParserAction = ParserAction.Normal;
            return;
        }

        // if ParserHooks want to skip the current node and its children,
        // check for end of scope where it asked to be skipped.
        if (ParserAction == ParserAction.Skip)
        {
            if (xamlNode.Depth <= SkipActionDepthCount &&
                xamlNode.TokenType == SkipActionToken)
            {
                // We found the end token at the correct depth.  Reset the depth count
                // so that in the next call we won't skip calling the ParserHooks.  Don't
                // reset the ParserAction since we want to skip this end token.
                SkipActionDepthCount = -1;
                SkipActionToken = XamlNodeType.Unknown;
                return;
            }
            else if (SkipActionDepthCount >= 0)
            {
                return;
            }
        }

        // If we get to here, the ParserHooks want to be called.
        ParserAction = ParserHooks.LoadNode(xamlNode);

        // if the ParserHooks want to skip the current node and its children then
        // set the callback depth so that we'll know when to start processing again.
        if (ParserAction == ParserAction.Skip)
        {
            // For tokens with no scope (eg = attributes), don't set the depth so
            // that we will only skip once
            Debug.Assert(SkipActionDepthCount == -1);
            int tokenIndex = ((IList)XamlNode.ScopeStartTokens).IndexOf(xamlNode.TokenType);
            if (tokenIndex != -1)
            {
                SkipActionDepthCount = xamlNode.Depth;
                SkipActionToken = XamlNode.ScopeEndTokens[tokenIndex];
            }
        }
    }



    // Return true if the passed namespace is known, meaning that it maps
    // to a set of assemblies and clr namespaces
    internal bool IsXmlNamespaceSupported(string xmlNamespace, out string newXmlNamespace)
    {
        newXmlNamespace = null;

        if (xmlNamespace.StartsWith(XamlReaderHelper.MappingProtocol, StringComparison.Ordinal))
        {
            return true;
        }
        else if (xmlNamespace == XamlReaderHelper.PresentationOptionsNamespaceURI)
        {
            // PresentationOptions is expected to be marked as 'ignorable' in most Xaml
            // so that other Xaml parsers don't have to interpret it, but this parser
            // does handle it to support it's Freeze attribute.
            return true;
        }
        else
        {
            return XamlTypeMapper.IsXmlNamespaceKnown(xmlNamespace, out newXmlNamespace) ||
                TokenReader.IsXmlDataIsland();
        }
    }


    internal XamlReaderHelper TokenReader
    {
        get { return _xamlTokenReader; }
        set { _xamlTokenReader = value; }
    }

    internal  ParserHooks ParserHooks
    {
        get { return _parserHooks; }
        set { _parserHooks = value; }
    }

    // Set the depth count for how deep we are within
    // a ParserAction.Skip reference.
    private int SkipActionDepthCount
    {
        get { return _skipActionDepthCount; }
        set {  _skipActionDepthCount = value; }
    }

    // Set and get the token to watch for when skipping a
    // section of a xaml file
    private XamlNodeType SkipActionToken
    {
        get { return _skipActionToken; }
        set {  _skipActionToken = value; }
    }

    // set the operation mode of the parser as determined
    // by attached ParserHooks
    private ParserAction ParserAction
    {
        get { return _parserAction; }
        set {  _parserAction = value; }
    }

    internal XamlTypeMapper XamlTypeMapper
    {
        get { return _parserContext.XamlTypeMapper; }
    }

    internal BamlMapTable MapTable
    {
        get { return _parserContext.MapTable; }
    }

    public BamlRecordWriter BamlRecordWriter
    {
        get { return _bamlWriter; }
        set
        {
            Debug.Assert(null == _bamlWriter || null == value, "XamlParser already had a bamlWriter");
            _bamlWriter = value;
        }
    }

    internal XamlParseMode XamlParseMode
    {
        get { return _xamlParseMode; }
        set { _xamlParseMode = value; }
    }

    internal ParserContext ParserContext
    {
        get { return _parserContext; }
        set { _parserContext = value; }
    }

    internal virtual bool CanResolveLocalAssemblies()
    {
        return false;
    }

    // Used to determine if strict or loose parsing rules should be enforced.  The TokenReader
    // does some validations that are difficult for the XamlParser to do and in strict parsing
    // mode the TokenReader should throw exceptions of standard Xaml rules are violated.
    internal virtual bool StrictParsing
    {
        get { return true; }
    }







    // private Data

    private XamlReaderHelper             _xamlTokenReader;
     
    private ParserContext                _parserContext; 
     
    private XamlParseMode                _xamlParseMode;
    private BamlRecordWriter             _bamlWriter;
     
    // ParserHooks related
    private ParserHooks                  _parserHooks;
    private ParserAction                 _parserAction = ParserAction.Normal;
    private int                          _skipActionDepthCount = -1; // skip mode depth count.
    private XamlNodeType                 _skipActionToken = XamlNodeType.Unknown;

    private static string []     _predefinedNamespaces = new string [3] {
        XamlReaderHelper.DefinitionNamespaceURI,
        XamlReaderHelper.DefaultNamespaceURI,
        XamlReaderHelper.DefinitionMetroNamespaceURI
    };

#endif

    // helper method called to throw an exception.
    internal static void ThrowException(string id, int lineNumber, int linePosition)
    {
        string message = SR.GetResourceString(id);
        ThrowExceptionWithLine(message, lineNumber, linePosition);
    }

    // helper method called to throw an exception.
    internal static void ThrowException(string id, string value, int lineNumber, int linePosition)
    {
        string message = SR.Format(SR.GetResourceString(id), value);
        ThrowExceptionWithLine(message, lineNumber, linePosition);
    }

    // helper method called to throw an exception.
    internal static void ThrowException(string id, string value1, string value2, int lineNumber, int linePosition)
    {
        string message = SR.Format(SR.GetResourceString(id), value1, value2);
        ThrowExceptionWithLine(message, lineNumber, linePosition);
    }

    internal static void ThrowException(string id, string value1, string value2, string value3, int lineNumber,
        int linePosition)
    {
        string message = SR.Format(SR.GetResourceString(id), value1, value2, value3);
        ThrowExceptionWithLine(message, lineNumber, linePosition);
    }

    internal static void ThrowException(string id, string value1, string value2, string value3, string value4,
        int lineNumber, int linePosition)
    {
        string message = SR.Format(SR.GetResourceString(id), value1, value2, value3, value4);
        ThrowExceptionWithLine(message, lineNumber, linePosition);
    }

    private static void ThrowExceptionWithLine(string message, int lineNumber, int linePosition)
    {
        message += " ";
        message += SR.Format(SR.ParserLineAndOffset,
            lineNumber.ToString(CultureInfo.CurrentCulture),
            linePosition.ToString(CultureInfo.CurrentCulture));

        XamlParseException parseException = new(message,
            lineNumber, linePosition);


        throw parseException;
    }
}