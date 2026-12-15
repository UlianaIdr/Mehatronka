
using UnityEngine;
using UnityEngine.UI;

public class CarSystemDebugDisplay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CarInputManager inputManager;
    [SerializeField] private MotionTelemetryHandler telemetryHandler;

    [Header("Display")]
    [SerializeField] private bool showOnStart = true;
    [SerializeField] private float distanceFromCamera = 1.5f;
    [SerializeField] private Font displayFont;

    private Canvas canvas;
    private Text debugText;

    private void Start()
    {
        if (inputManager == null)
            inputManager = FindFirstObjectByType<CarInputManager>();

        if (telemetryHandler == null)
            telemetryHandler =
                FindFirstObjectByType<MotionTelemetryHandler>();

        CreateDisplay();

        canvas.enabled = showOnStart;

        UpdateDisplay();
    }

    private void Update()
    {
        if (canvas == null)
            return;

        if (Input.GetKeyDown(KeyCode.F3))
            canvas.enabled = !canvas.enabled;

        if (canvas.enabled)
            UpdateDisplay();
    }

    private void CreateDisplay()
    {
        GameObject canvasObject = new GameObject(
            "Car Debug Canvas",
            typeof(RectTransform),
            typeof(Canvas)
        );

        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = GetComponent<Camera>();
        canvas.sortingOrder = 100;

        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.dynamicPixelsPerUnit = 4f;

        RectTransform canvasRect =
            canvasObject.GetComponent<RectTransform>();

        canvasRect.sizeDelta = new Vector2(500f, 160f);

        canvasObject.transform.localPosition =
            new Vector3(0f, -0.25f, distanceFromCamera);

        canvasObject.transform.localRotation =
            Quaternion.identity;

        canvasObject.transform.localScale =
            Vector3.one * 0.0012f;

        GameObject backgroundObject = new GameObject(
            "Background",
            typeof(RectTransform),
            typeof(Image)
        );

        backgroundObject.transform.SetParent(
            canvasObject.transform,
            false
        );

        Image background =
            backgroundObject.GetComponent<Image>();

        background.color = new Color(0f, 0f, 0f, 0.75f);
        background.raycastTarget = false;

        RectTransform backgroundRect =
            backgroundObject.GetComponent<RectTransform>();

        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        GameObject textObject = new GameObject(
            "Debug Text",
            typeof(RectTransform),
            typeof(Text)
        );

        textObject.transform.SetParent(
            backgroundObject.transform,
            false
        );

        debugText = textObject.GetComponent<Text>();

        if (displayFont == null)
        {
            displayFont = Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );
        }

        debugText.font = displayFont;
        debugText.fontSize = 28;
        debugText.color = Color.white;
        debugText.alignment = TextAnchor.MiddleLeft;
        debugText.supportRichText = true;
        debugText.raycastTarget = false;

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(15f, 10f);
        textRect.offsetMax = new Vector2(-15f, -10f);
    }

    private void UpdateDisplay()
    {
        if (debugText == null)
            return;

        bool mozaConnected =
            inputManager != null &&
            inputManager.MozaConnected;

        bool telemetrySending =
            telemetryHandler != null &&
            telemetryHandler.IsSending;

        float steering = inputManager != null
            ? inputManager.Steering
            : 0f;

        string mozaStatus = mozaConnected
            ? "<color=#66FF66>CONNECTED</color>"
            : "<color=#FF5555>DISCONNECTED</color>";

        string telemetryStatus = telemetrySending
            ? "<color=#66FF66>SENDING</color>"
            : "<color=#FF5555>STOPPED</color>";

        string steeringDirection;

        if (!mozaConnected)
        {
            steeringDirection = "N/A";
        }
        else if (steering < -0.03f)
        {
            steeringDirection =
                "<color=#FFFF66>LEFT</color>";
        }
        else if (steering > 0.03f)
        {
            steeringDirection =
                "<color=#FFFF66>RIGHT</color>";
        }
        else
        {
            steeringDirection =
                "<color=#66FF66>CENTER</color>";
        }

        debugText.text =
            "MOZA: " + mozaStatus + "\n" +
            "Steering: " + steeringDirection +
            " (" + steering.ToString("F3") + ")\n" +
            "2DOF: " + telemetryStatus;
    }
}