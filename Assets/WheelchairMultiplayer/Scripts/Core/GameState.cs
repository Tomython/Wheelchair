using System.IO;
using Unity.Netcode;
using UnityEngine;

public class GameState : NetworkBehaviour
{
    public static GameState I { get; private set; }

    public NetworkList<int> SolvedAutomatons = new NetworkList<int>();
    public event System.Action<int> AutomatSolved;

    string SavePath => Path.Combine(Application.persistentDataPath, "progress.json");

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
    }

    public static bool HasSave()
    {
        return File.Exists(Path.Combine(Application.persistentDataPath, "progress.json"));
    }

    public static void DeleteSave()
    {
        string path = Path.Combine(Application.persistentDataPath, "progress.json");
        if (File.Exists(path)) File.Delete(path);
    }

    public override void OnNetworkSpawn()
    {
        SolvedAutomatons.OnListChanged += OnListChanged;

        if (IsServer)
            LoadProgress();

        foreach (var id in SolvedAutomatons)
            AutomatSolved?.Invoke(id);
    }

    public override void OnNetworkDespawn()
    {
        SolvedAutomatons.OnListChanged -= OnListChanged;
    }

    public void ServerMarkSolved(int automatonId)
    {
        if (!IsServer) return;
        if (SolvedAutomatons.Contains(automatonId)) return;
        SolvedAutomatons.Add(automatonId);
        SaveProgress();
    }

    public bool IsSolved(int automatonId) => SolvedAutomatons.Contains(automatonId);

    void OnListChanged(NetworkListEvent<int> ev)
    {
        if (ev.Type == NetworkListEvent<int>.EventType.Add)
            AutomatSolved?.Invoke(ev.Value);
    }

    [System.Serializable]
    class SaveData { public int[] solvedIds; }

    void SaveProgress()
    {
        var data = new SaveData { solvedIds = new int[SolvedAutomatons.Count] };
        for (int i = 0; i < SolvedAutomatons.Count; i++)
        {
            data.solvedIds[i] = SolvedAutomatons[i];
        }
        File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
    }

    void LoadProgress()
    {
        if (!File.Exists(SavePath)) return;

        try
        {
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            if (data?.solvedIds == null) return;

            foreach (var id in data.solvedIds)
                if (!SolvedAutomatons.Contains(id))
                    SolvedAutomatons.Add(id);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Не удалось загрузить сохранение: {e.Message}");
        }
    }
} 