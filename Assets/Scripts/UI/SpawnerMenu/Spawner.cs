using System.Collections.Generic;
using UnityEngine;

namespace Pulsar.UI
{
    public class Spawner : MonoBehaviour
    {
        [SerializeField]
        public List<GameObject> spawnableList = new List<GameObject>();

        private void SpawnObject(GameObject obj)
        {
            if (!obj)
            {
                return;
            }
            if (spawnableList.Contains(obj))
            {
                Instantiate(obj);
            }
            else
            {
                Debug.LogWarning("Attempting to spawn item not in the list: "
                                 + obj.name);
            }
        }

        public void SpawnObject(GameObject obj, Vector2 position)
        {
            obj.transform.position = position;
            SpawnObject(obj);
        }
    }
}
