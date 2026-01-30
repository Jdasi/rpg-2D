
namespace RPG.Core;

internal abstract class IteratorInt
{
    public abstract int Current { get; }

    public abstract bool MoveNext();
    public abstract void Reset();
    public abstract void Copy(IteratorInt? other);
    public abstract void Rewind(int amount);

    public static RangeIterator Create(int startFrame, int endFrame) => new(startFrame, endFrame);
    public static ArrayIterator Create(int[] frames) => new(frames);
}

internal class RangeIterator : IteratorInt
{
    private readonly int _start;
    private readonly int _end;
    private int _value;

    public RangeIterator(int startFrame, int endFrame)
    {
        _start = startFrame;
        _end = endFrame;
        Reset();
    }

    public override int Current => _value;

    public override bool MoveNext()
    {
        if (_value < _end)
        {
            _value++;
            return true;
        }

        return false;
    }

    public override void Reset()
    {
        _value = _start;
    }

    public override void Copy(IteratorInt? other)
    {
        if (other is not RangeIterator it)
        {
            return;
        }

        _value = it._value.Map(it._start, it._end, _start, _end);
    }

    public override void Rewind(int amount)
    {
        _value -= amount;
    }
}

internal class ArrayIterator : IteratorInt
{
    private readonly int[] _array;
    private int _index;

    public ArrayIterator(int[] array)
    {
        _array = array;
        Reset();
    }

    public override int Current => _array[_index];

    public override bool MoveNext()
    {
        if (_index < _array.Length - 1)
        {
            _index++;
            return true;
        }

        return false;
    }

    public override void Reset()
    {
        _index = 0;
    }

    public override void Copy(IteratorInt? other)
    {
        if (other is not ArrayIterator it)
        {
            return;
        }

        _index = it._index;
    }

    public override void Rewind(int amount)
    {
        _index -= amount;
    }
}
