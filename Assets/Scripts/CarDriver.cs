using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Drives the car along the road tiles under Streets. It keeps right, plans a path around things in the road,
/// waits for oncoming cars before it uses their lane, takes turns at corners and dead ends, keeps a gap
/// to the car ahead, and U-turns at each dead end.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarDriver : MonoBehaviour
{
    const float Step = 1f;
    const float Cell = 0.25f;
    const int CellCount = 23;
    const int ShiftCells = 2;

    [SerializeField] Transform streets;
    [SerializeField] float speed = 6f;
    [SerializeField] float laneOffset = 1.5f;
    [SerializeField] float tileSize = 10f;
    [SerializeField] float yawOffset = 180f;
    [SerializeField] float roadHalfWidth = 3f;
    [SerializeField] float planDistance = 25f;
    [SerializeField] float gap = 2f;
    [SerializeField] float waitBack = 4f;
    [SerializeField] float acceleration = 3f;
    [SerializeField] float braking = 8f;

    class Mover
    {
        public Collider collider;
        public int index = -1;
        public float station, lateral, halfLong, halfLat;
    }

    class Zone
    {
        public float start, end;
        public bool exclusive, dynamic;
        public readonly HashSet<CarDriver> claims = new();
    }

    static Vector3[] centre, tangent;
    static int[] blocked;
    static readonly List<CarDriver> cars = new();
    static readonly List<Mover> movers = new();
    static readonly List<Zone> zones = new();
    static readonly Collider[] hits = new Collider[16];
    static float moversUpdated;

    Rigidbody body;
    float halfLength, halfWidth, height;
    float station, lateral, targetLateral, velocity;
    float turn = -1f;
    int direction = 1;
    Zone passing;
    int reach, horizon;
    int[] options, bodyMasks, occupied, bodyOccupied, path;
    float[,] cost;
    int[,] from;

    float Preferred => laneOffset * direction;
    float RoadLength => (centre.Length - 1) * Step;
    float LateralMin => Mathf.Min(lateral, targetLateral) - halfWidth;
    float LateralMax => Mathf.Max(lateral, targetLateral) + halfWidth;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearRoad()
    {
        centre = null;
        cars.Clear();
        movers.Clear();
        zones.Clear();
        moversUpdated = -1f;
    }

    void Start()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        height = transform.position.y;

        Vector3 heading = transform.rotation * Quaternion.Euler(0f, -yawOffset, 0f) * Vector3.forward;
        Bounds bounds = new(transform.position, Vector3.zero);
        foreach (Renderer part in GetComponentsInChildren<Renderer>()) bounds.Encapsulate(part.bounds);
        halfLength = Mathf.Abs(bounds.extents.x * heading.x) + Mathf.Abs(bounds.extents.z * heading.z);
        halfWidth = Mathf.Abs(bounds.extents.x * heading.z) + Mathf.Abs(bounds.extents.z * heading.x);

        if (centre == null) BuildRoad();

        float limit = roadHalfWidth - halfWidth + 0.01f;
        options = Enumerable.Range(0, CellCount).Where(j => Mathf.Abs(CellLateral(j)) <= limit).ToArray();
        bodyMasks = options.Select(j => CellMask(CellLateral(j) - halfWidth, CellLateral(j) + halfWidth)).ToArray();
        reach = Mathf.CeilToInt(halfLength / Step);
        horizon = Mathf.CeilToInt(planDistance / Step);
        occupied = new int[horizon + reach * 2 + 1];
        bodyOccupied = new int[horizon + 1];
        path = new int[horizon + 1];
        cost = new float[horizon + 1, options.Length];
        from = new int[horizon + 1, options.Length];

        int index = Nearest(transform.position, -1);
        Project(transform.position, index, out station, out lateral);
        direction = Vector3.Dot(heading, tangent[index]) >= 0f ? 1 : -1;
        targetLateral = Preferred;
        cars.Add(this);
    }

    void OnDestroy()
    {
        cars.Remove(this);
        foreach (Zone z in zones) z.claims.Remove(this);
    }

    void FixedUpdate()
    {
        UpdateMovers();
        float dt = Time.fixedDeltaTime;
        float limit = Mathf.Min(speed, StopSpeed(Mathf.Min(CarDistance(), ZoneDistance())));
        float previousStation = station, previousLateral = lateral;

        if (turn >= 0f)
        {
            limit = Mathf.Min(limit, StopSpeed(TurnObstacleDistance()));
            velocity = Accelerate(limit, dt);
            turn += velocity * dt / TurnLength() * Mathf.PI;
            if (turn >= Mathf.PI)
            {
                turn = -1f;
                direction = -direction;
                station = direction > 0 ? 0f : RoadLength;
                lateral = targetLateral = Preferred;
            }
            else
            {
                station = TurnStation(turn);
                lateral = TurnLateral(turn);
            }
        }
        else
        {
            limit = Mathf.Min(limit, StopSpeed(Plan()));
            velocity = Accelerate(limit, dt);
            station += direction * velocity * dt;
            lateral = Mathf.MoveTowards(lateral, targetLateral, Mathf.Max(0.8f, velocity * 0.5f) * dt);
            if (direction > 0 ? station >= RoadLength : station <= 0f)
            {
                station = direction > 0 ? RoadLength : 0f;
                turn = 0f;
                targetLateral = -Preferred;
            }
        }

        int i = Index(station);
        body.MovePosition(Position(station, lateral) + Vector3.up * height);
        Vector3 ahead = tangent[i] * (station - previousStation), aside = Normal(i) * (lateral - previousLateral);
        if (turn < 0f) aside = Vector3.ClampMagnitude(aside, ahead.magnitude * 0.14f);
        Vector3 motion = ahead + aside;
        if (velocity > 0.3f && motion.sqrMagnitude > 1e-8f)
        {
            Quaternion facing = Quaternion.LookRotation(motion) * Quaternion.Euler(0f, yawOffset, 0f);
            body.MoveRotation(Quaternion.Slerp(body.rotation, facing, 10f * dt));
        }
    }

    /// <summary>Plans the sideways position for each metre ahead, closest to the own lane, and returns how far the car may drive.</summary>
    float Plan()
    {
        for (int k = 0; k < occupied.Length; k++)
        {
            int i = Mathf.RoundToInt((station + direction * (k - reach) * Step) / Step);
            occupied[k] = i >= 0 && i < blocked.Length ? blocked[i] : 0;
        }
        foreach (Mover m in movers)
            if (m.collider && m.collider.enabled)
                Mark(m.station - m.halfLong, m.station + m.halfLong, m.lateral - m.halfLat, m.lateral + m.halfLat);
        for (int k = 0; k <= horizon; k++)
        {
            bodyOccupied[k] = 0;
            for (int b = k; b <= k + reach * 2; b++) bodyOccupied[k] |= occupied[b];
        }

        int start = 0;
        for (int j = 1; j < options.Length; j++)
            if (Mathf.Abs(CellLateral(options[j]) - lateral) < Mathf.Abs(CellLateral(options[start]) - lateral)) start = j;

        int reachable = Solve(start, false);
        bool uses = UsesOncomingLane(reachable, out float lo, out float hi);
        if (uses && !Reserve(lo, hi)) reachable = Solve(start, true);
        else if (!uses && passing != null && direction * lateral - halfWidth >= -0.05f)
        {
            passing.claims.Remove(this);
            passing = null;
        }

        if (path[0] != start)
        {
            targetLateral = CellLateral(options[path[0]]);
            return 0f;
        }
        targetLateral = CellLateral(options[path[Mathf.Min(2, reachable)]]);
        return reachable == horizon ? float.PositiveInfinity : reachable * Step - waitBack;
    }

    /// <summary>Finds the cheapest sideways path through the free cells. Returns the last metre it reaches.</summary>
    int Solve(int start, bool ownSideOnly)
    {
        for (int j = 0; j < options.Length; j++) cost[0, j] = float.PositiveInfinity;
        cost[0, start] = 0f;
        foreach (int side in new[] { -1, 1 })
            for (int j = start + side; j >= 0 && j < options.Length && (bodyOccupied[0] & bodyMasks[j]) == 0 && !(ownSideOnly && Crosses(j)); j += side)
                cost[0, j] = Mathf.Abs(j - start) * 10f;

        int reachable = 0;
        for (int k = 1; k <= horizon; k++)
        {
            bool any = false;
            for (int j = 0; j < options.Length; j++)
            {
                cost[k, j] = float.PositiveInfinity;
                if ((bodyOccupied[k] & bodyMasks[j]) != 0 || (ownSideOnly && Crosses(j))) continue;
                for (int p = Mathf.Max(0, j - ShiftCells); p <= Mathf.Min(options.Length - 1, j + ShiftCells); p++)
                {
                    float c = cost[k - 1, p] + Mathf.Abs(CellLateral(options[j]) - Preferred) + Mathf.Abs(j - p) * Cell * 0.5f;
                    if (c < cost[k, j])
                    {
                        cost[k, j] = c;
                        from[k, j] = p;
                    }
                }
                any |= !float.IsPositiveInfinity(cost[k, j]);
            }
            if (!any) break;
            reachable = k;
        }

        int best = 0;
        for (int j = 1; j < options.Length; j++)
            if (cost[reachable, j] < cost[reachable, best]) best = j;
        path[reachable] = best;
        for (int k = reachable; k > 0; k--) path[k - 1] = from[k, path[k]];
        return reachable;
    }

    bool Crosses(int option) => direction * CellLateral(options[option]) - halfWidth < -0.05f;

    bool UsesOncomingLane(int reachable, out float lo, out float hi)
    {
        int first = -1, last = -1;
        for (int k = 0; k <= reachable; k++)
        {
            if (!Crosses(path[k])) continue;
            if (first < 0) first = k;
            last = k;
        }
        float a = station + direction * (first - reach) * Step, b = station + direction * (last + reach) * Step;
        lo = Mathf.Min(a, b);
        hi = Mathf.Max(a, b);
        return first >= 0;
    }

    /// <summary>Reserves the stretch of the oncoming lane this car needs, if no oncoming car is in it or driving toward it.</summary>
    bool Reserve(float lo, float hi)
    {
        lo -= waitBack;
        hi += waitBack;
        bool holding = passing != null;
        if (holding)
        {
            lo = Mathf.Min(lo, passing.start);
            hi = Mathf.Max(hi, passing.end);
        }
        float exit = halfLength * 2f + gap;
        float aheadLo = direction < 0 ? lo - exit : lo, aheadHi = direction > 0 ? hi + exit : hi;
        bool free = !cars.Any(other => other.direction != direction && Overlap(other.station - other.halfLength - (other.velocity > 0.3f ? 12f : 0f), other.station + other.halfLength + (other.velocity > 0.3f ? 12f : 0f), lo, hi))
            && !cars.Any(other => other != this && other.direction == direction && other.velocity < 0.3f && Overlap(other.station - other.halfLength, other.station + other.halfLength, aheadLo, aheadHi))
            && !zones.Any(z => z != passing && Overlap(z.start, z.end, aheadLo, aheadHi) && Conflicts(z));
        if (!free) return holding;

        if (passing == null)
        {
            passing = new Zone { dynamic = true };
            zones.Add(passing);
        }
        passing.start = lo;
        passing.end = hi;
        passing.claims.Add(this);
        return true;
    }

    void Mark(float s0, float s1, float l0, float l1)
    {
        int mask = CellMask(l0 - Cell * 0.5f, l1 + Cell * 0.5f);
        if (mask == 0) return;
        for (int k = 0; k < occupied.Length; k++)
        {
            float s = station + direction * (k - reach) * Step;
            if (s >= s0 - Step * 0.5f && s <= s1 + Step * 0.5f) occupied[k] |= mask;
        }
    }

    float ZoneDistance()
    {
        float nearest = float.PositiveInfinity;
        float front = station + direction * halfLength, rear = station - direction * halfLength;
        foreach (Zone z in zones)
        {
            float entry = direction > 0 ? z.start - front : front - z.end;
            bool inside = Overlap(Mathf.Min(front, rear), Mathf.Max(front, rear), z.start, z.end);
            if (!inside && entry < 0f)
            {
                z.claims.Remove(this);
                continue;
            }
            if (z.claims.Contains(this) || (inside && !z.dynamic))
            {
                z.claims.Add(this);
                continue;
            }
            if (inside || entry > planDistance) continue;
            float exit = halfLength * 2f + gap + waitBack;
            float afterLo = direction > 0 ? z.end : z.start - exit, afterHi = direction > 0 ? z.end + exit : z.start;
            if (Conflicts(z) || zones.Any(o => o != z && Conflicts(o) && Overlap(o.start, o.end, afterLo, afterHi))) nearest = Mathf.Min(nearest, entry - waitBack);
            else if (!z.dynamic) z.claims.Add(this);
        }
        zones.RemoveAll(z => z.dynamic && z.claims.Count == 0);
        if (passing != null && !passing.claims.Contains(this)) passing = null;
        return nearest;
    }

    bool Conflicts(Zone z) => z.claims.Any(c => c != this && (z.exclusive || c.direction != direction));

    float CarDistance()
    {
        float nearest = float.PositiveInfinity;
        foreach (CarDriver other in cars)
        {
            if (other == this || other.direction != direction) continue;
            float along = (other.station - station) * direction;
            if (along <= 0f || along > 40f) continue;
            along = Mathf.Min(along, Vector3.Distance(Flat(body.position), Flat(other.body.position)));
            if (!Overlap(LateralMin, LateralMax, other.LateralMin, other.LateralMax)) continue;
            nearest = Mathf.Min(nearest, along - halfLength - other.halfLength - gap);
        }
        return nearest;
    }

    float TurnObstacleDistance()
    {
        float length = TurnLength();
        for (float k = halfLength; k <= halfLength + 6f; k += Step * 0.5f)
        {
            float u = turn + k / length * Mathf.PI;
            if (u > Mathf.PI) break;
            float s = TurnStation(u), l = TurnLateral(u);
            if (Blocked(s - Step * 0.5f, s + Step * 0.5f, l - halfWidth, l + halfWidth)) return k - halfLength - 1f;
        }
        return float.PositiveInfinity;
    }

    float TurnReach => laneOffset * 2.7f;
    float TurnLength() => Mathf.PI * (laneOffset + TurnReach) * 0.5f;
    float TurnStation(float u) => (direction > 0 ? RoadLength : 0f) + direction * Mathf.Sin(u) * TurnReach;
    float TurnLateral(float u) => Preferred * Mathf.Cos(u);

    float StopSpeed(float distance) => Mathf.Sqrt(2f * braking * 0.5f * Mathf.Max(0f, distance));

    float Accelerate(float limit, float dt) =>
        Mathf.MoveTowards(velocity, limit, (limit > velocity ? acceleration : braking) * dt);

    static bool Blocked(float s0, float s1, float l0, float l1)
    {
        int cells = CellMask(l0 - 0.1f, l1 + 0.1f);
        for (int i = Mathf.Max(0, Mathf.FloorToInt(s0 / Step)); i <= Mathf.Min(blocked.Length - 1, Mathf.CeilToInt(s1 / Step)); i++)
            if ((blocked[i] & cells) != 0) return true;
        foreach (Mover m in movers)
            if (m.collider && m.collider.enabled && Overlap(m.station - m.halfLong, m.station + m.halfLong, s0, s1) && Overlap(m.lateral - m.halfLat, m.lateral + m.halfLat, l0, l1))
                return true;
        return false;
    }

    static int CellMask(float l0, float l1)
    {
        int mask = 0;
        for (int j = 0; j < CellCount; j++)
            if (CellLateral(j) >= l0 && CellLateral(j) <= l1) mask |= 1 << j;
        return mask;
    }

    static float CellLateral(int j) => (j - CellCount / 2) * Cell;

    static bool Overlap(float a0, float a1, float b0, float b1) => a0 <= b1 && b0 <= a1;

    void BuildRoad()
    {
        List<Vector3> points = Centerline(out List<Vector3> corners);
        List<Vector3> dense = new() { points[0] };
        float need = Step;
        for (int i = 1; i < points.Count; i++)
        {
            Vector3 a = points[i - 1];
            float left = Vector3.Distance(a, points[i]);
            while (left >= need)
            {
                a = Vector3.MoveTowards(a, points[i], need);
                dense.Add(a);
                left -= need;
                need = Step;
            }
            need -= left;
        }
        centre = dense.ToArray();
        tangent = centre.Select((_, i) => (centre[Mathf.Min(i + 1, centre.Length - 1)] - centre[Mathf.Max(i - 1, 0)]).normalized).ToArray();

        float half = tileSize * 0.5f + 1f;
        List<Zone> spots = corners.Select(c => Nearest(c, -1) * Step).Select(s => new Zone { start = s - half, end = s + half }).ToList();
        spots.Insert(0, new Zone { start = -half, end = half, exclusive = true });
        spots.Add(new Zone { start = RoadLength - half, end = RoadLength + half, exclusive = true });
        zones.Clear();
        foreach (Zone z in spots)
        {
            if (zones.Count > 0 && z.start - zones[^1].end < tileSize * 1.4f)
            {
                zones[^1].end = z.end;
                zones[^1].exclusive |= z.exclusive;
            }
            else zones.Add(z);
        }

        Physics.SyncTransforms();
        blocked = new int[centre.Length];
        Vector3 halfExtents = new(Cell * 0.5f, 1.35f, Step * 0.5f);
        for (int i = 0; i < centre.Length; i++)
        {
            Quaternion along = Quaternion.LookRotation(tangent[i]);
            for (int j = 0; j < CellCount; j++)
            {
                Vector3 box = centre[i] + Normal(i) * CellLateral(j) + Vector3.up * (height + 1.6f);
                int count = Physics.OverlapBoxNonAlloc(box, halfExtents, hits, along, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < count; h++)
                    if (IsObstacle(hits[h]) && !IsMoving(hits[h])) blocked[i] |= 1 << j;
            }
        }

        movers.Clear();
        foreach (Collider c in FindObjectsByType<Collider>())
            if (!c.isTrigger && IsObstacle(c) && IsMoving(c)) movers.Add(new Mover { collider = c });
    }

    bool IsObstacle(Collider c) =>
        c is not TerrainCollider && c is not CharacterController && !c.transform.IsChildOf(streets)
        && !c.GetComponentInParent<CarDriver>() && !c.GetComponentInParent<WagonHitch>();

    static bool IsMoving(Collider c) =>
        c.attachedRigidbody && !c.attachedRigidbody.isKinematic;

    static void UpdateMovers()
    {
        if (Mathf.Approximately(moversUpdated, Time.fixedTime)) return;
        moversUpdated = Time.fixedTime;
        foreach (Mover m in movers)
        {
            if (!m.collider) continue;
            Bounds b = m.collider.bounds;
            m.index = Nearest(b.center, m.index);
            Project(b.center, m.index, out m.station, out m.lateral);
            Vector3 t = tangent[m.index];
            m.halfLong = Mathf.Abs(b.extents.x * t.x) + Mathf.Abs(b.extents.z * t.z);
            m.halfLat = Mathf.Abs(b.extents.x * t.z) + Mathf.Abs(b.extents.z * t.x);
        }
    }

    static int Nearest(Vector3 point, int hint)
    {
        Vector3 p = Flat(point);
        if (hint >= 0)
        {
            int i = hint;
            while (i + 1 < centre.Length && (centre[i + 1] - p).sqrMagnitude < (centre[i] - p).sqrMagnitude) i++;
            while (i > 0 && (centre[i - 1] - p).sqrMagnitude < (centre[i] - p).sqrMagnitude) i--;
            if ((centre[i] - p).sqrMagnitude < 64f) return i;
        }
        int best = 0;
        for (int i = 1; i < centre.Length; i++)
            if ((centre[i] - p).sqrMagnitude < (centre[best] - p).sqrMagnitude) best = i;
        return best;
    }

    static void Project(Vector3 point, int i, out float s, out float l)
    {
        Vector3 offset = Flat(point) - centre[i];
        s = i * Step + Vector3.Dot(offset, tangent[i]);
        l = Vector3.Dot(offset, Normal(i));
    }

    static Vector3 Position(float s, float l)
    {
        int i = Index(s);
        return centre[i] + tangent[i] * (s - i * Step) + Normal(i) * l;
    }

    static int Index(float s) => Mathf.Clamp(Mathf.RoundToInt(s / Step), 0, centre.Length - 1);

    List<Vector3> Centerline(out List<Vector3> corners)
    {
        List<Vector3> tiles = streets.Cast<Transform>().Where(t => t.name.Contains("Road")).Select(t => Flat(t.position)).ToList();
        List<Vector3> order = new();
        Vector3 tile = tiles.First(t => tiles.Count(o => Adjacent(t, o)) == 1);
        while (true)
        {
            order.Add(tile);
            tiles.Remove(tile);
            int next = tiles.FindIndex(t => Adjacent(t, tile));
            if (next < 0) break;
            tile = tiles[next];
        }

        corners = order.Where((t, i) => i > 0 && i < order.Count - 1 && t - order[i - 1] != order[i + 1] - t).ToList();
        List<Vector3> points = new() { order[0] };
        for (int i = 1; i < order.Count - 1; i++)
        {
            Vector3 entry = (order[i - 1] + order[i]) / 2f, exit = (order[i] + order[i + 1]) / 2f;
            for (int step = 0; step < 10; step++)
            {
                float t = step / 10f;
                points.Add(Vector3.Lerp(Vector3.Lerp(entry, order[i], t), Vector3.Lerp(order[i], exit, t), t));
            }
        }
        points.Add(order[^1]);
        return points;
    }

    bool Adjacent(Vector3 a, Vector3 b)
    {
        float distance = Vector3.Distance(a, b);
        return distance > 0.1f && distance < tileSize * 1.1f;
    }

    static Vector3 Normal(int i) => Vector3.Cross(Vector3.up, tangent[i]);

    static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
}
