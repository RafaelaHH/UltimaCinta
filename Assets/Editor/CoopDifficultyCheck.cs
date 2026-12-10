using UnityEngine;
using UltimaCinta.Data;

public static class CoopDifficultyCheck
{
    public static void Run()
    {
        var config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Scripts/Data/GameConfig.asset");
        var previous = Vector3.one;
        for (int players = 1; players <= 4; players++)
        {
            var factors = config.PartyFactors(players);
            if (players == 1 ? factors != Vector3.one :
                factors.x <= previous.x || factors.y >= previous.y || factors.y <= 0 || factors.z <= previous.z)
                throw new System.Exception($"Balance incorrecto para {players} jugadores");
            previous = factors;
        }
        Debug.Log("Balance de la configuración de la mansión");
        Debug.Log("COOP_CHECK 4/4");
    }
}
