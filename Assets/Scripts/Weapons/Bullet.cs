using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float lifeTime = 5f;

    void Start()
    {
        Destroy(gameObject, lifeTime); // s'autodétruit après 5 sec
    }

    void OnCollisionEnter(Collision collision)
    {
        // cible touchée
        Target target = collision.collider.GetComponent<Target>();
        if(target != null)
        {
            target.Hit();
        }

        Destroy(gameObject); // détruit la balle
    }
}