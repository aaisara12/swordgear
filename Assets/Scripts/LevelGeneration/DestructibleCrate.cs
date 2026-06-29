#nullable enable

using UnityEngine;

/// <summary>Destructible arena prop (crates). No loot drop in v1.</summary>
public class DestructibleCrate : MonoBehaviour
{
    [SerializeField] private float hp = 30f;
    [SerializeField] private GameObject? breakFx;

    public void TakeDamage(float damage)
    {
        hp -= damage;
        if (hp <= 0f)
        {
            if (breakFx != null)
            {
                Instantiate(breakFx, transform.position, Quaternion.identity);
            }
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.GetComponent<SwordProjectile>() != null)
        {
            TakeDamage(30f);
        }
    }
}
