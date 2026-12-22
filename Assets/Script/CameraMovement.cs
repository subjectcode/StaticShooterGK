using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    public Transform target;
    public Transform posisiFPS;
    public Vector3 offsetTPS = new Vector3(0.85f, 0.55f, -3.5f);
    public float sensitivity = 3.0f;
    public bool modeFPS = false;

    public float currentYaw = 0.0f;
    float x = 0.0f;
    float y = 0.0f;
    float recoil = 0.0f;
    CharacterMovement playerScript;

    void Start()
    {
        sensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 3.0f);
        playerScript = FindObjectOfType<CharacterMovement>();

        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
        if (x > 180f) x -= 360f;
        if (y > 180f) y -= 360f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (GameManager.instance != null)
        {
            GameManager.instance.UpdateModeKamera(modeFPS);
        }
    }

    void Update()
    {
        if (GameManager.instance != null && (GameManager.instance.isPaused || GameManager.instance.isGameOver))
            return;

        // Ganti kamera TPS / FPS dengan tombol V
        if (Input.GetKeyDown(KeyCode.V))
        {
            modeFPS = !modeFPS;
            if (GameManager.instance != null)
            {
                GameManager.instance.UpdateModeKamera(modeFPS);
            }
        }

        recoil = Mathf.Lerp(recoil, 0f, Time.deltaTime * 12f);
    }

    void LateUpdate()
    {
        if (GameManager.instance != null && (GameManager.instance.isPaused || GameManager.instance.isGameOver))
            return;

        // Putar kamera mengikuti mouse (langsung pakai sensitivity agar responsif)
        x += Input.GetAxis("Mouse X") * sensitivity;
        y -= Input.GetAxis("Mouse Y") * sensitivity;

        // Batasi sudut kamera (sudut nunduk diperlebar sampai 65 agar musuh dekat mudah dibidik)
        x = Mathf.Clamp(x, -80f, 80f);
        y = Mathf.Clamp(y, -25f, 65f);
        currentYaw = x;

        Quaternion rotation = Quaternion.Euler(y - recoil, x, 0f);

        if (modeFPS && posisiFPS != null)
        {
            transform.position = posisiFPS.position;
            transform.rotation = rotation;
            if (playerScript != null)
            {
                playerScript.UpdateSenjataFPP();
            }
        }
        else if (target != null)
        {
            Vector3 position = target.position + rotation * offsetTPS;
            transform.position = position;
            transform.rotation = rotation;
        }
    }

    public void SetSensitivity(float nilaiBaru)
    {
        sensitivity = Mathf.Clamp(nilaiBaru, 0.5f, 10f);
        PlayerPrefs.SetFloat("MouseSensitivity", sensitivity);
        PlayerPrefs.Save();
    }

    public void TambahRecoil(float jumlah)
    {
        recoil = Mathf.Min(recoil + jumlah, 10f);
    }

    public Vector3 AmbilTitikBidik()
    {
        Ray ray = new Ray(transform.position, transform.forward);
        RaycastHit[] semuaHit = Physics.RaycastAll(ray, 160f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        float jarakTerdekat = float.MaxValue;
        Vector3 titikTerdekat = transform.position + transform.forward * 100f;

        for (int i = 0; i < semuaHit.Length; i++)
        {
            Collider col = semuaHit[i].collider;
            if (col == null) continue;

            // Abaikan Player, GarisPertahanan (Bunker), dan Peluru agar tidak jadi barrier tak terlihat
            if (col.CompareTag("Player") || col.CompareTag("Bunker") || col.CompareTag("Bullet"))
                continue;

            if (semuaHit[i].distance < jarakTerdekat)
            {
                jarakTerdekat = semuaHit[i].distance;
                titikTerdekat = semuaHit[i].point;
            }
        }

        return titikTerdekat;
    }
}
