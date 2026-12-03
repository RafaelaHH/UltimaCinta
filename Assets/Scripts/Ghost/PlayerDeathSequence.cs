using System;
using System.Collections;
using System.Collections.Generic;
using UltimaCinta.Audio;
using UltimaCinta.Data;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace UltimaCinta.Ghost
{
    [DisallowMultipleComponent]
    public sealed class PlayerDeathSequence : MonoBehaviour
    {
        public static bool IsPlaying { get; private set; }
        private Camera _camera;
        private Vector3 _viewPosition;
        private Quaternion _viewRotation;
        private float _progress;
        private bool _playing;
        private readonly Transform[] _hands = new Transform[2];
        private GameObject _visitor;
        private Camera _handCamera;
        private UniversalAdditionalCameraData _cameraData;
        private int _viewMask;
        private readonly Dictionary<Material, Material> _handMaterials = new();

        private void BuildHands()
        {
            if (!_camera) return;
            int layer = LayerMask.NameToLayer("DeathHands");
            if (layer < 0) return;
            _cameraData = _camera.GetUniversalAdditionalCameraData();
            _viewMask = _camera.cullingMask;
            _camera.cullingMask &= ~(1 << layer);
            _handCamera = new GameObject("Cámara de manos").AddComponent<Camera>();
            _handCamera.CopyFrom(_camera);
            _handCamera.transform.SetParent(_camera.transform, false);
            _handCamera.nearClipPlane = .04f;
            _handCamera.cullingMask = 1 << layer;
            var overlay = _handCamera.GetUniversalAdditionalCameraData();
            overlay.renderType = CameraRenderType.Overlay;
            overlay.renderPostProcessing = false;
            _cameraData.cameraStack.Add(_handCamera);
            var light = _handCamera.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(.79f, .72f, .65f);
            light.intensity = 2f;
            light.range = 1.4f;
            light.cullingMask = 1 << layer;
            var sculpt = Resources.Load<GameObject>("Taller/Mano");
            var type = FindAnyObjectByType<GhostWorldController>()?.CurrentType;
            if (!UltimaCinta.UI.GameSettingsStore.ReducedScares && type && type.GhostPrefab)
            {
                _visitor = GhostAgent.CreateVisualOnly(type.GhostPrefab, _camera.transform);
                var actor = _visitor.GetComponentInChildren<Animator>();
                _visitor.transform.localPosition = new Vector3(0,-1.4f,1.0f);
                _visitor.transform.localRotation = Quaternion.Euler(0,180,0);
                foreach (var part in _visitor.GetComponentsInChildren<Transform>(true)) part.gameObject.layer=gameObject.layer;
                if (actor && actor.HasState(0,Animator.StringToHash("Base Layer.Cubrir"))) actor.Play("Cubrir",0,0);
            }
            for (int i = 0; i < _hands.Length; i++)
            {
                var hand = new GameObject("Mano de la entidad").transform;
                _hands[i] = hand;
                hand.SetParent(_handCamera.transform, false);
                if (sculpt)
                {
                    var model = Instantiate(sculpt,hand,false);
                    var geometry = model.GetComponentsInChildren<Renderer>();
                    if (geometry.Length > 0)
                    {
                        var bounds = geometry[0].bounds;
                        foreach (var mesh in geometry) bounds.Encapsulate(mesh.bounds);
                        float length = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                        if (length > Mathf.Epsilon) model.transform.localScale *= .25f / length;
                        if (i == 0)
                            model.transform.localScale = Vector3.Scale(model.transform.localScale, new Vector3(-1,1,1));
                    }
                }
                else
                {
                    Part(hand, Vector3.zero, new Vector3(.09f,.13f,.045f));
                    for (int finger = 0; finger < 5; finger++)
                        Part(hand, new Vector3((finger - 2) * .021f, .065f, -.01f),
                            new Vector3(.017f, .085f - Mathf.Abs(finger - 2) * .014f, .018f));
                }
                foreach (var part in hand.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
                foreach (var renderer in hand.GetComponentsInChildren<Renderer>())
                {
                    var materials = renderer.sharedMaterials;
                    for (int index = 0; index < materials.Length; index++)
                    {
                        var source = materials[index];
                        if (!source) continue;
                        if (!_handMaterials.TryGetValue(source, out var visible))
                        {
                            visible = new Material(source);
                            if (visible.HasProperty("_EmissionColor"))
                            {
                                visible.EnableKeyword("_EMISSION");
                                visible.SetColor("_EmissionColor", new Color(.25f, .17f, .14f));
                            }
                            else
                            {
                                visible.shader = Shader.Find("Universal Render Pipeline/Unlit");
                                visible.SetColor("_BaseColor", new Color(.34f,.25f,.22f));
                            }
                            _handMaterials.Add(source, visible);
                        }
                        materials[index] = visible;
                    }
                    renderer.sharedMaterials = materials;
                }
            }
        }

        private static void Part(Transform parent, Vector3 offset, Vector3 size)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var collider = piece.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = offset;
            piece.transform.localScale = size;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(.16f,.12f,.14f));
            piece.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        private void ClearHands()
        {
            if (_visitor) Destroy(_visitor);
            if (_handCamera)
            {
                if (_cameraData) _cameraData.cameraStack.Remove(_handCamera);
                if (_camera) _camera.cullingMask = _viewMask;
                Destroy(_handCamera.gameObject);
                _handCamera = null;
            }
            foreach (var material in _handMaterials.Values) Destroy(material);
            _handMaterials.Clear();
        }

        public void Begin(Camera view, GameConfig config, Action onComplete)
        {
            _camera = view;
            if (view != null)
            {
                _viewPosition = view.transform.localPosition;
                _viewRotation = view.transform.localRotation;
            }
            BuildHands();
            _playing = true;
            IsPlaying = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            StartCoroutine(Play(Mathf.Max(0.5f, config != null ? config.DeathSequenceSeconds : 3.5f), onComplete));
        }

        private IEnumerator Play(float duration, Action onComplete)
        {
            var audio = gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.ignoreListenerPause = true;
            audio.PlayOneShot(AudioCueLibrary.Impact(), 0.55f);
            var elapsed = 0f;
            var beat = false;
            while (elapsed < duration)
            {
                _progress = Mathf.Clamp01(elapsed / duration);
                var fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_progress / 0.55f));
                if (_camera != null && !UltimaCinta.UI.GameSettingsStore.ReducedScares)
                {
                    _camera.transform.localPosition = _viewPosition + new Vector3(0.1f, -0.42f, 0.05f) * fall;
                    _camera.transform.localRotation = _viewRotation * Quaternion.Euler(25f * fall, 8f * fall, -24f * fall);
                }
                for (int side = 0; side < 2; side++)
                {
                    if (!_hands[side]) continue;
                    float sign = side == 0 ? -1f : 1f;
                    float approach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .61f, _progress));
                    var viewport = new Vector3(.5f + sign * Mathf.Lerp(.43f, .12f, approach),
                        Mathf.Lerp(.16f, .40f, approach), Mathf.Lerp(.60f, .36f, approach));
                    _hands[side].position = _handCamera.ViewportToWorldPoint(viewport);
                    _hands[side].localRotation = Quaternion.Euler(-12f, sign * -18f, sign * 28f);
                }
                if (!beat && _progress > 0.3f)
                {
                    beat = true;
                    audio.PlayOneShot(AudioCueLibrary.Heartbeat(), 0.65f);
                }
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            if (_camera != null) _camera.transform.SetLocalPositionAndRotation(_viewPosition, _viewRotation);
            ClearHands();
            Destroy(audio);
            _playing = false;
            IsPlaying = false;
            onComplete?.Invoke();
        }

        private void OnDisable()
        {
            if (!_playing) return;
            ClearHands();
            _playing = false;
            IsPlaying = false;
            if (_camera != null) _camera.transform.SetLocalPositionAndRotation(_viewPosition, _viewRotation);
        }

        private void OnGUI()
        {
            if (!_playing || Event.current.type != EventType.Repaint) return;
            var previousColor = GUI.color;
            var previousDepth = GUI.depth;
            GUI.depth = -1000;
            var closing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, .89f, _progress));
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            GUI.color = new Color(0.04f, 0f, 0f, 0.16f + closing * 0.84f);
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
            GUI.color = new Color(0.01f, 0f, 0f, 0.92f);
            var edge = Screen.height * closing * 0.5f;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, Screen.height - edge, Screen.width, edge), Texture2D.whiteTexture);
            if (_progress > 0.52f)
            {
                GUI.color = new Color(0.85f, 0.77f, 0.72f, Mathf.InverseLerp(0.52f, 0.78f, _progress));
                var caption = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 26,
                    fontStyle = FontStyle.Bold
                };
                GUI.Label(screen, "SEÑAL PERDIDA", caption);
            }
            GUI.depth = previousDepth;
            GUI.color = previousColor;
        }
    }
}
