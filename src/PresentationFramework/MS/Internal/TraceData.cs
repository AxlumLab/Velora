// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#define TRACE

//
// Description: Defines TraceData class, for providing debugging information
//              for Data Binding and Styling
//

using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Diagnostics;
using System.Windows.Markup;

namespace MS.Internal;

// levels for the various extended traces
internal enum TraceDataLevel
{
    // Binding and friends
    CreateExpression = PresentationTraceLevel.High, // 10,
    ShowPath = PresentationTraceLevel.High, // 11,
    ResolveDefaults = PresentationTraceLevel.High, // 13,
    Attach = PresentationTraceLevel.Low, // 1,
    AttachToContext = PresentationTraceLevel.Low, // 2,
    SourceLookup = PresentationTraceLevel.Low, // 4,
    Activate = PresentationTraceLevel.Low, // 3,
    Transfer = PresentationTraceLevel.Medium, // 5,
    Update = PresentationTraceLevel.Medium, // 6,
    Validation = PresentationTraceLevel.High, // 12,
    Events = PresentationTraceLevel.Medium, // 7,
    GetValue = PresentationTraceLevel.High, // 12,
    ReplaceItem = PresentationTraceLevel.Medium, // 8,
    GetInfo = PresentationTraceLevel.Medium, // 9,

    // Data providers
    ProviderQuery = PresentationTraceLevel.Low, // 1,
    XmlProvider = PresentationTraceLevel.Medium, // 2,
    XmlBuildCollection = PresentationTraceLevel.High // 3,
}

internal static partial class TraceData
{
    static TraceData()
    {
        _avTrace.TraceExtraMessages += OnTrace;

        // This tells tracing that IsEnabled should be true if we're in the debugger,
        // even if the registry flag isn't turned on.  By default, IsEnabled is only
        // true if the registry is set.
        _avTrace.EnabledByDebugger = true;

        // This tells the tracing code not to automatically generate the .GetType
        // and .HashCode in the trace strings.
        _avTrace.SuppressGeneratedParameters = true;
    }


    // determine whether an extended trace should be produced for the given
    // object
    public static bool IsExtendedTraceEnabled(object element, TraceDataLevel level)
    {
        if (IsEnabled)
        {
            var traceLevel = PresentationTraceSources.GetTraceLevel(element);
            return traceLevel >= (PresentationTraceLevel)level;
        }

        return false;
    }

    // report/describe any additional parameters passed to TraceData.Trace()
    public static void OnTrace(AvTraceBuilder traceBuilder, ReadOnlySpan<object> parameters)
    {
        for (var i = 0; i < parameters.Length; i++)
        {
            var objectParam = parameters[i];
            traceBuilder.Append(" ");

            if (objectParam is string stringValue)
            {
                traceBuilder.Append(stringValue);
            }
            else if (objectParam is not null)
            {
                traceBuilder.Append(objectParam.GetType().Name);
                traceBuilder.Append(":");
                Describe(traceBuilder, objectParam);
            }
            else
            {
                traceBuilder.Append("null");
            }
        }
    }


    public static void Describe(AvTraceBuilder traceBuilder, object o)
    {
        if (o == null)
        {
            traceBuilder.Append("null");
        }

        else if (o is BindingExpression)
        {
            var bindingExpr = o as BindingExpression;

            Describe(traceBuilder, bindingExpr.ParentBinding);
            traceBuilder.Append("; DataItem=");
            DescribeSourceObject(traceBuilder, bindingExpr.DataItem);
            traceBuilder.Append("; ");
            DescribeTarget(traceBuilder, bindingExpr.TargetElement, bindingExpr.TargetProperty);
        }

        else if (o is Binding)
        {
            var binding = o as Binding;
            if (binding.Path != null)
                traceBuilder.AppendFormat("Path={0}", binding.Path.Path);
            else if (binding.XPath != null)
                traceBuilder.AppendFormat("XPath={0}", binding.XPath);
            else
                traceBuilder.Append("(no path)");
        }

        else if (o is BindingExpressionBase)
        {
            var beb = o as BindingExpressionBase;
            DescribeTarget(traceBuilder, beb.TargetElement, beb.TargetProperty);
        }

        else if (o is DependencyObject)
        {
            DescribeSourceObject(traceBuilder, o);
        }

        else
        {
            traceBuilder.AppendFormat("'{0}'", AvTrace.ToStringHelper(o));
        }
    }

    public static void DescribeSourceObject(AvTraceBuilder traceBuilder, object o)
    {
        if (o == null)
        {
            traceBuilder.Append("null");
        }
        else
        {
            if (o is FrameworkElement fe)
                traceBuilder.AppendFormat("'{0}' (Name='{1}')", fe.GetType().Name, fe.Name);
            else
                traceBuilder.AppendFormat("'{0}' (HashCode={1})", o.GetType().Name, o.GetHashCode());
        }
    }

    public static string DescribeSourceObject(object o)
    {
        AvTraceBuilder atb = new(null);
        DescribeSourceObject(atb, o);
        return atb.ToString();
    }

    public static void DescribeTarget(AvTraceBuilder traceBuilder, DependencyObject targetElement,
        DependencyProperty targetProperty)
    {
        if (targetElement != null)
        {
            traceBuilder.Append("target element is ");
            DescribeSourceObject(traceBuilder, targetElement);
            if (targetProperty != null) traceBuilder.Append("; ");
        }

        if (targetProperty != null)
            traceBuilder.AppendFormat("target property is '{0}' (type '{1}')", targetProperty.Name,
                targetProperty.PropertyType.Name);
    }

    public static string DescribeTarget(DependencyObject targetElement, DependencyProperty targetProperty)
    {
        AvTraceBuilder atb = new(null);
        DescribeTarget(atb, targetElement, targetProperty);
        return atb.ToString();
    }

    public static string Identify(object o)
    {
        if (o == null)
            return "<null>";

        var type = o.GetType();

        if (type.IsPrimitive || type.IsEnum) return string.Create(TypeConverterHelper.InvariantEnglishUS, $"'{o}'");

        return o switch
        {
            string s => $"'{AvTrace.AntiFormat(s)}'",
            NamedObject n => AvTrace.AntiFormat(n.ToString()),
            ICollection ic => string.Create(TypeConverterHelper.InvariantEnglishUS,
                $"{type.Name} (hash={AvTrace.GetHashCodeHelper(o)} Count={ic.Count})"),
            _ => string.Create(TypeConverterHelper.InvariantEnglishUS,
                $"{type.Name} (hash={AvTrace.GetHashCodeHelper(o)})")
        };
    }

    public static string IdentifyWeakEvent(Type type)
    {
        const string suffix = "EventManager";
        var name = type.Name;
        if (name.EndsWith(suffix, StringComparison.Ordinal)) name = name[..^suffix.Length];

        return name;
    }

    public static string IdentifyAccessor(object accessor)
    {
        return accessor switch
        {
            DependencyProperty dp => $"{dp.GetType().Name}({dp.Name})",
            PropertyInfo pi => $"{pi.GetType().Name}({pi.Name})",
            PropertyDescriptor pd => $"{pd.GetType().Name}({pd.Name})",
            _ => Identify(accessor)
        };
    }

    public static string IdentifyException(Exception ex)
    {
        if (ex == null)
            return "<no error>";

        return $"{ex.GetType().Name} ({AvTrace.AntiFormat(ex.Message)})";
    }

    public static void TraceAndNotify(TraceEventType eventType, AvTraceDetails traceDetails,
        BindingExpressionBase binding, Exception exception = null)
    {
        object[] traceParameters = exception != null ? [binding, exception] : [binding];
        var traceOutput = _avTrace.Trace(eventType, traceDetails.Id, traceDetails.Message, traceDetails.Labels,
            traceParameters);

        if (traceOutput != null && BindingDiagnostics.IsEnabled)
        {
            object[] eventParameters = exception != null ? [exception] : null;
            BindingDiagnostics.NotifyBindingFailed(new BindingFailedEventArgs(eventType, traceDetails.Id, traceOutput,
                binding, eventParameters));
        }
    }

    // The event will not be triggered if the TraceEventType is filtered out.
    public static void TraceAndNotify(TraceEventType eventType, AvTraceDetails traceDetails, Exception exception = null)
    {
        object[] parameters = exception != null ? [exception] : null;
        TraceAndNotify(eventType, traceDetails, null, parameters, parameters);
    }

    public static void TraceAndNotify(TraceEventType eventType, AvTraceDetails traceDetails,
        BindingExpressionBase binding, object[] traceParameters, object[] eventParameters = null)
    {
        var traceOutput = _avTrace.Trace(eventType, traceDetails.Id, traceDetails.Message, traceDetails.Labels,
            traceParameters);

        if (traceOutput != null && BindingDiagnostics.IsEnabled)
            BindingDiagnostics.NotifyBindingFailed(new BindingFailedEventArgs(eventType, traceDetails.Id, traceOutput,
                binding, eventParameters));
    }

    public static void TraceAndNotifyWithNoParameters(TraceEventType eventType, AvTraceDetails traceDetails,
        BindingExpressionBase binding)
    {
        TraceAndNotify(eventType, traceDetails, binding, null, null);
    }
}