using Fusion;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UltimaCinta.Player;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private int EchoStep { get; set; }
        [Networked] private PlayerRef Caller { get; set; }
        private int localEcho;
        public int Echo => IsNetworkSession ? EchoStep : localEcho;
        public int EchoStation(int step) => step switch
        {
            0 => ArchiveSymbol(0),
            1 => (ArchiveSymbol(0) + 1 + Frequency(0) % 2) % 3,
            2 => ArchiveSymbol(2),
            _ => (ArchiveSymbol(2) + 2 - Frequency(2) % 2) % 3
        };
        public string EchoHint
        {
            get
            {
                if (ReadPages != 7) return "Busca las tres notas. Al reunirlas podrás usar sus transmisores.";
                if (Echo >= 4) return "Ambos circuitos responden. Consulta el orden de los sellos en el diario.";
                if (Echo % 2 == 0) return (Echo == 0 ? "Telégrafo: llama desde " : "Caja de retorno: llama desde ") +
                    ArchiveInscription.Symbols[EchoStation(Echo)] + ".";
                return (Echo == 1 ? "Avanza " + (1 + Frequency(0) % 2) : "Retrocede " + (1 + Frequency(2) % 2)) +
                    " pasos desde la llamada: Polilla → Pozo → Campana → Polilla. En equipo responde otra persona.";
            }
        }

        public void SignalEcho(int station)
        {
            if (IsNetworkSession && !HasStateAuthority) RPC_SignalEcho(station, Echo);
            else ApplySignal(station, Echo, IsNetworkSession ? Runner.LocalPlayer : PlayerRef.None);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SignalEcho(int station, int expected, RpcInfo info = default) =>
            ApplySignal(station, expected, info.Source);

        private void ApplySignal(int station, int expected, PlayerRef actor)
        {
            if (Echo != expected || ReadPages != 7 || Echo >= 4 || station != EchoStation(Echo)) return;
            if (!IsNetworkSession) { localEcho++; return; }
            int living = 0;
            bool present = false;
            foreach (var player in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!player || !player.IsNetworkStarted || player.ActiveRunner != Runner || player.Object.NetworkTypeId.IsSceneObject || player.IsDead) continue;
                if (IsHunter(player.Object.StateAuthority)) continue;
                living++;
                present |= player.Object.StateAuthority == actor;
            }
            if (!present || Echo % 2 == 1 && living > 1 && Caller == actor) return;
            Caller = actor;
            EchoStep++;
        }

        private static readonly string[][] Letters = {
            new[] { "El jardinero dejó barro en la almohada. Encontramos sus botas junto al pozo.",
                "Sellamos la trampilla. Por la noche arrastró la silla desde abajo.", "En el barro de hoy solo hay marcas de codos." },
            new[] { "El huésped cenaba de espaldas a los espejos. Siempre pedía poner un sitio más.",
                "Anoche dejó mi servilleta en aquel sitio. Tenía bordadas mis iniciales.",
                "Lo veo esperar en el pasillo. Cada vez que bajo la mirada está una puerta más cerca." },
            new[] { "Inés escondía las cucharas. Nos daba tres golpes para que empezara el juego.",
                "Después del entierro contamos dos golpes. Mi hermano dio el tercero.",
                "Ya no encontramos a mi hermano. Ahora dos niños esconden las cucharas." },
            new[] { "El niño se durmió antes de que acabara la canción. Su madre siguió meciendo la cuna.",
                "Vaciaron el cuarto. Desde el pasillo todavía se oye crujir la madera.",
                "Me acerqué al llanto con una vela. Se cubrió la cara con las dos manos." }
        };

        public static string Dossier(GhostType ghost) => Letters[(int)ghost.SoundProfile][0] + " " + Letters[(int)ghost.SoundProfile][1];

        public string Letter(int symbol) => CurrentType ? Letters[(int)CurrentType.SoundProfile][symbol] : "";
    }
}
