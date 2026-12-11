using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Twia.StateMachine.IntegrationTests;

[TestClass]
public class StateMachineTimersTests
{
    private enum TestTrigger
    {
        First,
        Second
    }

    private sealed class FakeTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) : ITimer
    {
        public TimeSpan DueTime { get; } = dueTime;

        public TimeSpan Period { get; } = period;

        public bool IsDisposed { get; private set; }

        public void Fire() => callback(state);

        public bool Change(TimeSpan newDueTime, TimeSpan newPeriod) => true;

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        public List<FakeTimer> Timers { get; } = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new FakeTimer(callback, state, dueTime, period);
            Timers.Add(timer);
            return timer;
        }
    }

    private readonly FakeTimeProvider _timeProvider = new();
    private readonly List<TestTrigger> _fired = [];

    private StateMachineTimers<TestTrigger> CreateTimers() => new(_fired.Add, _timeProvider);

    [TestMethod]
    public void Constructor_WithNullCallback_Throws()
    {
        var act = () => new StateMachineTimers<TestTrigger>(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [TestMethod]
    public void NewInstance_HasNoTimers()
    {
        using var timers = CreateTimers();

        timers.Count.Should().Be(0);
        _timeProvider.Timers.Should().BeEmpty();
    }

    [TestMethod]
    public void Start_CreatesTimerWithDelayAndPeriod()
    {
        using var timers = CreateTimers();

        timers.Start(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TestTrigger.First);

        timers.Count.Should().Be(1);
        var timer = _timeProvider.Timers.Should().ContainSingle().Subject;
        timer.DueTime.Should().Be(TimeSpan.FromSeconds(1));
        timer.Period.Should().Be(TimeSpan.FromSeconds(2));
    }

    [TestMethod]
    public void Start_WithOnlyDelay_CreatesOneShotTimer()
    {
        using var timers = CreateTimers();

        timers.Start(TimeSpan.FromSeconds(1), TestTrigger.First);

        var timer = _timeProvider.Timers.Should().ContainSingle().Subject;
        timer.DueTime.Should().Be(TimeSpan.FromSeconds(1));
        timer.Period.Should().Be(Timeout.InfiniteTimeSpan);
    }

    [TestMethod]
    public void TimerExpiry_RaisesTheTriggerOfThatTimer()
    {
        using var timers = CreateTimers();
        timers.Start(TimeSpan.FromSeconds(1), TestTrigger.First);
        timers.Start(TimeSpan.FromSeconds(2), TestTrigger.Second);

        _timeProvider.Timers[1].Fire();

        _fired.Should().Equal(TestTrigger.Second);
    }

    [TestMethod]
    public void TimerExpiry_WhenRepeated_RaisesTriggerEachTime()
    {
        using var timers = CreateTimers();
        timers.Start(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), TestTrigger.First);

        _timeProvider.Timers[0].Fire();
        _timeProvider.Timers[0].Fire();

        _fired.Should().Equal(TestTrigger.First, TestTrigger.First);
    }

    [TestMethod]
    public void Start_MultipleTimes_TracksAllTimers()
    {
        using var timers = CreateTimers();

        timers.Start(TimeSpan.FromSeconds(1), TestTrigger.First);
        timers.Start(TimeSpan.FromSeconds(2), TestTrigger.Second);

        timers.Count.Should().Be(2);
    }

    [TestMethod]
    public void Clear_DisposesAllTimersAndResetsCount()
    {
        using var timers = CreateTimers();
        timers.Start(TimeSpan.FromSeconds(1), TestTrigger.First);
        timers.Start(TimeSpan.FromSeconds(2), TestTrigger.Second);

        timers.Clear();

        timers.Count.Should().Be(0);
        _timeProvider.Timers.Should().OnlyContain(timer => timer.IsDisposed);
    }

    [TestMethod]
    public void Clear_WithoutTimers_DoesNothing()
    {
        using var timers = CreateTimers();

        var act = timers.Clear;

        act.Should().NotThrow();
        timers.Count.Should().Be(0);
    }

    [TestMethod]
    public void Start_AfterClear_StartsNewTimer()
    {
        using var timers = CreateTimers();
        timers.Start(TimeSpan.FromSeconds(1), TestTrigger.First);
        timers.Clear();

        timers.Start(TimeSpan.FromSeconds(1), TestTrigger.Second);

        timers.Count.Should().Be(1);
        _timeProvider.Timers[0].IsDisposed.Should().BeTrue();
        _timeProvider.Timers[1].IsDisposed.Should().BeFalse();
    }

    [TestMethod]
    public void Dispose_DisposesAllTimers()
    {
        var timers = CreateTimers();
        timers.Start(TimeSpan.FromSeconds(1), TestTrigger.First);

        timers.Dispose();

        timers.Count.Should().Be(0);
        _timeProvider.Timers.Should().OnlyContain(timer => timer.IsDisposed);
    }

    [TestMethod]
    public void Dispose_CalledTwice_DoesNotThrow()
    {
        var timers = CreateTimers();

        timers.Dispose();
        var act = timers.Dispose;

        act.Should().NotThrow();
    }

    [TestMethod]
    public void Start_AfterDispose_Throws()
    {
        var timers = CreateTimers();
        timers.Dispose();

        var act = () => timers.Start(TimeSpan.FromSeconds(1), TestTrigger.First);

        act.Should().Throw<ObjectDisposedException>();
    }

    [TestMethod]
    public void Start_WithDefaultTimeProvider_RaisesTriggerAfterDelay()
    {
        var signal = new ManualResetEventSlim();
        using var timers = new StateMachineTimers<TestTrigger>(_ => signal.Set());

        timers.Start(TimeSpan.FromMilliseconds(10), TestTrigger.First);

        signal.Wait(TimeSpan.FromSeconds(5)).Should().BeTrue();
    }
}
