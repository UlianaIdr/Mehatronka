
using LogitechG29.Sample.Input;
using UnityEngine;

public class G29InputDebug : MonoBehaviour
{
    [SerializeField] private InputControllerReader inputControllerReader;

    private float nextLogTime;

    private void Update()
    {
        if (inputControllerReader == null)
            return;

        if (Time.time < nextLogTime)
            return;

        nextLogTime = Time.time + 0.5f;

        /*Debug.Log(
        $"G29 | Steering: {inputControllerReader.Steering:F2} | " +
        $"Throttle: {inputControllerReader.Throttle:F2} | " +
        $"Brake: {inputControllerReader.Brake:F2} | " +
        $"Clutch: {inputControllerReader.Clutch:F2}"
        );*/
    }
}
