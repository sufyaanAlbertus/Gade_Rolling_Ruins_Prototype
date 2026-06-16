using UnityEngine;

public class CoinCollection : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Debug: confirm this fires and what the SFX manager finds
            Debug.Log("[CoinCollection] Player hit coin.");

            if (SFXManager.Instance == null)
            {
                Debug.LogError("[CoinCollection] SFXManager.Instance is NULL!");
            }
            else
            {
                bool has = SFXManager.Instance.HasSound("coin");
                Debug.Log($"[CoinCollection] HasSound('coin') = {has}");
                SFXManager.Instance.Play("coin");
            }

            GameManager.Instance?.AddCoin(1);
            Destroy(gameObject);
        }
    }
}