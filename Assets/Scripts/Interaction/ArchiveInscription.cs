using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    public sealed class ArchiveInscription : MonoBehaviour, IInteractable
    {
        public static readonly string[] Symbols = { "Polilla", "Pozo", "Campana" };
        [Range(0, 2)] public int symbol;
        public bool seal;
        public string location;
        private GhostWorldController world;
        private GameObject paper;
        private void Start()
        {
            world = FindAnyObjectByType<GhostWorldController>();
            if (seal && world) world.RegisterCursedSeal(symbol, GetComponent<Collider>());
            if (!seal && world && world.UsesTapeInvestigation)
            {
                world.RegisterLetter(symbol, GetComponent<Collider>());
                ArchiveMechanism.Create(world, this, GetComponent<Collider>().bounds);
                paper = MakeLetter();
            }
        }

        private GameObject MakeLetter()
        {
            var stand = GetComponent<Collider>().bounds;
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = "Carta familiar · " + Symbols[symbol];
            Destroy(sheet.GetComponent<Collider>());
            sheet.transform.position = new Vector3(stand.center.x, stand.max.y - .19f, stand.min.z - .005f);
            sheet.transform.rotation = Quaternion.Euler(0, 0, -5f);
            sheet.transform.localScale = new Vector3(.26f, .33f, 1f);
            sheet.transform.SetParent(transform, true);
            var renderer = sheet.GetComponent<Renderer>();
            var ink = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ink.mainTexture = Resources.Load<Texture2D>("Retratos/Correspondencia");
            renderer.sharedMaterial = ink;
            letterMaterial = ink;
            sheet.SetActive(world.Awakened);
            return sheet;
        }

        private Material letterMaterial;
        private void OnDestroy() { if (letterMaterial) Destroy(letterMaterial); }
        private GameObject relic;
        private void LateUpdate()
        {
            if (!seal || !world || !world.LocalHunter || world.HunterArmed || symbol != world.RelicSeal)
            {
                if (relic) relic.SetActive(false);
                return;
            }
            if (relic) return;
            relic = GameObject.CreatePrimitive(PrimitiveType.Cube);

            relic.transform.SetParent(transform, true);
            relic.transform.position = GetComponent<Collider>().bounds.center + Vector3.up * (GetComponent<Collider>().bounds.extents.y + .12f);
            relic.transform.rotation = Quaternion.Euler(0,45,45);
            relic.transform.localScale = new Vector3(.25f,.32f,.25f);
        }
        private void Update()
        {
            if (paper && world && paper.activeSelf != world.Awakened) paper.SetActive(world.Awakened);
        }
        public string Prompt => world && world.SingleAltarRound ? (seal || !world.Awakened ? "" : "E · Leer carta · " + Symbols[symbol]) : seal && world && world.LocalHunter ? (world.HunterArmed ? "E · Descargar sello maldito" : symbol == world.RelicSeal ? "E · Recoger el fragmento maldito" : "") : world && world.PairsPending && world.ReadPages == 7 ? world.PairHint : world && !world.Awakened ? "" : !seal && world && world.ReadPages == 7 && world.Echo < 4 ? "E · Usar transmisor · " + Symbols[symbol] : (seal ? "E — girar sello · " : "E — leer carta · ") + Symbols[symbol];
        public bool Interact(GameObject player)
        {
            if (world && world.LocalHunter) { if (seal) world.StrikeFromSeal(symbol); return seal; }
            if (!world || !world.Awakened || !player || player.TryGetComponent<SanityController>(out var sanity) && sanity.IsDead) return false;
            var inventory = player.GetComponent<PlayerInventory>();
            var film = player.GetComponent<ArchiveCinematic>();
            if (world.SingleAltarRound)
            {
                if (seal) return false;
                if ((world.ReadPages & (1 << symbol)) == 0) film?.PlayAt(transform, false);
                world.TouchArchive(symbol, false);
                inventory?.ShowMessage(world.Letter(symbol));
                return true;
            }
            if (world.ReadPages == 7 && world.PairsPending)
            {
                if (seal || !world.PairUses(symbol)) film?.PlayAt(transform, true);
                inventory?.ShowMessage(world.PairHint);
                return !seal && world.PairUses(symbol);
            }
            if (seal && world) world.RegisterCursedSeal(symbol, GetComponent<Collider>());
            if (!seal && world.ReadPages == 7)
            {
                world.SignalEcho(symbol);
                inventory?.ShowMessage(world.EchoHint);
                return true;
            }
            if (seal && world.ReadPages != 7) { inventory?.ShowMessage("Faltan cartas. Consulta Misiones en el diario."); return false; }
            if (seal && !world.Tuned) { inventory?.ShowMessage("Sintoniza los tres canales junto a los sellos. Las posiciones están en Misiones."); return false; }
            if (world.Seals == 3) { inventory?.ShowMessage("El archivo ya está abierto."); return true; }
            bool correct = !seal || world.ArchiveSymbol(world.Reversed ? 2 - world.Seals : world.Seals) == symbol;
            if (seal || (world.ReadPages & (1 << symbol)) == 0) film?.PlayAt(transform, !correct);
            world.TouchArchive(symbol, seal);
            inventory?.ShowMessage(!seal ? $"{world.Letter(symbol)} · {world.Testimony(symbol)}" :
                correct ? "El sello encaja." : "Se ha soltado el mecanismo. Empieza de nuevo.");
            return true;
        }
    }
}
