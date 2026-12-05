using System.Collections.Generic;
using UnityEngine;

namespace Pulsar.UI
{
    public class Spawner : MonoBehaviour
    {
        [SerializeField]
        private List<GameObject> spawnableList = new List<GameObject>();

        [SerializeField]
        private Transform cursor;

        private void Start()
        {
            if (!cursor)
            {
                cursor = GameObject.Find("Cursor").transform;
            }
        }

        public virtual void SpawnObject(GameObject obj)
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

        public virtual void SpawnObject(GameObject obj, Vector2 position)
        {
            obj.transform.position = position;
            SpawnObject(obj);
        }

        public void SpawnObjectAtCursor(GameObject obj, Vector2 position)
        {
            SpawnObject(obj, cursor.position);
        }
    }
}
