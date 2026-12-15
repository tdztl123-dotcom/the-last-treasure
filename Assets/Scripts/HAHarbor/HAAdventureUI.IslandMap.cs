using UnityEngine;
using UnityEngine.UI;
using Page = HAAdventureFlow.Page;

public sealed partial class HAAdventureUI
{
    private static readonly Color MapLocked = new Color32(174, 183, 187, 255);
    private static readonly Color MapLockedIcon = new Color32(92, 104, 109, 255);
    private static readonly Color MapOpenIcon = new Color32(245, 118, 44, 255);
    private static readonly Color MapCompletedIcon = new Color32(43, 167, 101, 255);
    private static readonly Color MapRoute = new Color32(255, 250, 228, 185);

    private Image townBadge;
    private Image townIcon;
    private Text townState;
    private Text townNumber;
    private GameObject townCheck;

    private void BuildIslandMap(RectTransform map)
    {
        Art("Islands", map, 0, 0, 1440, 1024);
        var routes = Stretch("Island Routes", map);
        DrawRoute(routes, new Vector2(145, 515), new Vector2(144, 478), new Vector2(206, 445), 7);
        DrawRoute(routes, new Vector2(411, 203), new Vector2(541, 135), new Vector2(661, 147), 14);
        DrawRoute(routes, new Vector2(872, 157), new Vector2(1041, 172), new Vector2(1139, 302), 17);
        DrawRoute(routes, new Vector2(1091, 685), new Vector2(1035, 760), new Vector2(940, 786), 10);
        DrawRoute(routes, new Vector2(390, 893), new Vector2(463, 845), new Vector2(548, 832), 9);

        var back = IslandPill("Back", map, 28, 24, 70, 64, Cream);
        Label("Arrow", back.transform, "‹", 0, -2, 64, 58, 46, Ink);
        Bind(back, flow.Back);
        var heading = IslandPill("Map Heading", map, 116, 24, 420, 64, Cream);
        Label("Title", heading.transform, "BẢN ĐỒ CỦA HÀNH TRÌNH", 10, 0, 394, 58, 25, Ink);

        // TLT: 4 đảo còn lại mở scene map tương ứng (xem TLT_MapHub.Islands).
        OpenIsland(map, "VisitHarbourPort", 1, 270, 865, 236);
        OpenIsland(map, "VisitWindLand", 2, 284, 429, 236);
        OpenIsland(map, "VisitAncientCave", 3, 786, 353, 250);
        OpenIsland(map, "VisitTreasureIsland", 5, 790, 961, 246);

        const float townWidth = 298;
        townBadge = IslandPill("VisitHarbour", map, 1160 - townWidth / 2, 650 - 34, townWidth, 68, Gold);
        townIcon = MapStateIcon(townBadge.transform, MapOpenIcon);
        townNumber = Label("Island Number", townIcon.transform, "4", 0, 0, 40, 40, 23, Ink);
        townCheck = Rect("Check Mark", townIcon.transform, 0, 0, 40, 40).gameObject;
        var shortStroke = Panel("Short Stroke", townCheck.transform, 9, 20, 10, 4, Color.white);
        shortStroke.rectTransform.pivot = new Vector2(0, .5f);
        shortStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
        var longStroke = Panel("Long Stroke", townCheck.transform, 16, 26, 20, 4, Color.white);
        longStroke.rectTransform.pivot = new Vector2(0, .5f);
        longStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, 47);
        Label("Island Name", townBadge.transform, "Tàn tích thị trấn", 62, 4, 220, 31, 24, Ink, TextAnchor.MiddleLeft);
        townState = Label("Island Status", townBadge.transform, "", 62, 34, 220, 24, 17, Ink, TextAnchor.MiddleLeft);
        focus[Page.Map] = Bind(townBadge, () => flow.Show(Page.Region));
    }

    private sealed class IslandBadge
    {
        public int Number;
        public Image Badge, Icon;
        public Text State, Digit;
        public GameObject Check;
    }
    private readonly System.Collections.Generic.List<IslandBadge> islandBadges =
        new System.Collections.Generic.List<IslandBadge>();

    private void OpenIsland(RectTransform map, string name, int number, float x, float y, float width)
    {
        var info = TLT_MapHub.Find(number);
        var badge = IslandPill(name, map, x - width / 2, y - 34, width, 68, Gold);
        var icon = MapStateIcon(badge.transform, MapOpenIcon);
        var digit = Label("Island Number", icon.transform, number.ToString(), 0, 0, 40, 40, 23, Ink);
        var check = CheckMark(icon.transform);
        Label("Island Name", badge.transform, info.Title, 59, 4, width - 70, 31, 22, Ink, TextAnchor.MiddleLeft);
        var state = Label("Island Status", badge.transform, "", 59, 34, width - 70, 24, 17, Ink, TextAnchor.MiddleLeft);
        Bind(badge, () => TLT_MapHub.LoadIsland(number));
        islandBadges.Add(new IslandBadge { Number = number, Badge = badge, Icon = icon, State = state, Digit = digit, Check = check });
    }

    private GameObject CheckMark(Transform icon)
    {
        var check = Rect("Check Mark", icon, 0, 0, 40, 40).gameObject;
        var shortStroke = Panel("Short Stroke", check.transform, 9, 20, 10, 4, Color.white);
        shortStroke.rectTransform.pivot = new Vector2(0, .5f);
        shortStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
        var longStroke = Panel("Long Stroke", check.transform, 16, 26, 20, 4, Color.white);
        longStroke.rectTransform.pivot = new Vector2(0, .5f);
        longStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, 47);
        return check;
    }

    private void UpdateIslandMap()
    {
        foreach (var island in islandBadges)
        {
            bool done = TLT_MapHub.IsCompleted(island.Number);
            island.Badge.color = done ? Cream : Gold;
            island.Icon.color = done ? MapCompletedIcon : MapOpenIcon;
            island.Digit.gameObject.SetActive(!done);
            island.Check.SetActive(done);
            island.State.text = done ? "ĐÃ HOÀN THÀNH" : "ĐÃ MỞ";
        }
        bool completed = flow.Completed;
        townBadge.color = completed ? Cream : Gold;
        townIcon.color = completed ? MapCompletedIcon : MapOpenIcon;
        townNumber.gameObject.SetActive(!completed);
        townCheck.SetActive(completed);
        townState.text = completed ? "ĐÃ HOÀN THÀNH" : "ĐÃ MỞ";
    }

    private void LockedIsland(RectTransform map, string name, string title, float x, float y, float width)
    {
        var badge = IslandPill(name, map, x - width / 2, y - 34, width, 68, MapLocked);
        var icon = MapStateIcon(badge.transform, MapLockedIcon);
        var shackle = Panel("Lock Shackle", icon.transform, 13, 9, 14, 18, HealthCream);
        shackle.pixelsPerUnitMultiplier = 4;
        Panel("Lock Opening", icon.transform, 16, 12, 8, 11, MapLockedIcon);
        Panel("Lock Body", icon.transform, 9, 19, 22, 14, HealthCream);
        Panel("Keyhole", icon.transform, 18, 24, 4, 5, Ink);
        Label("Island Name", badge.transform, title, 59, 4, width - 70, 31, 22, Ink, TextAnchor.MiddleLeft);
        Label("Island Status", badge.transform, "ĐANG KHÓA", 59, 34, width - 70, 24, 17, Ink, TextAnchor.MiddleLeft);
    }

    private Image IslandPill(string name, Transform map, float x, float y, float width, float height, Color faceColor)
    {
        var shadow = Panel(name + " Shadow", map, x, y + 4, width, height, new Color32(123, 79, 42, 255));
        shadow.pixelsPerUnitMultiplier = .48f;
        var border = Panel(name + " Border", map, x, y, width, height, Ink);
        border.pixelsPerUnitMultiplier = .48f;
        var face = Panel(name, border.transform, 3, 3, width - 6, height - 6, faceColor);
        face.pixelsPerUnitMultiplier = .55f;
        return face;
    }

    private Image MapStateIcon(Transform badge, Color color)
    {
        var border = Panel("Icon Border", badge, 8, 9, 44, 44, Ink);
        border.pixelsPerUnitMultiplier = .67f;
        var icon = Panel("State Icon", border.transform, 2, 2, 40, 40, color);
        icon.pixelsPerUnitMultiplier = .72f;
        return icon;
    }

    private void DrawRoute(Transform routes, Vector2 start, Vector2 bend, Vector2 end, int dots)
    {
        for (int i = 0; i < dots; i++)
        {
            float t = (float)i / (dots - 1);
            var point = Vector2.Lerp(Vector2.Lerp(start, bend, t), Vector2.Lerp(bend, end, t), t);
            var dot = Panel("Route Dot", routes, point.x, point.y, 7, 7, MapRoute);
            dot.pixelsPerUnitMultiplier = 4;
        }
    }
}
