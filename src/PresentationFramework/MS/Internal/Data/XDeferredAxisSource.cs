// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Proxy for XLinq's XDeferredAxis class
//

/***************************************************************************\
    When binding to XLinq, a path like "Elements[Book]" natively returns an
    object of type XDeferredAxis<XElement>, an IEnumerable whose enumerator
    lists all the children with tagname "Book".  There are two problems with this:

    1. Every call to GetValue returns a new XDeferredAxis, even if no changes
        have occurred in the Xml tree.  There is no single object that represents
        "the children named 'Book'", which leads to confusion with collection views,
        sorting, filtering, grouping, etc.

    2. XDeferredAxis does not support collection change notifications.  This leads
        to problems when adding or removing nodes from the Xml tree.

    To work around these problems, we intercept calls to GetValue and return
    an XDeferredAxisSource instead.  We cache this result in the ValueTable, which
    solves (1).  XDeferredAxisSource's indexer return an ObservableCollection,
    which solves (2).  At each request to GetValue, we update the contents of
    the ObservableCollection, raising an Add or Remove event if possible, or a
    Reset if the contents have changed more violently.

    The trick is to do this all without actually mentioning XElement, XDeferredAxis,
    or other XLinq-defined types in the code, since we cannot take a build
    dependency on XLinq.  Reflection saves the day.
\***************************************************************************/

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
// ReadOnlyObservableCollection
// HybridDictionary
// PropertyDescriptor
// CultureInfo

// MemberInfo, PropertyInfo, etc.

namespace MS.Internal.Data;

internal sealed class XDeferredAxisSource
{
    private const string FullCollectionKey = "%%FullCollection%%"; // not a legal XML tag name

    private readonly WeakReference _component; // the XElement of interest
    private readonly PropertyDescriptor _propertyDescriptor; // the PD to obtain its elements or descendants
    private readonly HybridDictionary _table; // table of results:  string -> <XDA, DC, Collection>

    internal XDeferredAxisSource(object component, PropertyDescriptor pd)
    {
        _component = new WeakReference(component);
        _propertyDescriptor = pd;
        _table = new HybridDictionary();
    }

    public IEnumerable this[string name]
    {
        get
        {
            var record = (Record)_table[name];

            if (record == null)
            {
                var component = _component.Target;
                if (component == null)
                    return null;

                // initialize a new DC with the result of enumerating the
                // XElement's children or descendants.  We have to re-fetch
                // the XElement's property because XLinq's implementation
                // throws if we query the same indexer with different
                // arguments.
                var xda = _propertyDescriptor.GetValue(component) as IEnumerable;

                if (xda != null && name != FullCollectionKey)
                {
                    // call xelement.Elements[name] via reflection.  We know that
                    // xda really has type XDeferredAxis<T>, which has only one
                    // indexer (the one we want), so we use aryMembers[0] without
                    // much checking.  If XLinq changes their code, this could break.
                    var aryMembers = xda.GetType().GetDefaultMembers();
                    Debug.Assert(aryMembers.Length == 1, "XLinq changed XDeferredAxis to have more than one indexer");
                    var pi = aryMembers.Length > 0 ? aryMembers[0] as PropertyInfo : null;
                    xda = pi == null
                        ? null
                        : pi.GetValue(xda,
                                BindingFlags.GetProperty, null,
                                [name],
                                CultureInfo.InvariantCulture)
                            as IEnumerable;
                }

                record = new Record(xda);
                _table[name] = record;
            }
            else
            {
                // at each query, update the ObservableCollection to agree with
                // the current contents of the XDeferredAxis, raising appropriate
                // collection change events.
                record.DC.Update(record.XDA);
            }

            return record.Collection;
        }
    }

    internal IEnumerable FullCollection => this[FullCollectionKey];

    private class Record
    {
        public Record(IEnumerable xda)
        {
            XDA = xda;
            if (xda != null)
            {
                DC = new DifferencingCollection(xda);
                Collection = new ReadOnlyObservableCollection<object>(DC);
            }
        }

        public IEnumerable XDA { get; }

        public DifferencingCollection DC { get; }

        public ReadOnlyObservableCollection<object> Collection { get; }
    }
}