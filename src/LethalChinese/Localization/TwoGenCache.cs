using System;
using System.Collections.Generic;

namespace LethalChinese.Localization;

/// <summary>
/// Two-generation O(1) bounded cache that eliminates cache-clear cliff spikes.
/// Hot entries promoted from Gen1 into Gen0 survive generation rotation.
/// </summary>
internal sealed class TwoGenCache<TKey, TValue> where TKey : notnull
{
    private readonly int _genCapacity;
    private readonly IEqualityComparer<TKey> _comparer;
    private Dictionary<TKey, TValue> _gen0;
    private Dictionary<TKey, TValue> _gen1;

    public TwoGenCache(int genCapacity, IEqualityComparer<TKey> comparer)
    {
        _genCapacity = Math.Max(64, genCapacity);
        _comparer = comparer;
        _gen0 = new Dictionary<TKey, TValue>(_genCapacity, comparer);
        _gen1 = new Dictionary<TKey, TValue>(Math.Min(_genCapacity, 256), comparer);
    }

    public int Count => _gen0.Count + _gen1.Count;

    public bool TryGetValue(TKey key, out TValue value)
    {
        if (_gen0.TryGetValue(key, out value!))
            return true;

        if (_gen1.TryGetValue(key, out value!))
        {
            Promote(key, value);
            return true;
        }

        return false;
    }

    public void Set(TKey key, TValue value)
    {
        if (_gen0.Count >= _genCapacity)
            Rotate();

        _gen0[key] = value;
    }

    public void Clear()
    {
        _gen0.Clear();
        _gen1.Clear();
    }

    private void Promote(TKey key, TValue value)
    {
        if (_gen0.Count >= _genCapacity)
            Rotate();

        _gen0[key] = value;
    }

    private void Rotate()
    {
        _gen1 = _gen0;
        _gen0 = new Dictionary<TKey, TValue>(_genCapacity, _comparer);
    }
}
