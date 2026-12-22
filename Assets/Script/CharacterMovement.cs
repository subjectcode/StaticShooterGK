using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterMovement : MonoBehaviour
{
    Rigidbody rb;
    Animator animator;

    public CameraMovement cameraMovement;
    public Transform senjata;
    public Transform titikTembak;
    public GameObject muzzleFlash;

    // Prefab peluru
    public GameObject peluruPrefab;
    public GameObject peluruBesarPrefab;

    // Model karakter & 4 model senjata upgrade (Lv.1 Pistol -> Lv.2 SMG -> Lv.3 AK-47 -> Lv.4 Sculk)
    public GameObject modelPlayer;
    public GameObject modelAmongUs;
    public GameObject[] daftarModelSenjata;

    // Pengaturan gerak (seperti ACT5 & LA6)
    public float moveSpeed = 7f;
    public float jumpForce = 5.5f;
    public float rotationSpeed = 14f;
    public float batasGerakX = 7.5f;

    // Pengaturan senjata awal (Level 1 = Pistol Semi-Auto)
    public float fireRate = 0.26f;
    public float bulletSpeed = 58f;
    public int bulletDamage = 30;
    public int maxAmmo = 12;
    public float reloadTime = 1.15f;
    public float cooldownTembakBesar = 4f;
    public bool fullAuto = false;

    // Sistem Upgrade Senjata (tukar poin dengan tombol U)
    public int levelSenjata = 1;
    public string namaSenjata = "PISTOL";
    public int[] biayaUpgrade = { 80, 180, 320 };

    private bool isGrounded = true;
    private int currentAmmo;
    private float cooldownTembak = 0f;
    private float waktuTembakBesarSiap = 0f;
    private bool isReloading = false;
    private float selesaiReload = 0f;
    private float muzzleTimer = 0f;
    private bool modeOverdrive = false;
    private Vector3 senjataBaseScale = Vector3.one;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

        if (senjata != null)
        {
            senjataBaseScale = senjata.localScale;
        }
        TerapkanStatSenjata(1);
        currentAmmo = maxAmmo;

        if (modelPlayer != null) modelPlayer.SetActive(true);
        if (modelAmongUs != null) modelAmongUs.SetActive(false);
        if (muzzleFlash != null) muzzleFlash.SetActive(false);

        UpdateInfoSenjata();
    }

    void Update()
    {
        if (GameManager.instance != null && (GameManager.instance.isPaused || GameManager.instance.isGameOver))
            return;

        if (cooldownTembak > 0f)
        {
            cooldownTembak -= Time.deltaTime;
        }

        if (muzzleTimer > 0f)
        {
            muzzleTimer -= Time.deltaTime;
            if (muzzleTimer <= 0f && muzzleFlash != null)
            {
                muzzleFlash.SetActive(false);
            }
        }

        if (senjata != null)
        {
            senjata.localScale = Vector3.Lerp(senjata.localScale, senjataBaseScale, Time.deltaTime * 10f);
        }

        // Upgrade senjata pakai tombol U jika poin cukup
        if (Input.GetKeyDown(KeyCode.U))
        {
            CobaUpgradeSenjata();
        }

        // Lompat dengan Space
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.velocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
        }

        // Reload dengan R
        if (isReloading)
        {
            if (Time.time >= selesaiReload)
            {
                isReloading = false;
                currentAmmo = maxAmmo;
                if (animator != null) animator.SetBool("isReloading", false);
            }
        }
        else
        {
            if (Input.GetKeyDown(KeyCode.R) && currentAmmo < maxAmmo)
            {
                MulaiReload();
            }

            CekTembak();
        }

        UpdateInfoSenjata();
    }

    void FixedUpdate()
    {
        if (GameManager.instance != null && (GameManager.instance.isPaused || GameManager.instance.isGameOver))
            return;

        float moveX = Input.GetAxisRaw("Horizontal");

        Vector3 targetVelocity = new Vector3(moveX * moveSpeed, rb.velocity.y, 0f);
        rb.velocity = targetVelocity;

        Vector3 pos = rb.position;
        if (pos.x < -batasGerakX || pos.x > batasGerakX)
        {
            pos.x = Mathf.Clamp(pos.x, -batasGerakX, batasGerakX);
            rb.position = pos;
        }

        bool isMoving = moveX != 0;
        if (animator != null) animator.SetBool("isMoving", isMoving);

        if (cameraMovement != null)
        {
            Quaternion targetRot = Quaternion.Euler(0f, cameraMovement.currentYaw, 0f);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime));

            if (senjata != null)
            {
                Vector3 titikBidik = cameraMovement.AmbilTitikBidik();
                Vector3 arah = (titikBidik - senjata.position).normalized;
                if (arah.sqrMagnitude > 0.001f)
                {
                    senjata.rotation = Quaternion.Slerp(senjata.rotation, Quaternion.LookRotation(arah), rotationSpeed * Time.fixedDeltaTime);
                }
            }
        }
    }

    void CekTembak()
    {
        float jedaTembak = modeOverdrive ? fireRate * 0.65f : fireRate;
        int damageAktif = modeOverdrive ? Mathf.RoundToInt(bulletDamage * 1.4f) : bulletDamage;

        // Klik kiri tahan selalu menembak lancar sampai ammo habis sesuai kecepatan senjata
        if (Input.GetMouseButton(0) && cooldownTembak <= 0f)
        {
            if (currentAmmo <= 0)
            {
                MulaiReload();
                return;
            }

            cooldownTembak = jedaTembak;
            currentAmmo--;
            TembakPeluru(peluruPrefab, bulletSpeed, damageAktif, false);

            if (cameraMovement != null) cameraMovement.TambahRecoil(fullAuto ? 0.8f : 1.2f);
            if (animator != null) animator.SetTrigger("shootTrigger");

            if (currentAmmo <= 0)
            {
                MulaiReload();
            }
        }

        // Bom area (Klik Kanan)
        if (Input.GetMouseButtonDown(1) && Time.time >= waktuTembakBesarSiap)
        {
            waktuTembakBesarSiap = Time.time + cooldownTembakBesar;
            int boomDmg = modeOverdrive ? 110 : 75;
            TembakPeluru(peluruBesarPrefab, 36f, boomDmg, true);

            if (cameraMovement != null) cameraMovement.TambahRecoil(3.5f);
            if (animator != null) animator.SetTrigger("shootTrigger");
        }
    }

    void TembakPeluru(GameObject prefab, float speed, int damage, bool meledak)
    {
        if (prefab == null || titikTembak == null || cameraMovement == null) return;

        Vector3 titikBidik = cameraMovement.AmbilTitikBidik();
        Vector3 arah = (titikBidik - titikTembak.position).normalized;

        GameObject peluru = Instantiate(prefab, titikTembak.position, Quaternion.LookRotation(arah));
        Bullet b = peluru.GetComponent<Bullet>();
        if (b != null)
        {
            b.Tembak(arah, speed, damage, meledak);
        }

        if (muzzleFlash != null)
        {
            muzzleFlash.SetActive(true);
            muzzleTimer = 0.045f;
        }
    }

    void MulaiReload()
    {
        isReloading = true;
        selesaiReload = Time.time + reloadTime;
        if (animator != null) animator.SetBool("isReloading", true);
    }

    public int BiayaUpgradeBerikutnya()
    {
        int idx = levelSenjata - 1;
        if (idx >= 0 && idx < biayaUpgrade.Length)
        {
            return biayaUpgrade[idx];
        }
        return -1; // Sudah level MAX
    }

    public void CobaUpgradeSenjata()
    {
        int biaya = BiayaUpgradeBerikutnya();
        if (biaya < 0 || GameManager.instance == null) return;

        if (GameManager.instance.PakaiPoinUpgrade(biaya))
        {
            TerapkanStatSenjata(levelSenjata + 1);
            currentAmmo = maxAmmo;
            isReloading = false;
            cooldownTembak = 0f;
            if (animator != null) animator.SetBool("isReloading", false);
            if (senjata != null) senjata.localScale = senjataBaseScale * 1.15f;
            GameManager.instance.TampilkanPesan("UPGRADE SUKSES: " + namaSenjata + "!", 2.5f);
            UpdateInfoSenjata();
        }
        else
        {
            GameManager.instance.TampilkanPesan("POIN BELUM CUKUP (" + biaya + " POIN)", 1.5f);
        }
    }

    void TerapkanStatSenjata(int level)
    {
        levelSenjata = level;

        float jarakUjungLaras = 0.78f;

        if (level == 1)
        {
            namaSenjata = "PISTOL (LV.1)";
            fullAuto = true;
            fireRate = 0.30f;
            bulletDamage = 30;
            maxAmmo = 12;
            jarakUjungLaras = 0.78f;
        }
        else if (level == 2)
        {
            namaSenjata = "SMG TAKTIS (LV.2)";
            fullAuto = true;
            fireRate = 0.15f;
            bulletDamage = 42;
            maxAmmo = 22;
            jarakUjungLaras = 1.05f;
        }
        else if (level == 3)
        {
            namaSenjata = "AK-47 RIFLE (LV.3)";
            fullAuto = true;
            fireRate = 0.11f;
            bulletDamage = 62;
            maxAmmo = 32;
            jarakUjungLaras = 1.40f;
        }
        else
        {
            namaSenjata = "SCULK RIFLE (MAX)";
            fullAuto = true;
            fireRate = 0.08f;
            bulletDamage = 88;
            maxAmmo = 42;
            jarakUjungLaras = 1.48f;
        }

        if (titikTembak != null)
        {
            titikTembak.localPosition = new Vector3(0f, 0.04f, jarakUjungLaras);
        }

        // Ganti model 3D senjata sesuai level upgrade
        if (daftarModelSenjata != null && daftarModelSenjata.Length > 0)
        {
            int idxAktif = Mathf.Clamp(level - 1, 0, daftarModelSenjata.Length - 1);
            for (int i = 0; i < daftarModelSenjata.Length; i++)
            {
                if (daftarModelSenjata[i] != null)
                {
                    daftarModelSenjata[i].SetActive(i == idxAktif);
                }
            }
        }
    }

    public void BukaSkinAmongUs()
    {
        modeOverdrive = true;
        if (modelPlayer != null) modelPlayer.SetActive(false);
        if (modelAmongUs != null) modelAmongUs.SetActive(true);
    }

    void UpdateInfoSenjata()
    {
        if (GameManager.instance == null) return;
        float siapBom = 1f - Mathf.Clamp01((waktuTembakBesarSiap - Time.time) / cooldownTembakBesar);
        GameManager.instance.UpdateAmmo(currentAmmo, maxAmmo, isReloading, siapBom, namaSenjata, BiayaUpgradeBerikutnya());
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
        }
    }
}
