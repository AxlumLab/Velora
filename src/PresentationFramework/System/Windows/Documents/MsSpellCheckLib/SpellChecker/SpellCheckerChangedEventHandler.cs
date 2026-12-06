// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using ISpellChecker = System.Windows.Documents.MsSpellCheckLib.RCW.ISpellChecker;
using ISpellCheckerChangedEventHandler = System.Windows.Documents.MsSpellCheckLib.RCW.ISpellCheckerChangedEventHandler;

//
// Description: An implementation of ISpellCheckerChangedEventHandler
//              that is exposed by MsSpellCheckLib.RCW. 
//
//              An instance of SpellCheckerChangedEventHandler can be used 
//              to register with an ISpellChecker instance for receiving change 
//              callbacks and propagating it to managed listeners. 
//

namespace System.Windows.Documents
{
    namespace MsSpellCheckLib
    {
        internal partial class SpellChecker
        {
            private class SpellCheckerChangedEventHandler : ISpellCheckerChangedEventHandler
            {

                private SpellCheckerChangedEventArgs _eventArgs;
                private SpellChecker _spellChecker;


                internal SpellCheckerChangedEventHandler(SpellChecker spellChecker)
                {
                    _spellChecker = spellChecker;
                    _eventArgs = new SpellCheckerChangedEventArgs(_spellChecker);
                }


                public void Invoke(ISpellChecker sender)
                {
                    if (sender == _spellChecker?._speller?.Value)
                    {
                        _spellChecker?.OnChanged(_eventArgs);
                    }
                }

            }
        }
    }
}