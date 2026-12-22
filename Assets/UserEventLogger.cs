using UnityEngine;
using System.IO;
using System.Text;

public class UserEventLogger : MonoBehaviour
{
    [Header("Archivo de eventos de usuario")]
    [Tooltip("Nombre del CSV que se guarda en el celular")]
    public string fileName = "eventos_usuario.csv";

    [Header("Subida a Google Drive")]
    [SerializeField] private DriveUploader driveUploader;

    private string filePath;
    private StringBuilder logBuffer = new StringBuilder();
    private bool initialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (UnityEngine.Object.FindAnyObjectByType<UserEventLogger>() != null)
        {
            return;
        }

        GameObject controller = new GameObject("UserEventLogger");
        controller.AddComponent<DriveUploader>();
        controller.AddComponent<UserEventLogger>();
    }

    void Awake()
    {
        filePath = Path.Combine(Application.persistentDataPath, fileName);
        logBuffer.AppendLine("Timestamp_s,Evento,Objeto,Duracion_s,Notas");

        if (File.Exists(filePath))
        {
            try { File.Delete(filePath); } catch { }
        }

        if (driveUploader == null)
        {
            driveUploader = GetComponent<DriveUploader>();
            if (driveUploader == null)
            {
                driveUploader = gameObject.AddComponent<DriveUploader>();
            }
        }

        initialized = true;
        LogEvent("sesion_inicio");

        string infoDispositivo = $"Modelo: {SystemInfo.deviceModel} | SO: {SystemInfo.operatingSystem} | ID: {SystemInfo.deviceUniqueIdentifier}";
        LogEvent("dispositivo_info", "", 0f, infoDispositivo);
    }

    public void LogEvent(string evento, string objeto = "", float duracion = 0f, string notas = "")
    {
        if (!initialized) return;

        float timestamp = Time.timeSinceLevelLoad;
        logBuffer.AppendLine($"{timestamp:F2},{evento},{objeto},{duracion:F2},{notas}");

        Debug.Log($"[USER_EVENT] {evento} | {objeto} | {duracion:F2}s");
    }

    void SaveLogToDisk()
    {
        if (logBuffer.Length > 0)
        {
            try
            {
                File.WriteAllText(filePath, logBuffer.ToString());
                Debug.Log($"[USER_EVENT] Guardado en: {filePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[USER_EVENT] Error guardando: {e.Message}");
            }
        }
    }

    void OnApplicationQuit()
    {
        LogEvent("sesion_fin");
        SaveLogToDisk();
        TriggerUpload();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            LogEvent("sesion_fin");
            SaveLogToDisk();
            TriggerUpload();
        }
    }

    public void TriggerUpload()
    {
        if (driveUploader != null && File.Exists(filePath))
        {
            string driveName = $"EventosUsuario_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv";
            driveUploader.UploadCSV(filePath, driveName);
        }
    }

    public string GetFilePath()
    {
        return filePath;
    }
}
