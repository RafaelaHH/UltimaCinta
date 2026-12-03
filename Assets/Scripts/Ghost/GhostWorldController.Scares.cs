using System.Linq;
using Fusion;
using UltimaCinta.Audio;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        private enum Scare { Footsteps, Apparition, Blackout, Rattle, Shatter, Book, Television }

        [Networked] private TickTimer NextScare { get; set; }
        [Networked] private TickTimer EffectEnds { get; set; }
        [Networked] private int ScareSerial { get; set; }
        [Networked] private int ScareRoom { get; set; }
        [Networked] private byte ScareKind { get; set; }
        [Networked] private int BrokenDishes { get; set; }

        private float _offlineDelay, _offlineEnds;
        private int _serial, _room, _broken, _seen, _appliedBroken;
        private Scare _kind;
        private DoorInteractable[] _doors;

        private SwitchInteractable[] _switches;
        private Transform[] _dishes, _books, _televisions, _mirrors;
        private Vector3[] _bookOrigins;
        private Light _tvGlow;
        private Vector3[] _dishOrigins;
        private Transform _apparition;
        private Transform _viewer;
        private SanityController _solo;
        private bool _presenting;
        private int _lastFootfall;

        private void TickNetworkScares()
        {
            if (!Awakened || !gameConfig || favoriteRoomMarkers == null) return;
            if (!NextScare.IsRunning)
                NextScare = TickTimer.CreateFromSeconds(Runner, gameConfig.quietScareInterval);
            if (!NextScare.Expired(Runner)) return;
            float interval = ChooseScare(true);
            NextScare = TickTimer.CreateFromSeconds(Runner, interval);
        }

        private float ChooseScare(bool online)
        {
            int room = -1;
            float intensity = -1f;
            if (online)
            {
                foreach (var avatar in NetworkPlayerAvatar.ActivePlayers)
                {
                    if (!avatar || avatar.IsDead || avatar.InsideVan || avatar.ActiveRunner != Runner) continue;
                    bool alone = !NetworkPlayerAvatar.ActivePlayers.Exists(other => other && other != avatar &&
                        other.ActiveRunner == Runner && !other.IsDead && Vector3.Distance(other.transform.position,
                        avatar.transform.position) <= gameConfig.SanityCompanionRange);
                    Consider(avatar.transform.position, avatar.Sanity, alone);
                }
            }
            else
            {
                if (!_solo) _solo = FindAnyObjectByType<SanityController>();
                if (_solo && !_solo.IsDead) Consider(_solo.transform.position, _solo.Value, true);
            }

            if (room < 0) return gameConfig.GhostTargetRefreshSeconds;
            PrepareScareProps();
            var random = new System.Collections.Generic.List<Scare> { Scare.Footsteps, Scare.Blackout, Scare.Apparition };
            if (_books[room]) random.Add(Scare.Book);
            if (_televisions[room]) random.Add(Scare.Television);
            var signature = CurrentType.SoundProfile switch
            {
                UltimaCinta.Data.GhostSoundProfile.Ghoul => Scare.Footsteps,
                UltimaCinta.Data.GhostSoundProfile.Vampire => Scare.Blackout,
                UltimaCinta.Data.GhostSoundProfile.Poltergeist => _books[room] ? Scare.Book : Scare.Television,
                _ => Scare.Apparition
            };
            if (random.Contains(signature)) random.Add(signature);
            if (Agent && Agent.State == GhostState.Hunting) random.Add(Scare.Apparition);
            int mask = online ? BrokenDishes : _broken;
            if (_dishes[room] && (mask & (1 << room)) == 0)
            {
                random.Add(Scare.Rattle);
                if (intensity > 0.35f || (CurrentType.Behavior & GhostBehavior.ThrowsObjects) != 0)
                    random.Add(Scare.Shatter);
            }
            if ((online ? ScareSerial : _serial) > 0) random.RemoveAll(s => s == (online ? (Scare)ScareKind : _kind));
            var kind = random[UnityEngine.Random.Range(0, random.Count)];
            if (kind == Scare.Shatter) mask |= 1 << room;
            if (kind == Scare.Blackout)
            {
                var origin = favoriteRoomMarkers[room].transform.position;
                foreach (var door in _doors)
                    if (door && IndoorMap.IsSameLevel(origin, door.transform.position) &&
                        Vector3.Distance(origin, door.transform.position) < gameConfig.ScareDoorRange)
                        door.ForceSlamFromGhost();
            }
            if (online)
            {
                BrokenDishes = mask;
                ScareRoom = room;
                ScareKind = (byte)kind;
                ScareSerial++;
                EffectEnds = TickTimer.CreateFromSeconds(Runner, gameConfig.scareDuration);
            }
            else
            {
                _broken = mask;
                _room = room;
                _kind = kind;
                _serial++;
                _offlineEnds = Time.time + gameConfig.scareDuration;
            }
            return Mathf.Lerp(gameConfig.quietScareInterval, gameConfig.intenseScareInterval, Mathf.Clamp01(intensity + Anger + Chapter / 28f));

            void Consider(Vector3 position, float sanity, bool alone)
            {
                if (!IndoorMap.Contains(position)) return;
                float pressure = Mathf.Clamp01((1f - sanity / Mathf.Max(1f, gameConfig.MaximumSanity) + (alone ? 1f : 0f) +
                    (int)_clock.Act / 4f + (_agent && _agent.State == GhostState.Hunting ? 1f : 0f)) / 4f);
                if (pressure <= intensity) return;
                float nearest = gameConfig.scareRoomRange;
                for (int i = 0; i < favoriteRoomMarkers.Length; i++)
                {
                    var marker = favoriteRoomMarkers[i];
                    if (!marker || !IndoorMap.IsSameLevel(position, marker.transform.position)) continue;
                    float distance = Vector3.Distance(position, marker.transform.position);
                    if (distance >= nearest) continue;
                    nearest = distance;
                    room = i;
                    intensity = pressure;
                }
            }
        }

        private void PrepareScareProps()
        {
            if (_dishes != null) return;
            _doors = FindObjectsByType<DoorInteractable>();
            _switches = FindObjectsByType<SwitchInteractable>();
            _dishes = new Transform[favoriteRoomMarkers.Length];
            _dishOrigins = new Vector3[_dishes.Length];
            var decor = gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>()).ToArray();
            _books = FindDecor("librogrueso");
            _televisions = FindDecor("televisorviejo");
            _mirrors = FindDecor("espejoderecibidor");
            foreach (var mirror in decor)
                if ((mirror.name == "espejoderecibidor" || mirror.name == "Espejo de recibidor") &&
                    !mirror.GetComponentInParent<EvidenceTerminal>() && !mirror.GetComponentInChildren<EvidenceTerminal>() &&
                    !mirror.TryGetComponent<ArchiveMirror>(out _))
                    mirror.gameObject.AddComponent<ArchiveMirror>();
            _bookOrigins = _books.Select(book => book ? book.position : Vector3.zero).ToArray();
            var tables = decor
                .Where(t => t.name == "mesilladenoche" || t.name == "Cajonera de madera")
                .OrderBy(t => t.position.x).ThenBy(t => t.position.z).ThenBy(t => t.position.y).ToList();
            // Broken dishes use the original 32-bit replicated mask.
            for (int i = 0; i < Mathf.Min(32, _dishes.Length); i++)
            {
                if (!favoriteRoomMarkers[i]) continue;
                var point = favoriteRoomMarkers[i].transform.position;
                var table = tables.Where(t => IndoorMap.IsSameLevel(point, t.position) &&
                    Vector3.Distance(point, t.position) < gameConfig.scareRoomRange)
                    .OrderBy(t => (point - t.position).sqrMagnitude).FirstOrDefault();
                if (!table) continue;
                var meshes = table.GetComponentsInChildren<Renderer>();
                if (meshes.Length == 0) continue;
                tables.Remove(table);
                var bounds = meshes[0].bounds;
                foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
                _dishOrigins[i] = new Vector3(bounds.center.x + bounds.extents.x * .45f, bounds.max.y + .012f, bounds.center.z);
                _dishes[i] = MakePiece(PrimitiveType.Cylinder, "Plato de loza", _dishOrigins[i], new Vector3(.22f,.012f,.22f));
            }

            Transform[] FindDecor(string objectName)
            {
                var candidates = decor.Where(t => t.name == objectName).ToArray();
                var result = new Transform[_dishes.Length];
                for (int room = 0; room < result.Length; room++)
                {
                    if (!favoriteRoomMarkers[room]) continue;
                    var point = favoriteRoomMarkers[room].transform.position;
                    result[room] = candidates.Where(t => IndoorMap.IsSameLevel(point, t.position) &&
                        Vector3.Distance(point, t.position) <= gameConfig.scareRoomRange)
                        .OrderBy(t => (t.position - point).sqrMagnitude).FirstOrDefault();
                }
                return result;
            }
        }

        private Transform MakePiece(PrimitiveType shape, string label, Vector3 position, Vector3 scale)
        {
            var piece = GameObject.CreatePrimitive(shape);
            piece.name = label;
            var collider = piece.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            piece.transform.SetParent(transform, true);
            piece.transform.position = position;
            piece.transform.localScale = scale;
            return piece.transform;
        }

        private void UpdateScarePresentation()
        {
            if (!Awakened || !gameConfig || !_clock || favoriteRoomMarkers == null || !CurrentType) return;
            if (ReadyToLeave) { EndScare(); return; }
            bool online = IsNetworkSession;
            if (!online && !_clock.HasEnded)
            {
                if (_offlineDelay == 0f) _offlineDelay = Time.time + gameConfig.quietScareInterval;
                if (Time.time >= _offlineDelay) _offlineDelay = Time.time + ChooseScare(false);
            }
            PrepareScareProps();
            int broken = online ? BrokenDishes : _broken;
            if (broken != _appliedBroken)
            {
                for (int i = 0; i < _dishes.Length; i++)
                {
                    if (i >= 32 || !_dishes[i] || ((broken ^ _appliedBroken) & broken & (1 << i)) == 0) continue;
                    _dishes[i].gameObject.SetActive(false);
                    for (int shard = 0; shard < 4; shard++)
                    {
                        float angle = shard * 90f;
                        var offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * .095f;
                        MakePiece(PrimitiveType.Cube, "Fragmento de loza", _dishOrigins[i] + offset,
                            new Vector3(.06f, .012f, .034f)).rotation = Quaternion.Euler(0, angle + 25f, 0);
                    }
                }
                _appliedBroken = broken;
            }
            int serial = online ? ScareSerial : _serial;
            float remaining = online ? EffectEnds.RemainingTime(Runner) ?? 0f : _offlineEnds - Time.time;
            if (_clock.HasEnded || remaining <= 0f) { EndScare(); return; }
            int room = online ? ScareRoom : _room;
            var kind = online ? (Scare)ScareKind : _kind;
            if (room < 0 || room >= _dishes.Length || !favoriteRoomMarkers[room]) return;
            var point = favoriteRoomMarkers[room].transform.position;
            if (_seen != serial)
            {
                EndScare();
                _seen = serial;
                _presenting = true;
                _lastFootfall = 0;
                if (kind == Scare.Blackout && !UltimaCinta.UI.GameSettingsStore.ReducedScares)
                    foreach (var item in _switches)
                        if (item && IndoorMap.IsSameLevel(item.transform.position, point) &&
                            Vector3.Distance(item.transform.position, point) <= gameConfig.scareRoomRange) item.SetBlackout(true);
                if (kind == Scare.Apparition && !UltimaCinta.UI.GameSettingsStore.ReducedScares)
                {
                    var visual = GhostAgent.CreateVisualOnly(CurrentType.GhostPrefab, transform);
                    if (visual)
                    {
                        _apparition = visual.transform;
                        _viewer = Camera.main ? Camera.main.transform : null;
                        var actor = visual.GetComponentInChildren<Animator>();
                        if (actor && actor.HasState(0, Animator.StringToHash("Base Layer.Vigilar"))) actor.Play("Vigilar");
                        _apparition.position = _mirrors[room] && (CurrentType.Behavior & GhostBehavior.DoesNotAppearInMirrors) == 0
                            ? new Vector3(_mirrors[room].position.x, point.y, _mirrors[room].position.z) : point;
                        if (Agent && Agent.State == GhostState.Hunting)
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                var along = Quaternion.Euler(0, (serial + i) * 45f, 0) * Vector3.forward;
                                if (!Physics.Raycast(point + Vector3.up, along, out var wall, 5f)) continue;
                                var edge = wall.point + wall.normal * .7f;
                                if (!Physics.Raycast(edge, Vector3.Cross(Vector3.up,wall.normal), 2f)) continue;
                                edge.y = point.y;
                                if (IndoorMap.TrySample(edge, 1f, out var corner)) { _apparition.position = corner; break; }
                            }
                        }
                    }
                }
                if (kind == Scare.Television && _televisions[room])
                {
                    var tv = _televisions[room];
                    var glow = new GameObject("Ruido del televisor");
                    glow.transform.SetParent(tv, false);
                    var screen = tv.GetComponentInChildren<Renderer>();
                    if (screen) glow.transform.position = screen.bounds.center + tv.forward * screen.bounds.extents.magnitude;
                    _tvGlow = glow.AddComponent<Light>();
                    _tvGlow.color = new Color(.62f,.77f,1f);
                    _tvGlow.range = 2.2f;
                    _tvGlow.shadows = LightShadows.None;
                }
                var clip = kind == Scare.Footsteps ? AudioCueLibrary.Footstep(serial) :
                    kind == Scare.Shatter ? AudioCueLibrary.CeramicBreak() :
                    kind == Scare.Apparition ? AudioCueLibrary.GhostCue(CurrentType.SoundProfile, GhostState.Activity) : AudioCueLibrary.Impact();
                if (clip) AudioSource.PlayClipAtPoint(clip, _dishes[room] && (kind == Scare.Rattle || kind == Scare.Shatter)
                    ? _dishOrigins[room] : point, UltimaCinta.UI.GameSettingsStore.ReducedScares ? .24f : .68f);
            }
            if (kind == Scare.Footsteps && !UltimaCinta.UI.GameSettingsStore.ReducedScares)
            {
                float cadence = gameConfig.Audio.FootstepIntervalSeconds;
                int step = Mathf.FloorToInt((gameConfig.scareDuration - remaining) / cadence);
                if (step > _lastFootfall)
                {
                    _lastFootfall = step;
                    var direction = Quaternion.Euler(0f, (serial % 8) * 45f, 0f) * Vector3.forward;
                    var next = point + direction * (step * cadence * gameConfig.WalkSpeed);
                    if (IndoorMap.TrySample(next, cadence * gameConfig.WalkSpeed, out var floor) && IndoorMap.IsSameLevel(point, floor))
                        AudioSource.PlayClipAtPoint(AudioCueLibrary.Footstep(serial + step), floor, gameConfig.Audio.FootstepVolume);
                }
            }
            if (_apparition && _viewer)
            {
                var direction = Vector3.ProjectOnPlane(_viewer.position - _apparition.position, Vector3.up);
                if (direction.sqrMagnitude > .01f) _apparition.rotation = Quaternion.LookRotation(direction);
            }
            if (_tvGlow) _tvGlow.intensity = UltimaCinta.UI.GameSettingsStore.ReducedScares ? .25f :
                Mathf.Lerp(.55f, 1.5f, Mathf.PerlinNoise(remaining * 5f, serial));
            if (kind == Scare.Book && _books[room])
            {
                float progress = Mathf.Clamp01(1f - remaining / gameConfig.scareDuration);
                _books[room].position = _bookOrigins[room] + Vector3.up * (4f * progress * (1f - progress) * .65f)
                    + Vector3.right * (Mathf.Sin(2f * Mathf.PI * progress) * .18f);
            }
            if (kind == Scare.Rattle && _dishes[room])
                _dishes[room].position = _dishOrigins[room] + Vector3.right * (.075f * Mathf.Sin(remaining * 19f));
        }

        private void EndScare()
        {
            if (!_presenting) return;
            _presenting = false;
            if (_apparition) Destroy(_apparition.gameObject);
            if (_tvGlow) Destroy(_tvGlow.gameObject);
            for (int i = 0; i < _books.Length; i++) if (_books[i]) _books[i].position = _bookOrigins[i];
            foreach (var item in _switches) if (item) item.SetBlackout(false);
            for (int i = 0; i < _dishes.Length; i++) if (_dishes[i]) _dishes[i].position = _dishOrigins[i];
        }
    }
}
