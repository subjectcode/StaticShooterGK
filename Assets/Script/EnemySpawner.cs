using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject wardenPrefab;
    public GameObject bossAmongUsPrefab;
    public GameObject tntPrefab;

    public Transform targetBunker;
    public Transform[] titikSpawn;

    public float intervalSpawn = 1.25f;
    public float intervalTNT = 12f;
    public int maksMusuh = 24;

    float waktuSpawnBerikutnya = 0f;
    float waktuTNTBerikutnya = 0f;
    int waveSekarang = 1;

    void Start()
    {
        // Langsung munculkan 3 Warden keluar dari tanah di awal game biar tidak menunggu lama
        for (int i = 0; i < 3; i++)
        {
            SpawnWarden();
        }
        waktuSpawnBerikutnya = Time.time + 1.0f;
        waktuTNTBerikutnya = Time.time + 6f;
    }

    void Update()
    {
        if (GameManager.instance != null && (GameManager.instance.isPaused || GameManager.instance.isGameOver))
            return;

        if (Time.time >= waktuSpawnBerikutnya)
        {
            int jumlahAktif = GameObject.FindGameObjectsWithTag("Enemy").Length;
            int jumlahSpawn = (waveSekarang >= 2 && Random.value < 0.45f) ? 2 : 1;

            for (int i = 0; i < jumlahSpawn; i++)
            {
                if (jumlahAktif + i < maksMusuh)
                {
                    SpawnWarden();
                }
            }

            float jeda = Mathf.Max(0.45f, intervalSpawn - (waveSekarang - 1) * 0.14f);
            waktuSpawnBerikutnya = Time.time + jeda;
        }

        if (Time.time >= waktuTNTBerikutnya)
        {
            if (GameObject.FindGameObjectsWithTag("TNT").Length < 2)
            {
                SpawnTNT();
            }
            waktuTNTBerikutnya = Time.time + intervalTNT;
        }
    }

    public void NaikWave(int waveBaru)
    {
        waveSekarang = waveBaru;
        // Bonus burst 2 musuh setiap naik wave
        SpawnWarden();
        SpawnWarden();
    }

    void SpawnWarden()
    {
        if (wardenPrefab == null || titikSpawn == null || titikSpawn.Length == 0) return;

        Transform sp = titikSpawn[Random.Range(0, titikSpawn.Length)];
        // Sebar posisi keluar dari tanah di zona gurun tengah-belakang
        Vector3 acak = new Vector3(Random.Range(-3.5f, 3.5f), 0f, Random.Range(-10f, 3f));
        GameObject musuh = Instantiate(wardenPrefab, sp.position + acak, Quaternion.identity);

        EnemyMovement em = musuh.GetComponent<EnemyMovement>();
        if (em != null)
        {
            float pengali = 1f + (waveSekarang - 1) * 0.14f;
            em.MulaiJalan(targetBunker, pengali);
        }
    }

    void SpawnTNT()
    {
        if (tntPrefab == null) return;
        Vector3 pos = new Vector3(Random.Range(-14f, 14f), 1.0f, Random.Range(0f, 20f));
        Instantiate(tntPrefab, pos, Quaternion.identity);
    }

    // Secret Among Us muncul masuk akal dari balik bukit/reruntuhan KANAN (+X) melintas mulus ke KIRI (-X)
    public void SpawnSecretBoss()
    {
        if (bossAmongUsPrefab == null) return;

        Vector3 posisiKanan = new Vector3(26f, 0.05f, 10f);
        GameObject boss = Instantiate(bossAmongUsPrefab, posisiKanan, Quaternion.LookRotation(Vector3.left));

        EnemyMovement em = boss.GetComponent<EnemyMovement>();
        if (em != null)
        {
            em.MulaiJalan(targetBunker, 1f);
        }
    }
}
