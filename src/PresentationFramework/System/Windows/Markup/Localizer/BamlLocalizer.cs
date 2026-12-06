// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//  Contents:  BamlLocalizer class, part of Baml Localization API
//

using System.IO;
using MS.Internal.Globalization;

namespace System.Windows.Markup.Localizer;

public class BamlLocalizer
{
    private readonly BamlTreeMap _bamlTreeMap;
    private readonly BamlTree _tree;

    public BamlLocalizer(Stream source) : this(source, null)
    {
    }

    public BamlLocalizer(
        Stream source,
        BamlLocalizabilityResolver resolver
    ) : this(source, resolver, null)
    {
    }

    public BamlLocalizer(
        Stream source,
        BamlLocalizabilityResolver resolver,
        TextReader comments
    )
    {
        ArgumentNullException.ThrowIfNull(source);

        _tree = BamlResourceDeserializer.LoadBaml(source);

        // create a Baml Localization Enumerator
        _bamlTreeMap = new BamlTreeMap(this, _tree, resolver, comments);
    }

    public BamlLocalizationDictionary ExtractResources()
    {
        return _bamlTreeMap.LocalizationDictionary.Copy();
    }

    public void UpdateBaml(
        Stream target,
        BamlLocalizationDictionary updates
    )
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(updates);

        // we duplicate the internal baml tree here because 
        // we will need to modify the tree to do generation
        // UpdateBaml can be called multiple times
        var _duplicateTree = _tree.Copy();
        _bamlTreeMap.EnsureMap();

        // Udpate the tree
        BamlTreeUpdater.UpdateTree(
            _duplicateTree,
            _bamlTreeMap,
            updates
        );

        // Serialize the tree into Baml
        BamlResourceSerializer.Serialize(
            this,
            _duplicateTree,
            target
        );
    }

    public event BamlLocalizerErrorNotifyEventHandler ErrorNotify;

    protected virtual void OnErrorNotify(BamlLocalizerErrorNotifyEventArgs e)
    {
        var handler = ErrorNotify;
        if (handler != null) handler(this, e);
    }

    internal void RaiseErrorNotifyEvent(BamlLocalizerErrorNotifyEventArgs e)
    {
        OnErrorNotify(e);
    }
}

public delegate void BamlLocalizerErrorNotifyEventHandler(object sender, BamlLocalizerErrorNotifyEventArgs e);