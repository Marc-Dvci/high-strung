using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using HighStrung.App;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HighStrung.Editor
{
    /// <summary>
    /// Plays the game in the editor and saves pictures:
    /// Unity -projectPath . -batchmode -executeMethod HighStrung.Editor.Preview.Play -level 0 -cuts 1 -shots 2,3.2,6 -folder out
    /// Each cut is made by pointing and pressing, exactly as a player does.
    /// </summary>
    public static class Preview
    {
        public static void Prepare()
        {
            Build.SetUp();
            Build.MakeScene(typeof(Game));
        }

        public static void Play()
        {
            if (!File.Exists(Build.ScenePath)) Prepare();
            EditorSceneManager.OpenScene(Build.ScenePath);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode) new GameObject("Camera crew").AddComponent<Crew>();
            };
            EditorApplication.EnterPlaymode();
        }

        sealed class Crew : MonoBehaviour
        {
            Ray ray;
            bool valid, held;

            IEnumerator Start()
            {
                Application.targetFrameRate = 60;
                Time.captureDeltaTime = 1 / 60f;
                string folder = Build.Argument("-folder") ?? "preview";
                Directory.CreateDirectory(folder);
                float[] shots = (Build.Argument("-shots") ?? "3").Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                int[] levels = (Build.Argument("-level") ?? "0").Split(',').Select(int.Parse).ToArray();
                string[] cuts = (Build.Argument("-cuts") ?? "").Split(';');
                var game = FindFirstObjectByType<Game>();
                Pointer.Script = () => (valid, ray, held);
                while (!game.Started) yield return null;
                game.Eye.fieldOfView = 72;
                for (int i = 0; i < levels.Length; i++)
                {
                    game.Open(levels[i]);
                    float start = Time.time;
                    int next = 0;
                    var plan = i < cuts.Length ? cuts[i].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray() : new int[0];
                    var work = StartCoroutine(Cut(game, plan));
                    while (next < shots.Length)
                    {
                        if (Time.time - start >= shots[next]) Shoot(game.Eye, Path.Combine(folder, $"level-{levels[i] + 1:00}-{shots[next].ToString("00.0", CultureInfo.InvariantCulture)}.png"), ref next);
                        yield return null;
                    }
                    StopCoroutine(work);
                    Debug.Log($"[HighStrung] level {levels[i] + 1}: cuts made {game.Rig.CutsMade}, solved {game.Rig.Solved}, broken {game.Rig.Broken}, rise {game.Rig.Rise:0.000}");
                }
                EditorApplication.Exit(0);
            }

            IEnumerator Cut(Game game, int[] plan)
            {
                while (!game.Rig.Ready) yield return null;
                yield return new WaitForSeconds(0.7f);
                foreach (int k in plan)
                {
                    float hold = 0;
                    while (!game.Rig.Links[k].IsCut && hold < 2.5f)
                    {
                        var eye = game.Eye.transform.position + new Vector3(0.2f, -0.35f, 0.2f);
                        ray = new Ray(eye, game.Rig.Links[k].At(0.5f) - eye);
                        valid = true;
                        held = hold > 0.5f;
                        hold += Time.deltaTime;
                        yield return null;
                    }
                    held = false;
                    yield return new WaitForSeconds(1.6f);
                }
                valid = false;
            }

            static void Shoot(Camera eye, string file, ref int next)
            {
                next++;
                var target = new RenderTexture(1600, 1200, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                var before = eye.targetTexture;
                eye.targetTexture = target;
                eye.Render();
                RenderTexture.active = target;
                var picture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                // What the headset does with the picture: lay it over the real room. Here the real room is a grey-blue wall.
                var p = picture.GetPixels();
                for (int i = 0; i < p.Length; i++)
                {
                    float show = 1 - p[i].a;
                    p[i] = new Color(p[i].r + 0.60f * show, p[i].g + 0.62f * show, p[i].b + 0.66f * show, 1);
                }
                picture.SetPixels(p);
                File.WriteAllBytes(file, picture.EncodeToPNG());
                eye.targetTexture = before;
                RenderTexture.active = null;
                DestroyImmediate(target);
                DestroyImmediate(picture);
            }
        }
    }
}
