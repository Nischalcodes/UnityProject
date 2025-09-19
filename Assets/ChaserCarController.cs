using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ChaserCarController : MonoBehaviour
{
    [Header("Car Setup")]
    public WheelCollider frontLeftWheel;
    public WheelCollider frontRightWheel;
    public WheelCollider rearLeftWheel;
    public WheelCollider rearRightWheel;

    [Header("Chasing Settings")]
    public float motorTorque = 5000f; // Increased for insane speed
    public float brakeTorque = 8000f; // Increased for sharper braking
    public float maxSpeed = 60f; // Doubled max speed for insane speed
    public float steeringSensitivity = 2.0f; // Increased for sharper, smarter turning
    public float chaseDistance = 2f; // Reduced for more aggressive chasing

    [Header("Obstacle Avoidance")]
    public float obstacleDetectionDistance = 25f; // Increased range for smarter detection
    public float avoidanceRayAngle = 45f; // Wider angle for better obstacle awareness
    public float avoidanceStrength = 60f; // Stronger avoidance for smarter navigation

    [Header("Self-Righting")]
    public float uprightThreshold = 0.5f; // Slightly increased to trigger sooner
    public float flipTorque = 1500f; // Greatly increased for faster recovery

    private Rigidbody rb;
    private Transform player;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        player = GameObject.FindWithTag("Player").transform;
    }

    void FixedUpdate()
    {
        if (player == null) return;

        // Calculate direction to player on ground plane
        Vector3 deltaToPlayer = player.position - transform.position;
        deltaToPlayer.y = 0f;
        Vector3 directionToPlayer = deltaToPlayer.normalized;
        float distanceToPlayer = deltaToPlayer.magnitude;

        // Determine drive direction (forward or reverse)
        float dot = Vector3.Dot(transform.forward, directionToPlayer);
        float driveDirection = (dot >= 0f) ? 1f : -1f;

        // Calculate target steering angle towards player
        float targetAngle = Vector3.SignedAngle(transform.forward, directionToPlayer, Vector3.up);
        float steerAngle = Mathf.Clamp(targetAngle * steeringSensitivity, -60f, 60f); // Wider steering range
        steerAngle *= driveDirection; // Invert steering when reversing for intuitive turning

        // Obstacle detection rays in the direction of movement
        Vector3 movementDir = (driveDirection > 0f) ? transform.forward : -transform.forward;
        Vector3 rayDirLeft = Quaternion.Euler(0f, -avoidanceRayAngle, 0f) * movementDir;
        Vector3 rayDirCenter = movementDir;
        Vector3 rayDirRight = Quaternion.Euler(0f, avoidanceRayAngle, 0f) * movementDir;

        // Perform raycasts (starting slightly above ground to avoid floor hits)
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        RaycastHit hitLeft, hitCenter, hitRight;
        bool leftHit = Physics.Raycast(rayOrigin, rayDirLeft, out hitLeft, obstacleDetectionDistance);
        bool centerHit = Physics.Raycast(rayOrigin, rayDirCenter, out hitCenter, obstacleDetectionDistance);
        bool rightHit = Physics.Raycast(rayOrigin, rayDirRight, out hitRight, obstacleDetectionDistance);

        // Calculate avoidance steering
        float avoidanceSteer = 0f;
        if (centerHit && hitCenter.collider.tag != "Player")
        {
            float leftDist = (leftHit && hitLeft.collider.tag != "Player") ? hitLeft.distance : obstacleDetectionDistance + 1f;
            float rightDist = (rightHit && hitRight.collider.tag != "Player") ? hitRight.distance : obstacleDetectionDistance + 1f;

            if (leftDist > rightDist)
            {
                avoidanceSteer = -avoidanceStrength; // Steer left
            }
            else if (rightDist > leftDist)
            {
                avoidanceSteer = avoidanceStrength; // Steer right
            }
            // If both sides blocked equally, rely on target steering
        }

        // Combine target and avoidance steering, then clamp
        steerAngle += avoidanceSteer;
        steerAngle = Mathf.Clamp(steerAngle, -60f, 60f); // Wider clamp for more agile steering

        // Apply steering
        frontLeftWheel.steerAngle = steerAngle;
        frontRightWheel.steerAngle = steerAngle;

        // Speed control
        float currentSpeed = rb.linearVelocity.magnitude;
        bool shouldAccelerate = (distanceToPlayer > chaseDistance) && (currentSpeed < maxSpeed);

        float appliedMotorTorque = shouldAccelerate ? motorTorque * driveDirection : 0f;
        float appliedBrakeTorque = shouldAccelerate ? 0f : brakeTorque;

        // Apply motor torque to rear wheels
        rearLeftWheel.motorTorque = appliedMotorTorque;
        rearRightWheel.motorTorque = appliedMotorTorque;

        // Apply brakes to all wheels
        frontLeftWheel.brakeTorque = appliedBrakeTorque;
        frontRightWheel.brakeTorque = appliedBrakeTorque;
        rearLeftWheel.brakeTorque = appliedBrakeTorque;
        rearRightWheel.brakeTorque = appliedBrakeTorque;

        // Self-righting if flipped
        if (Vector3.Dot(transform.up, Vector3.up) < uprightThreshold)
        {
            Vector3 torque = Vector3.Cross(transform.up, Vector3.up) * flipTorque;
            rb.AddTorque(torque);
        }
    }
}