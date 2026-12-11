namespace Twia.StateMachine;

/// <summary>
/// Manages the timers of a state machine, for the After, InternalAfter, and InternalAfterEvery transitions.
/// </summary>
/// <typeparam name="TTrigger">enum type of the triggers that are raised when a timer expires.</typeparam>
public sealed class StateMachineTimers<TTrigger> : IDisposable
    where TTrigger : struct, Enum
{
    private readonly Action<TTrigger> _onTimer;
    private readonly TimeProvider _timeProvider;
    private readonly Lock _lock = new();
    private List<ITimer> _timers = [];
    private bool _disposed;

    /// <summary>
    /// Create a new timer manager.
    /// </summary>
    /// <param name="onTimer">Called with the trigger of a timer when that timer expires.</param>
    /// <param name="timeProvider">Source of the timers. Defaults to <see cref="TimeProvider.System"/>.</param>
    public StateMachineTimers(Action<TTrigger> onTimer, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(onTimer);

        _onTimer = onTimer;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// The number of timers that are currently running.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _timers.Count;
            }
        }
    }

    /// <summary>
    /// Start a timer that raises <paramref name="trigger"/> after <paramref name="delay"/>, and then every <paramref name="period"/>.
    /// </summary>
    /// <param name="delay">Time to wait before the first expiry.</param>
    /// <param name="period">Interval between further expirations. Use <see cref="Timeout.InfiniteTimeSpan"/> for a one-shot timer.</param>
    /// <param name="trigger">The trigger to raise on expiry.</param>
    public void Start(TimeSpan delay, TimeSpan period, TTrigger trigger)
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            _timers.Add(_timeProvider.CreateTimer(_ => _onTimer(trigger), null, delay, period));
        }
    }

    /// <summary>
    /// Start a one-shot timer that raises <paramref name="trigger"/> after <paramref name="delay"/>.
    /// </summary>
    public void Start(TimeSpan delay, TTrigger trigger) => Start(delay, Timeout.InfiniteTimeSpan, trigger);

    /// <summary>
    /// Stop and dispose all running timers.
    /// </summary>
    public void Clear()
    {
        List<ITimer> timers;
        lock (_lock)
        {
            if (_timers.Count == 0)
            {
                return;
            }

            timers = _timers;
            _timers = [];
        }

        foreach (var timer in timers)
        {
            timer.Dispose();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_lock)
        {
            _disposed = true;
        }

        Clear();
    }
}
