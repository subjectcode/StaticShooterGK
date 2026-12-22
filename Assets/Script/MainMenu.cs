using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public Text highScoreText;
    public GameObject panelKontrol;
    public Slider sliderSensitivity;
    public Text teksSensitivity;

    void OnEnable()
    {
        SessionScoreManager mgr = SessionScoreManager.EnsureExists();
        mgr.OnHighScoreChanged += RefreshHighScore;
    }

    void OnDisable()
    {
        if (SessionScoreManager.Instance != null)
        {
            SessionScoreManager.Instance.OnHighScoreChanged -= RefreshHighScore;
        }
    }

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SessionScoreManager mgr = SessionScoreManager.EnsureExists();
        RefreshHighScore(mgr.sessionHighScore);

        if (panelKontrol != null)
        {
            panelKontrol.SetActive(false);
        }

        float sens = PlayerPrefs.GetFloat("MouseSensitivity", 3.0f);
        if (sliderSensitivity != null)
        {
            sliderSensitivity.value = sens;
        }
        UpdateTeksSensitivity(sens);

        // Pastikan footer copyright selalu di pojok kanan bawah dan tidak tertabrak tombol kiri
        Transform footer = transform.Find("LeftMenuPanel/FooterText");
        if (footer == null) footer = transform.Find("FooterText");
        if (footer != null)
        {
            footer.SetParent(transform, false);
            RectTransform rt = footer.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-28f, 18f);
            rt.sizeDelta = new Vector2(460f, 26f);

            Text txt = footer.GetComponent<Text>();
            if (txt != null)
            {
                txt.text = "© 2026 Kelompok Gokil • All Rights Reserved";
                txt.alignment = TextAnchor.LowerRight;
                txt.color = new Color(0.82f, 0.80f, 0.74f, 0.80f);
            }
        }
    }

    public void RefreshHighScore(int nilai)
    {
        if (highScoreText != null)
        {
            highScoreText.text = "HIGH SCORE: " + nilai;
        }
    }

    public void UbahSensitivity(float nilai)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", nilai);
        PlayerPrefs.Save();
        UpdateTeksSensitivity(nilai);
    }

    void UpdateTeksSensitivity(float nilai)
    {
        if (teksSensitivity != null)
        {
            teksSensitivity.text = "SENSITIVITY: " + nilai.ToString("0.0");
        }
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("GamePlay");
    }

    public void BukaTutupKontrol()
    {
        if (panelKontrol != null)
        {
            panelKontrol.SetActive(!panelKontrol.activeSelf);
        }
    }

    public void QuitGame()
    {
        Debug.Log("Game Quit");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
