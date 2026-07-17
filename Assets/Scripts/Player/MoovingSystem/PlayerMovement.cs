// ============================================================
//  PlayerMovement.cs
//  Projet      : Unity Escarmouche
//  Description : FPS Controller standard (COD/Valorant style)
//                Mouvement, saut, sprint, crouch toggle
//                Compatible split-screen — New Input System
//                Sensibilités séparées souris / manette.
//  Unity       : 6 (6000.x)
//  Dépendances : CharacterController, PlayerInput (New Input System)
// ============================================================

using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerMovement : MonoBehaviour
{
    // ── Références ───────────────────────────────────────────
    [Header("Références")]
    [SerializeField] private Camera    playerCamera;
    [SerializeField] private Transform cameraPivot;

    // ── Mouvement ────────────────────────────────────────────
    [Header("Mouvement")]
    [SerializeField] private float walkSpeed    = 5f;
    [SerializeField] private float sprintSpeed  = 9f;
    [SerializeField] private float crouchSpeed  = 2.5f;
    [SerializeField] private float acceleration = 15f;
    [SerializeField] private float deceleration = 20f;

    // ── Crouch ───────────────────────────────────────────────
    [Header("Crouch")]
    [SerializeField] private float standingHeight  = 2f;
    [SerializeField] private float crouchHeight    = 1f;
    [SerializeField] private float crouchSmoothing = 10f;
    [SerializeField] private float cameraStandY    = 0.7f;
    [SerializeField] private float cameraCrouchY   = 0.2f;

    // ── Saut & Gravité ───────────────────────────────────────
    [Header("Saut & Gravité")]
    [SerializeField] private float     jumpHeight        = 1.2f;
    [SerializeField] private float     gravity           = -20f;
    [SerializeField] private float     groundCheckRadius = 0.25f;
    [SerializeField] private LayerMask groundMask;

    // ── Caméra ───────────────────────────────────────────────
    [Header("Caméra")]
    [Tooltip("Souris : le delta est déjà par-frame → PAS de Time.deltaTime.")]
    [SerializeField] private float mouseSensitivity = 0.15f;

    [Tooltip("Manette : le stick donne une vitesse → degrés par seconde.")]
    [SerializeField] private float gamepadSensitivity = 180f;

    [Tooltip("Nom exact du control scheme manette dans l'asset Input Actions.")]
    [SerializeField] private string gamepadSchemeName = "Gamepad";

    [SerializeField] private float verticalClampMin = -89f;
    [SerializeField] private float verticalClampMax =  89f;
    [SerializeField] private bool  invertY          = false;

    // ── État interne ─────────────────────────────────────────
    private CharacterController _cc;
    private PlayerInput         _playerInput;
    private bool                _usingGamepad;

    private Vector3             _velocity;
    private Vector3             _smoothMove;
    private bool                _isGrounded;
    private bool                _isSprinting;
    private bool                _isCrouching;

    private Vector2 _moveInput;
    private Vector2 _lookInput;
    private bool    _jumpBuffered;

    private float _verticalAngle;

    // Recul
    private float _recoilOffsetV;
    private float _recoilOffsetH;
    private float _recoilTargetV;
    private float _recoilTargetH;
    private float _recoilRecovery = 8f;

    // ════════════════════════════════════════════════════════
    //  INITIALISATION
    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        _cc          = GetComponent<CharacterController>();
        _playerInput = GetComponent<PlayerInput>();

        if (cameraPivot == null)
            cameraPivot = transform.Find("CameraPivot");

        if (playerCamera == null && cameraPivot != null)
            playerCamera = cameraPivot.GetComponentInChildren<Camera>();

        if (playerCamera == null)
            Debug.LogError($"[PlayerMovement] ({gameObject.name}) Aucune playerCamera assignée !");

        // Initialise la hauteur du CharacterController
        _cc.height = standingHeight;
        _cc.center = Vector3.up * (standingHeight / 2f);

        // ── Fix caméra basse au démarrage ────────────────────
        // Force la position Y du cameraPivot dès Awake
        if (cameraPivot != null)
        {
            Vector3 localPos = cameraPivot.localPosition;
            localPos.y = cameraStandY;
            cameraPivot.localPosition = localPos;
        }
    }

    private void Start()
    {
        LockCursor(true);
        RefreshControlScheme();
    }

    // ════════════════════════════════════════════════════════
    //  NEW INPUT SYSTEM — CALLBACKS (Send Messages)
    // ════════════════════════════════════════════════════════
    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    public void OnLook(InputValue value)
    {
        _lookInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            if (_isCrouching)
            {
                if (CanStandUp())
                    SetCrouch(false);
                return;
            }
            _jumpBuffered = true;
        }
    }

    public void OnSprint(InputValue value)
    {
        _isSprinting = value.isPressed;
    }

    public void OnCrouch(InputValue value)
    {
        if (!value.isPressed) return;

        if (_isCrouching)
        {
            if (CanStandUp())
                SetCrouch(false);
        }
        else
        {
            SetCrouch(true);
        }
    }

    /// <summary>
    /// Appelé par PlayerInput quand le joueur change de périphérique.
    /// Met en cache le type de contrôleur (évite une comparaison
    /// de string à chaque frame dans HandleLook).
    /// </summary>
    public void OnControlsChanged()
    {
        RefreshControlScheme();
    }

    private void RefreshControlScheme()
    {
        _usingGamepad = _playerInput != null
                     && _playerInput.currentControlScheme == gamepadSchemeName;
    }

    // ════════════════════════════════════════════════════════
    //  UPDATE / FIXED UPDATE
    // ════════════════════════════════════════════════════════
    private void Update()
    {
        HandleLook();
        HandleCrouchTransition();

        // Le sprint vient du callback OnSprint (routé par PlayerInput
        // vers CE joueur uniquement). Aucune lecture clavier globale ici :
        // en split-screen, elle piloterait les deux joueurs à la fois.

        // Annule le sprint si accroupi
        if (_isCrouching) _isSprinting = false;
    }

    private void FixedUpdate()
    {
        CheckGround();
        HandleMovement();
        HandleGravityAndJump();
        ApplyMovement();
    }

    // ════════════════════════════════════════════════════════
    //  CROUCH
    // ════════════════════════════════════════════════════════
    private void SetCrouch(bool crouch)
    {
        _isCrouching = crouch;
    }

    private bool CanStandUp()
    {
        float margin      = 0.1f;
        float checkHeight = standingHeight - crouchHeight - margin;
        Vector3 origin    = transform.position + Vector3.up * crouchHeight;

        return !Physics.Raycast(origin, Vector3.up, checkHeight);
    }

    private void HandleCrouchTransition()
    {
        float targetHeight  = _isCrouching ? crouchHeight  : standingHeight;
        float targetCameraY = _isCrouching ? cameraCrouchY : cameraStandY;

        float newHeight = Mathf.Lerp(_cc.height, targetHeight, crouchSmoothing * Time.deltaTime);
        _cc.height = newHeight;
        _cc.center = Vector3.up * (newHeight / 2f);

        if (cameraPivot != null)
        {
            Vector3 localPos = cameraPivot.localPosition;
            localPos.y = Mathf.Lerp(localPos.y, targetCameraY, crouchSmoothing * Time.deltaTime);
            cameraPivot.localPosition = localPos;
        }
    }

    // ════════════════════════════════════════════════════════
    //  LOOK
    //  Souris  : _lookInput = delta pixels → déjà par-frame.
    //  Manette : _lookInput = position stick (-1..1) → vitesse,
    //            donc multipliée par Time.deltaTime.
    // ════════════════════════════════════════════════════════
    private void HandleLook()
    {
        float sensitivity = _usingGamepad ? gamepadSensitivity : mouseSensitivity;
        float deltaScale  = _usingGamepad ? Time.deltaTime      : 1f;

        float yaw   =  _lookInput.x * sensitivity * deltaScale;
        float pitch = (_lookInput.y * sensitivity * deltaScale) * (invertY ? 1f : -1f);

        _recoilOffsetV = Mathf.Lerp(_recoilOffsetV, _recoilTargetV, _recoilRecovery * Time.deltaTime);
        _recoilOffsetH = Mathf.Lerp(_recoilOffsetH, _recoilTargetH, _recoilRecovery * Time.deltaTime);

        _recoilTargetV = Mathf.Lerp(_recoilTargetV, 0f, (_recoilRecovery * 0.5f) * Time.deltaTime);
        _recoilTargetH = Mathf.Lerp(_recoilTargetH, 0f, (_recoilRecovery * 0.5f) * Time.deltaTime);

        _verticalAngle += pitch;
        _verticalAngle  = Mathf.Clamp(_verticalAngle, verticalClampMin, verticalClampMax);

        transform.Rotate(Vector3.up, yaw + _recoilOffsetH * Time.deltaTime, Space.World);

        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(_verticalAngle + _recoilOffsetV, 0f, 0f);
    }

    // ════════════════════════════════════════════════════════
    //  PHYSIQUE
    // ════════════════════════════════════════════════════════
    private void CheckGround()
    {
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
        _isGrounded = Physics.Raycast(rayOrigin, Vector3.down, 0.3f);

        Debug.DrawRay(rayOrigin, Vector3.down * 0.3f, _isGrounded ? Color.green : Color.red);

        if (_isGrounded && _velocity.y < 0f)
            _velocity.y = -2f;
    }

    private void HandleMovement()
    {
        float targetSpeed;

        if (_isCrouching)
            targetSpeed = crouchSpeed;
        else if (_isSprinting)
            targetSpeed = sprintSpeed;
        else
            targetSpeed = walkSpeed;

        Vector3 inputDir = transform.right   * _moveInput.x
                         + transform.forward * _moveInput.y;

        if (inputDir.sqrMagnitude > 1f)
            inputDir.Normalize();

        Vector3 targetVelocity = inputDir * targetSpeed;

        float lerpRate = (_moveInput.sqrMagnitude > 0.01f) ? acceleration : deceleration;
        _smoothMove = Vector3.Lerp(_smoothMove, targetVelocity, lerpRate * Time.fixedDeltaTime);
    }

    private void HandleGravityAndJump()
    {
        _velocity.y += gravity * Time.fixedDeltaTime;

        if (_jumpBuffered && _isGrounded && !_isCrouching)
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _jumpBuffered = false;
    }

    private void ApplyMovement()
    {
        Vector3 finalMove = _smoothMove + Vector3.up * _velocity.y;
        _cc.Move(finalMove * Time.fixedDeltaTime);
    }

    // ════════════════════════════════════════════════════════
    //  API PUBLIQUE
    // ════════════════════════════════════════════════════════
    public void AddRecoil(float vertical, float horizontal, float recovery)
    {
        _recoilTargetV  -= vertical;
        _recoilTargetH  += horizontal;
        _recoilRecovery  = recovery;
    }

    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible   = !locked;
    }

    public bool  IsGrounded   => _isGrounded;
    public bool  IsSprinting  => _isSprinting;
    public bool  IsCrouching  => _isCrouching;
    public float CurrentSpeed => _smoothMove.magnitude;

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = _isGrounded ? Color.green : Color.red;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
        Gizmos.DrawRay(rayOrigin, Vector3.down * 0.3f);
    }
#endif
}