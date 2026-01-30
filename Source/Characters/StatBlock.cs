
namespace RPG.Characters;

internal class StatBlock
{
    public int MaxHP { get; init; } = 1;
    public int Speed { get; init; }
    public int Size { get; init; }
    public int CritChance { get; init; }
    public int DodgeChance { get; init; }
    public int BlockChance { get; init; }

    public ActiveStatBlock CreateActiveStats()
    {
        return new ActiveStatBlock
        {
            MaxHP = MaxHP,
            MaxTP = 100,
            TPRegen = 0,
            MaxAP = 5,
            APRegen = 2,
            Speed = Speed,
            CritChance = CritChance,
            DodgeChance = DodgeChance,
            BlockChance = BlockChance,
        };
    }
}

internal class ActiveStatBlock
{
    public float HealthPercent => MaxHP > 0 ? Health / (float)MaxHP : 0;

    public CharacterStat MaxHP;
    public CharacterStat MaxTP;
    public CharacterStat TPRegen;
    public CharacterStat MaxAP;
    public CharacterStat APRegen;
    public CharacterStat Speed;
    public CharacterStat CritChance;
    public CharacterStat DodgeChance;
    public CharacterStat BlockChance;

    public int Health { get; private set; }
    public event Action<int>? HealthChanged;
    public event Action<int>? Damaged;
    public event Action<int>? Healed;

    public void Damage(int amount)
    {
        if (Health <= 0)
        {
            return;
        }

        AdjustHealth(-amount);
        Damaged?.Invoke(amount);
    }

    public void Heal(int amount)
    {
        if (Health <= 0)
        {
            return;
        }

        AdjustHealth(amount);
        Healed?.Invoke(amount);
    }

    public void ResetHealth()
    {
        if (Health == MaxHP)
        {
            return;
        }

        Health = MaxHP;
        HealthChanged?.Invoke(Health);
    }

    private void AdjustHealth(int amount)
    {
        int prevHealth = Health;
        Health = Math.Clamp(Health + amount, 0, MaxHP);

        if (Health != prevHealth)
        {
            HealthChanged?.Invoke(Health);
        }
    }
}
