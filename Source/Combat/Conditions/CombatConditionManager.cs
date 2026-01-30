using RPG.Combat.Participants;
using RPG.Combat.UI;
using RPG.Core;
using RPG.Skills;

namespace RPG.Combat.Conditions;

internal class CombatConditionManager
{
    public CombatConditionIds[]? AllExisting => _conditions?.Select(elem => elem.Id).ToArray();
    public CombatConditionIds[]? AllHarmful => _conditions?.Where(elem => elem.IsHarmful).Select(elem => elem.Id).ToArray();
    public CombatConditionIds[]? AllBeneficial => _conditions?.Where(elem => !elem.IsHarmful).Select(elem => elem.Id).ToArray();

    private readonly CombatParticipant _participant;

    private List<CombatCondition>? _conditions;

    public CombatConditionManager(CombatParticipant participant)
    {
        _participant = participant;
    }

    public bool HasCondition(CombatConditionIds id)
    {
        return TryGetConditionIndex(id, out _);
    }

    public bool Apply(CombatConditionIds id, int duration)
    {
        if (id is CombatConditionIds.Invalid)
        {
            return false;
        }

        CombatCondition condition;

        if (TryGetConditionIndex(id, out var index))
        {
            condition = _conditions![index];
            condition.Refresh(duration);

            return true;
        }

        condition = CombatConditionFactory.Create(id, duration);
        condition.OnStart(_participant);

        _conditions ??= [];
        _conditions.Add(condition);

        PopupCondition(condition, true);

        return true;
    }

    public bool Apply(ApplyCombatConditionInfo? info)
    {
        if (info == null)
        {
            return false;
        }

        if (info.PickRandom)
        {
            var rand = Rand.Select(info.Conditions);
            return Apply(rand.Id, rand.Duration);
        }

        bool appliedAny = false;

        for (int i = 0; i < info.Conditions.Length; ++i)
        {
            appliedAny |= Apply(info.Conditions[i].Id, info.Conditions[i].Duration);
        }

        return appliedAny;
    }

    public bool Remove(CombatConditionIds id)
    {
        if (id is CombatConditionIds.Invalid)
        {
            return false;
        }

        if (!TryGetConditionIndex(id, out var index))
        {
            return false;
        }

        RemoveConditionAtIndex(index);

        return true;
    }

    public bool Remove(RemoveCombatConditionInfo? info)
    {
        if (info == null
            || _conditions == null)
        {
            return false;
        }

        if (info.PickRandom)
        {
            List<CombatConditionIds>? matchingIds = null;

            for (int i = 0; i < info.Conditions.Length; ++i)
            {
                if (!HasCondition(info.Conditions[i]))
                {
                    continue;
                }

                matchingIds ??= [];
                matchingIds.Add(info.Conditions[i]);
            }

            if (matchingIds == null)
            {
                return false;
            }

            return Remove(Rand.Select(matchingIds));
        }

        bool removedAny = false;

        for (int i = 0; i < info.Conditions.Length; ++i)
        {
            removedAny |= Remove(info.Conditions[i]);
        }

        return removedAny;
    }

    public void Clear()
    {
        for (int i = 0; i < _conditions?.Count; ++i)
        {
            _conditions[i].OnEnd(_participant);
        }

        _conditions = null;
    }

    public void Tick(CombatConditionTickTiming timing)
    {
        for (int i = 0; i < _conditions?.Count; ++i)
        {
            var condition = _conditions[i];

            if (condition.TickTiming != timing)
            {
                continue;
            }

            condition.Tick(_participant);

            if (condition.HasExpired)
            {
                RemoveConditionAtIndex(i--);
            }
        }
    }

    public void OnSkillPerformed(SkillConfig skill)
    {
        for (int i = 0; i < _conditions?.Count; ++i)
        {
            _conditions[i].OnSkillPerformed(skill);

            if (_conditions[i].HasExpired)
            {
                RemoveConditionAtIndex(i--);
            }
        }
    }

    public void OnCalculateOutgoingSkillValue(SkillConfig skill, ref int value)
    {
        for (int i = 0; i < _conditions?.Count; ++i)
        {
            _conditions[i].OnCalculateOutgoingSkillValue(skill, ref value);

            if (_conditions[i].HasExpired)
            {
                RemoveConditionAtIndex(i--);
            }
        }
    }

    public void OnCalculateIncomingSkillValue(SkillConfig skill, ref int value)
    {
        for (int i = 0; i < _conditions?.Count; ++i)
        {
            _conditions[i].OnCalculateIncomingSkillValue(skill, ref value);

            if (_conditions[i].HasExpired)
            {
                RemoveConditionAtIndex(i--);
            }
        }
    }

    private bool TryGetConditionIndex(CombatConditionIds id, out int index)
    {
        for (int i = 0; i < _conditions?.Count; ++i)
        {
            if (_conditions[i].Id == id)
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    private void RemoveConditionAtIndex(int index)
    {
        Log.Assert(index >= 0 && index < _conditions?.Count, LogChannel.CombatConditionManager, $"RemoveConditionAtIndex - invalid index: {index}");
        _conditions[index].OnEnd(_participant);

        PopupCondition(_conditions[index], false);

        if (_conditions.Count == 1)
        {
            _conditions = null;
            return;
        }

        _conditions.RemoveAt(index);
    }

    private void PopupCondition(CombatCondition condition, bool added)
    {
        _participant.PopupManager.Enqueue(new TextPopupInfo
        {
            Text = $"{(added ? '+' : '-')} {condition.Id}",
            Priority = added ? TextPopupPriorities.ConditionAdd : TextPopupPriorities.ConditionRemove,
        });
    }
}
