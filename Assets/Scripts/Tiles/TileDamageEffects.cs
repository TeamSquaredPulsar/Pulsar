using System;
using System.Collections.Generic;
using Pulsar.Interactions;
using UnityEngine;

namespace Pulsar.Tiles
{
public class TileDamageEffects : MonoBehaviour
{
    [SerializeField]
    private DamageEffect[] effects;

    private readonly Dictionary<Tile, GameObject[]> _spawned = new();

    private void OnEnable() => Tile.AnyHealthStateChanged += ShowEffects;
    private void OnDisable() => Tile.AnyHealthStateChanged -= ShowEffects;

    private void ShowEffects(Tile tile, HealthState state)
    {
        if (!_spawned.TryGetValue(tile, out GameObject[] spawned))
        {
            spawned = new GameObject[effects.Length];
            _spawned[tile] = spawned;
            tile.DestroyEvent += Forget;
        }

        for (int i = 0; i < effects.Length; i++)
        {
            bool shouldShow = state >= effects[i].fromState;

            switch (shouldShow)
            {
                case true when !spawned[i] && effects[i].prefab:
                    spawned[i] = Instantiate(effects[i].prefab, tile.transform);
                    break;
                case false when spawned[i]:
                    Destroy(spawned[i]);
                    break;
            }
        }
    }

    private void Forget(Tile tile)
    {
        tile.DestroyEvent -= Forget;
        _spawned.Remove(tile);
    }

    [Serializable]
    private struct DamageEffect
    {
        public HealthState fromState;
        public GameObject prefab;
    }
}
}
