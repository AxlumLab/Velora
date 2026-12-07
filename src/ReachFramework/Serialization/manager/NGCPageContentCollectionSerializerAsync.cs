// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


    Abstract:
        This file contains the definition of a class that defines
        the common functionality required to serialize a
        PageContentCollection

--*/
using System.Collections;

namespace System.Windows.Xps.Serialization
{
    internal class NgcPageContentCollectionSerializerAsync :
                   NGCSerializerAsync
    {
        #region Constructor

        public
        NgcPageContentCollectionSerializerAsync(
            PackageSerializationManager manager
            ):
        base(manager)
        {

        }

        #endregion Constructor

        #region Public Mehods

        public
        override
        void
        AsyncOperation(
            NGCSerializerContext context
            )
        {
            if(context == null)
            {

            }

            switch (context.Action)
            {
                case SerializerAction.endPersistObjectData:
                {
                    EndPersistObjectData();
                    break;
                }

                case SerializerAction.serializeNextPageContent:
                {
                    NgcPageContentCollectionSerializerContext thisContext =
                    context as NgcPageContentCollectionSerializerContext;

                    if(thisContext != null)
                    {
                        SerializeNextPageContent(thisContext.Enumerator,
                                                 thisContext.ObjectContext);
                    }

                    break;
                }

                default:
                {
                    base.AsyncOperation(context);
                    break;
                }
            }
        }


        #endregion

        #region Internal Methods

        internal
        override
        void
        PersistObjectData(
            SerializableObjectContext   serializableObjectContext
            )
        {
            ArgumentNullException.ThrowIfNull(serializableObjectContext);

            IEnumerable enumerableObject = serializableObjectContext.TargetObject as IEnumerable;

            if (enumerableObject == null)
            {
                throw new XpsSerializationException(SR.Format(SR.MustBeOfType, "serializableObjectContext.TargetObject", typeof(IEnumerable)));
            }

            //
            // Serialize the PageContent Items contained within the collection
            //
            SerializePageContents(serializableObjectContext);
        }

        internal
        override
        void
        EndPersistObjectData(
            )
        {
            //
            // do nothing in this stage
            //
        }

        #endregion Internal Methods

        #region Private Methods

        private
        void
        SerializePageContents(
            SerializableObjectContext   serializableObjectContext
            )
        {
            //
            // Serialize each PageContent in PageContentColleciton
            //
            IEnumerator enumerator = ((IEnumerable)serializableObjectContext.TargetObject).GetEnumerator();
            enumerator.Reset();

            NgcPageContentCollectionSerializerContext
            context = new NgcPageContentCollectionSerializerContext(this,
                                                                    serializableObjectContext,
                                                                    enumerator,
                                                                    SerializerAction.serializeNextPageContent);

            ((NgcSerializationManagerAsync)SerializationManager).OperationStack.Push(context);
        }

       private
       void
       SerializeNextPageContent(
           IEnumerator                 enumerator,
           SerializableObjectContext   serializableObjectContext
           )
       {
           if(enumerator.MoveNext())
           {

               NgcPageContentCollectionSerializerContext
               context = new NgcPageContentCollectionSerializerContext(this,
                                                                       serializableObjectContext,
                                                                       enumerator,
                                                                       SerializerAction.serializeNextPageContent);


               ((NgcSerializationManagerAsync)SerializationManager).OperationStack.Push(context);

               object pageContent = enumerator.Current;

               SerializePageContent(pageContent);
           }
       }

        private
        void
        SerializePageContent(
            object pageContent
            )
        {
            ReachSerializer serializer = SerializationManager.GetSerializer(pageContent);

            if(serializer!=null)
            {
                serializer.SerializeObject(pageContent);
            }
            else
            {
                throw new XpsSerializationException(SR.ReachSerialization_NoSerializer);
            }
        }

        #endregion Private Methods
    };

    internal class NgcPageContentCollectionSerializerContext :
                   NGCSerializerContext
    {
        public
        NgcPageContentCollectionSerializerContext(
            NGCSerializerAsync          serializer,
            SerializableObjectContext   objectContext,
            IEnumerator                 enumerator,
            SerializerAction            action
            ):
            base(serializer,objectContext,action)
        {
            this._enumerator = enumerator;
        }


        public
        IEnumerator
        Enumerator
        {
            get
            {
                return _enumerator;
            }
        }

        private
        IEnumerator     _enumerator;
    };
}
