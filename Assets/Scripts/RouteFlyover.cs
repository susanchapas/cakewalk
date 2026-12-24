using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Route flyover at the start of ButterhillL1. It plays only when Pending is set (Emma's letter sets it), so Restart,
/// Retry and Play again skip it. Gameplay is hidden and the dog's input is off while it plays. Each shot is a run of
/// camera pans and one line from Mrs. Crumb. A pan either cuts to its start or continues from where the camera is.
/// The next shot starts when the pans are done and the player has continued the line. After the last shot the screen
/// fades, cars, people and knocked props go back to where they started, gameplay comes back, and it fades in on the dog.
/// </summary>
[RequireComponent(typeof(Camera))]
public class RouteFlyover : MonoBehaviour
{
    public static bool Pending;

    [System.Serializable]
    public class Pan
    {
        public bool cut = true;
        public Vector3 from, lookFrom;
        public Vector3 to, lookTo;
        public float fov = 45;
        public float seconds = 4;
        public bool dropFirst;
        public GameObject[] activate = { };
        public StreetCat dash;
        public Transform dashTo;

        public Pan(bool cut, Vector3 from, Vector3 lookFrom, Vector3 to, Vector3 lookTo, float fov, float seconds, bool dropFirst = false)
        {
            this.dropFirst = dropFirst;
            this.cut = cut;
            this.from = from;
            this.lookFrom = lookFrom;
            this.to = to;
            this.lookTo = lookTo;
            this.fov = fov;
            this.seconds = seconds;
        }
    }

    [System.Serializable]
    public class Shot
    {
        public string name;
        [TextArea] public string line;
        public Pan[] pans;

        public Shot(string name, string line, params Pan[] pans)
        {
            this.name = name;
            this.line = line;
            this.pans = pans;
        }
    }

    [SerializeField] bool alwaysPlay;
    [SerializeField] DialogueBox dialogue;
    [SerializeField] GameObject cutsceneCanvas;
    [SerializeField] CanvasGroup fadeToBlack;
    [SerializeField] float fadeSeconds = .6f;
    [SerializeField] GameObject[] gameplay;
    [SerializeField] Shot[] shots =
    {
        new("Route", "The route is simple, [NAME]! Just follow the road all the way to the orphanage.",
            new Pan(true, new(30, 20, 35), new(60, 0, 35), new(55, 20, 35), new(85, 0, 35), 50, 2),
            new Pan(true, new(165, 35, 75), new(157, 0, 75), new(145, 35, 75), new(137, 0, 75), 50, 2),
            new Pan(true, new(125, 20, 115), new(155, 0, 115), new(145, 20, 115), new(175, 0, 115), 50, 2)),
        new("Puddles", "Be careful with the cake. Potholes and puddles will splash it and knock off a layer.",
            new Pan(true, new(38, 14, 135), new(62, 0, 135), new(58, 14, 135), new(82, 0, 135), 45, 2.5f),
            new Pan(true, new(49, 0.9f, 131.5f), new(52, 0.15f, 134), new(55, 0.9f, 131.5f), new(52.5f, 0.15f, 134), 35, 2),
            new Pan(true, new(67.5f, 0.6f, 137.5f), new(70, 0.15f, 135), new(72.5f, 0.6f, 137.5f), new(70.5f, 0.15f, 135), 35, 2)),
        new("Cats and Cars", "Watch out for cats, birds, people and CARS.",
            new Pan(true, new(100, 20, 35), new(125, 0, 35), new(112, 17, 35), new(136, 0, 35), 45, 2.5f),
            new Pan(true, new(124, 4.5f, 36), new(136, 0.3f, 32), new(128, 4, 36), new(136, 0.3f, 39), 40, 3.5f)),
        new("Fleas", "Stay away from fleas! They slow you down. If you catch them, bump a fire hydrant to wash them off.",
            new Pan(true, new(91, 1.5f, 96.5f), new(95, 0.4f, 92.8f), new(98.5f, 1.5f, 96.5f), new(95, 0.4f, 92.8f), 40, 3),
            new Pan(true, new(80.5f, 1.8f, 93.5f), new(84, 0.8f, 90), new(87.5f, 1.8f, 93.5f), new(84, 0.8f, 90), 40, 3)),
        new("Orphanage Road", "I know this is your first delivery, [NAME], but you can do this.",
            new Pan(true, new(120, 15, 165), new(95, 0, 165), new(40, 10, 166), new(22, 1, 164.5f), 45, 6)),
        new("Emma", "We can't let Emma down.",
            new Pan(false, default, default, new(20.06f, 1.23f, 164.2f), new(18.86f, 1.21f, 164.2f), 30, 5, true))
    };

    Camera cam;
    InputActionMap player;

    void Start()
    {
        cam = GetComponent<Camera>();
        player = InputSystem.actions.FindActionMap("Player");
        if (Pending || alwaysPlay)
            StartCoroutine(Play());
        else
            Finish();
    }

    IEnumerator Play()
    {
        Pending = false;
        SetGameplay(false);
        (Rigidbody body, Vector3 position, Quaternion rotation)[] props = FindObjectsByType<Rigidbody>()
            .Where(b => !b.isKinematic).Select(b => (b, b.position, b.rotation)).ToArray();
        fadeToBlack.alpha = 1;
        Pan first = shots[0].pans[0];
        Snap(first.from, first.lookFrom, first.fov);
        yield return StartCoroutine(Fade(0));

        foreach (Shot shot in shots)
        {
            Coroutine line = StartCoroutine(dialogue.Say("Mrs. Crumb", shot.line));
            foreach (Pan pan in shot.pans)
                yield return StartCoroutine(Move(pan));
            yield return line;
        }

        dialogue.Hide();
        yield return StartCoroutine(Fade(1));
        foreach (CarDriver car in FindObjectsByType<CarDriver>())
            car.Restart();
        FindAnyObjectByType<PedestrianSpawner>()?.Respawn();
        foreach ((Rigidbody body, Vector3 position, Quaternion rotation) in props)
        {
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }
        SetGameplay(true);
        cam.enabled = false;
        yield return StartCoroutine(Fade(0));
        Finish();
    }

    IEnumerator Move(Pan pan)
    {
        foreach (GameObject thing in pan.activate)
            thing.SetActive(true);
        if (pan.dash)
            pan.dash.Dash(pan.dashTo.position);
        if (pan.cut)
            Snap(pan.from, pan.lookFrom, pan.fov);

        Vector3 fromPosition = transform.position;
        Quaternion fromRotation = transform.rotation;
        Quaternion toRotation = Quaternion.LookRotation(pan.lookTo - pan.to);
        float fromFov = cam.fieldOfView;
        Vector3 bend = pan.dropFirst ? new(fromPosition.x, pan.to.y, fromPosition.z) : Vector3.Lerp(fromPosition, pan.to, .5f);
        for (float t = 0; t < 1; t += Time.deltaTime / pan.seconds)
        {
            float eased = Mathf.SmoothStep(0, 1, t);
            transform.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(fromPosition, bend, eased), Vector3.Lerp(bend, pan.to, eased), eased), Quaternion.Slerp(fromRotation, toRotation, eased));
            cam.fieldOfView = Mathf.Lerp(fromFov, pan.fov, eased);
            yield return null;
        }
        Snap(pan.to, pan.lookTo, pan.fov);
    }

    void Snap(Vector3 position, Vector3 look, float fov)
    {
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(look - position));
        cam.fieldOfView = fov;
    }

    void SetGameplay(bool on)
    {
        foreach (GameObject thing in gameplay)
            thing.SetActive(on);
        if (on)
            player.Enable();
        else
            player.Disable();
    }

    void Finish()
    {
        foreach (Shot shot in shots)
            foreach (Pan pan in shot.pans)
                foreach (GameObject thing in pan.activate)
                    thing.SetActive(true);
        cutsceneCanvas.SetActive(false);
        gameObject.SetActive(false);
    }

    IEnumerator Fade(float target)
    {
        while (!Mathf.Approximately(fadeToBlack.alpha, target))
        {
            fadeToBlack.alpha = Mathf.MoveTowards(fadeToBlack.alpha, target, Time.deltaTime / fadeSeconds);
            yield return null;
        }
    }

    void OnDrawGizmosSelected()
    {
        foreach (Shot shot in shots)
            foreach (Pan pan in shot.pans)
            {
                Gizmos.color = Color.cyan;
                if (pan.cut)
                    Gizmos.DrawLine(pan.from, pan.to);
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(pan.to, pan.lookTo);
            }
    }
}
