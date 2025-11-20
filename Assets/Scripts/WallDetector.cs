using UnityEngine;

public class WallDetector : MonoBehaviour
{
    [SerializeField]
    private ClimberMovement playerObject;

    [SerializeField]
    private float radius = 0.1f;

    private bool canBeDetected = false;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        canBeDetected = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (canBeDetected)
            playerObject.edgeDetected = Physics2D.OverlapCircle(transform.position, radius, LayerMask.GetMask("Ground"));

        //Debug.Log("EdgeDetected=" + playerObject.edgeDetected);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        canBeDetected = false;
    }

    public void OnTriggerExit2D(Collider2D collision)
    {
        canBeDetected = true;
    }

    public void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
