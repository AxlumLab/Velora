// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


/***************************************************************************\
*
*
* A SoundPlayerAction causes a sound to be played in response to a trigger.
*
*
\***************************************************************************/

using System.IO;
using System.Threading.Tasks;
using System.Windows.Navigation;
using System.Windows.Threading;
using MS.Internal;
// DefaultValueAttribute
#if !WPF_XPLAT
using System.Media;
#endif

namespace System.Windows.Controls;

public class SoundPlayerAction : TriggerAction, IDisposable
{
    public void Dispose()
    {
#if !WPF_XPLAT
       m_player?.Dispose();
#endif
    }


    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            "Source",
            typeof(Uri),
            typeof(SoundPlayerAction),
            new FrameworkPropertyMetadata(
                OnSourceChanged));

    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var soundPlayerAction = (SoundPlayerAction)d;

        soundPlayerAction.OnSourceChangedHelper((Uri)e.NewValue);
    }

    // To avoid blocking the UI thread, SoundPlayerAction performs an asynchronous
    // download of the WebResponse and later, the response Stream.  However,
    // PackWebRequest does not support the asynchonous Begin/EndGetResponse pattern.
    // To work around this, we use our own asynchronous worker pool thread,
    // and then use the regular synchronous WebRequest.GetResponse() method.
    // Once we obtain the WebResponse, we will use SoundPlayer's async API
    // to download the content of the stream.
    private void OnSourceChangedHelper(Uri newValue)
    {
        if (newValue == null || newValue.IsAbsoluteUri)
            m_lastRequestedAbsoluteUri = newValue;
        else
            // When we are given a relative Uri path, expand to an absolute Uri by resolving
            // it against the Application's base Uri.  This would typically return a Pack Uri.
            m_lastRequestedAbsoluteUri =
                BaseUriHelper.GetResolvedUri(BaseUriHelper.BaseUri, newValue);

        // Invalidate items that depend on the Source uri
#if !WPF_XPLAT
       m_player = null;
       m_playRequested = false;  // Suppress earlier requests to Play the sound
#endif

        if (m_streamLoadInProgress)
            // There is already a worker thread downloading the previous URI stream,
            // or the SoundPlayer is copying the stream into its buffer.  Make a note
            // that the URI has been changed and we will have to reload everything.
            m_uriChangedWhileLoadingStream = true;
        else
            BeginLoadStream();
    }

    internal sealed override void Invoke(FrameworkElement el,
        FrameworkContentElement ctntEl,
        Style targetStyle,
        FrameworkTemplate targetTemplate,
        long layer)
    {
        PlayWhenLoaded();
    }

    internal sealed override void Invoke(FrameworkElement el)
    {
        PlayWhenLoaded();
    }

    private void PlayWhenLoaded()
    {
#if !WPF_XPLAT
       if (m_streamLoadInProgress)
       {
           m_playRequested = true;
       }
       else if (m_player != null)
       {
           // If the Player has not yet loaded, m_streamLoadInProgress must be true
           Debug.Assert(m_player.IsLoadCompleted);

           m_player.Play();
       }
#endif
    }


    private void BeginLoadStream()
    {
        if (m_lastRequestedAbsoluteUri != null) // Only reload if the new source is non-null
        {
            m_streamLoadInProgress = true;

            // Step 1: Perform an asynchronous load of the WebResponse and its associated Stream
            Task.Run(() =>
            {
                var result = WpfWebRequestHelper.CreateRequestAndGetResponseStream(m_lastRequestedAbsoluteUri);
                LoadStreamCallback(result);
            });
        }
    }

    private delegate Stream LoadStreamCaller(Uri uri);

    private Stream LoadStreamAsync(Uri uri)
    {
        return WpfWebRequestHelper.CreateRequestAndGetResponseStream(uri);
    }

    private void LoadStreamCallback(Stream asyncResult)
    {
        // Now have the UI thread regain control and initialize the SoundPlayer
        DispatcherOperationCallback loadStreamCompletedCaller = OnLoadStreamCompleted;

        Dispatcher.BeginInvoke(DispatcherPriority.Normal, loadStreamCompletedCaller, asyncResult);
    }

    private object OnLoadStreamCompleted(object asyncResultArg)
    {
        var newStream = (Stream)asyncResultArg;

        if (m_uriChangedWhileLoadingStream) // The source URI was changed, redo Stream loading
        {
            m_uriChangedWhileLoadingStream = false;
            newStream?.Dispose();
            BeginLoadStream();
        }
        else // We loaded the Stream, begin buffering it
        {
#if !WPF_XPLAT
           if (m_player == null)
           {
               m_player = new SoundPlayer((Stream)newStream);
           }
           else
           {
               m_player.Stream = (Stream)newStream;
           }
           m_player.LoadCompleted += new AsyncCompletedEventHandler(OnSoundPlayerLoadCompleted);
           m_player.LoadAsync();  // Begin preloading the stream into SoundPlayer's local buffer
#else
            newStream?.Dispose();
#endif
        }

        return null;
    }

#if !WPF_XPLAT
    private void OnSoundPlayerLoadCompleted(Object sender, AsyncCompletedEventArgs e)
    {
        if (Object.ReferenceEquals(m_player, sender))
        {
            Debug.Assert(m_player.IsLoadCompleted);

            if (m_uriChangedWhileLoadingStream)  // The source URI was changed, redo Stream loading again
            {
                m_player = null;
                m_uriChangedWhileLoadingStream = false;
                BeginLoadStream();
            }
            else
            {
                m_streamLoadInProgress = false;

                if (m_playRequested)  // URI is correct, m_player is ready, play it if requested
                {
                    m_playRequested = false;
                    m_player.Play();
                }
            }
        }
    }


    private SoundPlayer m_player;
#endif
    private Uri m_lastRequestedAbsoluteUri;

    private bool m_streamLoadInProgress;
#if !WPF_XPLAT
    private bool m_playRequested;
#endif
    private bool m_uriChangedWhileLoadingStream;
}