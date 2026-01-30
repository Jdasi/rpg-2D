using RPG.Characters;
using RPG.Combat.Participants;
using RPG.Core;

namespace RPG.Combat.AI.Modules;

internal class AIModule_Defender : AIModule
{
    protected override CombatParticipant? DeterminePrimaryTarget()
    {
        CombatParticipant? target = null;

        foreach (var hostile in Hostiles)
        {
            int distToHostile = Participant.Area.Distance(hostile.Area);

            foreach (var ally in Allies)
            {
                if (ally.Id == Participant.Id)
                {
                    continue;
                }

                if (ally.Character.Archetype
                    is not CharacterArchetypes.Ranger
                    and not CharacterArchetypes.Magi)
                {
                    continue;
                }

                int distFromAlly = hostile.Area.Distance(ally.Area);

                if (distFromAlly == 1)
                {
                    target = hostile;
                }
            }
        }

        return target;
    }
}
