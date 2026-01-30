
namespace RPG.Characters;

internal struct CharacterStat
{
    public static implicit operator int(CharacterStat cs) => cs._value;
    public static implicit operator CharacterStat(int i) => new CharacterStat(i);

    public event Action<int>? ValueChanged;

    private List<int>? _totals;
    private List<float>? _factors;

    private int _base;
    private int _value;

    public CharacterStat(int baseValue = 0)
    {
        SetBaseValue(baseValue);
    }

    public void SetBaseValue(int value)
    {
        if (_base == value)
        {
            return;
        }

        _base = value;
        RefreshValue();
    }

    public int GetCurrentValue()
    {
        return _value;
    }

    public void AddTotal(int total)
    {
        if (_totals == null)
        {
            _totals = new List<int>() { total };
        }
        else
        {
            _totals.Add(total);
        }

        RefreshValue();
    }

    public void RemoveTotal(int total)
    {
        if (_totals == null)
        {
            return;
        }

        if (!_totals.Remove(total))
        {
            return;
        }

        if (_totals.Count == 0)
        {
            _totals = null;
        }

        RefreshValue();
    }

    public void AddFactor(float factor)
    {
        if (factor == 1)
        {
            return;
        }

        _factors ??= [];
        _factors.Add(factor);

        RefreshValue();
    }

    public void RemoveFactor(float factor)
    {
        if (_factors == null)
        {
            return;
        }

        if (factor == 1)
        {
            return;
        }

        if (!_factors.Remove(factor))
        {
            return;
        }

        if (_factors.Count == 0)
        {
            _factors = null;
        }

        RefreshValue();
    }

    public override string ToString()
    {
        return _value.ToString();
    }

    private void RefreshValue()
    {
        _value = _base;

        if (_totals != null)
        {
            for (int i = 0; i < _totals.Count; ++i)
            {
                _value = Math.Max(0, _value + _totals[i]);
            }
        }

        if (_value > 0 && _factors != null)
        {
            for (int i = 0; i < _factors.Count; ++i)
            {
                _value = (int)(_value * _factors[i]);
            }
        }

        ValueChanged?.Invoke(_value);
    }
}
