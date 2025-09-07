using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Gameplay Settings")]
    [SerializeField] private float gameDuration = 180f; // 3 minutes

    [Header("Spawning")]
    [SerializeField] private GameObject normalTargetPrefab;
    [SerializeField] private GameObject goldTargetPrefab;
    [SerializeField] private GameObject purpleTargetPrefab;

    [SerializeField] private GameObject[] tutoSigns;
    [SerializeField] private Transform[] spawnPoints;

    [SerializeField] private float minSpawnInterval = 1f;
    [SerializeField] private float maxSpawnInterval = 3f;

    [SerializeField] private GameObject signPrefab;

    [Header("UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Image ammoImage;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Sprite[] ammoSprites; //Full to empty

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip mainMusic;
    [SerializeField] private AudioClip GameMusic;

    [Header("Sound Effects")]
    [SerializeField] private GameObject sfxPrefab;
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private AudioClip reloadSound;
    [SerializeField] private AudioClip hitSound;

    private const int MAX_AMMO = 6;

    private int currentAmmo;
    private int score;
    private float remainingTime;
    private bool isReloading;
    private bool gameOver;
    private int nbSignsDestroyed = 0;
    private bool isGameStarted;

    private TargetType[] targets;
    private GameObject[] targetObjects;

    private PlayerControls controls;

    private void Awake()
    {
        controls = new PlayerControls();
    }

    void Start()
    {
        scoreText.gameObject.SetActive(false);
        timerText.gameObject.SetActive(false);
        ammoImage.gameObject.SetActive(true);
        currentAmmo = MAX_AMMO;
        remainingTime = gameDuration;
        nbSignsDestroyed = 0;
        isGameStarted = false;

        targets = new TargetType[MAX_AMMO];
        for (int i = 0; i < MAX_AMMO; i++)
        {
            targets[i] = TargetType.Sign; // Les panneaux du tuto
        }

        targetObjects = new GameObject[MAX_AMMO];
        for (int i = 0; i < MAX_AMMO; i++)
        {
            targetObjects[i] = tutoSigns[i];
        }

    }

    private void StartGame()
    {
        isGameStarted = true;
        gameOver = false;
        score = 0;
        currentAmmo = MAX_AMMO;
        remainingTime = gameDuration;
        scoreText.gameObject.SetActive(true);
        timerText.gameObject.SetActive(true);

        musicSource.Stop();
        musicSource.clip = GameMusic;
        musicSource.Play();

        StartCoroutine(TimerLoop());
        StartCoroutine(SpawnLoop());
    }

    private void OnEnable()
    {
        controls.Enable();
        controls.Player.Enable();
        controls.Player.Fire1.performed += OnFire1;
        controls.Player.Fire2.performed += OnFire2;
        controls.Player.Fire3.performed += OnFire3;
        controls.Player.Fire4.performed += OnFire4;
        controls.Player.Fire5.performed += OnFire5;
        controls.Player.Fire6.performed += OnFire6;
    }

    private void OnDisable()
    {
        controls.Player.Fire1.performed -= OnFire1;
        controls.Player.Fire2.performed -= OnFire2;
        controls.Player.Fire3.performed -= OnFire3;
        controls.Player.Fire4.performed -= OnFire4;
        controls.Player.Fire5.performed -= OnFire5;
        controls.Player.Fire6.performed -= OnFire6;
        controls.Player.Disable();
        controls.Disable();
    }

    private void OnFire1(InputAction.CallbackContext ctx) => TryShoot(ctx, 0);
    private void OnFire2(InputAction.CallbackContext ctx) => TryShoot(ctx, 1);
    private void OnFire3(InputAction.CallbackContext ctx) => TryShoot(ctx, 2);
    private void OnFire4(InputAction.CallbackContext ctx) => TryShoot(ctx, 3);
    private void OnFire5(InputAction.CallbackContext ctx) => TryShoot(ctx, 4);
    private void OnFire6(InputAction.CallbackContext ctx) => TryShoot(ctx, 5);

    private IEnumerator TimerLoop()
    {
        while (remainingTime > 0 && !gameOver)
        {
            yield return new WaitForSeconds(1f);
            remainingTime--;
            timerText.text = $"Time left : {Mathf.CeilToInt(remainingTime)}s";
        }
        if (!gameOver)
        {
            EndGame();
        }
    }

    private IEnumerator SpawnLoop()
    {
        while (!gameOver && isGameStarted)
        {
            for (int i = 0; i < MAX_AMMO; i++)
            {
                if (targetObjects[i] != null)
                {
                    Destroy(targetObjects[i]);
                    targetObjects[i] = null;
                    targets[i] = TargetType.None;
                }
            }

            int nbToSpawn = Random.Range(1, MAX_AMMO + 1);

            List<int> shuffledIndices = new List<int>();
            for (int i = 0; i < spawnPoints.Length; i++) shuffledIndices.Add(i);
            ShuffleList(shuffledIndices);

            for (int i = 0; i < nbToSpawn && i < spawnPoints.Length; i++)
            {
                int spawnIndex = shuffledIndices[i];
                Transform spawnPoint = spawnPoints[spawnIndex];

                (GameObject prefab, TargetType type) = GetRandomTargetPrefab();

                GameObject target = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);

                targetObjects[spawnIndex] = target;
                targets[spawnIndex] = type;
            }

            // 6) Attendre l'intervalle avant prochain cycle
            float interval = Random.Range(minSpawnInterval, maxSpawnInterval);
            yield return new WaitForSeconds(interval);
        }
    }

    /// <summary>
    /// Choisit un prefab et renvoie aussi le type
    /// </summary>
    private (GameObject, TargetType) GetRandomTargetPrefab()
    {
        int r = Random.Range(0, 100);
        if (r < 60) return (normalTargetPrefab, TargetType.Normal);
        else if (r < 90) return (purpleTargetPrefab, TargetType.Purple);
        else return (goldTargetPrefab, TargetType.Gold);
    }

    /// <summary>
    /// Shuffle d’une liste (algorithme de Fisher-Yates)
    /// </summary>
    private void ShuffleList(List<int> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int rnd = Random.Range(i, list.Count);
            (list[i], list[rnd]) = (list[rnd], list[i]);
        }
    }

    private void TryShoot(InputAction.CallbackContext _, int index)
    {

        if (isReloading) return;

        if (gameOver)
        {
            if (index == 3)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            if (index == 5)
            {
                Application.Quit();
            }

            return;
        }

        if (currentAmmo > 0)
        {
            currentAmmo--;
            ammoImage.sprite = ammoSprites[MAX_AMMO - currentAmmo];
            SpawnSfx(shootSound, 0.5f);
            if (currentAmmo == 0)
            {
                StartCoroutine(Reload());
            }
            HandleHit(index);

        }
        else
        {
            Debug.LogError("No ammo and not reloading!");
        }
    }

    public void HandleHit(int index)
    {
        TargetType targetType = targets[index];
        targets[index] = TargetType.None; // Reset the target after hit
        switch (targetType)
        {
            case TargetType.None:
                score -= 5; // Penalty for hitting nothing
                break;
            case TargetType.Sign:
                SpawnSfx(hitSound);
                nbSignsDestroyed++;
                Destroy(targetObjects[index]);
                targetObjects[index] = null;
                targets[index] = TargetType.None;
                if (nbSignsDestroyed >= MAX_AMMO && !isGameStarted)
                    StartGame();
                break;
            default:
                SpawnSfx(hitSound);
                score += (int)targetType;
                Destroy(targetObjects[index]);
                targetObjects[index] = null;
                targets[index] = TargetType.None;
                break;
        }

        scoreText.text = $"Score: {score}";
    }

    private void SpawnSfx(AudioClip clip, float volume = 1)
    {
        GameObject sfxObject = Instantiate(sfxPrefab);
        sfxObject.GetComponent<AudioSource>().PlayOneShot(clip);
        sfxObject.GetComponent<AudioSource>().volume = volume;
        Destroy(sfxObject, clip.length);
    }

    private IEnumerator Reload()
    {
        isReloading = true;

        SpawnSfx(reloadSound);

        yield return new WaitForSeconds(2f); // reload time

        currentAmmo = MAX_AMMO;
        ammoImage.sprite = ammoSprites[0];
        isReloading = false;
    }

    private void EndGame()
    {
        gameOver = true;

        controls.Player.Disable();

        //On despawn all targets
        for (int i = 0; i < MAX_AMMO; i++)
        {
            if (targetObjects[i] != null)
            {
                Destroy(targetObjects[i]);
                targetObjects[i] = null;
                targets[i] = TargetType.None;
            }
        }

        scoreText.gameObject.SetActive(false);
        timerText.gameObject.SetActive(false);
        ammoImage.gameObject.SetActive(false);


        StartCoroutine(EnableControlsBack());

        musicSource.Stop();
        musicSource.clip = mainMusic;
        musicSource.Play();



        //Spawn les panneaux de fin
        GameObject sign1 = Instantiate(signPrefab, new Vector3(-2, 1, -8), Quaternion.Euler(new Vector3(0, 180, 0)));
        GameObject sign2 = Instantiate(signPrefab, new Vector3(2, 1, -8), Quaternion.Euler(new Vector3(0, 180, 0)));
        GameObject sign3 = Instantiate(signPrefab, new Vector3(0, 1, -8), Quaternion.Euler(new Vector3(0, 180, 0)));

        sign1.GetComponentInChildren<TMP_Text>().text = "Try again ?";

        sign2.GetComponentInChildren<TMP_Text>().text = "Quit";

        sign3.GetComponentInChildren<TMP_Text>().text = $"Final Score:\n{score}";

        Debug.Log("Game Over! Final Score: " + score);
    }

    private IEnumerator EnableControlsBack()
    {
        yield return new WaitForSeconds(2f);
        controls.Player.Enable();
    }
}
