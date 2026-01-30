using RPG.Combat.Runner;
using RPG.Combat.Runner.SequencedEvents;
using RPG.Core;
using RPG.Core.JobManagement;
using RPG.Core.JobManagement.Jobs;
using RPG.GlobalEvents;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Scenarios;

internal abstract class CombatScenarioScript
{
    protected enum Results
    {
        None = 0,

        Victory,
        Defeat,
    }

    public bool IsFinished => _result != Results.None;

    [NotNull]
    protected CombatRunner? Runner { get; private set; } = null;

    private Results _result;

    public void SetDependencies(CombatRunner runner)
    {
        Runner = runner;
    }

    public void Start()
    {
        OnStart();
        StartCinematic(GetIntroCinematic(), true);

        Events.CombatEventSequenceFinished.CombatScenarioScript = this;
        Events.CinematicStateChanged.CombatScenarioScript = this;
    }

    public void Cleanup()
    {
        OnCleanup();

        Events.CombatEventSequenceFinished.CombatScenarioScript = null;
        Events.CinematicStateChanged.CombatScenarioScript = null;
    }

    public virtual void PhaseStart(int turnCount, CombatSide side) { }
    public virtual void PhaseUpdate(int turnCount, CombatSide side) { }
    public virtual void PhaseEnd(int turnCount, CombatSide side) { }

    protected virtual void OnStart() { }
    protected virtual void OnCleanup() { }
    protected virtual CombatScenarioCinematic? GetIntroCinematic() => null;
    protected virtual CombatScenarioCinematic? GetOutroCinematic() => null;

    protected void StartCinematic(CombatScenarioCinematic? cinematic, bool instantBars)
    {
        if (cinematic == null)
        {
            return;
        }

        cinematic.SetDependencies(Runner);
        GameSystems.CinematicManager.Play(cinematic, instantBars);
    }

    protected void DoVictorySequence()
    {
        Runner.CreateSequence().DoCustom(new SequencedEvent_EndScreen(true));
    }

    protected void DoDefeatSequence()
    {
        Runner.CreateSequence().DoCustom(new SequencedEvent_EndScreen(false));
    }

    protected void Finish(Results result)
    {
        if (IsFinished)
        {
            return;
        }

        _result = result;
        Events.CombatEventSequenceFinished.CombatScenarioScript = null;
        Events.CombatScenarioFinished.Send();
    }

    public virtual void OnCombatEventSequenceFinished()
    {
        if (IsFinished)
        {
            return;
        }

        if (Runner.CountSide(CombatSide.Player) == 0)
        {
            Finish(Results.Defeat);
            DoDefeatSequence();
        }
        else if (Runner.CountSide(CombatSide.Enemy) == 0)
        {
            Finish(Results.Victory);
            StartCinematic(GetOutroCinematic(), false);
        }
    }

    public void OnCinematicStateChanged(bool state)
    {
        Events.CombatEventSequenceFinished.CombatScenarioScript = state ? null : this;

        if (IsFinished && !state)
        {
            Events.CinematicStateChanged.CombatScenarioScript = null;
            GameSystems.PauseMenu.DisableRequests.Add(TrackedRequestSources.CombatRunner_Scenario);

            JobRunner.Add(
            [
                new AssertJob(LoadScreen.IsFadedOut),
                new ActionJob(() =>
                {
                    if (_result == Results.Victory)
                    {
                        DoVictorySequence();
                    }
                    else
                    {
                        DoDefeatSequence();
                    }
                }),
            ], JobFlags.Sequential, completedHandler: _ =>
            {
                GameSystems.PauseMenu.DisableRequests.Remove(TrackedRequestSources.CombatRunner_Scenario);
            });
        }
    }
}
