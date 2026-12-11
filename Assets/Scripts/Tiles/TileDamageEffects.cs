using System;
using System.Collections.Generic;
using Pulsar.Interactions;
using UnityEngine;

namespace Pulsar.Tiles
{
/// <summary>
///     Spawns different damage effects depending on the health state of the tile. So
///     as its health drops, more and more dmg effects will spawn. At the lowest
///     health state all the effects will be active, and as the tile heals, the
///     effects will slowly be removed.
///     @author Alfredo Luzardo
///     @version 1.0
/// </summary>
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
