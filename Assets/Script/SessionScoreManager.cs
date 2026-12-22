using System;
using UnityEngine;

public class SessionScoreManager : MonoBehaviour
{
    public static SessionScoreManager Instance;

    // Reset ke 0 setiap aplikasi dibuka ulang (tidak disimpan ke PlayerPrefs/disk)
    public int sessionHighScore = 0;

    public event Action<int> OnHighScoreChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InitOnLaunch()
    {
        EnsureExists();
    }

    public static SessionScoreManager EnsureExists()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("SessionScoreManager");
            Instance = go.AddComponent<SessionScoreManager>();
            DontDestroyOnLoad(go);
        }
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SubmitScore(int score)
    {
        if (score > sessionHighScore)
        {
            sessionHighScore = score;
            if (OnHighScoreChanged != null)
            {
                OnHighScoreChanged.Invoke(sessionHighScore);
            }
        }
    }
}
