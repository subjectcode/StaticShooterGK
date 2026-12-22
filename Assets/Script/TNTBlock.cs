using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TNTBlock : MonoBehaviour
{
    public float radiusLedakan = 9f;
    public int damageLedakan = 120;
    bool sudahMeledak = false;

    void Update()
    {
        // Putar pelan supaya terlihat interaktif
        transform.Rotate(0f, 45f * Time.deltaTime, 0f);
    }

    public void Ledakkan()
    {
        if (sudahMeledak) return;
        sudahMeledak = true;

        Collider[] sekitar = Physics.OverlapSphere(transform.position, radiusLedakan);
        foreach (Collider col in sekitar)
        {
            if (col.CompareTag("Enemy") || col.CompareTag("SecretBoss"))
            {
                EnemyMovement musuh = col.GetComponentInParent<EnemyMovement>();
                if (musuh != null)
                {
                    musuh.KenaDamage(damageLedakan, (col.transform.position - transform.position).normalized);
                }
            }
        }

        // Efek visual ledakan TNT
        GameObject efek = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(efek.GetComponent<Collider>());
        efek.transform.position = transform.position;
        efek.transform.localScale = Vector3.one * (radiusLedakan * 1.2f);
        efek.GetComponent<Renderer>().material.color = new Color(1f, 0.35f, 0.05f);
        Destroy(efek, 0.16f);

        if (GameManager.instance != null)
        {
            GameManager.instance.TampilkanPesan("TNT MELEDAK! BONUS AREA!", 1.8f);
        }

        Destroy(gameObject);
    }
}
