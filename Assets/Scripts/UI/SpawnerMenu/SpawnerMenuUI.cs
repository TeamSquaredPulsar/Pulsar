using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pulsar.UI
{
    public class SpawnerMenuUI : MonoBehaviour
    {
        [Header("Spawners")]
        [SerializeField] private Spawner enemySpawner;
        [SerializeField] private Spawner partSpawner;

        [Header("UI Containers")]
        [SerializeField] private Transform enemySpawnerContent;
        [SerializeField] private Transform partSpawnerContent;
        [SerializeField] private GameObject spawnButton;

        private void Awake()
        {
            PopulateContent(enemySpawner, enemySpawnerContent);
            PopulateContent(partSpawner, partSpawnerContent);
        }

        private void PopulateContent(Spawner spawner, Transform content)
        {
            if (!spawner || !content || !spawnButton)
            {
                return;
            }

            foreach (GameObject obj in spawner.spawnableList)
            {
                if (!obj)
                {
                    continue;
                }

                GameObject buttonObj = Instantiate(spawnButton, content);

                if (buttonObj.TryGetComponent(out Button button))
                {
                    GameObject targetObj = obj;
                    button.onClick.AddListener(() =>
                        OnSpawnButtonClicked(spawner, targetObj));
                }

                Image buttonImage = buttonObj.GetComponent<Image>();
                SpriteRenderer prefabSpriteRenderer =
                    obj.GetComponentInChildren<SpriteRenderer>();

                if (buttonImage && prefabSpriteRenderer
                                && prefabSpriteRenderer.sprite)
                {
                    buttonImage.sprite = prefabSpriteRenderer.sprite;
                    buttonImage.preserveAspect = true;
                }

                TMP_Text label = buttonObj.GetComponentInChildren<TMP_Text>();
                if (label)
                {
                    label.text = obj.name;
                }
            }
        }

        private static void OnSpawnButtonClicked(Spawner spawner, GameObject obj)
        {
            spawner.SpawnObject(obj, new Vector3(-15, 0, 0));
        }
    }
}
