// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.IO.Packaging;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

public class MediaClock :
    Clock
{
    private MediaPlayer _mediaPlayer;

    protected internal MediaClock(MediaTimeline media)
        : base(media)
    {
    }


    public new MediaTimeline Timeline => (MediaTimeline)base.Timeline;


    internal override bool NeedsTicksWhenActive => true;

    internal MediaPlayer Player
    {
        get => _mediaPlayer;
        set
        {
            var oldPlayer = _mediaPlayer;
            var newPlayer = value;

            // avoid inifite loops
            if (newPlayer != oldPlayer)
            {
                _mediaPlayer = newPlayer;

                // Disassociate the old player
                oldPlayer?.Clock = null;

                // Associate the new player
                if (newPlayer != null)
                {
                    newPlayer.Clock = this;

                    var baseUri = ((IUriContext)Timeline).BaseUri;

                    Uri toPlay = null;

                    // ignore pack URIs for now (see work items 45396 and 41636)
                    if (baseUri != null
                        && baseUri.Scheme != PackUriHelper.UriSchemePack
                        && !Timeline.Source.IsAbsoluteUri)
                        toPlay = new Uri(baseUri, Timeline.Source);
                    else
                        //
                        // defaults to app domain base if Timeline.Source is
                        // relative
                        //
                        toPlay = Timeline.Source;

                    // we need to sync to the current state of the clock
                    newPlayer.SetSource(toPlay);

                    SpeedChanged();
                }
            }
        }
    }


    protected override bool GetCanSlip()
    {
        return true;
    }

    protected override TimeSpan GetCurrentTimeCore()
    {
        if (_mediaPlayer != null) return _mediaPlayer.Position;

        // Otherwise use base implementation
        return base.GetCurrentTimeCore();
    }

    protected override void Stopped()
    {
        // Only perform the operation if we're controlling a player
        if (_mediaPlayer != null)
        {
            _mediaPlayer.SetSpeedRatio(0);
            _mediaPlayer.SetPosition(TimeSpan.FromTicks(0));
        }
    }

    protected override void SpeedChanged()
    {
        Sync();
    }

    protected override void DiscontinuousTimeMovement()
    {
        Sync();
    }

    private void Sync()
    {
        // Only perform the operation if we're controlling a player
        if (_mediaPlayer != null)
        {
            var currentSpeedProperty = CurrentGlobalSpeed;
            var currentSpeedValue = currentSpeedProperty ?? 0;

            var currentTimeProperty = CurrentTime;
            var currentTimeValue = currentTimeProperty ?? TimeSpan.Zero;

            // If speed was potentially changed to 0, make sure we set media's speed to 0 (e.g. pause) before
            // setting the position to the target frame.  Otherwise, the media's scrubbing mechanism would
            // not work correctly, because scrubbing requires media to be paused by the time it is seeked.
            if (currentSpeedValue == 0)
            {
                _mediaPlayer.SetSpeedRatio(currentSpeedValue);
                _mediaPlayer.SetPosition(currentTimeValue);
            }
            else
            {
                // In the case where speed != 0, we first want to set the position and then the speed.
                // This is because if we were previously paused, we want to be at the right position
                // before we begin to play.
                _mediaPlayer.SetPosition(currentTimeValue);
                _mediaPlayer.SetSpeedRatio(currentSpeedValue);
            }
        }
    }
}