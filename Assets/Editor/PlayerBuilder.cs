using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds the German Shepherd player at PlayerSpawn and attaches the third-person camera.</summary>
public static class PlayerBuilder
{
    const string Kit = "Assets/Bublisher/3D Stylized Animated Dogs Kit";
    const string DogPrefab = Kit + "/Prefabs/germanshepherd.prefab";
    const int IgnoreRaycast = 2;

    [MenuItem("Cakewalk/Add Player")]
    static void AddToScene()
    {
        var old = GameObject.Find("Player");
        if (old) Undo.DestroyObjectImmediate(old);
        var spawn = GameObject.Find("PlayerSpawn")?.transform;
        var player = Build(spawn ? spawn.position : Vector3.zero, spawn ? spawn.rotation : Quaternion.identity);
        Undo.RegisterCreatedObjectUndo(player, "Add Player");
        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;
    }

    public static GameObject Build(Vector3 position, Quaternion rotation)
    {
        LevelOneBuilder.ConvertMaterials(Kit);
        var player = new GameObject("Player") { layer = IgnoreRaycast };
        player.transform.SetPositionAndRotation(position, rotation);

        var body = player.AddComponent<CharacterController>();
        body.center = Vector3.up * .5f;
        body.height = 1f;
        body.radius = .3f;
        body.stepOffset = .3f;
        body.skinWidth = .02f;

        var dog = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DogPrefab), player.transform);
        dog.transform.SetLocalPositionAndRotation(Vector3.down * body.skinWidth, Quaternion.identity);
        foreach (var t in dog.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = IgnoreRaycast;

        player.AddComponent<DogController>();

        var cam = Camera.main.gameObject;
        if (!cam.TryGetComponent<ThirdPersonCamera>(out var follow)) follow = cam.AddComponent<ThirdPersonCamera>();
        follow.target = player.transform;
        if (!cam.GetComponent<PrimitiveSpawner>()) cam.AddComponent<PrimitiveSpawner>();
        return player;
    }
}
