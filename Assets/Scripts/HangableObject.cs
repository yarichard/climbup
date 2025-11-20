using UnityEngine;

public class HangableObject : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GetComponentInChildren<PlayerRopeHangPointDisplayer>().InactivateRopeHangingPoint(true);
    }

    // Update is called once per frame
    void Update()
    {

    }
    
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            gameObject.GetComponentInChildren<PlayerRopeHangPointDisplayer>(true).ActivateRopeHangingPoint();  
            other.GetComponent<ClimberMovement>().AddHangableObject(gameObject);         
        }
    }

    public void OnTriggerExit2D(Collider2D collision)
    {
        gameObject.GetComponentInChildren<PlayerRopeHangPointDisplayer>().InactivateRopeHangingPoint(true);
        if (collision.CompareTag("Player"))
            collision.GetComponent<ClimberMovement>().RemoveHangableObject(gameObject);
    }
}
