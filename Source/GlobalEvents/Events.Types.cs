using RPG.Cameras;
using RPG.Characters;
using RPG.Combat;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Combat.Scenarios;
using RPG.Combat.UI;
using RPG.FX;
using RPG.FX.Cinematics;
using System.Numerics;

namespace RPG.GlobalEvents;

internal static partial class Events
{
    public static class Types
    {
        public struct LoadScreenVisibleChanged
        {
            public GameCamera? GameCamera;
            public CombatUI? CombatUI;

            public void Send(bool visible)
            {
                GameCamera?.OnLoadScreenVisibleChanged(visible);
                CombatUI?.OnLoadScreenVisibleChanged(visible);
            }
        }

        public struct GameCameraMoved
        {
            public ParallaxManager? ParallaxManager;

            public void Send(Vector2 from, Vector2 to)
            {
                ParallaxManager?.OnGameCameraMoved(from, to);
            }
        }

        public struct GamePauseChanged
        {
            public CinematicManager? CinematicManager;

            public void Send(bool value)
            {
                CinematicManager?.OnGamePauseChanged(value);
            }
        }

        public struct ActorSlotChanged
        {
            public void Send(ActorData data, bool added) { }
        }

        public struct CombatEventSequenceStarted
        {
            public CombatUI? CombatUI;
            public PartyFrame? PartyFrame;
            public ActionFrame? ActionFrame;

            public void Send()
            {
                CombatUI?.OnCombatEventSequenceStarted();
                PartyFrame?.OnCombatEventSequenceStarted();
                ActionFrame?.OnCombatEventSequenceStarted();
            }
        }

        public struct CombatEventSequenceFinished
        {
            public CombatScenarioScript? CombatScenarioScript;
            public CombatUI? CombatUI;
            public PartyFrame? PartyFrame;
            public ActionFrame? ActionFrame;

            public void Send()
            {
                CombatScenarioScript?.OnCombatEventSequenceFinished();
                CombatUI?.OnCombatEventSequenceFinished();
                PartyFrame?.OnCombatEventSequenceFinished();
                ActionFrame?.OnCombatEventSequenceFinished();
            }
        }

        public struct CombatParticipantRegistered
        {
            public CombatUI? CombatUI;

            public void Send(CombatParticipant participant)
            {
                CombatUI?.OnCombatParticipantRegistered(participant);
            }
        }

        public struct CombatPhaseStarted
        {
            public CombatRunner? CombatRunner;
            public CombatUI? CombatUI;
            public PartyFrame? PartyFrame;

            public void Send(CombatSide phase)
            {
                CombatRunner?.OnCombatPhaseStarted(phase);
                CombatUI?.OnCombatPhaseChanged(phase);
                PartyFrame?.OnCombatPhaseChanged(phase);
            }
        }

        public struct CombatScenarioFinished
        {
            public CombatUI? CombatUI;
            public ActionFrame? ActionFrame;
            public PartyFrame? PartyFrame;

            public void Send()
            {
                CombatUI?.OnCombatScenarioFinished();
                ActionFrame?.OnCombatScenarioFinished();
                PartyFrame?.OnCombatScenarioFinished();
            }
        }

        public struct CinematicStateChanged
        {
            public CombatUI? CombatUI;
            public CombatScenarioScript? CombatScenarioScript;

            public void Send(bool state)
            {
                CombatUI?.OnCinematicStateChanged(state);
                CombatScenarioScript?.OnCinematicStateChanged(state);
            }
        }

        public struct PartyFrameActorHoverChanged
        {
            public CombatUI? CombatUI;

            public void Send(ActorIds id, bool hovered)
            {
                CombatUI?.OnPartyFrameActorHoverChanged(id, hovered);
            }
        }

        public struct PartyFrameActorSelected
        {
            public CombatUI? CombatUI;

            public void Send(ActorIds id)
            {
                CombatUI?.OnPartyFrameActorSelected(id);
            }
        }
    }
}
