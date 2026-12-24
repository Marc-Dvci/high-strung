using System.Globalization;
using System.Text;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>
    /// For the test that plays the installed game (tools/emulator/walk.mjs). Started with the intent extra "journal", the game writes
    /// to the log what is on screen and where, so that the script can click it. Without that extra nothing is written.
    /// </summary>
    public sealed class Journal : MonoBehaviour
    {
        const float Every = 0.4f;

        /// <summary>Half the height of the emulator's window, as the tangent of an angle.</summary>
        const float Window = 0.836f;

        Game game;
        float said;
        int frames;

        /// <summary>Whether the game was started with an extra of this name set to true.</summary>
        public static bool Asked(string extra)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = activity.Call<AndroidJavaObject>("getIntent"))
                return intent.Call<bool>("getBooleanExtra", extra, false);
#else
            return false;
#endif
        }

        void Awake() => game = GetComponent<Game>();

        void Update()
        {
            frames++;
            float past = Time.unscaledTime - said;
            if (past < Every || !game.Started) return;
            var s = new StringBuilder("[Journal] {");
            var rig = game.Rig;
            s.Append(string.Format(CultureInfo.InvariantCulture, "\"level\":{0},\"cuts\":{1},\"left\":{2},\"ready\":{3},\"solved\":{4},\"broken\":{5},\"rise\":{6:0.000},\"fps\":{7:0},\"meshes\":{8},\"pointer\":\"{9}\"",
                game.Level + 1, rig.CutsMade, rig.CutsLeft, Json(rig.Ready), Json(rig.Solved), Json(rig.Broken), rig.Rise, frames / past, game.Room.Meshes, game.Pointer.Source));
            s.Append(",\"answer\":[").Append(string.Join(",", game.Answer)).Append("],\"sign\":\"").Append(game.Words.Replace('"', '\'').Replace("\n", " ")).Append("\",\"at\":{");
            bool first = true;
            void Put(string what, Vector3 world)
            {
                // The emulator's window shows the left eye.
                var eye = game.Eye.transform;
                var v = eye.InverseTransformPoint(world) + Vector3.right * 0.032f;
                if (v.z <= 0) return;
                s.Append(string.Format(CultureInfo.InvariantCulture, "{0}\"{1}\":[{2:0.0000},{3:0.0000}]", first ? "" : ",", what, 0.5f + v.x / v.z / (2 * Window), 0.5f - v.y / v.z / (2 * Window)));
                first = false;
            }
            if (rig.Ready)
                foreach (var l in rig.Links)
                    if (!l.IsCut) Put($"link {l.Index}", l.At(0.5f));
            foreach (var p in game.Plates)
                if (p != null && p.CanPress) Put(p.Words, p.transform.position);
            if (game.Loft.Open)
                for (int i = 0; i < game.Loft.Count; i++) Put($"lamp {i + 1}", game.Loft.Place(i));
            Debug.Log(s.Append("}}").ToString());
            said = Time.unscaledTime;
            frames = 0;
        }

        static string Json(bool b) => b ? "true" : "false";
    }
}
