using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public sealed class HAAdventureFlow : MonoBehaviour
{
    public const string ScenePath = "Assets/PirateIslandRebuilt/HAScenes.unity";
    public enum Page { Opening, Menu, Map, Region, Playing, Pause, Settings, Victory, Defeat, LocalMap }
    public Page Current { get; private set; }
    private static Page nextEntry;
    private Move motor;
    private PlayerHealth health;
    private TreasurePuzzleController puzzle;
    private PlayerGemInteractor interactor;
    private Behaviour[] controls;
    private bool[] originallyEnabled;
    private GameObject chest;
    private GameObject key;
    private bool hasKey;
    private bool keyDropped;
    private readonly HashSet<EnemyHealth> remainingEnemies = new HashSet<EnemyHealth>();
    internal bool EnemiesCleared => keyDropped;
    internal bool HasTreasureKey => hasKey;
    internal bool HasOpenedChest { get; private set; }
    private HAAdventureUI ui;
    private HarborAudio audioController;
    private HarborCameraOrbit cameraOrbit;
    private Page settingsReturn;
    private bool reloading;
    private bool ownsClock;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        nextEntry = Page.Opening;
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AttachCurrentScene()
    {
        Attach(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static T InScene<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var item = root.GetComponentInChildren<T>();
            if (item != null) return item;
        }
        return null;
    }

    private static void Attach(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != ScenePath || InScene<HAAdventureFlow>(scene) != null) return;
        var root = new GameObject("HAScenes · The Last Treasure");
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<HAAdventureFlow>().Initialize(scene);
    }

    private void Initialize(Scene scene)
    {
        motor = InScene<Move>(scene);
        puzzle = InScene<TreasurePuzzleController>(scene);
        if (motor == null || puzzle == null)
        {
            Debug.LogError("HAScenes cần Player có Move và TreasurePuzzleController.", this);
            enabled = false;
            return;
        }
        if (!motor.TryGetComponent(out health)) health = motor.gameObject.AddComponent<PlayerHealth>();
        if (motor.CompareTag("Untagged")) motor.tag = "Player";
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var camera in root.GetComponentsInChildren<CinemachineCamera>())
            {
                if (cameraOrbit != null || camera.Follow != motor.transform ||
                    !camera.TryGetComponent<CinemachineThirdPersonFollow>(out var body)) continue;

                cameraOrbit = gameObject.AddComponent<HarborCameraOrbit>();
                cameraOrbit.Initialize(motor, camera, body);
            }
        }
        interactor = motor.GetComponent<PlayerGemInteractor>();
        controls = new Behaviour[] { motor, interactor, motor.GetComponent<PlayerAttack>() };
        originallyEnabled = new bool[controls.Length];
        for (int i = 0; i < controls.Length; i++)
            originallyEnabled[i] = controls[i] != null && controls[i].enabled;
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("UI Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform);
        }
        var gate = puzzle.Gate;
        var spot = GroundAt(gate.position + gate.forward * 7f);
        chest = Instantiate(Resources.Load<GameObject>("HAHarbor/TreasureChest"), spot, motor.transform.rotation, transform);
        chest.name = "Rương kho báu";
        key = CreateKey(Vector3.zero);
        key.SetActive(false);
        ui = gameObject.AddComponent<HAAdventureUI>();
        ui.Initialize(this);
        ui.InitializeTownMap(motor, puzzle, chest.transform, key.transform);
        PlaceHarborPotions(scene);
        PrepareEncounter(scene);
        AudioListener.volume = Muted ? 0f : 1f;
        audioController = gameObject.AddComponent<HarborAudio>();
        audioController.Initialize(this, motor.transform);
        ownsClock = true;
        // TLT: quay về từ map khác -> mở thẳng bản đồ hành trình chung.
        if (TLT_MapHub.OpenMapOnHubLoad)
        {
            TLT_MapHub.OpenMapOnHubLoad = false;
            nextEntry = Page.Map;
        }
        Show(nextEntry);
        nextEntry = Page.Opening;
    }

    private static void PlaceHarborPotions(Scene scene)
    {
        var bottle = InScene<BottleCollect>(scene);
        if (bottle == null) return;

        // Put the original bottle beside the wooden platforms and spread the other two along the route.
        var harborPath = new Vector3(-10f, 4.6f, -113f);
        if (NavMesh.SamplePosition(harborPath, out var foot, 5f, NavMesh.AllAreas))
            harborPath = foot.position;

        bottle.name = "Bình máu · Chân giàn gỗ";
        bottle.transform.position = PotionGroundPosition(harborPath);
        SpawnHarborPotion(bottle, "Bình máu · Đường thị trấn", new Vector3(-3f, 20f, -80f));
        SpawnHarborPotion(bottle, "Bình máu · Lối lên pháo đài", new Vector3(7f, 7f, 63f));
    }

    private static void SpawnHarborPotion(BottleCollect source, string label, Vector3 approximatePosition)
    {
        if (!NavMesh.SamplePosition(approximatePosition, out var foot, 7f, NavMesh.AllAreas)) return;

        var bottle = Instantiate(source, PotionGroundPosition(foot.position),
            source.transform.rotation, source.transform.parent);
        bottle.name = label;
    }

    private static Vector3 PotionGroundPosition(Vector3 point) => GroundAt(point) + Vector3.up * .04f;

    private void PrepareEncounter(Scene scene)
    {
        EnemyHealth.Enabled += TrackEnemy;
        EnemyHealth.Died += OnEnemyDied;

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var enemy in root.GetComponentsInChildren<EnemyHealth>())
                if (enemy.isActiveAndEnabled) TrackEnemy(enemy);

            foreach (var spawner in root.GetComponentsInChildren<EnemySpawner>())
                if (spawner.isActiveAndEnabled) spawner.ha_spawnEnemy();

            // Include encounters controlled by scene triggers before a player can finish combat.
            foreach (var trigger in root.GetComponentsInChildren<EnemySpawnTrigger>())
                if (trigger.isActiveAndEnabled && trigger.spawner != null) trigger.spawner.ha_spawnEnemy();
        }
    }

    internal bool HasEnemyWithin(Vector3 position, float radius)
    {
        float radiusSquared = radius * radius;
        foreach (var enemy in remainingEnemies)
        {
            if (enemy == null || !enemy.isActiveAndEnabled) continue;
            if ((enemy.transform.position - position).sqrMagnitude <= radiusSquared) return true;
        }
        return false;
    }

    private void TrackEnemy(EnemyHealth enemy)
    {
        if (!keyDropped && enemy.gameObject.scene == gameObject.scene && enemy.currentHealth > 0)
            remainingEnemies.Add(enemy);
    }

    private void OnEnemyDied(EnemyHealth enemy)
    {
        if (!remainingEnemies.Remove(enemy) || remainingEnemies.Count != 0 || keyDropped) return;
        keyDropped = true;
        key.transform.position = GroundAt(enemy.transform.position) + Vector3.up * 1.2f;
        key.SetActive(true);
        HarborAudio.PlayAt(HarborAudio.Cue.Key, key.transform, .55f);
    }
    private static Vector3 GroundAt(Vector3 point)
    {
        if (Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out var floor, 32f, ~0, QueryTriggerInteraction.Ignore))
            point.y = floor.point.y;
        return point;
    }

    private GameObject CreateKey(Vector3 position)
    {
        var item = new GameObject("Chìa khóa rương");
        item.transform.SetParent(transform, false);
        item.transform.position = position;
        var tint = new MaterialPropertyBlock();
        var gold = new Color(1f, .65f, .07f);
        tint.SetColor("_BaseColor", gold);
        tint.SetColor("_Color", gold);
        void Bar(Vector3 a, Vector3 b)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(item.transform, false);
            part.transform.localPosition = (a + b) * .5f;
            part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            part.transform.localScale = new Vector3(.095f, (b-a).magnitude + .03f, .095f);
            part.GetComponent<Collider>().enabled = false;
            part.GetComponent<Renderer>().SetPropertyBlock(tint);
        }
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6f, b = (i+1) * Mathf.PI / 6f;
            Bar(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * .25f,
                new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * .25f);
        }
        Bar(Vector3.down * .25f, Vector3.down * .95f);
        Bar(Vector3.down * .93f, new Vector3(.23f,-.93f,0));
        Bar(Vector3.down * .74f, new Vector3(.16f,-.74f,0));
        return item;
    }

    public bool Muted => PlayerPrefs.GetInt("HAHarbor.Muted", 0) == 1;
    public bool Completed => PlayerPrefs.GetInt("HAHarbor.Completed", 0) == 1;

    public void ToggleSound()
    {
        bool mute = !Muted;
        AudioListener.volume = mute ? 0f : 1f;
        PlayerPrefs.SetInt("HAHarbor.Muted", mute ? 1 : 0);
        PlayerPrefs.Save();
        ui.RefreshSound();
    }

    public void Settings()
    {
        settingsReturn = Current;
        Show(Page.Settings);
    }

    public void ToggleTownMap()
    {
        if (Current == Page.Playing) Show(Page.LocalMap);
        else if (Current == Page.LocalMap) Show(Page.Playing);
    }

    public void Back()
    {
        switch (Current)
        {
            case Page.Settings: Show(settingsReturn); break;
            case Page.Region: Show(Page.Map); break;
            case Page.Map: Show(Page.Menu); break;
            case Page.LocalMap:
            case Page.Pause: Show(Page.Playing); break;
            case Page.Playing: Show(Page.Pause); break;
        }
    }

    public void Show(Page page)
    {
        Current = page;
        bool playing = page == Page.Playing;
        Time.timeScale = playing ? 1f : 0f;
        puzzle.CanSelectGems = playing && hasKey;
        for (int i = 0; i < controls.Length; i++)
            if (controls[i] != null) controls[i].enabled = originallyEnabled[i] && playing;
        if (cameraOrbit != null) cameraOrbit.SetGameplayInput(playing);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ui.Display(page);
        audioController.PageChanged(page);
        if (playing) RefreshHud();
    }

    private void Update()
    {
        if (reloading) return;
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.escapeKey.wasPressedThisFrame) Back();
        else if (keyboard.mKey.wasPressedThisFrame) ToggleTownMap();
    }

    private void LateUpdate()
    {
        if (Current != Page.Playing || reloading) return;
        if (motor.transform.position.y < -4f) health.TakeDamage(health.CurrentHealth);
        if (health.CurrentHealth <= 0)
        {
            Show(Page.Defeat);
            return;
        }
        if (key.activeSelf) key.transform.Rotate(Vector3.up, 60f * Time.deltaTime);
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (NearDroppedKey())
            {
                hasKey = true;
                puzzle.CanSelectGems = true;
                HarborAudio.PlayAt(HarborAudio.Cue.Key, key.transform);
                key.SetActive(false);
            }
            else ClaimTreasure();
        }
        RefreshHud();
    }

    private bool NearDroppedKey() => key.activeSelf && Vector3.Distance(motor.transform.position, key.transform.position) <= 3f;

    private bool NearChest() => chest.activeSelf &&
        Vector3.Distance(motor.transform.position, chest.transform.position) <= 3.5f;

    private bool CanOpenTreasure() => puzzle.IsSolved && hasKey && NearChest();

    public void ClaimTreasure()
    {
        if (Current != Page.Playing || health.CurrentHealth <= 0 || !CanOpenTreasure()) return;
        var lid = chest.transform.Find("SM_Prop_Chest_Lid_01");
        if (lid != null) lid.Rotate(-80f, 0f, 0f);
        HasOpenedChest = true;
        PlayerPrefs.SetInt("HAHarbor.Completed", 1);
        PlayerPrefs.Save();
        Show(Page.Victory);
    }

    private void RefreshHud()
    {
        string objective;
        if (!keyDropped)
            objective = "Đánh bại quái  ·  Còn " + remainingEnemies.Count;
        else if (!hasKey)
            objective = NearDroppedKey() ? "Nhặt chìa khóa" :
                "Nhặt chìa khóa  ·  " + DistanceTo(key.transform) + " m";
        else if (!puzzle.IsSolved)
            objective = "Thắp ngọc " + puzzle.SequenceHint + "  ·  " + puzzle.MatchedCount + "/" + puzzle.GemCount;
        else
            objective = CanOpenTreasure() ? "Mở rương kho báu" :
                "Đến rương sau cổng  ·  " + DistanceTo(chest.transform) + " m";
        ui.Hud(health.CurrentHealth, health.MaxHealth, objective);

        string action = null;
        if (NearDroppedKey())
            action = "Thu thập";
        else if (CanOpenTreasure())
            action = "Mở rương";
        else if (puzzle.CanSelectGems && !puzzle.IsSolved && interactor != null &&
                 interactor.isActiveAndEnabled && interactor.FindNearbyGem() != null)
            action = "Kích hoạt";

        ui.ShowInteractionPrompt(action);
    }

    private int DistanceTo(Transform target)
    {
        return Mathf.RoundToInt(Vector3.Distance(target.position, motor.transform.position));
    }

    public void Replay(Page destination)
    {
        if (reloading) return;
        reloading = true;
        nextEntry = destination;
#if UNITY_EDITOR
        if (SceneUtility.GetBuildIndexByScenePath(ScenePath) < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        EnemyHealth.Enabled -= TrackEnemy;
        EnemyHealth.Died -= OnEnemyDied;
        if (ownsClock) Time.timeScale = 1f;
    }
}
