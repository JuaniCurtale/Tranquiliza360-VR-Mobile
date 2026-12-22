using UnityEngine;

public class GyroVR : MonoBehaviour
{
    [Header("Initial view")]
    [Tooltip("Optional target to face on start. VRSelector supplies the center of the selection spheres.")]
    [SerializeField] private Transform lookTarget;

    [Header("Fallback (no gyroscope)")]
    [Tooltip("Drag sensitivity for the touch/mouse look fallback.")]
    [SerializeField] private float dragSensitivity = 0.15f;

    private bool gyroSupported;
    private bool gyroReady;
    private int gyroEnabledFrame = -1;
    private Quaternion gyroOrigin = Quaternion.identity;
    private Quaternion baseWorldRotation = Quaternion.identity;
    private Quaternion lastRawAttitude = Quaternion.identity;
    private int stableGyroFrames;

    private Vector3 lookPoint;
    private bool hasLookPoint;

    private float lookYaw;
    private float lookPitch;
    private bool dragging;
    private Vector2 lastDragPosition;

    public void SetLookTarget(Vector3 worldPoint)
    {
        lookPoint = worldPoint;
        hasLookPoint = true;
    }

    public void Recenter()
    {
        if (gyroSupported)
        {
            gyroOrigin = ToUnityFrame(Input.gyro.attitude);
            gyroReady = true;
        }

        transform.rotation = baseWorldRotation;
        SyncFallbackAngles();
    }

    void Start()
    {
        if (!hasLookPoint)
        {
            if (lookTarget != null)
            {
                SetLookTarget(lookTarget.position);
            }
            else if (TryFindMenuCenter(out Vector3 center))
            {
                SetLookTarget(center);
            }
        }

        baseWorldRotation = ComputeBaseRotation();
        transform.rotation = baseWorldRotation;
        SyncFallbackAngles();

        gyroSupported = SystemInfo.supportsGyroscope;
        if (gyroSupported)
        {
            Input.gyro.enabled = true;
            gyroEnabledFrame = Time.frameCount;
        }
    }

    void Update()
    {
        if (gyroSupported)
        {
            UpdateGyro();
        }
        else
        {
            UpdateDragLook();
        }
    }

    void UpdateGyro()
    {
        if (!gyroReady)
        {
            // Android puede devolver identidad al habilitar el sensor.
            // Esperamos una muestra estable antes de usarla como origen.
            Quaternion raw = Input.gyro.attitude;

            if (raw == Quaternion.identity)
            {
                stableGyroFrames = 0;
                lastRawAttitude = raw;

                // Si el sensor nunca sale de identidad, la aceptamos a los 5 segundos.
                if (Time.frameCount - gyroEnabledFrame > 300)
                {
                    gyroOrigin = Quaternion.identity;
                    gyroReady = true;
                }

                return;
            }

            if (Quaternion.Angle(raw, lastRawAttitude) < 0.1f)
            {
                stableGyroFrames++;
            }
            else
            {
                stableGyroFrames = 0;
            }

            lastRawAttitude = raw;

            if (stableGyroFrames < 10)
            {
                return;
            }

            gyroOrigin = ToUnityFrame(raw);
            gyroReady = true;
#if DEVELOPMENT_BUILD
            Debug.Log($"[VRDBG] gyro ready after {Time.frameCount - gyroEnabledFrame} frames origin={raw.eulerAngles}");
#endif
            return;
        }

        Quaternion device = ToUnityFrame(Input.gyro.attitude);
        // Delta relativo a la orientación inicial, aplicado sobre la pose base.
        Quaternion delta = Quaternion.Inverse(gyroOrigin) * device;
        transform.rotation = baseWorldRotation * delta;
    }

    void UpdateDragLook()
    {
        Vector2 delta = Vector2.zero;

#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0))
        {
            dragging = true;
            lastDragPosition = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
        {
            dragging = false;
        }

        if (dragging)
        {
            Vector2 current = Input.mousePosition;
            delta = current - lastDragPosition;
            lastDragPosition = current;
        }
#else
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                dragging = true;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                dragging = false;
            }
            else if (touch.phase == TouchPhase.Moved && dragging)
            {
                delta = touch.deltaPosition;
            }
        }
        else
        {
            dragging = false;
        }
#endif

        if (!dragging || delta.sqrMagnitude < 0.0001f)
        {
            return;
        }

        lookYaw += delta.x * dragSensitivity;
        lookPitch = Mathf.Clamp(lookPitch - delta.y * dragSensitivity, -80f, 80f);
        transform.rotation = Quaternion.Euler(lookPitch, lookYaw, 0f);
    }

    Quaternion ComputeBaseRotation()
    {
        if (hasLookPoint)
        {
            Vector3 direction = lookPoint - transform.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                return Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        return transform.rotation;
    }

    void SyncFallbackAngles()
    {
        Vector3 euler = baseWorldRotation.eulerAngles;
        lookYaw = euler.y;
        lookPitch = euler.x > 180f ? euler.x - 360f : euler.x;
    }

    static Quaternion ToUnityFrame(Quaternion attitude)
    {
        // El sensor es diestro; Unity es zurdo.
        return new Quaternion(attitude.x, attitude.y, -attitude.z, -attitude.w);
    }

    static bool TryFindMenuCenter(out Vector3 center)
    {
        string[] names = { "BotonPlaya", "BotonCosta", "BotonEstrellas", "BotonEstrellado" };
        Vector3 sum = Vector3.zero;
        int count = 0;

        foreach (string name in names)
        {
            GameObject button = GameObject.Find(name);
            if (button == null)
            {
                continue;
            }

            sum += button.transform.position;
            count++;
        }

        center = count > 0 ? sum / count : Vector3.zero;
        return count > 0;
    }
}
