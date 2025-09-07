using System.Collections;
using UnityEngine;

public class TumbleweedSpawner : MonoBehaviour
{
    [SerializeField] private GameObject tumbleweedPrefab;
    [SerializeField] private float minSpawnInterval = 5f;
    [SerializeField] private float maxSpawnInterval = 15f;

    [SerializeField] private float minSpawnZ = 14.6f;
    [SerializeField] private float maxSpawnZ = 24f;


    private void Start()
    {
        StartCoroutine(SpawnTumbleweeds());
    }

    private IEnumerator SpawnTumbleweeds()
    {
        while (true)
        {
            float spawnInterval = Random.Range(minSpawnInterval, maxSpawnInterval);
            yield return new WaitForSeconds(spawnInterval);
            float spawnZ = Random.Range(minSpawnZ, maxSpawnZ);
            Vector3 spawnPosition = new Vector3(transform.position.x, transform.position.y, spawnZ);
            GameObject tb = Instantiate(tumbleweedPrefab, spawnPosition, Quaternion.identity);

            Destroy(tb, 3f);
        }
    }

}
