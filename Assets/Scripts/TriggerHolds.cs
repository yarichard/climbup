using System.Linq;
using UnityEngine;

public class TriggerHolds : MonoBehaviour
{
    [SerializeField]
    private bool breakable = false;
    public float timeBeforeBreak = 2f;

    private float breakTimer = 0f;
    private GameObject[] gameObjectsHolding;
    private Vector2 initialPosition;

    [SerializeField]
    private float timeBeforeReset = 4f;

    [SerializeField]
    private float shakingTimeForBeforeBreak = 1f;

    [SerializeField]
    private float shakeAmount = 0.02f;

    private float resetTimer = 0f;
    private HoldState currentHoldState = HoldState.Stable;

    private ParticleSystem particleSystemBreak;

    public enum HoldState
    {
        Stable,
        Breaking,
        Broken
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gameObjectsHolding = new GameObject[0];
        initialPosition = gameObject.transform.position;
        currentHoldState = HoldState.Stable;
        particleSystemBreak = gameObject.GetComponentInChildren<ParticleSystem>();
    }

    // Update is called once per frame
    void Update()
    {
        if (currentHoldState == HoldState.Breaking)
        {
            breakTimer += Time.deltaTime;

            // Shake hold before breaking
            if (breakTimer >= timeBeforeBreak - shakingTimeForBeforeBreak)
            {
                float shakeX = Mathf.Sin(breakTimer * 50f) * shakeAmount;
                gameObject.transform.position = new Vector2(initialPosition.x + shakeX, initialPosition.y);
            }

            if (breakTimer >= timeBeforeBreak)
            {
                gameObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Dynamic;
                currentHoldState = HoldState.Broken;

                // Notify game objects that hold is broken
                foreach (GameObject go in gameObjectsHolding)
                {
                    ClimberMovement climber = go.GetComponentInParent<ClimberMovement>();
                    if (climber != null)
                    {
                        climber.HangBroken(this.gameObject);
                    }
                }
                gameObjectsHolding = new GameObject[0];
                // Start reset timer
                resetTimer = 0f;
            }
        }
        else if (currentHoldState == HoldState.Broken)
        {
            resetTimer += Time.deltaTime;

            // Fade object alpha from current to 0 over 1 second
            SpriteRenderer spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                Color color = spriteRenderer.color;
                color.a = Mathf.Lerp(1f, 0f, resetTimer);
                spriteRenderer.color = color;
            }

            if (resetTimer >= timeBeforeReset)
            {
                // Reset hold position
                gameObject.transform.position = initialPosition;
                gameObject.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                gameObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                currentHoldState = HoldState.Stable;

                Color color = spriteRenderer.color;
                color.a = 1f;
                spriteRenderer.color = color;

                particleSystemBreak.Clear();
                particleSystemBreak.Stop();
            }
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (currentHoldState == HoldState.Broken)
        {
            return;
        }
        
        //Debug.Log(other.gameObject.name + " : " + gameObject.name + " : " + Time.time);
        // Assume that this is a Player GameObject and collision comes from its child HoldPoint
        if (other.gameObject.GetComponentInParent<ClimberMovement>() != null)
        {
            ClimberMovement climber = other.gameObject.GetComponentInParent<ClimberMovement>();
            if (climber.GetCurrentState() == ClimberMovement.PlayerState.Hanging)
            {
                return;
            }

            bool isHanged = climber.HangOnHold(this.gameObject);

            if (breakable && isHanged)
            {
                gameObjectsHolding = gameObjectsHolding.Append(other.gameObject).ToArray();
                currentHoldState = HoldState.Breaking;
                breakTimer = 0f;

                // Activate particle system on first frame of breaking
                particleSystemBreak.Play();
            }
        }
        
    }
}
