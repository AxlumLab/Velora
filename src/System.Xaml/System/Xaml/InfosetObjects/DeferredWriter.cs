// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using MS.Internal.Xaml.Context;

namespace System.Xaml;

internal enum DeferringMode
{
    Off,
    TemplateStarting,
    TemplateDeferring,
    TemplateReady
}

internal class DeferringWriter : XamlWriter, IXamlLineInfoConsumer
{
    private readonly ObjectWriterContext _context;
    private IXamlLineInfoConsumer _deferredLineInfoConsumer;
    private XamlNodeList _deferredList;
    private int _deferredTreeDepth;
    private XamlWriter _deferredWriter;

    public DeferringWriter(ObjectWriterContext context)
    {
        _context = context;
        Mode = DeferringMode.Off;
    }

    public bool Handled { get; private set; }

    public DeferringMode Mode { get; private set; }

    public override XamlSchemaContext SchemaContext => _context.SchemaContext;


    public void SetLineInfo(int lineNumber, int linePosition)
    {
        switch (Mode)
        {
            case DeferringMode.Off:
                return;

            case DeferringMode.TemplateReady:
                throw new XamlInternalException(SR.Format(SR.TemplateNotCollected, nameof(SetLineInfo)));

            case DeferringMode.TemplateStarting:
                StartDeferredList();
                // do not change _mode here - only the XamlWriter members should do that
                goto case DeferringMode.TemplateDeferring;

            case DeferringMode.TemplateDeferring:
                _deferredLineInfoConsumer?.SetLineInfo(lineNumber, linePosition);
                break;

            default:
                throw new XamlInternalException(SR.Format(SR.MissingCase, Mode.ToString(), nameof(SetLineInfo)));
        }
    }

    public bool ShouldProvideLineInfo => true;

    public void Clear()
    {
        Handled = false;
        Mode = DeferringMode.Off;
        _deferredList = null;
        _deferredTreeDepth = -1;
    }

    public XamlNodeList CollectTemplateList()
    {
        var retValue = _deferredList;
        _deferredList = null;
        Mode = DeferringMode.Off;
        return retValue;
    }


    public override void WriteGetObject()
    {
        WriteObject(null, true, "WriteGetObject");
    }

    public override void WriteStartObject(XamlType xamlType)
    {
        WriteObject(xamlType, false, "WriteStartObject");
    }

    private void WriteObject(XamlType xamlType, bool fromMember, string methodName)
    {
        Handled = false;
        switch (Mode)
        {
            case DeferringMode.Off:
                break;

            case DeferringMode.TemplateReady:
                throw new XamlInternalException(SR.Format(SR.TemplateNotCollected, methodName));

            case DeferringMode.TemplateStarting:
                StartDeferredList();
                Mode = DeferringMode.TemplateDeferring;
                goto case DeferringMode.TemplateDeferring;

            case DeferringMode.TemplateDeferring:
                if (fromMember)
                    _deferredWriter.WriteGetObject();
                else
                    _deferredWriter.WriteStartObject(xamlType);

                _deferredTreeDepth += 1;
                Handled = true;
                break;

            default:
                throw new XamlInternalException(SR.Format(SR.MissingCase, Mode.ToString(), methodName));
        }
    }

    public override void WriteEndObject()
    {
        Handled = false;
        switch (Mode)
        {
            case DeferringMode.Off:
                break;

            case DeferringMode.TemplateReady:
                throw new XamlInternalException(SR.Format(SR.TemplateNotCollected, "WriteEndObject"));

            case DeferringMode.TemplateDeferring:
                _deferredWriter.WriteEndObject();
                Handled = true;
                _deferredTreeDepth -= 1;

                if (_deferredTreeDepth == 0)
                {
                    _deferredWriter.Close();
                    _deferredWriter = null;
                    Mode = DeferringMode.TemplateReady;
                }

                break;

            default:
                throw new XamlInternalException(SR.Format(SR.MissingCase, Mode.ToString(), "WriteEndObject"));
        }
    }

    public override void WriteStartMember(XamlMember property)
    {
        Handled = false;
        switch (Mode)
        {
            case DeferringMode.Off:
                if (property.DeferringLoader is not null)
                {
                    Mode = DeferringMode.TemplateStarting;

                    // We assume in WriteValue that this property can never be multi-valued
                    Debug.Assert(!property.IsDirective && !property.IsUnknown);
                }

                break;

            case DeferringMode.TemplateReady:
                throw new XamlInternalException(SR.Format(SR.TemplateNotCollected, "WriteMember"));

            case DeferringMode.TemplateDeferring:
                _deferredWriter.WriteStartMember(property);
                Handled = true;
                break;

            default:
                throw new XamlInternalException(SR.Format(SR.MissingCase, Mode.ToString(), "WriteMember"));
        }
    }

    public override void WriteEndMember()
    {
        Handled = false;
        switch (Mode)
        {
            case DeferringMode.Off:
                break;

            case DeferringMode.TemplateReady:
                throw new XamlInternalException(SR.Format(SR.TemplateNotCollected, "WriteEndMember"));

            case DeferringMode.TemplateDeferring:
                _deferredWriter.WriteEndMember();
                Handled = true;
                break;

            default:
                throw new XamlInternalException(SR.Format(SR.MissingCase, Mode.ToString(), "WriteEndMember"));
        }
    }

    public override void WriteValue(object value)
    {
        Handled = false;
        switch (Mode)
        {
            case DeferringMode.Off:
                break;

            case DeferringMode.TemplateReady:
                throw new XamlInternalException(SR.Format(SR.TemplateNotCollected, "WriteValue"));

            case DeferringMode.TemplateStarting:
                // This handles the case of SM template; V object; EM
                Debug.Assert(_deferredTreeDepth == 0);
                if (value is XamlNodeList)
                {
                    _deferredList = (XamlNodeList)value;
                    Mode = DeferringMode.TemplateReady;
                    Handled = true;
                }
                else
                {
                    StartDeferredList();
                    Mode = DeferringMode.TemplateDeferring;
                    goto case DeferringMode.TemplateDeferring;
                }

                break;

            case DeferringMode.TemplateDeferring:
                _deferredWriter.WriteValue(value);
                Handled = true;
                break;

            default:
                throw new XamlInternalException(SR.Format(SR.MissingCase, Mode.ToString(), "WriteValue"));
        }
    }

    public override void WriteNamespace(NamespaceDeclaration namespaceDeclaration)
    {
        switch (Mode)
        {
            case DeferringMode.Off:
                return;

            case DeferringMode.TemplateReady:
                throw new XamlInternalException(SR.Format(SR.TemplateNotCollected, "WriteNamespace"));

            case DeferringMode.TemplateStarting:
                StartDeferredList();
                Mode = DeferringMode.TemplateDeferring;
                goto case DeferringMode.TemplateDeferring;

            case DeferringMode.TemplateDeferring:
                _deferredWriter.WriteNamespace(namespaceDeclaration);
                Handled = true;
                break;

            default:
                throw new XamlInternalException(SR.Format(SR.MissingCase, Mode.ToString(), "WriteNamespace"));
        }
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !IsDisposed)
                if (_deferredWriter is not null)
                {
                    _deferredWriter.Close();
                    _deferredWriter = null;
                    _deferredLineInfoConsumer = null;
                }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }


    private void StartDeferredList()
    {
        // the list may have been created already by SetLineInfo
        if (_deferredList is null)
        {
            _deferredList = new XamlNodeList(_context.SchemaContext);
            _deferredWriter = _deferredList.Writer;
            _deferredLineInfoConsumer = _deferredWriter as IXamlLineInfoConsumer;
            _deferredTreeDepth = 0;
        }
    }
}