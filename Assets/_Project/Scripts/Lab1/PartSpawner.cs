using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PCTrainer
{
    /// <summary>
    /// Space — створює випадкову деталь з префабу перед камерою (перевірка фізики),
    /// R — перезавантажує сцену. Кількість створених деталей обмежена.
    /// </summary>
    public class PartSpawner : MonoBehaviour
    {
        [SerializeField] GameObject[] prefabs;
        [SerializeField] Transform spawnReference;
        [SerializeField] float spawnDistance = 1.4f;
        [SerializeField] int maxSpawned = 25;

        readonly Queue<GameObject> spawned = new Queue<GameObject>();

        public void Configure(GameObject[] partPrefabs, Transform reference)
        {
            prefabs = partPrefabs;
            spawnReference = reference;
        }

        void Update()
        {
            if (InputShim.SpawnPressed()) Spawn();
            if (InputShim.ResetPressed()) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void Spawn()
        {
            if (prefabs == null || prefabs.Length == 0) return;
            var reference = spawnReference != null ? spawnReference : transform;

            var prefab = prefabs[Random.Range(0, prefabs.Length)];
            Vector3 position = reference.position + reference.forward * spawnDistance + Vector3.up * 0.3f;
            var instance = Instantiate(prefab, position, Random.rotation);
            instance.name = prefab.name + "_spawned";

            spawned.Enqueue(instance);
            while (spawned.Count > maxSpawned)
            {
                var oldest = spawned.Dequeue();
                if (oldest != null) Destroy(oldest);
            }
        }
    }
}
