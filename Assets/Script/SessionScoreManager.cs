using System;
using UnityEngine;

// Menyimpan High Score khusus sesi aktif (reset ke 0 setiap game dibuka ulang, tanpa DontDestroyOnLoad)
public static class SessionScoreManager
{
    public static int sessionHighScore = 0;
    public static event Action<int> OnHighScoreChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        sessionHighScore = 0;
        OnHighScoreChanged = null;
    }

    public static void SubmitScore(int score)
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
