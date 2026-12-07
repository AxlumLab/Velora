# Animation scheduling and theme audit

Animation invalidation belongs to the Dispatcher-local MediaContext. A
VeloraPresentationSource subscribes to that instance and owns its timer. Timer
callbacks are marshalled back to the source Dispatcher before touching rendering
state. Cancelling a timer also changes its generation, rejecting callbacks that
already left the backend queue, including across a rapid hide/show cycle.

Hide, non-drawable surface notifications and disposal cancel the source timer.
Late redraw events do not tick animations or present frames while suspended.
Show and surface restoration query the current MediaContext for outstanding
animation work; a source only rearms its timer when work remains. Animation time
itself retains WPF's Dispatcher-wide wall-clock semantics: hiding one window
does not pause another window's timelines on the same Dispatcher. Showing again
catches the hidden window up to the current clock time.

The winit bridge detects Occluded, zero-size and minimized surfaces, including
checks on focus/redraw events. It retains the last positive surface dimensions.
The existing native resize callback carries the unavailable notification as a
zero size; the managed backend translates this into OnRenderabilityChanged and
does not pass zero sizes to arbitrary rendering consumers. Restoration uses the
retained valid metrics. Native minimized-state availability follows winit's
platform support.

AllThemesInteractiveAuditTests extends the eleven existing theme cases with
Button hover/press/disable, CheckBox checked/indeterminate and a multi-frame
Slider drag. Declared native VSM states and supported animation endpoints are
asserted; trigger-only templates retain real property/interaction assertions.
A separate probe under each theme exercises DoubleAnimation, ColorAnimation,
ObjectAnimationUsingKeyFrames and explicit/generated VisualTransition completion without
replacing the official control templates. Every interaction settles against
GetNextTickNeeded and checks that the source timer becomes idle.

The timing assertions use TimeManager's existing TestTimingClock and fresh
Dispatcher threads, rather than wall-clock sleeps. Additional regressions cover
hide/show, non-drawable/restore, stale timer callbacks, disposal and independent
Dispatcher clocks. Test code is included in the solution build. The subsequent
full verification passed all 88 managed tests (including the eleven theme cases)
and 13 backend tests. The Rust workspace passed 35 tests, and all eight supported
sample headless smoke checks exited successfully.

Verification also exposed repeated transition completion when removing a finished
clock. Both generated and explicit VSM completion handlers now process completion
once, preventing duplicate state storyboards/events. Presentation-source timer
backend lookup is lazy; the HiDPI input test hosts now provide a recording
Dispatcher backend instead of throwing from that service.
