using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterMovement : MonoBehaviour
{
    Rigidbody rb;
    Animator animator;
    Animator animatorNormal;
    Animator animatorAmongUs;

    public CameraMovement cameraMovement;
    public Transform senjata;
    public Transform titikTembak;
    public GameObject muzzleFlash;

    // Prefab peluru
    public GameObject peluruPrefab;
    public GameObject peluruBesarPrefab;

    // Model karakter (Normal Berbaju & Secret Skin Among Us) + 4 model senjata upgrade
    public GameObject modelPlayer;
    public GameObject modelAmongUs;
    public Transform peganganNormal;
    public Transform peganganAmongUs;
    public GameObject[] daftarModelSenjata;

    // Pengaturan gerak (seperti ACT5 & LA6)
    public float moveSpeed = 7f;
    public float jumpForce = 5.5f;
    public float rotationSpeed = 14f;
    public float batasGerakX = 7.5f;

    // Pengaturan senjata awal (Level 1 = Pistol M1911)
    public float fireRate = 0.30f;
    public float bulletSpeed = 58f;
    public int bulletDamage = 30;
    public int maxAmmo = 12;
    public float reloadTime = 1.2f;
    public float cooldownTembakBesar = 4f;
    public bool fullAuto = true;

    // Sistem Upgrade Senjata (tukar poin dengan tombol U)
    public int levelSenjata = 1;
    public string namaSenjata = "PISTOL M1911 (LV.1)";
    public int[] biayaUpgrade = { 80, 180, 320 };

    private bool isGrounded = true;
    private int currentAmmo;
    private float cooldownTembak = 0f;
    private float waktuTembakBesarSiap = 0f;
    private bool isReloading = false;
    private float mulaiReloadTime = 0f;
    private float selesaiReload = 0f;
    private float muzzleTimer = 0f;
    private bool modeOverdrive = false;
    private Vector3 senjataBaseScale = Vector3.one;
    private Vector3 senjataBasePos = new Vector3(0.42f, 1.42f, 0.78f);
    private float recoilKickZ = 0f;
    private float bodyShakeTimer = 0f;
    private float timerStatusTembak = 0f;
    private float fppBobTimer = 0f;
    private float lastMoveX = 0f;
    private bool lastModeFPS = false;

    // Offset posisi senjata saat mode FPP (terlihat jelas di sudut kanan bawah kamera)
    private Vector3 fppWeaponOffset = new Vector3(0.28f, -0.22f, 0.56f);

    // Referensi Magazine aktif untuk animasi lepas-pasang saat reload
    private Transform magAktif;
    private Vector3 magPosisiAsli;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

        if (modelPlayer != null)
        {
            modelPlayer.SetActive(true);
            animatorNormal = modelPlayer.GetComponentInChildren<Animator>();
            if (peganganNormal == null) peganganNormal = CariTransform(modelPlayer.transform, "PeganganSenjata");
        }
        if (modelAmongUs != null)
        {
            animatorAmongUs = modelAmongUs.GetComponentInChildren<Animator>();
            if (peganganAmongUs == null) peganganAmongUs = CariTransform(modelAmongUs.transform, "PeganganSenjata");
            modelAmongUs.SetActive(false);
        }

        if (senjata != null)
        {
            senjataBaseScale = Vector3.one;
        }
        reloadTime = 1.4f;
        TerapkanStatSenjata(1);
        currentAmmo = maxAmmo;

        if (muzzleFlash != null) muzzleFlash.SetActive(false);

        lastModeFPS = (cameraMovement != null && cameraMovement.modeFPS);
        UpdateVisibilitasModel();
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
        if (timerStatusTembak > 0f)
        {
            timerStatusTembak -= Time.deltaTime;
        }
        SetAnimBool("isShooting", !isReloading && timerStatusTembak > 0f);

        if (muzzleTimer > 0f)
        {
            muzzleTimer -= Time.deltaTime;
            if (muzzleTimer <= 0f && muzzleFlash != null)
            {
                muzzleFlash.SetActive(false);
            }
        }

        bool sedangFPS = (cameraMovement != null && cameraMovement.modeFPS);
        if (sedangFPS != lastModeFPS)
        {
            lastModeFPS = sedangFPS;
            UpdateVisibilitasModel();
        }

        if (senjata != null)
        {
            senjata.localScale = Vector3.Lerp(senjata.localScale, senjataBaseScale, Time.deltaTime * 10f);
            recoilKickZ = Mathf.Lerp(recoilKickZ, 0f, Time.deltaTime * 16f);
        }

        // Getaran halus pada tubuh karakter saat menembak (hanya saat TPS)
        if (bodyShakeTimer > 0f)
        {
            bodyShakeTimer -= Time.deltaTime;
            if (!sedangFPS)
            {
                float g = bodyShakeTimer * 0.35f;
                Vector3 shake = new Vector3(Random.Range(-g, g), 0f, -g * 1.4f);
                if (modelPlayer != null) modelPlayer.transform.localPosition = shake;
                if (modelAmongUs != null) modelAmongUs.transform.localPosition = shake;
            }
        }
        else if (!sedangFPS)
        {
            if (modelPlayer != null) modelPlayer.transform.localPosition = Vector3.zero;
            if (modelAmongUs != null) modelAmongUs.transform.localPosition = Vector3.zero;
        }

        if (Input.GetKeyDown(KeyCode.U))
        {
            CobaUpgradeSenjata();
        }

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.velocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
        }

        if (isReloading)
        {
            AnimasiReloadMagazin();
            if (Time.time >= selesaiReload)
            {
                SelesaiReload();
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
        lastMoveX = moveX;

        Vector3 targetVelocity = new Vector3(moveX * moveSpeed, rb.velocity.y, 0f);
        rb.velocity = targetVelocity;

        Vector3 pos = rb.position;
        if (pos.x < -batasGerakX || pos.x > batasGerakX)
        {
            pos.x = Mathf.Clamp(pos.x, -batasGerakX, batasGerakX);
            rb.position = pos;
        }

        bool isMoving = moveX != 0;
        SetAnimBool("isMoving", isMoving);

        if (cameraMovement != null)
        {
            Quaternion targetRot = Quaternion.Euler(0f, cameraMovement.currentYaw, 0f);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime));
        }
    }

    void LateUpdate()
    {
        if (GameManager.instance != null && (GameManager.instance.isPaused || GameManager.instance.isGameOver))
            return;

        // Di mode TPS, senjata menempel langsung di bone tangan kanan (PeganganSenjata) dan membidik ke crosshair
        if (cameraMovement != null && !cameraMovement.modeFPS && senjata != null)
        {
            Transform socket = modeOverdrive ? peganganAmongUs : peganganNormal;
            if (socket != null)
            {
                if (senjata.parent != socket)
                {
                    senjata.SetParent(socket, false);
                    senjata.localScale = senjataBaseScale;
                }
                Vector3 titikBidik = cameraMovement.AmbilTitikBidik();
                Vector3 arah = (titikBidik - socket.position).normalized;
                if (arah.sqrMagnitude > 0.001f)
                {
                    Quaternion aimRot = Quaternion.LookRotation(arah);
                    if (isReloading)
                    {
                        aimRot = aimRot * Quaternion.Euler(-10f, -22f, 22f);
                    }
                    senjata.rotation = Quaternion.Slerp(senjata.rotation, aimRot, rotationSpeed * Time.deltaTime);
                }
                senjata.position = socket.position - senjata.forward * recoilKickZ;
            }
        }
    }

    public void UpdateSenjataFPP()
    {
        if (cameraMovement == null || senjata == null) return;
        Transform cam = cameraMovement.transform;
        bool bergerak = Mathf.Abs(lastMoveX) > 0.01f;
        fppBobTimer += Time.deltaTime * (bergerak ? 10.5f : 2.4f);

        // Gerakan napas / ayunan jalan + getaran halus saat menembak di FPP
        float swayX = bergerak ? Mathf.Sin(fppBobTimer) * 0.018f : Mathf.Sin(fppBobTimer) * 0.005f;
        float swayY = bergerak ? Mathf.Abs(Mathf.Cos(fppBobTimer)) * 0.014f : Mathf.Cos(fppBobTimer * 2f) * 0.004f;
        float jitterX = bodyShakeTimer > 0f ? Random.Range(-0.008f, 0.008f) : 0f;
        float jitterY = bodyShakeTimer > 0f ? Random.Range(-0.006f, 0.006f) : 0f;

        Vector3 posOffset = fppWeaponOffset + new Vector3(swayX + jitterX, swayY + jitterY, -recoilKickZ * 1.15f);
        Vector3 rotOffset = new Vector3(-recoilKickZ * 140f, 0f, -lastMoveX * 3.5f);

        // Animasi reload khusus FPP: senjata diangkat & dimiringkan fokus ke kamera agar magazin terlihat jelas
        if (isReloading)
        {
            float t = Mathf.Clamp01((Time.time - mulaiReloadTime) / Mathf.Max(0.01f, reloadTime));
            float faktorMiring = 0f;
            float hentakanMasuk = 0f;

            if (t < 0.20f)
            {
                faktorMiring = Mathf.SmoothStep(0f, 1f, t / 0.20f);
            }
            else if (t < 0.80f)
            {
                faktorMiring = 1f;
                // Hentakan kecil saat magazin baru masuk mengunci
                if (t > 0.72f)
                {
                    hentakanMasuk = Mathf.Sin(((t - 0.72f) / 0.08f) * Mathf.PI) * 0.025f;
                }
            }
            else
            {
                faktorMiring = Mathf.SmoothStep(1f, 0f, (t - 0.80f) / 0.20f);
            }

            posOffset += new Vector3(-0.10f * faktorMiring, 0.04f * faktorMiring + hentakanMasuk, -0.05f * faktorMiring);
            rotOffset += new Vector3((-15f * faktorMiring) - (hentakanMasuk * 220f), -20f * faktorMiring, 30f * faktorMiring);
        }

        senjata.position = cam.TransformPoint(posOffset);
        senjata.rotation = cam.rotation * Quaternion.Euler(rotOffset);
    }

    void UpdateVisibilitasModel()
    {
        bool sembunyi = (cameraMovement != null && cameraMovement.modeFPS);
        if (sembunyi)
        {
            // Lepas dulu Senjata ke Player sebelum menyembunyikan body agar senjata tetap tampil di FPP
            if (senjata != null && senjata.parent != transform)
            {
                senjata.SetParent(transform, true);
                senjata.localScale = senjataBaseScale;
            }
            if (modelPlayer != null) modelPlayer.SetActive(false);
            if (modelAmongUs != null) modelAmongUs.SetActive(false);
        }
        else
        {
            if (modelPlayer != null) modelPlayer.SetActive(!modeOverdrive);
            if (modelAmongUs != null) modelAmongUs.SetActive(modeOverdrive);

            Transform socket = modeOverdrive ? peganganAmongUs : peganganNormal;
            if (senjata != null && socket != null)
            {
                senjata.SetParent(socket, false);
                senjata.localPosition = Vector3.zero;
                senjata.localRotation = Quaternion.identity;
                senjata.localScale = senjataBaseScale;
            }
        }
    }

    Transform CariTransform(Transform root, string nama)
    {
        if (root.name == nama) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform f = CariTransform(root.GetChild(i), nama);
            if (f != null) return f;
        }
        return null;
    }

    void CekTembak()
    {
        float jedaTembak = modeOverdrive ? fireRate * 0.65f : fireRate;
        int damageAktif = modeOverdrive ? Mathf.RoundToInt(bulletDamage * 1.4f) : bulletDamage;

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

            if (cameraMovement != null) cameraMovement.TambahRecoil(0.45f);
            recoilKickZ = 0.065f;
            bodyShakeTimer = 0.09f;
            timerStatusTembak = Mathf.Max(jedaTembak + 0.08f, 0.22f);
            SetAnimTrigger("shootTrigger");

            if (currentAmmo <= 0)
            {
                MulaiReload();
            }
        }

        if (Input.GetMouseButtonDown(1) && Time.time >= waktuTembakBesarSiap)
        {
            waktuTembakBesarSiap = Time.time + cooldownTembakBesar;
            int boomDmg = modeOverdrive ? 110 : 75;
            TembakPeluru(peluruBesarPrefab, 36f, boomDmg, true);

            if (cameraMovement != null) cameraMovement.TambahRecoil(1.4f);
            recoilKickZ = 0.12f;
            bodyShakeTimer = 0.16f;
            timerStatusTembak = 0.28f;
            SetAnimTrigger("shootTrigger");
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
        timerStatusTembak = 0f;
        mulaiReloadTime = Time.time;
        selesaiReload = Time.time + reloadTime;
        SetAnimBool("isShooting", false);
        SetAnimBool("isReloading", true);
    }

    void SelesaiReload()
    {
        isReloading = false;
        currentAmmo = maxAmmo;
        if (magAktif != null) magAktif.localPosition = magPosisiAsli;
        SetAnimBool("isReloading", false);
    }

    void AnimasiReloadMagazin()
    {
        if (magAktif == null) return;
        float t = Mathf.Clamp01((Time.time - mulaiReloadTime) / Mathf.Max(0.01f, reloadTime));

        // Sinkron dengan tangan kiri ambil magazin dari kantong kiri lalu masukkan ke senjata
        float turun = 0f;
        float geserKiri = 0f;
        if (t < 0.25f)
        {
            // Lepas magazin lama turun
            turun = t / 0.25f;
        }
        else if (t < 0.58f)
        {
            // Tangan kiri mengambil magazin baru dari kantong pinggang kiri
            turun = 1.15f;
            geserKiri = -0.35f;
        }
        else if (t < 0.85f)
        {
            // Tangan kiri mengangkat & memasukkan magazin baru ke senjata
            float p = (t - 0.58f) / 0.27f;
            turun = Mathf.Lerp(1.15f, 0f, p);
            geserKiri = Mathf.Lerp(-0.35f, 0f, p);
        }

        // Di local space senjata (diputar X=-90, Z=180), bawah = -Z lokal, kiri = +X lokal
        bool sedangFPS = (cameraMovement != null && cameraMovement.modeFPS);
        if (sedangFPS)
        {
            // Di FPP: magazin keluar lurus ke bawah lalu masuk lurus ke atas dengan jelas di depan kamera
            magAktif.localPosition = magPosisiAsli + new Vector3(0f, 0f, -0.42f * turun);
        }
        else
        {
            magAktif.localPosition = magPosisiAsli + new Vector3(-geserKiri, 0f, -0.34f * turun);
        }
    }

    public int BiayaUpgradeBerikutnya()
    {
        int idx = levelSenjata - 1;
        if (idx >= 0 && idx < biayaUpgrade.Length)
        {
            return biayaUpgrade[idx];
        }
        return -1;
    }

    public void CobaUpgradeSenjata()
    {
        int biaya = BiayaUpgradeBerikutnya();
        if (biaya < 0 || GameManager.instance == null) return;

        if (GameManager.instance.PakaiPoinUpgrade(biaya))
        {
            if (magAktif != null) magAktif.localPosition = magPosisiAsli;
            TerapkanStatSenjata(levelSenjata + 1);
            currentAmmo = maxAmmo;
            isReloading = false;
            cooldownTembak = 0f;
            SetAnimBool("isReloading", false);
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
            namaSenjata = "PISTOL M1911 (LV.1)";
            fullAuto = true;
            fireRate = 0.30f;
            bulletDamage = 30;
            maxAmmo = 12;
            jarakUjungLaras = 0.72f;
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

        magAktif = null;
        if (daftarModelSenjata != null && daftarModelSenjata.Length > 0)
        {
            int idxAktif = Mathf.Clamp(level - 1, 0, daftarModelSenjata.Length - 1);
            for (int i = 0; i < daftarModelSenjata.Length; i++)
            {
                if (daftarModelSenjata[i] != null)
                {
                    bool aktif = (i == idxAktif);
                    daftarModelSenjata[i].SetActive(aktif);
                    if (aktif)
                    {
                        magAktif = CariMagazine(daftarModelSenjata[i].transform);
                        if (magAktif != null) magPosisiAsli = magAktif.localPosition;
                    }
                }
            }
        }
    }

    Transform CariMagazine(Transform root)
    {
        if (root.name.Contains("Magazine")) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform f = CariMagazine(root.GetChild(i));
            if (f != null) return f;
        }
        return null;
    }

    void SetAnimBool(string param, bool val)
    {
        if (animator != null) animator.SetBool(param, val);
        if (animatorNormal != null && animatorNormal.gameObject.activeInHierarchy) animatorNormal.SetBool(param, val);
        if (animatorAmongUs != null && animatorAmongUs.gameObject.activeInHierarchy) animatorAmongUs.SetBool(param, val);
    }

    void SetAnimTrigger(string param)
    {
        if (animator != null) animator.SetTrigger(param);
        if (animatorNormal != null && animatorNormal.gameObject.activeInHierarchy) animatorNormal.SetTrigger(param);
        if (animatorAmongUs != null && animatorAmongUs.gameObject.activeInHierarchy) animatorAmongUs.SetTrigger(param);
    }

    public void BukaSkinAmongUs()
    {
        modeOverdrive = true;
        UpdateVisibilitasModel();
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
