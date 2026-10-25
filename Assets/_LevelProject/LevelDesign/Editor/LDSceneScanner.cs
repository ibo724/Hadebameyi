using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

/// <summary>Collects role-tagged pieces from the active scene and adds the rules that need physics and the NavMesh.</summary>
public static class LDSceneScanner
{
    // Whether a NavMesh is loaded, read once per scan: CalculateTriangulation copies the whole mesh.
    private static bool baked;

    public static LDScanResult Scan()
    {
        Scene scene = SceneManager.GetActiveScene();
        var pieces = new List<LDPiece>();
        foreach (LDRole marker in Object.FindObjectsByType<LDRole>(FindObjectsSortMode.None))
        {
            if (!marker.gameObject.activeInHierarchy || marker.gameObject.scene != scene) continue;
            pieces.Add(new LDPiece(marker.name, marker.role, MeasureBounds(marker), marker.gameObject, StairRunOf(marker)));
        }
        pieces.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

        var unassigned = new List<LDPiece>();
        foreach (ProBuilderMesh mesh in Object.FindObjectsByType<ProBuilderMesh>(FindObjectsSortMode.None))
        {
            if (!mesh.gameObject.activeInHierarchy || mesh.gameObject.scene != scene) continue;
            if (mesh.GetComponentInParent<LDRole>(true) != null) continue;
            Renderer r = mesh.GetComponent<Renderer>();
            unassigned.Add(new LDPiece(mesh.name, LDRoleType.Zemin, r != null ? r.bounds : new Bounds(mesh.transform.position, Vector3.zero), mesh.gameObject));
        }

        var coverPoints = new List<LDCoverPointData>();
        foreach (LDCoverPoint point in Object.FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None))
        {
            if (!point.gameObject.activeInHierarchy || point.gameObject.scene != scene) continue;
            coverPoints.Add(new LDCoverPointData(point.transform.position, point.transform.forward, point.height, point.gameObject));
        }

        LDScanResult result = LDScanResult.FromPieces(scene.path, pieces, unassigned, coverPoints);
        foreach (LDZone zone in Object.FindObjectsByType<LDZone>(FindObjectsSortMode.None))
            if (zone.gameObject.activeInHierarchy && zone.gameObject.scene == scene)
                result.Zones.Add(new LDZoneData(zone.type, zone.Bounds, zone.name, zone.gameObject));
        result.Findings.AddRange(LDPacing.EvaluateZones(result.Zones));
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.enabled && light.intensity > 0f && light.type != LightType.Directional && light.gameObject.activeInHierarchy && light.gameObject.scene == scene)
                result.Lights.Add(new LDLightData(light.transform.position, light.name, light.gameObject));
        result.Findings.AddRange(LDRules.EvaluateLighting(result.Pieces, result.Zones, result.Lights));

        // Scenes that don't use the tool (the Villa scenes) skip the costly physics and NavMesh queries.
        if (pieces.Count == 0) return result;
        baked = NavMesh.CalculateTriangulation().vertices.Length > 0;
        AddSightLines(result);
        AddNavigation(result);
        AddCoverProtection(result);
        AddCoverNavigation(result);
        AddCriticalPath(result);
        AddPlatforms(result);
        AddLandmarks(result);
        return result;
    }

    // Rule 22: from where the player starts, at least one landmark should be in view to steer by.
    private static void AddLandmarks(LDScanResult result)
    {
        var landmarks = result.OfRole(LDRoleType.YerIsareti).ToList();
        if (landmarks.Count == 0) return;
        Vector3 eye;
        GameObject ignore = null;
        if (result.HasZone(LDZoneType.Baslangic))
        {
            Bounds start = result.Zones.First(z => z.Type == LDZoneType.Baslangic).Bounds;
            eye = new Vector3(start.center.x, start.min.y + LDRules.EyeHeight, start.center.z);
        }
        else
        {
            LDPiece player = result.OfRole(LDRoleType.OyuncuGirisi).FirstOrDefault();
            if (player.Source == null) return;
            eye = new Vector3(player.Bounds.center.x, player.Bounds.min.y + LDRules.EyeHeight, player.Bounds.center.z);
            ignore = player.Source as GameObject;
        }
        var seen = landmarks.Where(l => CanSee(eye, l, ignore)).ToList();
        if (seen.Count > 0)
            result.Findings.Add(new LDFinding(LDSeverity.Bilgi, 22, $"Başlangıçtan görünen yer işareti: {string.Join(", ", seen.Select(l => l.Name))}", eye));
        else
            result.Findings.Add(new LDFinding(LDSeverity.Uyari, 22, "Başlangıçtan hiçbir yer işareti görünmüyor: yer işaretini yükselt ya da görüş hattına taşı", landmarks[0].Bounds.center, landmarks[0].Source));
    }

    // Any part of the landmark, sampled every half metre up its height.
    private static bool CanSee(Vector3 eye, LDPiece landmark, GameObject ignore)
    {
        Bounds b = landmark.Bounds;
        for (float y = b.min.y + 0.5f; y < b.max.y; y += 0.5f)
            if (!IsBlocked(eye, new Vector3(b.center.x, y, b.center.z), ignore, landmark.Source as GameObject)) return true;
        return false;
    }

    // Rule 19: high ground only counts if someone can get up there.
    private static void AddPlatforms(LDScanResult result)
    {
        LDPiece player = result.OfRole(LDRoleType.OyuncuGirisi).FirstOrDefault();
        if (player.Source == null || !baked) return;
        if (!NavMesh.SamplePosition(player.Bounds.center, out NavMeshHit start, LDRules.NavSampleRadius, NavMesh.AllAreas)) return;
        foreach (LDPiece floor in result.OfRole(LDRoleType.Zemin))
        {
            // Only a floor standing on another floor is a platform; the level's ground may sit at any height.
            if (!LDRules.HasFloorUnder(result.Pieces, floor.Bounds)) continue;
            float height = LDRules.HeightAboveFloor(result.Pieces, floor.Bounds);
            if (height < LDRules.PlatformMinHeight) continue;
            Vector3 top = new Vector3(floor.Bounds.center.x, floor.Bounds.max.y, floor.Bounds.center.z);
            var path = new NavMeshPath();
            bool reachable = NavMesh.SamplePosition(top, out NavMeshHit onTop, 1f, NavMesh.AllAreas)
                && Mathf.Abs(onTop.position.y - floor.Bounds.max.y) < 0.5f
                && NavMesh.CalculatePath(start.position, onTop.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            if (reachable)
                result.Findings.Add(new LDFinding(LDSeverity.Bilgi, 19, $"{floor.Name} {LDRules.M(height)} m yüksek ve çıkılabiliyor (yol {LDRules.M(LDRoutes.Length(path.corners))} m)", top, floor.Source));
            else
                result.Findings.Add(new LDFinding(LDSeverity.Uyari, 19, $"{floor.Name} ({LDRules.M(height)} m) üstüne çıkılamıyor: merdiven ya da rampa ekle, sonra yeniden bake et", top, floor.Source));
        }
    }

    // Rules 16–17: walk from the start zone to the exit zone and read the zones in the order the path meets them.
    private static void AddCriticalPath(LDScanResult result)
    {
        if (!result.HasZone(LDZoneType.Baslangic) || !result.HasZone(LDZoneType.Cikis)) return;
        if (!baked) return;
        LDZoneData start = result.Zones.First(z => z.Type == LDZoneType.Baslangic);
        LDZoneData exit = result.Zones.First(z => z.Type == LDZoneType.Cikis);
        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(start.Bounds.center, out NavMeshHit from, LDRules.NavSampleRadius, NavMesh.AllAreas)
            || !NavMesh.SamplePosition(exit.Bounds.center, out NavMeshHit to, LDRules.NavSampleRadius, NavMesh.AllAreas)
            || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
        {
            result.Findings.Add(new LDFinding(LDSeverity.Hata, 16, "Başlangıçtan çıkışa yürünemiyor: kritik yol kopuk (kapı, boşluk ya da bake eksik)", start.Bounds.center, start.Source));
            return;
        }
        result.CriticalPath = path.corners;

        var onPath = new List<(float along, LDZoneType type)>();
        foreach (LDZoneData zone in result.Zones)
        {
            float reach = Mathf.Max(zone.Bounds.extents.x, zone.Bounds.extents.z) + 1f;
            if (LDPacing.DistanceToPath(path.corners, zone.Bounds.center) <= reach)
                onPath.Add((LDPacing.AlongPath(path.corners, zone.Bounds.center), zone.Type));
            else
                result.Findings.Add(new LDFinding(LDSeverity.Bilgi, 17, $"{zone.Name} kritik yolun dışında: yan alan (keşif, ödül) olarak kalır", zone.Bounds.center, zone.Source));
        }
        result.ZoneOrder = onPath.OrderBy(z => z.along).Select(z => z.type).ToList();
        result.Findings.AddRange(LDPacing.EvaluateOrder(result.ZoneOrder));
        result.Findings.Add(new LDFinding(LDSeverity.Bilgi, 16, $"Kritik yol {LDRules.M(LDRoutes.Length(path.corners))} m (yürüyerek ~{Mathf.CeilToInt(LDRoutes.Length(path.corners) / 4f)} sn)", start.Bounds.center, start.Source));
    }

    // The rising direction comes from the geometry: the highest vertices sit at the top end, the lowest spread along the
    // whole base. Their centres differ along the run. A box (no clear direction) returns 0 and the rule uses its bounds.
    private static float StairRunOf(LDRole marker)
    {
        if (marker.role != LDRoleType.Merdiven) return 0f;
        MeshFilter filter = marker.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return 0f;
        Vector3[] world = filter.sharedMesh.vertices;
        if (world.Length == 0) return 0f;
        for (int i = 0; i < world.Length; i++) world[i] = marker.transform.TransformPoint(world[i]);
        float top = world.Max(v => v.y), bottom = world.Min(v => v.y);
        Vector3 high = Centre(world.Where(v => v.y > top - 0.05f)), low = Centre(world.Where(v => v.y < bottom + 0.05f));
        Vector3 dir = high - low;
        dir.y = 0f;
        Bounds b = MeasureBounds(marker);
        float run = Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? b.size.x : b.size.z;
        return dir.magnitude < 0.1f * run ? 0f : run;
    }

    private static Vector3 Centre(IEnumerable<Vector3> points)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (Vector3 p in points) { sum += p; n++; }
        return n == 0 ? Vector3.zero : sum / n;
    }

    /// <summary>Renderers of the piece and its children (stopping at children with their own role), else colliders, else a point.</summary>
    private static Bounds MeasureBounds(LDRole marker)
    {
        bool found = false;
        Bounds total = default;
        foreach (Renderer r in marker.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r.GetComponentInParent<LDRole>() != marker) continue;
            if (found) total.Encapsulate(r.bounds); else total = r.bounds;
            found = true;
        }
        if (found) return total;
        foreach (Collider c in marker.GetComponentsInChildren<Collider>())
        {
            if (!c.enabled || c.GetComponentInParent<LDRole>() != marker) continue;
            if (found) total.Encapsulate(c.bounds); else total = c.bounds;
            found = true;
        }
        return found ? total : new Bounds(marker.transform.position, Vector3.zero);
    }

    // Rule 9: from the player's eye at the entrance, can the enemy entrance be seen directly?
    private static void AddSightLines(LDScanResult result)
    {
        Physics.SyncTransforms();
        foreach (LDPiece player in result.OfRole(LDRoleType.OyuncuGirisi))
        foreach (LDPiece enemy in result.OfRole(LDRoleType.DusmanGirisi))
        {
            Vector3 from = new Vector3(player.Bounds.center.x, player.Bounds.min.y + LDRules.EyeHeight, player.Bounds.center.z);
            Vector3 to = new Vector3(enemy.Bounds.center.x, LDRules.FloorTopUnder(result.Pieces, enemy.Bounds) + LDRules.EyeHeight, enemy.Bounds.center.z);
            bool blocked = IsBlocked(from, to, player.Source as GameObject, enemy.Source as GameObject);
            result.SightLines.Add(new LDSightLine(from, to, blocked));
            if (!blocked)
                result.Findings.Add(new LDFinding(LDSeverity.Uyari, 9, $"Oyuncu girişinden düşman girişi doğrudan görünüyor ({enemy.Name}): arayı bir blok ya da duvarla kes", (from + to) * 0.5f, enemy.Source));
        }
    }

    public static bool IsBlocked(Vector3 from, Vector3 to, GameObject self, GameObject target)
    {
        Vector3 dir = to - from;
        RaycastHit[] hits = Physics.RaycastAll(from, dir.normalized, dir.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return hits.Any(h => !BelongsTo(h.collider, self) && !BelongsTo(h.collider, target));
    }

    private static bool BelongsTo(Collider c, GameObject root) => root != null && c.transform.IsChildOf(root.transform);

    public const float MinProtectedShare = 0.7f;

    // Rule 14: the points meant for use against the player entrance (cover between point and player) — are they really hidden?
    // A crouched head behind low cover, a standing head behind high cover. Points facing elsewhere stay unchecked.
    private static void AddCoverProtection(LDScanResult result)
    {
        LDPiece player = result.OfRole(LDRoleType.OyuncuGirisi).FirstOrDefault();
        if (result.CoverPoints.Count == 0 || player.Source == null) return;
        Vector3 eye = new Vector3(player.Bounds.center.x, player.Bounds.min.y + LDRules.EyeHeight, player.Bounds.center.z);
        for (int i = 0; i < result.CoverPoints.Count; i++)
        {
            LDCoverPointData p = result.CoverPoints[i];
            if (!LDCoverPoint.FacesThreat(p.Position, p.Facing, eye)) continue;
            Vector3 head = p.Position + Vector3.up * (p.Height == LDCoverHeight.Alcak ? CrouchHead : StandHead);
            result.CoverPoints[i] = p.WithProtection(IsBlocked(eye, head, player.Source as GameObject, p.Source as GameObject));
        }
        float share = result.ProtectedShare;
        if (share < 0f) return;
        int percent = Mathf.RoundToInt(share * 100f);
        if (share < MinProtectedShare)
            result.Findings.Add(new LDFinding(LDSeverity.Uyari, 14, $"Oyuncuya karşı kullanılacak siper noktalarının yalnız %{percent}'i gerçekten saklı (en az %{Mathf.RoundToInt(MinProtectedShare * 100)} olmalı): kırmızı noktaların siperi çok kısa ya da açı yanlış", eye));
        else
            result.Findings.Add(new LDFinding(LDSeverity.Bilgi, 14, $"Oyuncuya karşı kullanılacak siper noktalarının %{percent}'i gerçekten saklı", eye));
    }

    public const float CrouchHead = 0.8f, StandHead = 1.5f;

    // Rule 13: cover points must stand on the NavMesh, or the AI can never reach them.
    private static void AddCoverNavigation(LDScanResult result)
    {
        if (result.CoverPoints.Count == 0 || !baked) return;
        var off = result.CoverPoints.Where(p => !NavMesh.SamplePosition(p.Position, out _, 0.3f, NavMesh.AllAreas)).ToList();
        if (off.Count > 0)
            result.Findings.Add(new LDFinding(LDSeverity.Hata, 13, $"{off.Count} siper noktası NavMesh dışında (ilk: {off[0].Source?.name}): yapay zekâ oraya gidemez; bake'ten sonra noktaları yeniden üret", off[0].Position, off[0].Source));
    }

    // Rule 10: the NavMesh exists and every enemy entrance can walk to the player entrance.
    private static void AddNavigation(LDScanResult result)
    {
        if (!baked)
        {
            result.Findings.Add(new LDFinding(LDSeverity.Hata, 10, "NavMesh bake edilmemiş: NavMesh Surface ekleyip Bake'e bas", Vector3.zero));
            return;
        }
        foreach (LDPiece player in result.OfRole(LDRoleType.OyuncuGirisi))
        {
            if (!NavMesh.SamplePosition(player.Bounds.center, out NavMeshHit start, LDRules.NavSampleRadius, NavMesh.AllAreas))
            {
                result.Findings.Add(new LDFinding(LDSeverity.Hata, 10, $"{player.Name} NavMesh üstünde değil", player.Bounds.center, player.Source));
                continue;
            }
            foreach (LDPiece enemy in result.OfRole(LDRoleType.DusmanGirisi))
            {
                if (!NavMesh.SamplePosition(enemy.Bounds.center, out NavMeshHit end, LDRules.NavSampleRadius, NavMesh.AllAreas))
                {
                    result.Findings.Add(new LDFinding(LDSeverity.Hata, 10, $"{enemy.Name} NavMesh üstünde değil", enemy.Bounds.center, enemy.Source));
                    continue;
                }
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(end.position, start.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    result.Findings.Add(new LDFinding(LDSeverity.Hata, 10, $"{enemy.Name} oyuncu girişine yürüyemiyor", enemy.Bounds.center, enemy.Source));
                else
                    result.Routes.Add(new LDRoute(enemy.Name, path.corners, LDRoutes.ApproachDirection(path.corners, start.position), enemy.Source));
            }
        }
        AddFlank(result);
    }

    // Rule 15: enemies should reach the player from clearly different directions, or flanking is impossible.
    private static void AddFlank(LDScanResult result)
    {
        if (result.Routes.Count < 2) return;
        float spread = LDRoutes.MaxSpread(result.Routes.Select(r => r.Approach).ToList());
        LDPiece player = result.OfRole(LDRoleType.OyuncuGirisi).FirstOrDefault();
        if (spread < LDRoutes.MinFlankAngle)
            result.Findings.Add(new LDFinding(LDSeverity.Uyari, 15, $"Düşmanlar oyuncuya hep aynı yönden geliyor (rotalar arası en büyük açı {Mathf.RoundToInt(spread)}°, en az {Mathf.RoundToInt(LDRoutes.MinFlankAngle)}° olmalı): ikinci bir yol aç ya da bir girişi taşı", player.Bounds.center, player.Source));
        else
            result.Findings.Add(new LDFinding(LDSeverity.Bilgi, 15, $"Düşmanlar oyuncuya {Mathf.RoundToInt(spread)}° farklı yönlerden yaklaşabiliyor: flank mümkün", player.Bounds.center, player.Source));
    }
}
