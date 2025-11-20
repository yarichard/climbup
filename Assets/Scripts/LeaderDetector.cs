using UnityEngine;

public class LeaderDetector : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
    }
    
    void OnTriggerEnter2D(Collider2D other)
    {
        // Check if collider is a player with its state as Alone
        if (other.gameObject.CompareTag("HoldPoint"))
        {
            ClimberMovement climber = other.gameObject.GetComponentInParent<ClimberMovement>();
            if (climber.GetClimberType() == ClimberMovement.ClimberType.Alone)
            {
                // Mark player as can be attached to rope
                climber.canAttachToRope = true;
            }
        }
    }

    public void OnTriggerExit2D(Collider2D collision)
    {
        // Check if collider is a player
        if (collision.gameObject.CompareTag("HoldPoint"))
        {
            ClimberMovement climber = collision.gameObject.GetComponentInParent<ClimberMovement>();
            // Mark player as cannot be attached to rope
            climber.canAttachToRope = false;
        }
    }
}
