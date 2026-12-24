using System;
using System.Collections.Generic;
using ByteDance.PICO.XR;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace HighStrung.App
{
    /// <summary>
    /// The room the player is in: its walls, ceiling and furniture as meshes that can catch light, and how high the ceiling is.
    /// Three sources are read, because a headset may have only one of them: the live mesh, the detected planes, and the room the
    /// player captured in PICO's own app. When none answers, the game uses a plain room of its own.
    /// </summary>
    public sealed class RoomScan : MonoBehaviour
    {
        const float UsualCeiling = 2.6f, LowestCeiling = 2.2f, HighestCeiling = 4.5f;

        /// <summary>A lamp can hang above anything lower than this, in metres.</summary>
        public const float LowFurniture = 0.7f;

        public Material Surface;
        readonly List<GameObject> standIns = new List<GameObject>();

        /// <summary>One scanned surface, with its corners in the room's own coordinates.</summary>
        sealed class Piece
        {
            public MeshFilter Filter;
            public Vector3[] Corners;
            public ushort[] Triangles;
            public Vector3 Least, Most;
        }

        readonly Dictionary<Guid, Piece> pieces = new Dictionary<Guid, Piece>();
        readonly Dictionary<Vector2Int, float> tops = new Dictionary<Vector2Int, float>();
        readonly Dictionary<Guid, PxrPlaneData> planes = new Dictionary<Guid, PxrPlaneData>();

        /// <summary>Raised when the ceiling height or the set of surfaces changes.</summary>
        public event Action Changed;

        public int Meshes => pieces.Count;
        public int Planes => planes.Count;
        public bool HasCeiling { get; private set; }
        public float Ceiling { get; private set; } = UsualCeiling;

        /// <summary>Heights are measured from the floor, where the headset puts the origin of its tracking space.</summary>
        public float Floor => 0;
        public IEnumerable<PxrPlaneData> AllPlanes => planes.Values;

        void OnEnable()
        {
            PXR_Manager.SpatialMeshDataUpdated += OnMeshes;
            PXR_Manager.PlaneDetectionDataUpdated += OnPlanes;
        }

        void OnDisable()
        {
            PXR_Manager.SpatialMeshDataUpdated -= OnMeshes;
            PXR_Manager.PlaneDetectionDataUpdated -= OnPlanes;
        }

        async void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var planeResult = await PXR_MixedReality.StartSenseDataProvider(PxrSenseDataProviderType.PlaneDetection);
                Debug.Log($"[HighStrung] planes: {planeResult}");
                var loader = XRGeneralSettings.Instance.Manager.ActiveLoaderAs<PXR_Loader>();
                if (loader != null && loader.meshSubsystem != null) loader.meshSubsystem.Start();
                Debug.Log($"[HighStrung] mesh: {(loader != null && loader.meshSubsystem != null ? "started" : "not available")}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[HighStrung] no room data: {e.Message}");
            }
#else
            await System.Threading.Tasks.Task.CompletedTask;
#endif
        }

        void OnMeshes(List<PxrSpatialMeshInfo> infos)
        {
            foreach (var info in infos)
            {
                if (info.state == MeshChangeState.Removed)
                {
                    if (pieces.TryGetValue(info.uuid, out var gone)) Destroy(gone.Filter.gameObject);
                    pieces.Remove(info.uuid);
                    continue;
                }
                if (info.state == MeshChangeState.Unchanged || info.vertices == null || info.vertices.Length == 0) continue;
                if (!pieces.TryGetValue(info.uuid, out var piece))
                {
                    piece = new Piece { Filter = Body("Surface") };
                    pieces[info.uuid] = piece;
                }
                Fill(piece, info.position, info.rotation, info.vertices, info.indices);
            }
            if (pieces.Count > 0)
            {
                // The real room has come after all.
                foreach (var s in standIns) Destroy(s);
                standIns.Clear();
            }
            tops.Clear();
            Changed?.Invoke();
        }

        void OnPlanes(List<PxrPlaneData> infos)
        {
            foreach (var p in infos)
            {
                if (p.state == MeshChangeState.Removed) planes.Remove(p.uuid);
                else planes[p.uuid] = p;
            }
            MeasureCeiling();
            tops.Clear();
            Changed?.Invoke();
        }

        void MeasureCeiling()
        {
            float widest = 0;
            foreach (var p in planes.Values)
            {
                float area = p.box2D.extent.width * p.box2D.extent.height;
                if (p.label == PxrSemanticLabel.Ceiling && area > widest && p.position.y > LowestCeiling && p.position.y < HighestCeiling)
                {
                    widest = area;
                    Ceiling = p.position.y;
                    HasCeiling = true;
                }
            }
        }

        /// <summary>Whether a scanned ceiling was found straight above a place. In a room of the game's own there always is one.</summary>
        public bool HasCeilingAbove(Vector3 place) => pieces.Count == 0 || CeilingAbove(place) != Ceiling;

        /// <summary>Height of the ceiling straight above a place, from the scanned surfaces, or the usual height when nothing is there.</summary>
        public float CeilingAbove(Vector3 place)
        {
            var key = new Vector2Int(Mathf.RoundToInt(place.x * 50), Mathf.RoundToInt(place.z * 50));
            if (tops.TryGetValue(key, out float known)) return known;
            float lowest = float.MaxValue;
            foreach (var p in pieces.Values)
            {
                if (p.Corners == null || place.x < p.Least.x || place.x > p.Most.x || place.z < p.Least.z || place.z > p.Most.z || p.Most.y < Floor + LowestCeiling) continue;
                for (int i = 0; i + 2 < p.Triangles.Length; i += 3)
                {
                    float y = HeightOver(place, p.Corners[p.Triangles[i]], p.Corners[p.Triangles[i + 1]], p.Corners[p.Triangles[i + 2]]);
                    if (y > Floor + LowestCeiling && y < Floor + HighestCeiling && y < lowest) lowest = y;
                }
            }
            return tops[key] = lowest < float.MaxValue ? lowest : Ceiling;
        }

        /// <summary>
        /// What a lamp would come down on at a place: the floor, or the top of something low such as a bed or a coffee table.
        /// </summary>
        public float GroundUnder(Vector3 place)
        {
            float highest = Floor;
            foreach (var p in pieces.Values)
            {
                if (p.Corners == null || place.x < p.Least.x || place.x > p.Most.x || place.z < p.Least.z || place.z > p.Most.z || p.Least.y > Floor + LowFurniture) continue;
                for (int i = 0; i + 2 < p.Triangles.Length; i += 3)
                {
                    float y = HeightOver(place, p.Corners[p.Triangles[i]], p.Corners[p.Triangles[i + 1]], p.Corners[p.Triangles[i + 2]]);
                    if (y > highest && y < Floor + LowFurniture) highest = y;
                }
            }
            return highest;
        }

        /// <summary>Where the upright line through a place crosses a triangle, or minus infinity when it passes beside it.</summary>
        static float HeightOver(Vector3 place, Vector3 a, Vector3 b, Vector3 c)
        {
            float area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
            if (Mathf.Abs(area) < 1e-9f) return float.NegativeInfinity;
            float v = ((place.x - a.x) * (c.z - a.z) - (c.x - a.x) * (place.z - a.z)) / area;
            float w = ((b.x - a.x) * (place.z - a.z) - (place.x - a.x) * (b.z - a.z)) / area;
            return v < 0 || w < 0 || v + w > 1 ? float.NegativeInfinity : a.y + v * (b.y - a.y) + w * (c.y - a.y);
        }

        /// <summary>How far one can go from a place in a direction before meeting a scanned surface, up to a limit.</summary>
        public float Clear(Vector3 from, Vector3 way, float limit)
        {
            float free = limit;
            foreach (var p in pieces.Values)
            {
                if (p.Corners == null) continue;
                Vector3 to = from + way * free, least = Vector3.Min(from, to), most = Vector3.Max(from, to);
                if (most.x < p.Least.x || least.x > p.Most.x || most.y < p.Least.y || least.y > p.Most.y || most.z < p.Least.z || least.z > p.Most.z) continue;
                for (int i = 0; i + 2 < p.Triangles.Length; i += 3)
                {
                    Vector3 a = p.Corners[p.Triangles[i]], ab = p.Corners[p.Triangles[i + 1]] - a, ac = p.Corners[p.Triangles[i + 2]] - a;
                    var h = Vector3.Cross(way, ac);
                    float det = Vector3.Dot(ab, h);
                    if (Mathf.Abs(det) < 1e-9f) continue;
                    var s = from - a;
                    float u = Vector3.Dot(s, h) / det;
                    if (u < 0 || u > 1) continue;
                    var q = Vector3.Cross(s, ab);
                    float v = Vector3.Dot(way, q) / det;
                    if (v < 0 || u + v > 1) continue;
                    float far = Vector3.Dot(ac, q) / det;
                    if (far > 0.05f && far < free) free = far;
                }
            }
            return free;
        }

        /// <summary>How much of the scanned room stands inside an upright cylinder, as a rough count of its corners.</summary>
        public float Crowding(Vector3 foot, float radius, float from, float to)
        {
            int inside = 0;
            void Look(Vector3 world)
            {
                float x = world.x - foot.x, z = world.z - foot.z, y = world.y - foot.y;
                if (y > from && y < to && x * x + z * z < radius * radius) inside++;
            }
            foreach (var piece in pieces.Values)
            {
                if (piece.Corners == null || foot.x + radius < piece.Least.x || foot.x - radius > piece.Most.x || foot.z + radius < piece.Least.z || foot.z - radius > piece.Most.z) continue;
                foreach (var v in piece.Corners) Look(v);
            }
            foreach (var p in planes.Values)
                if (p.label != PxrSemanticLabel.Floor && p.label != PxrSemanticLabel.Ceiling)
                    for (int i = -4; i <= 4; i++)
                        for (int j = -4; j <= 4; j++)
                            Look(p.position + p.rotation * new Vector3(p.box2D.extent.width * i / 8f, p.box2D.extent.height * j / 8f, 0));
            return inside;
        }

        /// <summary>Without a scanned room the light needs something to fall on: a plain one, five metres by six.</summary>
        public void UseOwnRoomIfNeeded(Vector3 around)
        {
            if (pieces.Count > 0) return;
            if (planes.Count > 0)
            {
                foreach (var p in planes.Values)
                    if (p.vertices != null && p.indices != null && p.vertices.Length > 2) Fill(new Piece { Filter = StandIn(p.label.ToString()) }, p.position, p.rotation, p.vertices, p.indices);
                return;
            }
            var own = StandIn("Own room");
            own.sharedMesh = Shapes.Inside(new Vector3(5.2f, UsualCeiling, 6));
            own.transform.position = new Vector3(around.x, Floor, around.z + 0.6f);
        }

        MeshFilter StandIn(string label)
        {
            var body = Body(label);
            standIns.Add(body.gameObject);
            return body;
        }

        MeshFilter Body(string label)
        {
            var g = new GameObject(label);
            g.transform.SetParent(transform, false);
            var filter = g.AddComponent<MeshFilter>();
            filter.sharedMesh = new Mesh { name = label };
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Surface;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return filter;
        }

        static void Fill(Piece piece, Vector3 position, Quaternion rotation, Vector3[] vertices, ushort[] indices)
        {
            piece.Filter.transform.SetPositionAndRotation(position, rotation);
            piece.Corners = Array.ConvertAll(vertices, v => position + rotation * v);
            piece.Triangles = indices;
            piece.Least = piece.Most = piece.Corners[0];
            foreach (var c in piece.Corners)
            {
                piece.Least = Vector3.Min(piece.Least, c);
                piece.Most = Vector3.Max(piece.Most, c);
            }
            var mesh = piece.Filter.sharedMesh;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
