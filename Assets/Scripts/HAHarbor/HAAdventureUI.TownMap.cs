using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Page = HAAdventureFlow.Page;

public sealed partial class HAAdventureUI
{
    private static readonly Color PinRed = new Color32(236, 86, 50, 255);
    private static readonly Color PinPurple = new Color32(118, 79, 200, 255);
    private static readonly Color PinGreen = new Color32(55, 151, 104, 255);

    private Move mapPlayer;
    private TreasurePuzzleController mapPuzzle;
    private TownMapView miniMap, expandedMap;
    private HarborMinimap minimapHud;
    private Texture2D townMapTexture;
    private Sprite mapCircle, mapArrow;
    private readonly List<TownMarker> townMarkers = new();
    private readonly Dictionary<EnemyHealth, TownMarker> townEnemies = new();
    private readonly Text[] townChecklist = new Text[4];
    private readonly Image[] townChecks = new Image[4];
    private TownMarker playerMarker, keyMarker, chestMarker;
    private bool chestUnlockedOnMap;

    private sealed class TownMarker
    {
        public readonly Transform Target;
        public readonly RectTransform Small;
        public readonly RectTransform Large;

        public TownMarker(Transform target, RectTransform small, RectTransform large)
        {
            Target = target;
            Small = small;
            Large = large;
        }

        public void SetVisible(bool visible)
        {
            Small.gameObject.SetActive(visible);
            Large.gameObject.SetActive(visible);
        }
    }

    private sealed class TownMapView
    {
        public readonly RawImage Art;
        public Vector2 Size => Art.rectTransform.rect.size;

        public TownMapView(RawImage art)
        {
            Art = art;
        }

        public void Place(RectTransform pin, Vector2 uv)
        {
            var window = Art.uvRect;
            pin.anchoredPosition = new Vector2(
                (uv.x - window.xMin) / window.width * Size.x,
                ((uv.y - window.yMin) / window.height - 1) * Size.y);
        }
    }

    internal void InitializeTownMap(Move player, TreasurePuzzleController puzzle, Transform chest, Transform key)
    {
        mapPlayer = player;
        mapPuzzle = puzzle;
        townMapTexture = Resources.Load<Texture2D>("HAHarbor/TownMinimap");
        mapCircle = MakeMapSprite(false);
        mapArrow = MakeMapSprite(true);
        miniMap = BuildMinimap();
        expandedMap = BuildExpandedTownMap();

        AddTownMarker("Gate Pin", puzzle.Gate, PinGreen, "G");
        chestMarker = AddTownMarker("Chest Pin", chest, MapLockedIcon, "R");
        keyMarker = AddTownMarker("Key Pin", key, Gold, "K");
        foreach (var gem in puzzle.GetComponentsInChildren<PuzzleGem>())
            AddTownMarker("Gem " + gem.gemNumber, gem.transform, PinPurple, gem.gemNumber.ToString());
        playerMarker = new TownMarker(player.transform, minimapHud.playerPin,
            CreateMapMarker("Player Pin", expandedMap.Art.transform, PinRed, null, 35));
        townMarkers.Add(playerMarker);

        EnemyHealth.Enabled += AddTownEnemy;
        EnemyHealth.Disabled += RemoveTownEnemy;
        foreach (var enemy in enemyBars.Keys) AddTownEnemy(enemy);
    }

    private TownMapView BuildMinimap()
    {
        var prefab = Resources.Load<HarborMinimap>("HAHarbor/Minimap/HarborMinimap");
        minimapHud = Instantiate(prefab, P(Page.Playing), false);
        minimapHud.enemyTemplate.gameObject.SetActive(false);
        minimapHud.openMap.onClick.AddListener(() =>
        {
            HarborAudio.PlayClick(minimapHud.openMap.gameObject);
            flow.ToggleTownMap();
        });
        return new TownMapView(minimapHud.geography);
    }

    private TownMapView BuildExpandedTownMap()
    {
        var page = P(Page.LocalMap);
        var shade = Stretch("Town Map Shade", page).gameObject.AddComponent<Image>();
        shade.color = new Color(.06f, .08f, .08f, .35f);
        shade.raycastTarget = true;
        var frame = Panel("Town Map Frame", page, 156, 84, 1128, 858, Ink);
        var card = Panel("Town Map Card", frame.transform, 5, 5, 1118, 848, Cream).transform;
        var header = IslandPill("Town Map Header", page, 490, 56, 460, 70, Cream);
        Label("Title", header.transform, "BẢN ĐỒ · TÀN TÍCH", 0, 0, 454, 64, 30, Ink);

        var close = IslandPill("CloseTownMap", card, 1035, 14, 64, 62, Cream);
        Label("Close Icon", close.transform, "×", 0, -2, 58, 56, 37, Ink);
        focus[Page.LocalMap] = Bind(close, flow.ToggleTownMap);

        var mapFrame = Panel("Map Image Frame", card, 45, 78, 453, 715, Ink);
        var view = CreateTownView(mapFrame.transform, 4, 4, 445, 707);

        Label("Objectives Heading", card, "Mục tiêu", 548, 104, 472, 44, 29, Ink, TextAnchor.MiddleLeft);
        string[] objectives = { "Đánh bại toàn bộ quái", "Nhặt chìa khóa từ quái cuối", "Thắp 3 viên ngọc để mở cổng", "Mở rương kho báu sau cổng" };
        for (int i = 0; i < objectives.Length; i++)
        {
            int y = 153 + i * 48;
            var background = Panel("Objective Box " + i, card, 549, y, 32, 32, Ink);
            townChecks[i] = Panel("Objective Mark", background.transform, 3, 3, 26, 26, Color.white);
            townChecklist[i] = Label("Objective Status", townChecks[i].transform, "", 0, 0, 26, 26, 17, Color.white);
            Label("Objective Text " + i, card, objectives[i], 596, y - 3, 457, 38, 22, Ink, TextAnchor.MiddleLeft);
        }
        Panel("Divider", card, 548, 358, 493, 2, Gold);
        Label("Legend Heading", card, "Chú thích", 548, 386, 472, 44, 29, Ink, TextAnchor.MiddleLeft);
        AddLegend(card, 549, 454, PinRed, null, "Bạn");
        AddLegend(card, 802, 454, Gold, "K", "Chìa khóa");
        AddLegend(card, 549, 510, Gold, "R", "Rương");
        AddLegend(card, 802, 510, PinGreen, "G", "Cổng thành");
        AddLegend(card, 549, 566, PinPurple, "1", "Cột đá quý");
        AddLegend(card, 802, 566, PinRed, "!", "Quái");
        Label("Controls", card, "M hoặc Esc   ·   Đóng bản đồ", 548, 728, 493, 42, 21, Ink, TextAnchor.MiddleLeft);
        return view;
    }

    private TownMapView CreateTownView(Transform parent, float x, float y, float width, float height)
    {
        var art = Rect("Town Geography", parent, x, y, width, height).gameObject.AddComponent<RawImage>();
        art.texture = townMapTexture;
        art.raycastTarget = false;
        return new TownMapView(art);
    }

    private void AddLegend(Transform parent, float x, float y, Color color, string sign, string caption)
    {
        var marker = CreateMapMarker("Legend " + caption, parent, color, sign, 30);
        marker.anchoredPosition = new Vector2(x + 15, -y - 15);
        Label("Caption " + caption, parent, caption, x + 41, y, 190, 32, 21, Ink, TextAnchor.MiddleLeft);
    }

    private TownMarker AddTownMarker(string name, Transform target, Color color, string sign)
    {
        var marker = CreateTownMarker(name, target, color, sign);
        townMarkers.Add(marker);
        return marker;
    }

    private TownMarker CreateTownMarker(string name, Transform target, Color color, string sign)
    {
        return new TownMarker(target,
            CreateMapMarker(name, miniMap.Art.transform, color, sign, sign == null ? 23 : 16),
            CreateMapMarker(name, expandedMap.Art.transform, color, sign, sign == null ? 35 : 25));
    }

    private RectTransform CreateMapMarker(string name, Transform parent, Color color, string sign, int size)
    {
        var image = Circle(name, parent, 0, 0, size, Ink);
        image.rectTransform.pivot = new Vector2(.5f, .5f);
        if (sign == null)
        {
            image.sprite = mapArrow;
            image.color = Color.white;
        }
        else
        {
            Circle("Color", image.transform, 2, 2, size - 4, color);
            var ink = color == Gold ? Ink : Color.white;
            Label("Symbol", image.transform, sign, 0, 0, size, size, Mathf.RoundToInt(size * .58f), ink);
        }
        return image.rectTransform;
    }

    private void AddTownEnemy(EnemyHealth enemy)
    {
        if (enemy.gameObject.scene != gameObject.scene || townEnemies.ContainsKey(enemy)) return;
        var pin = Instantiate(minimapHud.enemyTemplate, miniMap.Art.transform, false);
        pin.name = "Enemy Pin";
        pin.gameObject.SetActive(true);
        townEnemies.Add(enemy, new TownMarker(enemy.transform, pin,
            CreateMapMarker("Enemy Pin", expandedMap.Art.transform, PinRed, "!", 25)));
        playerMarker.Small.SetAsLastSibling();
        playerMarker.Large.SetAsLastSibling();
    }

    private void RemoveTownEnemy(EnemyHealth enemy)
    {
        if (!townEnemies.TryGetValue(enemy, out var marker)) return;
        townEnemies.Remove(enemy);
        marker.SetVisible(false);
        Destroy(marker.Small.gameObject);
        Destroy(marker.Large.gameObject);
    }

    private void UpdateTownChecklist()
    {
        bool gate = mapPuzzle.IsSolved;
        bool key = flow.HasTreasureKey;
        bool enemiesCleared = flow.EnemiesCleared;
        SetTownStep(0, enemiesCleared, !enemiesCleared);
        SetTownStep(1, key, enemiesCleared && !key);
        SetTownStep(2, gate, key && !gate);
        SetTownStep(3, flow.HasOpenedChest, gate && !flow.HasOpenedChest);
    }

    private void SetTownStep(int index, bool complete, bool active)
    {
        townChecks[index].color = complete ? PinGreen : active ? Gold : Color.white;
        townChecklist[index].text = complete ? "✓" : active ? "•" : "";
        townChecklist[index].color = complete ? Color.white : Ink;
    }

    private void UpdateTownMap()
    {
        if (miniMap == null || (flow.Current != Page.Playing && flow.Current != Page.LocalMap)) return;

        var playerUv = TownPosition(mapPlayer.transform.position);
        var texture = miniMap.Art.texture;
        var size = miniMap.Size;
        if (texture == null || size.x <= 0 || size.y <= 0) return;
        float zoomWidth = Mathf.Clamp(minimapHud.zoomWidth, .1f, 1f);
        float zoomHeight = Mathf.Min(1f, zoomWidth * texture.width / texture.height * size.y / size.x);
        miniMap.Art.uvRect = new Rect(Mathf.Clamp(playerUv.x - zoomWidth / 2, 0, 1 - zoomWidth),
            Mathf.Clamp(playerUv.y - zoomHeight / 2, 0, 1 - zoomHeight), zoomWidth, zoomHeight);
        foreach (var marker in townMarkers) MoveTownMarker(marker);
        foreach (var marker in townEnemies.Values) MoveTownMarker(marker);
        keyMarker.SetVisible(keyMarker.Target.gameObject.activeSelf);
        bool canOpenChest = flow.HasTreasureKey && mapPuzzle.IsSolved;
        if (chestUnlockedOnMap != canOpenChest)
        {
            chestUnlockedOnMap = canOpenChest;
            Color stateColor = chestUnlockedOnMap ? Gold : MapLockedIcon;
            chestMarker.Small.Find("Color").GetComponent<Image>().color = stateColor;
            chestMarker.Large.Find("Color").GetComponent<Image>().color = stateColor;
            Color textColor = chestUnlockedOnMap ? Ink : Color.white;
            chestMarker.Small.Find("Symbol").GetComponent<Text>().color = textColor;
            chestMarker.Large.Find("Symbol").GetComponent<Text>().color = textColor;
        }

        Transform model = mapPlayer.characterModel;
        float heading = model != null ? model.eulerAngles.y - mapPlayer.modelYawOffset : mapPlayer.transform.eulerAngles.y;
        playerMarker.Small.localRotation = playerMarker.Large.localRotation = Quaternion.Euler(0, 0, -heading);
    }

    private void MoveTownMarker(TownMarker marker)
    {
        var uv = TownPosition(marker.Target.position);
        miniMap.Place(marker.Small, uv);
        expandedMap.Place(marker.Large, uv);
    }

    private static Vector2 TownPosition(Vector3 world)
    {
        // Match the drawing's southern dock, gem courtyard, and northern treasury gate to the scene.
        float longitude = Mathf.Clamp(.64f + (world.x - 1f) * .0058f, .025f, .975f);
        float latitude = world.z <= 89f
            ? Mathf.Lerp(.045f, .661f, Mathf.InverseLerp(-160f, 89f, world.z))
            : world.z <= 117f
                ? Mathf.Lerp(.661f, .795f, Mathf.InverseLerp(89f, 117f, world.z))
                : Mathf.Lerp(.795f, .974f, Mathf.InverseLerp(117f, 150f, world.z));
        return new Vector2(longitude, latitude);
    }

    private Image Circle(string name, Transform parent, float x, float y, float size, Color color)
    {
        var image = Rect(name, parent, x, y, size, size).gameObject.AddComponent<Image>();
        image.sprite = mapCircle;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Sprite MakeMapSprite(bool arrow)
    {
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var point = new Vector2((2f * x + 1) / size - 1, (2f * y + 1) / size - 1);
            var color = arrow
                ? (InsideArrow(point / .76f) ? PinRed : InsideArrow(point) ? Ink : Color.clear)
                : new Color(1, 1, 1, Mathf.Clamp01((1 - point.magnitude) * size / 2));
            texture.SetPixel(x, y, color);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
    }

    private static bool InsideArrow(Vector2 point)
    {
        float x = Mathf.Abs(point.x);
        return point.y <= .93f && point.y >= -.26f - .74f * x && x <= (.93f - point.y) * .43f;
    }

    private void TearDownTownMap()
    {
        EnemyHealth.Enabled -= AddTownEnemy;
        EnemyHealth.Disabled -= RemoveTownEnemy;
        if (mapCircle != null)
        {
            Destroy(mapCircle.texture);
            Destroy(mapCircle);
        }
        if (mapArrow != null)
        {
            Destroy(mapArrow.texture);
            Destroy(mapArrow);
        }
    }
}
