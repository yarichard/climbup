using UnityEngine;

public class PlayerRopeHangPointDisplayer : MonoBehaviour
{

    private float currentScale = 1f;
    private Vector2 initialScale;
    private bool animate = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentScale = 1f;
        initialScale = transform.localScale;
        animate = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (animate)
        {
            currentScale = Mathf.PingPong(Time.time * 4.5f, 1f) + 0.5f; // Multiply by 3 for 3x faster animation
            transform.localScale = new Vector3(initialScale.x * currentScale, initialScale.y * currentScale, 1f); 
        } 
    }


    public void ActivateRopeHangingPoint()
    {
        animate = true;
        gameObject.SetActive(true);
    }
    
    public void InactivateRopeHangingPoint(bool hide = false)
    {
        animate = false;
        currentScale = 1f;
        transform.localScale = initialScale; 
        if (hide)
            gameObject.SetActive(false);
    }
}
