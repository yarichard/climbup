using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

public class ClimberMovement : MonoBehaviour
{
    private Rigidbody2D body;
    private InputAction m_MoveAction;
    private InputAction m_JumpAction;
    private InputAction m_UseRopeAction;
    private InputAction m_HoldAction;

    private InputAction m_IncreaseRope;
    private InputAction m_DecreaseRope;

    private InputAction m_Respawn;

    public GameObject gameManager;

    /// <summary>
    /// Max horizontal speed of the player.
    /// </summary>
    [Header("Speed Settings")]
    [SerializeField]
    private float moveSpeed = 5f;

    /// <summary>
    /// Used when player unleash the horizontal move input
    /// </summary>
    [SerializeField]
    private float speedDeceleration = 0.9f;

    /// <summary>
    /// Initial jump velocity at the start of a jump.
    /// </summary>
    [SerializeField]
    private float jumpSpeed = 7;

    /// <summary>
    /// Used when player unleash the jump input
    /// </summary>
    [SerializeField]
    private float jumpDeceleration = 0.5f;

    [Range(0f, 1)]
    [SerializeField]
    private float jumpHangTimeThreshold = 0.5f;

    /// <summary>
    /// Multipliers applied to speed and acceleration when player is at the top of the jump (near zero vertical speed).
    /// </summary>
    [SerializeField]
    private float jumpHangSpeedMultiplier = 1.5f;
    [SerializeField]
    private float jumpHangAccelerationMultiplier = 1.5f;

    /// <summary>
    /// Acceleration applied to reach max move speed.
    /// </summary>
    [SerializeField]
    private float moveAcceleration = 10f;

    /// <summary>
    /// Gravity scale applied when player is falling.
    /// </summary>
    [SerializeField]
    private float gravityScaleOnFall = 2f;

    public Vector2 MoveInput { get; private set; }

    [Header("Ground Check Settings")]
    [SerializeField]
    private BoxCollider2D groundCheck;
    [SerializeField]
    private LayerMask groundLayer;

    private Vector2 lastValidPosition;

    [Range(0f, 1f)]
    [SerializeField]
    private float groundDecay = 0.9f;

    [Header("Current State Infos")]
    [SerializeField]
    private bool grounded;

    [SerializeField]
    private PlayerState currentState;

    [SerializeField]
    private bool isAttachedToRope = false;

    [Header("Climbing tools")]
    [SerializeField]
    private GameObject rope;

    [SerializeField]
    private GameObject dudeClimber;

    [SerializeField]
    private GameObject holdPoint;

    [SerializeField]
    private float maxTimeIncrementSpeedWhileHanging = 0.8f;

    [SerializeField]
    private float speedRopeHanging = 9.5f;
    private float currentTimeIncrementSpeedWhileHanging = 0f;
    private bool canIncrementSpeedWhileHanging = true;
    private int velocityDirectionWhenHanging = 1;
    [SerializeField]
    private float jumpBoostAfterHangingOnRope = 1.7f;

    [Header("Hangs Management")]
    [SerializeField]
    private float lastHoldActionDeltaTimeAllowed = 0.5f;
    private float lastHoldActionTimePressed;

    private float initialTransformScaleX;

    [SerializeField]
    private bool jumpAfterHang = false;

    [SerializeField]
    private GameObject ropeHangPointDisplayer;

    private GameObject currentHold = null;

    [HideInInspector]
    public bool canAttachToRope = false;

    public enum ClimberType
    {
        Belayer,
        Leader,
        Alone
    }
    private ClimberType climberType = ClimberType.Alone;

    public Color playerColor;

    [Header("Edge Detection")]

    [HideInInspector]
    public bool edgeDetected = false;
    [SerializeField] private Vector2 offset1;
    [SerializeField] private Vector2 offset2;

    private Vector2 climbBegunPosition;
    private Vector2 climbEndPosition;

    private bool canGrabEdge = true;
    private bool canClimb = true;

    // Sorted list of possible HangeagleObjects in range
    private List<GameObject> hangableObjectsInRange = new List<GameObject>();

    public enum PlayerState
    {
        Idle,
        Moving,
        Jumping,
        Falling,
        Hanging,
        HangingOnRope,
        HangingOnEdge
    }

    private Animator animator;

    void Awake()
    {
        grounded = false;
        animator = GetComponent<Animator>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        PlayerInput myInputs = GetComponent<PlayerInput>();
        m_MoveAction = myInputs.actions.FindAction("Player/Move");
        m_JumpAction = myInputs.actions.FindAction("Player/Jump");
        m_UseRopeAction = myInputs.actions.FindAction("Player/Rope");
        m_HoldAction = myInputs.actions.FindAction("Player/Hold");
        m_IncreaseRope = myInputs.actions.FindAction("Player/IncreaseRope");
        m_DecreaseRope = myInputs.actions.FindAction("Player/DecreaseRope");
        m_Respawn = myInputs.actions.FindAction("Player/Respawn");

        m_MoveAction.Enable();
        m_JumpAction.Enable();
        m_UseRopeAction.Enable();
        m_HoldAction.Enable();
        m_IncreaseRope.Enable();
        m_DecreaseRope.Enable();
        m_Respawn.Enable();

        body = GetComponent<Rigidbody2D>();
        currentState = PlayerState.Moving;
        SetGravityScale(1f);
        initialTransformScaleX = transform.localScale.x;
        PlayerJumpingArrow arrow = GetComponent<PlayerJumpingArrow>();
        arrow.HideArrow();
        jumpAfterHang = false;
        canGrabEdge = true;
        canClimb = false;
        canAttachToRope = false;
        hangableObjectsInRange.Clear();
    }

    // Update is called once per frame
    void Update()
    {
        ManageInputs();

        // Update state machine
        switch (currentState)
        {
            case PlayerState.Hanging:
                ManageHangingState();
                break;
            case PlayerState.Jumping:
                ManageJump();
                break;
            case PlayerState.Moving:
            case PlayerState.Idle:
                ManageMovingAndIdle();
                break;
            case PlayerState.Falling:
                ManageFalling();
                break;
            case PlayerState.HangingOnRope:
                ManageHangingOnRopeState();
                break;
            case PlayerState.HangingOnEdge:
                ManageHangingOnEdge();
                break;
        }

        // Update animator parameters
        ManageAnimation();

        ManageRopeHangingPoint();
    }
    
    private void ManageInputs()
    {
        //Debug.Log(string.Format(gameObject.name + " Control Scheme: {0}", GetComponent<PlayerInput>().currentControlScheme));
        MoveInput = m_MoveAction.ReadValue<Vector2>();
       
        if (m_UseRopeAction.WasPressedThisFrame())
        {
            if (isAttachedToRope)
            {
                ActivateRope(false);
            }
        }

        if (m_HoldAction.WasPressedThisFrame())
        {
            lastHoldActionTimePressed = Time.time;
        }

        if (m_IncreaseRope.WasPressedThisFrame())
        {
            DynamicRope ropeScript = rope.GetComponent<DynamicRope>();
            if (isAttachedToRope)
            {
                ropeScript.IncreaseRope(gameObject);
            }
            else
            {
                ActivateRope(true);
            }
        }

        if (m_DecreaseRope.WasPressedThisFrame())
        {
            int segmentCount = rope.GetComponent<DynamicRope>().getSegmentCount();
            // Check if we can remove the rope
            if (segmentCount > 1 || gameManager.GetComponent<GameManager>().CanRemoveRope())
            {
                int remainingSegments = rope.GetComponent<DynamicRope>().DecreaseRope(gameObject);
                if (isAttachedToRope && remainingSegments == 0)
                {
                    // Detach rope if no segment left
                    ActivateRope(false);
                }
            }
        }

        if (m_Respawn.WasPressedThisFrame())
        {
            //gameManager.GetComponent<GameManager>().RespawnPlayer(this.gameObject);
            RespawnAt(lastValidPosition);
        }
    }

    protected virtual void FixedUpdate()
    {
        
    }

    private void CheckGround()
    { 
        bool isTouchingGroundLayer = Physics2D.OverlapAreaAll(groundCheck.bounds.min, groundCheck.bounds.max, groundLayer).Length > 0;
        grounded = isTouchingGroundLayer;
        if (grounded)
        {
            SetGravityScale(1f);
            jumpAfterHang = false;
            lastValidPosition = body.position;

            if (Mathf.Abs(body.linearVelocity.x) > 0.01f)
            {
                currentState = PlayerState.Moving;
            }
            else
            {
                currentState = PlayerState.Idle;
            }
        }
    }

    private void ApplyFriction()
    {
        if (grounded && Mathf.Abs(MoveInput.x) < 0.01f && body.linearVelocity.y <= 0)
        {
            body.linearVelocity *= groundDecay;
        }
    }

    private void SetGravityScale(float scale)
    {
        body.gravityScale = scale;
    }

    private void ActivateRope(bool activate)
    {
        // Check if some objects are available to hang on
        bool canAttachToRope = hangableObjectsInRange.Count > 0;
        GameObject attach = canAttachToRope ? hangableObjectsInRange[0] : null;


        //bool canAttachLeader = gameManager.GetComponent<GameManager>().CanAttachRope(gameObject, dudeClimber);
        //ClimberMovement dudeClimberMovement = dudeClimber.GetComponent<ClimberMovement>();

        if (activate && !isAttachedToRope)
        {
            // Need to attach rope to the player
            rope.GetComponent<DynamicRope>().CreateRope(canAttachToRope ? attach : null, gameObject);
            ropeHangPointDisplayer.GetComponent<PlayerRopeHangPointDisplayer>().InactivateRopeHangingPoint();

            climberType = ClimberType.Belayer;
            isAttachedToRope = true;
            if (canAttachToRope && attach.CompareTag("Player"))
            {
                ClimberMovement dudeClimberMovement = dudeClimber.GetComponent<ClimberMovement>();
                dudeClimberMovement.ropeHangPointDisplayer.GetComponent<PlayerRopeHangPointDisplayer>().InactivateRopeHangingPoint();
                dudeClimberMovement.climberType = ClimberType.Leader;
                dudeClimberMovement.isAttachedToRope = isAttachedToRope;
            }
        }
        else if (!activate && isAttachedToRope && gameManager.GetComponent<GameManager>().CanRemoveRope())
        {
            GameObject attachedObject = rope.GetComponent<DynamicRope>().Leader;
            
            // Need to detach rope from the player
            rope.GetComponent<DynamicRope>().DestroyRope();
            isAttachedToRope = false;
            climberType = ClimberType.Alone;
            if (attachedObject == dudeClimber)
            {
                ClimberMovement dudeClimberMovement = dudeClimber.GetComponent<ClimberMovement>();
                dudeClimberMovement.climberType = ClimberType.Alone;
                dudeClimberMovement.isAttachedToRope = isAttachedToRope;
            }
        }
    }

    // Call this method to make the climber hang on a hold
    public bool HangOnHold(GameObject hold)
    {
        bool isHoldValid = (Time.time - lastHoldActionTimePressed) <= lastHoldActionDeltaTimeAllowed;
        if (m_HoldAction.IsPressed() && currentState != PlayerState.Hanging && isHoldValid)
        {
            Vector2 holdPosition = hold.transform.position;
            body.linearVelocity = Vector2.zero;

            // Use the HoldPoint postion relatively to player position
            float diffBetweenHoldAndCenter = holdPoint.transform.position.y - transform.position.y;
            body.position = holdPosition - new Vector2(0, diffBetweenHoldAndCenter);
            currentState = PlayerState.Hanging;
            body.bodyType = RigidbodyType2D.Kinematic;
            SetGravityScale(0);

            // Store current hold
            currentHold = hold;
            return true;
        }

        return false;
    }

    private void ManageMovingAndIdle()
    {
        if (MoveToHangingOnRopeStateIfPossible())
            return;

        CheckGround();

        float increment = MoveInput.x * moveAcceleration * Time.deltaTime;
        float curMoveSpeed = moveSpeed;

        if (Mathf.Abs(MoveInput.x) < 0.01f)
        {
            // Reduce horizontal speed when no input
            increment = -body.linearVelocity.x * (1 - speedDeceleration);

            if (body.linearVelocity.x < 0.01f)
            {
                currentState = PlayerState.Idle;
            }
        }

        if (m_JumpAction.WasPressedThisFrame() /*&& grounded*/)
        {
            currentState = PlayerState.Jumping;
            grounded = false;

            // Compensate jump velocity with the rope size and segment mass
            float jumpVelocity = jumpSpeed;
            if (isAttachedToRope)
            {
                DynamicRope ropeScript = rope.GetComponent<DynamicRope>();
                float segmentsMass = ropeScript.GetNbSegments() * ropeScript.GetSegmentMass();
                jumpVelocity +=  segmentsMass / jumpSpeed;
            }
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpVelocity);
        }

        float newSpeed = Mathf.Clamp(body.linearVelocity.x + increment, -curMoveSpeed, curMoveSpeed);

        body.linearVelocity = new Vector2(newSpeed, body.linearVelocity.y);

        if (body.linearVelocity.y < 0 && Mathf.Abs(body.linearVelocity.y) > 0.01f)
        {
            currentState = PlayerState.Falling;
            SetGravityScale(gravityScaleOnFall);
        }

        ApplyFriction();

        if (currentState == PlayerState.Moving)
        {
            int scale = MoveInput.x < 0 ? -1 : 1;
            transform.localScale = new Vector3(initialTransformScaleX * scale, transform.localScale.y, transform.localScale.z);
        }

        CheckAttachLeaderToRope();
    }

    private void ManageJump()
    {
        if (m_JumpAction.WasReleasedThisFrame() && body.linearVelocity.y > 0)
        {
            // Cut jump short if button released early
            body.linearVelocity = new Vector2(body.linearVelocity.x, body.linearVelocity.y * jumpDeceleration);
        }

        if (jumpAfterHang == false)
        {
            float increment = MoveInput.x * moveAcceleration * Time.deltaTime;
            float curMoveSpeed = moveSpeed;

            if (Mathf.Abs(body.linearVelocity.y) < jumpHangTimeThreshold)
            {
                // Increase speed & aceleration at the top of the jump
                curMoveSpeed *= jumpHangSpeedMultiplier;
                increment *= jumpHangAccelerationMultiplier;
            }
            else if (Mathf.Abs(MoveInput.x) < 0.01f)
            {
                // Reduce horizontal speed when no input
                increment = -body.linearVelocity.x * (1 - speedDeceleration);
            }

            float newSpeed = Mathf.Clamp(body.linearVelocity.x + increment, -curMoveSpeed, curMoveSpeed);

            body.linearVelocity = new Vector2(newSpeed, body.linearVelocity.y);
        }

        if (body.linearVelocity.y < 0 && Mathf.Abs(body.linearVelocity.y) > 0.01f)
        {
            currentState = PlayerState.Falling;
            jumpAfterHang = false;
        }

        CheckForEdge();
        CheckAttachLeaderToRope();
    }

    private void ManageFalling()
    {
        float increment = MoveInput.x * moveAcceleration * Time.deltaTime;
        float curMoveSpeed = moveSpeed;

        if (Mathf.Abs(MoveInput.x) < 0.01f)
        {
            // Reduce horizontal speed when no input
            increment = -body.linearVelocity.x * (1 - speedDeceleration);
        }

        float newSpeed = Mathf.Clamp(body.linearVelocity.x + increment, -curMoveSpeed, curMoveSpeed);
        body.linearVelocity = new Vector2(newSpeed, body.linearVelocity.y);

        if (MoveToHangingOnRopeStateIfPossible())
        {
            return;
        }
        else
        {
            SetGravityScale(gravityScaleOnFall);
        }

        CheckForEdge();
        CheckAttachLeaderToRope();
        CheckGround();
    }

    private bool MoveToHangingOnRopeStateIfPossible()
    {
        // We're moving to HangingOnRope state if:
        // - Falling
        // - Attached to rope
        // - Rope is tensed
        // Player y difference is good
        if (isAttachedToRope == false)
            return false;

        DynamicRope ropeScript = this.rope.GetComponent<DynamicRope>();
        if (ropeScript.Leader == null)
            return false;    

        float heightDifference = ropeScript.Leader.transform.position.y - gameObject.transform.position.y;
        float ropeLength = ropeScript.getCurrentRopeLength();
        bool heightIsGood = heightDifference > 0 && heightDifference > ropeLength * 0.8f;

        if (isAttachedToRope && ropeScript.IsRopeTensed() && heightIsGood)
        {
            SetGravityScale(1f);
            currentState = PlayerState.HangingOnRope;
            canIncrementSpeedWhileHanging = true;
            currentTimeIncrementSpeedWhileHanging = 0;
            velocityDirectionWhenHanging = body.linearVelocity.x >= 0 ? 1 : -1;
            return true;
        }
        return false;
    }

    private void ManageHangingOnRopeState()
    {
        if (!isAttachedToRope)
        {
            // Go back to falling state
            currentState = PlayerState.Falling;
            SetGravityScale(gravityScaleOnFall);
            return;
        }

        if (m_JumpAction.WasPressedThisFrame())
        {
            // Jump from rope
            currentState = PlayerState.Jumping;
            // Velocity boost when jumping from rope
            body.linearVelocity *= jumpBoostAfterHangingOnRope;
            ActivateRope(false);
            return;
        }

        CheckGround();

        if (canIncrementSpeedWhileHanging)
        {
            // Inputs taken only in x axis and if aligned with velocity direction
            float increment = MoveInput.x * moveAcceleration * Time.deltaTime;

            // compute speed according to rope length
            var ropeCpt = rope.GetComponent<DynamicRope>();
            float curMoveSpeed = speedRopeHanging * ropeCpt.getCurrentRopeLength() / ropeCpt.maxRopeLength;

            if (Mathf.Abs(MoveInput.x) > 0.01f)
            {
                // Asked to move this frame
                currentTimeIncrementSpeedWhileHanging += Time.deltaTime;
            }

            if ((increment < 0 && body.linearVelocity.x < 0) || (increment > 0 && body.linearVelocity.x > 0))
            {
                float newSpeed = Mathf.Clamp(body.linearVelocity.x + increment, -curMoveSpeed, curMoveSpeed);
                //Debug.Log(gameObject.name + " Hanging on rope: incrementing speed from " + body.linearVelocity.x + " to " + newSpeed);
                body.linearVelocity = new Vector2(newSpeed, body.linearVelocity.y);
            }

            if (currentTimeIncrementSpeedWhileHanging >= maxTimeIncrementSpeedWhileHanging)
            {
                // Stop incrementing speed after some frames to avoid excessive swinging
                canIncrementSpeedWhileHanging = false;
                velocityDirectionWhenHanging = body.linearVelocity.x >= 0 ? 1 : -1;
            }
        }
        else
        {
            // Need to change swing direction to allow again speed incrementing
            int currentVelocityDirection = body.linearVelocity.x >= 0 ? 1 : -1;
            if (currentVelocityDirection != velocityDirectionWhenHanging)
            {
                canIncrementSpeedWhileHanging = true;
                currentTimeIncrementSpeedWhileHanging = 0f;
            }
        }
    }

    private void ManageHangingState()
    {
        // No velocity when hanging
        body.linearVelocity = Vector2.zero;

        // Draw direction
        Vector2 jumpDirection = -MoveInput;

        PlayerJumpingArrow arrow = GetComponent<PlayerJumpingArrow>();
        Vector2 end = new Vector2(holdPoint.transform.position.x, holdPoint.transform.position.y) - MoveInput;
        arrow.DrawArrow(holdPoint.transform.position, end);

        if (m_HoldAction.WasReleasedThisFrame())
        {
            // inject inverted pad direction as velocity
            body.linearVelocity = jumpDirection * jumpSpeed;
            currentState = PlayerState.Jumping;
            body.bodyType = RigidbodyType2D.Dynamic;
            SetGravityScale(1f);
            arrow.HideArrow();

            // Release current hold
            currentHold = null;
            jumpAfterHang = true;

            int scale = body.linearVelocity.x < 0 ? -1 : 1;
            transform.localScale = new Vector3(initialTransformScaleX * scale, transform.localScale.y, transform.localScale.z);
        }
    }

    private void ManageAnimation()
    {
        animator.SetInteger("currentState", (int)currentState);
        animator.SetBool("jumpAfterHang", jumpAfterHang);
        animator.SetBool("canClimb", canClimb);
    }

    void OnDrawGizmos()
    {
#if UNITY_EDITOR
        if (Application.isPlaying)
        {
            Gizmos.color = Color.black;
            if (currentState == PlayerState.Hanging)
            {
                // Draw direction vector of gamepad input
                Gizmos.DrawLine(body.position, body.position + MoveInput);
            }
        
            Gizmos.color = Color.red;
            Gizmos.DrawLine(body.position, body.position + body.linearVelocity);
            Handles.Label(body.position + new Vector2(0, 1f), "" + climberType);
            Handles.Label(body.position, "" + currentState);

            //if (canClimb)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(climbBegunPosition, 0.1f);
                Gizmos.DrawSphere(climbEndPosition, 0.1f);
            }

            if (canAttachToRope)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawSphere(transform.position + new Vector3(0, 1f, 0), 0.1f);
            }
        }  
#endif // UNITY_EDITOR
    }

    public void HangBroken(GameObject hold)
    {
        // If the hold being broken is the current hold, make the player fall
        if (currentHold == hold && currentState == PlayerState.Hanging)
        {
            currentState = PlayerState.Falling;
            body.bodyType = RigidbodyType2D.Dynamic;
            PlayerJumpingArrow arrow = GetComponent<PlayerJumpingArrow>();
            arrow.HideArrow();
        }
    }

    public PlayerState GetCurrentState()
    {
        return currentState;
    }

    public void RespawnAt(Vector2 respawnPoint)
    {
        body.position = respawnPoint;
        body.linearVelocity = Vector2.zero;
        currentState = PlayerState.Idle;
        body.bodyType = RigidbodyType2D.Dynamic;
        SetGravityScale(1f);
        ActivateRope(false);
        jumpAfterHang = false;
    }

    private void ManageRopeHangingPoint()
    {
        if (isAttachedToRope)
        {
            return;
        }

        if (gameManager.GetComponent<GameManager>().CanAttachRope(gameObject, dudeClimber))
        {
            AddHangableObject(dudeClimber);
        }
        else
        {
            RemoveHangableObject(dudeClimber);
        }

        if (hangableObjectsInRange.Count > 0)
        {
            ropeHangPointDisplayer.GetComponent<PlayerRopeHangPointDisplayer>().ActivateRopeHangingPoint();
        }
        else
        {
            ropeHangPointDisplayer.GetComponent<PlayerRopeHangPointDisplayer>().InactivateRopeHangingPoint();
        }
    }

    public Color GetPlayerColor()
    {
        return playerColor;
    }

    public Vector2 GetMovementInput()
    {
        return MoveInput;
    }

    public GameObject GetRopeHangPointDisplayer()
    {
        return ropeHangPointDisplayer;
    }

    private void CheckForEdge()
    {
        if (edgeDetected && canGrabEdge)
        {
            canGrabEdge = false;
            Vector2 edgePosition = GetComponentInChildren<WallDetector>().transform.position;
            int scale = transform.localScale.x < 0 ? -1 : 1;
            climbBegunPosition = edgePosition + new Vector2(offset1.x * scale, offset1.y);
            climbEndPosition = edgePosition + new Vector2(offset2.x * scale, offset2.y);

            canClimb = true;
        }

        if (canClimb)
        {
            // Cut velocity and physics
            currentState = PlayerState.HangingOnEdge;
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero;

            // Hide quickdraw
            ropeHangPointDisplayer.SetActive(false);
        }
    }

    private void ManageHangingOnEdge()
    {
    }

    public void StartClimbingEdge()
    {
        transform.position = climbBegunPosition;
    }

    public void FinishClimbEdge()
    {
        body.bodyType = RigidbodyType2D.Dynamic;
        currentState = PlayerState.Idle;
        transform.position = climbEndPosition;
        canClimb = false;

        // Delayed to avoid launching animation again before being notified by trigger
        Invoke(nameof(AllowGrabEdge), 0.1f);

        // Hide quickdraw
        ropeHangPointDisplayer.SetActive(true);
    }

    private void AllowGrabEdge() => canGrabEdge = true;

    public ClimberType GetClimberType()
    {
        return climberType;
    }

    private void CheckAttachLeaderToRope()
    {
        bool isHoldValid = (Time.time - lastHoldActionTimePressed) <= lastHoldActionDeltaTimeAllowed;

        if (isHoldValid && canAttachToRope && !isAttachedToRope)
        {
            canAttachToRope = false;

            // Attach the leader to the rope
            isAttachedToRope = rope.GetComponent<DynamicRope>().AttachLeader(gameObject);
            if (isAttachedToRope)
            {
                climberType = ClimberType.Leader;
            }
        }
    }

    public void AddHangableObject(GameObject hangable)
    {
        // If gameobject already in list, do nothing
        if (hangableObjectsInRange.Contains(hangable))
            return;
            
        hangableObjectsInRange.Add(hangable);

        // Sort by distance
        hangableObjectsInRange = hangableObjectsInRange.OrderBy(h => Vector2.Distance(h.transform.position, transform.position)).ToList();
    }

    public void RemoveHangableObject(GameObject hangable)
    {
        hangableObjectsInRange.Remove(hangable);
    }
}
