using UnityEngine;

[RequireComponent(typeof(WheelchairController))]
public class WheelchairSurfaceHandler : MonoBehaviour
{
    [Header("Настройки жесткости зон")]
    public float normalStiffness = 1f;
    public float iceStiffness = 0.2f;
    public float dirtStiffness = 1.9f;

    private WheelchairController controller;

    void Awake()
    {
        controller = GetComponent<WheelchairController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Hills"))
        {
            SetStiffness(iceStiffness);
            controller.currentMotorTorque = 300f;
            controller.currentBrakeTorque = 50f;
        }

        if (other.CompareTag("Dirt"))
        {
            SetStiffness(dirtStiffness);
            controller.currentMotorTorque = 10f;
            controller.currentBrakeTorque = 300f;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Hills"))
        {
            SetStiffness(normalStiffness);
            controller.currentMotorTorque = controller.motorTorque;
            controller.currentBrakeTorque = controller.brakeTorque;
        }

        if (other.CompareTag("Dirt"))
        {
            SetStiffness(normalStiffness);
            controller.currentMotorTorque = controller.motorTorque;
            controller.currentBrakeTorque = controller.brakeTorque;
        }
    }

    private void SetStiffness(float newStiffness)
    {
        if (controller.wheels == null) return;

        foreach (WheelCollider wheel in controller.wheels)
        {
            if (wheel == null) continue;
            
            WheelFrictionCurve forward = wheel.forwardFriction;
            forward.stiffness = newStiffness;
            wheel.forwardFriction = forward;

            WheelFrictionCurve sideways = wheel.sidewaysFriction;
            sideways.stiffness = newStiffness;
            wheel.sidewaysFriction = sideways;
        } 
    }
}
