using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Animator), typeof(Rigidbody2D))]
public class CharacterWalkAnimation : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 2f;

    private Animator animator;
    private Rigidbody2D body;
    private Vector2 moveInput;
    private bool facingRight;
    private string currentState;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        bool left = keyboard != null && keyboard.aKey.isPressed;
        bool right = keyboard != null && keyboard.dKey.isPressed;
        bool up = keyboard != null && keyboard.wKey.isPressed;
        bool down = keyboard != null && keyboard.sKey.isPressed;
#else
        bool left = Input.GetKey(KeyCode.A);
        bool right = Input.GetKey(KeyCode.D);
        bool up = Input.GetKey(KeyCode.W);
        bool down = Input.GetKey(KeyCode.S);
#endif

        float horizontal = (right ? 1f : 0f) - (left ? 1f : 0f);
        float vertical = (up ? 1f : 0f) - (down ? 1f : 0f);
        moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);

        if (horizontal != 0f)
            facingRight = horizontal > 0f;

        bool walking = moveInput != Vector2.zero;
        string nextState = facingRight
            ? (walking ? "WalkRight" : "IdleRight")
            : (walking ? "WalkLeft" : "IdleLeft");

        if (nextState == currentState)
            return;

        animator.Play(nextState, 0, 0f);
        currentState = nextState;
    }

    private void FixedUpdate()
    {
        body.linearVelocity = moveInput * moveSpeed;
    }
}