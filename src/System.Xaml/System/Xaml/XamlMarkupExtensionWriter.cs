// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Text;

namespace System.Xaml;

internal class XamlMarkupExtensionWriter : XamlWriter
{
    private WriterState currentState;
    private XamlMarkupExtensionWriterSettings meSettings;
    private Stack<Node> nodes;
    private StringBuilder sb;
    private XamlXmlWriterSettings settings;
    private XamlXmlWriter xamlXmlWriter;

    public XamlMarkupExtensionWriter(XamlXmlWriter xamlXmlWriter)
    {
        Initialize(xamlXmlWriter);
    }

    public XamlMarkupExtensionWriter(XamlXmlWriter xamlXmlWriter, XamlMarkupExtensionWriterSettings meSettings)
    {
        this.meSettings = meSettings;
        Initialize(xamlXmlWriter);
    }

    public override XamlSchemaContext SchemaContext => xamlXmlWriter.SchemaContext;

    // MarkupExtensionString is used to obtain the curly-formatted markup extension string.
    // It should be called after calling the final WriteEndObject().
    // If MarkupExtensionString is not called before writing the next markup extension string
    // in curly syntax, the previous markup extension string is lost.
    public string MarkupExtensionString
    {
        get
        {
            if (nodes.Count == 0) return sb.ToString();

            return null;
        }
    }

    // This is set to true when the Markup Extension Writer fails to write
    // the given node stream in curly form.
    public bool Failed { get; private set; }

    private void Initialize(XamlXmlWriter xamlXmlWriter)
    {
        this.xamlXmlWriter = xamlXmlWriter;
        settings = xamlXmlWriter.Settings; // This will clone, only want to do this once
        meSettings ??= new XamlMarkupExtensionWriterSettings();
        currentState = Start.State;
        sb = new StringBuilder();
        nodes = new Stack<Node>();
        Failed = false;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
    }

    public void Reset()
    {
        currentState = Start.State;
        sb = new StringBuilder();
        nodes.Clear();
        Failed = false;
    }

    private string LookupPrefix(XamlType type)
    {
        var prefix = xamlXmlWriter.LookupPrefix(type.GetXamlNamespaces(), out _);

        if (prefix is null)
            if (!meSettings.ContinueWritingWhenPrefixIsNotFound)
            {
                // the prefix is not found and curly syntax has no way of defining a prefix
                Failed = true;
                return string.Empty; // what we return here is not important, since Failed has set to be true
            }

        return prefix;
    }

    private string LookupPrefix(XamlMember property)
    {
        var prefix = xamlXmlWriter.LookupPrefix(property.GetXamlNamespaces(), out _);

        if (prefix is null)
            if (!meSettings.ContinueWritingWhenPrefixIsNotFound)
            {
                Failed = true;
                // the prefix is not found and curly syntax has no way of defining a prefix
                return string.Empty; // what we return here is not important, since Failed has set to be true
            }

        return prefix;
    }

    private void CheckMemberForUniqueness(Node objectNode, XamlMember property)
    {
        if (!settings.AssumeValidInput)
        {
            if (objectNode.Members is null)
                objectNode.Members = new XamlPropertySet();
            else if (objectNode.Members.Contains(property))
                throw new InvalidOperationException(SR.Format(SR.XamlMarkupExtensionWriterDuplicateMember,
                    property.Name));

            objectNode.Members.Add(property);
        }
    }

    public override void WriteStartObject(XamlType type)
    {
        currentState.WriteStartObject(this, type);
    }

    public override void WriteGetObject()
    {
        currentState.WriteGetObject(this);
    }

    public override void WriteEndObject()
    {
        currentState.WriteEndObject(this);
    }

    public override void WriteStartMember(XamlMember property)
    {
        currentState.WriteStartMember(this, property);
    }

    public override void WriteEndMember()
    {
        currentState.WriteEndMember(this);
    }

    public override void WriteNamespace(NamespaceDeclaration namespaceDeclaration)
    {
        currentState.WriteNamespace(this, namespaceDeclaration);
    }

    public override void WriteValue(object value)
    {
        if (value is not string s) throw new ArgumentException(SR.XamlMarkupExtensionWriterCannotWriteNonstringValue);

        currentState.WriteValue(this, s);
    }

    private class Node
    {
        public XamlMember XamlProperty { get; set; }

        public XamlPropertySet Members { get; set; }

        public XamlNodeType NodeType { get; set; }

        public XamlType XamlType { get; set; }
    }

    private abstract class WriterState
    {
        // according to the BNF, CharactersToEscape ::= ['",={}\]
        private static readonly char[] specialChars = ['\'', '"', ',', '=', '{', '}', '\\', ' '];

        public virtual void WriteStartObject(XamlMarkupExtensionWriter writer, XamlType type)
        {
            writer.Failed = true;
        }

        public virtual void WriteGetObject(XamlMarkupExtensionWriter writer)
        {
            writer.Failed = true;
        }

        public virtual void WriteEndObject(XamlMarkupExtensionWriter writer)
        {
            writer.Failed = true;
        }

        public virtual void WriteStartMember(XamlMarkupExtensionWriter writer, XamlMember property)
        {
            writer.Failed = true;
        }

        public virtual void WriteEndMember(XamlMarkupExtensionWriter writer)
        {
            writer.Failed = true;
        }

        public virtual void WriteValue(XamlMarkupExtensionWriter writer, string value)
        {
            writer.Failed = true;
        }

        public virtual void WriteNamespace(XamlMarkupExtensionWriter writer, NamespaceDeclaration namespaceDeclaration)
        {
            writer.Failed = true;
        }

        protected static bool ContainCharacterToEscape(string s)
        {
            return s.IndexOfAny(specialChars) >= 0;
        }

        protected static string FormatStringInCorrectSyntax(string s)
        {
            StringBuilder sb = new("\"");
            for (var i = 0; i < s.Length; i++)
            {
                // BNF: DoubleQuotedValue ::= '"' ((Char - ["\]) | '\"' | '\\')+ '"'
                // so the only characters we need to skip are the backslash and the double quote.

                if (s[i] is '\\' or '"') sb.Append('\\');

                sb.Append(s[i]);
            }

            sb.Append('\"');
            return sb.ToString();
        }

        protected void WritePrefix(XamlMarkupExtensionWriter writer, string prefix)
        {
            if (!string.IsNullOrEmpty(prefix))
            {
                writer.sb.Append(prefix);
                writer.sb.Append(':');
            }
        }

        public void WriteString(XamlMarkupExtensionWriter writer, string value)
        {
            if (ContainCharacterToEscape(value) || value.Length == 0) value = FormatStringInCorrectSyntax(value);

            writer.sb.Append(value);
        }
    }

    // XamlMarkupExtensionWriter returns to this state after a markup extension has been completed,
    // i.e. when the number of closing curly bracket "}" matches the number of opening curly bracket "{".
    // At this state, XamlMarkupExtensionWriter is ready to start writing a markup extension
    private class Start : WriterState
    {
        private Start()
        {
        }

        public static WriterState State { get; } = new Start();

        public override void WriteStartObject(XamlMarkupExtensionWriter writer, XamlType type)
        {
            writer.Reset();

            var prefix = writer.LookupPrefix(type);

            writer.sb.Append('{');
            WritePrefix(writer, prefix);
            writer.sb.Append(XamlXmlWriter.GetTypeName(type));

            writer.nodes.Push(new Node { NodeType = XamlNodeType.StartObject, XamlType = type });
            writer.currentState = InObjectBeforeMember.State;
        }
    }

    private abstract class InObject : WriterState
    {
        public abstract string Delimiter { get; }

        public override void WriteEndObject(XamlMarkupExtensionWriter writer)
        {
            if (writer.nodes.Count == 0) throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

            var node = writer.nodes.Pop();

            if (node.NodeType != XamlNodeType.StartObject)
                throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

            writer.sb.Append('}');

            if (writer.nodes.Count == 0)
            {
                writer.currentState = Start.State;
            }
            else
            {
                var member = writer.nodes.Peek();
                if (member.NodeType != XamlNodeType.StartMember)
                    throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

                if (member.XamlProperty == XamlLanguage.PositionalParameters)
                    writer.currentState = InPositionalParametersAfterValue.State;
                else
                    writer.currentState = InMemberAfterValueOrEndObject.State;
            }
        }

        protected void UpdateStack(XamlMarkupExtensionWriter writer, XamlMember property)
        {
            if (writer.nodes.Count == 0) throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

            var objectNode = writer.nodes.Peek();

            if (objectNode.NodeType != XamlNodeType.StartObject)
                throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

            writer.CheckMemberForUniqueness(objectNode, property);

            writer.nodes.Push(new Node
            {
                NodeType = XamlNodeType.StartMember,
                XamlType = objectNode.XamlType,
                XamlProperty = property
            });
        }

        protected void WriteNonPositionalParameterMember(XamlMarkupExtensionWriter writer, XamlMember property)
        {
            if (XamlXmlWriter.IsImplicit(property) ||
                (property.IsDirective && (property.Type.IsCollection || property.Type.IsDictionary)))
            {
                writer.Failed = true;
                return;
            }

            if (property.IsDirective)
            {
                writer.sb.Append(Delimiter);
                WritePrefix(writer, writer.LookupPrefix(property));
                writer.sb.Append(property.Name);
            }
            else if (property.IsAttachable)
            {
                writer.sb.Append(Delimiter);
                WritePrefix(writer, writer.LookupPrefix(property));
                var local = $"{property.DeclaringType.Name}.{property.Name}";
                writer.sb.Append(local);
            }
            else
            {
                writer.sb.Append(Delimiter);
                writer.sb.Append(property.Name);
            }

            writer.sb.Append('=');

            writer.currentState = InMember.State;
        }
    }

    private class InObjectBeforeMember : InObject
    {
        private InObjectBeforeMember()
        {
        }

        public static WriterState State { get; } = new InObjectBeforeMember();

        public override string Delimiter => " ";

        public override void WriteStartMember(XamlMarkupExtensionWriter writer, XamlMember property)
        {
            UpdateStack(writer, property);
            if (property == XamlLanguage.PositionalParameters)
                writer.currentState = InPositionalParametersBeforeValue.State;
            else
                WriteNonPositionalParameterMember(writer, property);
        }
    }

    private class InObjectAfterMember : InObject
    {
        private InObjectAfterMember()
        {
        }

        public static WriterState State { get; } = new InObjectAfterMember();

        public override string Delimiter => ", ";

        public override void WriteStartMember(XamlMarkupExtensionWriter writer, XamlMember property)
        {
            UpdateStack(writer, property);
            WriteNonPositionalParameterMember(writer, property);
        }
    }

    private abstract class InPositionalParameters : WriterState
    {
        public abstract string Delimiter { get; }

        public override void WriteValue(XamlMarkupExtensionWriter writer, string value)
        {
            writer.sb.Append(Delimiter);
            WriteString(writer, value);
            writer.currentState = InPositionalParametersAfterValue.State;
        }

        public override void WriteStartObject(XamlMarkupExtensionWriter writer, XamlType type)
        {
            writer.sb.Append(Delimiter);
            writer.currentState = InMember.State;
            writer.currentState.WriteStartObject(writer, type);
        }
    }

    private class InPositionalParametersBeforeValue : InPositionalParameters
    {
        private InPositionalParametersBeforeValue()
        {
        }

        public static WriterState State { get; } = new InPositionalParametersBeforeValue();

        public override string Delimiter => " ";
    }

    private class InPositionalParametersAfterValue : InPositionalParameters
    {
        private InPositionalParametersAfterValue()
        {
        }

        public static WriterState State { get; } = new InPositionalParametersAfterValue();

        public override string Delimiter => ", ";

        public override void WriteEndMember(XamlMarkupExtensionWriter writer)
        {
            var node = writer.nodes.Pop();

            if (node.NodeType != XamlNodeType.StartMember || node.XamlProperty != XamlLanguage.PositionalParameters)
                throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

            writer.currentState = InObjectAfterMember.State;
        }
    }

    private class InMember : WriterState
    {
        private InMember()
        {
        }

        public static WriterState State { get; } = new InMember();

        public override void WriteValue(XamlMarkupExtensionWriter writer, string value)
        {
            WriteString(writer, value);
            writer.currentState = InMemberAfterValueOrEndObject.State;
        }

        public override void WriteStartObject(XamlMarkupExtensionWriter writer, XamlType type)
        {
            if (!type.IsMarkupExtension)
            {
                // can not write a non-ME object in this state in curly form
                writer.Failed = true;
                return;
            }

            var prefix = writer.LookupPrefix(type);

            writer.sb.Append('{');
            WritePrefix(writer, prefix);
            writer.sb.Append(XamlXmlWriter.GetTypeName(type));

            writer.nodes.Push(new Node { NodeType = XamlNodeType.StartObject, XamlType = type });
            writer.currentState = InObjectBeforeMember.State;
        }
    }

    private class InMemberAfterValueOrEndObject : WriterState
    {
        private InMemberAfterValueOrEndObject()
        {
        }

        public static WriterState State { get; } = new InMemberAfterValueOrEndObject();

        public override void WriteEndMember(XamlMarkupExtensionWriter writer)
        {
            if (writer.nodes.Count == 0) throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

            var member = writer.nodes.Pop();

            if (member.NodeType != XamlNodeType.StartMember)
                throw new InvalidOperationException(SR.XamlMarkupExtensionWriterInputInvalid);

            writer.currentState = InObjectAfterMember.State;
        }
    }
}

internal class XamlMarkupExtensionWriterSettings
{
    public bool ContinueWritingWhenPrefixIsNotFound { get; set; }
}