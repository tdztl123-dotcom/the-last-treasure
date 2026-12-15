using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>
/// Che do DEMO TU CHOI de quay video: nhan vat tu di het nhiem vu tu luc bat dau
/// den luc chien thang.
///   MagicStone_Nhi -> Da Tim -> 2 ruong bo tay -> qua suoi bang hang da
///   -> 1 ruong bo dong (du 3) -> Da Xanh: giai cau do (B) -> Cua go -> THANG
/// Gap cao thi dung lai danh. Mau khong bao gio ve 0 trong luc demo.
/// Bat bang menu Unity: Window > Nhi Tools > Quay video demo (tu choi).
/// </summary>
public sealed class Nhi_AutoPlayDemo : MonoBehaviour
{
    public static bool Running { get; private set; }
    public static bool Finished { get; private set; }

    private const float ArriveDistance = 2.2f;
    private const float FoxEngageDistance = 4.5f;
    private const float FoxAttackDistance = 2f;

    private Nhi_PlayerController controller;
    private Nhi_PlayerInteraction interaction;
    private Nhi_PlayerCombat combat;
    private Nhi_Health health;
    private Nhi_MagicStoneMission mission;
    private Nhi_PurpleStoneQuiz quiz;
    private Transform player;

    // Ne vat can khi bi ket
    private Vector3 lastProgressPosition;
    private float stuckTimer;
    private float sidestepUntil;
    private float sidestepSign = 1f;

    /// <summary>Tao va chay demo trong scene hien tai.</summary>
    public static void Begin()
    {
        if (FindFirstObjectByType<Nhi_AutoPlayDemo>())
            return;

        Finished = false;
        new GameObject("Nhi_AutoPlayDemo").AddComponent<Nhi_AutoPlayDemo>();
    }

    private IEnumerator Start()
    {
        Running = true;
        Nhi_GameManager.DemoMode = true;
        Application.runInBackground = true; // khong cham khi Unity mat focus

        // Cho scene khoi dong xong
        yield return WaitUnscaled(1.5f);

        controller = FindFirstObjectByType<Nhi_PlayerController>();
        mission = Nhi_MagicStoneMission.Instance;
        quiz = FindFirstObjectByType<Nhi_PurpleStoneQuiz>(FindObjectsInactive.Include);
        if (!controller || !mission)
        {
            Debug.LogError("Nhi_AutoPlayDemo: thieu Player hoac Nhi_MagicStoneMission.");
            yield break;
        }

        player = controller.transform;
        interaction = player.GetComponent<Nhi_PlayerInteraction>();
        combat = FindFirstObjectByType<Nhi_PlayerCombat>();
        health = player.GetComponent<Nhi_Health>();
        if (health)
            health.MinimumHealth = 25;

        Nhi_FollowPlayer follow = FindFirstObjectByType<Nhi_FollowPlayer>();
        if (follow)
            follow.AutoFollowBehind = true;

        ClearRouteForCamera();
        yield return WaitUnscaled(1f);

        // 1. Kich hoat MagicStone_Nhi
        yield return InteractAt("MagicStone_Nhi");

        // 2. Da Tim
        yield return InteractAt("MagicStone_Tim");

        // 3. Hai ruong bo tay
        yield return CollectChest(new Vector3(104f, 0f, 54f));
        yield return CollectChest(new Vector3(103f, 0f, 70f));

        // 4. Qua suoi theo hang da buoc qua (z ~ 58.5)
        yield return WalkTo(new Vector3(106f, 0f, 58.4f));
        yield return WalkTo(new Vector3(114.6f, 0f, 58.4f), 0.4f);
        // Nhay tung hon da (da cao hon bo, giua cac hon la nuoc)
        foreach (float x in new[] { 115.9f, 117.3f, 118.7f, 120.2f })
            yield return HopTo(new Vector3(x, 0f, 58.4f));
        yield return WalkTo(new Vector3(125f, 0f, 58.5f), 1.2f);

        // 5. Ruong bo dong -> du 3 ruong, da Xanh mo khoa
        yield return CollectChest(new Vector3(127.5f, 0f, 56f));
        yield return WaitUnscaled(2.5f);
        ClosePanel();

        // 6. Da Xanh: mo cau do va chon dap an B
        yield return WalkTo(Find("MagicStone_Xanh"));
        ClosePanel();
        mission.Interact();
        yield return WaitUnscaled(1.5f);
        if (quiz && quiz.IsOpen)
        {
            yield return WaitUnscaled(1.5f);
            quiz.SelectAnswer(1); // B
        }
        yield return WaitUnscaled(3f); // doc thong bao da Do
        ClosePanel();

        // 7. Cham da Do -> hien chia khoa, cua va tia dan duong
        GameObject red = Find("Red");
        if (red)
        {
            yield return WalkTo(red, 1.6f);
            ClosePanel();
            mission.Interact();
            yield return WaitUnscaled(3f);
            ClosePanel();
        }

        // 7a. Nhat chia khoa (animation Picking Up)
        GameObject key = Find("Key_Nhi");
        if (key)
        {
            yield return WalkTo(key, 1.2f);
            ClosePanel();
            if (mission.TryPickUpKey())
                yield return WaitUnscaled(mission.keyPickDuration + 0.3f);
            yield return WaitUnscaled(2f);
            ClosePanel();
        }

        // 8. Toi cua go, nhan E mo cua -> chien thang
        GameObject door = Find("Wooden Door (Animated)");
        yield return WalkTo(door, 1.8f);
        ClosePanel();
        mission.TryOpenDoor();
        float waited = 0f;
        while (!Nhi_GameManager.HasWon && waited < 4f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        // Neu trigger cua khong bat duoc thi hoan thanh thu cong
        if (!Nhi_GameManager.HasWon)
            mission.CompleteDoor();

        yield return WaitUnscaled(4f); // giu man hinh chien thang
        Finished = true;
        Running = false;
        Debug.Log("Nhi_AutoPlayDemo: hoan thanh.");
    }

    private void OnDestroy()
    {
        Running = false;
        Nhi_GameManager.DemoMode = false;
        if (controller)
            controller.AutoMove = Vector3.zero;
    }

    // ------------------------------------------------------------- hanh dong

    private IEnumerator InteractAt(string objectName)
    {
        GameObject target = Find(objectName);
        yield return WalkTo(target);
        ClosePanel();
        yield return WaitUnscaled(0.4f);
        mission.Interact();
        yield return WaitUnscaled(2.5f); // de nguoi xem doc thong bao
        ClosePanel();
    }

    private IEnumerator CollectChest(Vector3 approximate)
    {
        Nhi_CollectibleItem chest = FindObjectsByType<Nhi_CollectibleItem>(FindObjectsSortMode.None)
            .OrderBy(c => Vector3.Distance(c.transform.position, approximate))
            .FirstOrDefault();
        if (!chest)
            yield break;

        yield return WalkTo(chest.gameObject, 1.4f);
        ClosePanel();
        yield return WaitUnscaled(0.3f);
        if (interaction)
            interaction.CollectNearest();
        yield return WaitUnscaled(1.5f);
    }

    private void ClosePanel()
    {
        if (mission && mission.IsPanelOpen)
            mission.HidePanel();
    }

    // ------------------------------------------------------------- di chuyen

    private IEnumerator WalkTo(GameObject target, float arrive = ArriveDistance)
    {
        if (!target)
            yield break;
        yield return WalkTo(target.transform.position, arrive);
    }

    /// <summary>Nhay mot buoc toi diem dich (qua da tren suoi).</summary>
    private IEnumerator HopTo(Vector3 destination)
    {
        controller.RequestJump();
        float t = 0f;
        while (t < 0.6f)
        {
            Vector3 offset = Vector3.ProjectOnPlane(destination - player.position, Vector3.up);
            controller.AutoMove = offset.magnitude > 0.15f ? offset.normalized * Mathf.Clamp01(offset.magnitude * 2f) : Vector3.zero;
            t += Time.deltaTime;
            yield return null;
        }
        controller.AutoMove = Vector3.zero;
        yield return WaitUnscaled(0.2f);
    }

    private IEnumerator WalkTo(Vector3 destination, float arrive = ArriveDistance)
    {
        lastProgressPosition = player.position;
        stuckTimer = 0f;
        float timeout = 60f;

        while (timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;

            if (Time.timeScale == 0f)
            {
                yield return null;
                continue;
            }

            // Gap cao: dung lai danh
            Nhi_EnemyCombat fox = NearestFox(FoxEngageDistance);
            if (fox)
            {
                yield return FightFox(fox);
                lastProgressPosition = player.position;
                stuckTimer = 0f;
                continue;
            }

            Vector3 offset = Vector3.ProjectOnPlane(destination - player.position, Vector3.up);
            if (offset.magnitude <= arrive)
                break;

            controller.AutoMove = Steer(offset.normalized);
            yield return null;
        }

        controller.AutoMove = Vector3.zero;
        yield return WaitUnscaled(0.25f);
    }

    private IEnumerator FightFox(Nhi_EnemyCombat fox)
    {
        Nhi_Health foxHealth = fox.GetComponent<Nhi_Health>();
        float timeout = 12f;
        while (fox && foxHealth && !foxHealth.IsDead && timeout > 0f)
        {
            timeout -= Time.unscaledDeltaTime;
            Vector3 offset = Vector3.ProjectOnPlane(fox.transform.position - player.position, Vector3.up);
            if (offset.magnitude > FoxEngageDistance + 2f)
                break;

            if (offset.magnitude > FoxAttackDistance)
            {
                controller.AutoMove = offset.normalized;
            }
            else
            {
                // Dung yen, quay mat vao cao roi danh
                controller.AutoMove = offset.normalized * 0.02f;
                combat?.TryAttack();
            }

            yield return null;
        }

        controller.AutoMove = Vector3.zero;
        yield return WaitUnscaled(0.3f);
    }

    /// <summary>Lach qua vat can phia truoc; neu bi ket thi di ngang mot doan.</summary>
    private Vector3 Steer(Vector3 desired)
    {
        // Phat hien bi ket
        stuckTimer += Time.deltaTime;
        if (stuckTimer >= 0.8f)
        {
            if (Vector3.Distance(player.position, lastProgressPosition) < 0.6f)
            {
                sidestepUntil = Time.time + 0.9f;
                sidestepSign = -sidestepSign;
            }

            lastProgressPosition = player.position;
            stuckTimer = 0f;
        }

        if (Time.time < sidestepUntil)
            return Quaternion.Euler(0f, 75f * sidestepSign, 0f) * desired;

        // Nhin truoc 1.6m xem co vat can khong
        Vector3 origin = player.position + Vector3.up * 0.7f;
        if (Blocked(origin, desired))
        {
            foreach (float angle in new[] { 35f, -35f, 70f, -70f })
            {
                Vector3 alt = Quaternion.Euler(0f, angle, 0f) * desired;
                if (!Blocked(origin, alt))
                    return alt;
            }
        }

        return desired;
    }

    private bool Blocked(Vector3 origin, Vector3 direction)
    {
        foreach (RaycastHit hit in Physics.SphereCastAll(origin, 0.35f, direction, 1.6f,
                     ~(1 << 4), QueryTriggerInteraction.Ignore))
        {
            Transform t = hit.transform;
            if (t == player || t.IsChildOf(player) || hit.collider is TerrainCollider ||
                t.GetComponentInParent<Nhi_EnemyCombat>())
                continue;
            return true;
        }

        return false;
    }

    private Nhi_EnemyCombat NearestFox(float range)
    {
        Nhi_EnemyCombat best = null;
        float bestDistance = range;
        foreach (Nhi_EnemyCombat fox in FindObjectsByType<Nhi_EnemyCombat>(FindObjectsSortMode.None))
        {
            Nhi_Health h = fox.GetComponent<Nhi_Health>();
            if (h && h.IsDead)
                continue;
            float d = Vector3.Distance(player.position, fox.transform.position);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = fox;
            }
        }

        return best;
    }

    // ------------------------------------------------------ don duong quay phim

    /// <summary>
    /// Tam an (chi trong luc chay, khong luu scene) cay to va cum da sat lo trinh
    /// de nhan vat di tron tru va camera khong bi tan cay che.
    /// </summary>
    private void ClearRouteForCamera()
    {
        GameObject forest = Find("Rung - Ban do");
        if (!forest)
            return;

        Vector3[] route =
        {
            player.position,
            Pos("MagicStone_Nhi"), Pos("MagicStone_Tim"),
            new Vector3(104f, 0f, 54f), new Vector3(103f, 0f, 70f),
            new Vector3(106f, 0f, 58.5f), new Vector3(125f, 0f, 58.5f),
            new Vector3(127.5f, 0f, 56f), Pos("MagicStone_Xanh"), Pos("Red"),
            Pos("Wooden Door (Animated)")
        };

        const float corridor = 4f;
        int hidden = 0;
        foreach (Transform group in forest.transform)
        {
            if (!group.name.Contains("Cay") && !group.name.Contains("da") && !group.name.Contains("Bui"))
                continue;

            foreach (Transform item in group)
            {
                if (!item.gameObject.activeSelf)
                    continue;
                Renderer r = item.GetComponentInChildren<Renderer>();
                Vector3 p = r ? r.bounds.center : item.position;
                for (int i = 0; i < route.Length - 1; i++)
                {
                    if (DistanceToSegmentXZ(p, route[i], route[i + 1]) < corridor)
                    {
                        item.gameObject.SetActive(false);
                        hidden++;
                        break;
                    }
                }
            }
        }

        Debug.Log($"Nhi_AutoPlayDemo: tam an {hidden} cay/da doc lo trinh.");
    }

    private static Vector3 Pos(string objectName)
    {
        GameObject go = Find(objectName);
        return go ? go.transform.position : Vector3.zero;
    }

    private static float DistanceToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 p2 = new(p.x, p.z), a2 = new(a.x, a.z), b2 = new(b.x, b.z);
        Vector2 ab = b2 - a2;
        float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p2, a2 + ab * t);
    }

    // ---------------------------------------------------------------- tien ich

    private static IEnumerator WaitUnscaled(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private static GameObject Find(string objectName) =>
        Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(g => g.scene.IsValid() && g.scene.isLoaded && g.name == objectName);
}
