using UnityEngine;
using UnityEngine.InputSystem;

public class G29DeviceCheck : MonoBehaviour
{
    private void Start()
    {
        foreach (var device in InputSystem.devices)
        {
            /*Debug.Log(
                $"Устройство: {device.displayName} | " +
                $"Тип: {device.GetType().Name} | " +
                $"Layout: {device.layout}"
            );*/
        }
    }
}