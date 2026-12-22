using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    public string namaMusuh = "Warden";
    public bool isSecretBoss = false;
    public int maxHP = 50;
    public float moveSpeed = 4.5f;
    public int poinSkor = 10;
    public int damageBunker = 12;
    public float durasiKeluarTanah = 1.5f;

    Rigidbody rb;
    Animator animator;
    Transform targetBunker;
    Renderer[] semuaRenderer;
    Color[] warnaAsli;

    int currentHP;
    float timerFlash = 0f;
    float nextJumpTime = 0f;
    bool bisaLompat = false;
    bool sudahMati = false;

    // Status bangkit dari dalam tanah (belum bisa diserang saat baru muncul)
    bool sedangKeluarTanah = false;
    bool sudahMulaiBlendLari = false;
    float timerKeluar = 0f;
    float waktuMulaiLari = 0f;
    Vector3 posBawahTanah;
    Vector3 posPermukaan;
    GameObject efekTanah;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        semuaRenderer = GetComponentsInChildren<Renderer>();
        warnaAsli = new Color[semuaRenderer.Length];
        for (int i = 0; i < semuaRenderer.Length; i++)
        {
            if (semuaRenderer[i] != null && semuaRenderer[i].material != null)
            {
                warnaAsli[i] = semuaRenderer[i].material.color;
            }
        }
    }

    public void MulaiJalan(Transform target, float pengaliKecepatan)
    {
        targetBunker = target;
        moveSpeed = moveSpeed * pengaliKecepatan;
        currentHP = maxHP;

        // Warden berlari kontinu di pasir datar agar langkah kaki selalu sinkron dan tidak berhenti
        bisaLompat = false;
        nextJumpTime = Time.time + 999f;

        if (isSecretBoss)
        {
            sedangKeluarTanah = false;
            transform.rotation = Quaternion.LookRotation(Vector3.left);
            if (rb != null)
            {
                rb.useGravity = false;
                rb.isKinematic = true;
            }
            if (animator != null)
            {
                animator.speed = 1.15f;
                animator.SetBool("isMoving", true);
            }
            if (GameManager.instance != null)
            {
                GameManager.instance.UpdateBarBoss(namaMusuh, currentHP, maxHP);
            }
        }
        else
        {
            sedangKeluarTanah = true;
            timerKeluar = 0f;
            posPermukaan = new Vector3(transform.position.x, 0.05f, transform.position.z);
            posBawahTanah = new Vector3(transform.position.x, -2.6f, transform.position.z);
            transform.position = posBawahTanah;

            if (targetBunker != null)
            {
                Vector3 hadap = targetBunker.position - posPermukaan;
                hadap.y = 0f;
                if (hadap.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(hadap);
            }

            if (rb != null) rb.isKinematic = true;
            if (animator != null)
            {
                animator.speed = 1.0f;
                animator.SetBool("isEmerging", true);
                animator.SetBool("isMoving", false);
            }

            BuatEfekGalianTanah(posPermukaan);
        }
    }

    void BuatEfekGalianTanah(Vector3 posisi)
    {
        efekTanah = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        efekTanah.name = "EfekKeluarTanah";
        Destroy(efekTanah.GetComponent<Collider>());
        efekTanah.transform.position = new Vector3(posisi.x, 0.06f, posisi.z);
        efekTanah.transform.localScale = new Vector3(2.4f, 0.06f, 2.4f);
        Renderer r = efekTanah.GetComponent<Renderer>();
        if (r != null)
        {
            r.material.color = new Color(0.16f, 0.25f, 0.27f);
        }
        Destroy(efekTanah, durasiKeluarTanah + 0.35f);
    }

    void Update()
    {
        if (timerFlash > 0f)
        {
            timerFlash -= Time.deltaTime;
            if (timerFlash <= 0f)
            {
                for (int i = 0; i < semuaRenderer.Length; i++)
                {
                    if (semuaRenderer[i] != null && semuaRenderer[i].material != null)
                    {
                        semuaRenderer[i].material.color = warnaAsli[i];
                    }
                }
            }
        }

        if (sudahMati) return;

        // Proses animasi Warden bangkit dari dalam tanah (belum bisa diserang)
        if (sedangKeluarTanah)
        {
            timerKeluar += Time.deltaTime;
            float t = Mathf.Clamp01(timerKeluar / durasiKeluarTanah);
            float smoothT = t * t * (3f - 2f * t);

            float getar = (1f - t) * 0.04f;
            Vector3 offsetGetar = new Vector3(Mathf.Sin(Time.time * 28f) * getar, 0f, 0f);
            transform.position = Vector3.Lerp(posBawahTanah, posPermukaan, smoothT) + offsetGetar;

            // Mulai crossfade halus ke animasi Lari di 80% akhir bangkit agar menyatu mulus
            if (!sudahMulaiBlendLari && t >= 0.80f)
            {
                sudahMulaiBlendLari = true;
                if (animator != null)
                {
                    animator.speed = Mathf.Clamp(moveSpeed / 4.2f, 0.95f, 1.35f);
                    animator.SetBool("isEmerging", false);
                    animator.SetBool("isMoving", true);
                }
            }

            if (t >= 1f)
            {
                sedangKeluarTanah = false;
                waktuMulaiLari = 0f;
                transform.position = posPermukaan;
                if (rb != null) rb.isKinematic = false;
            }
            return;
        }

        if (bisaLompat && animator != null && Time.time >= nextJumpTime)
        {
            nextJumpTime = Time.time + Random.Range(3.5f, 6.5f);
            animator.SetTrigger("jumpTrigger");
        }
    }

    void FixedUpdate()
    {
        if (sudahMati || sedangKeluarTanah || rb == null) return;

        // Secret Among Us berlari lurus mulus kanan -> kiri tanpa menabrak/membawa Warden
        if (isSecretBoss)
        {
            Vector3 posisiBaru = rb.position + Vector3.left * moveSpeed * Time.fixedDeltaTime;
            posisiBaru.y = 0.05f;
            rb.MovePosition(posisiBaru);
            rb.MoveRotation(Quaternion.LookRotation(Vector3.left));

            if (rb.position.x < -30f)
            {
                sudahMati = true;
                if (GameManager.instance != null && GameManager.instance.panelBoss != null)
                {
                    GameManager.instance.panelBoss.SetActive(false);
                }
                Destroy(gameObject);
            }
            return;
        }

        if (targetBunker == null) return;

        Vector3 arah = targetBunker.position - transform.position;
        arah.y = 0f;

        if (arah.sqrMagnitude > 0.25f)
        {
            arah.Normalize();
            // Akselerasi halus 0.45 detik setelah bangkit supaya langkah pertama menyatu dengan animasi
            waktuMulaiLari += Time.fixedDeltaTime;
            float kecepatanAktif = Mathf.Lerp(0.8f, moveSpeed, Mathf.Clamp01(waktuMulaiLari / 0.45f));
            rb.velocity = new Vector3(arah.x * kecepatanAktif, rb.velocity.y, arah.z * kecepatanAktif);

            Quaternion rotasi = Quaternion.LookRotation(arah);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, rotasi, 6f * Time.fixedDeltaTime));
        }
    }

    public void KenaDamage(int jumlah, Vector3 arahDorong)
    {
        if (sudahMati || sedangKeluarTanah) return;

        currentHP -= jumlah;
        timerFlash = 0.08f;

        for (int i = 0; i < semuaRenderer.Length; i++)
        {
            if (semuaRenderer[i] != null && semuaRenderer[i].material != null)
            {
                semuaRenderer[i].material.color = Color.white;
            }
        }

        if (rb != null && !isSecretBoss && !rb.isKinematic)
        {
            Vector3 dorong = new Vector3(arahDorong.x, 0f, arahDorong.z).normalized;
            rb.AddForce(dorong * 3.5f, ForceMode.Impulse);
        }

        if (GameManager.instance != null)
        {
            GameManager.instance.TampilkanHitmarker();
            if (isSecretBoss)
            {
                GameManager.instance.UpdateBarBoss(namaMusuh, Mathf.Max(0, currentHP), maxHP);
            }
        }

        if (currentHP <= 0)
        {
            MatiAnimasi();
        }
    }

    void MatiAnimasi()
    {
        sudahMati = true;
        gameObject.tag = "Untagged";

        if (GameManager.instance != null)
        {
            GameManager.instance.TambahSkor(poinSkor, isSecretBoss);
        }

        // Hentikan pergerakan dan matikan collider agar tidak menghalangi peluru lain
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (rb != null)
        {
            if (!rb.isKinematic) rb.velocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // Mainkan animasi mati buatan Blender (Warden_Mati)
        if (!isSecretBoss && animator != null)
        {
            animator.speed = 1.0f;
            animator.SetBool("isMoving", false);
            animator.SetTrigger("dieTrigger");
            Destroy(gameObject, 1.7f);
        }
        else
        {
            Destroy(gameObject, 0.25f);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (sudahMati || isSecretBoss || sedangKeluarTanah) return;
        if (other.CompareTag("Bunker"))
        {
            sudahMati = true;
            if (GameManager.instance != null)
            {
                GameManager.instance.KurangiHP(damageBunker);
            }
            Destroy(gameObject);
        }
    }
}
