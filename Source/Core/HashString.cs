using System.Security.Cryptography;
using System.Text;

namespace RPG.Core;

internal readonly struct HashString
{
#if DEBUG
    public string String { get; }

    private static readonly Dictionary<int, string> _lookup = new();
#endif
    private static readonly SHA256 _algorithm = SHA256.Create();

    public int Hash { get; }

    public HashString(string str)
    {
#if DEBUG
        String = str;
#endif
        Hash = StringToHash(str);
    }

    public HashString(int hash)
    {
#if DEBUG
        String = _lookup.TryGetValue(hash, out var str) ? str : hash.ToString();
#endif
        Hash = hash;
    }

    // Implicit conversion from string to HashString
    public static implicit operator HashString(string str) => new HashString(str);

    // Implicit conversion from int to HashString
    public static implicit operator HashString(int hash) => new HashString(hash);

    // Implicit conversion from HashString to int
    public static implicit operator int(HashString hashString) => hashString.Hash;

    private int StringToHash(string str)
    {
        byte[] inputBytes = Encoding.UTF8.GetBytes(str);
        byte[] hashBytes = _algorithm.ComputeHash(inputBytes);

        // Convert the first 4 bytes of the hash to an integer.
        int hashInteger = BitConverter.ToInt32(hashBytes, 0);
#if DEBUG
        _lookup[hashInteger] = str;
#endif
        return hashInteger;
    }
}
