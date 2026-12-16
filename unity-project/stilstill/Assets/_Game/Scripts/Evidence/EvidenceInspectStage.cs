using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MistAndEcho.Evidence
{
    /// <summary>
    /// Self-contained isolated 3D inspection stage rendering into a crisp RenderTexture.
    /// Renders only while the item is moving or its appearance changes.
    /// </summary>
    public sealed class EvidenceInspectStage : MonoBehaviour
    {
        private const int InspectLayer = 31;
        private const int TargetWidth = 1920;
        private const int TargetHeight = 1440;
        private const float DragSensitivity = 0.42f;
        private const float KeyboardRotateSpeed = 140f;
        private const float ZoomStep = 0.06f;
        private const float SmoothRate = 14f;
        private const float TargetNormalizedExtent = 0.26f;

        private GameObject stageRoot;
        private Transform pivot;
        private Camera inspectCamera;
        private RenderTexture renderTexture;
        private GameObject currentVisual;
        private EvidenceItemSO currentItem;
        private Renderer tornPaper;
        private MaterialPropertyBlock paperProperties;
        private RectTransform viewport;
        private float viewAspect = (float)TargetWidth / TargetHeight;
        private Vector2 fittedSize;

        private readonly List<Material> runtimeMaterials = new List<Material>(4);
        private Mesh runtimeFallbackMesh;

        private float initialYaw;
        private float initialPitch;
        private float initialRoll;
        private float currentYaw;
        private float targetYaw;
        private float currentPitch;
        private float targetPitch;
        private float defaultDistance = 0.65f;
        private float minDistance = 0.32f;
        private float maxDistance = 0.95f;
        private float currentDistance = 0.65f;
        private float targetDistance = 0.65f;
        private float fittedHeight;
        private Vector2 pan;
        private Vector2 targetPan;
        private bool isFlipped;
        private bool isActive;

        public RenderTexture OutputTexture => renderTexture;
        public Quaternion CurrentVisualRotation => pivot != null ? pivot.localRotation : Quaternion.identity;
        public float CurrentYaw => currentYaw;
        public float TargetYaw => targetYaw;
        public float CurrentPitch => currentPitch;
        public float TargetPitch => targetPitch;
        public float CurrentDistance => currentDistance;
        public float TargetDistance => targetDistance;
        public float InitialYaw => initialYaw;
        public bool IsFlipped => isFlipped;
        public bool HasActiveItem => isActive && currentItem != null && currentVisual != null;
        public bool IsZoomedIn => HasActiveItem && targetDistance < defaultDistance - 0.0001f;

        public bool IsShowingBackSide =>
            currentItem != null && Mathf.Abs(Mathf.DeltaAngle(initialYaw, currentYaw)) > 90f;

        public void ShowItem(EvidenceItemSO item, RectTransform output = null)
        {
            if (item == null)
            {
                Hide();
                return;
            }

            EnsureStage();
            CleanupVisual();
            currentItem = item;
            viewport = output;

            GameObject modelRoot = new GameObject("InspectModel");
            modelRoot.transform.SetParent(pivot, false);

            bool builtFromPrefab = false;
            if (item.inspectPrefab != null)
            {
                GameObject clone = Instantiate(item.inspectPrefab, modelRoot.transform, false);
                clone.name = item.inspectPrefab.name;
                StripPhysicsComponents(clone);
                foreach (LocalizedRendererTexture loc in clone.GetComponentsInChildren<LocalizedRendererTexture>(true))
                    loc.Refresh();
                // Both sides of a torn sheet use slot 0. Slot 1 is the charred rim.
                // The assembled letter and photos already have separate back materials.
                if (item.itemId is "BurnedLetter_Part1" or "BurnedLetter_Part2")
                    tornPaper = clone.GetComponentInChildren<MeshRenderer>(true);
                builtFromPrefab = true;
            }

            if (!builtFromPrefab)
                BuildFallbackDoubleSidedCard(modelRoot.transform, item);

            stageRoot.SetActive(true);
            pivot.localRotation = Quaternion.identity;
            NormalizeModelBounds(modelRoot);
            SetLayerRecursively(pivot.gameObject, InspectLayer);
            currentVisual = modelRoot;

            // A letter lying on a table needs its own upright pose before user rotation.
            initialPitch = item.inspectInitialEuler.x;
            initialYaw = item.inspectInitialEuler.y;
            initialRoll = item.inspectInitialEuler.z;

            defaultDistance = Mathf.Clamp(
                item.inspectDefaultDistance > 0.01f ? item.inspectDefaultDistance : 0.65f,
                0.35f,
                1.4f);
            minDistance = defaultDistance * 0.36f;
            maxDistance = defaultDistance * 1.45f;

            currentYaw = targetYaw = initialYaw;
            currentPitch = targetPitch = initialPitch;
            currentDistance = targetDistance = defaultDistance;
            pan = targetPan = Vector2.zero;
            isFlipped = false;
            isActive = true;

            pivot.localRotation = Quaternion.Euler(initialPitch, initialYaw, initialRoll);
            Bounds bounds = GetBounds(modelRoot);
            float scale = Mathf.Clamp(item.inspectScale > 0f ? item.inspectScale : 1f, 0.3f, 2f);
            fittedSize = new Vector2(bounds.size.x, bounds.size.y) * (1.055f / scale);
            FitViewport(ViewportAspect());

            ApplyTransform();
            RenderNow();
        }

        private float ViewportAspect()
        {
            Rect rect = viewport ? viewport.rect : default;
            return rect.width > 0 && rect.height > 0 ? rect.width / rect.height : (float)TargetWidth / TargetHeight;
        }

        private void FitViewport(float aspect)
        {
            viewAspect = aspect;
            fittedHeight = Mathf.Max(0.01f, Mathf.Max(fittedSize.y, fittedSize.x / aspect));
            pan = ClampPan(pan);
            targetPan = ClampPan(targetPan);
        }

        public void Hide()
        {
            isActive = false;
            currentItem = null;
            CleanupVisual();
            if (stageRoot != null)
                stageRoot.SetActive(false);
        }

        public void RotateByDelta(Vector2 deltaPixels)
        {
            if (!HasActiveItem)
                return;

            targetYaw -= deltaPixels.x * DragSensitivity;
            targetPitch = Mathf.Clamp(targetPitch + deltaPixels.y * DragSensitivity, initialPitch - 75f, initialPitch + 75f);
        }

        public void RotateByKeyboard(Vector2 axes, float deltaTime)
        {
            if (!HasActiveItem || deltaTime <= 0f)
                return;

            targetYaw -= axes.x * KeyboardRotateSpeed * deltaTime;
            targetPitch = Mathf.Clamp(targetPitch + axes.y * KeyboardRotateSpeed * deltaTime, initialPitch - 75f, initialPitch + 75f);
        }

        public void ZoomByDelta(float scrollY)
        {
            if (!HasActiveItem)
                return;

            targetDistance = Mathf.Clamp(targetDistance - scrollY * ZoomStep, minDistance, maxDistance);
            targetPan = ClampPan(targetPan);
        }

        public void Pan(Vector2 deltaInViewHeights)
        {
            if (HasActiveItem)
                targetPan = ClampPan(targetPan + deltaInViewHeights * (targetDistance / defaultDistance));
        }

        private Vector2 ClampPan(Vector2 offset)
        {
            // Keep the outer edge reachable, including a small reading margin.
            float zoom = targetDistance / defaultDistance;
            float limit = 0.5f * Mathf.Max(0f, fittedSize.y / fittedHeight - zoom);
            float horizontal = 0.5f * Mathf.Max(0f, fittedSize.x / fittedHeight - zoom * viewAspect);
            return new Vector2(Mathf.Clamp(offset.x, -horizontal, horizontal), Mathf.Clamp(offset.y, -limit, limit));
        }

        public void ToggleFlip()
        {
            if (!HasActiveItem || !currentItem.canFlip)
                return;

            targetPan = Vector2.zero;
            isFlipped = !isFlipped;
            targetYaw = isFlipped ? initialYaw + 180f : initialYaw;
            targetPitch = initialPitch;
        }

        public void ResetView()
        {
            if (!HasActiveItem)
                return;

            isFlipped = false;
            targetYaw = initialYaw;
            targetPitch = initialPitch;
            targetDistance = defaultDistance;
            targetPan = Vector2.zero;
        }

        public void SnapTargetsImmediate()
        {
            if (!HasActiveItem)
                return;

            currentYaw = targetYaw;
            currentPitch = targetPitch;
            currentDistance = targetDistance;
            pan = targetPan;
            ApplyTransform();
            RenderNow();
        }

        public void RefreshLocalizedVisuals()
        {
            if (!HasActiveItem)
                return;

            if (currentItem.inspectPrefab != null)
            {
                foreach (LocalizedRendererTexture loc in currentVisual.GetComponentsInChildren<LocalizedRendererTexture>(true))
                    loc.Refresh();
            }
            else if (runtimeMaterials.Count >= 2)
            {
                Texture frontTex = currentItem.Preview != null ? currentItem.Preview.texture : null;
                Texture backTex = currentItem.BackPreview != null ? currentItem.BackPreview.texture : frontTex;
                if (frontTex != null)
                    runtimeMaterials[0].mainTexture = frontTex;
                if (backTex != null)
                    runtimeMaterials[1].mainTexture = backTex;
            }

            RenderNow();
        }

        public void RenderNow()
        {
            if (!HasActiveItem || inspectCamera == null || renderTexture == null)
                return;

            bool prevFog = RenderSettings.fog;
            AmbientMode prevAmbientMode = RenderSettings.ambientMode;
            Color prevAmbientLight = RenderSettings.ambientLight;
            PixelationPreset prevPreset = MistAndEcho.Rendering.PixelationRuntimeSettings.Preset;

            try
            {
                if (prevPreset != PixelationPreset.Off)
                    MistAndEcho.Rendering.PixelationRuntimeSettings.SetPreset(PixelationPreset.Off, saveToPrefs: false);

                RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.58f, 0.61f, 0.65f, 1f);

                stageRoot.SetActive(true);
                // OnEnable has just refreshed the localized front. Override only the
                // inspection clone when the back faces the camera, including free rotation.
                if (tornPaper && IsShowingBackSide && currentItem.BackPreview is Sprite back)
                {
                    paperProperties ??= new MaterialPropertyBlock();
                    tornPaper.GetPropertyBlock(paperProperties, 0);
                    paperProperties.SetTexture("_BaseMap", back.texture);
                    tornPaper.SetPropertyBlock(paperProperties, 0);
                }
                inspectCamera.targetTexture = renderTexture;
                inspectCamera.aspect = viewAspect;
                inspectCamera.Render();
            }
            finally
            {
                RenderSettings.fog = prevFog;
                RenderSettings.ambientMode = prevAmbientMode;
                RenderSettings.ambientLight = prevAmbientLight;
                if (prevPreset != PixelationPreset.Off)
                    MistAndEcho.Rendering.PixelationRuntimeSettings.SetPreset(prevPreset, saveToPrefs: false);
                if (stageRoot != null)
                    stageRoot.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!HasActiveItem)
                return;

            float aspect = ViewportAspect();
            if (!Mathf.Approximately(viewAspect, aspect))
            {
                FitViewport(aspect);
                ApplyTransform();
                RenderNow();
                return;
            }

            if (currentYaw == targetYaw && currentPitch == targetPitch &&
                currentDistance == targetDistance && pan == targetPan && renderTexture.IsCreated())
                return;

            if (Mathf.Abs(currentYaw - targetYaw) < 0.01f && Mathf.Abs(currentPitch - targetPitch) < 0.01f &&
                Mathf.Abs(currentDistance - targetDistance) < 0.0001f && (pan - targetPan).sqrMagnitude < 1e-8f)
            {
                SnapTargetsImmediate();
                return;
            }

            pan = Vector2.Lerp(pan, targetPan, 1f - Mathf.Exp(-24f * Time.unscaledDeltaTime));
            float t = 1f - Mathf.Exp(-SmoothRate * Mathf.Max(0.0001f, Time.unscaledDeltaTime));
            currentYaw = Mathf.Lerp(currentYaw, targetYaw, t);
            currentPitch = Mathf.Lerp(currentPitch, targetPitch, t);
            currentDistance = Mathf.Lerp(currentDistance, targetDistance, t);

            ApplyTransform();
            RenderNow();
        }

        private void ApplyTransform()
        {
            if (pivot != null)
                pivot.localRotation = Quaternion.Euler(currentPitch, currentYaw, initialRoll);
            if (inspectCamera != null)
            {
                inspectCamera.orthographicSize = 0.5f * fittedHeight * currentDistance / defaultDistance;
                inspectCamera.transform.localPosition = new Vector3(-pan.x * fittedHeight, -pan.y * fittedHeight, -defaultDistance);
            }
        }

        private void EnsureStage()
        {
            if (renderTexture == null)
            {
                renderTexture = new RenderTexture(TargetWidth, TargetHeight, 24, RenderTextureFormat.ARGB32)
                {
                    name = "EvidenceInspectStageRT",
                    antiAliasing = 1,
                    filterMode = FilterMode.Bilinear,
                    useMipMap = false,
                    autoGenerateMips = false,
                    hideFlags = HideFlags.DontSave
                };
                renderTexture.Create();
            }

            if (stageRoot != null)
                return;

            stageRoot = new GameObject("EvidenceInspectStageRoot")
            {
                hideFlags = HideFlags.DontSave
            };
            stageRoot.transform.position = new Vector3(0f, -500f, 0f);
            stageRoot.layer = InspectLayer;

            GameObject pivotGo = new GameObject("InspectPivot")
            {
                hideFlags = HideFlags.DontSave
            };
            pivotGo.transform.SetParent(stageRoot.transform, false);
            pivotGo.layer = InspectLayer;
            pivot = pivotGo.transform;

            GameObject camGo = new GameObject("InspectCamera")
            {
                hideFlags = HideFlags.DontSave
            };
            camGo.transform.SetParent(stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -defaultDistance);
            camGo.transform.localRotation = Quaternion.identity;
            camGo.layer = InspectLayer;

            inspectCamera = camGo.AddComponent<Camera>();
            inspectCamera.cameraType = CameraType.Game;
            inspectCamera.cullingMask = 1 << InspectLayer;
            inspectCamera.clearFlags = CameraClearFlags.SolidColor;
            inspectCamera.backgroundColor = new Color(0.07f, 0.085f, 0.105f, 0f);
            inspectCamera.orthographic = true;
            inspectCamera.nearClipPlane = 0.02f;
            inspectCamera.farClipPlane = 10f;
            inspectCamera.allowMSAA = false;
            inspectCamera.enabled = false;

            UniversalAdditionalCameraData camData = inspectCamera.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            camData.renderShadows = false;

            // Three local point lights active only while RenderNow() runs.
            CreateStageLight("WarmKeyLight", new Vector3(0.9f, 1.0f, -1.4f),
                Color.Lerp(Color.white, Palette.AccentWarm, 0.25f), 3.2f);
            CreateStageLight("CoolRimLight", new Vector3(-1.1f, -0.5f, -1.0f),
                Color.Lerp(Color.white, Palette.AccentMemory, 0.30f), 2.0f);
            CreateStageLight("FrontReadabilityFill", new Vector3(0f, 0.2f, -1.6f),
                Color.white, 2.2f);

            stageRoot.SetActive(false);
        }

        private void CreateStageLight(string lightName, Vector3 localPos, Color color, float intensity)
        {
            GameObject go = new GameObject(lightName)
            {
                hideFlags = HideFlags.DontSave
            };
            go.transform.SetParent(stageRoot.transform, false);
            go.transform.localPosition = localPos;
            go.layer = InspectLayer;

            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 8f;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        private void BuildFallbackDoubleSidedCard(Transform parent, EvidenceItemSO item)
        {
            Texture frontTex = item.Preview != null ? item.Preview.texture : Texture2D.whiteTexture;
            Texture backTex = item.BackPreview != null ? item.BackPreview.texture : frontTex;

            float aspect = frontTex != null && frontTex.height > 0
                ? Mathf.Clamp((float)frontTex.width / frontTex.height, 0.55f, 1.85f)
                : 1.333f;
            float halfH = 0.14f;
            float halfW = halfH * aspect;
            float halfD = 0.002f;

            runtimeFallbackMesh = BuildCardMesh(halfW, halfH, halfD);

            Material frontMat = CreateCardMaterial(frontTex);
            Material backMat = CreateCardMaterial(backTex);
            Material rimMat = CreateSolidMaterial(Palette.TimberDark);
            runtimeMaterials.Add(frontMat);
            runtimeMaterials.Add(backMat);
            runtimeMaterials.Add(rimMat);

            GameObject card = new GameObject("FallbackCard")
            {
                hideFlags = HideFlags.DontSave
            };
            card.transform.SetParent(parent, false);
            card.AddComponent<MeshFilter>().sharedMesh = runtimeFallbackMesh;
            MeshRenderer mr = card.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { frontMat, backMat, rimMat };
        }

        private static Material CreateCardMaterial(Texture tex)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_Metallic", 0f);
            mat.mainTexture = tex;
            return mat;
        }

        private static Material CreateSolidMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
            mat.color = color;
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_Metallic", 0f);
            return mat;
        }

        private static Mesh BuildCardMesh(float hw, float hh, float hd)
        {
            Mesh mesh = new Mesh
            {
                name = "FallbackInspectCardMesh",
                hideFlags = HideFlags.DontSave,
                subMeshCount = 3
            };

            Vector3[] verts =
            {
                // Submesh 0: Front (-Z)
                new Vector3(-hw, -hh, -hd), new Vector3(-hw, hh, -hd), new Vector3(hw, hh, -hd), new Vector3(hw, -hh, -hd),
                // Submesh 1: Back (+Z) — flipped around Y means +X is screen-left (u=0) and -X is screen-right (u=1)
                new Vector3(hw, -hh, hd), new Vector3(hw, hh, hd), new Vector3(-hw, hh, hd), new Vector3(-hw, -hh, hd),
                // Submesh 2: Rim (left, right, top, bottom)
                new Vector3(-hw, -hh, hd), new Vector3(-hw, hh, hd), new Vector3(-hw, hh, -hd), new Vector3(-hw, -hh, -hd),
                new Vector3(hw, -hh, -hd), new Vector3(hw, hh, -hd), new Vector3(hw, hh, hd), new Vector3(hw, -hh, hd),
                new Vector3(-hw, hh, -hd), new Vector3(-hw, hh, hd), new Vector3(hw, hh, hd), new Vector3(hw, hh, -hd),
                new Vector3(-hw, -hh, hd), new Vector3(-hw, -hh, -hd), new Vector3(hw, -hh, -hd), new Vector3(hw, -hh, hd)
            };

            Vector2[] uvs =
            {
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.up, Vector2.one, Vector2.right,
                Vector2.zero, Vector2.up, Vector2.one, Vector2.right,
                Vector2.zero, Vector2.up, Vector2.one, Vector2.right,
                Vector2.zero, Vector2.up, Vector2.one, Vector2.right
            };

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.SetTriangles(new[] { 4, 5, 6, 4, 6, 7 }, 1);
            mesh.SetTriangles(new[]
            {
                8, 9, 10, 8, 10, 11,
                12, 13, 14, 12, 14, 15,
                16, 17, 18, 16, 18, 19,
                20, 21, 22, 20, 22, 23
            }, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void StripPhysicsComponents(GameObject clone)
        {
            foreach (Collider col in clone.GetComponentsInChildren<Collider>(true))
                DestroyImmediate(col);
            foreach (Rigidbody rb in clone.GetComponentsInChildren<Rigidbody>(true))
                DestroyImmediate(rb);
        }

        private static Bounds GetBounds(GameObject modelRoot)
        {
            Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(modelRoot.transform.position, Vector3.one * TargetNormalizedExtent);

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                combined.Encapsulate(renderers[i].bounds);

            return combined;
        }

        private static void NormalizeModelBounds(GameObject modelRoot)
        {
            Bounds combined = GetBounds(modelRoot);
            float maxExtent = Mathf.Max(combined.size.x, Mathf.Max(combined.size.y, combined.size.z));
            if (maxExtent <= 0.0001f)
                return;

            float scale = TargetNormalizedExtent / maxExtent;
            Vector3 pivotWorld = modelRoot.transform.parent.position;
            Vector3 offset = (combined.center - pivotWorld) * scale;

            modelRoot.transform.localScale = Vector3.one * scale;
            modelRoot.transform.localPosition = -offset;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            Transform tr = go.transform;
            for (int i = 0; i < tr.childCount; i++)
                SetLayerRecursively(tr.GetChild(i).gameObject, layer);
        }

        private void CleanupVisual()
        {
            tornPaper = null;
            viewport = null;
            if (currentVisual != null)
            {
                DestroyImmediate(currentVisual);
                currentVisual = null;
            }

            for (int i = 0; i < runtimeMaterials.Count; i++)
            {
                if (runtimeMaterials[i] != null)
                    DestroyImmediate(runtimeMaterials[i]);
            }
            runtimeMaterials.Clear();

            if (runtimeFallbackMesh != null)
            {
                DestroyImmediate(runtimeFallbackMesh);
                runtimeFallbackMesh = null;
            }
        }

        private void OnDisable()
        {
            if (stageRoot != null)
                stageRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            CleanupVisual();

            if (stageRoot != null)
            {
                DestroyImmediate(stageRoot);
                stageRoot = null;
            }

            if (renderTexture != null)
            {
                renderTexture.Release();
                DestroyImmediate(renderTexture);
                renderTexture = null;
            }
        }
    }
}
