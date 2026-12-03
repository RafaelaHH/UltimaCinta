using UnityEngine;
using UltimaCinta.Data;

public static class CoopDifficultyCheck
{
    public static void Run()
    {
        var config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Scripts/Data/GameConfig.asset");
        for (int players = 1; players <= 4; players++)
        {
            var last = Vector3.one;
            for (int tier = 0; tier < 3; tier++)
            {
                var v = config.PartyFactors(tier, players);
                if (players == 1 ? v != Vector3.one :
                    v.x <= last.x || v.y >= last.y || v.y <= 0 || v.z <= last.z ||
                    v.z <= config.PartyFactors(tier, players - 1).z)
                    throw new System.Exception($"Balance incorrecto {players}/{tier}");
                last = v;
            }
        }
        Debug.Log("Balance de la configuración de la mansión");
        Debug.Log("COOP_CHECK 12/12");
    }
}
