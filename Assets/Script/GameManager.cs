using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public int maxHP = 100;
    public int skorPemicuBoss = 100;

    public EnemySpawner spawner;
    public CharacterMovement player;
    public CameraMovement kamera;

    // UI HUD utama
    public Text scoreText;
    public Text waveText;
    public Text ammoText;
    public Text senjataText;
    public Text upgradeText;
    public Text kameraText;
    public Text pesanText;
    public Image hpFill;
    public Text hpText;
    public Image hitmarker;
    public Image damageFlash;
    public Image skillFill;

    // UI Boss (muncul saat skor 100)
    public GameObject panelBoss;
    public Image bossHpFill;
    public Text bossNamaText;

    // Panel Pause dan Game Over
    public GameObject panelPause;
    public Slider sliderSensitivity;
    public Text teksSensitivity;
    public GameObject panelGameOver;
    public Text finalScoreText;
    public Text finalHighScoreText;

    public bool isGameOver = false;
    public bool isPaused = false;

    int score = 0;
    int poinUpgrade = 0;
    int wave = 1;
    int currentHP;
    int combo = 0;
    float timerCombo = 0f;
    int killDiWave = 0;
    bool bossSudahMuncul = false;
    bool skinTerbuka = false;
    float timerHitmarker = 0f;
    float alphaFlash = 0f;
    float timerPesan = 0f;

    void Awake()
    {
        instance = this;
        SessionScoreManager.EnsureExists();
    }

    void Start()
    {
        Time.timeScale = 1f;
        currentHP = maxHP;

        if (panelPause != null) panelPause.SetActive(false);
        if (panelGameOver != null) panelGameOver.SetActive(false);
        if (panelBoss != null) panelBoss.SetActive(false);
        if (hitmarker != null) hitmarker.enabled = false;
        if (damageFlash != null) AturAlpha(damageFlash, 0f);

        UpdateHUD();
        TampilkanPesan("WAVE 1 - JAGA BUKIT PASIR!", 2.2f);

        float sens = PlayerPrefs.GetFloat("MouseSensitivity", 3.0f);
        if (sliderSensitivity != null) sliderSensitivity.value = sens;
        if (teksSensitivity != null) teksSensitivity.text = "SENSITIVITY: " + sens.ToString("0.0");
    }

    public void UbahSensitivity(float nilai)
    {
        if (kamera != null)
        {
            kamera.SetSensitivity(nilai);
        }
        else
        {
            PlayerPrefs.SetFloat("MouseSensitivity", nilai);
            PlayerPrefs.Save();
        }

        if (teksSensitivity != null)
        {
            teksSensitivity.text = "SENSITIVITY: " + nilai.ToString("0.0");
        }
    }

    void Update()
    {
        if (isGameOver) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }

        if (timerCombo > 0f)
        {
            timerCombo -= Time.deltaTime;
            if (timerCombo <= 0f)
            {
                combo = 0;
                UpdateHUD();
            }
        }

        if (timerHitmarker > 0f)
        {
            timerHitmarker -= Time.deltaTime;
            if (timerHitmarker <= 0f && hitmarker != null) hitmarker.enabled = false;
        }

        if (alphaFlash > 0f && damageFlash != null)
        {
            alphaFlash = Mathf.MoveTowards(alphaFlash, 0f, Time.deltaTime * 1.8f);
            AturAlpha(damageFlash, alphaFlash);
        }

        if (timerPesan > 0f)
        {
            timerPesan -= Time.deltaTime;
            if (timerPesan <= 0f && pesanText != null) pesanText.text = "";
        }
    }

    public void TambahSkor(int poin, bool dariBoss)
    {
        if (isGameOver) return;

        combo++;
        timerCombo = 4f;
        int pengali = Mathf.Clamp(1 + (combo / 5), 1, 3);
        int didapat = poin * pengali;

        score += didapat;
        poinUpgrade += didapat;

        if (SessionScoreManager.Instance != null)
        {
            SessionScoreManager.Instance.SubmitScore(score);
        }

        killDiWave++;
        if (killDiWave >= 8 + wave * 2)
        {
            killDiWave = 0;
            wave++;
            if (spawner != null) spawner.NaikWave(wave);
            TampilkanPesan("WAVE " + wave + " DIMULAI!", 2.2f);
        }

        if (dariBoss)
        {
            if (panelBoss != null) panelBoss.SetActive(false);
            if (!skinTerbuka)
            {
                skinTerbuka = true;
                if (player != null) player.BukaSkinAmongUs();
                TampilkanPesan("SECRET AMONG US KALAH! OVERDRIVE AKTIF!", 4f);
            }
        }
        else if (!bossSudahMuncul && score >= skorPemicuBoss)
        {
            bossSudahMuncul = true;
            if (spawner != null) spawner.SpawnSecretBoss();
            TampilkanPesan("AWAS! SECRET AMONG US MELINTAS DARI KANAN!", 3.5f);
        }

        UpdateHUD();
    }

    public bool PakaiPoinUpgrade(int biaya)
    {
        if (poinUpgrade < biaya) return false;
        poinUpgrade -= biaya;
        UpdateHUD();
        return true;
    }

    public void UpdateBarBoss(string nama, int hp, int hpMaks)
    {
        if (panelBoss != null) panelBoss.SetActive(true);
        if (bossNamaText != null) bossNamaText.text = nama;
        if (bossHpFill != null) bossHpFill.fillAmount = Mathf.Clamp01((float)hp / Mathf.Max(1, hpMaks));
    }

    public void TampilkanHitmarker()
    {
        if (hitmarker != null)
        {
            hitmarker.enabled = true;
            timerHitmarker = 0.09f;
        }
    }

    public void KurangiHP(int damage)
    {
        if (isGameOver) return;

        currentHP = Mathf.Max(0, currentHP - damage);
        alphaFlash = 0.4f;
        if (damageFlash != null) AturAlpha(damageFlash, alphaFlash);

        UpdateHUD();

        if (currentHP <= 0)
        {
            GameOver();
        }
    }

    public void UpdateAmmo(int ammo, int maks, bool reloading, float rasioSkill, string namaSenjata, int biayaUpgrade)
    {
        if (ammoText != null)
        {
            ammoText.text = reloading ? "RELOAD..." : "AMMO " + ammo + "/" + maks;
        }
        if (skillFill != null)
        {
            skillFill.fillAmount = Mathf.Clamp01(rasioSkill);
        }
        if (senjataText != null)
        {
            senjataText.text = namaSenjata;
        }
        if (upgradeText != null)
        {
            if (biayaUpgrade < 0)
            {
                upgradeText.text = "SENJATA MAX";
                upgradeText.color = new Color(0.35f, 0.95f, 0.85f);
            }
            else if (poinUpgrade >= biayaUpgrade)
            {
                upgradeText.text = "[U] UPGRADE (" + biayaUpgrade + " POIN) - SIAP!";
                upgradeText.color = new Color(0.35f, 1f, 0.45f);
            }
            else
            {
                upgradeText.text = "[U] UPGRADE: " + poinUpgrade + "/" + biayaUpgrade + " POIN";
                upgradeText.color = new Color(0.88f, 0.86f, 0.72f);
            }
        }
    }

    public void UpdateModeKamera(bool modeFPS)
    {
        if (kameraText != null)
        {
            kameraText.text = modeFPS ? "[V] FPS" : "[V] TPS";
        }
    }

    public void TampilkanPesan(string teks, float durasi)
    {
        if (pesanText != null)
        {
            pesanText.text = teks;
            timerPesan = durasi;
        }
    }

    void UpdateHUD()
    {
        if (scoreText != null)
        {
            string teksCombo = combo > 2 ? "  (x" + Mathf.Clamp(1 + (combo / 5), 1, 3) + ")" : "";
            scoreText.text = "SCORE: " + score + teksCombo + "   |   POIN: " + poinUpgrade;
        }
        if (waveText != null) waveText.text = "WAVE " + wave;
        if (hpFill != null) hpFill.fillAmount = (float)currentHP / Mathf.Max(1, maxHP);
        if (hpText != null) hpText.text = "HP " + currentHP + "%";
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (panelPause != null) panelPause.SetActive(isPaused);

        Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isPaused;
    }

    void GameOver()
    {
        isGameOver = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SessionScoreManager mgr = SessionScoreManager.EnsureExists();
        mgr.SubmitScore(score);

        if (panelGameOver != null) panelGameOver.SetActive(true);
        if (finalScoreText != null) finalScoreText.text = "SKOR AKHIR: " + score + " (WAVE " + wave + ")";
        if (finalHighScoreText != null) finalHighScoreText.text = "SESSION HIGH SCORE: " + mgr.sessionHighScore;
    }

    public void MainLagi()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("GamePlay");
    }

    public void KeMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void AturAlpha(Image img, float a)
    {
        Color c = img.color;
        c.a = a;
        img.color = c;
    }
}
