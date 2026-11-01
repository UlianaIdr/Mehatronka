
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SimpleCarDrive : MonoBehaviour
{
    [Header("Movement")]
    public float acceleration = 8000f;
    public float maxSpeed = 20f;
    public float brakeForce = 10000f;

    [Header("Steering")]
    public float turnSpeed = 70f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void FixedUpdate()
    {
        float moveInput = Input.GetAxis("Vertical");
        float turnInput = Input.GetAxis("Horizontal");

        Vector3 localVelocity = transform.InverseTransformDirection(rb.linearVelocity);

        if (moveInput > 0f && localVelocity.z < maxSpeed)
        {
            rb.AddForce(transform.forward * moveInput * acceleration * Time.fixedDeltaTime,
                ForceMode.Acceleration);
        }
        else if (moveInput < 0f)
        {
            rb.AddForce(transform.forward * moveInput * brakeForce * Time.fixedDeltaTime,
                ForceMode.Acceleration);
        }

        if (Mathf.Abs(localVelocity.z) > 0.5f)
        {
            float direction = Mathf.Sign(localVelocity.z);
            float turn = turnInput * turnSpeed * direction * Time.fixedDeltaTime;

            Quaternion rotation = Quaternion.Euler(0f, turn, 0f);
            rb.MoveRotation(rb.rotation * rotation);
        }
    }
}
