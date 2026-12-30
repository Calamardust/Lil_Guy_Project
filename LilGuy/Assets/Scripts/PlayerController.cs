using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using UnityEngine.Tilemaps;


public class PlayerController : MonoBehaviour
{
    public enum FacingDirection
    {
        left, right
    }

    public enum VisualState
    {
        idle, walk, jump
    }
    private VisualState currentVisualState = VisualState.idle;
    public UnityEvent<VisualState> onVisualStateChange;
    public Rigidbody2D playerRB;
    public float accelerationTime;
    public float decelerationTime;
    public float maxSpeed;
    public float groundCheckDistance;
    public LayerMask groundMask;
    public float apexHeight;
    public float apexTime;
    public float terminalSpeed;
    public float coyoteTime;
    private float gravity;
    private float initialJumpSpeed;
    private bool jumpWasTriggered = false;
    private bool doubleJumpWasTriggered = false;
    private bool isJumping = false;
    private Coroutine coyoteCoroutine;
    public bool doubleJump = false;
    public float doubleJumpSpeedMultiplier = 1f;
    private int airJumpsUsed = 0;
    private float acceleration;
    private float deceleration;
    private bool isGrounded = false;


    // Mutation booleans and variables
    public bool mutationJump = false;
    public float mutationJumpCooldown = 3f;
    private float mutationJumpCooldownTimer = 0f;
    private bool mutationJumpWasTriggered = false;

    public bool speedboost = false;
    public bool speedBoostEnabled = false;
    public float speedboostCooldown = 3f;
    private float speedboostCooldownTimer = 0f;
    private bool speedboostWasTriggered = false;
    private float speedboostDuration = 3f;
    private float speedboosttimer = 0f;
    public float speedboostMultiplier = 0f;

    public bool wallJump = false;
    private bool isOnRWall = false;
    private bool isOnLWall = false;
    private bool wallJumpWasTriggered = false;

    private bool wallLatchedWasTriggered = false;



    //This is storing the last direction that the character has been facing
    private FacingDirection lastFacingDirection = FacingDirection.right;
    private Vector2 playerInput;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;
        gravity = -2 * apexHeight / (Mathf.Pow(apexTime, 2));
        initialJumpSpeed = 2 * apexHeight / apexTime;
    }

    private void FixedUpdate()
    {
        IsGrounded();
        IsOnWall();
        MovementUpdate(playerInput);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CollectAbility(other.gameObject);
    }

    public void CollectAbility(GameObject pickup)
    {
        if (pickup.CompareTag("DoubleJump"))
        {
            doubleJump = true;
        }
        else if (pickup.CompareTag("MutationJump"))
        {
            mutationJump = true;
        }
        else if (pickup.CompareTag("SpeedBoost"))
        {
            speedBoostEnabled = true;
        }
        else if (pickup.CompareTag("WallJump"))
        {
            wallJump = true;
        }
    }

    // Update is called once per frame
    void Update()
    {
        mutationJumpCooldownTimer = Mathf.Max(0f, mutationJumpCooldownTimer - Time.deltaTime);
        speedboostCooldownTimer = Mathf.Max(0f, speedboostCooldownTimer - Time.deltaTime);

        playerInput = Vector2.zero;
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed) // left arrow key or A key is pressed left movement
            {
                playerInput.x -= 1f;
               
            }
            if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed) // right arrow key or D key is pressed rigth movement
            {
                playerInput.x += 1f;
                
            }

            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) // up arrow key, W key, or space bar is pressed Jump
            {
                if (isGrounded || coyoteCoroutine != null)
                {
                    jumpWasTriggered = true;
                    if (coyoteCoroutine != null) // Stops the coyote time coroutine if the player jumps, preventing them from jumping again after a jump
                    {
                        StopCoroutine(coyoteCoroutine);
                        coyoteCoroutine = null;
                    }
                    isJumping = true;
                }
                else if (doubleJump && airJumpsUsed < 1 && !isOnRWall && !isOnLWall)
                {
                    doubleJumpWasTriggered = true;
                    airJumpsUsed++;
                }
                else if (wallJump && !isGrounded && (isOnRWall || isOnLWall))
                {
                    wallJumpWasTriggered = true;
                }
            }

            if (Keyboard.current.qKey.wasPressedThisFrame && mutationJump && mutationJumpCooldownTimer <= 0f) //Mutation jump is available after unlocking and its cooldown
            {
                if (isGrounded || coyoteCoroutine != null)
                {
                    mutationJumpWasTriggered = true;
                    Debug.Log("Mutation Jump Triggered");
                }
            }

            if (Keyboard.current.leftShiftKey.wasPressedThisFrame && speedBoostEnabled && !speedboost && speedboostCooldownTimer <= 0f) //Speed boost is available after unlocking and its cooldown
            {
                if (isGrounded || coyoteCoroutine != null)
                {
                    speedboostWasTriggered = true;
                    Debug.Log("Speed Boost Triggered");
                }
            }

            if (Keyboard.current.eKey.wasPressedThisFrame) 
            {
             if (isOnLWall || isOnRWall) 
                {
                    wallLatchedWasTriggered = true;
                }
            }

        }
        if (playerInput.x < 0f)
        {
            lastFacingDirection = FacingDirection.left;
        }
        else if (playerInput.x > 0f)
        {
            lastFacingDirection = FacingDirection.right;
        }

        StateUpdate();

        

    }
    private void StateUpdate()
    {
        bool isWalking = IsWalking();

        switch (currentVisualState)
        {
            case VisualState.idle:

                if (isWalking)
                {
                    currentVisualState = VisualState.walk;
                    onVisualStateChange.Invoke(currentVisualState);
                }

                if (!isGrounded)
                {
                    currentVisualState = VisualState.jump;
                    onVisualStateChange.Invoke(currentVisualState);
                }

                break;
            case VisualState.walk:

                if (!isWalking)
                {
                    currentVisualState = VisualState.idle;
                    onVisualStateChange.Invoke(currentVisualState);
                }

                if (!isGrounded)
                {
                    currentVisualState = VisualState.jump;
                    onVisualStateChange.Invoke(currentVisualState);
                }

                break;
            case VisualState.jump:

                if (isGrounded)
                {
                    if (isWalking)
                    {
                        currentVisualState = VisualState.walk;
                        onVisualStateChange.Invoke(currentVisualState);
                    }
                    else
                    {
                        currentVisualState = VisualState.idle;
                        onVisualStateChange.Invoke(currentVisualState);
                    }

                }

                break;

        }

    }
    private void MovementUpdate(Vector2 playerInput)
    {
        Vector2 currentVelocity = playerRB.linearVelocity;
        currentVelocity.y += gravity * Time.fixedDeltaTime;

        if (jumpWasTriggered)
        {
            currentVelocity.y = initialJumpSpeed;
            jumpWasTriggered = false;
        }

        if (doubleJumpWasTriggered)
        {
            currentVelocity.y = initialJumpSpeed * doubleJumpSpeedMultiplier;
            doubleJumpWasTriggered = false;
        }


        if (mutationJumpWasTriggered) // Mutation jump adds a vertical boost and a horizontal boost in the direction the player is facing
        {
            currentVelocity.y = initialJumpSpeed * 2;
            currentVelocity.x += lastFacingDirection == FacingDirection.right ? 30f : -30f; // Adds a horizontal boost in the direction the player is facing
            mutationJumpCooldownTimer = Mathf.Max(0f, mutationJumpCooldown);
            mutationJumpWasTriggered = false;
        }

        if (wallJumpWasTriggered && isOnRWall) // wall jump adds a vertical boost and a horizontal boost in the opposite 
        {
            currentVelocity.y += initialJumpSpeed;
            currentVelocity.x += -10f; 
            wallJumpWasTriggered = false;
        }
        if (wallJumpWasTriggered && isOnLWall) // wall jump adds a vertical boost and a horizontal boost in the opposite direction 
        {
            currentVelocity.y += initialJumpSpeed;
            currentVelocity.x += 10f;
            wallJumpWasTriggered = false;
        }

        if (wallLatchedWasTriggered && isOnRWall) // wall latch adds a vertical boost and a horizontal boost in the opposite direction 
        {
            currentVelocity.y = 0f;
            
        }

        if (speedboostWasTriggered) // Speed boost doubles the player's horizontal speed for a short duration
        {
            speedboosttimer += Time.deltaTime;
            speedboostCooldownTimer = Mathf.Max(0f, speedboostCooldown);
            speedboost = true;
            if (speedboosttimer >= speedboostDuration)
            {
                speedboost = false;
                speedboosttimer = 0f;
                speedboostWasTriggered = false;
            }
            
        }

            if (coyoteCoroutine != null) // Stops the coyote time coroutine if the player ground pounds, preventing them from jumping after a ground pound
            {
                StopCoroutine(coyoteCoroutine);
                coyoteCoroutine = null;
            }

        currentVelocity = WalkUpdate(playerInput, currentVelocity);

        playerRB.linearVelocity = currentVelocity;// applies the final velocity to the player rigidbody
        //Debug.Log("Current Velocity: " + currentVelocity);

    }
    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 currentVelocity)
    {
        if (playerInput.x != 0 && !speedboost)
        {
            currentVelocity.x += playerInput.x * acceleration * Time.fixedDeltaTime;
        }
        if (playerInput.x != 0 && speedboost)
        {
            maxSpeed = 20f; // Speed boost doubles the max speed
            currentVelocity.x += playerInput.x * acceleration * Time.fixedDeltaTime * speedboostMultiplier; // Speed boost doubles the acceleration
        }
        if (playerInput.x == 0 && isGrounded)
        {
                //Player is not pressing keys, so we are decelerating
                float changeInXVelocity = Mathf.Sign(currentVelocity.x) * deceleration * Time.fixedDeltaTime;

            //If the change would make the velocity switch directions, then stop
            if (Mathf.Abs(changeInXVelocity) > Mathf.Abs(currentVelocity.x))
            {
                currentVelocity.x = 0f;
            }
            //Else, decelerate as normal
            else
            {
                currentVelocity.x -= changeInXVelocity;
            }
        }

        if (Mathf.Abs(currentVelocity.x) > maxSpeed)
        {
            currentVelocity.x = maxSpeed * Mathf.Sign(currentVelocity.x);
        }

        return currentVelocity;
    }
    public bool IsWalking()
    {
        return playerRB.linearVelocity.x != 0;
    }

    public bool IsGrounded() // Checks if the player is grounded by casting a ray downwards from the center of the player's collider and checking if it hits any colliders in the ground layer mask. It also handles coyote time logic.
    {
        Collider2D playerCollider = playerRB.GetComponent<Collider2D>();
        Vector2 rayOrigin = playerCollider.bounds.center;
        float rayDistance = playerCollider.bounds.extents.y + groundCheckDistance;
        //RaycastHit2D[] groundHits = Physics2D.RaycastAll(rayOrigin, Vector2.down, rayDistance, groundMask);
        RaycastHit2D[] groundHits = Physics2D.RaycastAll(rayOrigin, Vector2.down, rayDistance);
        bool areWeGroundedNow = false;
        foreach (RaycastHit2D hit in groundHits)
        {
            if (hit.collider != playerCollider) //prevent the player raycastfrom hitting the players own collider
            {
                areWeGroundedNow = true;
                break;
            }
        }
        //Debug.Log("Are we grounded now? " + areWeGroundedNow);

        //This will run when we were grounded last frame and are not grounded this frame
        //AND we did not leave the ground because of a jump
        //IE: we just just just now left the ground (on this frame)
        if (isGrounded && !areWeGroundedNow && !isJumping)
        {
            //Debug.Log("Start the coyote time");
            coyoteCoroutine = StartCoroutine(CoyoteTimeUpdate());
        }

        if (!isGrounded && areWeGroundedNow) //prevents the player from jumping after the coyote time has ended
        {
            isJumping = false;
            airJumpsUsed = 0;
            if (coyoteCoroutine != null)
            {
                StopCoroutine(coyoteCoroutine);
                coyoteCoroutine = null;
            }
        }

        isGrounded = areWeGroundedNow;
        return isGrounded;
    }

    public bool IsOnWall() //Checks if the player is on a wall by casting a ray to the right from the center of the player's collider and checking if it hits any colliders. It also handles wall jump logic.
    {
        Collider2D playerCollider = playerRB.GetComponent<Collider2D>();
        Vector2 rayOrigin = playerCollider.bounds.center;
        float rayDistance = playerCollider.bounds.extents.x + groundCheckDistance;
        RaycastHit2D[] rightwallHits = Physics2D.RaycastAll(rayOrigin, Vector2.right, rayDistance);
        RaycastHit2D[] leftwallHits = Physics2D.RaycastAll(rayOrigin, Vector2.left, rayDistance);
        bool areWeOnRWallNow = false;
        bool areWeOnLWallNow = false;
        foreach (RaycastHit2D hit in rightwallHits)
        {
            if (hit.collider != playerCollider) //prevent the player raycastfrom hitting the players own collider
            {
                areWeOnRWallNow = true;
                break;
            }
        }
        foreach (RaycastHit2D hit in leftwallHits)
        {
            if (hit.collider != playerCollider) //prevent the player raycastfrom hitting the players own collider
            {
                areWeOnLWallNow = true;
                break;
            }
        }

        isOnRWall = areWeOnRWallNow;
        isOnLWall = areWeOnLWallNow;
        return areWeOnRWallNow || areWeOnLWallNow;
    }
    IEnumerator CoyoteTimeUpdate()
    {
        yield return new WaitForSeconds(coyoteTime);
        coyoteCoroutine = null;
        //Debug.Log("The coyote time is done");
    }

    public FacingDirection GetFacingDirection()
    {
        return lastFacingDirection;
    }


}
