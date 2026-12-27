using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    /// <summary>
    /// Echte Spiegelung auf glatten Böden, Wasser und Spiegeln: Eine zweite Kamera steht hinter der Fläche und zeichnet den Raum in einem Drittel der Auflösung (Höchste: in der halben).
    /// Es läuft immer nur die nächste sichtbare Fläche. Das Bild kommt seitenverkehrt an, Oberflaeche.shader dreht es zurück.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class Mirror : MonoBehaviour
    {
        /// <summary>Alle Flächen in einer Ebene teilen sich ein Bild.</summary>
        [System.Serializable]
        public struct Pane
        {
            public Vector3 normal;
            public float offset;
            public Bounds[] parts;
        }

        const float WallReach = 7f, FloorReach = 14f, Highest = 4f;
        static readonly int Where = Shader.PropertyToID("_SpiegelEbene"), Picture = Shader.PropertyToID("_SpiegelBild"), Steps = Shader.PropertyToID("_SpiegelStufen");

        public Pane[] panes = new Pane[0];

        readonly Plane[] frustum = new Plane[6];
        Camera view, watched;
        RenderTexture picture;
        Vector4 plane;
        UniversalRenderPipelineAsset shortened;
        Radiance radiance;
        float distance;
        int cascades;

        /// <summary>Die Fläche, die gerade gespiegelt wird, sonst -1.</summary>
        public int Current { get; private set; } = -1;
        public RenderTexture Image => picture;

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Restore();
            Shader.SetGlobalVector(Where, Vector4.zero);
            if (view != null) view.enabled = false;
        }

        void OnDestroy()
        {
            if (picture == null) return;
            if (view != null) view.targetTexture = null;
            picture.Release();
            Destroy(picture);
        }

        void LateUpdate()
        {
            watched = Game.I != null && Game.I.look != null ? DoorCamera.Eye : Camera.main;
            Current = watched != null && Screenwork.Detail >= Quality.Hoch && !watched.orthographic ? Choose(watched) : -1;
            if (view == null)
            {
                if (Current < 0) return;
                Build();
            }
            view.enabled = Current >= 0;
            if (view.enabled) Place(panes[Current]);
        }

        /// <summary>Ein Spiegel an der Wand geht vor, danach der nächste Boden unter dem Auge.</summary>
        int Choose(Camera eye)
        {
            GeometryUtility.CalculateFrustumPlanes(eye, frustum);
            var at = eye.transform.position;
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < panes.Length; i++)
            {
                var pane = panes[i];
                bool flat = pane.normal.y > 0.7f;
                float front = Vector3.Dot(pane.normal, at) + pane.offset;
                if (front < 0.03f || front > (flat ? Highest : WallReach)) continue;
                foreach (var part in pane.parts)
                {
                    float away = Mathf.Sqrt(part.SqrDistance(at));
                    if (away > (flat ? FloorReach : WallReach)) continue;
                    float rank = away + (flat ? 100f : 0f);
                    if (rank >= least || !GeometryUtility.TestPlanesAABB(frustum, part)) continue;
                    if (!flat && Physics.Linecast(at, part.center + pane.normal * 0.06f, Layers.ShotMask & ~(1 << Layers.Target), QueryTriggerInteraction.Ignore)) continue;
                    least = rank;
                    best = i;
                }
            }
            return best;
        }

        void Build()
        {
            view = new GameObject("Spiegelkamera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            var data = view.GetUniversalAdditionalCameraData();
            data.SetRenderer(1); // ohne Verdeckung, Lichtnebel und Spiegelungen im Bildraum
            data.renderPostProcessing = false;
            data.volumeLayerMask = 0;
            data.requiresDepthOption = CameraOverrideOption.On; // Rauch braucht sie
            data.requiresColorOption = CameraOverrideOption.Off;
            view.allowMSAA = false;
        }

        void Place(Pane pane)
        {
            int part = Screenwork.Detail > Quality.Hoch ? 2 : 3;
            int width = Mathf.Max(64, watched.pixelWidth / part), height = Mathf.Max(64, watched.pixelHeight / part);
            if (picture == null || picture.width != width || picture.height != height)
            {
                view.targetTexture = null;
                if (picture != null)
                {
                    picture.Release();
                    Destroy(picture);
                }
                picture = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR) { name = "Spiegelbild", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            }
            view.targetTexture = picture;
            view.depth = watched.depth - 10f;
            view.clearFlags = watched.clearFlags;
            view.backgroundColor = watched.backgroundColor;
            view.cullingMask = watched.cullingMask & ~(1 << Layers.Player | 1 << Layers.Debris);
            view.fieldOfView = watched.fieldOfView;
            view.aspect = watched.aspect;
            view.nearClipPlane = 0.05f;
            view.farClipPlane = Mathf.Min(watched.farClipPlane, pane.normal.y > 0.7f ? 45f : 25f);

            var eye = watched.transform;
            view.transform.SetPositionAndRotation(eye.position - 2f * (Vector3.Dot(pane.normal, eye.position) + pane.offset) * pane.normal,
                Quaternion.LookRotation(Vector3.Reflect(eye.forward, pane.normal), Vector3.Reflect(eye.up, pane.normal)));
            view.ResetProjectionMatrix();
            // Die nahe Schnittebene liegt genau auf der Fläche, sonst steht der Unterboden im Bild.
            plane = new Vector4(pane.normal.x, pane.normal.y, pane.normal.z, pane.offset);
            var cut = view.worldToCameraMatrix.inverse.transpose * new Vector4(plane.x, plane.y, plane.z, plane.w + 0.005f);
            view.projectionMatrix = view.CalculateObliqueMatrix(cut);
        }

        void Begin(ScriptableRenderContext context, Camera camera)
        {
            if (camera == view) Shorten();
            bool mine = Current >= 0 && camera == watched && picture != null;
            Shader.SetGlobalVector(Where, mine ? plane : Vector4.zero);
            if (!mine) return;
            Shader.SetGlobalTexture(Picture, picture);
            Shader.SetGlobalFloat(Steps, 6f);
        }

        void End(ScriptableRenderContext context, Camera camera)
        {
            if (camera != view) return;
            Restore();
            if (picture != null) picture.GenerateMips();
        }

        /// <summary>Im Spiegelbild genügen nahe Schatten in einer Stufe, das spart den größten Teil seiner Rechenzeit.</summary>
        void Shorten()
        {
            if (shortened != null || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)) return;
            shortened = pipeline;
            distance = pipeline.shadowDistance;
            cascades = pipeline.shadowCascadeCount;
            pipeline.shadowDistance = Mathf.Min(distance, 22f);
            pipeline.shadowCascadeCount = 1;
            if (radiance == null) TryGetComponent(out radiance);
            if (radiance != null) radiance.Hush(true);
        }

        void Restore()
        {
            if (shortened == null) return;
            shortened.shadowDistance = distance;
            shortened.shadowCascadeCount = cascades;
            shortened = null;
            if (radiance != null) radiance.Hush(false);
        }
    }
}
