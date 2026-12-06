// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   Attributes used by parser for Avalon
//

using System.Collections;
using System.ComponentModel;
using System.Reflection;
#if !PBTCOMPILER

#endif

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

#if PBTCOMPILER
internal sealed class XmlAttributeProperties
#else
public sealed class XmlAttributeProperties
#endif
{
#if !PBTCOMPILER

    // This is a dummy contructor to prevent people 
    // from being able to instantiate this class
    private XmlAttributeProperties()
    {
    }

    static XmlAttributeProperties()
    {
        XmlSpaceProperty =
            DependencyProperty.RegisterAttached("XmlSpace", typeof(string), typeof(XmlAttributeProperties),
                new FrameworkPropertyMetadata("default"));

        XmlnsDictionaryProperty =
            DependencyProperty.RegisterAttached("XmlnsDictionary", typeof(XmlnsDictionary),
                typeof(XmlAttributeProperties),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

        XmlnsDefinitionProperty =
            DependencyProperty.RegisterAttached("XmlnsDefinition", typeof(string), typeof(XmlAttributeProperties),
                new FrameworkPropertyMetadata(XamlReaderHelper.DefinitionNamespaceURI,
                    FrameworkPropertyMetadataOptions.Inherits));

        XmlNamespaceMapsProperty =
            DependencyProperty.RegisterAttached("XmlNamespaceMaps", typeof(Hashtable), typeof(XmlAttributeProperties),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
    }

#if Lookups
    public static string LookupNamespace(DependencyObject elem, string prefix)
    {
        if (elem == null)
        {
            throw new ArgumentNullException( "elem" ); 
        }
        if (prefix == null)
        {
            throw new ArgumentNullException( "prefix" ); 
        }

        // Walk up the parent chain until one of the parents has the passed prefix in 
        // its xmlns dictionary, or until a null parent is reached.
        XmlnsDictionary d = GetXmlnsDictionary(elem);
        while ((null == d || null == d[prefix]) && null != elem)
        {
            elem = LogicalTreeHelper.GetParent(elem);
            if (elem != null)
            {
                d = GetXmlnsDictionary(elem);
            }
        }
        
        if (null != d)
        {
            return d[prefix];
        }
        else
        {
            return null;
        }
    }

    public static string LookupPrefix(DependencyObject elem, string uri)
    {
        DependencyObject oldElem = elem;
        if (elem == null)
        {
            throw new ArgumentNullException( "elem" ); 
        }
        if (uri == null)
        {
            throw new ArgumentNullException( "uri" ); 
        }

        // Following the letter of the specification, the default namespace should take 
        // precedence in the case of redundancy, so we check that first.
        if (DefaultNamespace(elem) == uri) 
            return string.Empty;

        while (null != elem)
        {
            XmlnsDictionary d = GetXmlnsDictionary(elem);
            if (null != d)
            {
                // Search through all key/value pairs in the dictionary
                foreach (DictionaryEntry e in d)
                {
                    if ((string)e.Value == uri && LookupNamespace(oldElem, (string)e.Key) == uri)
                    {
                        return (string)e.Key;
                    }
                }
            }
            elem = LogicalTreeHelper.GetParent(elem);
        }
        return null;
    }

    // Get the Default Namespace same as LookupNamespace(e,String.Empty);
    public static string DefaultNamespace(DependencyObject e)
    {
        return LookupNamespace(e, string.Empty);
    }
#endif


    [Browsable(false)] [Localizability(LocalizationCategory.NeverLocalize)]
    public static readonly DependencyProperty XmlSpaceProperty;

    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static string GetXmlSpace(DependencyObject dependencyObject)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        return (string)dependencyObject.GetValue(XmlSpaceProperty);
    }

    public static void SetXmlSpace(DependencyObject dependencyObject, string value)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        dependencyObject.SetValue(XmlSpaceProperty, value);
    }

    [Browsable(false)] public static readonly DependencyProperty XmlnsDictionaryProperty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static XmlnsDictionary GetXmlnsDictionary(DependencyObject dependencyObject)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        return (XmlnsDictionary)dependencyObject.GetValue(XmlnsDictionaryProperty);
    }

    public static void SetXmlnsDictionary(DependencyObject dependencyObject, XmlnsDictionary value)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        if (!dependencyObject.IsSealed) dependencyObject.SetValue(XmlnsDictionaryProperty, value);
    }

    [Browsable(false)] public static readonly DependencyProperty XmlnsDefinitionProperty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static string GetXmlnsDefinition(DependencyObject dependencyObject)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        return (string)dependencyObject.GetValue(XmlnsDefinitionProperty);
    }

    public static void SetXmlnsDefinition(DependencyObject dependencyObject, string value)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        dependencyObject.SetValue(XmlnsDefinitionProperty, value);
    }

    [Browsable(false)] public static readonly DependencyProperty XmlNamespaceMapsProperty;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static Hashtable GetXmlNamespaceMaps(DependencyObject dependencyObject)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        return (Hashtable)dependencyObject.GetValue(XmlNamespaceMapsProperty);
    }

    public static void SetXmlNamespaceMaps(DependencyObject dependencyObject, Hashtable value)
    {
        if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));

        dependencyObject.SetValue(XmlNamespaceMapsProperty, value);
    }


#else
    private XmlAttributeProperties()
    {
    }

#endif // temporal PBT


    // Return the setter method info for XmlSpace
    internal static MethodInfo XmlSpaceSetter
    {
        get
        {
            if (_xmlSpaceSetter == null)
                _xmlSpaceSetter = typeof(XmlAttributeProperties).GetMethod("SetXmlSpace",
                    BindingFlags.Public | BindingFlags.Static);
            return _xmlSpaceSetter;
        }
    }

    // These are special attributes that aren't mapped like other properties
    internal static readonly string XmlSpaceString = "xml:space";
    internal static readonly string XmlLangString = "xml:lang";
    internal static readonly string XmlnsDefinitionString = "xmlns";
    private static MethodInfo _xmlSpaceSetter;
}