using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class TreatRunner : MonoBehaviour
{
    struct Trial { public Collectible treat; public Vector3 start, dir; public float jumpAt; public bool jump; public string kind; }
    readonly Queue<Trial> trials = new();
    CharacterController cc; DogController dog;
    Trial cur; string curName; bool running; float vy, t; int before; bool jumped;
    readonly Dictionary<string, string> results = new();

    void Start()
    {
        foreach (var h in FindObjectsByType<CakeHazard>(FindObjectsSortMode.None)) Destroy(h);
        foreach (var c in FindObjectsByType<CarDriver>(FindObjectsSortMode.None)) Destroy(c.gameObject);
        dog = FindFirstObjectByType<DogController>(); dog.enabled = false; cc = dog.GetComponent<CharacterController>();
        var hazards = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("Puddle_") || c.name.StartsWith("Pothole_")).ToList();
        var ramps = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("ConeRamp_")).ToList();
        foreach (var treat in FindObjectsByType<Collectible>(FindObjectsSortMode.None))
        {
            Vector3 p = treat.transform.position; p.y = 0;
            var ramp = ramps.FirstOrDefault(r => Vector3.Distance(Flat(r.position), p) < 6);
            var hz = hazards.FirstOrDefault(h => Vector3.Distance(Flat(h.bounds.center), p) < 0.5f);
            if (treat.name == "Dog Treat (0)") { Add(treat, new Vector3(1, 0, 0), 6, 99, "intro"); continue; }
            if (ramp)
            {
                Vector3 s = ramp.position - ramp.forward * 2; s.y = 0.2f;
                foreach (bool j in new[] { false, true })
                    trials.Enqueue(new Trial { treat = treat, start = s, dir = ramp.forward, jumpAt = 2 + 3.9f, jump = j, kind = "ramp" });
                continue;
            }
            Vector3[] dirs = hz ? new[] { hz.bounds.size.x < hz.bounds.size.z ? Vector3.right : Vector3.forward } : new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            string kind = hz ? "hazard" : "fleas";
            foreach (bool j in new[] { false, true })
                foreach (var d in dirs)
                    foreach (float sign in new[] { 1f, -1f })
                        trials.Enqueue(new Trial { treat = treat, start = p - d * sign * 6 + Vector3.up * 0.3f, dir = d * sign, jumpAt = 6 - 2.4f, jump = j, kind = kind });
        }
        Debug.Log($"TRIALS {trials.Count}");
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    void Add(Collectible c, Vector3 d, float dist, float jumpAt, string kind)
    {
        Vector3 p = c.transform.position; p.y = 0.3f;
        trials.Enqueue(new Trial { treat = c, start = p - d * dist, dir = d, jumpAt = jumpAt, jump = false, kind = kind });
    }

    void Update()
    {
        Time.timeScale = 1;
        if (!running)
        {
            while (trials.Count > 0 && trials.Peek().treat == null) trials.Dequeue();
            if (trials.Count == 0) { Report(); return; }
            cur = trials.Dequeue(); curName = cur.treat.name;
            cc.enabled = false; dog.transform.position = cur.start; dog.transform.rotation = Quaternion.LookRotation(cur.dir); cc.enabled = true;
            vy = -2; t = 0; before = dog.treats; running = true; jumped = false;
            return;
        }
        float dt = Time.deltaTime; t += dt;
        float along = Vector3.Dot(dog.transform.position - cur.start, cur.dir);
        if (cc.isGrounded && vy < 0) vy = -2;
        if (cur.jump && !jumped && cc.isGrounded && along >= cur.jumpAt) { vy = 7; jumped = true; }
        vy += -20 * dt;
        cc.Move((cur.dir * 7.5f + Vector3.up * vy) * dt);
        if (dog.treats > before || t > 1.6f)
        {
            string key = curName;
            string r = $"{cur.kind} {(cur.jump ? "jump" : "run")}={(dog.treats > before ? "GOT" : "miss")}";
            if (!results.ContainsKey(key)) results[key] = "";
            results[key] += " " + r;
            if (dog.treats > before) {  results[key] += cur.jump ? "" : " (no jump needed)"; }
            running = false;
        }
    }

    void Report()
    {
        foreach (var kv in results.OrderBy(k => k.Key)) Debug.Log($"RESULT {kv.Key}:{Summ(kv.Value)}");
        Debug.Log($"DONE {dog.treats}");
        EditorApplication.Exit(0);
        enabled = false;
    }
    static string Summ(string s)
    {
        bool got = s.Contains("GOT"); bool runGot = s.Contains("run=GOT");
        return $" {(got ? "collected" : "NEVER")} {(runGot ? "WITHOUT-JUMP" : "jump-only")} |{s}";
    }
}

public static class TreatProbe
{
    static double start;
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/ButterhillL1.unity");
        start = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup - start > 400) EditorApplication.Exit(1);
        if (!EditorApplication.isPlaying || Time.frameCount < 5) return;
        EditorApplication.update -= Tick;
        EditorApplication.update += Timeout;
        new GameObject("TreatRunner").AddComponent<TreatRunner>();
    }
    static void Timeout() { if (EditorApplication.timeSinceStartup - start > 400) EditorApplication.Exit(1); }
}
