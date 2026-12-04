using UnityEngine;

// Lecture 06's Coin: a trigger that reports to the GameManager and switches itself off.
// Assignment 05: the spin and bob moved to PickupSpin (arithmetic, no clip), and the sparkle comes from the EffectPool
// instead of an Instantiate per coin.
[RequireComponent(typeof(Collider))]
public class Coin : MonoBehaviour
{
    public int value = 1;
    [SerializeField] ParticleSystem pickupEffect;   // the pooled effect's prefab: only used if no EffectPool is in the scene

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;   // the built-in Player tag; tags are case-sensitive
        GameManager.Instance.AddScore(value);
        SfxPlayer.Play(Sfx.Pickup);                 // plays on the SfxPlayer, so Destroy below cannot cut it off
        if (EffectPool.Instance != null) EffectPool.PlayPickup(transform.position);        // made at Start, moved now
        else if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
        gameObject.SetActive(false);                // switched off, not destroyed: nothing for the collector
    }
}
