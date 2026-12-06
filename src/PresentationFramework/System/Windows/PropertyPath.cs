// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description:
//     Used to describe a property as a "path" below another property.
//
// Example: "Background.Opacity" is a path.  It implies:
//     * Find the Background property, get the value object of that property.
//     * What we want is the Opacity property on that object.
//

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Data;
using MS.Utility;

// FrugalList

// A property path really consists of two parts: a static part (PropertyPath)
// that describes the path, and a dynamic part (PropertyPathWorker) that knows
// how to evaluate the path, relative to a "root item".
//
// PropertyPath supports two modes of behavior:
//
// "Source" mode is appropriate when the path describes a "source" - some place
// from which we'll fetch values.  The user of PropertyPath typically creates
// workers explicitly - one for each root item - and calls them directly.  The
// workers are fully dynamic;  they listen for property and currency change
// events, maintain dependency sources, etc.  The connection between the worker
// and its root item is long-lived.  This mode is used by the Binding class in
// support of data binding.
//
// "Target" mode is appropriate when the path describes a "target" - some place
// into which we'll store values.  The user of PropertyPath typically does not
// create workers, but rather calls the convenience routines in PropertyPath
// (relying on the implicit "single" worker).  The connection between the
// worker and its root item is short-lived;  the caller typically connects to
// a root item, calls a few methods, then disconnects.  This mode is used by
// the property engine and by animation in support of timeline setters.

namespace System.Windows;

internal enum PropertyPathStatus : byte
{
    Inactive,
    Active,
    PathError,
    AsyncRequestPending
}

internal struct IndexerParameterInfo
{
    public Type type; // user-specified type
    public object value; // string or strongly typed value
}

[TypeConverter(typeof(PropertyPathConverter))]
public sealed class PropertyPath
{
    private const string SingleStepPath = "(0)";
    private static readonly char[] s_comma = [','];

    private object[] _earlyBoundPathParts; // accessors and indexer parameters that got resolved early
    private PathParameterCollection _parameters; // list of DPs to inject into the path


    private string _path = string.Empty; // the path
    private PropertyPathWorker _singleWorker; // shared worker - used in "target" mode

    public PropertyPath(string path, params object[] pathParameters)
    {
        if (Dispatcher.CurrentDispatcher == null)
            throw
                new InvalidOperationException(); // This is actually never called since CurrentDispatcher will throw if null.

        _path = path;

        if (pathParameters != null && pathParameters.Length > 0)
        {
            // initialize internal pathParameters list
            PathParameterCollection parameters = new(pathParameters);
            SetPathParameterCollection(parameters);
        }

        PrepareSourceValueInfo(null);
    }

    public PropertyPath(object parameter)
        : this(SingleStepPath, parameter)
    {
    }

    // This constructor is for use by the PropertyPathConverter
    internal PropertyPath(string path, ITypeDescriptorContext typeDescriptorContext)
    {
        _path = path;
        PrepareSourceValueInfo(typeDescriptorContext);
        NormalizePath();
    }


    public string Path
    {
        get => _path;
        set
        {
            _path = value;
            PrepareSourceValueInfo(null);
        }
    }

    public Collection<object> PathParameters
    {
        get
        {
            if (_parameters == null) SetPathParameterCollection(new PathParameterCollection());
            return _parameters;
        }
    }


    // the number of levels in the path
    internal int Length => SVI.Length;

    // the status of the PropertyPath
    internal PropertyPathStatus Status => SingleWorker.Status;

    // the most recent error message
    internal string LastError { get; } = string.Empty;

    // convenience properties for a frequent special case
    internal object LastItem => GetItem(Length - 1);
    internal object LastAccessor => GetAccessor(Length - 1);
    internal object[] LastIndexerArguments => GetIndexerArguments(Length - 1);

    // test for static properties
    internal bool StartsWithStaticProperty => Length > 0 && IsStaticProperty(_earlyBoundPathParts[0]);


    internal SourceValueInfo[] SVI { get; private set; }


    private PropertyPathWorker SingleWorker
    {
        get
        {
            _singleWorker ??= new PropertyPathWorker(this);
            return _singleWorker;
        }
    }

    internal static bool IsStaticProperty(object accessor)
    {
        MethodInfo mi;
        DowncastAccessor(accessor, out var dp, out var pi, out var pd, out var doa);

        if (pi != null)
        {
            mi = pi.GetGetMethod();
            return mi != null && mi.IsStatic;
        }

        return false;
    }


    // Convert an "accessor" into one of the legal types
    internal static void DowncastAccessor(object accessor,
        out DependencyProperty dp, out PropertyInfo pi, out PropertyDescriptor pd, out DynamicObjectAccessor doa)
    {
        if ((dp = accessor as DependencyProperty) != null)
        {
            pd = null;
            pi = null;
            doa = null;
        }
        else if ((pi = accessor as PropertyInfo) != null)
        {
            pd = null;
            doa = null;
        }
        else if ((pd = accessor as PropertyDescriptor) != null)
        {
            doa = null;
        }
        else
        {
            doa = accessor as DynamicObjectAccessor;
        }
    }

    // Set the context for the path.  Use this method in "target" mode
    // to connect the path to a rootItem for a short time:
    //      using (path.SetContext(myItem))
    //      {
    //          ... call target-mode convenience methods ...
    //      }
    internal IDisposable SetContext(object rootItem)
    {
        return SingleWorker.SetContext(rootItem);
    }

    // return the item for level k.  This is the result of evaluating the
    // path up to level k-1, starting at the root item.
    internal object GetItem(int k)
    {
        return SingleWorker.GetItem(k);
    }

    // return the "accessor" for level k.  This is the object used to get
    // the value of level k (together with the level-k item).  It can be
    // a DP, a PropertyInfo, a PropertyDescriptor, etc.
    internal object GetAccessor(int k)
    {
        var accessor = _earlyBoundPathParts[k];

        accessor ??= SingleWorker.GetAccessor(k);

        return accessor;
    }

    // return the arguments to use when the accessor at level k is an
    // indexer.  (If it's not an indexer, this returns null.)
    internal object[] GetIndexerArguments(int k)
    {
        return SingleWorker.GetIndexerArguments(k);
    }

    // return the value of the path.  Must be called within the scope
    // of SetContext.
    internal object GetValue()
    {
        return SingleWorker.RawValue();
    }

    // return the number of unresolved attached properties (called by Binding)
    internal int ComputeUnresolvedAttachedPropertiesInPath()
    {
        // the path uses attached properties by the syntax (ClassName.PropName).
        // If there are any such properties in the path, the binding needs the
        // tree context to resolve the class name.
        var result = 0;

        for (var k = Length - 1; k >= 0; --k)
            if (_earlyBoundPathParts[k] == null)
            {
                var name = SVI[k].name;
                if (IsPropertyReference(name))
                    // a dot inside parens, when there's no early-bound accessor,
                    // is an unresolved PD name
                    if (name.Contains('.'))
                        ++result;
            }

        return result;
    }

    internal object ResolvePropertyName(int level, object item, Type ownerType, object context)
    {
        //Debug.Assert(Helper.IsCallerOfType(typeof(PropertyPathWorker)));

        // if user told us explicitly what to use, use it
        var accessor = _earlyBoundPathParts[level];

        accessor ??= ResolvePropertyName(SVI[level].name, item, ownerType, context, false);

        return accessor;
    }

    internal IndexerParameterInfo[] ResolveIndexerParams(int level, object context)
    {
        var parameters = _earlyBoundPathParts[level] as IndexerParameterInfo[];

        parameters ??= ResolveIndexerParams(SVI[level].paramList, context, false);

        return parameters;
    }

    // PropertyPathWorker may choose to replace an indexer by a property
    internal void ReplaceIndexerByProperty(int level, string name)
    {
        SVI[level].name = name;
        SVI[level].propertyName = name;
        SVI[level].type = SourceValueType.Property;

        _earlyBoundPathParts[level] = null;
    }


    // parse the path to figure out what kind of
    // SourceValueInfo we're going to need
    private void PrepareSourceValueInfo(ITypeDescriptorContext typeDescriptorContext)
    {
        var parser = DataBindEngine.CurrentDataBindEngine.PathParser;
        SVI = parser.Parse(Path);

        if (SVI.Length == 0)
        {
            var detail = parser.Error;
            detail ??= Path;
            throw new InvalidOperationException(SR.Format(SR.PropertyPathSyntaxError, detail));
        }

        ResolvePathParts(typeDescriptorContext);
    }

    // "normalize" the path - i.e. load the PathParameters with the early-bound
    // accessors, and replace the corresponding parts of the path with
    // parameter references
    private void NormalizePath()
    {
        StringBuilder builder = new();
        PathParameterCollection parameters = new();

        for (var i = 0; i < SVI.Length; ++i)
        {
            switch (SVI[i].drillIn)
            {
                case DrillIn.Always:
                    builder.Append('/');
                    break;

                case DrillIn.Never:
                    if (SVI[i].type == SourceValueType.Property) builder.Append('.');
                    break;

                case DrillIn.IfNeeded:
                    break;
            }

            switch (SVI[i].type)
            {
                case SourceValueType.Property:
                    if (_earlyBoundPathParts[i] != null)
                    {
                        builder.Append('(');
                        builder.Append(parameters.Count.ToString(TypeConverterHelper.InvariantEnglishUS.NumberFormat));
                        builder.Append(')');

                        parameters.Add(_earlyBoundPathParts[i]);
                    }
                    else
                    {
                        builder.Append(SVI[i].name);
                    }

                    break;

                case SourceValueType.Indexer:
                    builder.Append('[');
                    if (_earlyBoundPathParts[i] != null)
                    {
                        var aryIPI = (IndexerParameterInfo[])_earlyBoundPathParts[i];
                        // the params should be at the very least a single empty string
                        Debug.Assert(aryIPI.Length > 0);
                        var j = 0;
                        while (true)
                        {
                            var info = aryIPI[j];
                            if (info.type != null)
                            {
                                builder.Append('(');
                                builder.Append(
                                    parameters.Count.ToString(TypeConverterHelper.InvariantEnglishUS.NumberFormat));
                                builder.Append(')');

                                parameters.Add(info.value);
                            }
                            else
                            {
                                builder.Append(info.value);
                            }

                            ++j;

                            if (j < aryIPI.Length)
                                builder.Append(',');
                            else
                                break;
                        }
                    }
                    else
                    {
                        builder.Append(SVI[i].name);
                    }

                    builder.Append(']');
                    break;

                case SourceValueType.Direct:
                    break;
            }
        }

        if (parameters.Count > 0)
        {
            _path = builder.ToString();
            SetPathParameterCollection(parameters);
        }
    }

    // set new parameter collection; update collection change notification handler
    private void SetPathParameterCollection(PathParameterCollection parameters)
    {
        _parameters?.CollectionChanged -= ParameterCollectionChanged;
        _parameters = parameters;
        _parameters?.CollectionChanged += ParameterCollectionChanged;
    }

    // path parameters were added/removed, update SourceValueInfo
    private void ParameterCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        PrepareSourceValueInfo(null);
    }


    // resolve the property names and path parameters early, if possible
    private void ResolvePathParts(ITypeDescriptorContext typeDescriptorContext)
    {
        var throwOnError = typeDescriptorContext != null;

        object context = null;

        if (typeDescriptorContext is TypeConvertContext typeConvertContext)
            context = typeConvertContext.ParserContext;

        context ??= typeDescriptorContext;
        _earlyBoundPathParts = new object[Length];

        for (var level = Length - 1; level >= 0; --level)
            if (SVI[level].type == SourceValueType.Property)
            {
                var name = SVI[level].name;
                if (IsPropertyReference(name))
                {
                    var accessor = ResolvePropertyName(name, null, null, context, throwOnError);
                    _earlyBoundPathParts[level] = accessor;

                    if (accessor != null) SVI[level].propertyName = GetPropertyName(accessor);
                }
                else
                {
                    SVI[level].propertyName = name;
                }
            }
            else if (SVI[level].type == SourceValueType.Indexer)
            {
                var indexerParams = ResolveIndexerParams(SVI[level].paramList, context, throwOnError);
                _earlyBoundPathParts[level] = indexerParams;
                SVI[level].propertyName = Binding.IndexerName;
            }
    }

    // resolve a single DP name
    private object ResolvePropertyName(string name, object item, Type ownerType, object context, bool throwOnError)
    {
        var propertyName = name;

        // first see if the name is an index into the parameter list
        if (IsParameterIndex(name, out var index))
        {
            if (0 <= index && index < PathParameters.Count)
            {
                var accessor = PathParameters[index];
                // always throw if the accessor isn't valid - this error cannot
                // be corrected later on.
                if (!IsValidAccessor(accessor))
                    throw new InvalidOperationException(SR.Format(SR.PropertyPathInvalidAccessor,
                        accessor != null ? accessor.GetType().FullName : "null"));

                return accessor;
            }

            if (throwOnError)
                throw new InvalidOperationException(SR.Format(SR.PathParametersIndexOutOfRange, index,
                    PathParameters.Count));
            return null;
        }

        // handle attached-property syntax:  (TypeName.PropertyName)
        if (IsPropertyReference(name))
        {
            name = name[1..^1];

            var lastIndex = name.LastIndexOf('.');
            if (lastIndex >= 0)
            {
                // attached property - get the owner type
                propertyName = name[(lastIndex + 1)..].Trim();
                var ownerName = name[..lastIndex].Trim();
                ownerType = GetTypeFromName(ownerName, context);
                if (ownerType == null && throwOnError)
                    throw new InvalidOperationException(SR.Format(SR.PropertyPathNoOwnerType, ownerName));
            }
            else
            {
                // simple name in parens - just strip the parens
                propertyName = name;
            }
        }

        if (ownerType != null)
        {
            // get an appropriate accessor from the ownerType and propertyName.
            // We prefer accessors in a certain order, defined below.
            object accessor;

            // 1. DependencyProperty on the given type.
            accessor = DependencyProperty.FromName(propertyName, ownerType);

            // 2. PropertyDescriptor from item's custom lookup.
            // When the item implements custom properties, we must use them.
            if (accessor == null && item is ICustomTypeDescriptor)
                accessor = TypeDescriptor.GetProperties(item)[propertyName];

            // 3a. PropertyInfo, when item exposes INotifyPropertyChanged.
            // 3b. PropertyInfo, when item is a DependencyObject (bug 1373351).
            // This uses less working set than PropertyDescriptor, and we don't need
            // the ValueChanged pattern.  (If item is a DO and wants to raise
            // change notifications, it should make the property a DP.)
            if (accessor == null &&
                (item is INotifyPropertyChanged || item is DependencyObject))
                accessor = GetPropertyHelper(ownerType, propertyName);

            // 4. PropertyDescriptor (obtain from item - this is reputedly
            // slower than obtaining from type, but the latter doesn't
            // discover properties obtained from TypeDescriptorProvider -
            // see bug 1713000).
            // This supports the WinForms ValueChanged pattern.
            if (accessor == null && item != null) accessor = TypeDescriptor.GetProperties(item)[propertyName];

            // 5. PropertyInfo.
            accessor ??= GetPropertyHelper(ownerType, propertyName);

            // 6. IDynamicMetaObjectProvider
            // This supports the DLR's dynamic objects
            if (accessor == null && SystemCoreHelper.IsIDynamicMetaObjectProvider(item))
                accessor = SystemCoreHelper.NewDynamicPropertyAccessor(item.GetType(), propertyName);

            if (accessor == null && throwOnError)
                throw new InvalidOperationException(SR.Format(SR.PropertyPathNoProperty, ownerType.Name, propertyName));

            return accessor;
        }

        return null;
    }

    private PropertyInfo GetPropertyHelper(Type ownerType, string propertyName)
    {
        PropertyInfo result = null;
        var enumerateBaseClasses = false;
        var returnIndexerProperty = false;

        try
        {
            result = ownerType.GetProperty(propertyName,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        }
        catch (AmbiguousMatchException)
        {
            // this happens when ownerType hides a base class property with 'new'
            // (it also happens by mistake when a non-generic class overrides
            // a generic base class property - see DDB 105201).
            // We'll resolve this by returning the most specific property.
            enumerateBaseClasses = true;
        }

        if (enumerateBaseClasses)
            try
            {
                for (result = null; result == null && ownerType != null; ownerType = ownerType.BaseType)
                    result = ownerType.GetProperty(propertyName,
                        BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public);
            }
            catch (AmbiguousMatchException)
            {
                // if a single class declares the property twice, it must be
                // an indexed property (with different index parameters)
                returnIndexerProperty = true;
            }

        if (PropertyPathWorker.IsIndexedProperty(result))
            // the property is indexed (this can't happen in C#, but can in VB)
            returnIndexerProperty = true;

        if (returnIndexerProperty) result = IndexerPropertyInfo.Instance;

        return result;
    }

    // resolve indexer parameters
    private IndexerParameterInfo[] ResolveIndexerParams(FrugalObjectList<IndexerParamInfo> paramList, object context,
        bool throwOnError)
    {
        var args = new IndexerParameterInfo[paramList.Count];
        for (var i = 0; i < args.Length; ++i)
            if (string.IsNullOrEmpty(paramList[i].parenString))
            {
                // no paren string "foo" - value is (uninterpreted) value string
                args[i].value = paramList[i].valueString;
            }
            else if (string.IsNullOrEmpty(paramList[i].valueString))
            {
                // no value string "(2)" - value comes from PathParameter list
                if (int.TryParse(paramList[i].parenString.Trim(),
                        NumberStyles.Integer,
                        TypeConverterHelper.InvariantEnglishUS.NumberFormat,
                        out var index))
                {
                    if (0 <= index && index < PathParameters.Count)
                    {
                        var value = PathParameters[index];
                        if (value != null)
                        {
                            args[i].value = value;
                            args[i].type = value.GetType();
                        }
                        else if (throwOnError)
                        {
                            // info.value will still be "(n)"
                            throw new InvalidOperationException(SR.Format(SR.PathParameterIsNull, index));
                        }
                    }
                    else if (throwOnError)
                    {
                        throw new InvalidOperationException(SR.Format(SR.PathParametersIndexOutOfRange, index,
                            PathParameters.Count));
                    }
                }
                else
                {
                    // parens didn't hold an integer "(abc)" - value is (uninterpreted) paren string
                    // [this could be considered an error, but the original code
                    // treated it like this, so to preserve compatibility...]
                    args[i].value = $"({paramList[i].parenString})";
                }
            }
            else
            {
                // both strings appear "(Double)3.14159" - value is type-converted from value string
                args[i].type = GetTypeFromName(paramList[i].parenString, context);
                if (args[i].type != null)
                {
                    var value = GetTypedParamValue(paramList[i].valueString.Trim(), args[i].type, throwOnError);
                    if (value != null)
                    {
                        args[i].value = value;
                    }
                    else
                    {
                        if (throwOnError)
                            throw new InvalidOperationException(SR.Format(SR.PropertyPathIndexWrongType,
                                paramList[i].parenString, paramList[i].valueString));
                        args[i].type = null;
                    }
                }
                else
                {
                    // parens didn't hold a type name "(abc)xyz" - value is (uninterpreted) string
                    // [this could be considered an error, but the original code
                    // treated it like this, so to preserve compatibility...]
                    args[i].value = $"({paramList[i].parenString}){paramList[i].valueString}";
                }
            }

        return args;
    }

    private object GetTypedParamValue(string param, Type type, bool throwOnError)
    {
        object value = null;
        if (type == typeof(string))
            return param;

        var tc = TypeDescriptor.GetConverter(type);

        if (tc != null && tc.CanConvertFrom(typeof(string)))
            try
            {
                value = tc.ConvertFromString(null, CultureInfo.InvariantCulture,
                    param);
                // technically the converter can return null as a legitimate
                // value.  In practice, this seems always to be a sign that
                // the conversion didn't work (often because the converter
                // reverts to the default behavior - returning null).  So
                // we treat null as an "error", and keep trying for something
                // better.  (See bug 861966)
            }
            // catch all exceptions.  We simply want to move on to the next
            // candidate indexer.
            catch (Exception ex)
            {
                if (CriticalExceptions.IsCriticalApplicationException(ex) || throwOnError)
                    throw;
            }
            catch
            {
                if (throwOnError)
                    throw;
            }

        if (value == null && type.IsAssignableFrom(typeof(string))) value = param;
        return value;
    }


    // Return the type named by the given name
    private Type GetTypeFromName(string name, object context)
    {
        // use the parser context, if available.  This allows early resolution.
        // bchapman 5/8/2009 - I believe with System.Xaml there is never an old parserContext here.
        // But cannot be sure.
        if (context is ParserContext parserContext)
        {
            // Find the namespace prefix
            string nsPrefix;
            var nsIndex = name.IndexOf(':');
            if (nsIndex == -1)
            {
                nsPrefix = string.Empty;
            }
            else
            {
                // Found a namespace prefix separator, so create replacement _pathString.
                // String processing - split "foons" from "BarClass.BazProp"
                nsPrefix = name[..nsIndex].TrimEnd();
                name = name[(nsIndex + 1)..].TrimStart();
            }

            // Find the namespace URI, even if its the default one
            var namespaceURI = parserContext.XmlnsDictionary[nsPrefix];
            if (namespaceURI == null) throw new ArgumentException(SR.Format(SR.ParserPrefixNSProperty, nsPrefix, name));

            var typeAndSerializer = parserContext.XamlTypeMapper.GetTypeOnly(namespaceURI, name);

            return typeAndSerializer?.ObjectType;
        }

        if (context is IServiceProvider)
            if ((context as IServiceProvider).GetService(typeof(IXamlTypeResolver)) is IXamlTypeResolver xtr)
                return xtr.Resolve(name);

        if (context is IValueSerializerContext serializerContext)
        {
            var typeSerializer = ValueSerializer.GetSerializerFor(typeof(Type), serializerContext);
            if (typeSerializer != null)
                return typeSerializer.ConvertFromString(name, serializerContext) as Type;
        }

        // if there's no parser or serializer context, use the tree context
        var hostElement = context as DependencyObject;
        if (hostElement == null)
        {
            if (FrameworkCompatibilityPreferences.TargetsDesktop_V4_0)
                // WPF "OneTime" Data binding can work inconsistently when running
                // a .NET 4 application on .NET 4.5 compared to running it on .NET 4
                // app targets 4.0, so return null, for compat 
                return null;

            hostElement = new DependencyObject(); // at least pick up the default namespaces
        }

        var wpfSharedSchemaContext = XamlReader.BamlSharedSchemaContext;
        var type = wpfSharedSchemaContext.ResolvePrefixedNameWithAdditionalWpfSemantics(name, hostElement);
        return type;
    }

    // return true if the name has the form:  (property)
    internal static bool IsPropertyReference(string name)
    {
        return name != null && name.Length > 1 && name[0] == '(' && name[^1] == ')';
    }

    // return true if the name has the form:  (nnn)
    internal static bool IsParameterIndex(string name, out int index)
    {
        ReadOnlySpan<char> toParse;
        if (IsPropertyReference(name))
        {
            toParse = name.AsSpan(1, name.Length - 2);
        }
        else
        {
            index = -1;
            return false;
        }

        return int.TryParse(toParse,
            NumberStyles.Integer,
            TypeConverterHelper.InvariantEnglishUS.NumberFormat,
            out index);
    }

    // determine if an object is one of the accessors we support
    private static bool IsValidAccessor(object accessor)
    {
        return accessor is DependencyProperty or
            PropertyInfo or
            PropertyDescriptor or
            DynamicObjectAccessor;
    }

    // determine the name of an accessor
    private static string GetPropertyName(object accessor)
    {
        PropertyInfo pi;

        if (accessor is DependencyProperty dp)
            return dp.Name;
        if ((pi = accessor as PropertyInfo) != null)
            return pi.Name;
        if (accessor is PropertyDescriptor pd)
            return pd.Name;
        if (accessor is DynamicObjectAccessor doa)
            return doa.PropertyName;
        Invariant.Assert(false, "Unknown accessor type");
        return null;
    }

    private class PathParameterCollection : ObservableCollection<object>
    {
        public PathParameterCollection()
        {
        }

        public PathParameterCollection(object[] parameters)
        {
            var items = Items;
            foreach (var o in parameters) items.Add(o);
        }
    }
}