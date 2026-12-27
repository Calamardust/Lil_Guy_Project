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
    private bool isJumping = false;
    private Coroutine coyoteCoroutine;
    private float acceleration;
    private float deceleration;
    private bool isGrounded = false;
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
        MovementUpdate(playerInput);
    }
    // Update is called once per frame
    void Update()
    {
        playerInput = Vector2.zero;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed)
            {
                playerInput.x -= 1f;
               
            }
            if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed)
            {
                playerInput.x += 1f;
                
            }

            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                if (isGrounded || coyoteCoroutine != null)
                {
                    jumpWasTriggered = true;
                    if (coyoteCoroutine != null)
                    {
                        StopCoroutine(coyoteCoroutine);
                        coyoteCoroutine = null;
                    }
                    isJumping = true;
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

  

            if (coyoteCoroutine != null) // Stops the coyote time coroutine if the player ground pounds, preventing them from jumping after a ground pound
            {
                StopCoroutine(coyoteCoroutine);
                coyoteCoroutine = null;
            }

        currentVelocity = WalkUpdate(playerInput, currentVelocity);

        playerRB.linearVelocity = currentVelocity;// applies the final velocity to the player rigidbody
        Debug.Log("Current Velocity: " + currentVelocity);

    }
    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 currentVelocity)
    {
        if (playerInput.x != 0)
        {
            currentVelocity.x += playerInput.x * acceleration * Time.fixedDeltaTime;
        }
        else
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

            //Mathf.Clamp(-maxSpeed, maxSpeed, );
        }

        return currentVelocity;
    }
    public bool IsWalking()
    {
        return playerRB.linearVelocity.x != 0;
    }

    public bool IsGrounded()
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
            if (coyoteCoroutine != null)
            {
                StopCoroutine(coyoteCoroutine);
                coyoteCoroutine = null;
            }
        }

        isGrounded = areWeGroundedNow;
        Debug.Log("Is Grounded: " + isGrounded);


        return isGrounded;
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
