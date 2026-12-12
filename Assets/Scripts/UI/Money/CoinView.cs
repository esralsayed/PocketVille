using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One PocketVille coin picture (Coin prefab). Pick the coin in the Inspector with "Type";
/// the matching sprite is put on the Face image straight away, also in edit mode, and the soft
/// shadow behind it switches to the ring shape for the holed coin.
/// </summary>
public class CoinView : MonoBehaviour
{
    public enum CoinType { Brass5, Silver10, Holed25, BrassPyramids, SilverMinarets }

    [Tooltip("The coin picture (child 'Face').")]
    public Image image;
    [Tooltip("Soft drop shadow behind the coin (child 'Shadow').")]
    public Image shadow;
    public CoinType type = CoinType.Brass5;

    [Tooltip("One sprite per coin type, in the same order as the Type list.")]
    public Sprite[] sprites = new Sprite[5];
    public Sprite shadowDisc;
    [Tooltip("Shadow with a see-through hole, used for the holed 25 coin.")]
    public Sprite shadowRing;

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
        if (shadow != null)
        {
            Sprite s = type == CoinType.Holed25 ? shadowRing : shadowDisc;
            if (s != null) shadow.sprite = s;
        }
    }
}
