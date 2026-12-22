using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BienvenidaVR : MonoBehaviour
{
    private const float CanvasWidth = 1400f;
    private const float CanvasHeight = 1280f;
    private const float CanvasScale = 0.003f;
    private const float ButtonSize = 200f;
    private const float RingSize = 240f;

    [SerializeField] private float distanceFromCamera = 2.6f;
    [SerializeField] private float dwellSeconds = 2.5f;
    [SerializeField] private float fadeSeconds = 0.55f;

    private VRSelector selector;
    private Camera cam;
    private UserEventLogger eventLogger;
    private GameObject panelRoot;
    private CanvasGroup canvasGroup;
    private Image progressRing;
    private RectTransform buttonRect;
    private GameObject buttonHitbox;
    private float dwellTimer;
    private bool completed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        VRSelector selector = Object.FindAnyObjectByType<VRSelector>();
        if (selector == null)
        {
            return;
        }

        GameObject controller = new GameObject("BienvenidaVR");
        controller.AddComponent<BienvenidaVR>();
    }

    void Awake()
    {
        selector = Object.FindAnyObjectByType<VRSelector>();
        cam = selector != null ? selector.mainCamera : null;

        if (selector == null || cam == null)
        {
            Destroy(gameObject);
            return;
        }

        selector.OcultarMenuParaBienvenida();
    }

    void Start()
    {
        if (selector == null || cam == null)
        {
            return;
        }

        eventLogger = Object.FindAnyObjectByType<UserEventLogger>();
        eventLogger?.LogEvent("bienvenida_mostrada");

        BuildPanel();
    }

    void Update()
    {
        if (completed || buttonHitbox == null || cam == null)
        {
            return;
        }

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        bool isLooking = Physics.Raycast(ray, out RaycastHit hit, 20f) &&
                         hit.collider.gameObject == buttonHitbox;

        if (isLooking)
        {
            dwellTimer += Time.deltaTime;

            if (dwellTimer >= dwellSeconds)
            {
                dwellTimer = dwellSeconds;
                progressRing.fillAmount = 1f;
                completed = true;
                StartCoroutine(Finish());
                return;
            }
        }
        else
        {
            // Decaimiento suave: un temblor breve no reinicia la práctica.
            dwellTimer = Mathf.Max(0f, dwellTimer - Time.deltaTime * 1.5f);
        }

        progressRing.fillAmount = Mathf.Clamp01(dwellTimer / dwellSeconds);

        float pulse = 1f + Mathf.Sin(Time.time * 2.2f) * 0.02f;
        buttonRect.localScale = Vector3.one * pulse;
    }

    IEnumerator Finish()
    {
        eventLogger?.LogEvent("bienvenida_completada");

        // El menú aparece detrás del panel mientras la bienvenida se desvanece.
        selector.MostrarMenu();

        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeSeconds);
            yield return null;
        }

        Destroy(panelRoot);
        Destroy(gameObject);
    }

    void BuildPanel()
    {
        panelRoot = new GameObject(
            "Bienvenida",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup));

        panelRoot.transform.SetParent(transform, false);

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(CanvasWidth, CanvasHeight);
        panelRect.localScale = Vector3.one * CanvasScale;

        Canvas canvas = panelRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = cam;

        CanvasScaler scaler = panelRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        canvasGroup = panelRoot.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Vector3 direction = selector.MenuLookPoint - cam.transform.position;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = cam.transform.forward;
        }
        direction.Normalize();

        panelRoot.transform.position = cam.transform.position + direction * distanceFromCamera;
        panelRoot.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

        CreateBackground(panelRoot.transform);

        CreateText(
            "Titulo",
            panelRoot.transform,
            "Tranquiliza360",
            64f,
            Color.white,
            new Vector2(0f, 190f),
            new Vector2(720f, 90f),
            FontStyles.Bold);

        CreateText(
            "Subtitulo",
            panelRoot.transform,
            "Un momento de calma",
            28f,
            new Color(0.66f, 0.94f, 0.98f),
            new Vector2(0f, 128f),
            new Vector2(700f, 40f),
            FontStyles.Normal);

        CreateImage(
            "Linea",
            panelRoot.transform,
            new Color(0.40f, 0.92f, 0.95f, 0.55f),
            new Vector2(0f, 96f),
            new Vector2(240f, 2f));

        CreateText(
            "Instruccion",
            panelRoot.transform,
            "Mirá el círculo y mantené la mirada\nhasta que se complete.",
            30f,
            Color.white,
            new Vector2(0f, 38f),
            new Vector2(700f, 90f),
            FontStyles.Normal);

        Sprite circle = CreateCircleSprite(256, false);
        Sprite ring = CreateCircleSprite(256, true);

        CreateImage(
            "Halo",
            panelRoot.transform,
            new Color(0.40f, 0.95f, 0.98f, 0.10f),
            new Vector2(0f, -105f),
            new Vector2(300f, 300f),
            circle);

        Image buttonImage = CreateImage(
            "BotonComenzar",
            panelRoot.transform,
            new Color(0.26f, 0.86f, 0.88f, 1f),
            new Vector2(0f, -105f),
            new Vector2(ButtonSize, ButtonSize),
            circle);

        buttonRect = buttonImage.rectTransform;
        buttonHitbox = buttonImage.gameObject;

        SphereCollider collider = buttonHitbox.AddComponent<SphereCollider>();
        collider.radius = ButtonSize * 0.5f;
        collider.isTrigger = false;

        CreateImage(
            "AnilloFondo",
            panelRoot.transform,
            new Color(1f, 1f, 1f, 0.18f),
            new Vector2(0f, -105f),
            new Vector2(RingSize, RingSize),
            ring);

        Image ringImage = CreateImage(
            "AnilloProgreso",
            panelRoot.transform,
            new Color(0.45f, 1f, 0.95f, 1f),
            new Vector2(0f, -105f),
            new Vector2(RingSize, RingSize),
            ring);
        ringImage.type = Image.Type.Filled;
        ringImage.fillMethod = Image.FillMethod.Radial360;
        ringImage.fillOrigin = (int)Image.Origin360.Top;
        ringImage.fillClockwise = true;
        ringImage.fillAmount = 0f;
        progressRing = ringImage;

        CreateText(
            "Etiqueta",
            panelRoot.transform,
            "Comenzar",
            30f,
            Color.white,
            new Vector2(0f, -235f),
            new Vector2(500f, 40f),
            FontStyles.Bold);

        CreateText(
            "Ayuda",
            panelRoot.transform,
            "Si necesitás ayuda, pedísela a tu acompañante.",
            20f,
            new Color(0.78f, 0.86f, 0.90f, 0.85f),
            new Vector2(0f, -276f),
            new Vector2(720f, 30f),
            FontStyles.Normal);
    }

    static void CreateBackground(Transform parent)
    {
        GameObject go = new GameObject(
            "Fondo",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = go.GetComponent<Image>();
        // Fondo opaco para tapar el skybox hasta que termine la bienvenida.
        image.color = new Color(0.03f, 0.07f, 0.11f, 1f);
        image.raycastTarget = false;
    }

    static Image CreateImage(
        string name,
        Transform parent,
        Color color,
        Vector2 anchoredPosition,
        Vector2 size,
        Sprite sprite = null)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string text,
        float fontSize,
        Color color,
        Vector2 anchoredPosition,
        Vector2 size,
        FontStyles style)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    static Sprite CreateCircleSprite(int size, bool ring)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float radius = center;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy) / radius;

                float alpha;
                if (ring)
                {
                    const float inner = 0.82f;
                    const float outer = 0.98f;
                    const float softness = 0.03f;
                    alpha = Mathf.Clamp01((outer - distance) / softness) *
                            Mathf.Clamp01((distance - inner) / softness);
                }
                else
                {
                    alpha = Mathf.Clamp01((1f - distance) / 0.02f);
                }

                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f);
    }
}
