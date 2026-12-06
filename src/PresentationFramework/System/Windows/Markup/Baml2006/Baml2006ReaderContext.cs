// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.Xaml.Context;

namespace System.Windows.Baml2006;

internal class Baml2006ReaderContext
{
    private readonly XamlContextStack<Baml2006ReaderFrame> _stack = new(() => new Baml2006ReaderFrame());

    public Baml2006ReaderContext(Baml2006SchemaContext schemaContext)
    {
        ArgumentNullException.ThrowIfNull(schemaContext);

        SchemaContext = schemaContext;
    }

    public Baml2006SchemaContext SchemaContext { get; }

    public Baml2006ReaderFrame CurrentFrame => _stack.CurrentFrame;

    public Baml2006ReaderFrame PreviousFrame => _stack.PreviousFrame;

    public List<KeyRecord> KeyList { get; set; }

    public int CurrentKey { get; set; }

    public KeyRecord LastKey
    {
        get
        {
            if (KeyList != null && KeyList.Count > 0) return KeyList[^1];
            return null;
        }
    }

    public bool InsideKeyRecord { get; set; }

    public bool InsideStaticResource { get; set; }

    public int TemplateStartDepth { get; set; }

    public int LineNumber { get; set; }
    public int LineOffset { get; set; }

    public void PushScope()
    {
        _stack.PushScope();
        CurrentFrame.FreezeFreezables = PreviousFrame.FreezeFreezables;
    }

    public void PopScope()
    {
        _stack.PopScope();
    }
}