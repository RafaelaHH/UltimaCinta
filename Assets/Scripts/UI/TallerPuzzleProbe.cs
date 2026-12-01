#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Linq;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.UI
{
    internal sealed class TallerPuzzleProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-ucTallerPlayers");
            if(at<0 || at+1>=args.Length || !int.TryParse(args[at+1],out int size) || size<1 || size>4) return;
            var probe=new GameObject("QA de sintonía");
            DontDestroyOnLoad(probe);
            probe.AddComponent<TallerPuzzleProbe>().players=size;
        }
        private readonly byte[] voiceTone = new byte[200];
        private bool voiceConfirmed;
        private int players,role=-1;
        private float next;
        private GhostWorldController world;
        private ArchiveInscription[] texts,seals;
        private ArchiveTuningDial[] dials;
        private void Update()
        {
            if(Time.unscaledTime<next) return;
            next=Time.unscaledTime+.5f;
            var local=NetworkPlayerAvatar.ActivePlayers.Find(p=>p && p.IsLocalPlayer);
            if(!local) return;
            if(!world) world=FindAnyObjectByType<GhostWorldController>();
            if(!world || !world.IsNetworkSession || !world.CurrentType || !world.HasTuningDesk) return;
            if(role<0)
            {
                var team=NetworkPlayerAvatar.ActivePlayers.Where(p=>p && p.IsNetworkStarted && !p.Object.NetworkTypeId.IsSceneObject)
                    .OrderBy(p=>p.Object.StateAuthority.PlayerId).ToArray();
                if(team.Length!=players) return;
                role=Array.IndexOf(team,local);
                var stations=FindObjectsByType<ArchiveInscription>();
                texts=stations.Where(s=>!s.seal).OrderBy(s=>s.symbol).ToArray();
                seals=stations.Where(s=>s.seal).OrderBy(s=>s.symbol).ToArray();
                dials=FindObjectsByType<ArchiveTuningDial>().OrderBy(d=>d.channel).ToArray();
                if(role<0 || texts.Length!=3 || seals.Length!=3 || dials.Length!=3) throw new InvalidOperationException("Estaciones ausentes");
            }
            // Señal de prueba solo bajo -ucTallerPlayers, sin abrir el micrófono.
            if (!voiceConfirmed)
            {
                for (int i = 0; i < voiceTone.Length; i++) voiceTone[i] = (byte)(i % 20 < 10 ? 32 : 160);
                local.SendVoiceFrame(voiceTone);
                voiceConfirmed = players == 1 || NetworkPlayerAvatar.ActivePlayers.Any(p =>
                    p && !p.IsLocalPlayer && p.IsNetworkStarted && p.ReceivedVoiceFrames > 0);
                if (voiceConfirmed) Debug.Log("[Voz QA] Trama de proximidad recibida de otro cliente.");
            }
            else local.SendVoiceFrame(voiceTone);
            for(int channel=0;channel<3;channel++)
            {
                if(channel%players==role && (world.ReadPages & (1<<channel))==0) texts[channel].Interact(local.gameObject);
                if((channel+1)%players==role && world.Dial(channel)!=world.Frequency(channel)) dials[channel].Interact(local.gameObject);
            }
            if(world.Tuned && world.ReadPages==7 && world.Seals<3 && role==players-1)
            {
                int symbol=world.ArchiveSymbol(world.Reversed?2-world.Seals:world.Seals);
                seals[symbol].Interact(local.gameObject);
            }
            if (world.ReadPages == 7 && world.Echo < 4 && role == world.Echo % players)
                texts[world.EchoStation(world.Echo)].Interact(local.gameObject);
            if(world.ReadPages==7 && world.Tuned && world.Seals==3 && world.Echo==4 && voiceConfirmed)
            {
                Debug.Log($"[Taller red] PASS equipo={players} rol={role} canales={world.Dial(0)}{world.Dial(1)}{world.Dial(2)} sellos=3 ecos=4");
                enabled=false;
            }
        }
    }
}
#endif
