// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Reflection;

// SecurityHelper

//
// Description: DocumentsTrace is a tracing utility for Fixed and Flow documents
//              

namespace MS.Internal.Documents;

internal sealed class DocumentsTrace
{
#if DEBUG
    private readonly BooleanSwitch _switch;
#endif

    static DocumentsTrace()
    {
#if DEBUG
        // we are adding console as a listener
        TextWriterTraceListener consoleListener = new(Console.Out);

        // get the listeners collection
        TraceListenerCollection listeners = null;
        listeners = System.Diagnostics.Trace.Listeners;

        // add the console listener
        listeners.Add(consoleListener);
#endif
    }

    public DocumentsTrace(string switchName)
    {
#if DEBUG
        var shortAssemblyName = ReflectionUtils.GetAssemblyPartialName(Assembly.GetCallingAssembly());
        _switch = new BooleanSwitch(switchName, $"[{shortAssemblyName}]");
#endif
    }

    public DocumentsTrace(string switchName, bool initialState) : this(switchName)
    {
#if DEBUG
        _switch.Enabled = initialState;
#endif
    }

    public bool IsEnabled
    {
        get
        {
#if DEBUG
            return _switch.Enabled;
#else
            return false;
#endif
        }
    }

    [Conditional("DEBUG")]
    public void Trace(string message)
    {
#if DEBUG
        if (_switch.Enabled)
            System.Diagnostics.Trace.WriteLine($"{_switch.Description} {_switch.DisplayName} : {message}");
#endif
    }

    [Conditional("DEBUG")]
    public void TraceCallers(int Depth)
    {
#if DEBUG
        if (_switch.Enabled)
        {
            StackTrace st = new(1);
            if (Depth < 0)
                Depth = st.FrameCount;

            Indent();

            for (var i = 0; i < st.FrameCount && i < Depth; i++)
            {
                var sf = st.GetFrame(i);
                Trace($"{sf.GetMethod()}+{sf.GetILOffset()}");
            }

            Unindent();
        }
#endif
    }

    [Conditional("DEBUG")]
    public void Indent()
    {
#if DEBUG
        System.Diagnostics.Trace.Indent();
#endif
    }


    [Conditional("DEBUG")]
    public void Unindent()
    {
#if DEBUG
        System.Diagnostics.Trace.Unindent();
#endif
    }


    [Conditional("DEBUG")]
    public void Enable()
    {
#if DEBUG
        _switch.Enabled = true;
#endif
    }

    [Conditional("DEBUG")]
    public void Disable()
    {
#if DEBUG
        _switch.Enabled = false;
#endif
    }

    internal static class FixedFormat
    {
#if DEBUG
        public static DocumentsTrace FixedDocument = new("FixedFormat-FixedDocument");
        public static DocumentsTrace PageContent = new("FixedFormat-PageContent");
        public static DocumentsTrace IDF = new("FixedFormat-IDFAsync");
#else
        public static DocumentsTrace FixedDocument = null;
        public static DocumentsTrace PageContent = null;
        public static DocumentsTrace IDF = null;
#endif

#if DEBUG
        static FixedFormat()
        {
            // FixedFormat.IDF.Enable();
            // FixedFormat.FixedDocument.Enable();
            // FixedFormat.PageContent.Enable();
        }
#endif
    }


    internal static class FixedTextOM
    {
#if DEBUG
        public static DocumentsTrace TextView = new("FixedTextOM-TextView");
        public static DocumentsTrace TextContainer = new("FixedTextOM-TextContainer");
        public static DocumentsTrace Map = new("FixedTextOM-FixedFlowMap");
        public static DocumentsTrace Highlight = new("FixedTextOM-Highlight");
        public static DocumentsTrace Builder = new("FixedTextOM-FixedTextBuilder");
        public static DocumentsTrace FlowPosition = new("FixedTextOM-FlowPosition");
#else
        public static DocumentsTrace TextView = null;
        public static DocumentsTrace TextContainer = null;
        public static DocumentsTrace Map = null;
        public static DocumentsTrace Highlight = null;
        public static DocumentsTrace Builder = null;
        public static DocumentsTrace FlowPosition = null;

#endif


#if DEBUG
        // Note:
        // If you want to enable trace tags without recompiling. This is a good place to put a break point
        // during start-up.
        static FixedTextOM()
        {
            // FixedTextOM.TextView.Enable();
            // FixedTextOM.TextContainer.Enable();
            // FixedTextOM.Map.Enable();
            // FixedTextOM.Highlight.Enable();
            // FixedTextOM.Builder.Enable();
            // FixedTextOM.FlowPosition.Enable();
        }
#endif
    }


    internal static class FixedDocumentSequence
    {
#if DEBUG
        public static DocumentsTrace Content = new("FixedDocumentsSequence-Content");
        public static DocumentsTrace IDF = new("FixedDocumentSequence-IDFAsync");
        public static DocumentsTrace TextOM = new("FixedDocumentSequence-TextOM");
        public static DocumentsTrace Highlights = new("FixedDocumentSequence-Highlights");
#else
        public static DocumentsTrace Content = null;
        public static DocumentsTrace IDF = null;
        public static DocumentsTrace TextOM = null;
        public static DocumentsTrace Highlights = null;
#endif

#if DEBUG
        static FixedDocumentSequence()
        {
            //FixedDocumentSequence.Content.Enable();
            //FixedDocumentSequence.IDF.Enable();
            //FixedDocumentSequence.TextOM.Enable();
            //FixedDocumentSequence.Highlights.Enable();
        }
#endif
    }
}