using UnityEngine;
using UnityEngine.UI; // Agregado para controlar la UI del puntero

public class VRSelector : MonoBehaviour
{
    [Header("Entorno Inicial")]
    public Material skyboxInicio;

    [Header("Entorno 1: Playa")]
    public Material skyboxPlaya;
    public AudioClip audioPlaya;

    [Header("Entorno 2: Costa / Bosque")]
    public Material skyboxBosque;
    public AudioClip audioBosque;

    [Header("Entorno 3: Cielo Estrellado")]
    public Material skyboxEstrellado;
    public AudioClip audioEstrellado;

    [Header("Elementos UI a Ocultar")]
    public GameObject botonPlaya;
    public GameObject botonCosta;
    public GameObject botonEstrellado;
    public GameObject textoInstrucciones;

    [Header("Componentes VR")]
    public AudioSource audioSource;
    public Camera mainCamera;

    [Header("Eventos de usuario")]
    [SerializeField] private UserEventLogger eventLogger;

    [Header("Puntero / Feedback Visual")]
    public Image punteroCarga; // Arrastra aquí la Image del puntero (ponle Image Type: Filled)
    public float rayDistance = 20f; // Distancia máxima de detección

    [Header("Volver al Menú")]
    [Tooltip("Esfera que devuelve al menú. Si queda vacía, se crea automáticamente al iniciar.")]
    public GameObject botonMenu;

    private const string MenuButtonName = "BotonMenu";
    private const float MenuButtonDistanceBelowRow = 1.2f;
    private const float MenuButtonScale = 0.9f;
    // Apunta arriba de la fila para no arrancar seleccionando Costa.
    private const float MenuLookHeight = 0.8f;

    public Vector3 MenuLookPoint
    {
        get { return GetMenuCenter() + Vector3.up * MenuLookHeight; }
    }

    private float timer = 0f;
    private float timeToSelect = 2f;
    private GameObject currentTarget;
    private bool enEscenario;
    private bool bienvenidaActiva;

    void Awake()
    {
        // El rig debe arrancar mirando el centro de las esferas de selección.
        GyroVR gyro = GetComponent<GyroVR>();
        if (gyro != null)
        {
            gyro.SetLookTarget(MenuLookPoint);
        }
    }

    void Start()
    {
        if (eventLogger == null)
        {
            eventLogger = FindAnyObjectByType<UserEventLogger>();
        }

        if (skyboxInicio != null)
        {
            RenderSettings.skybox = skyboxInicio;
            DynamicGI.UpdateEnvironment();
        }

        if (punteroCarga != null)
        {
            punteroCarga.fillAmount = 0f;
        }

        CreateMenuButtonIfNeeded();
    }

    public void OcultarMenuParaBienvenida()
    {
        bienvenidaActiva = true;
        enEscenario = false;

        if (botonPlaya != null) botonPlaya.SetActive(false);
        if (botonCosta != null) botonCosta.SetActive(false);
        if (botonEstrellado != null) botonEstrellado.SetActive(false);
        if (textoInstrucciones != null) textoInstrucciones.SetActive(false);
        if (punteroCarga != null) punteroCarga.gameObject.SetActive(false);
        if (botonMenu != null) botonMenu.SetActive(false);

        ResetTimer();
    }

    public void MostrarMenu()
    {
        bienvenidaActiva = false;
        enEscenario = false;

        if (botonPlaya != null) botonPlaya.SetActive(true);
        if (botonCosta != null) botonCosta.SetActive(true);
        if (botonEstrellado != null) botonEstrellado.SetActive(true);
        if (textoInstrucciones != null) textoInstrucciones.SetActive(true);
        if (punteroCarga != null) punteroCarga.gameObject.SetActive(true);
        if (botonMenu != null) botonMenu.SetActive(false);

        ResetTimer();

        eventLogger?.LogEvent("menu_mostrado");
    }

    void Update()
    {
        if (mainCamera == null) return;
        if (bienvenidaActiva) return;

#if DEVELOPMENT_BUILD
        RunDebugSelfTest();
#endif

        Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);
        RaycastHit hit;
        bool hasHit = Physics.Raycast(ray, out hit, rayDistance);

#if DEVELOPMENT_BUILD
        if (Time.frameCount % 30 == 0)
        {
            Debug.Log($"[VRDBG] ray={(hasHit ? hit.transform.name : "none")} timer={timer:F2} scenario={enEscenario}");
        }
#endif

        if (hasHit)
        {
            // Verificamos si lo que miramos es alguno de los botones interactivos
            if (EsBotonValido(hit.transform.name))
            {
                if (currentTarget == hit.transform.gameObject)
                {
                    timer += Time.deltaTime;

                    // Actualiza la barra/círculo de carga visual (de 0 a 1)
                    if (punteroCarga != null)
                    {
                        punteroCarga.fillAmount = timer / timeToSelect;
                    }

                    if (timer >= timeToSelect)
                    {
                        eventLogger?.LogEvent("mirada_seleccion", hit.transform.name, timer);

                        if (hit.transform.name == MenuButtonName)
                        {
                            VolverAlMenu();
                        }
                        else
                        {
                            ActivarOpcion(hit.transform.name);
                        }

                        ResetTimer();
                    }
                }
                else
                {
                    // Cambió de objetivo: cierra el anterior
                    if (currentTarget != null && timer > 0f)
                    {
                        eventLogger?.LogEvent("mirada_fin", currentTarget.name, timer);
                    }

                    currentTarget = hit.transform.gameObject;
                    timer = 0f;
                    eventLogger?.LogEvent("mirada_inicio", currentTarget.name);
                }
            }
            else
            {
                // Mirando algo que no es botón válido: cierra el anterior
                if (currentTarget != null && timer > 0f)
                {
                    eventLogger?.LogEvent("mirada_fin", currentTarget.name, timer);
                }
                ResetTimer();
            }
        }
        else
        {
            // No hay raycasteo: cierra el anterior si lo había
            if (currentTarget != null && timer > 0f)
            {
                eventLogger?.LogEvent("mirada_fin", currentTarget.name, timer);
            }
            ResetTimer();
        }
    }

#if DEVELOPMENT_BUILD
    private float debugElapsed;
    private int debugStage;

    void RunDebugSelfTest()
    {
        debugElapsed += Time.deltaTime;

        if (debugStage == 0 && debugElapsed > 6f)
        {
            debugStage = 1;

            if (!enEscenario)
            {
                Debug.Log("[VRDBG] Self-test: gaze did not select, forcing Costa");
                ActivarOpcion("BotonCosta");
            }
            else
            {
                Debug.Log("[VRDBG] Self-test: gaze selected a scenario");
            }
        }
        else if (debugStage == 1 && debugElapsed > 11f)
        {
            debugStage = 2;
            Debug.Log("[VRDBG] Self-test: returning to menu");
            VolverAlMenu();
        }
    }
#endif

    bool EsBotonValido(string nombre)
    {
        return nombre == "BotonPlaya" || nombre == "BotonCosta" || nombre == "BotonBosque" || nombre == "BotonEstrellas" || nombre == "BotonEstrellado" || nombre == MenuButtonName;
    }

    void ResetTimer()
    {
        currentTarget = null;
        timer = 0f;
        if (punteroCarga != null)
        {
            punteroCarga.fillAmount = 0f;
        }
    }

    void ActivarOpcion(string nombreOpcion)
    {
        Debug.Log($"[VRDBG] ActivarOpcion {nombreOpcion}");
        eventLogger?.LogEvent("escenario_seleccionado", nombreOpcion);
        enEscenario = true;

        if (nombreOpcion == "BotonPlaya")
        {
            CambiarEntorno(skyboxPlaya, audioPlaya);
        }
        else if (nombreOpcion == "BotonCosta" || nombreOpcion == "BotonBosque")
        {
            CambiarEntorno(skyboxBosque, audioBosque);
        }
        else if (nombreOpcion == "BotonEstrellas" || nombreOpcion == "BotonEstrellado")
        {
            CambiarEntorno(skyboxEstrellado, audioEstrellado);
        }

        OcultarInterfaz();

        if (botonMenu != null)
        {
            botonMenu.SetActive(true);
        }

        DynamicGI.UpdateEnvironment();
    }

    void CambiarEntorno(Material nuevoSkybox, AudioClip nuevoAudio)
    {
        if (nuevoSkybox != null)
        {
            RenderSettings.skybox = nuevoSkybox;
        }

        if (audioSource != null && nuevoAudio != null)
        {
            if (audioSource.clip != nuevoAudio || !audioSource.isPlaying)
            {
                audioSource.clip = nuevoAudio;
                audioSource.Play();
            }
        }
    }

    void OcultarInterfaz()
    {
        if (botonPlaya != null) botonPlaya.SetActive(false);
        if (botonCosta != null) botonCosta.SetActive(false);
        if (botonEstrellado != null) botonEstrellado.SetActive(false);
        if (textoInstrucciones != null) textoInstrucciones.SetActive(false);
        if (punteroCarga != null) punteroCarga.gameObject.SetActive(false); // Oculta la mira al entrar al entorno
    }

    public void VolverAlMenu()
    {
        Debug.Log("[VRDBG] VolverAlMenu");
        eventLogger?.LogEvent("menu_regreso");
        enEscenario = false;

        if (skyboxInicio != null)
        {
            RenderSettings.skybox = skyboxInicio;
            DynamicGI.UpdateEnvironment();
        }

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        if (botonPlaya != null) botonPlaya.SetActive(true);
        if (botonCosta != null) botonCosta.SetActive(true);
        if (botonEstrellado != null) botonEstrellado.SetActive(true);
        if (textoInstrucciones != null) textoInstrucciones.SetActive(true);
        if (punteroCarga != null) punteroCarga.gameObject.SetActive(true);

        if (botonMenu != null)
        {
            botonMenu.SetActive(false);
        }

        ResetTimer();

        GyroVR gyro = GetComponent<GyroVR>();
        if (gyro != null)
        {
            gyro.Recenter();
        }
    }

    Vector3 GetMenuCenter()
    {
        Vector3 sum = Vector3.zero;
        int count = 0;

        if (botonPlaya != null) { sum += botonPlaya.transform.position; count++; }
        if (botonCosta != null) { sum += botonCosta.transform.position; count++; }
        if (botonEstrellado != null) { sum += botonEstrellado.transform.position; count++; }

        return count > 0 ? sum / count : transform.position + transform.forward * 7.5f;
    }

    void CreateMenuButtonIfNeeded()
    {
        if (botonMenu == null)
        {
            botonMenu = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            botonMenu.name = MenuButtonName;

            Vector3 center = GetMenuCenter();
            botonMenu.transform.position = new Vector3(center.x, center.y - MenuButtonDistanceBelowRow, center.z);
            botonMenu.transform.localScale = Vector3.one * MenuButtonScale;

            Renderer renderer = botonMenu.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Standard");
                if (shader != null)
                {
                    Material material = new Material(shader);
                    Color color = new Color(1f, 0.45f, 0.05f, 1f);
                    material.color = color;
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", color * 0.6f);
                    renderer.material = material;
                }
            }
        }

        botonMenu.SetActive(false);
    }
}
