#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Linq;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.UI
{
    // Only installed by development players explicitly launched for this scenario.
    internal sealed class CooperativeRitualProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ucRitualProbe") < 0) return;
            var probe = new GameObject("QA de ritual cooperativo");
            DontDestroyOnLoad(probe);
            probe.AddComponent<CooperativeRitualProbe>();
        }

        private int _role = -1;
        private float _next;
        private bool _equipped, _waveLogged, _finished;
        private GhostWorldController _world;
        private RitualController _ritual;
        private RitualCircleInteractable _circle;
        private PickupInteractable _supply;

        private void Update()
        {
            if (_finished || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + .5f;
            var local = NetworkPlayerAvatar.ActivePlayers.Find(p => p && p.IsLocalPlayer);
            if (!local) return;
            if (!_world) _world = FindAnyObjectByType<GhostWorldController>();
            if (!_ritual) _ritual = FindAnyObjectByType<RitualController>();
            if (!_circle) _circle = FindAnyObjectByType<RitualCircleInteractable>();
            if (!_world || !_world.IsNetworkSession || !_ritual || !_ritual.PreparedType || !_circle) return;
            if (_role < 0)
            {
                var team = NetworkPlayerAvatar.ActivePlayers.Where(p => p && p.IsNetworkStarted && !p.Object.NetworkTypeId.IsSceneObject)
                    .OrderBy(p => p.Object.StateAuthority.PlayerId).ToArray();
                if (team.Length != 4) return;
                _role = Array.IndexOf(team, local);
                Debug.Log($"[QA V208] cuatro avatares, rol={_role}, fantasma={_world.CurrentType.DisplayName}");
            }
            if (_role < 3 && !_equipped)
            {
                var required = _ritual.PreparedType.RitualItems[_role];
                var inventory = local.GetComponent<PlayerInventory>();
                if (!inventory.ContainsItem(required.DisplayName))
                {
                    if (!_supply) _supply = FindObjectsByType<PickupInteractable>().FirstOrDefault(p =>
                        p.Item == required && p.Available && p.RemainingStock > 0);
                    if (_supply) _supply.Interact(local.gameObject);
                    return;
                }
                _equipped = true;
                Debug.Log($"[QA V208] stock compartido recibido: {required.DisplayName}");
            }
            if (_role < 3 && _world.RitualPlacedItems == _role) _circle.Interact(local.gameObject);
            if (_role < 3 && _world.HasTuningDesk && _world.Dial(_role) != _world.Frequency(_role))
                _world.TurnDial(_role);
            if (_role == 3)
            {
                if (_world.Seals < 3)
                {
                    for (int i = 0; i < 3; i++) _world.TouchArchive(i, false);
                    if (_world.ReadPages == 7) _world.TouchArchive(_world.ArchiveSymbol(_world.Reversed ? 2 - _world.Seals : _world.Seals), true);
                    return;
                }
                foreach (var evidence in _world.CurrentType.Evidences) _world.MarkEvidence(evidence);
                if (!_world.SelectedGhost) _world.SelectGhost(_world.CurrentType);
                if (_world.RitualPlacedItems == 3 && _world.RitualLitCandles < 3) _circle.Interact(local.gameObject);
            }
            if (!_waveLogged && _world.RitualActive && _world.Agent && _world.Agent.State == GhostState.Hunting)
            {
                _waveLogged = true;
                Debug.Log("[QA V208] cacería ritual activa");
            }
            if (_world.RitualVictory || _world.RitualFailed)
            {
                _finished = true;
                Debug.Log($"[QA V208] final victoria={_world.RitualVictory}, ofrendas={_world.RitualPlacedItems}, velas={_world.RitualLitCandles}, oleada={_world.RitualWave + 1}");
            }
        }
    }
}
#endif
