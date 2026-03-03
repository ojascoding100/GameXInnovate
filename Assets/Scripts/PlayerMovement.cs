using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("Core Movement")]
    public float moveSpeed = 12f;
    public float jumpForce = 13f;
    public float groundDrag = 5f;
    public LayerMask groundLayer;

    [Header("Leeway (Coyote & Buffer)")]
    public float coyoteTime = 0.2f;
    public float jumpBufferTime = 0.2f;
    private float coyoteTimeCounter;
    private float jumpBufferCounter;

    [Header("Parkour: Wall Run & Slide")]
    public float wallRunForce = 25f;
    public float slideForce = 30f;
    public float maxWallDistance = 0.8f;
    public LayerMask wallLayer;

    [Header("Camera Effects")]
    public Camera playerCam; 
    public Transform cameraEffectsPivot; 
    public float tiltAmount = 5f;
    public float tiltSpeed = 10f;
    public float baseFOV = 80f;
    public float wallRunFOV = 95f;
    public float FOVSpeed = 8f;

    [Header("Enhanced Camera Dip")]
    public float maxDipAmount = 12f;
    public float dipSpeed = 5f;
    private float targetFOV;
    private float currentTilt = 0f;
    private float currentDip = 0f;

    [Header("Post Processing Effects")]
    public Volume globalVolume; 
    public float maxVignette = 0.45f;
    public float maxMotionBlur = 1.0f;
    private Vignette vignette;
    private MotionBlur motionBlur;

    [Header("Shake & Landing")]
    private CameraShake camShake;
    private bool wasGroundedLastFrame;

    [Header("Grappling Hook")]
    public Transform gunTip;
    public float maxGrappleDistance = 35f;
    public float jointSpring = 15f;
    public float jointDamper = 7f;
    public float grappleBoostMultiplier = 0.8f; 

    [Header("Combat & Health")]
    public NetworkVariable<int> Health = new NetworkVariable<int>(100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public Vector3 defaultRespawnPos = new Vector3(0, 5, 0);

    [Header("UI Reference")]
    public Image reticleImage; 
    public Color defaultReticleColor = Color.white;
    public Color grappleReadyColor = Color.green;

    private Rigidbody rb;
    private GrappleRenderer grappleRenderer;
    private SpringJoint grappleJoint;
    private Vector2 moveInput;
    private Vector3 platformVelocity;
    private bool isGrounded;
    private Coroutine fovRoutine;

    public override void OnNetworkSpawn()
    {
        rb = GetComponent<Rigidbody>();
        grappleRenderer = GetComponent<GrappleRenderer>();
        
        if (playerCam != null)
            camShake = playerCam.GetComponent<CameraShake>();
        
        if (!IsOwner)
        {
            rb.isKinematic = true; 
            return;
        }

        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        
        targetFOV = baseFOV;

        if (globalVolume == null) globalVolume = GameObject.FindAnyObjectByType<Volume>();

        if (globalVolume != null)
        {
            globalVolume.profile.TryGet<Vignette>(out vignette);
            globalVolume.profile.TryGet<MotionBlur>(out motionBlur);
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        CheckEnvironment();
        HandleInputs();
        HandleWallRun();
        UpdateReticle();
        HandlePostProcessing();
    }

    void FixedUpdate()
    {
        if (!IsOwner) return;
        ApplyMovement();
        HandleGrappleTension();
    }

    void LateUpdate()
    {
        if (!IsOwner) return;
        HandleCameraEffects();
    }

    private void HandleGrappleTension()
    {
        if (grappleJoint != null)
        {
            float currentDist = Vector3.Distance(transform.position, grappleJoint.connectedAnchor);
            float tension = currentDist / grappleJoint.maxDistance;

            if (tension >= 0.95f && rb.linearVelocity.magnitude > 10f)
            {
                camShake?.AddTrauma(Time.fixedDeltaTime * 0.5f);
            }
        }
    }

    private void HandlePostProcessing()
    {
        float speedFactor = Mathf.Clamp01(rb.linearVelocity.magnitude / 30f);

        if (vignette != null)
            vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, speedFactor * maxVignette, Time.deltaTime * 5f);

        if (motionBlur != null)
            motionBlur.intensity.value = Mathf.Lerp(motionBlur.intensity.value, speedFactor * maxMotionBlur, Time.deltaTime * 5f);
    }

    private void CheckEnvironment()
    {
        isGrounded = Physics.SphereCast(transform.position, 0.4f, Vector3.down, out RaycastHit hit, 1.1f, groundLayer);

        if (isGrounded && !wasGroundedLastFrame)
        {
            float fallSpeed = Mathf.Abs(rb.linearVelocity.y);
            if (fallSpeed > 5f) 
            {
                currentDip = Mathf.Clamp(fallSpeed * 1.2f, 0, maxDipAmount);
                camShake?.AddTrauma(fallSpeed * 0.05f);
            }
        }
        wasGroundedLastFrame = isGrounded;
        currentDip = Mathf.Lerp(currentDip, 0f, Time.deltaTime * dipSpeed);

        if (rb.linearVelocity.y > 1f && !isGrounded) rb.linearDamping = 0.1f;
        else rb.linearDamping = isGrounded ? groundDrag : 0.5f;

        if (isGrounded) coyoteTimeCounter = coyoteTime;
        else coyoteTimeCounter -= Time.deltaTime;
    }

    private void HandleInputs()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame) jumpBufferCounter = jumpBufferTime;
        else jumpBufferCounter -= Time.deltaTime;

        if (jumpBufferCounter > 0f && coyoteTimeCounter > 0f) Jump();

        if (Mouse.current.rightButton.wasPressedThisFrame) StartGrapple();
        if (Mouse.current.rightButton.wasReleasedThisFrame) StopGrapple();
        if (Keyboard.current.leftCtrlKey.wasPressedThisFrame && isGrounded) StartSlide();
    }

    private void ApplyMovement()
    {
        Vector3 moveDir = transform.right * moveInput.x + transform.forward * moveInput.y;
        
        if (grappleJoint != null)
        {
            Vector3 grappleDir = (grappleJoint.connectedAnchor - transform.position).normalized;
            if (moveInput.magnitude > 0.1f)
            {
                Vector3 inputDir = playerCam.transform.right * moveInput.x + playerCam.transform.forward * moveInput.y;
                Vector3 swingForce = Vector3.ProjectOnPlane(inputDir, grappleDir).normalized;
                rb.AddForce(swingForce * moveSpeed * grappleBoostMultiplier, ForceMode.Acceleration);
            }
        }
        else
        {
            Vector3 targetVel = (moveDir * moveSpeed) + platformVelocity;
            Vector3 velChange = targetVel - rb.linearVelocity;
            velChange.y = 0; 
            rb.AddForce(velChange, ForceMode.VelocityChange);
        }
    }

    private void Jump()
    {
        DetachFromPlatform();
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        camShake?.AddTrauma(0.15f);
        jumpBufferCounter = 0f;
        coyoteTimeCounter = 0f;
    }

    public void LaunchPlayer(Vector3 force)
    {
        DetachFromPlatform();
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(force, ForceMode.Impulse);
        camShake?.AddTrauma(0.6f);
        if (fovRoutine != null) StopCoroutine(fovRoutine);
        fovRoutine = StartCoroutine(JumpPadFOVKick());
    }

    private IEnumerator JumpPadFOVKick()
    {
        targetFOV = baseFOV + 20f;
        yield return new WaitForSeconds(0.15f);
        targetFOV = baseFOV;
    }

    private void HandleCameraEffects()
    {
        if (playerCam != null)
            playerCam.fieldOfView = Mathf.Lerp(playerCam.fieldOfView, targetFOV, Time.deltaTime * FOVSpeed);

        if (cameraEffectsPivot == null) return;

        Quaternion targetLocalRotation = Quaternion.Euler(currentDip, 0f, currentTilt);
        
        cameraEffectsPivot.localRotation = Quaternion.Slerp(
            cameraEffectsPivot.localRotation, 
            targetLocalRotation, 
            Time.deltaTime * tiltSpeed
        );
    }

    private void HandleWallRun()
    {
        bool wallLeft = Physics.Raycast(transform.position, -transform.right, maxWallDistance, wallLayer);
        bool wallRight = Physics.Raycast(transform.position, transform.right, maxWallDistance, wallLayer);

        if ((wallLeft || wallRight) && !isGrounded)
        {
            rb.useGravity = false;
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -1f), rb.linearVelocity.z);
            rb.AddForce(transform.forward * wallRunForce, ForceMode.Force);

            targetFOV = wallRunFOV;
            if (wallLeft) currentTilt = Mathf.Lerp(currentTilt, tiltAmount, Time.deltaTime * tiltSpeed);
            else if (wallRight) currentTilt = Mathf.Lerp(currentTilt, -tiltAmount, Time.deltaTime * tiltSpeed);
            
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                DetachFromPlatform();
                Vector3 wallNormal = wallLeft ? transform.right : -transform.right;
                rb.AddForce((Vector3.up + wallNormal * 0.8f) * jumpForce, ForceMode.Impulse);
            }
        }
        else
        {
            rb.useGravity = true;
            targetFOV = baseFOV;
            currentTilt = Mathf.Lerp(currentTilt, 0f, Time.deltaTime * tiltSpeed);
        }
    }

    private void DetachFromPlatform()
    {
        if (transform.parent != null)
        {
            transform.SetParent(null);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameObject, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }

    #region Combat, Reticle, and Grapple
    public void SetPlatformVelocity(Vector3 vel) => platformVelocity = vel;
    public void OnMove(InputValue value) => moveInput = value.Get<Vector2>();

    private void UpdateReticle()
    {
        if (reticleImage == null) return;
        RaycastHit hit;
        if (Physics.Raycast(playerCam.transform.position, playerCam.transform.forward, out hit, maxGrappleDistance))
            reticleImage.color = grappleReadyColor;
        else
            reticleImage.color = defaultReticleColor;
    }

    // --- NEW RPC SYSTEM: Replaced ServerRpc attribute ---
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestDamageRpc(int amount, Vector3 knockbackForce)
    {
        Health.Value -= amount;
        if (Health.Value <= 0) 
        { 
            Health.Value = 100; 
            RespawnRpc(defaultRespawnPos); 
        }
        else 
        {
            ApplyKnockbackRpc(knockbackForce);
        }
    }

    [Rpc(SendTo.Everyone)] 
    public void RespawnRpc(Vector3 spawnPos) 
    { 
        if (IsOwner) 
        { 
            DetachFromPlatform(); 
            StopGrapple(); 
            transform.position = spawnPos; 
            rb.linearVelocity = Vector3.zero; 
        } 
    }

    [Rpc(SendTo.Everyone)] 
    public void ApplyKnockbackRpc(Vector3 force) 
    { 
        if (IsOwner) 
        { 
            DetachFromPlatform(); 
            StopGrapple(); 
            rb.AddForce(force, ForceMode.Impulse); 
        } 
    }

    private void StartGrapple()
    {
        RaycastHit hit;
        if (Physics.Raycast(playerCam.transform.position, playerCam.transform.forward, out hit, maxGrappleDistance))
        {
            grappleJoint = gameObject.AddComponent<SpringJoint>();
            grappleJoint.autoConfigureConnectedAnchor = false;
            grappleJoint.connectedAnchor = hit.point;

            float distance = Vector3.Distance(transform.position, hit.point);
            grappleJoint.maxDistance = distance * 0.8f; 
            grappleJoint.minDistance = distance * 0.1f;

            float speedScaling = 1.0f + (rb.linearVelocity.magnitude / 20f);
            grappleJoint.spring = jointSpring * speedScaling;
            grappleJoint.damper = jointDamper;
            grappleJoint.massScale = 4.5f; 

            Vector3 dirToPoint = (hit.point - transform.position).normalized;
            rb.AddForce(dirToPoint * 5f, ForceMode.Impulse);

            if (grappleRenderer) grappleRenderer.SetGrapplePoint(hit.point, true);
        }
    }

    private void StopGrapple() 
    { 
        if (grappleJoint) Destroy(grappleJoint); 
        if (grappleRenderer) grappleRenderer.SetGrapplePoint(Vector3.zero, false); 
    }
    private void StartSlide() => rb.AddForce(transform.forward * slideForce, ForceMode.Impulse);
    #endregion
}