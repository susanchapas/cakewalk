using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class TmpProbe
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/ButterhillL1.unity");
        var go = new GameObject("TmpCam"); var cam = go.AddComponent<Camera>();
        var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt; cam.fieldOfView = 55;
        void Shot(string n, Vector3 pos, Vector3 look)
        {
            go.transform.position = pos; go.transform.LookAt(look);
            cam.Render(); cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            System.IO.File.WriteAllBytes("/private/tmp/claude-501/s/442014512555/scratchpad/" + n + ".png", t.EncodeToPNG());
        }
        Shot("straight", new Vector3(50, 9, 22), new Vector3(70, 0, 36));
        Shot("corner", new Vector3(95, 14, 62), new Vector3(106, 0, 77));
        Shot("top", new Vector3(65, 30, 95), new Vector3(65, 0, 95.1f));
        EditorApplication.Exit(0);
    }
}
