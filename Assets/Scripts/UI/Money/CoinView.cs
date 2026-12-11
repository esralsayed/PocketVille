using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One PocketVille coin picture (Coin prefab). Pick the coin in the Inspector with "Type";
/// the matching sprite is put on the Image straight away, also in edit mode.
/// </summary>
public class CoinView : MonoBehaviour
{
    public enum CoinType { Brass5, Silver10, Holed25, BrassPyramids, SilverMinarets }

    public Image image;
    public CoinType type = CoinType.Brass5;

    [Tooltip("One sprite per coin type, in the same order as the Type list.")]
    public Sprite[] sprites = new Sprite[5];

    void OnValidate() { Apply(); }

    public void SetType(CoinType t)
    {
        type = t;
        Apply();
    }

    void Apply()
    {
        int i = (int)type;
        if (image != null && sprites != null && i < sprites.Length && sprites[i] != null)
            image.sprite = sprites[i];
    }
}
