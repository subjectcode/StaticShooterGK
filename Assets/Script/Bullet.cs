using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float waktuHidup = 3.5f;
    public float radiusLedakan = 5f;

    Rigidbody rb;
    int damage = 25;
    bool meledak = false;
    bool sudahKena = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Tembak(Vector3 arah, float kecepatan, int dmg, bool ledak)
    {
        damage = dmg;
        meledak = ledak;

        if (rb != null)
        {
            rb.velocity = arah.normalized * kecepatan;
        }

        Destroy(gameObject, waktuHidup);
    }

    void OnTriggerEnter(Collider other)
    {
        if (sudahKena) return;
        if (other.CompareTag("Player") || other.CompareTag("Bullet")) return;

        // Jika mengenai blok TNT
        if (other.CompareTag("TNT"))
        {
            sudahKena = true;
            TNTBlock tnt = other.GetComponentInParent<TNTBlock>();
            if (tnt != null) tnt.Ledakkan();
            Destroy(gameObject);
            return;
        }

        // Jika mengenai musuh atau secret boss
        if (other.CompareTag("Enemy") || other.CompareTag("SecretBoss"))
        {
            sudahKena = true;
            if (meledak)
            {
                LedakanArea();
            }
            else
            {
                EnemyMovement musuh = other.GetComponentInParent<EnemyMovement>();
                if (musuh != null) musuh.KenaDamage(damage, transform.forward);
            }
            Destroy(gameObject);
        }
        else if (other.CompareTag("Ground"))
        {
            sudahKena = true;
            if (meledak) LedakanArea();
            Destroy(gameObject);
        }
    }

    void LedakanArea()
    {
        Collider[] kena = Physics.OverlapSphere(transform.position, radiusLedakan);
        foreach (Collider col in kena)
        {
            if (col.CompareTag("Enemy") || col.CompareTag("SecretBoss"))
            {
                EnemyMovement musuh = col.GetComponentInParent<EnemyMovement>();
                if (musuh != null) musuh.KenaDamage(damage, (col.transform.position - transform.position).normalized);
            }
            else if (col.CompareTag("TNT"))
            {
                TNTBlock tnt = col.GetComponentInParent<TNTBlock>();
                if (tnt != null) tnt.Ledakkan();
            }
        }

        // Efek bola ledakan singkat
        GameObject bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(bola.GetComponent<Collider>());
        bola.transform.position = transform.position;
        bola.transform.localScale = Vector3.one * (radiusLedakan * 1.1f);
        bola.GetComponent<Renderer>().material.color = new Color(1f, 0.45f, 0.1f);
        Destroy(bola, 0.12f);
    }
}
