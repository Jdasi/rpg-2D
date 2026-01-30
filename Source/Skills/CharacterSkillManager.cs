using RPG.Core;

namespace RPG.Skills;

internal class CharacterSkillManager
{
    public IReadOnlyList<SkillConfig> All => _skills;
    public IReadOnlyList<SkillConfig> Unlocked => GetSubset(in _unlocked);
    public IReadOnlyList<SkillConfig> Active => GetSubset(in _active);
    public IReadOnlyList<(SkillConfig Skill, int Cooldown)> ActiveInfo
    {
        get
        {
            List<(SkillConfig Skill, int Cooldown)> list = [];

            for (int i = 0; i < _skills.Count; ++i)
            {
                if (!IsActive(i))
                {
                    continue;
                }

                list.Add((_skills[i], GetCooldown(i)));
            }

            return list;
        }
    }

    private const int MAX_SKILLS = 10;
    private const int MAX_COOLDOWN = 7;

    private readonly IReadOnlyList<SkillConfig> _skills;
    private Bitset _unlocked;
    private Bitset _active;
    private int _cooldowns;

    public CharacterSkillManager(IReadOnlyList<SkillConfig> skills)
    {
        Log.Assert(skills.Count <= MAX_SKILLS, LogChannel.SkillManager, $"Ctor - too many skills: {skills.Count}/{MAX_SKILLS}");
        _skills = skills;
    }

    public void Parse(CharacterSkillManagerSaveData data)
    {
        _unlocked = data.Unlocked;
        _active = data.Active;
    }

    public bool IsUnlocked(int index)
    {
        return _unlocked.IsIndexSet(index);
    }

    public void SetUnlocked(int index, bool value)
    {
        _unlocked.SetIndex(index, value);
    }

    public bool IsActive(int index)
    {
        return _active.IsIndexSet(index);
    }

    public void SetActive(int index, bool value)
    {
        _active.SetIndex(index, value);
    }

    public bool IsOnCooldown(int index)
    {
        return GetCooldown(index) > 0;
    }

    public bool IsOnCooldown(SkillConfig? skill)
    {
        if (skill == null
            || skill.Cooldown == 0)
        {
            return false;
        }

        for (int i = 0; i < _skills.Count; ++i)
        {
            if (_skills[i] != skill)
            {
                continue;
            }

            return IsOnCooldown(i);
        }

        return false;
    }

    public int GetCooldown(int index)
    {
        Log.Assert(index >= 0 && index < 10, LogChannel.SkillManager, $"GetCooldown - index out of range: {index}");

        // Shift the packed integer to the right to align the desired number and then apply a bitmask to isolate it
        return (_cooldowns >> (index * 3)) & 0b111;
    }

    public void TriggerCooldown(SkillConfig skill)
    {
        if (skill.Cooldown == 0)
        {
            return;
        }

        int index = GetSkillIndex(skill);

        if (index >= 0)
        {
            SetCooldown(index, _skills[index].Cooldown);
        }
    }

    public void AdjustCooldown(SkillConfig skill, int amount)
    {
        int index = GetSkillIndex(skill);

        if (index >= 0)
        {
            SetCooldown(index, GetCooldown(index) + amount);
        }
    }

    public void AdjustAllCooldowns(int amount)
    {
        for (int i = 0; i < _skills.Count; ++i)
        {
            SetCooldown(i, GetCooldown(i) + amount);
        }
    }

    public void ClearCooldowns()
    {
        _cooldowns = 0;
    }

    private IReadOnlyList<SkillConfig> GetSubset(in Bitset bits)
    {
        if (bits.AreAllSet())
        {
            return _skills;
        }

        List<SkillConfig> list = [];

        for (int i = 0; i < _skills.Count; ++i)
        {
            if (bits.IsIndexSet(i))
            {
                list.Add(_skills[i]);
            }
        }

        return list;
    }

    private void SetCooldown(int index, int value)
    {
        Log.Assert(index >= 0 && index <= MAX_SKILLS, LogChannel.SkillManager, $"SetCooldown - index out of range: {index}");
        value = Math.Clamp(value, 0, MAX_COOLDOWN);

        // Clear the bits at the position where we want to write the new number
        _cooldowns &= ~(0b111 << (index * 3));

        // Set the bits with the new number at the correct position
        _cooldowns |= (value & 0b111) << (index * 3);
    }

    private int GetSkillIndex(SkillConfig skill)
    {
        for (int i = 0; i < _skills.Count; ++i)
        {
            if (_skills[i] == skill)
            {
                return i;
            }
        }

        return -1;
    }

#if DEBUG
    public void DebugActivate()
    {
        _unlocked.SetAll();
        _active.SetAll();
    }
#endif
}
