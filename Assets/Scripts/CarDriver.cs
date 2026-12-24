using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Drives the car along the road tiles under Streets. It keeps right, plans a path around things in the road,
/// keeps a gap to any car in its path, and U-turns at each dead end early enough to stay off the sidewalk past it.
/// Traffic law: cars heading to the orphanage always have the right of way. Cars heading to the bakery wait
/// before each corner and each obstacle while an orphanage-bound car is in it or coming to it. A corner counts
/// only if a car that turns there swings wider than its lane; an obstacle counts only if the lane left beside
/// it is too narrow, and on a bend a car needs more room.
/// Only one car at a time uses a dead end.
/// Exceptions: a car already in the oncoming lane finishes its pass; a bakery-bound car may go on past an
/// orphanage-bound car that is stopped and waiting; a car that stands in the path of a car with the
/// right of way backs up out of its way; a waiting car backs out of the stretch an oncoming car needs to pass an
/// obstacle; and a car that blocks a reversing car backs up too.
/// Last resort: a car stuck for jamTime seconds, not waiting for the right of way, may drive on the sidewalk
/// around obstacles and stopped cars, unless an NPC is near.
/// Cars stop for any Pedestrian in their path. A stopped car carves the NavMesh, so people walk around it.
/// A car that hits the dog or the wagon honks its horn at hornPitch; a lower pitch makes a big car sound deeper.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarDriver : MonoBehaviour
{
    const float Step = 1f;
    const float Cell = 0.25f;
    const int CellCount = 49;
    const int ShiftCells = 2;
    const float PedestrianRadius = 0.75f;
    const float PedestrianGap = 0.5f;

    [SerializeField] Transform streets;
    [SerializeField] Transform orphanage;
    [SerializeField] float speed = 6f;
    [SerializeField] float laneOffset = 1.875f;
    [SerializeField] float tileSize = 10f;
    [SerializeField] float yawOffset = 180f;
    [SerializeField] float roadHalfWidth = 3.75f;
    [SerializeField] float sidewalkHalfWidth = 5.75f;
    [SerializeField] float jamTime = 3f;
    [SerializeField] float planDistance = 25f;
    [SerializeField] float gap = 2f;
    [SerializeField] float waitBack = 4f;
    [SerializeField] float acceleration = 3f;
    [SerializeField] float braking = 8f;
    [SerializeField] AudioClip horn;
    [SerializeField, Range(0.5f, 1.5f)] float hornPitch = 1f;
    [SerializeField, Range(0f, 1f)] float hornVolume = 1f;

    class Mover
    {
        public Collider collider;
        public int index = -1;
        public float station, lateral, halfLong, halfLat;
    }

    class Zone
    {
        public float start, end;
        public bool exclusive, corner;
    }

    struct Box
    {
        public Vector3 centre, forward;
        public float halfLength, halfWidth;

        public Vector3 Side => Vector3.Cross(Vector3.up, forward);
        public float Radius(Vector3 axis) =>
            halfLength * Mathf.Abs(Vector3.Dot(forward, axis)) + halfWidth * Mathf.Abs(Vector3.Dot(Side, axis));
    }

    static Vector3[] centre, tangent;
    static float[] bend;
    static long[] blocked;
    static readonly List<CarDriver> cars = new();
    static readonly List<Mover> movers = new();
    static readonly List<Zone> zones = new();
    static readonly Collider[] hits = new Collider[16];
    static readonly List<Vector4> obstacleSpans = new();
    static readonly List<CarDriver> nearCars = new();
    static readonly List<Box> nearBoxes = new();
    static readonly List<Vector3> nearPeople = new();
    static GameObject[] npcs = { };
    static float moversUpdated;
    static int orphanageDirection;

    Rigidbody body;
    AudioSource hornSource;
    Vector3 startPosition;
    Quaternion startRotation;
    float halfLength, halfWidth, height;
    float station, lateral, targetLateral, velocity;
    float turn = -1f;
    int direction = 1;
    readonly Zone pass = new(), obstacle = new();
    bool crossing, held, detour, passBlocked;
    float backedUntil, stuckTime;
    CarDriver yieldingTo, backBlockedBy;
    int reach, horizon, planned = -1;
    int[] options, path;
    long[] bodyMasks, occupied, bodyOccupied;
    float[,] cost;
    int[,] from;

    float Preferred => laneOffset * direction;
    public static bool RoadReady => centre != null;
    public static float RoadLength => (centre.Length - 1) * Step;
    bool Priority => direction == (orphanageDirection == 0 ? 1 : orphanageDirection);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearRoad()
    {
        centre = null;
        cars.Clear();
        movers.Clear();
        zones.Clear();
        moversUpdated = -1f;
        orphanageDirection = 0;
    }

    void Start()
    {
        body = GetComponent<Rigidbody>();
        hornSource = gameObject.AddComponent<AudioSource>();
        hornSource.playOnAwake = false;
        hornSource.clip = horn;
        hornSource.pitch = hornPitch;
        hornSource.volume = hornVolume;
        hornSource.spatialBlend = 0.5f;
        hornSource.minDistance = 10f;
        hornSource.maxDistance = 35f;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        height = transform.position.y;

        Vector3 heading = transform.rotation * Quaternion.Euler(0f, -yawOffset, 0f) * Vector3.forward;
        Bounds bounds = new(transform.position, Vector3.zero);
        foreach (Renderer part in GetComponentsInChildren<Renderer>()) bounds.Encapsulate(part.bounds);
        halfLength = Mathf.Abs(bounds.extents.x * heading.x) + Mathf.Abs(bounds.extents.z * heading.z);
        halfWidth = Mathf.Abs(bounds.extents.x * heading.z) + Mathf.Abs(bounds.extents.z * heading.x);
        NavMeshObstacle obstacle = gameObject.AddComponent<NavMeshObstacle>();
        obstacle.carving = true;
        obstacle.center = transform.InverseTransformPoint(bounds.center);
        obstacle.size = Vector3.Scale(new Vector3(halfWidth * 2f, bounds.size.y, halfLength * 2f),
            new Vector3(1f / transform.lossyScale.x, 1f / transform.lossyScale.y, 1f / transform.lossyScale.z));

        if (centre == null) BuildRoad();

        float limit = sidewalkHalfWidth - halfWidth + 0.01f;
        options = Enumerable.Range(0, CellCount).Where(j => Mathf.Abs(CellLateral(j)) <= limit).ToArray();
        bodyMasks = options.Select(j => CellMask(CellLateral(j) - halfWidth, CellLateral(j) + halfWidth)).ToArray();
        reach = Mathf.CeilToInt(halfLength / Step);
        horizon = Mathf.CeilToInt(planDistance / Step);
        occupied = new long[horizon + reach * 2 + 1];
        bodyOccupied = new long[horizon + 1];
        path = new int[horizon + 1];
        cost = new float[horizon + 1, options.Length];
        from = new int[horizon + 1, options.Length];

        startPosition = transform.position;
        startRotation = transform.rotation;
        Place();
        if (orphanage && orphanageDirection == 0)
        {
            Project(orphanage.position, Nearest(orphanage.position, -1), out float orphanageStation, out _);
            orphanageDirection = orphanageStation > RoadLength * 0.5f ? 1 : -1;
        }
        cars.Add(this);
    }

    /// <summary>Puts the car back where it stood when the scene loaded, standing still. The route flyover calls it when it ends.</summary>
    public void Restart()
    {
        if (!body) return;
        transform.SetPositionAndRotation(startPosition, startRotation);
        body.position = startPosition;
        body.rotation = startRotation;
        velocity = stuckTime = backedUntil = 0f;
        turn = -1f;
        planned = -1;
        detour = held = crossing = passBlocked = false;
        yieldingTo = backBlockedBy = null;
        Place();
    }

    void Place()
    {
        Vector3 heading = transform.rotation * Quaternion.Euler(0f, -yawOffset, 0f) * Vector3.forward;
        int index = Nearest(transform.position, -1);
        Project(transform.position, index, out station, out lateral);
        direction = Vector3.Dot(heading, tangent[index]) >= 0f ? 1 : -1;
        targetLateral = Preferred;
    }

    void OnDestroy() => cars.Remove(this);

    void FixedUpdate()
    {
        UpdateMovers();
        float dt = Time.fixedDeltaTime;
        float wait = WaitDistance();
        held = wait < 1f || (yieldingTo && yieldingTo.held);
        stuckTime = velocity < 0.3f && !held && Time.time >= backedUntil ? stuckTime + dt : 0f;
        if (Time.time < backedUntil) wait = 0f;
        float limit = Mathf.Min(speed, StopSpeed(Mathf.Min(CarDistance(), wait)));
        float previousStation = station, previousLateral = lateral;

        backBlockedBy = null;
        if (turn < 0f && InTheWay() && BackUp(dt))
        {
            velocity = 0f;
            backedUntil = Time.time + 2f;
        }
        else if (turn >= 0f)
        {
            limit = Mathf.Min(limit, StopSpeed(TurnObstacleDistance()));
            velocity = Accelerate(limit, dt);
            turn += velocity * dt / TurnLength() * Mathf.PI;
            if (turn >= Mathf.PI)
            {
                turn = -1f;
                direction = -direction;
                station = direction > 0 ? TurnInset : RoadLength - TurnInset;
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
            if (direction > 0 ? station >= RoadLength - TurnInset : station <= TurnInset)
            {
                station = direction > 0 ? RoadLength - TurnInset : TurnInset;
                turn = 0f;
                planned = -1;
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
        int start = 0;
        for (int j = 1; j < options.Length; j++)
            if (Mathf.Abs(CellLateral(options[j]) - lateral) < Mathf.Abs(CellLateral(options[start]) - lateral)) start = j;
        detour = !NpcNear() && (detour || stuckTime >= jamTime || OffRoad(start));
        if (detour)
            foreach (CarDriver c in cars)
                if (c != this && c.velocity < 0.3f)
                    Mark(c.station - c.halfLength, c.station + c.halfLength, c.lateral - c.halfWidth, c.lateral + c.halfWidth);
        for (int k = 0; k < occupied.Length; k++)
        {
            float s = station + direction * (k - reach) * Step;
            for (int n = Mathf.CeilToInt(Swing(s, s) / Cell); n > 0; n--) occupied[k] |= occupied[k] << 1 | occupied[k] >> 1;
        }
        for (int k = 0; k <= horizon; k++)
        {
            bodyOccupied[k] = 0;
            for (int b = k; b <= k + reach * 2; b++) bodyOccupied[k] |= occupied[b];
        }

        int reachable = Solve(start, false);
        bool uses = UsesOncomingLane(reachable, out float lo, out float hi);
        pass.start = lo - waitBack;
        pass.end = hi + waitBack;
        crossing = uses && (direction * lateral - halfWidth < -0.05f || MayPass(pass.start, pass.end));
        passBlocked = uses && !crossing;
        if (uses && !crossing) reachable = Solve(start, true);
        planned = reachable;
        if (detour && !OffRoad(start))
        {
            bool off = false;
            for (int k = 0; k <= reachable && !off; k++) off = OffRoad(path[k]);
            detour = off;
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
        for (int side = -1; side <= 1; side += 2)
            for (int j = start + side; j >= 0 && j < options.Length && (bodyOccupied[0] & bodyMasks[j]) == 0 && !Closed(j, ownSideOnly); j += side)
                cost[0, j] = Mathf.Abs(j - start) * 10f;

        int reachable = 0;
        for (int k = 1; k <= horizon; k++)
        {
            bool any = false;
            for (int j = 0; j < options.Length; j++)
            {
                cost[k, j] = float.PositiveInfinity;
                if ((bodyOccupied[k] & bodyMasks[j]) != 0 || Closed(j, ownSideOnly)) continue;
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

    bool Closed(int option, bool ownSideOnly) => (ownSideOnly && Crosses(option)) || (!detour && OffRoad(option));

    bool OffRoad(int option) => Mathf.Abs(CellLateral(options[option])) + halfWidth > roadHalfWidth + 0.05f;

    bool NpcNear()
    {
        Vector3 me = Flat(body.position);
        foreach (GameObject n in npcs)
            if (n && (Flat(n.transform.position) - me).sqrMagnitude < planDistance * planDistance) return true;
        return false;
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

    /// <summary>The car may use the oncoming lane if no oncoming car is in that stretch and it can get back into its own lane after it.</summary>
    bool MayPass(float lo, float hi)
    {
        float exit = halfLength * 2f + gap;
        float aheadLo = direction < 0 ? lo - exit : lo, aheadHi = direction > 0 ? hi + exit : hi;
        foreach (CarDriver c in cars)
            if (c.direction != direction ? c.Inside(lo, hi) : c != this && c.velocity < 0.3f && c.Inside(aheadLo, aheadHi)) return false;
        return true;
    }

    void Mark(float s0, float s1, float l0, float l1)
    {
        long mask = CellMask(l0 - Cell * 0.5f, l1 + Cell * 0.5f);
        if (mask == 0) return;
        for (int k = 0; k < occupied.Length; k++)
        {
            float s = station + direction * (k - reach) * Step;
            if (s >= s0 - Step * 0.5f && s <= s1 + Step * 0.5f) occupied[k] |= mask;
        }
    }

    /// <summary>Returns how far the car may drive before it must wait for the right of way.</summary>
    float WaitDistance()
    {
        float nearest = float.PositiveInfinity;
        float front = station + direction * halfLength;
        bool priority = Priority;
        foreach (Zone z in zones)
            if (!priority || z.exclusive) Check(z);
        if (priority)
        {
            foreach (CarDriver c in cars)
                if (c.crossing && !c.Priority) Check(c.pass);
            return nearest;
        }
        foreach (Vector4 o in obstacleSpans) CheckObstacle(o);
        foreach (Mover m in movers)
            if (m.collider && m.collider.enabled && Mathf.Abs(m.lateral) - m.halfLat < roadHalfWidth)
                CheckObstacle(new Vector4(m.station - m.halfLong, m.station + m.halfLong, m.lateral - m.halfLat, m.lateral + m.halfLat));
        return nearest;

        void Check(Zone z)
        {
            float entry = direction > 0 ? z.start - front : front - z.end;
            if (entry >= 0f && entry <= planDistance && MustWait(z)) nearest = Mathf.Min(nearest, entry - waitBack);
        }

        void CheckObstacle(Vector4 o)
        {
            if (!Narrows(o)) return;
            float clear = halfLength * 2f + waitBack;
            obstacle.start = o.x - clear;
            obstacle.end = o.y + clear;
            Check(obstacle);
        }
    }

    /// <summary>
    /// A dead end takes one car at a time. An orphanage-bound car waits only for a bakery-bound car that is
    /// already going around an obstacle in its lane. A bakery-bound car waits while an orphanage-bound car is
    /// in the stretch or driving toward it, or while a stopped car would leave it no room past the stretch.
    /// </summary>
    bool MustWait(Zone z)
    {
        if (z.exclusive)
        {
            foreach (CarDriver c in cars)
                if (c != this && c.Inside(z.start, z.end)) return true;
            return false;
        }
        if (Priority) return true;
        float lo = direction > 0 ? z.start : z.start - planDistance, hi = direction > 0 ? z.end + planDistance : z.end;
        float exit = halfLength * 2f + gap + waitBack;
        float afterLo = direction > 0 ? z.end : z.start - exit, afterHi = direction > 0 ? z.end + exit : z.start;
        bool tight = !z.corner || TooWide(z);
        foreach (CarDriver c in cars)
            if (c.Priority && !c.held && (tight || c.TooWide(z)) && (c.Inside(z.start, z.end) || (c.velocity > 0.3f && c.Inside(lo, hi)))) return true;
        if (!tight) return false;
        foreach (CarDriver c in cars)
            if (c != this && c.direction == direction && c.velocity < 1f && c.Inside(afterLo, afterHi)) return true;
        return false;
    }

    bool TooWide(Zone z) => halfWidth * 2f + Swing(z.start, z.end) > roadHalfWidth - Cell;

    /// <summary>How much wider than the car its body sweeps where the road bends, from the tightest bend under it.</summary>
    float Swing(float s0, float s1)
    {
        float k = 0f;
        for (int i = Index(Mathf.Min(s0, s1) - halfLength); i <= Index(Mathf.Max(s0, s1) + halfLength); i++) k = Mathf.Max(k, bend[i]);
        return halfLength * halfLength * k / (2f * Mathf.Max(0.3f, 1f - laneOffset * k));
    }

    /// <summary>True if the obstacle leaves a lane too narrow for a car, so that a car must use the oncoming lane to get past.</summary>
    bool Narrows(Vector4 o)
    {
        float room = halfWidth * 2f + Cell * 2f + Swing(o.x, o.y);
        return LaneRoom(o.z, o.w, 0f, roadHalfWidth) < room || LaneRoom(o.z, o.w, -roadHalfWidth, 0f) < room;
    }

    static float LaneRoom(float l0, float l1, float lo, float hi) =>
        l1 <= lo || l0 >= hi ? hi - lo : Mathf.Max(l0 - lo, hi - l1, 0f);

    bool Inside(float lo, float hi) => Overlap(station - halfLength, station + halfLength, lo, hi);

    public void Honk()
    {
        if (horn && !hornSource.isPlaying) hornSource.Play();
    }

    public static bool CarComing(Vector3 point, float radius)
    {
        foreach (CarDriver c in cars)
            if (c.velocity > 0.3f && (Flat(c.body.position) - Flat(point)).sqrMagnitude < radius * radius) return true;
        return false;
    }

    /// <summary>Slides the car's real footprint along its own path and returns the free distance before it touches any car or pedestrian, whatever its heading.</summary>
    float CarDistance()
    {
        yieldingTo = null;
        Box me = Footprint();
        float range = planDistance * 2f + sidewalkHalfWidth * 2f + halfLength + halfWidth;
        nearCars.Clear();
        nearBoxes.Clear();
        foreach (CarDriver other in cars)
        {
            if (other == this) continue;
            Box them = other.Footprint();
            float r = range + other.halfLength + other.halfWidth;
            if ((them.centre - me.centre).sqrMagnitude > r * r || (Overlaps(me, them) && Vector3.Dot(them.centre - me.centre, me.forward) < 0f)) continue;
            nearCars.Add(other);
            nearBoxes.Add(them);
        }
        nearPeople.Clear();
        float people = range + PedestrianRadius * 2f;
        foreach (Pedestrian p in Pedestrian.All)
        {
            Vector3 at = Flat(p.transform.position);
            if ((at - me.centre).sqrMagnitude <= people * people) nearPeople.Add(at);
        }
        if (nearCars.Count == 0 && nearPeople.Count == 0) return float.PositiveInfinity;

        float stride = Step * 0.5f;
        for (float d = stride; d <= planDistance; d += stride)
        {
            if (!PoseAhead(d, out Vector3 at, out Vector3 heading)) break;
            Box ahead = new() { centre = at, forward = heading, halfLength = halfLength, halfWidth = halfWidth };
            for (int i = 0; i < nearBoxes.Count; i++)
            {
                if (!Overlaps(ahead, nearBoxes[i])) continue;
                yieldingTo = nearCars[i];
                return d - stride - gap;
            }
            foreach (Vector3 person in nearPeople)
                if (Overlaps(ahead, new Box { centre = person, forward = Vector3.forward, halfLength = PedestrianRadius, halfWidth = PedestrianRadius }))
                    return d - stride - PedestrianGap;
        }
        return float.PositiveInfinity;
    }

    bool InTheWay()
    {
        if (velocity >= 0.3f) return false;
        foreach (CarDriver c in cars)
            if (c.backBlockedBy == this
                || (c.direction != direction && c.yieldingTo == this && c.Outranks(this))
                || (held && c.direction != direction && c.passBlocked && Inside(c.pass.start, c.pass.end)))
                return true;
        return false;
    }

    /// <summary>Reverses a little along the lane, if nothing is behind the car.</summary>
    bool BackUp(float dt)
    {
        float back = station - direction * dt;
        float rear = station - direction * halfLength, clear = rear - direction * gap;
        if (back < 0f || back > RoadLength) return false;
        if (Blocked(Mathf.Min(rear, clear), Mathf.Max(rear, clear), lateral - halfWidth, lateral + halfWidth)) return false;
        Box me = Footprint(), behind = me;
        behind.centre = Position(station - direction * gap, lateral);
        foreach (CarDriver c in cars)
        {
            if (c == this) continue;
            Box them = c.Footprint();
            if (!Overlaps(behind, them) || Vector3.Dot(them.centre - me.centre, me.forward) >= 0f) continue;
            backBlockedBy = c;
            return false;
        }
        station = back;
        return true;
    }

    bool Outranks(CarDriver other) => Priority != other.Priority ? Priority : cars.IndexOf(this) < cars.IndexOf(other);

    Box Footprint() => new()
    {
        centre = Flat(body.position),
        forward = Flat(body.rotation * Quaternion.Euler(0f, -yawOffset, 0f) * Vector3.forward).normalized,
        halfLength = halfLength,
        halfWidth = halfWidth
    };

    bool PoseAhead(float d, out Vector3 at, out Vector3 heading)
    {
        float s, l, ds = direction, dl = 0f;
        if (turn >= 0f)
        {
            float u = turn + d / TurnLength() * Mathf.PI;
            s = TurnStation(u);
            l = TurnLateral(u);
            ds = direction * Mathf.Cos(u);
            dl = -Preferred * Mathf.Sin(u) / TurnReach;
            if (u > Mathf.PI) s = float.NaN;
        }
        else
        {
            s = station + direction * d;
            l = planned >= 0 ? CellLateral(options[path[Mathf.Min(Mathf.RoundToInt(d / Step), planned)]]) : lateral;
            if (s < 0f || s > RoadLength) s = float.NaN;
        }
        at = heading = default;
        if (float.IsNaN(s)) return false;
        int i = Index(s);
        at = Position(s, l);
        heading = (tangent[i] * ds + Normal(i) * dl).normalized;
        return true;
    }

    static bool Overlaps(Box a, Box b)
    {
        Vector3 d = b.centre - a.centre;
        return !Apart(a, b, d, a.forward) && !Apart(a, b, d, a.Side) && !Apart(a, b, d, b.forward) && !Apart(a, b, d, b.Side);
    }

    static bool Apart(Box a, Box b, Vector3 d, Vector3 axis) =>
        Mathf.Abs(Vector3.Dot(d, axis)) > a.Radius(axis) + b.Radius(axis);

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
    float TurnInset => Mathf.Max(0f, TurnReach + halfLength + PedestrianRadius - roadHalfWidth);
    float TurnLength() => Mathf.PI * (laneOffset + TurnReach) * 0.5f;
    float TurnStation(float u) => (direction > 0 ? RoadLength - TurnInset : TurnInset) + direction * Mathf.Sin(u) * TurnReach;
    float TurnLateral(float u) => Preferred * Mathf.Cos(u);

    float StopSpeed(float distance) => Mathf.Sqrt(2f * braking * 0.5f * Mathf.Max(0f, distance));

    float Accelerate(float limit, float dt) =>
        Mathf.MoveTowards(velocity, limit, (limit > velocity ? acceleration : braking) * dt);

    static bool Blocked(float s0, float s1, float l0, float l1)
    {
        long cells = CellMask(l0 - 0.1f, l1 + 0.1f);
        for (int i = Mathf.Max(0, Mathf.FloorToInt(s0 / Step)); i <= Mathf.Min(blocked.Length - 1, Mathf.CeilToInt(s1 / Step)); i++)
            if ((blocked[i] & cells) != 0) return true;
        foreach (Mover m in movers)
            if (m.collider && m.collider.enabled && Overlap(m.station - m.halfLong, m.station + m.halfLong, s0, s1) && Overlap(m.lateral - m.halfLat, m.lateral + m.halfLat, l0, l1))
                return true;
        return false;
    }

    static long CellMask(float l0, float l1)
    {
        long mask = 0;
        for (int j = 0; j < CellCount; j++)
            if (CellLateral(j) >= l0 && CellLateral(j) <= l1) mask |= 1L << j;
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
        bend = centre.Select((_, i) => Vector3.Angle(tangent[Mathf.Max(i - 1, 0)], tangent[Mathf.Min(i + 1, centre.Length - 1)]) * Mathf.Deg2Rad / (2f * Step)).ToArray();

        float half = tileSize * 0.5f + 1f;
        List<Zone> spots = corners.Select(c => Nearest(c, -1) * Step).Select(s => new Zone { start = s - half, end = s + half, corner = true }).ToList();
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
        blocked = new long[centre.Length];
        Vector3 halfExtents = new(Cell * 0.5f, 1.35f, Step * 0.5f);
        for (int i = 0; i < centre.Length; i++)
        {
            Quaternion along = Quaternion.LookRotation(tangent[i]);
            for (int j = 0; j < CellCount; j++)
            {
                Vector3 box = centre[i] + Normal(i) * CellLateral(j) + Vector3.up * (height + 1.6f);
                int count = Physics.OverlapBoxNonAlloc(box, halfExtents, hits, along, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < count; h++)
                    if (IsObstacle(hits[h]) && !IsMoving(hits[h])) blocked[i] |= 1L << j;
            }
        }
        obstacleSpans.Clear();
        long road = CellMask(-roadHalfWidth, roadHalfWidth);
        for (int i = 0; i < blocked.Length; i++)
        {
            if ((blocked[i] & road) == 0) continue;
            int last = i;
            long cells = blocked[i] & road;
            while (last + 1 < blocked.Length && (blocked[last + 1] & road) != 0) cells |= blocked[++last] & road;
            int low = 0, high = CellCount - 1;
            while ((cells & 1L << low) == 0) low++;
            while ((cells & 1L << high) == 0) high--;
            obstacleSpans.Add(new Vector4(i * Step, last * Step, CellLateral(low) - Cell * 0.5f, CellLateral(high) + Cell * 0.5f));
            i = last;
        }

        movers.Clear();
        foreach (Collider c in FindObjectsByType<Collider>())
            if (!c.isTrigger && IsObstacle(c) && IsMoving(c)) movers.Add(new Mover { collider = c });
    }

    bool IsObstacle(Collider c) =>
        c is not TerrainCollider && c is not CharacterController && !c.transform.IsChildOf(streets)
        && !c.GetComponentInParent<CarDriver>() && !c.GetComponentInParent<WagonHitch>() && !c.GetComponentInParent<Pedestrian>();

    static bool IsMoving(Collider c) =>
        c.attachedRigidbody && !c.attachedRigidbody.isKinematic;

    void UpdateMovers()
    {
        if (Mathf.Approximately(moversUpdated, Time.fixedTime)) return;
        moversUpdated = Time.fixedTime;
        npcs = GameObject.FindGameObjectsWithTag("NPC");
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

    public static Vector3 Position(float s, float l)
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
