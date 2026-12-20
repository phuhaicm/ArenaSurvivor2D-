using UnityEngine;
[RequireComponent(typeof(CircleCollider2D))]

public class PracticeXPPickupReceiver : HaiMonoBehaviour
{
    PracticePlayerExperience playerExperience;
    protected override void LoadComponents()
    {
        base.LoadComponents();
        playerExperience = GetComponentInParent<PracticePlayerExperience>();
    }
    private void OnTriggerEnter2D(Collider2D other) {
        if(playerExperience == null) return;

        PracticeXPPickup xpPickup = other.GetComponentInParent<PracticeXPPickup>();
        
        if(xpPickup == null) return;

        xpPickup.Collect(playerExperience);
    }
}
